using System;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

AppOptions options;
try
{
    options = AppOptions.Parse(args);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine(ex.Message);
    Console.Error.WriteLine();
    AppOptions.PrintHelp();
    return;
}

if (options.ShowHelp)
{
    AppOptions.PrintHelp();
    return;
}

using var serialPort = new SerialPort(options.PortName, options.BaudRate)
{
    NewLine = "\n",
    ReadTimeout = 1000,
    WriteTimeout = 1000,
    DtrEnable = true,
    RtsEnable = true,
    Encoding = Encoding.ASCII
};

var state = new AppState();
using var shutdown = new CancellationTokenSource();
var keyboardEnabled = !Console.IsInputRedirected;
const double MaxLightReferenceValue = 1000.0;
const int FastBlinkIntervalMs = 1000;
const int SlowBlinkOnMs = 500;
const int SlowBlinkOffMs = 9500;
const int PulseBlinkOnMs = 500;
const int PulseBlinkOffMs = 1500;
const int DoubleBlinkOnMs = 250;
const int DoubleBlinkGapMs = 500;
const int DoubleBlinkRestMs = 4000;

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    shutdown.Cancel();
};

try
{
    serialPort.Open();
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Failed to open serial port {options.PortName}: {ex.Message}");
    return;
}

Console.WriteLine($"Connected to {options.PortName} at {options.BaudRate} baud. Transit safely.");
if (keyboardEnabled)
{
    PrintKeyboardHelp();
}
else
{
    Console.WriteLine("Keyboard control disabled because stdin is redirected.");
}

try
{
    await Task.Delay(options.ArduinoResetDelayMs, shutdown.Token);
}
catch (OperationCanceledException)
{
    return;
}

var readerTask = Task.Run(() => ReadLoop(serialPort, state, shutdown.Token), shutdown.Token);
var pollTask = Task.Run(() => PollLoop(serialPort, options, shutdown.Token), shutdown.Token);
var blinkTask = Task.Run(() => BlinkLoop(serialPort, state, shutdown.Token), shutdown.Token);
var monitorTask = Task.Run(() => MonitorLoop(state, options, shutdown.Token), shutdown.Token);
var keyboardTask = keyboardEnabled
    ? Task.Run(() => KeyboardLoop(serialPort, state, shutdown.Token), shutdown.Token)
    : Task.CompletedTask;

var completedTask = await Task.WhenAny(readerTask, pollTask, blinkTask, monitorTask, keyboardTask);
shutdown.Cancel();
try
{
    if (serialPort.IsOpen)
    {
        serialPort.Close();
    }
}
catch
{
}

if (completedTask.IsFaulted)
{
    Console.Error.WriteLine(completedTask.Exception?.GetBaseException().Message);
}

try
{
    await Task.WhenAll(readerTask, pollTask, blinkTask, keyboardTask);
}
catch (OperationCanceledException)
{
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.GetBaseException().Message);
}

void ReadLoop(SerialPort serialPort, AppState state, CancellationToken cancellationToken)
{
    while (!cancellationToken.IsCancellationRequested)
    {
        try
        {
            var line = serialPort.ReadLine().Trim();
            if (line.Length == 0)
            {
                continue;
            }

            state.MarkMessageReceived();

            if (TryParsePhotocellValue(line, out var photocellValue))
            {
                state.LastPhotocellValue = photocellValue;
                state.ClearPendingPhotocellRequest();
                var lightIntensityPercent = GetLightIntensityPercent(photocellValue);
                if (state.PendingManualReport is { } pendingManualReport)
                {
                    Console.WriteLine($"Photocell: {photocellValue} ({lightIntensityPercent:0.0}% light intensity)");
                    Console.WriteLine($"LED state: {(pendingManualReport.LedIsOn ? "on" : "off")}");
                    Console.WriteLine($"Timestamp: {pendingManualReport.Timestamp:yyyy-MM-dd HH:mm:ss zzz}");
                    Console.WriteLine("-----");
                    state.PendingManualReport = null;
                }
                else
                {
                    Console.WriteLine($"Photocell: {photocellValue} ({lightIntensityPercent:0.0}% light intensity)");
                }
                continue;
            }

            if (line.StartsWith("LED:", StringComparison.OrdinalIgnoreCase))
            {
                state.LedIsOn = line.Contains("ON", StringComparison.OrdinalIgnoreCase);
                if (!state.BlinkingEnabled)
                {
                    Console.WriteLine(line);
                }
                continue;
            }

            Console.WriteLine($"Arduino: {line}");
        }
        catch (TimeoutException)
        {
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            Console.Error.WriteLine($"Serial read stopped: {ex.Message}");
            return;
        }
    }
}

void MonitorLoop(AppState state, AppOptions options, CancellationToken cancellationToken)
{
    while (!cancellationToken.IsCancellationRequested)
    {
        if (state.HasPendingPhotocellRequest &&
            state.ElapsedSinceLastPhotocellRequest >= TimeSpan.FromMilliseconds(options.NoResponseWarningMs))
        {
            Console.Error.WriteLine("No photocell response from the Arduino yet. Check that the sketch is running and the baud rate is 115200.");
            state.ClearPendingPhotocellRequest();
        }

        if (cancellationToken.WaitHandle.WaitOne(250))
        {
            return;
        }
    }
}

void PollLoop(SerialPort serialPort, AppOptions options, CancellationToken cancellationToken)
{
    while (!cancellationToken.IsCancellationRequested)
    {
        if (state.PollingEnabled)
        {
            SendReadCommand(serialPort, state);
        }

        if (cancellationToken.WaitHandle.WaitOne(options.PollIntervalMs))
        {
            return;
        }
    }
}

void BlinkLoop(SerialPort serialPort, AppState state, CancellationToken cancellationToken)
{
    while (!cancellationToken.IsCancellationRequested)
    {
        var waitMs = 100;
        if (state.BlinkingEnabled)
        {
            waitMs = state.ApplyCurrentBlinkStep();
            SendCommand(serialPort, state.LedIsOn ? "LED ON" : "LED OFF");
            Console.WriteLine($"Alone time: {FormatDuration(state.AloneTimeElapsed)}");
        }

        if (cancellationToken.WaitHandle.WaitOne(waitMs))
        {
            return;
        }
    }
}

void KeyboardLoop(SerialPort serialPort, AppState state, CancellationToken cancellationToken)
{
    while (!cancellationToken.IsCancellationRequested)
    {
        bool keyAvailable;
        try
        {
            keyAvailable = Console.KeyAvailable;
        }
        catch (InvalidOperationException)
        {
            Console.Error.WriteLine("Keyboard input is unavailable. Continuing without interactive controls.");
            return;
        }

        if (!keyAvailable)
        {
            if (cancellationToken.WaitHandle.WaitOne(50))
            {
                return;
            }
            continue;
        }

        var key = Console.ReadKey(intercept: true).Key;
        switch (key)
        {
            case ConsoleKey.O:
                state.StopBlinking();
                DisableOverlays(serialPort);
                state.LedIsOn = true;
                SendCommand(serialPort, "LED ON");
                break;
            case ConsoleKey.F:
                state.StopBlinking();
                DisableOverlays(serialPort);
                state.LedIsOn = false;
                SendCommand(serialPort, "LED OFF");
                break;
            case ConsoleKey.T:
                state.StopBlinking();
                DisableOverlays(serialPort);
                state.LedIsOn = !state.LedIsOn;
                SendCommand(serialPort, state.LedIsOn ? "LED ON" : "LED OFF");
                break;
            case ConsoleKey.B:
                state.StartBlinking(
                    new[]
                    {
                        new BlinkStep(true, FastBlinkIntervalMs),
                        new BlinkStep(false, FastBlinkIntervalMs)
                    });
                EnableVariableOverlay(serialPort);
                Console.WriteLine("Blinking started at 1-second intervals with mood overlay.");
                break;
            case ConsoleKey.A:
                DisableOverlays(serialPort);
                state.StartBlinking(
                    new[]
                    {
                        new BlinkStep(true, SlowBlinkOnMs),
                        new BlinkStep(false, SlowBlinkOffMs)
                    });
                Console.WriteLine("Blinking started with a 10-second cycle and 500 ms on-time.");
                break;
            case ConsoleKey.C:
                DisableOverlays(serialPort);
                state.StartBlinking(
                    new[]
                    {
                        new BlinkStep(true, PulseBlinkOnMs),
                        new BlinkStep(false, PulseBlinkOffMs)
                    });
                Console.WriteLine("Blinking started with a 2-second cycle and 500 ms on-time.");
                break;
            case ConsoleKey.D:
                EnableSparkleOverlay(serialPort);
                state.StartBlinking(
                    new[]
                    {
                        new BlinkStep(true, DoubleBlinkOnMs),
                        new BlinkStep(false, DoubleBlinkGapMs),
                        new BlinkStep(true, DoubleBlinkOnMs),
                        new BlinkStep(false, DoubleBlinkRestMs)
                    });
                Console.WriteLine("Blinking started with a 5-second cycle, two pulses, and sparkle off-phases.");
                break;
            case ConsoleKey.E:
                state.StopBlinking();
                DisableOverlays(serialPort);
                SetMood(serialPort, state, MoodState.Cascade);
                break;
            case ConsoleKey.G:
                state.StopBlinking();
                DisableOverlays(serialPort);
                SetMood(serialPort, state, MoodState.Happy);
                break;
            case ConsoleKey.J:
                state.StopBlinking();
                DisableOverlays(serialPort);
                SetMood(serialPort, state, MoodState.Sad);
                break;
            case ConsoleKey.K:
                state.StopBlinking();
                DisableOverlays(serialPort);
                SetMood(serialPort, state, MoodState.Despondent);
                break;
            case ConsoleKey.L:
                state.StopBlinking();
                DisableOverlays(serialPort);
                SetMood(serialPort, state, MoodState.Angry);
                break;
            case ConsoleKey.M:
                state.StopBlinking();
                DisableOverlays(serialPort);
                SetMood(serialPort, state, MoodState.Meditative);
                break;
            case ConsoleKey.P:
                state.PollingEnabled = true;
                Console.WriteLine("Polling started.");
                break;
            case ConsoleKey.S:
                state.PollingEnabled = false;
                Console.WriteLine("Polling stopped.");
                break;
            case ConsoleKey.R:
                state.PendingManualReport = new ManualReport(DateTimeOffset.Now, state.LedIsOn);
                SendReadCommand(serialPort, state);
                break;
            case ConsoleKey.H:
                PrintKeyboardHelp();
                break;
            case ConsoleKey.Q:
                return;
        }
    }
}

void PrintKeyboardHelp()
{
    Console.WriteLine("Words:");
    Console.WriteLine("  a  blink LED, 10s cycle, 500ms on");
    Console.WriteLine("  b  blink LED, 1s on / 1s off, with mood overlay");
    Console.WriteLine("  c  blink LED, 2s cycle, 500ms on");
    Console.WriteLine("  d  blink LED, 5s cycle, two pulses, sparkle off-phase");
    Console.WriteLine("  e  mood light cascade, D10 to D3");
    Console.WriteLine("  f  LED off");
    Console.WriteLine("  g  mood light, happy stream");
    Console.WriteLine("  h  show help");
    Console.WriteLine("  j  mood light, sad stream");
    Console.WriteLine("  k  mood light, despondent stream");
    Console.WriteLine("  l  mood light, angry stream");
    Console.WriteLine("  m  mood light, meditative glow");
    Console.WriteLine("  o  LED on");
    Console.WriteLine("  p  poll photoresistor");
    Console.WriteLine("  q  quit");
    Console.WriteLine("  r  read once");
    Console.WriteLine("  s  stop polling");
    Console.WriteLine("  t  LED toggle");
}

void SendReadCommand(SerialPort serialPort, AppState state)
{
    state.MarkPhotocellRequest();
    SendCommand(serialPort, "READ");
}

void EnableVariableOverlay(SerialPort serialPort)
{
    SendCommand(serialPort, "OVERLAY SPARKLE OFF");
    SendCommand(serialPort, "OVERLAY VARIABLE ON");
}

void EnableSparkleOverlay(SerialPort serialPort)
{
    SendCommand(serialPort, "OVERLAY VARIABLE OFF");
    SendCommand(serialPort, "OVERLAY SPARKLE ON");
}

void DisableOverlays(SerialPort serialPort)
{
    SendCommand(serialPort, "OVERLAY VARIABLE OFF");
    SendCommand(serialPort, "OVERLAY SPARKLE OFF");
}

void SetMood(SerialPort serialPort, AppState state, MoodState mood)
{
    state.CurrentMood = mood;
    SendCommand(serialPort, mood switch
    {
        MoodState.Cascade => "MOOD",
        MoodState.Happy => "MOOD HAPPY",
        MoodState.Sad => "MOOD SAD",
        MoodState.Despondent => "MOOD DESPONDENT",
        MoodState.Angry => "MOOD ANGRY",
        MoodState.Meditative => "MOOD MEDITATIVE",
        _ => throw new ArgumentOutOfRangeException(nameof(mood), mood, null)
    });

    Console.WriteLine($"Mood: {FormatMood(mood)}");
}

double GetLightIntensityPercent(int photocellValue)
{
    var normalized = Math.Clamp(photocellValue / MaxLightReferenceValue, 0.0, 1.0);
    return normalized * 100.0;
}

string FormatMood(MoodState mood) => mood switch
{
    MoodState.Cascade => "cascade",
    MoodState.Happy => "happy",
    MoodState.Sad => "sad",
    MoodState.Despondent => "despondent",
    MoodState.Angry => "angry",
    MoodState.Meditative => "meditative",
    _ => mood.ToString().ToLowerInvariant()
};

string FormatDuration(TimeSpan duration)
{
    if (duration.TotalHours >= 1)
    {
        return $"{(int)duration.TotalHours}h {duration.Minutes:D2}m {duration.Seconds:D2}s";
    }

    if (duration.TotalMinutes >= 1)
    {
        return $"{duration.Minutes}m {duration.Seconds:D2}s";
    }

    return $"{duration.Seconds}s";
}

void SendCommand(SerialPort serialPort, string command)
{
    try
    {
        serialPort.WriteLine(command);
    }
    catch (Exception ex) when (ex is InvalidOperationException or TimeoutException or IOException)
    {
        Console.Error.WriteLine($"Failed to send '{command}': {ex.Message}");
    }
}

bool TryParsePhotocellValue(string line, out int value)
{
    if (int.TryParse(line, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
    {
        return true;
    }

    foreach (var prefix in new[] { "LIGHT:", "PHOTO:", "PHOTOCELL:", "VALUE:" })
    {
        if (!line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            continue;
        }

        return int.TryParse(line[prefix.Length..].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    value = default;
    return false;
}

sealed class AppState
{
    private BlinkStep[] _blinkSequence =
    {
        new(false, 1000)
    };

    public bool LedIsOn { get; set; }
    public bool BlinkingEnabled { get; set; }
    public int BlinkPhaseIndex { get; private set; }
    public int? LastPhotocellValue { get; set; }
    public ManualReport PendingManualReport { get; set; }
    public MoodState? CurrentMood { get; set; }
    public bool PollingEnabled { get; set; }
    public bool HasSeenMessage { get; set; }
    public DateTimeOffset? BlinkStartedAt { get; private set; }
    public bool HasPendingPhotocellRequest { get; private set; }
    public DateTimeOffset? LastPhotocellRequestAt { get; private set; }
    public TimeSpan ElapsedSinceLastPhotocellRequest =>
        LastPhotocellRequestAt is { } requestTime ? DateTimeOffset.UtcNow - requestTime : TimeSpan.Zero;
    public TimeSpan AloneTimeElapsed =>
        BlinkStartedAt is { } blinkStartedAt ? DateTimeOffset.UtcNow - blinkStartedAt : TimeSpan.Zero;
    public void MarkMessageReceived()
    {
        HasSeenMessage = true;
    }

    public void MarkPhotocellRequest()
    {
        HasPendingPhotocellRequest = true;
        LastPhotocellRequestAt = DateTimeOffset.UtcNow;
    }

    public void ClearPendingPhotocellRequest()
    {
        HasPendingPhotocellRequest = false;
        LastPhotocellRequestAt = null;
    }

    public void StartBlinking(BlinkStep[] blinkSequence)
    {
        BlinkingEnabled = true;
        _blinkSequence = blinkSequence;
        BlinkPhaseIndex = 0;
        BlinkStartedAt = DateTimeOffset.UtcNow;
        LedIsOn = false;
    }

    public void StopBlinking()
    {
        BlinkingEnabled = false;
        BlinkStartedAt = null;
    }

    public int ApplyCurrentBlinkStep()
    {
        var step = _blinkSequence[BlinkPhaseIndex];
        LedIsOn = step.LedOn;
        var durationMs = step.DurationMs;
        BlinkPhaseIndex = (BlinkPhaseIndex + 1) % _blinkSequence.Length;
        return durationMs;
    }
}

sealed record ManualReport(DateTimeOffset Timestamp, bool LedIsOn);
sealed record BlinkStep(bool LedOn, int DurationMs);
enum MoodState
{
    Cascade,
    Happy,
    Sad,
    Despondent,
    Angry,
    Meditative
}

sealed class AppOptions
{
    public string PortName { get; private init; } = "/dev/ttyACM0";
    public int BaudRate { get; private init; } = 115200;
    public int PollIntervalMs { get; private init; } = 500;
    public int ArduinoResetDelayMs { get; private init; } = 2000;
    public int NoResponseWarningMs { get; private init; } = 3000;
    public bool ShowHelp { get; private init; }

    public static AppOptions Parse(string[] args)
    {
        var options = new AppOptions();

        for (var index = 0; index < args.Length; index++)
        {
            var arg = args[index];
            switch (arg)
            {
                case "--port":
                case "-p":
                    options = options.WithPortName(GetValue(args, ref index, arg));
                    break;
                case "--baud":
                case "-b":
                    options = options.WithBaudRate(ParseInt(GetValue(args, ref index, arg), arg));
                    break;
                case "--poll-ms":
                    options = options.WithPollIntervalMs(ParseInt(GetValue(args, ref index, arg), arg));
                    break;
                case "--reset-delay-ms":
                    options = options.WithArduinoResetDelayMs(ParseInt(GetValue(args, ref index, arg), arg));
                    break;
                case "--no-response-ms":
                    options = options.WithNoResponseWarningMs(ParseInt(GetValue(args, ref index, arg), arg));
                    break;
                case "--help":
                case "-h":
                    options = options.WithShowHelp(true);
                    break;
                default:
                    throw new ArgumentException($"Unknown argument: {arg}");
            }
        }

        return options;
    }

    public static void PrintHelp()
    {
        Console.WriteLine("Usage: dotnet run -- [options]");
        Console.WriteLine("  --port, -p            Serial device path. Default: /dev/ttyACM0");
        Console.WriteLine("  --baud, -b            Baud rate. Default: 115200");
        Console.WriteLine("  --poll-ms             Milliseconds between READ commands. Default: 500");
        Console.WriteLine("  --reset-delay-ms      Delay after opening serial port. Default: 2000");
        Console.WriteLine("  --no-response-ms      Warn if the Arduino stays silent this long. Default: 3000");
        Console.WriteLine("  --help, -h            Show help");
    }

    private static string GetValue(string[] args, ref int index, string argName)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"Missing value for {argName}");
        }

        index++;
        return args[index];
    }

    private static int ParseInt(string input, string argName)
    {
        if (!int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            throw new ArgumentException($"Invalid integer for {argName}: {input}");
        }

        return value;
    }

    private AppOptions WithPortName(string portName) => new()
    {
        PortName = portName,
        BaudRate = BaudRate,
        PollIntervalMs = PollIntervalMs,
        ArduinoResetDelayMs = ArduinoResetDelayMs,
        NoResponseWarningMs = NoResponseWarningMs,
        ShowHelp = ShowHelp
    };

    private AppOptions WithBaudRate(int baudRate) => new()
    {
        PortName = PortName,
        BaudRate = baudRate,
        PollIntervalMs = PollIntervalMs,
        ArduinoResetDelayMs = ArduinoResetDelayMs,
        NoResponseWarningMs = NoResponseWarningMs,
        ShowHelp = ShowHelp
    };

    private AppOptions WithPollIntervalMs(int pollIntervalMs) => new()
    {
        PortName = PortName,
        BaudRate = BaudRate,
        PollIntervalMs = pollIntervalMs,
        ArduinoResetDelayMs = ArduinoResetDelayMs,
        NoResponseWarningMs = NoResponseWarningMs,
        ShowHelp = ShowHelp
    };

    private AppOptions WithArduinoResetDelayMs(int arduinoResetDelayMs) => new()
    {
        PortName = PortName,
        BaudRate = BaudRate,
        PollIntervalMs = PollIntervalMs,
        ArduinoResetDelayMs = arduinoResetDelayMs,
        NoResponseWarningMs = NoResponseWarningMs,
        ShowHelp = ShowHelp
    };

    private AppOptions WithNoResponseWarningMs(int noResponseWarningMs) => new()
    {
        PortName = PortName,
        BaudRate = BaudRate,
        PollIntervalMs = PollIntervalMs,
        ArduinoResetDelayMs = ArduinoResetDelayMs,
        NoResponseWarningMs = noResponseWarningMs,
        ShowHelp = ShowHelp
    };

    private AppOptions WithShowHelp(bool showHelp) => new()
    {
        PortName = PortName,
        BaudRate = BaudRate,
        PollIntervalMs = PollIntervalMs,
        ArduinoResetDelayMs = ArduinoResetDelayMs,
        NoResponseWarningMs = NoResponseWarningMs,
        ShowHelp = showHelp
    };
}

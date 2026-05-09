using System.Globalization;
using System.IO.Ports;
using System.Text;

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
const string KeyboardHelp = "Words: a=blink LED 10s with 500ms on, b=blink LED 1s, c=blink LED 2s with 500ms on, f=LED off, h=help, o=LED on, p=stop polling, q=quit, r=read once, s=start polling, t=LED toggle";
const int FastBlinkIntervalMs = 1000;
const int SlowBlinkOnMs = 500;
const int SlowBlinkOffMs = 9500;
const int PulseBlinkOnMs = 500;
const int PulseBlinkOffMs = 1500;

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
    Console.WriteLine(KeyboardHelp);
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
                Console.WriteLine($"Photocell: {photocellValue}");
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
        if (state.BlinkingEnabled)
        {
            state.LedIsOn = !state.LedIsOn;
            SendCommand(serialPort, state.LedIsOn ? "LED ON" : "LED OFF");
            Console.WriteLine($"Alone time: {FormatDuration(state.AloneTimeElapsed)}");
        }

        var waitMs = state.BlinkingEnabled
            ? (state.LedIsOn ? state.BlinkOnDurationMs : state.BlinkOffDurationMs)
            : 100;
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
                state.LedIsOn = true;
                SendCommand(serialPort, "LED ON");
                break;
            case ConsoleKey.F:
                state.StopBlinking();
                state.LedIsOn = false;
                SendCommand(serialPort, "LED OFF");
                break;
            case ConsoleKey.T:
                state.StopBlinking();
                state.LedIsOn = !state.LedIsOn;
                SendCommand(serialPort, state.LedIsOn ? "LED ON" : "LED OFF");
                break;
            case ConsoleKey.B:
                state.StartBlinking(FastBlinkIntervalMs, FastBlinkIntervalMs);
                Console.WriteLine("Blinking started at 1-second intervals.");
                break;
            case ConsoleKey.A:
                state.StartBlinking(SlowBlinkOnMs, SlowBlinkOffMs);
                Console.WriteLine("Blinking started with a 10-second cycle and 500 ms on-time.");
                break;
            case ConsoleKey.C:
                state.StartBlinking(PulseBlinkOnMs, PulseBlinkOffMs);
                Console.WriteLine("Blinking started with a 2-second cycle and 500 ms on-time.");
                break;
            case ConsoleKey.S:
                state.PollingEnabled = true;
                Console.WriteLine("Polling started.");
                break;
            case ConsoleKey.P:
                state.PollingEnabled = false;
                Console.WriteLine("Polling stopped.");
                break;
            case ConsoleKey.R:
                SendReadCommand(serialPort, state);
                break;
            case ConsoleKey.H:
                Console.WriteLine(KeyboardHelp);
                break;
            case ConsoleKey.Q:
                return;
        }
    }
}

void SendReadCommand(SerialPort serialPort, AppState state)
{
    state.MarkPhotocellRequest();
    SendCommand(serialPort, "READ");
}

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
    public bool LedIsOn { get; set; }
    public bool BlinkingEnabled { get; set; }
    public int BlinkOnDurationMs { get; set; } = 1000;
    public int BlinkOffDurationMs { get; set; } = 1000;
    public int? LastPhotocellValue { get; set; }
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

    public void StartBlinking(int blinkOnDurationMs, int blinkOffDurationMs)
    {
        BlinkingEnabled = true;
        BlinkOnDurationMs = blinkOnDurationMs;
        BlinkOffDurationMs = blinkOffDurationMs;
        BlinkStartedAt = DateTimeOffset.UtcNow;
        LedIsOn = false;
    }

    public void StopBlinking()
    {
        BlinkingEnabled = false;
        BlinkStartedAt = null;
    }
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

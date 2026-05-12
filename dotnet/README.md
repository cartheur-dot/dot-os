# Arduino Serial Console

This console app opens an Arduino serial port, polls the photocell value, and prints the current reading to the terminal.

## Run

```bash
dotnet run -- --port /dev/ttyACM0 --baud 115200
```

```bash
dotnet run -- --port COM8 --baud 115200
```

Optional flags:

- `--poll-ms 250` to change how often the app sends `READ`
- `--reset-delay-ms 2000` to wait for boards that reset when the port opens
- `--no-response-ms 3000` to control when the app warns that the Arduino is not replying

Command words while running:

- `a` starts a ten-second blink cycle with a 500 ms on period
- `b` keeps the `D11` blink and adds a timed variable overlay on the mood light
- `c` starts a two-second blink cycle with a 500 ms on period
- `d` starts a five-second blink cycle with two pulses and sparkle during off time
- `e` runs the mood light cascade from `D10` to `D3`
- `f` turns the LED off
- `g` runs the happy mood-light stream
- `h` prints the help line again
- `j` runs the sad mood-light stream
- `k` runs the despondent mood-light stream
- `l` runs the angry mood-light stream
- `m` runs the meditative mood-light glow
- `o` turns the LED on
- `p` starts periodic photocell polling
- `q` exits
- `r` requests an immediate photocell reading
- `s` stops periodic photocell polling
- `t` toggles the LED state

## Serial Protocol

The app sends these commands:

- `READ`
- `LED ON`
- `LED OFF`
- `OVERLAY VARIABLE ON`
- `OVERLAY VARIABLE OFF`
- `OVERLAY SPARKLE ON`
- `OVERLAY SPARKLE OFF`
- `MOOD`
- `MOOD HAPPY`
- `MOOD SAD`
- `MOOD DESPONDENT`
- `MOOD ANGRY`
- `MOOD MEDITATIVE`

The app accepts photocell readings as either a plain integer line or one of:

- `LIGHT:<value>`
- `PHOTO:<value>`
- `PHOTOCELL:<value>`
- `VALUE:<value>`

## Example Arduino Sketch

See [arduino/PhotocellLedSerial/PhotocellLedSerial.ino](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/dotnet/arduino/PhotocellLedSerial/PhotocellLedSerial.ino:1).
The board needs that sketch, or equivalent firmware using the same protocol, or the console app will connect but receive no readings.

## Nano Every Wiring

This sketch assumes a standard photocell voltage divider on `A0`:

- One leg of the photocell to `5V`
- The other photocell leg to `A0`
- A `10k` resistor from `A0` to `GND`

That makes `A0` the midpoint of the divider.

The LED control uses digital pin `D11`.

Wire the LED like this:

- `D11` -> `220 ohm` resistor -> LED anode
- LED cathode -> `GND`

## Mood Light Wiring

The mood light uses eight LEDs on `D10` through `D3`.

- `D10` -> `220 ohm` resistor -> LED anode
- `D9` -> `220 ohm` resistor -> LED anode
- `D8` -> `220 ohm` resistor -> LED anode
- `D7` -> `220 ohm` resistor -> LED anode
- `D6` -> `220 ohm` resistor -> LED anode
- `D5` -> `220 ohm` resistor -> LED anode
- `D4` -> `220 ohm` resistor -> LED anode
- `D3` -> `220 ohm` resistor -> LED anode
- Each LED cathode -> `GND`

## Mood Effects

- `MOOD` runs a single forward cascade from `D10` to `D3`
- `OVERLAY VARIABLE ON/OFF` attaches a changing-width mood-strip animation to the `b` blink timing
- `OVERLAY SPARKLE ON/OFF` attaches a sparkle pattern to the `d` off phases
- `MOOD HAPPY` runs a fast bouncing stream
- `MOOD SAD` runs a slow falling stream
- `MOOD DESPONDENT` runs a sparse slow stream with a long dark pause
- `MOOD ANGRY` runs rapid sweeps with flash bursts
- `MOOD MEDITATIVE` runs a slow ambient PWM glow

## PWM Note

The meditative glow uses hardware PWM on the PWM-capable mood pins in this range: `D10`, `D9`, `D6`, `D5`, and `D3`.
Pins `D8`, `D7`, and `D4` stay dark during that effect because they are not used for true PWM in this setup.

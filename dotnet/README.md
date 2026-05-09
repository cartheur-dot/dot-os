# Arduino Serial Console

This console app opens an Arduino serial port, polls the photocell value, and prints the current reading to the terminal.

## Run

```bash
dotnet run -- --port /dev/ttyACM0 --baud 115200
```

Optional flags:

- `--poll-ms 250` to change how often the app sends `READ`
- `--reset-delay-ms 2000` to wait for boards that reset when the port opens
- `--no-response-ms 3000` to control when the app warns that the Arduino is not replying

Keyboard commands while running:

- `o` turns the LED on
- `f` turns the LED off
- `t` toggles the LED state
- `s` starts periodic photocell polling
- `p` stops periodic photocell polling
- `r` requests an immediate photocell reading
- `h` prints the keyboard help line again
- `q` exits

## Serial Protocol

The app sends these commands:

- `READ`
- `LED ON`
- `LED OFF`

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

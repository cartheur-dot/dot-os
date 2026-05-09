# Dot-OS Architecture

`dot-os/dotnet` is a serial console runtime that acts as the host-side control layer for an Arduino-based light and sensor device. The .NET app owns user interaction, command dispatch, reporting, some timing and state logic, and mood selection. The Arduino sketch is mostly a renderer and sensor endpoint.

## Top-Level Role

The app in [Program.cs](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/dotnet/Program.cs:1) does five jobs:

- Opens and manages the serial connection to the Arduino.
- Accepts one-letter "word" commands from the terminal.
- Sends command strings to the Arduino over serial.
- Tracks local runtime state such as LED state, polling state, blink state, and selected mood.
- Formats console output for readings, reports, and status.

The Arduino sketch in [arduino/PhotocellLedSerial/PhotocellLedSerial.ino](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/dotnet/arduino/PhotocellLedSerial/PhotocellLedSerial.ino:1) does four jobs:

- Reads serial commands.
- Reads the photocell on `A0`.
- Drives the single LED on `D11`.
- Drives the mood light LED array on `D10` through `D3`.

## Host/App Structure

The .NET app is a single-process console program with several concurrent loops:

- `ReadLoop`
  - Blocks on serial input.
  - Parses photocell values and LED acknowledgements.
  - Prints normal sensor output.
  - Completes the special `r` manual report flow.

- `PollLoop`
  - Periodically sends `READ` when polling is enabled.
  - Polling is controlled by terminal words.

- `BlinkLoop`
  - Owns host-side blink timing for the `D11` LED.
  - Sends alternating `LED ON` / `LED OFF` commands.
  - Prints `Alone time` while blink modes are active.

- `MonitorLoop`
  - Detects missing photocell replies after a `READ`.
  - Emits timeout warnings if the Arduino does not answer.

- `KeyboardLoop`
  - Reads terminal keypresses.
  - Maps words to behaviors and serial commands.

These loops share one in-memory state object, `AppState`, which is the core host-side state container.

## State Model

`AppState` currently tracks:

- `LedIsOn`
- `BlinkingEnabled`
- blink sequence and phase index
- `LastPhotocellValue`
- `PendingManualReport`
- `CurrentMood`
- `PollingEnabled`
- request timeout bookkeeping

This is important for a future Forth refactor: the current architecture is stateful and event-driven, not purely command/response.

## Serial Protocol

The protocol is plain-text line-based ASCII.

Host to Arduino:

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

Arduino to host:

- `PHOTOCELL:<value>`
- `LED:ON`
- `LED:OFF`
- `READY`
- mood acknowledgements such as `MOOD:OK`, `MOOD:HAPPY:OK`
- overlay acknowledgements
- `ERR:<command>`

The app accepts a few alternate photocell prefixes, but the sketch uses `PHOTOCELL:`.

## User-Facing Word Layer

The terminal UI is a host-side word interface. At the time of writing:

- `a`
  - D11 blink, 10-second cycle, 500 ms on
- `b`
  - D11 blink, 1 second on / 1 second off
  - also enables a variable overlay on the mood strip
- `c`
  - D11 blink, 2-second cycle, 500 ms on
- `d`
  - D11 blink, 5-second cycle, two pulses
  - also enables sparkle on mood-strip off phases
- `e`
  - mood strip cascade
- `f`
  - LED off
- `g`
  - happy mood
- `h`
  - print help
- `j`
  - sad mood
- `k`
  - despondent mood
- `l`
  - angry mood
- `m`
  - meditative PWM glow
- `o`
  - LED on
- `p`
  - start photocell polling
- `q`
  - quit
- `r`
  - request single report
- `s`
  - stop polling
- `t`
  - LED toggle

The app is not just forwarding these blindly. Some words mutate host state, some start local timing loops, and some issue direct rendering commands.

## Division Of Responsibility

Current split:

Host app owns:

- terminal interface
- serial session lifecycle
- polling schedule
- manual report formatting
- light intensity percentage calculation
- blink timing for D11
- mood selection state
- overlay enable/disable policy

Arduino owns:

- raw photocell read
- physical pin writes
- mood-strip rendering algorithms
- overlay rendering behavior
- acknowledgement strings

This split is useful but uneven. The host owns semantics, but the Arduino still owns most visual implementations.

## Manual Report Path

`r` is a special case and shows how the app composes asynchronous data:

1. Host stores a pending report record with timestamp and current LED state.
2. Host sends `READ`.
3. Arduino returns `PHOTOCELL:<value>`.
4. Host prints a grouped report:
   - photocell value
   - light intensity percentage
   - LED state
   - timestamp
   - dashed separator

This is one of the clearest examples of host-side orchestration.

## Light Intensity Model

The app currently normalizes photocell readings against a fixed conceptual scale:

- `0` = pitch dark
- `1000` = midday sun

It reports:

- `light intensity % = clamp(reading / 1000, 0..1) * 100`

This is not calibrated from hardware characteristics; it is a chosen semantic scale.

## Blink Architecture

The D11 LED blink logic is host-driven, not Arduino-driven.

The app stores blink sequences as arrays of `BlinkStep`:

- target LED state
- duration in milliseconds

Examples:

- `a`: one short on, long off
- `b`: on/off equal cycle
- `d`: two on pulses plus long off

This is likely a good candidate for Forth refactoring because it is already sequence-oriented.

## Mood Light Architecture

There are two mood-strip mechanisms:

- direct mood commands
  - `MOOD`, `MOOD HAPPY`, etc.
- overlays
  - variable overlay for `b`
  - sparkle overlay for `d`

The mood strip on `D10..D3` is therefore being used in two modes:

- standalone renderer
- companion visual tied to D11 blink phases

This is an important architectural detail: the strip is not just a separate subsystem, it is partially coupled to the single LED state machine.

## PWM Constraint

`MOOD MEDITATIVE` uses PWM, but only on PWM-capable pins in the strip:

- `D10`, `D9`, `D6`, `D5`, `D3`

Pins `D8`, `D7`, and `D4` are not used for true PWM in that effect. So the mood array is logically eight LEDs, but some effects are pin-capability dependent.

## Why This Matters For A Forth Refactor

If this is being rewritten in Forth, the important architectural units are:

- command parser
- shared state record
- timed tasks
- serial protocol encoder and decoder
- report formatter
- D11 blink sequencer
- mood-strip renderer
- overlay renderer

A sensible Forth decomposition would likely separate:

- host semantics
- timing words
- protocol words
- pin and render words
- mood words
- report words

The major design question is whether Forth will replace:

- only the host logic, or
- host and Arduino logic, or
- unify both into a more word-oriented control model

## Recommended Refactor Direction

If the goal is a cleaner Forth system, the best next step is to make the architecture more uniform before porting:

- Represent every blink and mood behavior as explicit sequences or effect descriptors.
- Reduce ad hoc special cases in `KeyboardLoop`.
- Make overlays and moods use one shared effect model.
- Keep the Arduino side as a simple renderer, or move all timing and render control into one place consistently.

That would make the Forth port much less about untangling mixed responsibilities and more about expressing a coherent control language.

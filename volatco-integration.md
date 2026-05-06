## Volatco Integration Contract

This document defines the boundary between `dot-os` and other repositories in the Volatco GitHub organization.

The point of the contract is not abstraction for its own sake. The point is to let `dot-os` evolve internally while still remaining consumable by external Volatco systems.

## Role Of dot-os

`dot-os` owns:

- the `dot` behavior model
- the local state transition logic
- mood classification rules
- simulator-backed validation scenarios
- hardware adaptation points specific to `dot`

`dot-os` does not need to own:

- organization-wide message buses
- fleet coordination
- shared hardware abstraction unrelated to `dot`
- external orchestration or deployment systems

## Inputs

The current behavior scaffold assumes two primary inputs:

- `touch`
- `motion`

Minimum input contract:

- each input is a numeric sample
- each sample has an arrival order or timestamp
- the integration layer delivers samples frequently enough for coherence checks to be meaningful

Current Forth entrypoints:

- `N01-TOUCH-ISR ( N -- )`
- `N03-MOTION-ISR ( N -- )`

If Volatco transports these events over another process or device boundary, the transport should preserve:

- source channel
- sample value
- event ordering

## Update Model

The behavior loop is advanced through `DOT-STEP`.

Minimum execution assumptions:

- input events update shared state
- the step function runs on a predictable cadence
- the cadence is stable enough for coherence and threshold tuning to stay valid

If another Volatco repo hosts the scheduler, it should treat `dot-os` as a stateful component with explicit tick advancement rather than as a purely stateless RPC surface.

## Outputs

The current behavior model exposes three states:

- `CALM`
- `COMFORT`
- `ALERT`

The current Forth output hooks are:

- `LED-SLOW-PULSE`
- `LED-FAST-BLINK`
- `LED-DOUBLE-PULSE`
- `BEEP-SHORT`
- `BEEP-SOFT`

External Volatco consumers should not depend on the exact LED or buzzer routine names. They should depend on the semantic output state:

- calm response
- comfort response
- alert response

That keeps the contract stable if the physical embodiment changes.

## Observability

At minimum, the integration surface should expose or log:

- `U`
- `X`
- `Y`
- `CAUSE-OK`
- `MOOD`
- `COHERENCE-FAILS`
- step count or event count

This is enough to compare simulator output against integrated hardware runs.

## Recommended Cross-Repo API Shape

If Volatco creates a separate integration repo or adapter layer, the smallest useful API is:

1. `push_touch(sample, event_id_or_timestamp)`
2. `push_motion(sample, event_id_or_timestamp)`
3. `step()`
4. `read_state()`
5. `read_output()`

Equivalent message-based forms are fine if they preserve the same semantics.

## Source Of Truth

Until a shared protocol is frozen elsewhere in the organization:

- behavior truth lives in `code/ops-00/*.f`
- simulation truth lives in `code/ops-00/simulate_dot.py`
- integration truth lives in this document

If one of those changes, the others should be updated in the same change set.

## Near-Term Integration Tasks

1. Freeze the names and units used for touch and motion samples.
2. Decide whether ordering is represented by sequence numbers, timestamps, or both.
3. Define the scheduler ownership boundary.
4. Map semantic outputs onto the first Volatco-controlled hardware target.
5. Add one cross-repo smoke test that proves the contract still works.

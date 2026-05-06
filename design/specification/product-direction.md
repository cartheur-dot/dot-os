## Product Direction

This document preserves the earlier product-direction material that originally lived in the top-level README.

It is kept as background context rather than as the main repository entrypoint because `dot-os` now needs to present a clear integration surface for the Volatco GitHub organization.

## Design Paradigm

Combining Emotional Toys' artificial-animal direction with GreenArrays' GA144 multi-computer chip suggests a low-power interactive companion built around responsiveness, embodiment, and low-cost experimentation.

The motivating idea is a small plush or animal-like device that reacts to touch, motion, and eventually richer signals in a way that feels legible and emotionally present rather than mechanically scripted.

The original argument for this direction had four parts:

1. High impact: companionship and emotionally legible responses are meaningful in homes, schools, care settings, and educational environments.
2. Hardware fit: the GA144 offers unusual parallelism and power efficiency for small reactive systems.
3. Low-cost prototyping: off-the-shelf sensors, simple outputs, and 3D-printed embodiment make early experiments financially manageable.
4. Execution challenge: the architecture is promising, but the programming model and memory limits require deliberate simplification.

## Earlier Prototype Framing

The previous plan emphasized a low-cost prototype for an emotion-recognizing toy:

- a GA144-based behavior core
- simple touch or motion sensing
- basic outputs such as LEDs, sound, or small actuators
- a plush or other soft embodiment

The practical aim was to validate whether a small number of signals could produce a convincing sense of state and response before more expensive embodiment work.

## Cost Direction

The earlier notes framed the cheapest path as:

- minimal GA144 hardware or evaluation setup
- one or two low-cost sensors
- simple light or audio output
- reused or 3D-printed housing

That material is still useful as rough directional thinking, but it should be treated as exploratory rather than as a committed budget or sourcing plan.

## Constraints

The same constraints still apply:

- limited per-core memory on the GA144
- unusual tooling and development workflow
- need for aggressive simplification in sensing and state logic
- need to prove a compelling interaction before scaling the system outward

## What Survives Into The Current Repo

The high-level product idea still informs the current implementation:

- touch and motion as primary early signals
- simple internal state rather than heavyweight AI
- clear participant-facing modes such as calm, comfort, and alert
- simulator-first development before hardware commitment

## Current Interpretation

For the present repo, the useful interpretation of the old plan is narrower:

- build a convincing embodied behavior loop
- make the loop testable in simulation
- bind it to hardware incrementally
- expose the result through a stable interface that other Volatco repositories can consume

That is the part of the original plan that should remain operational.

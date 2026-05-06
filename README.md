## dot-os

`dot-os` is the behavior and prototyping repo for `dot`, a small artificial animal project intended to live within the Volatco GitHub organization.

This repository is not a general application. It is the project surface for:

- behavior modeling for `dot`
- GA144 / F18A control scaffolds in Forth
- simulator-backed validation in Python
- circuit, manufacturing, and physical design references

![dot](/images/dot.jpg)

## Position In Volatco

Within the Volatco organization, this repo should be treated as the `dot` behavior and embodiment source of truth.

What belongs here:

- behavior model and mood logic
- simulator and validation scenarios
- hardware-facing Forth scaffolds for `dot`
- physical design notes specific to `dot`

What should live in separate Volatco repos:

- shared robotics infrastructure
- common transport or messaging layers
- reusable deployment tooling
- organization-wide documentation that is not `dot`-specific

The practical goal is simple: keep `dot-os` focused enough that another Volatco repo can consume it through a stable interface instead of depending on private assumptions.

## Current State

The repo currently contains two serious assets:

1. A compact behavior pipeline expressed as small Forth units in [code/ops-00](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/code/ops-00).
2. A Python simulator that mirrors the intended behavior loop and gives a fast way to validate mood transitions before hardware integration.

The implementation is still scaffold-level. Many hardware words are intentionally stubbed and must be bound to real board-specific I/O during integration.

## Repo Layout

- [code/ops-00](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/code/ops-00): active behavior scaffold, simulator, settings, and test harnesses
- [code/modules](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/code/modules): supporting Forth modules
- [design/four-bit](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/design/four-bit): TTL-era circuit exploration, KiCad files, prints, and datasheets
- [design/specification](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/design/specification): product and manufacturing-facing notes
- [doc](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/doc): reference material
- [images](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/images): visual assets and reference figures
- [ProjectNotes.txt](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/ProjectNotes.txt): working journal

## Active Behavior Stack

The active behavior path is in [code/ops-00](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/code/ops-00):

- [MASTER_DOT_DEMO.f](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/code/ops-00/MASTER_DOT_DEMO.f): shared state and step order
- [N01_TOUCH.f](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/code/ops-00/N01_TOUCH.f): touch input edge-node skeleton
- [N03_MOTION.f](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/code/ops-00/N03_MOTION.f): motion input edge-node skeleton
- [N20_LINEAR.f](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/code/ops-00/N20_LINEAR.f): weighted input and linear state update
- [N30_CAUSAL.f](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/code/ops-00/N30_CAUSAL.f): causal validation logic
- [N40_OUTPUT.f](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/code/ops-00/N40_OUTPUT.f): mood selection and output routing
- [simulate_dot.py](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/code/ops-00/simulate_dot.py): simulator for the same behavior loop

Conceptually, the system does this:

1. Accept touch and motion samples.
2. Build a combined internal input `U`.
3. Advance linear state variables.
4. Check whether the change is causally meaningful.
5. Route the state into `CALM`, `COMFORT`, or `ALERT`.

## Local Validation

Use the simulator first. The fastest working commands are:

```bash
python3 code/ops-00/simulate_dot.py --mode simulate --settings code/ops-00/sim_settings.json --pattern mix --steps 20
python3 code/ops-00/simulate_dot.py --mode suite --settings code/ops-00/sim_settings_behaviors.json --steps 60
python3 code/ops-00/visual_response_test.py
python3 code/ops-00/test_behaviors.py
```

The suite and helper scripts depend on `sim_settings_behaviors.json`. The baseline `sim_settings.json` does not define the probe patterns used by the behavior tests.

## Integration Boundary

Volatco integration should be done against a small, explicit contract:

- input events: touch and motion samples, plus event timing
- update cadence: how often `DOT-STEP` or its equivalent is driven
- output surface: calm, comfort, alert, and any mapped LED/audio/actuator commands
- observability: `U`, `X`, `Y`, `CAUSE-OK`, `MOOD`, and coherence failures

The contract draft for cross-repo use is in [volatco-integration.md](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/volatco-integration.md).

## Immediate Priorities

- bind the Forth stubs to real I/O on the target hardware
- freeze the event and output contract used by Volatco-side consumers
- decide which parts of the simulator become shared validation tooling
- reduce exploratory documentation that is no longer part of the active integration path

## Notes

Some folders are exploratory or archival rather than production-ready. That is acceptable, but the active path should remain centered on `code/ops-00` and the integration contract used across the Volatco organization.

Background product direction and earlier planning notes are preserved in [design/specification/product-direction.md](/home/cartheur/ame/aiventure/aiventure-github/cartheur-dot/dot-os/design/specification/product-direction.md).

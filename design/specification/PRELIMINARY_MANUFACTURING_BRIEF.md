# Preliminary Manufacturing Expectation Brief

## 1) Preliminary Product Description

**Working name:** Dot (desk-scale interactive companion)

Dot is a compact, battery-powered desktop object designed to provide subtle attention cues and gentle reflection support without creating overstimulation. The interaction model is intentionally low-intensity and non-intrusive, with soft sensory outputs and simple input sensing.

### Intended Core Behavior
- Detect ambient light changes through light-receptive eyes (photocell-based sensing).
- Produce short, soft vocalizations for simple state feedback.
- Provide gentle haptic feedback through vibration motors.
- Operate as a portable unit with an internal 18350 rechargeable battery.
- Recharge wirelessly when placed on a separate cradle.

### Preliminary System Architecture
- **Inputs:** Photocell(s) for ambient light detection.
- **Outputs:** Mini speaker/buzzer for vocalization, 1-2 vibration motors for haptics.
- **Power:** Internal 18350 Li-ion battery with BMS/protection.
- **Charging:** Inductive charging receiver in main unit; matching transmitter in external cradle.
- **Control:** Low-power MCU managing sensing, behavior timing, feedback intensity, and power states.

### Industrial and UX Intent (Early)
- Small desktop footprint and stable resting form.
- Quiet, calm interaction profile (no harsh light/sound patterns).
- Behavior should feel supportive and ambient, not alarm-like.

## 2) Hardware Architecture Constraints (Non-BoM)

- Main compute is a **plug-in brain module** with fixed envelope: **40 mm x 40 mm x 20 mm**.
- Brain module contains **GA144 + NOR flash + SRAM** and interfaces to body through receptacle connectors.
- Body must support photocell input, soft vocalization output, vibration output, 18350 battery operation, and wireless charging receiver path.
- Charging cradle must provide wireless transmitter path and repeatable physical alignment behavior.
- Brain module should remain replaceable/serviceable without disrupting outer shell assembly.

### BoM Ownership
- Canonical tabular BoM is maintained only in `design/specification/RFQ_DRAFT_PARTNER_QUOTE_REQUEST.md`.
- This brief intentionally stays focused on product definition, scope limits, and complexity/risk framing.

## 3) Scope Limitation (Preliminary)

This section defines what is currently **in scope** versus **explicitly out of scope** for early manufacturing feasibility.

### In Scope
- Feasibility for a consumer-style enclosure and cradle pair.
- Electronics integration for: photocell input, vocalization output, vibration output, battery power, and wireless charging.
- Preliminary DFM review for enclosure assembly, component placement, and serviceability.
- Prototype-level firmware sufficient to demonstrate baseline behaviors.
- Early BOM and manufacturing cost envelope (prototype and pilot-level assumptions).

### Out of Scope (for this phase)
- Final industrial design surfacing (CMF, premium finish classes, texture lock).
- Advanced interactive behavior tuning or long-term behavioral content system.
- Mobile app, cloud connectivity, BLE pairing workflows, OTA updates.
- Production tooling release (hard-tool signoff) and mass-production launch plan.
- Full certification execution (FCC/CE/UN38.3/etc.); only certification-risk identification is expected.
- Durability qualification beyond limited bench/functional checks.

### Open Specification Items (must be resolved before finite manufacturing spec)
- Target dimensions, weight, and external material selections.
- Acoustic targets (max dB, tonal profile, speaker type).
- Haptic targets (vibration amplitude, duty limits, noise constraints).
- Battery runtime target and charge-time requirement.
- Wireless charging standard/approach and alignment tolerance requirements.
- Environmental and safety operating limits.

## 4) Preliminary Complexity Measure

**Overall complexity rating:** **Medium** (estimated **6.5/10**)

### Complexity Drivers
- **Power subsystem coupling:** 18350 battery + protection + charging + runtime constraints.
- **Wireless charging integration:** Coil placement, thermal behavior, and cradle alignment sensitivity.
- **Multimodal outputs in small volume:** Balancing sound and vibration while controlling resonance/noise.
- **Behavior quality requirements:** “Gentle, non-overstimulating” UX requires careful calibration and validation.
- **Enclosure constraints:** Mechanical packaging tradeoffs between size, battery, coil, motor isolation, and acoustics.

### Complexity Reducers
- Sensor and output stack is relatively simple (photocell + basic audio + vibration).
- No required connectivity stack in this phase.
- Narrow feature scope allows focused prototype-to-pilot path.

### Preliminary Risk Index (for partner planning)
- **Technical integration risk:** Medium
- **DFM risk:** Medium
- **Regulatory/certification risk (eventual):** Medium
- **Schedule risk (prototype phase):** Low-Medium

### Suggested Manufacturing Expectation (Early)
- Expect **2-3 prototype iterations** before pilot-ready freeze.
- Prioritize early EVT builds focused on:
  - charging reliability and thermal profile,
  - perceived audio/haptic comfort,
  - enclosure resonance and assembly robustness.

## Assumptions
- Product remains offline/local-only in initial manufacturing phase.
- Target use is indoor desk environments.
- Separate charging cradle is mandatory and included in feasibility planning.

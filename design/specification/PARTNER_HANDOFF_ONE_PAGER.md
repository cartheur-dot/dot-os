# Dot Partner Handoff (One-Page)

## Product Snapshot
**Dot** is a desk-scale, battery-powered interactive object designed for subtle attention cues and low-intensity reflection support. The product intent is calm, non-intrusive feedback for indoor desktop use.

## What It Must Do (Phase 1)
- Sense ambient light via photocell-based “eyes”.
- Deliver soft vocalization cues.
- Deliver gentle haptic cues via vibration motors.
- Run on internal 18350 rechargeable Li-ion battery.
- Recharge through a separate wireless charging cradle.

## Key Architecture Constraints
- Plug-in brain module envelope: **40 mm x 40 mm x 20 mm**.
- Brain module includes **GA144 + NOR flash + SRAM** and mates into body-side connectors.
- Device remains a two-part system: main body (battery-powered) + dedicated wireless charging cradle.

## BoM Reference
- Detailed tabular BoM is centralized in `design/specification/RFQ_DRAFT_PARTNER_QUOTE_REQUEST.md`.
- This one-page document is intentionally kept discussion-focused.

## Scope For Manufacturing Partner
### In Scope (Now)
- Feasibility and integration of electronics + enclosure + cradle.
- DFM-oriented prototype builds (EVT focus).
- Preliminary BOM and pilot-level unit-cost envelope.
- Basic firmware implementation for core interactions and power states.
- Risk identification for certification path (not full certification execution).

### Out of Scope (Now)
- Final CMF and premium finish lock.
- Mobile app, connectivity stack, OTA, cloud services.
- Full production tooling release and MP ramp.
- Final reliability program and full compliance testing campaign.

## Complexity & Risk Signal
**Preliminary complexity:** **Medium (6.5/10)**

### Primary Complexity Drivers
- Wireless charging alignment, thermal behavior, and cradle/device coupling.
- Tight packaging of battery, coil, motors, and acoustic elements.
- Tuning haptic/acoustic output to remain gentle and non-overstimulating.

### Risk View (Early)
- Technical integration risk: Medium
- DFM/assembly risk: Medium
- Schedule risk (prototype phase): Low-Medium

## Planning Expectation
- Anticipate **2-3 hardware prototype iterations** before pilot-ready freeze.
- Recommend early checkpoints on:
  - charging reliability + thermal profile,
  - perceived comfort of audio/haptics,
  - enclosure resonance and assembly repeatability.

## Required Inputs To Finalize Finite Manufacturing Spec
- Target size/weight envelope.
- Runtime and charge-time targets.
- Acoustic and haptic performance limits.
- Charging alignment tolerance and user-placement assumptions.
- Material and safety/environment constraints.

## Commercial Assumptions (For Early Quoting)
- Offline/local product (no connectivity in Phase 1).
- Indoor desk use case.
- Device + dedicated cradle shipped as a combined system.

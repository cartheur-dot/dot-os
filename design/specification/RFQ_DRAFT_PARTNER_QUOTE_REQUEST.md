# Dot Manufacturing Quote Request (RFQ Draft)

## 1) Program Overview
**Product:** Dot (desk-scale interactive companion)  
**Configuration:** Main device + dedicated wireless charging cradle  
**Phase:** Prototype-to-pilot planning (pre-production)

Dot is intended to provide subtle attention cues through ambient light sensing, soft vocalization, and gentle haptic feedback, while minimizing overstimulation.

## 2) Requested Supplier Response
Please provide a preliminary quote package covering:
- Engineering feasibility and integration approach.
- Prototype build plan (EVT-focused).
- Preliminary BOM estimate and cost-down levers.
- Tooling/NRE estimate and assumptions.
- Lead-time estimate by phase.
- Key technical and schedule risks.

## 3) Product Requirements (Current)
### Core Functions
- Ambient light sensing via photocell-based eyes.
- Soft vocalization output.
- Gentle vibration motor output.
- Internal 18350 rechargeable Li-ion battery.
- Wireless charging via separate cradle.

### Early Constraints
- Indoor desktop usage.
- Calm interaction profile (non-alarm-like behavior).
- Offline/local-only operation in Phase 1 (no app/connectivity).

### Required Parts Baseline (Quote Against This Architecture)
- **Brain module (plug-in):** 40 mm x 40 mm x 20 mm PCB with 1x GA144, NOR flash, SRAM, and receptacle connectors.
- **Body electronics:** 18350 battery path, 1-2 photocells, speaker/transducer, 1-2 vibration motors, wireless receiver coil + receiver electronics.
- **Body interconnects:** mating headers/connectors for brain module and internal harness/FPC.
- **Cradle electronics:** wireless transmitter coil + controller, external power input, protection/power conditioning.
- **Mechanical set:** internal frame/chassis, soft outer shell interfaces, cradle alignment features, retention hardware.
- **Pilot fixtures:** programming/test jig for brain module and end-of-line functional test fixture.

### Supplier BOM Table (Required Response Format)
Please submit BOM in this exact column format.

| Qty | Description | Preferred MPN | Alt MPN | Owner | Risk |
|---|---|---|---|---|---|
| 1 | Brain module PCB, 40x40x20 mm envelope | TBD | TBD | Client | Med |
| 1 | GA144 processor | TBD | TBD | Client | Med |
| 1 | NOR flash | TBD | TBD | Client | Med |
| 1 | SRAM | TBD | TBD | Client | Med |
| 1 set | Brain/body mating connector set | TBD | TBD | Shared | Med |
| 1 | 18350 Li-ion cell | TBD | TBD | Supplier | High |
| 1 | Battery protection/BMS path | TBD | TBD | Shared | High |
| 1-2 | Photocell (LDR), eye channels | TBD | TBD | Supplier | Low |
| 1 | Speaker/transducer | TBD | TBD | Supplier | Med |
| 1-2 | Vibration motor(s) | TBD | TBD | Supplier | Med |
| 1 | Device receiver coil + RX electronics | TBD | TBD | Shared | High |
| 1 | Cradle transmitter coil + TX electronics | TBD | TBD | Supplier | High |
| 1 | Cradle external power input connector | TBD | TBD | Supplier | Med |
| 1 set | Internal harness/FPC | TBD | TBD | Supplier | Med |
| 1 set | Internal frame/chassis + plush interfaces | TBD | TBD | Supplier | Med |
| 1 set | Pilot fixtures (program + EOL test) | TBD | TBD | Supplier | Med |

## 4) Scope Definition For Quoting
### In Scope
- Electronics + mechanical integration feasibility.
- Device and cradle architecture proposal.
- DFM review for early prototype/pilot path.
- Prototype firmware for baseline behavior demonstration.
- Preliminary certification-risk assessment.

### Out of Scope
- Final CMF lock.
- Mobile app/cloud/BLE stack.
- Full regulatory testing campaign.
- Mass-production tooling release and MP ramp execution.

## 5) Commercial Inputs (Placeholders)
Please quote against the following placeholders and include alternatives where appropriate.

- Target annual volume (Year 1): `[TBD units]`
- MOQ expectation: `[TBD units]`
- Target ex-works unit cost at pilot: `[TBD currency/unit]`
- Target ex-works unit cost at volume: `[TBD currency/unit]`
- Tooling budget ceiling (non-recurring): `[TBD currency]`
- NRE budget ceiling: `[TBD currency]`
- Preferred Incoterm: `[TBD]`
- Preferred factory region: `[TBD]`

## 6) Lead-Time Request (Please Fill)
Please provide estimated timing (calendar weeks):
- DFM + design review: `[supplier input]`
- EVT prototype build: `[supplier input]`
- Iteration cycle per spin: `[supplier input]`
- Pilot build readiness: `[supplier input]`
- Tool fabrication (if applicable): `[supplier input]`
- Long-lead components risk list: `[supplier input]`

## 7) Cost Breakdown Request
Please separate costs as follows:
- Unit BOM (device)
- Unit BOM (cradle)
- Assembly/test cost per unit
- Packaging cost per unit
- Yield assumptions
- Scrap/rework assumptions
- NRE line items
- Tooling line items

## 8) Technical Clarifications Needed From Supplier
Please include recommendations and assumptions for:
- Wireless charging architecture, alignment tolerance, and thermal behavior.
- Battery protection/charging strategy for 18350 cells.
- Acoustic/haptic tuning approach in compact enclosure.
- Assembly method and serviceability considerations.
- Expected reliability risks at prototype stage.
- Brain-module replacement/service approach via plug-in connector strategy.

## 9) Supplier Deliverables
Please return:
- Quotation sheet with assumptions clearly stated.
- Preliminary BOM with major components and alternates.
- High-level block diagram/mechanical stack proposal.
- Program schedule with critical path.
- Top 5 technical risks with mitigation suggestions.

## 10) Decision Criteria (Internal)
Submissions will be evaluated on:
- Technical feasibility confidence.
- Cost transparency and realism.
- Schedule credibility.
- Risk identification quality.
- Ability to support iterative prototype cycles.

---
**Document status:** Draft RFQ template for partner outreach.  
**Prepared date:** 2026-04-07

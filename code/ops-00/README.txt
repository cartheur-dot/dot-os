Dot Demo Skeletons (GA144 / F18A)

Files
- MASTER_DOT_DEMO.f
- N01_TOUCH.f
- N03_MOTION.f
- N20_LINEAR.f
- N30_CAUSAL.f
- N40_OUTPUT.f
- PROTOTYPING_RUNBOOK.txt

Intent
- Keep each logical function in its own small source unit for easy node mapping.
- Keep words short, uppercase, and polyForth-friendly.
- Replace all PORT/TIMER/HW stubs with board-specific words.

Suggested load order
1) MASTER_DOT_DEMO.f
2) N01_TOUCH.f
3) N03_MOTION.f
4) N20_LINEAR.f
5) N30_CAUSAL.f
6) N40_OUTPUT.f

Bench sequence
1) Feed touch via N01-TOUCH-ISR
2) Feed motion via N03-MOTION-ISR
3) Call DOT-STEP from scheduler
4) Observe LED/buzzer behavior from mood routing

Simulator
- File: simulate_dot_demo.py
- Root help:
  - python code/dot-demo/simulate_dot_demo.py -h
- Example commands:
  - python code/dot-demo/simulate_dot_demo.py --mode simulate --settings code/dot-demo/sim_settings.json --pattern mix --steps 60
  - python code/dot-demo/simulate_dot_demo.py --mode simulate --settings code/dot-demo/sim_settings_live.json --pattern mix --steps 120 --live --delay-ms 90 --csv code/dot-demo/out.csv
  - python code/dot-demo/simulate_dot_demo.py --mode suite --settings code/dot-demo/sim_settings_behaviors.json --steps 60
  - python code/dot-demo/simulate_dot_demo.py --mode visual --settings code/dot-demo/sim_settings_behaviors.json --csv code/dot-demo/visual_response_test.csv
- Settings profiles:
  - sim_settings.json (baseline)
  - sim_settings_live.json (livelier transitions)
  - sim_settings_behaviors.json (behavior validation scenarios)
- Patterns:
  - idle
  - touch
  - motion
  - mix

Settings file
- `sensors.touch` and `sensors.motion` define external sensor variable labels.
- `outputs.calm|alert|comfort` define output signal labels.
- `model` can override simulator tunables (WT, WM, A, B, C, D, TU, TY, Y_ALERT, COHERENCE_WINDOW).
- `patterns` defines stimulus generation per pattern name.
  - Each channel (`touch`, `motion`) supports:
    - `period`
    - `values` map of `"tick_mod"` to value
    - `always_emit` (if true, emit every tick)
    - `default` value used when no `values` override matches

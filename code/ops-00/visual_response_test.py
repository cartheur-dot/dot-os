#!/usr/bin/env python3
"""
Visual response validation test for embodied dot behavior.

This test intentionally drives the simulator through phase-based stimuli:
1) CALM baseline
2) COMFORT-trigger region
3) ALERT-trigger region
4) Return to CALM

Use this to validate LED/buzzer mappings on real hardware.
"""

from __future__ import annotations

import argparse
import csv
from pathlib import Path

from simulate_dot_demo import DotDemoSim, load_settings, mood_label


def run_phase(sim: DotDemoSim, touch: int, motion: int, ticks: int) -> list[dict]:
    rows: list[dict] = []
    for _ in range(ticks):
        sim.tick += 1
        sim.on_touch(touch)
        sim.on_motion(motion)
        sim.dot_step()
        s = sim.snapshot()
        rows.append(
            {
                "tick": s.tick,
                "touch": s.touch,
                "motion": s.motion,
                "u": s.u,
                "x": s.x,
                "y": s.y,
                "cause_ok": s.cause_ok,
                "mood": s.mood,
                "mood_label": mood_label(s.mood),
                "output": s.output_signal,
                "objective_count": s.objective_count,
            }
        )
    return rows


def write_csv(path: str, rows: list[dict]) -> None:
    with open(path, "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=list(rows[0].keys()))
        w.writeheader()
        for r in rows:
            w.writerow(r)


def print_compact(rows: list[dict], phase_name: str) -> None:
    print(f"\n[{phase_name}]")
    print("tick touch motion y cause mood output")
    for r in rows:
        print(
            f"{r['tick']:4d} {r['touch']:5d} {r['motion']:6d} {r['y']:3d} "
            f"{r['cause_ok']:5d} {r['mood_label']:7s} {r['output']}"
        )


def main() -> None:
    parser = argparse.ArgumentParser(description="Run visual-response mood validation sequence.")
    parser.add_argument(
        "--settings",
        default=str(Path(__file__).with_name("sim_settings_behaviors.json")),
        help="Settings JSON to use",
    )
    parser.add_argument(
        "--csv",
        default=str(Path(__file__).with_name("visual_response_test.csv")),
        help="Output CSV path",
    )
    args = parser.parse_args()

    settings = load_settings(args.settings)
    # Scenario-specific tuning: easier threshold crossings for demo visibility.
    settings.setdefault("model", {})
    settings["model"].update({"TU": 6, "TY": 3, "Y_ALERT": 12})

    sim = DotDemoSim(settings)
    sim.tick = -1

    all_rows: list[dict] = []
    phase_rows = run_phase(sim, touch=0, motion=0, ticks=8)        # Calm
    all_rows.extend(phase_rows)
    print_compact(phase_rows, "PHASE 1 CALM BASELINE")

    phase_rows = run_phase(sim, touch=35, motion=35, ticks=10)      # Comfort-ish
    all_rows.extend(phase_rows)
    print_compact(phase_rows, "PHASE 2 COMFORT PROBE")

    phase_rows = run_phase(sim, touch=140, motion=180, ticks=10)    # Alert
    all_rows.extend(phase_rows)
    print_compact(phase_rows, "PHASE 3 ALERT PROBE")

    phase_rows = run_phase(sim, touch=0, motion=0, ticks=8)         # Back to calm
    all_rows.extend(phase_rows)
    print_compact(phase_rows, "PHASE 4 RETURN TO CALM")

    write_csv(args.csv, all_rows)
    print(f"\nWrote: {args.csv}")
    print("Use 'output' column to validate visual/audio response mapping on the toy.")


if __name__ == "__main__":
    main()

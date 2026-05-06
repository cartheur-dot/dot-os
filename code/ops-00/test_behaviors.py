#!/usr/bin/env python3
"""
Separate behavior test harness for dot demo simulator.

This file does not alter the main simulator config; it uses
its own settings profile and scenario-specific model overrides.
"""

from __future__ import annotations

import argparse
import copy
import sys
from pathlib import Path

from simulate_dot_demo import DotDemoSim, feed_pattern_from_settings, load_settings


def run_scenario(settings: dict, pattern: str, steps: int) -> list[dict]:
    sim = DotDemoSim(settings)
    rows: list[dict] = []
    for t in range(steps):
        sim.tick = t
        feed_pattern_from_settings(sim, settings, pattern, t)
        sim.dot_step()
        row = sim.snapshot()
        rows.append(
            {
                "tick": row.tick,
                "mood": row.mood,
                "cause_ok": row.cause_ok,
                "y": row.y,
                "objective_count": row.objective_count,
                "coherence_fails": row.coherence_fails,
            }
        )
    return rows


def has_mood(rows: list[dict], mood: int) -> bool:
    return any(r["mood"] == mood for r in rows)


def max_y(rows: list[dict]) -> int:
    return max((r["y"] for r in rows), default=0)


def main() -> None:
    parser = argparse.ArgumentParser(description="Run behavior tests for dot demo.")
    parser.add_argument(
        "--settings",
        default=str(Path(__file__).with_name("sim_settings_behaviors.json")),
        help="Behavior settings profile JSON",
    )
    parser.add_argument("--steps", type=int, default=60)
    args = parser.parse_args()

    base = load_settings(args.settings)
    failures: list[str] = []

    # 1) Calm test: idle should remain calm
    calm_settings = copy.deepcopy(base)
    calm_rows = run_scenario(calm_settings, "idle", args.steps)
    calm_ok = all(r["mood"] == 0 for r in calm_rows)
    if not calm_ok:
        failures.append("Calm test failed: idle pattern produced non-calm mood.")
    print(
        f"[CALM] ok={calm_ok} max_y={max_y(calm_rows)} "
        f"objective_end={calm_rows[-1]['objective_count'] if calm_rows else 0}"
    )

    # 2) Comfort test: lower thresholds + high alert boundary to force comfort events
    comfort_settings = copy.deepcopy(base)
    comfort_settings.setdefault("model", {})
    comfort_settings["model"].update({"TU": 6, "TY": 3, "Y_ALERT": 999})
    comfort_rows = run_scenario(comfort_settings, "comfort_probe", args.steps)
    comfort_ok = has_mood(comfort_rows, 2)
    if not comfort_ok:
        failures.append("Comfort test failed: no comfort mood observed.")
    print(
        f"[COMFORT] ok={comfort_ok} max_y={max_y(comfort_rows)} "
        f"objective_end={comfort_rows[-1]['objective_count'] if comfort_rows else 0}"
    )

    # 3) Alert test: sensitive thresholds + low alert boundary to force alerts
    alert_settings = copy.deepcopy(base)
    alert_settings.setdefault("model", {})
    alert_settings["model"].update({"TU": 8, "TY": 4, "Y_ALERT": 12})
    alert_rows = run_scenario(alert_settings, "alert_probe", args.steps)
    alert_ok = has_mood(alert_rows, 1)
    if not alert_ok:
        failures.append("Alert test failed: no alert mood observed.")
    print(
        f"[ALERT] ok={alert_ok} max_y={max_y(alert_rows)} "
        f"objective_end={alert_rows[-1]['objective_count'] if alert_rows else 0}"
    )

    # Common coherence sanity: should stay coherent in this profile
    coh_bad = any(r["coherence_fails"] > 0 for r in calm_rows + comfort_rows + alert_rows)
    print(f"[COHERENCE] ok={not coh_bad}")
    if coh_bad:
        failures.append("Coherence test failed: coherence_fails incremented.")

    if failures:
        print("\nFAIL")
        for msg in failures:
            print(f"- {msg}")
        sys.exit(1)

    print("\nPASS")


if __name__ == "__main__":
    main()

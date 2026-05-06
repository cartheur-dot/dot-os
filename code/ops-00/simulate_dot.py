#!/usr/bin/env python3
"""
Dot Demo simulator for the GA144/F18A skeleton logic.

Mirrors words from:
- MASTER_DOT_DEMO.f
- N20_LINEAR.f
- N30_CAUSAL.f
- N40_OUTPUT.f

CLI SYNTAX
----------
Root command:
  python code/dot-demo/simulate_dot_demo.py [options]

Modes:
1) Simulation mode (default)
  python code/dot-demo/simulate_dot_demo.py --mode simulate --pattern mix --steps 120
  python code/dot-demo/simulate_dot_demo.py --mode simulate --pattern mix --steps 120 --live --delay-ms 90

2) Behavior suite mode
  python code/dot-demo/simulate_dot_demo.py --mode suite --settings code/dot-demo/sim_settings_behaviors.json --steps 60

3) Visual-response phase test mode
  python code/dot-demo/simulate_dot_demo.py --mode visual --settings code/dot-demo/sim_settings_behaviors.json --csv code/dot-demo/visual_response_test.csv

Common options:
- --settings PATH   JSON settings/profile file
- --steps N         Tick count (simulate/suite)
- --csv PATH        Optional CSV output
- --pattern NAME    Pattern name from settings["patterns"] (simulate mode)
- --live            Terminal animation (simulate mode)
- --delay-ms N      Live frame delay in ms (simulate mode)
"""

from __future__ import annotations

import argparse
import copy
import csv
import json
import sys
import time
from dataclasses import dataclass, asdict
from pathlib import Path


@dataclass
class TickRow:
    tick: int
    touch: int
    motion: int
    u: int
    x: int
    y: int
    cause_ok: int
    mood: int
    subjective_count: int
    objective_count: int
    coherence_fails: int
    output_signal: str


class DotDemoSim:
    # Tunables from Forth skeleton
    WT = 700
    WM = 300
    A = 900
    B = 120
    C = 900
    D = 100
    TU = 20
    TY = 25
    Y_ALERT = 150
    COHERENCE_WINDOW = 2
    SCALE = 1000

    def __init__(self, settings: dict) -> None:
        self.tick = 0
        self.dirty = 0
        self.evt_seq = 0
        self.settings = settings

        self.t_sample = 0
        self.m_sample = 0
        self.t_seq = 0
        self.m_seq = 0

        self.u = 0
        self.prev_u = 0
        self.x = 0
        self.prev_x = 0
        self.y = 0
        self.prev_y = 0

        self.cause_ok = 0
        self.mood = 0
        self.subjective_count = 0
        self.objective_count = 0
        self.coherence_fails = 0

        # Optional tunable overrides from settings
        for key, value in self.settings.get("model", {}).items():
            if hasattr(self, key):
                setattr(self, key, int(value))

    @staticmethod
    def muls(n: int, k: int) -> int:
        return (n * k) // DotDemoSim.SCALE

    def next_seq(self) -> int:
        self.evt_seq += 1
        return self.evt_seq

    def on_touch(self, value: int) -> None:
        self.t_seq = self.next_seq()
        self.t_sample = value
        self.dirty = 1

    def on_motion(self, value: int) -> None:
        self.m_seq = self.next_seq()
        self.m_sample = value
        self.dirty = 1

    def coherent(self) -> bool:
        return abs(self.t_seq - self.m_seq) <= self.COHERENCE_WINDOW

    def build_u(self) -> None:
        if not self.coherent():
            self.coherence_fails += 1
            self.u = self.prev_u
            return
        self.u = self.muls(self.t_sample, self.WT) + self.muls(self.m_sample, self.WM)

    def linear_step(self) -> None:
        self.x = self.muls(self.x, self.A) + self.muls(self.u, self.B)
        self.y = self.muls(self.x, self.C) + self.muls(self.u, self.D)

    def causal_check(self) -> None:
        antecedent = abs(self.u - self.prev_u) > self.TU
        consequent = abs(self.y - self.prev_y) > self.TY
        self.cause_ok = 1 if (antecedent and consequent) else 0
        if self.cause_ok:
            self.objective_count += 1

    def decide_mood(self) -> None:
        if self.cause_ok == 0:
            self.mood = 0  # calm
            return
        self.mood = 1 if self.y > self.Y_ALERT else 2  # alert : comfort

    def memory_update(self) -> None:
        self.prev_u = self.u
        self.prev_x = self.x
        self.prev_y = self.y

    def dot_step(self) -> None:
        if self.dirty == 0:
            return
        self.dirty = 0
        self.subjective_count += 1
        self.build_u()
        self.linear_step()
        self.causal_check()
        self.decide_mood()
        self.memory_update()

    def snapshot(self) -> TickRow:
        output_signal = self.settings.get("outputs", {}).get(
            mood_label(self.mood).lower(),
            "OUT_UNKNOWN",
        )
        return TickRow(
            tick=self.tick,
            touch=self.t_sample,
            motion=self.m_sample,
            u=self.u,
            x=self.x,
            y=self.y,
            cause_ok=self.cause_ok,
            mood=self.mood,
            subjective_count=self.subjective_count,
            objective_count=self.objective_count,
            coherence_fails=self.coherence_fails,
            output_signal=output_signal,
        )


def feed_pattern(sim: DotDemoSim, pattern: str, t: int) -> None:
    raise NotImplementedError("Use feed_pattern_from_settings")


def _channel_emit_value(channel_cfg: dict, t: int) -> tuple[bool, int]:
    period = int(channel_cfg.get("period", 1))
    values = channel_cfg.get("values", {})
    mod = t % period
    mod_key = str(mod)
    if mod_key in values:
        return True, int(values[mod_key])
    if bool(channel_cfg.get("always_emit", False)):
        return True, int(channel_cfg.get("default", 0))
    return False, 0


def feed_pattern_from_settings(sim: DotDemoSim, settings: dict, pattern: str, t: int) -> None:
    patterns = settings.get("patterns", {})
    if pattern not in patterns:
        raise ValueError(f"Unsupported pattern: {pattern}")
    pat = patterns[pattern]

    touch_cfg = pat.get("touch", {})
    motion_cfg = pat.get("motion", {})

    emit_t, value_t = _channel_emit_value(touch_cfg, t)
    emit_m, value_m = _channel_emit_value(motion_cfg, t)

    if emit_t:
        sim.on_touch(value_t)
    if emit_m:
        sim.on_motion(value_m)


def write_csv(path: str, rows: list[TickRow]) -> None:
    with open(path, "w", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=list(asdict(rows[0]).keys()))
        writer.writeheader()
        for row in rows:
            writer.writerow(asdict(row))

def write_csv_dicts(path: str, rows: list[dict]) -> None:
    if not rows:
        return
    with open(path, "w", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=list(rows[0].keys()))
        writer.writeheader()
        for row in rows:
            writer.writerow(row)

def mood_label(mood: int) -> str:
    return {0: "CALM", 1: "ALERT", 2: "COMFORT"}.get(mood, "UNKNOWN")


def mood_face(mood: int, tick: int) -> str:
    # Tiny terminal animation variants by mood.
    if mood == 0:
        return "( . . )" if (tick % 4 < 2) else "( - - )"
    if mood == 1:
        return "( O O )" if (tick % 2 == 0) else "( o o )"
    return "( ^ ^ )" if (tick % 3 == 0) else "( n n )"


def render_live(row: TickRow, step_count: int) -> None:
    print("\x1b[2J\x1b[H", end="")  # clear + home
    print("DOT DEMO LIVE")
    print("-------------")
    print(f"TICK: {row.tick:4d}   STEP: {step_count:4d}")
    print(f"MOOD: {mood_label(row.mood):8s}  {mood_face(row.mood, row.tick)}")
    print(f"TOUCH={row.touch:4d}  MOTION={row.motion:4d}")
    print(f"U={row.u:4d}  X={row.x:4d}  Y={row.y:4d}")
    print(f"CAUSE_OK={row.cause_ok}  OBJ={row.objective_count}  SUBJ={row.subjective_count}")
    print(f"COHERENCE_FAILS={row.coherence_fails}")
    print(f"OUTPUT={row.output_signal}")


def load_settings(path: str) -> dict:
    defaults = {
        "sensors": {
            "touch": "TOUCH_IN",
            "motion": "MOTION_IN",
        },
        "outputs": {
            "calm": "LED_SLOW_PULSE",
            "alert": "LED_FAST_BLINK+BEEP_SHORT",
            "comfort": "LED_DOUBLE_PULSE+BEEP_SOFT",
        },
        "model": {},
        "patterns": {
            "idle": {
                "touch": {"period": 8, "values": {"0": 0}, "always_emit": False, "default": 0},
                "motion": {"period": 8, "values": {"0": 0}, "always_emit": False, "default": 0},
            },
            "touch": {
                "touch": {"period": 6, "values": {"1": 100, "2": 0}, "always_emit": False, "default": 0},
                "motion": {"period": 6, "values": {}, "always_emit": False, "default": 0},
            },
            "motion": {
                "touch": {"period": 7, "values": {}, "always_emit": False, "default": 0},
                "motion": {"period": 7, "values": {"2": 120, "3": 120}, "always_emit": True, "default": 10},
            },
            "mix": {
                "touch": {"period": 10, "values": {"2": 90, "3": 90, "4": 0}, "always_emit": False, "default": 0},
                "motion": {"period": 10, "values": {"5": 140, "6": 140, "7": 15}, "always_emit": False, "default": 0},
            },
        },
    }
    if not path:
        return defaults
    p = Path(path)
    if not p.exists():
        return defaults
    with p.open("r", encoding="utf-8") as f:
        loaded = json.load(f)
    # shallow merge with defaults so missing blocks are safe
    for k in ("sensors", "outputs", "model", "patterns"):
        if k in loaded and isinstance(loaded[k], dict):
            defaults[k].update(loaded[k])
    return defaults


def run_pattern(settings: dict, pattern: str, steps: int, live: bool, delay_ms: int) -> list[TickRow]:
    sim = DotDemoSim(settings)
    rows: list[TickRow] = []
    for t in range(steps):
        sim.tick = t
        feed_pattern_from_settings(sim, settings, pattern, t)
        sim.dot_step()
        row = sim.snapshot()
        rows.append(row)
        if live:
            render_live(row, len(rows))
            time.sleep(max(delay_ms, 0) / 1000.0)
    return rows


def run_behavior_suite(settings: dict, steps: int) -> int:
    def run_scenario(local_settings: dict, pattern: str) -> list[TickRow]:
        return run_pattern(local_settings, pattern, steps, live=False, delay_ms=0)

    failures: list[str] = []

    calm_settings = copy.deepcopy(settings)
    calm_rows = run_scenario(calm_settings, "idle")
    calm_ok = all(r.mood == 0 for r in calm_rows)
    if not calm_ok:
        failures.append("Calm test failed: idle pattern produced non-calm mood.")
    print(f"[CALM] ok={calm_ok} max_y={max((r.y for r in calm_rows), default=0)} objective_end={calm_rows[-1].objective_count if calm_rows else 0}")

    comfort_settings = copy.deepcopy(settings)
    comfort_settings.setdefault("model", {})
    comfort_settings["model"].update({"TU": 6, "TY": 3, "Y_ALERT": 999})
    comfort_rows = run_scenario(comfort_settings, "comfort_probe")
    comfort_ok = any(r.mood == 2 for r in comfort_rows)
    if not comfort_ok:
        failures.append("Comfort test failed: no comfort mood observed.")
    print(f"[COMFORT] ok={comfort_ok} max_y={max((r.y for r in comfort_rows), default=0)} objective_end={comfort_rows[-1].objective_count if comfort_rows else 0}")

    alert_settings = copy.deepcopy(settings)
    alert_settings.setdefault("model", {})
    alert_settings["model"].update({"TU": 8, "TY": 4, "Y_ALERT": 12})
    alert_rows = run_scenario(alert_settings, "alert_probe")
    alert_ok = any(r.mood == 1 for r in alert_rows)
    if not alert_ok:
        failures.append("Alert test failed: no alert mood observed.")
    print(f"[ALERT] ok={alert_ok} max_y={max((r.y for r in alert_rows), default=0)} objective_end={alert_rows[-1].objective_count if alert_rows else 0}")

    coh_bad = any(r.coherence_fails > 0 for r in (calm_rows + comfort_rows + alert_rows))
    print(f"[COHERENCE] ok={not coh_bad}")
    if coh_bad:
        failures.append("Coherence test failed: coherence_fails incremented.")

    if failures:
        print("\nFAIL")
        for msg in failures:
            print(f"- {msg}")
        return 1

    print("\nPASS")
    return 0


def run_visual_sequence(settings: dict, csv_path: str) -> None:
    settings = copy.deepcopy(settings)
    settings.setdefault("model", {})
    settings["model"].update({"TU": 6, "TY": 3, "Y_ALERT": 12})

    sim = DotDemoSim(settings)
    sim.tick = -1
    rows: list[dict] = []

    def run_phase(name: str, touch: int, motion: int, ticks: int) -> None:
        print(f"\n[{name}]")
        print("tick touch motion y cause mood output")
        for _ in range(ticks):
            sim.tick += 1
            sim.on_touch(touch)
            sim.on_motion(motion)
            sim.dot_step()
            s = sim.snapshot()
            row = {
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
            rows.append(row)
            print(
                f"{row['tick']:4d} {row['touch']:5d} {row['motion']:6d} {row['y']:3d} "
                f"{row['cause_ok']:5d} {row['mood_label']:7s} {row['output']}"
            )

    run_phase("PHASE 1 CALM BASELINE", 0, 0, 8)
    run_phase("PHASE 2 COMFORT PROBE", 35, 35, 10)
    run_phase("PHASE 3 ALERT PROBE", 140, 180, 10)
    run_phase("PHASE 4 RETURN TO CALM", 0, 0, 8)

    if csv_path:
        write_csv_dicts(csv_path, rows)
        print(f"\nWrote: {csv_path}")
    print("Use 'output' column to validate visual/audio response mapping on the toy.")


def main() -> None:
    parser = argparse.ArgumentParser(
        description="Root runner for dot-demo simulation, behavior suite, and visual-response test.",
        epilog=(
            "Examples:\n"
            "  python code/dot-demo/simulate_dot_demo.py --mode simulate --pattern mix --steps 120 --live --delay-ms 90\n"
            "  python code/dot-demo/simulate_dot_demo.py --mode suite --settings code/dot-demo/sim_settings_behaviors.json --steps 60\n"
            "  python code/dot-demo/simulate_dot_demo.py --mode visual --settings code/dot-demo/sim_settings_behaviors.json --csv code/dot-demo/visual_response_test.csv"
        ),
        formatter_class=argparse.RawTextHelpFormatter,
    )
    parser.add_argument("--mode", choices=["simulate", "suite", "visual"], default="simulate")
    parser.add_argument("--pattern", default="mix")
    parser.add_argument("--steps", type=int, default=60)
    parser.add_argument("--csv", default="", help="Optional output CSV path")
    parser.add_argument("--live", action="store_true", help="Animate state live in terminal")
    parser.add_argument("--delay-ms", type=int, default=120, help="Frame delay in live mode")
    parser.add_argument(
        "--settings",
        default=str(Path(__file__).with_name("sim_settings.json")),
        help="Path to simulator settings JSON",
    )
    args = parser.parse_args()

    settings = load_settings(args.settings)
    if args.mode == "suite":
        code = run_behavior_suite(settings, args.steps)
        sys.exit(code)

    if args.mode == "visual":
        run_visual_sequence(settings, args.csv)
        return

    rows = run_pattern(settings, args.pattern, args.steps, args.live, args.delay_ms)
    touch_name = settings["sensors"].get("touch", "TOUCH_IN")
    motion_name = settings["sensors"].get("motion", "MOTION_IN")
    if not args.live:
        print(f"tick {touch_name} {motion_name} u x y cause mood subj obj coh_fail output")
        for row in rows:
            print(
                f"{row.tick:4d} {row.touch:5d} {row.motion:6d} {row.u:3d} {row.x:3d} {row.y:3d} "
                f"{row.cause_ok:5d} {row.mood:4d} {row.subjective_count:4d} {row.objective_count:3d} "
                f"{row.coherence_fails:8d} {row.output_signal}"
            )
    else:
        print("\nLive run complete.")

    if args.csv:
        write_csv(args.csv, rows)
        print(f"\nWrote CSV: {args.csv}")


if __name__ == "__main__":
    main()

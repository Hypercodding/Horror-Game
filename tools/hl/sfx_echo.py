"""The Echo's sounds for Tomorrow's Files (research/31 §6, P4), synthesised here (own work: no recordings, no samples,
no AI), with the building blocks of tools/hl/sfx.py.

    tools/.venv/bin/python -m tools.hl.sfx_echo            -> unity/Assets/Resources/Echo/*.wav (48 kHz mono 16-bit)
    tools/.venv/bin/python -m tools.hl.sfx_echo --log      ... and a provenance line for each (provenance/assets.jsonl)

They live in Resources so the runtime presentation (unity/Assets/Game/Echo) can load them by name: the Echo travelling
in the structure (cable, rope, chute, cavity), the hatch it knocks at before it comes out, the stuck lift shuddering,
Irene's last minutes (the case's echoes), the street door and the steps of "understood too much", the radio burst of the
imitation (a burst of static and murmur, never a voice: CLAUDE.md rule 5), the clocks and the winding key.
"""
from __future__ import annotations

import argparse
import json
import subprocess
import sys
from pathlib import Path

import numpy as np

from tools.hl import sfx
from tools.hl.sfx import SR, bp, env, hp, lp, noise, norm, resonator, reverb, t

OUT = Path(__file__).resolve().parents[2] / "unity/Assets/Resources/Echo"
rng = np.random.default_rng(2311)


def save(name, x, peak=0.9):
    sfx.OUT = OUT
    return sfx.save(name, x, peak)


def place(x, clip, at):
    i = int(at * SR)
    n = min(len(clip), len(x) - i)
    if n > 0:
        x[i:i + n] += clip[:n]


def knock(f=180, dur=0.18, hard=1.0):
    d = t(dur)
    body = np.sin(2 * np.pi * f * d) * env(len(d), 0.001, dur * 0.4, 5)
    click = hp(noise(dur), 900) * env(len(d), 0.0005, 0.015, 8) * 0.6 * hard
    return body + click


def stick_slip(seconds, base, spread, formants):
    """Friction: pulses at a wandering rate through resonances (a hinge, a cable on a sheave)."""
    n = int(seconds * SR)
    x = np.zeros(n)
    pos = 0.0
    while pos < seconds:
        rate = base * (1 + spread * np.sin(pos * 3.1) + spread * 0.5 * rng.standard_normal())
        i = int(pos * SR)
        if i < n:
            x[i] += 1.0
        pos += 1.0 / max(15.0, rate)
    y = sum(resonator(x, f, q) for f, q in formants)
    return y * env(n, 0.05, seconds * 0.7, 2)


# ---------------------------------------------------------------- the Echo in the structure

def cable_creak():
    """The lift shaft: a loaded steel cable creaking over a sheave, and the cage frame ticking. 1.6 s."""
    c = stick_slip(1.6, 38, 0.35, [(310, 40), (520, 30), (1140, 25)])
    hum = np.sin(2 * np.pi * 55 * t(1.6)) * 0.15 * env(len(c), 0.2, 1.2, 2)
    return save("echo_cable_creak", reverb(c + hum, 1.8, 0.35, 2500)[: len(c)], 0.8)


def rope_squeal():
    """The dumbwaiter: a hemp rope squealing in its pulley, a small load knocking the shaft. 1.3 s."""
    d = t(1.3)
    f = 900 + 260 * np.sin(2 * np.pi * 0.9 * d)
    squeal = np.sin(2 * np.pi * np.cumsum(f) / SR) * (0.5 + 0.5 * np.sin(2 * np.pi * 23 * d) ** 2)
    squeal = bp(squeal + 0.3 * noise(1.3), 600, 2600) * env(len(d), 0.08, 0.9, 2)
    x = squeal * 0.6
    place(x, knock(140, 0.2) * 0.7, 0.85)
    return save("echo_rope_squeal", reverb(x, 1.2, 0.3)[: len(d)], 0.75)


def chute_rattle():
    """The rubbish chute: sheet metal rattling as something slides down it. 1.1 s."""
    n = int(1.1 * SR)
    x = np.zeros(n)
    for k in range(14):
        at = 0.05 + k * 0.07 + 0.02 * rng.standard_normal()
        hit = resonator(hp(noise(0.08), 1200), 1700 + 400 * rng.random(), 30) * env(int(0.08 * SR), 0.0005, 0.04, 6)
        place(x, hit * (1.0 - k / 16), max(0, at))
    return save("echo_chute_rattle", reverb(x, 1.4, 0.4, 3500), 0.7)


def cavity_scrape():
    """The 1B wall cavity: plaster and lath scraped by something too big for the gap. 1.3 s."""
    d = t(1.3)
    s = bp(noise(1.3), 300, 1800) * (0.5 + 0.5 * np.sin(2 * np.pi * 3.0 * d) ** 2) * env(len(d), 0.1, 1.0, 2)
    grit = hp(noise(1.3), 3000) * (rng.random(len(d)) > 0.995) * 3.0
    return save("echo_cavity_scrape", reverb(s + grit, 0.8, 0.2), 0.7)


def hatch_knock():
    """Its windup at a hatch: knock, knock, then the latch rattling in its frame (about 0.9 s, never shorter than 0.6)."""
    n = int(1.0 * SR)
    x = np.zeros(n)
    place(x, knock(170, 0.22), 0.0)
    place(x, knock(165, 0.22), 0.28)
    rattle = stick_slip(0.45, 60, 0.2, [(2300, 25), (3100, 20)]) * 0.5
    place(x, rattle, 0.5)
    return save("echo_hatch_knock", reverb(x, 0.9, 0.3), 0.95)


def hatch_open():
    """A hatch sliding up in its runners and banging against the stop. 0.7 s."""
    d = t(0.7)
    slide = bp(noise(0.7), 500, 2500) * env(len(d), 0.02, 0.45, 2) * 0.6
    x = slide.copy()
    place(x, knock(120, 0.2, 0.6) * 0.8, 0.5)
    return save("echo_hatch_open", reverb(x, 0.8, 0.25), 0.85)


def lift_rattle():
    """The stuck lift car shuddering on its cables as something climbs past. 1.6 s."""
    n = int(1.6 * SR)
    x = stick_slip(1.6, 18, 0.5, [(140, 20), (430, 25), (2100, 15)]) * 0.7
    for k in range(6):
        place(x, knock(95 + 10 * k, 0.15, 0.4) * 0.5, 0.15 + k * 0.22)
    return save("echo_lift_rattle", reverb(x, 1.6, 0.35, 2000)[:n], 0.85)


def windup_sting():
    """Close by, about to strike: a breath drawn in through teeth, and the light buzzing. 0.8 s."""
    d = t(0.8)
    breath = bp(noise(0.8), 900, 4000) * env(len(d), 0.5, 0.3, 2)
    buzz = np.sign(np.sin(2 * np.pi * 100 * d)) * 0.05 * env(len(d), 0.3, 0.5, 2)
    return save("echo_windup_sting", breath + buzz, 0.8)


def step_late():
    """Its chase tell: a footstep that matches yours a beat late, on lino. 4 variants."""
    for i in range(4):
        d = t(0.3)
        thud = np.sin(2 * np.pi * (70 + 8 * i) * d) * env(len(d), 0.002, 0.08, 6)
        scuff = bp(noise(0.3), 400, 3000) * env(len(d), 0.001, 0.05, 6) * 0.4
        save(f"echo_step_{i}", reverb(thud + scuff, 0.7, 0.3)[: len(d)], 0.7)


# ---------------------------------------------------------------- Irene's last minutes (the case's echoes)

def chair_scrape():
    d = t(0.9)
    s = stick_slip(0.9, 70, 0.3, [(420, 20), (880, 18), (1600, 15)])
    return save("echo_chair_scrape", reverb(s, 0.7, 0.25)[: len(d)], 0.8)


def tap_runs():
    d = t(2.4)
    water = bp(noise(2.4), 800, 5000) * env(len(d), 0.1, 2.0, 1.5) * 0.6
    x = water.copy()
    for k in range(3):
        place(x, knock(60 + 15 * k, 0.12, 0.2) * 0.6, 0.2 + 0.25 * k)            # the pipes knock
    return save("echo_tap_runs", reverb(x, 0.8, 0.2), 0.7)


def kettle_click():
    d = t(0.6)
    click = resonator(hp(noise(0.6), 2000), 3300, 40) * env(len(d), 0.0005, 0.03, 8)
    tick = sum(resonator(hp(noise(0.6), 1500), 2600 + 300 * k, 30) * env(len(d), 0.0005, 0.01, 8) * 0.2 for k in range(2))
    return save("echo_kettle_click", reverb(click + tick, 0.6, 0.2), 0.7)


def spoon_on_china():
    n = int(1.4 * SR)
    x = np.zeros(n)
    for k in range(3):
        ting = sum(np.sin(2 * np.pi * f * t(0.4)) * env(int(0.4 * SR), 0.0005, 0.25, 4) * a for f, a in ((2950, 1), (4720, 0.5), (6100, 0.3)))
        place(x, ting * 0.5, 0.1 + 0.32 * k)
    place(x, knock(400, 0.1, 0.5) * 0.4, 1.15)                                      # the cup set on its saucer
    return save("echo_spoon_on_china", reverb(x, 0.6, 0.2), 0.6)


def cup_roll():
    d = t(1.6)
    roll = bp(noise(1.6), 1200, 4500) * (0.6 + 0.4 * np.sin(2 * np.pi * 7 * d)) * env(len(d), 0.05, 1.3, 2) * 0.5
    return save("echo_cup_rolls", reverb(roll, 0.6, 0.2), 0.55)


def chair_falls():
    n = int(1.0 * SR)
    x = np.zeros(n)
    place(x, stick_slip(0.25, 90, 0.2, [(500, 18), (1000, 15)]), 0.0)
    place(x, knock(90, 0.35, 1.2) * 1.3, 0.25)
    place(x, knock(140, 0.2, 0.8) * 0.6, 0.45)
    return save("echo_chair_falls", reverb(x, 0.9, 0.3), 0.95)


def plate_breaks():
    n = int(1.2 * SR)
    x = np.zeros(n)
    place(x, knock(300, 0.08, 1.5), 0.0)
    for k in range(10):
        shard = resonator(hp(noise(0.1), 2500), 3000 + 2500 * rng.random(), 25) * env(int(0.1 * SR), 0.0003, 0.04, 6)
        place(x, shard * (0.8 - k * 0.06), 0.02 + 0.04 * k + 0.03 * rng.random())
    return save("echo_plate_breaks", reverb(x, 0.8, 0.25), 0.9)


def knife_draw():
    d = t(1.0)
    f = 2400 + 900 * d
    blade = np.sin(2 * np.pi * np.cumsum(f) / SR) * 0.2 + bp(noise(1.0), 3000, 9000) * 0.5
    return save("echo_knife_block", reverb(blade * env(len(d), 0.1, 0.8, 2), 0.6, 0.15), 0.55)


def key_in_door():
    n = int(1.3 * SR)
    x = np.zeros(n)
    for k in range(4):
        place(x, resonator(hp(noise(0.06), 2500), 3800 + 300 * k, 30) * env(int(0.06 * SR), 0.0003, 0.02, 8) * 0.6, 0.05 + 0.12 * k)
    place(x, knock(260, 0.12, 1.0), 0.75)                                           # the lock turns
    return save("echo_key_in_door", reverb(x, 0.7, 0.25), 0.7)


def phone_ring():
    """An old bell telephone in the hall: two rings, with the bell's beating."""
    n = int(4.0 * SR)
    x = np.zeros(n)
    d = t(1.4)
    bell = (np.sin(2 * np.pi * 1180 * d) + 0.6 * np.sin(2 * np.pi * 1520 * d)) * (np.sin(2 * np.pi * 20 * d) > 0)
    bell = bell * env(len(d), 0.01, 1.3, 1.2)
    place(x, bell, 0.0)
    place(x, bell, 2.2)
    return save("echo_hall_phone", reverb(x, 0.8, 0.2), 0.6)


# ---------------------------------------------------------------- understood too much, the imitation, clocks

def buzzer():
    d = t(2.2)
    buzz = np.sign(np.sin(2 * np.pi * 120 * d)) * 0.4 + np.sign(np.sin(2 * np.pi * 240 * d)) * 0.2
    return save("und_buzzer", reverb(lp(buzz, 2500) * env(len(d), 0.01, 2.1, 0.5), 1.4, 0.3), 0.6)


def street_door():
    n = int(2.6 * SR)
    x = np.zeros(n)
    place(x, knock(200, 0.1, 1.2) * 0.6, 0.0)                                      # the lock
    rain = bp(noise(2.6), 1500, 8000) * env(n, 0.3, 2.0, 1.5) * 0.35
    x += rain
    place(x, stick_slip(0.9, 30, 0.3, [(160, 20), (380, 20)]) * 0.6, 0.3)           # the heavy door sighing
    place(x, knock(70, 0.4, 0.8) * 1.2, 1.6)                                        # shut
    return save("und_street_door", reverb(x, 1.6, 0.35, 2500), 0.8)


def footsteps(name, n_steps, gap, wet=False, stairs=False):
    n = int((n_steps * gap + 0.6) * SR)
    x = np.zeros(n)
    for k in range(n_steps):
        d = t(0.3)
        thud = np.sin(2 * np.pi * (60 + (12 if stairs else 0)) * d) * env(len(d), 0.002, 0.07, 6)
        squelch = bp(noise(0.3), 300, 2200) * env(len(d), 0.01, 0.12, 4) * (0.6 if wet else 0.2)
        place(x, (thud + squelch) * (1 - 0.05 * k), k * gap + 0.02 * rng.standard_normal() ** 2)
    return save(name, reverb(x, 1.6 if stairs else 1.2, 0.35, 2500), 0.65)


def timer_click():
    d = t(0.4)
    c = resonator(hp(noise(0.4), 1000), 1900, 25) * env(len(d), 0.0005, 0.03, 8)
    relay = np.sin(2 * np.pi * 50 * d) * 0.1 * env(len(d), 0.001, 0.2, 3)
    return save("und_timer_click", reverb(c + relay, 1.0, 0.3), 0.6)


def radio_burst():
    """The imitation's 'radio line': a burst of static and a murmur shaped like speech, no words, no voice."""
    d = t(1.6)
    static = bp(noise(1.6), 700, 3500) * 0.5
    syll = (np.sin(2 * np.pi * 4.3 * d) > 0.2) * (0.6 + 0.4 * np.sin(2 * np.pi * 1.1 * d))
    murmur = bp(noise(1.6), 250, 900) * syll * 0.8
    squelch_on = hp(noise(0.05), 2000) * env(int(0.05 * SR), 0.0005, 0.02, 6)
    x = (static + murmur) * env(len(d), 0.02, 1.45, 0.8)
    place(x, squelch_on, 0.0)
    place(x, squelch_on * 0.7, 1.5)
    return save("imit_radio_burst", x, 0.7)


def clock_tick():
    """2 s loop: a wall clock wound again: tick, tock."""
    x = np.zeros(int(2.0 * SR))
    for start, f in ((0.0, 2500), (1.0, 2150)):
        tick = resonator(hp(noise(0.1), 1500), f, 18) * env(int(0.1 * SR), 0.0005, 0.03, 7)
        place(x, tick, start)
    return save("clock_tick", x, 0.5)


def clock_wind():
    """A key winding a clock spring: a ratchet, then the first tick."""
    n = int(1.2 * SR)
    x = np.zeros(n)
    for k in range(9):
        place(x, resonator(hp(noise(0.03), 2000), 2900, 30) * env(int(0.03 * SR), 0.0003, 0.012, 8), 0.05 + 0.09 * k)
    place(x, resonator(hp(noise(0.1), 1500), 2500, 18) * env(int(0.1 * SR), 0.0005, 0.03, 7), 1.0)
    return save("clock_wind", x, 0.6)


ALL = [cable_creak, rope_squeal, chute_rattle, cavity_scrape, hatch_knock, hatch_open, lift_rattle, windup_sting, step_late,
       chair_scrape, tap_runs, kettle_click, spoon_on_china, cup_roll, chair_falls, plate_breaks, knife_draw, key_in_door,
       phone_ring, buzzer, street_door, timer_click, radio_burst, clock_tick, clock_wind,
       lambda: footsteps("und_steps_wet", 5, 0.62, wet=True),
       lambda: footsteps("und_steps_stairs", 6, 0.55, stairs=True),
       lambda: footsteps("und_step_last", 1, 0.5, stairs=True)]


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("--log", action="store_true", help="write a provenance line per file (tools/provenance add)")
    a = ap.parse_args(argv)
    OUT.mkdir(parents=True, exist_ok=True)
    for f in ALL:
        f()
    files = sorted(OUT.glob("*.wav"))
    print(f"sfx_echo: {len(files)} files -> {OUT}")
    if a.log:
        root = Path(__file__).resolve().parents[2]
        for p in files:
            rel = p.relative_to(root / "unity").as_posix()
            subprocess.run([str(root / "tools/provenance"), "add", "--asset", p.stem, "--path", rel, "--replace",
                            "--tool", "tools/hl/sfx_echo.py (numpy/scipy synthesis: noise, oscillators, filters, envelopes)",
                            "--licence", "own work", "--prompt", "none (no AI generation, no recordings, no samples)",
                            "--human-edits", "none"], check=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())

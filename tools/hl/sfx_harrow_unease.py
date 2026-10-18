"""Harrow Court's unease in Tomorrow (data/scenarios/case1_kitchen_2b_unease.yaml, unity/Assets/Game/Story/Unease/): the
clips its incidents need that the building did not have. Registered into tools/hl/sfx_harrow.py's recipes after every
older one (sfx_harrow_day too), each under its own seeded generator, so a full run leaves every older clip as it was and
`--only inc_` builds the same files as a full run:

    tools/.venv/bin/python -m tools.hl.sfx_harrow --only inc_ --log

  inc_lamp_die       the corridor lamp: a mains buzz stuttering (CB Sound Design), arcing ticks, the filament's pop
                     (Kenney glass), then the tink of the cooling shade
  inc_door_slam      a heavy flat door slammed hard (Kenney door + wood impact, Sonic Bat's handle rattling after), the
                     corridor ringing
  inc_clock_tick     one tick of a wall clock (InspectorJ, a single tick), loud and close, a small kitchen round it
  inc_lift_bell      the landing's arrival bell (JSE's low door-bell tone, its first strike), the landing doors shuddering
                     in their track (JSE metal rattle, low-passed): the car is not there
  inc_radio_on       a valve set switched on in an empty flat: the knob's click (Sonic Bat), the hum warming, static
                     swept across a station, two seconds of the radio tune (os_radio_through_wall, own), click off
  inc_floor_creak    a board taking a weight on the far side of a door (Kenney creak, slowed and dulled)
  inc_breath_close   one slow breath close behind you (344 Audio Zombie Specimens Vol. 2, a take the Matron does not use,
                     kept near human pitch and dry)

Steps above you reuse the footstep clips (step_parquet_*), the clock its one tick; nothing here is AI output, no voice
is a real person's, no player audio anywhere. Nobody has listened to these yet: levels are measured, not heard.
"""
from __future__ import annotations

from contextlib import contextmanager

import numpy as np
import soundfile as sf

from tools.hl import sfx

H = None                    # tools/hl/sfx_harrow as it runs (also as __main__): set by define_all
SR = sfx.SR

P_DEFECT = "CB Sound Design - Defect – Hum, Noise And Glitches"
P_JSE_DOORS = "Justsoundeffects - Doors"
P_JSE_METAL = "Justsoundeffects - Metal Movements"
P_FOLEY = "Sonic Bat - Videogame Foley Essentials Vol. I"
P_INSJ_CLOCKS = "InspectorJ - Essentials 02 Clocks"
P_ZOMBIE = "344 Audio - Zombie Specimens Vol. 2"


@contextmanager
def seeded(seed: int):
    g = np.random.default_rng(seed)
    old_h, old_s = H.rng, sfx.rng
    H.rng = sfx.rng = g
    try:
        yield g
    finally:
        H.rng, sfx.rng = old_h, old_s


def made(seed):
    def deco(fn):
        def run():
            with seeded(seed) as g:
                return fn(g)
        return run
    return deco


def own_clip(name: str) -> np.ndarray:
    """A clip this pipeline already wrote (an own-work source, e.g. the radio's tune)."""
    x, sr = sf.read(str(H.OUT / f"{name}.wav"), dtype="float32")
    return x.astype(np.float64)


def define_all(harrow):
    global H
    H = harrow
    lp, hp, bp = H.lp, H.hp, H.bp

    BUZZ = lambda: H.S(P_DEFECT, "DEFECT_Noise_Hum_Buzz_21")
    BELL = lambda: H.S(P_JSE_DOORS, "BELLDoor-INT_Door Bell Low Tone")
    RATTLE = lambda: H.S(P_JSE_METAL, "METLMvmt_Metal Rattle 11")
    KNOB = lambda: H.S(P_FOLEY, "SBvfe1_Plastic Knob C 018")
    HANDLE = lambda: H.S(P_FOLEY, "SBvfe1_Door Handle D 002")
    TICK = lambda: H.S(P_INSJ_CLOCKS, "CLOCKTick_InsJ_Clock-07_Ticking_Single")
    BREATH = lambda: H.S(P_ZOMBIE, "CREAHmn_Test Subject 3 10")

    @made(5101)
    def lamp(g):
        n_s = 2.6
        y = np.zeros(int(n_s * SR))
        buzz = hp(H.load(BUZZ(), 1.0, 2.0), 90)
        buzz = buzz / H.rms(buzz)
        # the stutter: the buzz cutting in and out, faster, then the arc
        gate = np.zeros(len(buzz))
        at = 0.0
        for k, dur in enumerate((0.16, 0.07, 0.22, 0.05, 0.04, 0.11, 0.03, 0.03, 0.09)):
            a, b = int(at * SR), int(min(len(buzz), (at + dur) * SR))
            gate[a:b] = 1.0 - 0.25 * (k % 2)
            at += dur + (0.05 + 0.08 * g.random()) * (1 - k / 10)
        gate = lp(gate, 300)
        H.place(y, buzz * gate * 0.35, 0.0)
        for k in range(7):                                                      # arcing ticks in the fitting
            tick = hp(H.noise(0.008), 2500) * H.env(int(0.008 * SR), 0.0002, 0.006, 6)
            H.place(y, tick * (0.4 + 0.5 * g.random()), 0.15 + k * 0.16 + 0.05 * g.random())
        pop = H.pitch(H.kload("impactGlass_light_002"), 1.4)
        H.place(y, hp(pop, 600) * 0.6, at + 0.02)                                # the filament goes
        thump = lp(H.noise(0.05), 180) * H.env(int(0.05 * SR), 0.001, 0.04, 4)
        H.place(y, thump * 0.5, at + 0.02)
        tink = H.pitch(H.kload("impactMetal_light_001"), 1.8)
        H.place(y, hp(tink, 1800) * 0.12, at + 0.7)                             # the shade ticks as it cools
        return H.to_peak(H.fade(H.room(y, 0.9, 0.22, 3500), 0.002, 0.3), -4)
    H.reg("inc_lamp_die", [BUZZ(), H.kenney("impactGlass_light_002"), H.kenney("impactMetal_light_001")], "sonniss+kenney+own",
          "A lamp dying over you: CB Sound Design mains buzz gated into a stutter, synthesised arcing ticks, the filament's pop (Kenney glass, pitched up) and the shade's cooling tick",
          "oneshot", lamp)

    @made(5102)
    def slam(g):
        y = np.zeros(int(2.4 * SR))
        door = H.kload("doorClose_4")
        hit = H.pitch(H.kload("impactWood_heavy_003"), 0.8)
        H.place(y, door * 0.9, 0.0)
        H.place(y, lp(hit, 2500) * 1.0, 0.012)
        sub = lp(H.noise(0.18), 90) * H.env(int(0.18 * SR), 0.002, 0.15, 3)    # the frame and the floor take it
        H.place(y, sub * 1.4, 0.012)
        H.place(y, hp(H.load(HANDLE()), 300) * 0.35, 0.09)                      # the handle rattles after
        return H.to_peak(H.fade(H.room(y, 1.6, 0.42, 3000), 0.001, 0.4), -1.5)
    H.reg("inc_door_slam", [H.kenney("doorClose_4"), H.kenney("impactWood_heavy_003"), HANDLE()], "kenney+sonniss+own",
          "A heavy flat door slammed hard: Kenney door shut and wood impact, a synthesised low thump, Sonic Bat's handle rattling, a corridor's tail",
          "oneshot", slam)

    @made(5103)
    def tick(g):
        x = H.trim(H.load(TICK()), -45)
        x = hp(x, 250)
        y = H.pad(x, 0.9)
        return H.to_peak(H.fade(H.room(y, 0.6, 0.18, 6000), 0.0005, 0.25), -2)
    H.reg("inc_clock_tick", [TICK()], "sonniss",
          "One tick of a wall clock (InspectorJ single tick), loud and close, a small kitchen round it: the stopped clock ticks once",
          "oneshot", tick)

    @made(5104)
    def bell(g):
        strike = H.trim(H.load(BELL(), 0.0, 3.0), -40)[: int(2.4 * SR)]
        strike = hp(strike, 120)
        y = H.pad(strike * np.linspace(1, 0.6, len(strike)), 2.2)
        rattle = lp(H.load(RATTLE(), 0.3, 1.6), 900)
        H.place(y, rattle * 0.35 / max(np.max(np.abs(rattle)), 1e-9) * np.max(np.abs(strike)), 1.1)   # the doors shudder
        H.place(y, rattle[: int(0.6 * SR)] * 0.2 / max(np.max(np.abs(rattle)), 1e-9) * np.max(np.abs(strike)), 2.6)
        return H.to_peak(H.fade(H.room(y, 1.8, 0.35, 2500), 0.002, 0.6), -3)
    H.reg("inc_lift_bell", [BELL(), RATTLE()], "sonniss",
          "The landing's arrival bell (JSE low door-bell tone, its first strike), then the landing doors shuddering in their track (JSE metal rattle, low-passed): no car",
          "oneshot", bell)

    @made(5105)
    def radio(g):
        n_s = 3.4
        n = int(n_s * SR)
        tt = np.arange(n) / SR
        y = np.zeros(n)
        knob = hp(H.trim(H.load(KNOB())), 400)
        H.place(y, knob * 0.7, 0.0)
        warm = np.minimum(1, tt / 0.9) * (tt < 2.9)
        hum = (np.sin(2 * np.pi * 50 * tt) + 0.5 * np.sin(2 * np.pi * 100 * tt) + 0.25 * np.sin(2 * np.pi * 150 * tt)) * 0.05 * warm
        sweep = 0.5 + 0.5 * np.cos(2 * np.pi * np.clip((tt - 0.4) / 2.4, 0, 1) * 1.5)   # the dial passes a station
        hiss = bp(H.noise(n_s), 400, 5000) * 0.18 * warm * (0.4 + 0.6 * sweep)
        crackle = np.zeros(n)
        for k in range(40):
            i = int(g.uniform(0.25, 2.9) * SR)
            crackle[i: i + 60] += g.standard_normal(60) * np.exp(-np.arange(60) / 12) * g.uniform(0.2, 0.8)
        tune = own_clip("os_radio_through_wall")
        start = int(len(tune) * 0.37)
        tune = bp(tune[start: start + int(2.0 * SR)], 300, 3200)
        tune = tune / max(H.rms(tune), 1e-9) * 0.06 * np.hanning(len(tune)) ** 0.5
        H.place(y, tune, 0.9)
        y += hum + hiss + hp(crackle, 1500) * 0.3
        H.place(y, knob * 0.6, 2.95)                                             # off
        y = H.wall(y, 1400, 0)                                                   # through the flat's wall
        return H.to_peak(H.fade(H.room(y, 0.9, 0.25, 3000), 0.001, 0.3), -5)
    H.reg("inc_radio_on", [KNOB()], "sonniss+own",
          "A valve radio switched on in an empty flat, through its wall: Sonic Bat knob clicks, a synthesised mains hum warming and static swept across a station, two seconds of the radio's own tune (os_radio_through_wall)",
          "oneshot", radio)

    @made(5106)
    def creak(g):
        c = H.pitch(H.kload("creak3"), 0.7)
        c = lp(c, 1200)[: int(1.1 * SR)]
        y = H.pad(c * np.linspace(1, 0.3, len(c)), 0.6)
        return H.to_peak(H.fade(H.room(y, 0.7, 0.2, 2000), 0.01, 0.3), -8)
    H.reg("inc_floor_creak", [H.kenney("creak3")], "kenney",
          "A floorboard taking a weight on the far side of a door: Kenney creak slowed and dulled", "oneshot", creak)

    @made(5107)
    def breath(g):
        x = H.trim(H.load(BREATH()), -45)
        x = H.pitch(x, 0.94)
        x = lp(hp(x, 140), 7000)
        y = H.pad(x * np.linspace(0.9, 1.0, len(x)), 0.4)
        return H.to_peak(H.fade(y, 0.02, 0.4), -6)
    H.reg("inc_breath_close", [BREATH()], "sonniss",
          "One slow breath close behind you (344 Audio Zombie Specimens Vol. 2, subject 3, not a take the Matron uses), near human pitch, dry",
          "oneshot", breath)

"""Harrow Court's afternoon and night additions (docs/tomorrow/audio.md "Still to cut"): the dry day street, children
out of school, a passer-by, a dog, a radio through a wall, the last bus, Mrs Rook's door chain, the foil cap off 2B's
pint; and Harker's hunt music (HarrowHuntMusic: a low string drone, a heartbeat pulse, a rising close layer, and the
spotted / caught / lost stings). Registered into tools/hl/sfx_harrow.py's recipes after all the others, so a full run
builds the older clips exactly as before; each recipe here draws from its own seeded generator, so `--only` builds the
same file as a full run.

Sources: Sonniss #GameAudioGDC 2023 (344 Audio UK residential street, 344 Audio children playing at a school, West Wolf
distant town, InspectorJ chains, Systematic Sound Atrox drone), Kenney CC0 (footsteps, latch, clicks, glass, wood) and
own synthesis (numpy/scipy: the dog, the radio's tune, the bus, the foil, the hunt music). Nothing is AI output; the
radio's tune is generated here from a seeded progression (no existing song); children's voices are far off and
low-passed (no intelligible words); no player audio anywhere.
"""
from __future__ import annotations

from contextlib import contextmanager

import numpy as np

from tools.hl import sfx

H = None                    # tools/hl/sfx_harrow as it runs (also as __main__): set by define_all
SR = sfx.SR
lp, hp, bp = sfx.lp, sfx.hp, sfx.bp


def lp4(x, hz):
    return H.lp4(x, hz)
P_STREET = "344 Audio - UK Residential & Industrial"
P_KIDS = "344 Audio - UK Big City Exteriors"
P_CHAINS = "InspectorJ - Essentials 04 Chains"


@contextmanager
def seeded(seed: int):
    """The recipe's own generator (sfx_harrow's noise() and sfx.reverb() draw from it while it runs)."""
    g = np.random.default_rng(seed)
    old_h, old_s = H.rng, sfx.rng
    H.rng = sfx.rng = g
    try:
        yield g
    finally:
        H.rng, sfx.rng = old_h, old_s


def made(seed):
    """Decorator: run a recipe under its own generator."""
    def deco(fn):
        def run():
            with seeded(seed) as g:
                return fn(g)
        return run
    return deco


def periodic_noise(g, n, lo, hi):
    """Band-limited noise that loops exactly (shaped in the frequency domain, so the end runs into the start)."""
    spec = np.fft.rfft(g.standard_normal(n))
    f = np.fft.rfftfreq(n, 1 / SR)
    spec[(f < lo) | (f > hi)] = 0
    y = np.fft.irfft(spec, n)
    return y / max(H.rms(y), 1e-12)


def slow_env(g, n, hz, depth):
    """A slow random swell that loops exactly: 1 +- depth, its fastest change about hz."""
    y = periodic_noise(g, n, 0.0, hz)
    y = y / max(np.max(np.abs(y)), 1e-9)
    return 1 + depth * y


def L(n_seconds, hz):
    """hz rounded so a whole number of cycles fits the loop (the loop is exactly periodic)."""
    return round(hz * n_seconds) / n_seconds


# ---------------------------------------------------------------- the day outside

STREET = lambda: H.S(P_STREET, "AMBSubn_Residential Area")
KIDS = lambda: H.S(P_KIDS, "AMBSchl_EXT Children Playing")


def define_day():
    def street(indoors):
        @made(4101 if indoors else 4102)
        def make(g):
            x = H.bed(STREET(), 40.0)
            town = H.lp(H.fit(H.bed(H.TOWN(), 40.0 + 0.1, start=4.0), len(x)), 5000)   # birds and the town's day
            y = x / H.rms(x) + 0.35 * town / H.rms(town)
            y = H.hp(y, 40)
            if indoors:
                y = H.circular(lambda v: lp4(v, 1800), y) + 0.2 * H.circular(lambda v: lp(v, 4000), y)   # through glass
            return H.to_rms(y, -30 if indoors else -28)
        return make
    H.reg("amb_street_day", [STREET(), H.TOWN()], "sonniss",
          "A UK residential street by day, light distant traffic (344 Audio), with a far town's birds (West Wolf DT03), steadiest 40 s, looped: the roof",
          "loop", street(False))
    H.reg("amb_street_day_in", [STREET(), H.TOWN()], "sonniss",
          "The same day street through closed windows (low-passed 1.8 kHz): the afternoon flats and lobby", "loop", street(True))

    for i, start in enumerate((14.0, 71.0)):
        @made(4110 + i)
        def kids(g, start=start):
            x = H.load(KIDS(), start, 16.0)
            x = H.hp(lp4(x, 1400), 160)                                    # far off: the words gone, the shrieks and laughter left
            x = H.distance(x, 140, 2600)[: len(x) + int(2.0 * SR)]
            e = np.minimum(1, np.arange(len(x)) / (3.0 * SR)) * np.minimum(1, (len(x) - np.arange(len(x))) / (4.5 * SR))
            return H.to_peak(x * e, -6)
        H.reg(f"os_children_street_{i}", [KIDS()], "sonniss",
              "Children playing in a school yard (344 Audio, UK), 16 s, low-passed 1.4 kHz and far off: school out, no words heard",
              "oneshot", kids)

    @made(4120)
    def passerby(g):
        n = 9
        y = np.zeros(int(7.5 * SR))
        for k in range(n):
            s = H.kload(f"footstep_concrete_00{k % 5}")
            gain = np.exp(-((k - n / 2) / (n / 3.2)) ** 2)                  # coming along the pavement, then away
            H.place(y, s * gain * (0.85 + 0.15 * g.random()), 0.4 + k * (0.56 + 0.03 * g.standard_normal()))
        y = H.distance(lp(y, 3000), 12, 6000)[: len(y)]
        return H.to_peak(H.fade(y, 0.05, 0.5), -6)
    H.reg("os_passerby_street", [H.kenney(f"footstep_concrete_00{k}") for k in range(5)], "kenney",
          "Kenney concrete footsteps walked along a pavement past the window and away (a passer-by in the street)", "oneshot", passerby)

    def dog(seed, f0, barks):
        @made(seed)
        def make(g):
            y = np.zeros(int(7.0 * SR))
            at = 0.3
            for k in range(barks):
                d = H.t(0.22)
                f = f0 * (1.25 - 0.45 * d / 0.22) * (1 + 0.04 * g.standard_normal())
                ph = 2 * np.pi * np.cumsum(f) / SR
                src = sum(np.sin(h * ph) / h ** 0.8 for h in range(1, 18))                # a bark's voiced throat
                src = src + 0.6 * H.noise_n(len(d)) * np.exp(-d / 0.03)                    # the onset's breath
                v = sum(H.resonator(src, fk, q) * w for fk, q, w in ((700, 5, 1.0), (1350, 6, 0.6), (2600, 8, 0.3)))
                v = v * sfx.env(len(d), 0.008, 0.16, 3)
                H.place(y, v * (0.8 + 0.2 * g.random()), at)
                at += 0.32 + 0.25 * g.random() if k % 3 != 2 else 1.1 + 0.6 * g.random()
            y = H.distance(H.hp(y, 250), 160, 5000)[: len(y)]
            return H.to_peak(H.fade(H.trim(y, -60), 0.01, 0.8), -6)
        return make
    H.reg("os_dog_far_0", [], "own", "synthetic: a dog barking a few streets away (pitched throat pulses through formants, far off, a town's echo)",
          "oneshot", dog(4130, 480, 5))
    H.reg("os_dog_far_1", [], "own", "synthetic: a smaller dog, further off, three barks", "oneshot", dog(4131, 620, 3))

    @made(4140)
    def radio(g):
        # an invented light-music tune (seeded progression and melody: no existing song) on a 1960s transistor radio
        dur, bpm = 20.0, 112
        beat = 60 / bpm
        n = int(dur * SR)
        y = np.zeros(n)
        key = 174.6                                                          # F3
        prog = [(0, 4, 7), (9, 12, 16), (5, 9, 12), (7, 11, 14)]           # I vi IV V
        scale = [0, 2, 4, 5, 7, 9, 11, 12, 14, 16]
        bars = int(dur / (4 * beat)) + 1
        for b in range(bars):
            chord = prog[b % 4]
            t0 = b * 4 * beat
            for q in range(4):                                               # a comping guitar/organ on each beat
                d = H.t(beat * 0.9)
                tone = sum(np.sin(2 * np.pi * key * 2 ** (c / 12) * d) + 0.4 * np.sin(4 * np.pi * key * 2 ** (c / 12) * d) for c in chord)
                H.place(y, tone * sfx.env(len(d), 0.01, beat * 0.7, 3) * 0.12, t0 + q * beat)
                bd = H.t(beat * 0.95)                                       # walking bass
                bn = chord[0] + (0, 7, 12, 7)[q] - 12
                H.place(y, np.sin(2 * np.pi * key / 2 * 2 ** (bn / 12) * bd) * sfx.env(len(bd), 0.005, beat * 0.8, 2) * 0.35, t0 + q * beat)
                hat = H.hp(H.noise(0.05), 6000) * sfx.env(int(0.05 * SR), 0.001, 0.03, 5) * 0.08          # brushes
                H.place(y, hat, t0 + q * beat + beat / 2)
            for e in range(8):                                               # the tune, eighth notes, mostly chord tones
                if g.random() < 0.25:
                    continue
                st = chord[g.integers(0, 3)] + 12 if g.random() < 0.6 else scale[g.integers(0, len(scale))] + 12
                d = H.t(beat * (0.5 if g.random() < 0.7 else 1.0))
                f = key * 2 ** (st / 12) * (1 + 0.003 * np.sin(2 * np.pi * 5.5 * d))
                ph = 2 * np.pi * np.cumsum(f) / SR
                tone = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.25 * np.sin(3 * ph)) * sfx.env(len(d), 0.02, len(d) / SR, 1.5)
                H.place(y, tone * 0.16, t0 + e * beat / 2)
        y = H.bp(y, 220, 3200)                                               # the small speaker
        y = np.tanh(2.0 * y / max(np.max(np.abs(y)), 1e-9))
        y = y + 0.02 * H.bp(H.noise_n(n), 500, 4000)                         # AM hiss
        y = H.wall(H.room(y, 0.5, 0.2)[:n], 420, 0)
        e = np.minimum(1, np.arange(n) / (2.5 * SR)) * np.minimum(1, (n - np.arange(n)) / (3.5 * SR))
        return H.to_peak(y * e, -6)
    H.reg("os_radio_through_wall", [], "own",
          "synthetic: an invented light-music tune (seeded I-vi-IV-V, walking bass, brushes; no existing song) on a transistor radio, through a party wall",
          "oneshot", radio)


# ---------------------------------------------------------------- the night outside

def define_night():
    @made(4150)
    def bus(g):
        n = 15.0
        y = np.zeros(int(n * SR))
        d = H.t(0.9)
        air = H.hp(H.noise(0.9), 1800) * np.exp(-d / 0.25) * 0.5                          # the brakes let go: pssht
        H.place(y, air, 0.3)
        H.place(y, lp(H.pitch(H.kload("impactMetal_heavy_002"), 0.6), 600) * 0.5, 0.0)   # the doors fold shut
        d = H.t(13.0)
        rpm = np.interp(d, [0, 0.8, 4.0, 4.4, 9.0, 13.0], [11, 13, 26, 18, 30, 31])        # firing rate (Hz): pulls away, a gear, away
        ph = 2 * np.pi * np.cumsum(rpm) / SR
        eng = sum(np.sin(h * ph + g.uniform(0, 6)) / h ** 0.7 for h in range(1, 40))      # a diesel's knock: a rich pulse train
        eng = lp(eng, 900)
        gain = np.interp(d, [0, 1.0, 4.0, 13.0], [0.5, 1.0, 0.9, 0.0]) ** 1.5
        cut = np.interp(d, [0, 4.0, 13.0], [1600, 1000, 300])
        eng = eng * gain
        tyres = H.bp(H.noise(13.0), 300, 5000) * np.interp(d, [0, 2, 6, 13], [0.0, 0.5, 0.4, 0.0]) * 0.4   # the wet road
        body = eng + tyres
        w = np.clip((cut - 300) / 1300, 0, 1)                                              # going away: the highs first
        out = lp(body, 1600) * w + lp(body, 300) * (1 - w)
        H.place(y, out, 0.6)
        y = H.distance(y, 35, 6000)[: len(y)]
        return H.to_peak(H.fade(y, 0.02, 1.5), -5)
    H.reg("os_bus_late", [H.kenney("impactMetal_heavy_002")], "own+kenney",
          "synthetic: the last bus pulling away on a wet street (air brakes let go, a diesel pulse train revving through a gear change and fading, tyre hiss); "
          "the doors a Kenney metal impact", "oneshot", bus)


# ---------------------------------------------------------------- the case's two stand-ins

def define_cues():
    chain = H.S(P_CHAINS, "CHAINMvmt_InsJ_Chains_Metal_Movement_Distant_Very-Short")

    @made(4160)
    def door_chain(g):
        y = np.zeros(int(2.8 * SR))
        H.place(y, H.hp(H.kload("metalLatch"), 300) * 0.7, 0.05)                        # the latch
        creak = H.fit(lp(H.pitch(H.kload("creak2"), 1.2), 2500), int(0.6 * SR)) * sfx.env(int(0.6 * SR), 0.05, 0.45, 2)
        H.place(y, creak * 0.35, 0.25)                                                  # the door opens a crack
        c = H.trim(H.load(chain, 0.0, 1.5), -45)
        c = H.hp(H.pitch(c, 1.35), 900)[: int(0.9 * SR)]                                 # a door chain is small: up, thin
        H.place(y, c * 0.5 / max(np.max(np.abs(c)), 1e-9), 0.45)
        clink = H.hp(H.pitch(H.kload("impactMetal_light_002"), 1.6), 1500)[: int(0.15 * SR)]
        H.place(y, clink * 0.45 / max(np.max(np.abs(clink)), 1e-9), 0.95)                # pulled taut against its keep
        H.place(y, H.hp(H.kload("metalClick"), 800) * 0.25, 1.05)
        stop = lp(H.kload("impactWood_medium_001"), 2500)                                # the door brought up short
        H.place(y, stop * 0.6 / max(np.max(np.abs(stop)), 1e-9), 0.93)
        y = lp(y, 9000)
        return H.to_peak(H.fade(H.room(y, 0.7, 0.2, 4000), 0.002, 0.3), -4)
    H.reg("cue_door_chain", [chain, H.kenney("metalLatch"), H.kenney("creak2"), H.kenney("impactMetal_light_002"), H.kenney("metalClick"),
           H.kenney("impactWood_medium_001")],
          "sonniss+kenney", "Mrs Rook's door on its chain: a latch and a creak (Kenney), a short chain run (InspectorJ) pitched up and thinned, "
          "the door brought up short (Kenney wood) and the chain pulled taut (Kenney metal clink)", "oneshot", door_chain)

    @made(4170)
    def cap(g):
        n = 1.6
        y = np.zeros(int(n * SR))
        # foil: a dense run of tiny crinkles (filtered clicks) as the cap is eased up, then the edge springs free
        times = np.sort(g.uniform(0.1, 0.95, 140))
        for at in times:
            k = H.noise_n(int(0.003 * SR)) * g.uniform(0.2, 1.0)
            H.place(y, k, at)
        y = H.bp(y, 2500, 11000) + 0.3 * H.resonator(y, 5200, 6)
        y = y * (0.4 + 0.6 * np.minimum(1, H.t_n(len(y)) / 0.8))
        pop = H.hp(H.noise(0.02), 3000) * sfx.env(int(0.02 * SR), 0.0005, 0.012, 6) * 3
        H.place(y, pop, 0.98)                                                              # the edge springs free
        lift = lp(H.kload("impactGlass_light_003"), 1800)                              # the pint lifted out of the crate
        y = np.concatenate([np.zeros(int(0.35 * SR)), y])
        H.place(y, lift * 0.5 * np.max(np.abs(y)) / max(np.max(np.abs(lift)), 1e-9), 0.0)
        glass = H.hp(H.kload("impactGlass_light_001"), 1200)
        H.place(y, glass * 0.1 * np.max(np.abs(y)) / max(np.max(np.abs(glass)), 1e-9), 1.43)   # the rim, barely touched
        return H.to_peak(H.fade(H.room(y, 0.5, 0.15, 6000), 0.002, 0.15), -6)
    H.reg("cue_cap_lifted", [H.kenney("impactGlass_light_003"), H.kenney("impactGlass_light_001")], "own+kenney",
          "synthetic: a foil milk-bottle cap eased off (a run of filtered crinkle clicks and the edge springing free); the pint lifted from the crate "
          "and its rim touched (Kenney glass taps, low-passed / quiet)",
          "oneshot", cap)


# ---------------------------------------------------------------- Harker's hunt (HarrowHuntMusic)

def strings(g, n_s, notes, bright=900.0, vib=5.2, voices=4):
    """A low string section that loops exactly: each note a few detuned bowed saws (additive, periodic), slow bow swells,
    a little bow noise. notes: (Hz, gain)."""
    n = int(n_s * SR)
    tt = H.t_n(n)
    y = np.zeros(n)
    for f0, gain in notes:
        for v in range(voices):
            f = L(n_s, f0 * (1 + 0.004 * (v - (voices - 1) / 2)))
            rate = L(n_s, vib * (0.9 + 0.2 * g.random()))
            depth = 0.003 * f
            ph = 2 * np.pi * f * tt + (depth / rate) * np.sin(2 * np.pi * rate * tt + g.uniform(0, 6))
            hmax = int(min(40, 3500 / f))
            saw = sum(np.sin(h * ph) / h for h in range(1, hmax + 1))
            y += saw * slow_env(g, n, 0.25, 0.45) * gain / voices
    y = np.fft.irfft(np.fft.rfft(y) * (1 / (1 + (np.fft.rfftfreq(n, 1 / SR) / bright) ** 4)), n)   # circular low-pass
    bow = periodic_noise(g, n, 1200, 5000) * slow_env(g, n, 0.4, 0.6) * 0.03 * H.rms(y)
    return y + bow


def define_hunt():
    atrox = H.S(H.P_ATROX, "Dark Ambience Drone Sanctuary Of Death")

    @made(4200)
    def drone(g):
        n_s = 32.0
        n = int(n_s * SR)
        y = strings(g, n_s, [(36.71, 0.8), (73.42, 1.0), (110.0, 0.55), (77.78, 0.35)], bright=700)   # D1 D2 A2 and a rubbing Eb2
        dark = H.load(atrox, 40.0, n_s + 3.0)
        dark = H.loop(lp(dark, 600), 3.0)[:n]
        y = y / H.rms(y) + 0.25 * dark / max(H.rms(dark), 1e-9)
        return H.to_rms(y, -24)
    H.reg("hunt_drone", [atrox], "own+sonniss",
          "synthetic: low strings (detuned bowed saws on D1 D2 A2 with a rubbing Eb2, slow bow swells, exactly periodic) over a little of "
          "Systematic Sound's Atrox drone (low-passed): the hunt's bed", "loop", drone)

    @made(4210)
    def pulse(g):
        n_s, bpm = 6.0, 80                                                   # 8 beats; HarrowHuntMusic speeds it up to ~112
        n = int(n_s * SR)
        y = np.zeros(n + int(1.0 * SR))
        beat = 60 / bpm
        for k in range(8):
            at = k * beat
            for off, f_hi, f_lo, gain in ((0.0, 70, 42, 1.0), (0.27, 82, 52, 0.62)):   # lub, dub
                d = H.t(0.32)
                f = f_lo + (f_hi - f_lo) * np.exp(-d / 0.04)
                thump = np.sin(2 * np.pi * np.cumsum(f) / SR) * sfx.env(len(d), 0.004, 0.18, 4)
                thump = thump + 0.15 * lp(H.noise_n(len(d)), 300) * sfx.env(len(d), 0.002, 0.05, 6)
                H.place(y, thump * gain, at + off)
        y[:int(1.0 * SR)] += y[n:]                                           # the last beat's tail runs into the first
        y = y[:n]
        bass = strings(g, n_s, [(36.71, 1.0)], bright=300, voices=2)         # a contrabass pressed on each beat
        pump = np.zeros(n)
        for k in range(8):
            a = int(k * beat * SR)
            m = int(beat * SR)
            pump[a:a + m] = sfx.env(m, 0.03, beat * 0.6, 3)[: n - a]
        y = y / max(np.max(np.abs(y)), 1e-9) + 0.25 * bass * pump / max(np.max(np.abs(bass)), 1e-9)
        return H.to_peak(y, -3)
    H.reg("hunt_pulse", [], "own", "synthetic: a heartbeat (lub-dub sub thumps, 80 bpm) with a contrabass pressed on each beat: the hunt's pulse",
          "loop", pulse)

    @made(4220)
    def close(g):
        # a Shepard-Risset rising glissando of tremolo strings: always rising, never arriving (exactly periodic)
        n_s = 16.0
        n = int(n_s * SR)
        tt = H.t_n(n)
        y = np.zeros(n)
        octaves = 7
        for base_n in (1270, 1273):                                          # f0 = n ln2 / L: each loop ends where it began
            f0 = base_n * np.log(2) / n_s
            for k in range(octaves):
                pos = k + tt / n_s                                           # octaves above f0
                amp = np.exp(-0.5 * ((pos - 3.6) / 1.1) ** 2)                # loudest around 660 Hz, gone at the ends
                ph = 2 * np.pi * f0 * (2 ** k) * n_s / np.log(2) * (2 ** (tt / n_s) - 1)
                fi = f0 * (2 ** k) * 2 ** (tt / n_s)
                tone = sum(w * np.sin(h * ph) * (h * fi < 16000) for h, w in ((1, 1.0), (2, 0.45), (3, 0.25), (4, 0.12)))   # no aliasing
                y += tone * amp
        trem = 0.6 + 0.4 * np.sin(2 * np.pi * L(n_s, 7.5) * tt) ** 2
        y = y * trem
        y = y + periodic_noise(g, n, 2500, 7000) * 0.05 * H.rms(y) * trem    # the bows' scratch
        y = H.to_rms(y, -26)
        i = int(np.argmin(np.abs(np.diff(y, append=y[0]))[: n // 4]))       # start the (periodic) loop where it is still
        return np.roll(y, -(i + 1))
    H.reg("hunt_close", [], "own",
          "synthetic: a Shepard-Risset rising glissando of tremolo strings (exactly periodic): the hunt's close layer, it never stops rising",
          "loop", close)

    @made(4230)
    def spotted(g):
        n_s = 3.0
        n = int(n_s * SR)
        tt = H.t_n(n)
        e = sfx.env(n, 0.01, 1.4, 2.5)
        cluster = strings(g, n_s, [(73.42, 1.0), (77.78, 0.8), (87.31, 0.6), (146.8, 0.5)], bright=2500, voices=3) * e
        f = 600 * 2 ** (1.6 * np.minimum(1, tt / 1.2))                      # a screech rising a few semitones
        ph = 2 * np.pi * np.cumsum(f) / SR
        screech = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.3 * np.sin(3 * ph)) * (0.6 + 0.4 * np.sin(2 * np.pi * 11 * tt) ** 2)
        screech *= np.minimum(1, tt / 0.15) * np.exp(-np.maximum(0, tt - 1.2) / 0.4)
        hit = lp(H.pitch(H.kload("impactPunch_heavy_001"), 0.5), 400)
        y = cluster / H.rms(cluster) * 0.5 + screech * 0.25
        H.place(y, hit * 1.2 / max(np.max(np.abs(hit)), 1e-9), 0.0)
        return H.to_peak(H.fade(H.room(y, 1.6, 0.3, 3000)[:n + int(0.8 * SR)], 0.001, 0.6), -2)
    H.reg("hunt_spotted", [H.kenney("impactPunch_heavy_001")], "own+kenney",
          "synthetic: a string stab (a low cluster sforzando) and a screech rising, over a low hit (Kenney punch pitched down): he has seen you",
          "oneshot", spotted)

    @made(4240)
    def caught(g):
        n_s = 5.0
        n = int(n_s * SR)
        e = sfx.env(n, 0.005, 2.6, 2.2)
        cluster = strings(g, n_s, [(36.71, 1.0), (73.42, 1.0), (77.78, 1.0), (82.41, 0.8), (155.6, 0.6), (164.8, 0.5)], bright=3000, voices=3) * e
        hit = lp(H.pitch(H.kload("impactPlate_heavy_001"), 0.45), 800)
        y = cluster / H.rms(cluster) * 0.5
        H.place(y, hit * 1.5 / max(np.max(np.abs(hit)), 1e-9), 0.0)
        return H.to_peak(H.fade(H.room(y, 2.2, 0.35, 2500)[:n + int(1.0 * SR)], 0.001, 1.0), -1.5)
    H.reg("hunt_caught", [H.kenney("impactPlate_heavy_001")], "own+kenney",
          "synthetic: a full low string cluster struck with a heavy hit (Kenney plate pitched down), dying away: he has you", "oneshot", caught)

    @made(4250)
    def lost(g):
        n_s = 7.0
        n = int(n_s * SR)
        tt = H.t_n(n)
        y = np.zeros(n)
        for f0, gain in ((73.42, 1.0), (110.0, 0.6), (77.78, 0.4)):
            for v in range(3):
                f = f0 * (1 + 0.004 * (v - 1)) * 2 ** (-np.minimum(1, tt / 6.0) * 5 / 12)   # falling a fourth
                ph = 2 * np.pi * np.cumsum(f) / SR
                y += sum(np.sin(h * ph) / h for h in range(1, int(3000 / f0))) * gain
        y = lp4(y, 700) * np.minimum(1, tt / 0.8) * np.exp(-tt / 2.4)
        return H.to_peak(H.fade(H.room(y, 2.0, 0.3, 1500)[:n], 0.01, 1.5), -6)
    H.reg("hunt_lost", [], "own", "synthetic: the low strings sinking a fourth and dying away: the hunt is over (for now)", "oneshot", lost)


def define_all(harrow):
    """Register the recipes into sfx_harrow's (the running module, passed in: it may be __main__)."""
    global H
    H = harrow
    define_day()
    define_night()
    define_cues()
    define_hunt()

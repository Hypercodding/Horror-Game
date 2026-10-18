"""Harrow Court's sound for Tomorrow's Files (research/31 §3, §10; P7): the building's beds per level and state, the
positional loops, the random one-shots, footsteps per surface, the case's cues, the stage stingers and the office phone.
Every clip named in data/audio/harrow_court.yaml is made here.

    tools/.venv/bin/python -m tools.hl.fetch_harrow_audio      # the recordings (once; audio_incoming/ is git-ignored)
    tools/.venv/bin/python -m tools.hl.sfx_harrow              -> unity/Assets/Resources/HarrowAudio/*.wav (48 kHz mono 16-bit)
    tools/.venv/bin/python -m tools.hl.sfx_harrow --log        ... and a provenance line for each (tools/provenance add)
    tools/.venv/bin/python -m tools.hl.sfx_harrow --only amb_  ... only the clips whose names start so

Sources, by what sounds real and what can only be made:
  - recordings (the realism): Sonniss #GameAudioGDC 2023 (royalty-free, commercial, no attribution, editing allowed;
    provenance/terms/Sonniss_GDC2023_License.pdf): UK residential room tones, old hotel corridor and staircase tones,
    an industrial boiler room, a harbour wall, a distant port town, rain, rooftop wind, fluorescent hum, a wall phone's
    rotary dial, clocks, a light switch, a wooden door, a toilet flushed, a vacuum cleaner, milk bottles, a quiet room
    with people in it. Kenney Impact Sounds + RPG Audio (CC0): footsteps, knocks, latches, wood and metal impacts.
  - own synthesis (numpy/scipy, tools/hl/sfx.py building blocks) where a thing is electric or tonal and can be modelled
    exactly (the telephone bell, the door buzzer, mains hum, a fridge, the lift motor, sirens, a ship's horn, tape hiss,
    a line's static, an answering machine's beep), and where no licensed recording exists (the piano through the wall,
    the Pryces' row, the baby upstairs, a breath on the line, the radio-style voices of D-23). Those are flagged
    `synthetic` in their provenance note: through a wall or a telephone line they may pass; up close they would not.
Nothing here is AI output; no voice is a real person's; the radio-style voices are noise shaped like speech (no words).
Loops are seamless (equal-power crossfade of the tail into the head) and taken from the steadiest stretch of a recording
(no door slam in a room tone); every clip is normalised to a loudness by its role so data/audio volumes mean the same.
"""
from __future__ import annotations

import argparse
import subprocess
import sys
from fractions import Fraction
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy import signal

from tools.hl import sfx

SR = sfx.SR
ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "audio_incoming"
OUT = ROOT / "unity/Assets/Resources/HarrowAudio"
ECHO = ROOT / "unity/Assets/Resources/Echo"
rng = np.random.default_rng(1964)
sfx.rng = rng                      # sfx.noise() and sfx.reverb() draw from this run's generator

LIC = {
    "sonniss": "Sonniss #GameAudioGDC 2023 EULA: royalty-free, commercial, no attribution (provenance/terms/Sonniss_GDC2023_License.pdf)",
    "kenney": "CC0 1.0 (provenance/terms/Kenney_CC0_License.txt)",
    "own": "own work (synthesised in tools/hl/sfx_harrow.py)",
}

# ---------------------------------------------------------------- sources

SON = "sonniss_gdc2023"
P_ROOM = "344 Audio - UK Residential Room Tones"
P_HOTEL = "West Wolf - Quiet Hotels At Night Vol.2"
P_BOIL = "Ivo Vicic - Industrial gas boiler room"
P_SEA = "Ivo Vicic - Northern Mediterranean soundscapes - Adriatic sea"
P_CITY = "West Wolf - Distant Cities And Morning Parks"
P_HUM = "CB Sound Design - Defect – Hum, Noise And Glitches"
P_RAIN = "InspectorJ - Essentials 06 Rain"
P_WIND = "toneglowlibraries - Wind and Rain Interior"
P_SCHOOL = "West Wolf - Quiet School Ambiences"
P_LIFE = "TheWorkRoom Audio Post - Human Presence In Quiet Rooms"
P_EVERY = "SmartSoundFX - Everyday Life 01"
P_CLOCK = "InspectorJ - Essentials 02 Clocks"
P_MECH = "Justsoundeffects - Clocks and Mechanics"
P_PHONE = "Joshua Reinhardt - The Ultimate Phone Bundle"
P_DOORS = "Justsoundeffects - Doors"
P_METAL = "Justsoundeffects - Metal Movements"
P_VAC = "Badlands Sound - Retro Vacuum"
P_ATROX = "Systematic Sound - Tonal Elements Atrox – Horror & Tension Elements"
P_TENSION = "Federico Soler Fernandez - Complex Cinematic Tension Sounds"
P_HAUNT = "344 Audio - Haunting Ambiences Vol. 2"
KEN_I = "kenney/impact-sounds/Audio"
KEN_R = "kenney/rpg-audio/Audio"


def S(pack: str, prefix: str) -> str:
    """The relative path (under audio_incoming/) of the one file of a Sonniss pack whose name starts so."""
    hits = sorted((SRC / SON / pack).glob(prefix + "*"))
    if not hits:
        raise SystemExit(f"sfx_harrow: missing source {pack} / {prefix}* (run tools/.venv/bin/python -m tools.hl.fetch_harrow_audio)")
    return f"{SON}/{pack}/{hits[0].name}"


_CACHE: dict = {}


def load(rel: str, start: float = 0.0, dur: float | None = None, channel: str = "mix") -> np.ndarray:
    """Mono at 48 kHz from a recording, reading only the frames asked (the sources are long 96 kHz files)."""
    key = (rel, start, dur, channel)
    if key not in _CACHE:
        _CACHE[key] = _load(rel, start, dur, channel)
    return _CACHE[key].copy()


def _load(rel: str, start: float, dur: float | None, channel: str) -> np.ndarray:
    path = SRC / rel
    info = sf.info(str(path))
    a = int(start * info.samplerate)
    b = None if dur is None else a + int(dur * info.samplerate)
    data, sr = sf.read(str(path), start=a, stop=b, always_2d=True, dtype="float32")
    if channel == "left":
        x = data[:, 0]
    else:
        x = data[:, :2].mean(axis=1)                                 # 5.1: front left and right only
    if sr != SR:
        fr = Fraction(SR, sr).limit_denominator(1000)
        x = signal.resample_poly(x, fr.numerator, fr.denominator)
    return x.astype(np.float64)


def duration(rel: str) -> float:
    return sf.info(str(SRC / rel)).duration


def echo_clip(name: str) -> np.ndarray:
    x, sr = sf.read(str(ECHO / f"{name}.wav"), dtype="float32")
    return x.astype(np.float64)


# ---------------------------------------------------------------- processing

lp, hp, bp, resonator, env = sfx.lp, sfx.hp, sfx.bp, sfx.resonator, sfx.env


def t(seconds):
    return np.arange(int(seconds * SR)) / SR


def noise(seconds):
    return rng.standard_normal(int(seconds * SR))


def noise_n(n):
    return rng.standard_normal(n)


def t_n(n):
    return np.arange(n) / SR


def fit(x, n):
    """Exactly n samples: cut or padded with silence."""
    return x[:n] if len(x) >= n else np.concatenate([x, np.zeros(n - len(x))])


def lp4(x, hz):
    return signal.sosfilt(signal.butter(4, hz, "lowpass", fs=SR, output="sos"), x)


def hp4(x, hz):
    return signal.sosfilt(signal.butter(4, hz, "highpass", fs=SR, output="sos"), x)


def shelf_high(x, hz, gain_db):
    """High shelf: the band above hz raised or lowered by gain_db."""
    return x + (10 ** (gain_db / 20) - 1) * hp(x, hz)


def pitch(x, factor):
    """Resample: factor < 1 is slower and deeper."""
    fr = Fraction(factor).limit_denominator(200)
    return signal.resample_poly(x, fr.denominator, fr.numerator)


def trim(x, db=-50.0):
    thr = 10 ** (db / 20) * max(np.max(np.abs(x)), 1e-9)
    idx = np.where(np.abs(x) > thr)[0]
    return x[idx[0]: idx[-1] + 1] if len(idx) else x


def fade(x, fin=0.005, fout=0.05):
    y = x.copy()
    a, b = int(fin * SR), int(fout * SR)
    if a:
        y[:a] *= np.linspace(0, 1, a)
    if b:
        y[-b:] *= np.linspace(1, 0, b)
    return y


def pad(x, seconds):
    return np.concatenate([x, np.zeros(int(seconds * SR))])


def place(x, clip, at, gain=1.0):
    i = int(at * SR)
    n = min(len(clip), len(x) - i)
    if n > 0 and i >= 0:
        x[i:i + n] += clip[:n] * gain
    return x


def rms(x):
    return float(np.sqrt(np.mean(x ** 2)) + 1e-12)


def db(x):
    return 20 * np.log10(rms(x))


def to_rms(x, target_db, ceiling_db=-1.0):
    """Loudness by role: RMS to target, then a soft limiter under the ceiling (no clipped peaks)."""
    y = x / rms(x) * 10 ** (target_db / 20)
    lim = 10 ** (ceiling_db / 20)
    knee = lim * 0.7
    a = np.abs(y)
    return np.where(a > knee, np.sign(y) * (knee + (lim - knee) * np.tanh((a - knee) / (lim - knee))), y)


def to_peak(x, peak_db=-3.0):
    return x / max(np.max(np.abs(x)), 1e-9) * 10 ** (peak_db / 20)


_STEADY: dict = {}


def steadiest(rel: str, seconds: float, step: float = 2.0, skip: float = 3.0) -> float:
    key = (rel, seconds, step, skip)
    if key not in _STEADY:
        _STEADY[key] = _steadiest(rel, seconds, step, skip)
    return _STEADY[key]


def _steadiest(rel: str, seconds: float, step: float, skip: float) -> float:
    """Start time of the steadiest window of a recording: the least loudness variation and no sudden peaks (a room tone
    with no door slam, a rain loop with no thunder). Objective, since nobody here can listen."""
    x = load(rel)
    hop = int(0.1 * SR)
    frames = np.sqrt(np.convolve(x ** 2, np.ones(hop) / hop, "valid")[::hop] + 1e-12)
    ldb = 20 * np.log10(frames)
    win = int(seconds / 0.1)
    best, best_t = None, skip
    total = len(x) / SR
    s = skip
    while s + seconds <= total - 1.0:
        i = int(s / 0.1)
        w = ldb[i:i + win]
        if len(w) < win:
            break
        score = np.std(w) + 0.5 * max(0.0, np.max(w) - np.median(w) - 6.0)
        if best is None or score < best:
            best, best_t = score, s
        s += step
    return best_t


def loop(x, xfade=3.0):
    """Seamless loop: the tail crossfaded (equal power) into the head."""
    f = int(xfade * SR)
    y = x[f:].copy()
    w = np.linspace(0, np.pi / 2, f)
    y[-f:] = x[-f:] * np.cos(w) + x[:f] * np.sin(w)
    return y


def seam_ok(y) -> bool:
    """The loop point is not a click: the last and first 20 ms match in level and the sample jump is small."""
    n = int(0.02 * SR)
    a, b = y[-n:], y[:n]
    peak = max(np.max(np.abs(y)), 1e-9)
    jump = abs(y[-1] - y[0])
    quiet_end = db(a) < 20 * np.log10(peak) - 50                        # a gated loop (the bell's cadence) ends in silence
    return jump < 0.2 * peak and (quiet_end or abs(db(a) - db(b)) < 6.0)


def circular(f, x, pre=1.0):
    """A filter on a loop without a start transient: run it over the loop's own tail first, then keep the loop."""
    k = int(pre * SR)
    return f(np.concatenate([x[-k:], x]))[k:]


def bed(rel, seconds=60.0, start=None, xfade=3.0):
    """A loop from the steadiest stretch of a recording."""
    st = steadiest(rel, seconds + xfade) if start is None else start
    return loop(load(rel, st, seconds + xfade), xfade)


def wall(x, cutoff=330.0, gain_db=-8.0):
    """Heard through a party wall: the highs gone, a little of the low body kept."""
    y = lp4(x, cutoff) + 0.25 * lp(bp(x, 60, 180), 220)
    return y * 10 ** (gain_db / 20)


def ceiling(x, cutoff=230.0):
    """Heard through a concrete floor from above: thumps and the lowest voice of things."""
    return lp4(x, cutoff) * 1.0 + 0.4 * lp(x, 90)


def telephone(x, drive=1.6):
    """A 1960s line: 300-3400 Hz, the carbon microphone's grit, a little mains hum."""
    y = bp(bp(x, 300, 3400), 280, 3600)
    y = np.tanh(drive * y / max(np.max(np.abs(y)), 1e-9)) * np.max(np.abs(y))
    y = bp(y, 300, 3400, 4)                                             # the grit stays inside the band
    hum = 0.004 * np.sin(2 * np.pi * 50 * np.arange(len(y)) / SR) * np.max(np.abs(y))
    return y + hum


def room(x, seconds=0.9, wet=0.18, bright=4000):
    return sfx.reverb(x, seconds, wet, bright)


def distance(x, metres, bright=12000):
    """Air and distance: highs absorbed with range, a long diffuse tail from the buildings around."""
    cut = max(500.0, bright / (1 + metres / 40))
    y = lp(x, cut)
    return sfx.reverb(y, 2.4, min(0.9, 0.2 + metres / 200), cut * 0.7)


# ---------------------------------------------------------------- the recipes

R: dict[str, tuple] = {}


def recipe(name, sources, licence, note, kind="loop"):
    def deco(fn):
        R[name] = (fn, sources, licence, note, kind)
        return fn
    return deco


def reg(name, sources, licence, note, kind, fn):
    R[name] = (fn, sources, licence, note, kind)


# ---- room tones (beds)

def _tone(rel, lowpass=None, gain=0.0, seconds=60.0, extra=None):
    def make():
        x = bed(rel, seconds)
        if lowpass:
            x = lp(x, lowpass)
        if extra is not None:
            x = x + extra(len(x))
        return to_rms(x, -30 + gain)
    return make


ROOM_BED = lambda: S(P_ROOM, "AMBRoom_Bedroom")
ROOM_DOWN = lambda: S(P_ROOM, "AMBRoom_Groundfloor")
CORRIDOR = lambda: S(P_HOTEL, "AMBRoom_Hotel Corridor")
STAIR = lambda: S(P_HOTEL, "AMBRoom_Hotel Staircase - Room Tone - HS03")
STAIR_LIFT = lambda: S(P_HOTEL, "AMBRoom_Hotel Staircase - Room Tone - HS07")
BOILER = lambda: S(P_BOIL, "23 Industrial")
PIPES = lambda: S(P_BOIL, "29 Industrial")
BOILER_STOPS = lambda: S(P_BOIL, "20 Industrial")
HARBOUR = lambda: S(P_SEA, "157 Urban_island")
TOWN = lambda: S(P_CITY, "AMBUrbn_Distant Town")
PORT = lambda: S(P_CITY, "AMBInd_Industrial Town")
RAIN = lambda: S(P_RAIN, "RAINConc")
RAIN_WIN = lambda: S(P_WIND, "Rain, Interior, Window")
ROOF_WIND = lambda: S(P_WIND, "Wind, Interior, Rooftop")
GUSTS = lambda: S(P_HAUNT, "Strong Wind Gusts")
LIFE = lambda: S(P_LIFE, "QR001")
HUM21 = lambda: S(P_HUM, "DEFECT_Noise_Hum_Buzz_21")
HUM4 = lambda: S(P_HUM, "DEFECT_Noise_Hum_Buzz_4")


def define_beds():
    reg("amb_tone_flat", [ROOM_BED()], "sonniss", "UK residential bedroom room tone, steadiest 60 s, looped", "loop",
        _tone(ROOM_BED()))
    reg("amb_tone_night", [ROOM_BED()], "sonniss",
        "UK residential bedroom room tone, steadiest 60 s, darker (low-passed 1.8 kHz) and quieter: the dead night", "loop",
        _tone(ROOM_BED(), lowpass=1800, gain=-4))
    reg("amb_tone_lobby", [ROOM_DOWN()], "sonniss", "UK residential ground floor room tone, steadiest 60 s, looped", "loop",
        _tone(ROOM_DOWN()))
    reg("amb_tone_lobby_night", [ROOM_DOWN()], "sonniss", "UK ground floor room tone, darker and quieter (night)", "loop",
        _tone(ROOM_DOWN(), lowpass=2000, gain=-4))
    reg("amb_corridor", [CORRIDOR()], "sonniss", "Old hotel corridor at night (quiet, empty), steadiest 60 s, looped", "loop",
        _tone(CORRIDOR(), gain=-1))
    reg("amb_stair_core", [STAIR()], "sonniss", "Hotel service staircase room tone, steadiest 50 s, looped", "loop",
        _tone(STAIR(), seconds=50))
    reg("amb_stair_core_lift", [STAIR_LIFT()], "sonniss", "Hotel staircase with lifts in the evening, steadiest 60 s, looped",
        "loop", _tone(STAIR_LIFT()))

    def basement():
        x = circular(lambda v: lp(v, 260), bed(BOILER(), 60)) * 0.8 + circular(lambda v: lp(v, 700), bed(PIPES(), 60)) * 0.4   # through the walls
        return to_rms(x, -30)
    reg("amb_tone_basement", [BOILER(), PIPES()], "sonniss",
        "Boiler room tone and pipework, low-passed (260/700 Hz): the boiler heard through the basement walls", "loop", basement)

    reg("amb_boiler_room", [PIPES()], "sonniss", "Industrial boiler room, pipes and installations, steadiest 60 s", "loop",
        _tone(PIPES(), gain=4))
    reg("amb_boiler_close", [BOILER()], "sonniss", "Industrial gas boiler, near (positional loop at the boiler)", "loop",
        _tone(BOILER(), gain=6))

    def pipes(cut, gain):
        def make():
            return to_rms(lp(hp(bed(PIPES(), 45), 60), cut), -30 + gain)
        return make
    reg("amb_pipes_running", [PIPES()], "sonniss", "Pipework in the boiler room, low-passed 1.6 kHz (water moving)", "loop", pipes(1600, 0))
    reg("amb_pipes_cold", [PIPES()], "sonniss", "Pipework, low-passed 500 Hz and quieter (the night's cooling pipes)", "loop", pipes(500, -5))

    def rain(src, cut, gain, secs=60.0):
        def make():
            x = bed(src(), secs, xfade=2.0)
            if cut:
                x = lp4(x, cut)
            return to_rms(x, -30 + gain)
        return make
    reg("amb_rain_street", [RAIN()], "sonniss", "Moderate rain on concrete (InspectorJ), low-passed 2.5 kHz: the street through the door", "loop",
        rain(RAIN, 2500, 0, 26.0))
    reg("amb_rain_open", [RAIN()], "sonniss", "Moderate rain on concrete (InspectorJ), full: the roof", "loop", rain(RAIN, None, 2, 26.0))
    reg("amb_rain_muffled", [RAIN()], "sonniss", "Rain, low-passed 400 Hz: the basement under the street", "loop", rain(RAIN, 400, -4, 26.0))
    reg("amb_rain_window", [RAIN_WIN()], "sonniss", "Rain on a window, recorded inside (fat raindrops), steadiest 60 s", "loop",
        rain(RAIN_WIN, 6000, 0))

    def roof_wind():
        a = bed(ROOF_WIND(), 60)
        g = hp(bed(GUSTS(), 60), 120)
        return to_rms(a + 0.18 * g / rms(g) * rms(a), -27)
    reg("amb_roof_wind", [ROOF_WIND(), GUSTS()], "sonniss", "Rooftop wind (interior, soft whoosh) with a little of strong gusts under it", "loop", roof_wind)

    def harbour(cut, gain):
        def make():
            w = bed(HARBOUR(), 40, xfade=3.0)
            w = np.tile(w, 2)[: int(60 * SR)] if len(w) < 60 * SR else w
            town = lp(fit(bed(TOWN(), len(w) / SR + 0.1, start=62.0), len(w)), 1300)   # its birds are daytime: kept out
            x = w * 0.7 / rms(w) + town * 0.5 / rms(town)
            if cut:
                x = lp4(x, cut)
            return to_rms(x, -30 + gain)
        return make
    reg("amb_harbour_night", [HARBOUR(), TOWN()], "sonniss",
        "Water lapping against a harbour wall and a ship's hull, with a far town and a distant ship (the view from the roof)", "loop",
        harbour(None, 0))
    reg("amb_harbour_far", [HARBOUR(), TOWN()], "sonniss", "The harbour and town, low-passed 700 Hz (heard from inside the flats)", "loop",
        harbour(700, -6))
    reg("amb_port_city", [PORT()], "sonniss", "Industrial town at night: city hum, electric buzz (the port), steadiest 60 s", "loop",
        _tone(PORT()))

    def life(cut, gain, start_shift):
        def make():
            st = (steadiest(LIFE(), 45) + start_shift) % 60
            x = loop(load(LIFE(), st, 48), 3.0)
            return to_rms(wall(x, cut, 0), -32 + gain)
        return make
    reg("amb_life_walls", [LIFE()], "sonniss",
        "People in a quiet room (5.1 front pair), through a party wall (low-passed 330 Hz): neighbours, no words", "loop", life(330, 0, 0))
    reg("amb_life_above", [LIFE()], "sonniss", "People in a quiet room through a concrete floor (low-passed 200 Hz)", "loop", life(200, -3, 30))

    def tv(cut, gain, start):
        def make():
            x = loop(load(LIFE(), start, 43), 3.0)
            x = bp(x, 180, 3500)                                            # a television's small speaker
            x = x + 0.05 * noise_n(len(x)) * rms(x)
            return to_rms(wall(x, cut, 0), -30 + gain)
        return make
    reg("amb_tv_through_wall", [LIFE()], "sonniss",
        "People talking (a busy quiet room) band-limited like a TV speaker, through a wall (380 Hz): words never heard", "loop", tv(380, 0, 20))
    reg("amb_pryces_tv", [LIFE()], "sonniss", "Another stretch of the same, through the Pryces' wall", "loop", tv(330, -2, 64))

    def fluorescent(failing):
        def make():
            a = load(HUM21(), 0.7, 8.0)                                   # the steady stretches (the rest glitches)
            b = load(HUM4(), 0.6, 5.0) if not failing else load(HUM4(), 0.6, 10.5)
            n = int(30 * SR)
            x = np.tile(np.concatenate([a, b]), 4)[:n]
            x = loop(np.concatenate([x, x[: int(2 * SR)]]), 2.0)
            tt = t_n(len(x))
            buzz = sum(np.sin(2 * np.pi * 100 * k * tt) / k ** 1.5 for k in range(1, 9)) * 0.15 * rms(x) / 0.1
            y = hp(x, 80) + buzz
            if failing:
                # the starter's tink, the tube dropping out and catching again (seeded: the same tube every build)
                g = np.ones(len(y))
                for at in rng.uniform(1, len(y) / SR - 2, 9):
                    i = int(at * SR)
                    span = int(rng.uniform(0.05, 0.4) * SR)
                    g[i:i + span] *= rng.uniform(0.0, 0.3)
                    tink = resonator(hp(noise(0.05), 2500), 3200, 30) * env(int(0.05 * SR), 0.0003, 0.02, 8)
                    place(y, tink * 3 * rms(y) / max(rms(tink), 1e-9), at + span / SR)
                y = y * lp(g, 40)
            return to_rms(y, -28)
        return make
    reg("amb_fluorescent", [HUM21(), HUM4()], "sonniss+own",
        "Recorded hum/buzz (CB Sound Design Defect) looped with a synthesised 100 Hz tube buzz under it", "loop", fluorescent(False))
    reg("amb_fluorescent_failing", [HUM21(), HUM4()], "sonniss+own",
        "The same tube failing: dropouts and the starter's tink (synthesised) over the recorded hum", "loop", fluorescent(True))


# ---- synthesised loops (electric things: modelled, not imitated)

def define_synth_loops():
    def motor_idle():
        n = 40
        tt = t(n)
        hum = sum(np.sin(2 * np.pi * 100 * k * tt + rng.uniform(0, 6)) / k ** 1.2 for k in range(1, 10))
        hum *= 1 + 0.04 * np.sin(2 * np.pi * 0.31 * tt)
        contactor = np.sign(np.sin(2 * np.pi * 50 * tt)) * 0.03                  # a relay coil's buzz
        fan = bp(noise(n), 200, 1800) * 0.15                                       # the motor's cooling fan
        x = hum * 0.4 + contactor + fan
        x = room(x, 1.2, 0.3, 3000)[: len(tt)]
        return to_rms(loop(x, 2.0), -28)
    reg("amb_lift_motor_idle", [], "own", "synthetic: transformer hum (100 Hz series), a relay coil's 50 Hz buzz, a fan; the lift motor at rest",
        "loop", motor_idle)

    def motor_room():
        x = load(STAIR_LIFT(), steadiest(STAIR_LIFT(), 45), 48)
        x = lp(x, 900)
        tt = t_n(len(x))
        hum = sum(np.sin(2 * np.pi * 100 * k * tt) / k ** 1.4 for k in range(1, 7)) * 0.2 * rms(x) / 0.1
        wind = bp(noise_n(len(x)), 150, 900) * rms(x) * 0.6 * (0.6 + 0.4 * np.sin(2 * np.pi * tt / 11) ** 2)
        return to_rms(loop(x + hum + wind, 3.0), -30)
    reg("amb_lift_motor_room", [STAIR_LIFT()], "sonniss+own",
        "Hotel staircase with lifts, low-passed, with a synthesised transformer hum and wind under the roof", "loop", motor_room)

    def fridge():
        n = 32
        tt = t(n)
        hum = (np.sin(2 * np.pi * 50 * tt) * 0.5 + np.sin(2 * np.pi * 100 * tt) * 0.35 + np.sin(2 * np.pi * 150 * tt) * 0.12)
        hum *= 1 + 0.08 * np.sin(2 * np.pi * 0.7 * tt)
        rattle = bp(noise(n), 300, 1200) * 0.02 * (np.sin(2 * np.pi * 50 * tt) > 0.95)
        gurgle = np.zeros(len(tt))
        for at in rng.uniform(2, n - 3, 6):
            d = t(rng.uniform(0.6, 1.5))
            bub = bp(noise_n(len(d)), 500, 1800) * (np.sin(2 * np.pi * rng.uniform(7, 14) * d) > 0.3) * env(len(d), 0.1, len(d) / SR, 2)
            place(gurgle, bub * 0.05, at)
        x = lp(hum * 0.4 + rattle + gurgle, 2500)
        x = room(x, 0.5, 0.15)[: len(tt)]
        return to_rms(loop(x, 2.0), -30)
    reg("amb_fridge", [], "own", "synthetic: a 1960s fridge compressor (50/100/150 Hz), its rattle and refrigerant gurgles", "loop", fridge)

    def clock_lobby():
        x = load(S(P_CLOCK, "CLOCKTick_InsJ_Clock-03"))                            # one tick a second, 8 s, made to loop
        n = int(round(len(x) / SR)) * SR
        x = np.concatenate([x, np.zeros(max(0, n - len(x)))])[:n]
        return to_rms(hp(x, 120), -30, -3)
    reg("amb_clock_lobby", [S(P_CLOCK, "CLOCKTick_InsJ_Clock-03")], "sonniss", "A wall clock ticking once a second (InspectorJ), trimmed to whole seconds",
        "loop", clock_lobby)

    def darkroom():
        x = lp(bed(ROOM_BED(), 40), 3000) * 0.6
        tt = t_n(len(x))
        x = x + sum(np.sin(2 * np.pi * 100 * k * tt) / k ** 2 for k in range(1, 6)) * rms(x) * 0.25    # the safelight transformer
        drip = np.zeros(len(x))
        for at in np.arange(3.1, len(x) / SR - 1, 6.7):
            d = t(0.2)
            f = rng.uniform(1100, 1700)
            place(drip, np.sin(2 * np.pi * f * (1 - 0.3 * d / 0.2) * d) * env(len(d), 0.001, 0.07, 6) * rms(x) * 3, at)
        return to_rms(loop(x + room(drip, 0.6, 0.3)[: len(x)], 2.0), -31)
    reg("amb_darkroom", [ROOM_BED()], "sonniss+own", "A small bathroom's tone (UK room tone) with a safelight transformer hum and a tray drip (synthesised)",
        "loop", darkroom)


# ---- one-shots

def kenney(name):
    folder = KEN_I if name.startswith(("footstep", "impact")) else KEN_R
    return f"{folder}/{name}.ogg"


def kload(name):
    return trim(load(kenney(name)))


def define_oneshots():
    for i in range(3):
        src = [kenney(f"impactMetal_heavy_00{i}"), kenney(f"impactMetal_medium_00{i + 1}")]

        def knock(i=i, src=src):
            a = pitch(kload(f"impactMetal_heavy_00{i}"), 0.55 + 0.08 * i)
            b = pitch(kload(f"impactMetal_medium_00{i + 1}"), 0.7)
            x = pad(a, 2.0)
            place(x, b * 0.5, 0.11 + 0.05 * i)
            x = lp(x, 1400)
            x = resonator(x, 180 + 40 * i, 6) * 0.6 + x                              # the pipe run rings
            return to_peak(fade(room(x, 1.6, 0.4, 2500), 0.002, 0.3), -4)
        reg(f"os_pipe_knock_{i}", src, "kenney", "Kenney metal impacts pitched down, low-passed, with a pipe resonance and a long tail (water hammer in the riser)",
            "oneshot", knock)

    for i in range(3):
        def tick(i=i):
            x = hp(pitch(kload(f"impactMetal_light_00{i + 1}"), 1.3 + 0.15 * i), 900)
            x = x[: int(0.12 * SR)] * env(min(len(x), int(0.12 * SR)), 0.0005, 0.04, 6)
            y = np.zeros(int(1.6 * SR))
            for k, at in enumerate((0.0, 0.31 + 0.1 * i, 0.9)[: 2 + (i % 2)]):     # a radiator ticks as it warms or cools
                place(y, x * (1 - 0.3 * k), at)
            return to_peak(fade(room(y, 0.7, 0.25), 0.001, 0.1), -6)
        reg(f"os_radiator_tick_{i}", [kenney(f"impactMetal_light_00{i + 1}")], "kenney",
            "Kenney light metal impacts pitched up and shortened: a cast-iron radiator ticking", "oneshot", tick)

    for i in range(2):
        def drip(i=i):
            y = np.zeros(int(1.2 * SR))
            for k in range(2 + i):
                d = t(0.25)
                f = rng.uniform(900, 2000)
                place(y, np.sin(2 * np.pi * (f * (1 - 0.35 * d / 0.25)) * d) * env(len(d), 0.001, 0.08, 6) * rng.uniform(0.5, 1), 0.05 + k * rng.uniform(0.3, 0.5))
            return to_peak(room(y, 1.2, 0.35), -8)
        reg(f"os_drip_{i}", [], "own", "synthetic: water drops falling in a pipe (falling sine 'plinks') with a tiled tail", "oneshot", drip)

    for i in range(2):
        def settle(i=i):
            c = pitch(kload(f"creak{i + 1}"), 0.5 - 0.08 * i)
            x = pad(lp(c, 900), 2.5)
            thump = lp(pitch(kload(f"impactWood_heavy_00{i}"), 0.6), 300)
            place(x, thump * 0.4, len(c) / SR * 0.7)
            return to_peak(fade(room(x, 2.2, 0.45, 1800), 0.01, 0.4), -6)
        reg(f"os_building_settle_{i}", [kenney(f"creak{i + 1}"), kenney(f"impactWood_heavy_00{i}")], "kenney",
            "Kenney creak slowed an octave and low-passed, with a low wood thump: the building settling above you", "oneshot", settle)

    def toilet():
        x = load(S(P_EVERY, "TOILET Flush 01"))
        x = pad(x, 3.0)
        refill = bp(noise_n(len(x)), 300, 1500) * env(len(x), 1.5, 4.0, 1.5) * rms(x) * 0.4
        return to_peak(fade(room(ceiling(x + refill, 320), 1.2, 0.3), 0.01, 0.5), -5)
    reg("os_toilet_above", [S(P_EVERY, "TOILET Flush 01")], "sonniss+own",
        "A toilet flushed (SmartSoundFX) and the cistern refilling (synthesised hiss), through the floor above", "oneshot", toilet)

    for i in range(2):
        def door(i=i):
            src = S(P_SCHOOL, "DOORWood_School Classroom-Door")
            x = load(src, 3.0 if i == 0 else 12.3, 4.5)
            return to_peak(fade(room(wall(x, 450, 0), 0.9, 0.3), 0.01, 0.3), -5)
        reg(f"os_door_through_wall_{i}", [S(P_SCHOOL, "DOORWood_School Classroom-Door")], "sonniss",
            "An old wooden door opening / closing (West Wolf), through a wall (low-passed 450 Hz)", "oneshot", door)

    for i in range(2):
        def steps_above(i=i):
            n = 6 + i
            y = np.zeros(int((n * 0.58 + 1.5) * SR))
            for k in range(n):
                s = kload(f"footstep_wood_00{(k + i) % 5}")
                place(y, s * (0.8 + 0.2 * rng.random()), 0.1 + k * (0.55 + 0.06 * rng.standard_normal()))
            return to_peak(fade(room(ceiling(y, 250), 0.8, 0.25), 0.01, 0.3), -5)
        reg(f"os_steps_above_{i}", [kenney(f"footstep_wood_00{k}") for k in range(5)], "kenney",
            "Kenney wood footsteps walked across a room, through the concrete floor above (low-passed 250 Hz)", "oneshot", steps_above)

    def vacuum():
        src = S(P_VAC, "Retro Vacuum Cleaner Activity Carpet Distant")
        st = steadiest(src, 14)
        x = load(src, st, 14)
        x = x * env(len(x), 1.0, 14, 0.6) * np.minimum(1, np.linspace(6, 0, len(x)))
        return to_peak(fade(wall(x, 420, 0), 0.8, 1.5), -6)
    reg("os_vacuum_next_door", [S(P_VAC, "Retro Vacuum Cleaner Activity Carpet Distant")], "sonniss",
        "A retro vacuum cleaner on carpet (Badlands), 14 s, through a wall", "oneshot", vacuum)

    def lift_run():
        mech = S(P_DOORS, "MACHElev-INT_Elevator Door")
        gate = S(P_METAL, "DOORMetl_Big Metal Gate")
        n = 14.0
        y = np.zeros(int(n * SR))
        place(y, load(gate, 1.6, 2.2) * 0.5, 0.2)                                    # the cage gate shut
        place(y, lp(pitch(kload("impactMetal_heavy_003"), 0.5), 400) * 0.6, 2.4)     # the contactor
        d = t(8.0)
        f = 50 * np.minimum(1, d / 1.2) * (1 - 0.15 * np.maximum(0, d - 6.5) / 1.5)
        motor = sum(np.sin(2 * np.pi * np.cumsum(f * k) / SR) / k for k in range(1, 6)) * env(len(d), 1.0, 8, 0.3)
        whine = np.sin(2 * np.pi * np.cumsum(f * 9.3) / SR) * 0.08
        cable = bp(noise(8.0), 100, 700) * 0.25 * np.minimum(1, d / 1.5)
        run = (motor * 0.3 + whine + cable) * np.minimum(1, (8.0 - d) / 0.8)
        place(y, run, 2.6)
        place(y, lp(pitch(kload("impactMetal_heavy_001"), 0.45), 350) * 0.7, 10.6)   # stops at a floor
        place(y, load(mech, 6.0, 3.0) * 0.4, 11.0)                                   # the doors
        return to_peak(fade(room(wall(y, 900, 0), 1.8, 0.4, 2000), 0.05, 0.6), -5)
    reg("os_lift_run_distant", [S(P_METAL, "DOORMetl_Big Metal Gate"), S(P_DOORS, "MACHElev-INT_Elevator Door"), kenney("impactMetal_heavy_003"),
                                kenney("impactMetal_heavy_001")], "sonniss+kenney+own",
        "The lift in the core: a metal gate (JSE), contactor clunks (Kenney), a synthesised motor run and cable rumble, the doors (JSE); through walls",
        "oneshot", lift_run)

    def car():
        n = 7.0
        d = t(n)
        g = np.exp(-((d - 3.4) / 1.3) ** 2)
        tyres = bp(noise(n), 400, 6000) * g + bp(noise(n), 60, 300) * g * 0.6
        spray = hp(noise(n), 2500) * np.exp(-((d - 3.6) / 0.9) ** 2) * 0.5
        return to_peak(fade(lp(tyres + spray, 3500), 0.3, 0.8), -6)
    reg("os_car_pass_wet", [], "own", "synthetic: a car passing on a wet street (tyre hiss and spray swelling and fading)", "oneshot", car)

    def horn():
        n = 9.0
        d = t(4.0)
        f0 = 92.0 * (1 + 0.004 * np.sin(2 * np.pi * 4.5 * d))
        ph = 2 * np.pi * np.cumsum(f0) / SR
        tone = sum(np.sin(k * ph) / k ** 0.9 for k in range(1, 14))
        tone = bp(tone, 70, 1500) * env(len(d), 0.35, 4.0, 0.8) * np.minimum(1, (4.0 - d) / 0.6)
        y = pad(tone, n - 4.0)
        place(y, lp(tone, 500) * 0.35, 1.3)                                          # back off the far hills
        place(y, lp(tone, 350) * 0.18, 2.9)
        return to_peak(fade(distance(y, 1200), 0.2, 1.0), -4)
    reg("os_ship_horn_far", [], "own", "synthetic: a ship's horn (92 Hz, harmonic series, vibrato) across the harbour, with echoes off the hills", "oneshot", horn)

    def siren(metres, secs, cars=1):
        def make():
            y = np.zeros(int((secs + 2) * SR))
            for c in range(cars):
                d = t(secs)
                hi, lo = (650.0, 490.0) if c == 0 else (690.0, 520.0)
                f = np.where((d + 0.37 * c) % 1.2 < 0.6, hi, lo)
                f = signal.lfilter([0.02], [1, -0.98], f)                            # the horn glides between the tones
                ph = 2 * np.pi * np.cumsum(f) / SR
                tone = sum(np.sin(k * ph) / k for k in range(1, 9))
                gain = np.linspace(0.2, 1.0, len(d)) if metres < 100 else np.ones(len(d))
                place(y, bp(tone, 350, 4000) * gain * env(len(d), 0.5, secs, 0.2), 1.7 * c)
            return to_peak(fade(distance(y, metres), 0.5, 1.2), -5)
        return make
    reg("os_siren_far", [], "own", "synthetic: a 1960s two-tone police siren far across the city", "oneshot", siren(900, 9.0))

    for i in range(2):
        def gust(i=i):
            src = ROOF_WIND()
            x = load(src, 20 + 47 * i, 7.0)
            g = hp(load(GUSTS(), 33 + 61 * i, 7.0), 150)
            x = x / rms(x) + 0.6 * g / rms(g)
            rattle = load(S(P_EVERY, "LADDER Metal Small Rattle"), 0.5 + i, 2.0)
            y = x * env(len(x), 1.5, 7.0, 1.0)
            place(y, hp(rattle, 400) * 0.25 * np.max(np.abs(y)) / max(np.max(np.abs(rattle)), 1e-9), 2.0)  # the frame rattles
            return to_peak(fade(y, 0.5, 1.5), -5)
        reg(f"os_wind_gust_{i}", [ROOF_WIND(), GUSTS(), S(P_EVERY, "LADDER Metal Small Rattle")], "sonniss",
            "A gust (toneglow rooftop wind + 344 Audio strong gusts) with a window frame rattling (SmartSoundFX metal rattle)", "oneshot", gust)


# ---- footsteps per surface (the player and the people)

def define_steps():
    conc = [kenney(f"footstep_concrete_00{i}") for i in range(5)]
    wood = [kenney(f"footstep_wood_00{i}") for i in range(5)]
    carpet = [kenney(f"footstep_carpet_00{i}") for i in range(5)]
    for i in range(5):
        def concrete(i=i):
            s = kload(f"footstep_concrete_00{i}")
            return to_peak(fade(room(lp(s, 7000), 1.1, 0.22, 3000)), -3)
        reg(f"step_concrete_{i}", [conc[i]], "kenney", "Kenney concrete footstep, a bare concrete room's tail (basement, roof)", "oneshot", concrete)

        def terrazzo(i=i):
            s = kload(f"footstep_concrete_00{i}")
            s = shelf_high(s, 2500, 4.0)                                              # polished stone: a harder, brighter heel
            heel = hp(pitch(s, 1.12), 1500)[: int(0.05 * SR)]
            y = pad(s, 0.2)
            place(y, heel * 0.35, 0.0)
            return to_peak(fade(room(y, 1.8, 0.32, 5000)), -3)
        reg(f"step_terrazzo_{i}", [conc[i]], "kenney", "Kenney concrete footstep made harder and brighter (high shelf +4 dB, heel click) with the lobby's long tail",
            "oneshot", terrazzo)

        def parquet(i=i):
            s = kload(f"footstep_wood_00{i}")
            creak = fit(lp(pitch(kload(f"creak{1 + i % 3}"), 1.4), 2500), int(0.25 * SR)) * env(int(0.25 * SR), 0.02, 0.2, 3)
            y = pad(s, 0.25)
            if i in (1, 3):
                place(y, creak * 0.15 * np.max(np.abs(s)) / max(np.max(np.abs(creak)), 1e-9), 0.03)   # a loose block
            return to_peak(fade(room(y, 0.7, 0.15, 3500)), -3)
        reg(f"step_parquet_{i}", [wood[i], kenney(f"creak{1 + i % 3}")], "kenney", "Kenney wood footstep, a loose block creaking on two of five, a furnished room's tail",
            "oneshot", parquet)

        def lino(i=i):
            c = kload(f"footstep_carpet_00{i}")
            h = lp(kload(f"footstep_concrete_00{(i + 2) % 5}"), 1800)
            y = pad(c, 0.2)
            place(y, h * 0.45 * np.max(np.abs(c)) / max(np.max(np.abs(h)), 1e-9), 0.0)
            return to_peak(fade(room(y, 0.8, 0.18, 3500)), -3)
        reg(f"step_lino_{i}", [carpet[i], conc[(i + 2) % 5]], "kenney",
            "Kenney carpet footstep with a dulled concrete heel under it (lino on a screed floor): derived, not recorded on lino", "oneshot", lino)


# ---- the case's cues in the building (Today and the Deadline)

def bell_strike(f0, dur=0.7):
    """One strike of a telephone gong: the inharmonic modes of a struck bell, each with its own decay."""
    d = t(dur)
    modes = ((1.0, 1.0, 1.0), (2.76, 0.5, 1.6), (5.40, 0.28, 2.6), (8.93, 0.15, 3.5))
    x = sum(a * np.sin(2 * np.pi * f0 * r * d + rng.uniform(0, 6)) * np.exp(-k * d / dur * 4) for r, a, k in modes)
    return x * np.minimum(1, d / 0.001)


def bell_ring(seconds):
    """A GPO bell: the hammer between two gongs at 25 strikes a second for `seconds`."""
    y = np.zeros(int((seconds + 0.8) * SR))
    k = 0
    for at in np.arange(0, seconds, 1 / 25):
        place(y, bell_strike(1180 if k % 2 == 0 else 1520, 0.5) * (0.85 + 0.3 * rng.random()), at)
        k += 1
    clatter = bp(noise(seconds), 2000, 7000) * 0.05
    place(y, clatter, 0)
    return y


def uk_cadence(rings=1, tail=2.0):
    """The UK ring: 0.4 on, 0.2 off, 0.4 on, then 2 s off; `rings` of them."""
    one = 3.0
    y = np.zeros(int((rings * one + tail) * SR))
    for r in range(rings):
        place(y, bell_ring(0.4), r * one)
        place(y, bell_ring(0.4), r * one + 0.6)
    return y


def buzzer(seconds):
    """A door buzzer: an electromagnet's armature hammering at 50 Hz (mains) on a metal plate."""
    d = t(seconds)
    arm = np.sign(np.sin(2 * np.pi * 50 * d)) * 0.5 + np.sign(np.sin(2 * np.pi * 100 * d + 0.3)) * 0.25
    plate = resonator(arm, 1250, 8) * 0.3 + resonator(arm, 2400, 10) * 0.15 + arm * 0.2
    return bp(plate, 80, 6000) * env(len(d), 0.01, seconds, 0.3)


def voice(seconds, f0, contour, formants, breath=0.3, raised=0.0, seed=0, syll_rate=4.2):
    """Noise shaped like speech, never words: a glottal pulse train at a pitch contour through moving vowel formants,
    syllables made by the loudness. Heard only through a wall, a ceiling or a bad telephone line."""
    g = np.random.default_rng(seed)
    n = int(seconds * SR)
    tt = np.arange(n) / SR
    f = f0 * contour(tt) * (1 + 0.012 * g.standard_normal(n).cumsum() / np.sqrt(np.arange(1, n + 1)))
    phase = np.cumsum(f) / SR
    pulses = np.zeros(n)
    idx = np.where(np.diff(np.floor(phase)) > 0)[0]
    pulses[idx] = 1.0 + 0.1 * g.standard_normal(len(idx))
    src = signal.lfilter([1], [1, -0.97], pulses)                       # the glottal spectrum's slope
    src = src / max(rms(src), 1e-9) + breath * g.standard_normal(n)
    # syllables: an amplitude rhythm with pauses between phrases
    syl = np.zeros(n)
    at = 0.0
    while at < seconds:
        dur = g.uniform(0.12, 0.3) / (syll_rate / 4.2)
        i, j = int(at * SR), int(min(seconds, at + dur) * SR)
        if j > i:
            syl[i:j] = np.sin(np.linspace(0, np.pi, j - i)) ** 0.7 * g.uniform(0.5, 1.0)
        at += dur + (g.uniform(0.25, 0.6) if g.random() < 0.15 else g.uniform(0.0, 0.05))
    # vowels: each vowel's formants filter the whole source; smooth weights glide between them every ~0.24 s
    seg = int(0.24 * SR)
    picks = g.integers(0, len(formants), n // seg + 2)
    w = np.zeros((len(formants), n))
    for k in range(len(formants)):
        step_w = np.repeat((picks == k).astype(float), seg)[:n]
        w[k] = lp(step_w, 12)
    w /= np.maximum(w.sum(axis=0), 1e-6)
    out = np.zeros(n)
    for k, v in enumerate(formants):
        out += sum(resonator(src, fm, q) * a for fm, q, a in v) * w[k]
    out = out * lp(syl, 30) * (1 + raised * lp(syl, 8))
    return out


VOWELS_M = [((700, 6, 1.0), (1200, 8, 0.6), (2500, 10, 0.3)), ((400, 6, 1.0), (1900, 9, 0.5), (2550, 10, 0.3)),
            ((500, 6, 1.0), (900, 8, 0.6), (2400, 10, 0.25)), ((300, 6, 1.0), (2200, 9, 0.5), (2900, 10, 0.3))]
VOWELS_F = [((850, 6, 1.0), (1500, 8, 0.6), (2800, 10, 0.3)), ((450, 6, 1.0), (2300, 9, 0.5), (3000, 10, 0.3)),
            ((600, 6, 1.0), (1000, 8, 0.6), (2700, 10, 0.25)), ((350, 6, 1.0), (2600, 9, 0.5), (3300, 10, 0.3))]


def define_cues():
    def street_door():
        rain = RAIN()
        n = 9.0
        y = np.zeros(int(n * SR))
        place(y, buzzer(1.6) * 0.5, 0.0)
        place(y, kload("metalLatch") * 0.9, 2.0)                                     # the lock released
        r = load(rain, 4.0, 5.5)
        place(y, lp(r, 6000) * env(len(r), 1.2, 5.0, 1.5) * 0.25 / rms(r) * 0.1, 2.4)  # rain comes in
        place(y, pitch(kload("doorOpen_1"), 0.75) * 0.7, 2.3)
        place(y, pitch(kload("doorClose_4"), 0.7) * 1.0, 6.0)                        # the heavy door sighing shut
        place(y, lp(pitch(kload("impactWood_heavy_002"), 0.6), 400) * 0.6, 6.25)
        return to_peak(fade(room(y, 2.0, 0.4, 3000), 0.01, 0.8), -3)
    reg("cue_street_door", [RAIN(), kenney("metalLatch"), kenney("doorOpen_1"), kenney("doorClose_4"), kenney("impactWood_heavy_002")],
        "sonniss+kenney+own", "The street door: a synthesised 50 Hz buzzer, the lock (Kenney latch), rain (InspectorJ), a heavy door opening and shutting (Kenney, slowed)",
        "oneshot", street_door)

    def pryces():
        n = 22.0
        y = np.zeros(int(n * SR))
        g = np.random.default_rng(11)
        at = 0.3
        k = 0
        while at < n - 3:
            dur = g.uniform(1.2, 3.2)
            man = k % 2 == 0
            contour = (lambda tt, s=g.uniform(0, 6): 1 + 0.18 * np.sin(2 * np.pi * 0.7 * tt + s) + 0.1 * np.sin(2 * np.pi * 2.3 * tt))
            v = voice(dur, 165 if man else 265, contour, VOWELS_M if man else VOWELS_F, breath=0.25, raised=0.6 + 0.1 * k,
                      seed=100 + k, syll_rate=5.0)
            place(y, v * (0.8 + 0.06 * k), at)
            at += dur + (g.uniform(-0.4, 0.1) if g.random() < 0.4 else g.uniform(0.1, 0.6))   # they talk over each other
            k += 1
        slam = pitch(kload("doorClose_2"), 0.8)
        place(y, slam * 2.5 * np.max(np.abs(y)) / max(np.max(np.abs(slam)), 1e-9), n - 2.8)
        return to_peak(fade(room(wall(y, 380, 0), 0.6, 0.2), 0.05, 1.0), -4)
    reg("cue_pryces_argue", [kenney("doorClose_2")], "own+kenney",
        "synthetic: a row through the 1C wall, two voices (glottal source and moving formants, no words) low-passed 380 Hz, a door slammed (Kenney)",
        "oneshot", pryces)

    def piano():
        # Mr Hurst's nocturne: an upright a little out of tune, through the 2A wall
        g = np.random.default_rng(22)
        bpm = 56
        beat = 60 / bpm
        mel = [(76, 1), (74, 0.5), (72, 0.5), (71, 1.5), (69, 0.5), (71, 1), (72, 1), (74, 2), (76, 1), (77, 0.5), (76, 0.5),
               (74, 1.5), (72, 0.5), (71, 1), (69, 1), (68, 2), (69, 1), (71, 1), (72, 1.5), (71, 0.5), (69, 3)]
        bass = [45, 52, 57, 52, 40, 47, 52, 47, 45, 52, 57, 52, 41, 48, 53, 48, 40, 47, 52, 47, 44, 52, 56, 52, 45, 52, 57, 52]
        total = sum(d for _, d in mel) * beat + 4
        y = np.zeros(int(total * SR))
        tune = {m: g.normal(0, 7) for m in range(30, 100)}                               # cents out, per key

        def note(midi, dur, vel):
            f = 440 * 2 ** ((midi - 69 + tune[midi] / 100) / 12)
            d = t(min(dur + 1.5, 6.0))
            B = 0.0004
            x = np.zeros(len(d))
            for k in range(1, 14):
                fk = f * k * np.sqrt(1 + B * k * k)
                if fk > 9000:
                    break
                dec = 1.2 + 0.35 * k + f / 600
                for det in (-1.2, 0.0, 1.4):                                             # three strings, not quite together
                    x += np.sin(2 * np.pi * fk * (1 + det / 1731) * d + g.uniform(0, 6)) * np.exp(-dec * d) / k ** 1.1
            x *= np.minimum(1, d / 0.004)
            damp = np.where(d > dur, np.exp(-(d - dur) * 9), 1.0)                         # the damper comes down
            hammer = hp(g.standard_normal(len(d)), 1500) * np.exp(-d * 120) * 0.2
            return (x * damp + hammer) * vel
        at = 1.0
        for i, (m, dur) in enumerate(mel):
            place(y, note(m, dur * beat, 0.5 + 0.15 * g.random()), at + g.normal(0, 0.012))
            at += dur * beat
        at = 1.0
        for i in range(int((total - 3) / (beat / 2))):
            place(y, note(bass[i % len(bass)], beat * 0.9, 0.25 + 0.05 * g.random()), at + i * beat / 2)
        y = room(y, 1.6, 0.35, 5000)                                                      # a living room with a high ceiling
        return to_peak(fade(wall(y, 900, 0), 0.05, 2.0), -4)
    reg("cue_piano_2a", [], "own",
        "synthetic: an upright piano (inharmonic partials, three detuned strings per note, keys a little out of tune) playing a slow nocturne, through the 2A wall",
        "oneshot", piano)

    def baby():
        n = 14.0
        y = np.zeros(int(n * SR))
        at = 0.4
        k = 0
        g = np.random.default_rng(33)
        while at < n - 2.5:
            dur = g.uniform(0.7, 1.3)
            contour = (lambda tt, d=dur: 1 + 0.25 * np.sin(np.pi * np.minimum(tt / d, 1)) - 0.1 * (tt / d))
            v = voice(dur, 470 + 30 * g.standard_normal(), contour, [((1000, 5, 1.0), (2100, 7, 0.7), (3500, 9, 0.4))],
                      breath=0.15, raised=1.0, seed=200 + k, syll_rate=1.5)
            fade_out = max(0.15, 1 - at / n * 1.2)
            place(y, v * fade_out, at)
            gasp = bp(g.standard_normal(int(0.25 * SR)), 1500, 4000) * env(int(0.25 * SR), 0.08, 0.17, 2) * 0.15
            place(y, gasp * fade_out, at + dur + 0.05)
            at += dur + g.uniform(0.35, 0.7)
            k += 1
        return to_peak(fade(room(ceiling(y, 700), 0.6, 0.25), 0.05, 1.5), -5)
    reg("cue_baby_3b", [], "own",
        "synthetic: a baby crying in 3B (a high glottal source with an open vowel, cry contours and gasps), through the ceiling, then hushed",
        "oneshot", baby)

    def bottles():
        b = load(S(P_EVERY, "BOTTLE Glass Open Scratch 01"))
        clink = kload("impactGlass_light_001")
        y = pad(b * 0.5, 0.6)
        place(y, clink, 0.15)
        place(y, kload("impactGlass_light_003") * 0.6, 0.62)
        return to_peak(fade(room(y, 1.2, 0.3), 0.005, 0.3), -4)
    reg("cue_bottle_clink", [S(P_EVERY, "BOTTLE Glass Open Scratch 01"), kenney("impactGlass_light_001"), kenney("impactGlass_light_003")],
        "sonniss+kenney", "Milk bottles touching in the laundry crate: glass on glass (SmartSoundFX bottle, Kenney glass)", "oneshot", bottles)

    def kettle():
        y = np.zeros(int(7.0 * SR))
        place(y, kload("metalClick") * 0.8, 0.0)                                     # the kettle switches off
        d = t(2.4)
        f = 500 + 900 * (d / 2.4) ** 0.6                                              # a cup filling: the cavity rising
        pour = bp(noise(2.4), 300, 4000) * env(len(d), 0.1, 2.4, 0.4)
        pour = sum(resonator(pour, fk, 12) for fk in (800, 1400)) * 0.5 + pour * 0.3
        pour *= 1 + 0.3 * np.sin(2 * np.pi * np.cumsum(f) / SR * 0.01)
        place(y, pour * 0.4, 0.9)
        for k in range(3):
            place(y, kload(f"impactPlate_light_00{k}") * 0.35, 3.8 + 0.35 * k)       # a spoon, three turns
        place(y, kload("impactPlate_medium_001") * 0.5, 5.2)                          # the cup on its saucer
        return to_peak(fade(room(y, 0.8, 0.2), 0.002, 0.5), -4)
    reg("cue_kettle_tea", [kenney("metalClick"), kenney("impactPlate_light_000"), kenney("impactPlate_medium_001")], "kenney+own",
        "The kettle clicks off (Kenney click), tea poured (synthesised filling), a spoon and a cup set down (Kenney china)", "oneshot", kettle)

    def chair():
        y = np.zeros(int(3.5 * SR))
        place(y, pitch(kload("impactWood_heavy_003"), 0.8), 0.0)                      # the chair goes over
        place(y, kload("impactPlank_medium_002") * 0.7, 0.18)
        d = t(1.4)
        roll = bp(noise(1.4), 1500, 5000) * (0.6 + 0.4 * np.sin(2 * np.pi * 6 * d)) * env(len(d), 0.05, 1.2, 2) * 0.08
        place(y, roll, 0.5)                                                           # a cup rolls
        place(y, lp(kload("impactSoft_heavy_002"), 600) * 1.2, 1.1)                   # a weight on the lino
        return to_peak(fade(room(y, 0.9, 0.25), 0.002, 0.5), -3)
    reg("cue_chair_falls", [kenney("impactWood_heavy_003"), kenney("impactPlank_medium_002"), kenney("impactSoft_heavy_002")], "kenney+own",
        "A chair going over, a cup rolling (synthesised), a weight on the lino (Kenney wood, plank and soft impacts)", "oneshot", chair)

    def knock():
        y = np.zeros(int(6.0 * SR))
        for k in range(3):
            place(y, lp(kload(f"impactWood_light_00{k + 1}"), 3000) * 0.7, 0.1 + 0.42 * k)
        for k in range(5):                                                            # stockinged feet going back up
            place(y, lp(kload(f"footstep_carpet_00{k}"), 900) * 0.35 * (1 - 0.15 * k), 3.0 + 0.55 * k)
        return to_peak(fade(room(y, 1.2, 0.3), 0.002, 0.5), -4)
    reg("cue_knock_no_answer", [kenney(f"impactWood_light_00{k}") for k in (1, 2, 3)] + [kenney("footstep_carpet_000")], "kenney",
        "Three soft knocks on a flat door (Kenney wood), a wait, soft steps going away up the stairs", "oneshot", knock)

    def dial():
        src = S(P_PHONE, "Wall_Phone_Rotary_Dial_5")
        x = load(src)
        hop = int(0.02 * SR)
        e = np.sqrt(np.convolve(x ** 2, np.ones(hop) / hop, "same"))
        on = e > np.max(e) * 0.08
        onsets, last = [], -9.0
        for i in np.where(np.diff(on.astype(int)) == 1)[0]:
            if i / SR - last > 1.0:                                   # a new dial: wound off, then running back
                onsets.append(i / SR)
            last = i / SR
        segs = [x[int((o - 0.05) * SR): int((o + 1.6) * SR)] for o in onsets[1:4]]
        y = np.zeros(int(6.5 * SR))
        at = 0.2
        for s in segs:
            place(y, s, at)
            at += len(s) / SR + 0.35
        return to_peak(fade(room(y, 0.6, 0.15), 0.005, 0.3), -4)
    reg("cue_rotary_dial", [S(P_PHONE, "Wall_Phone_Rotary_Dial_5")], "sonniss", "A wall phone's rotary dial (Joshua Reinhardt), three digits: 9 9 9", "oneshot", dial)

    def lobby_phone():
        y = uk_cadence(3, 0.4)
        n = len(y)
        y = pad(y, 2.0)
        place(y, kload("impactGeneric_light_002") * 0.8, n / SR - 0.2)              # Ade lifts the receiver
        place(y, hp(kload("metalClick"), 800) * 0.5, n / SR - 0.12)
        return to_peak(fade(room(y, 1.4, 0.35, 3500), 0.002, 0.5), -3)
    reg("cue_lobby_phone", [kenney("impactGeneric_light_002"), kenney("metalClick")], "own+kenney",
        "The porter's desk phone: a synthesised GPO bell in the UK cadence, three rings, then the receiver lifted (Kenney); the lobby's tail",
        "oneshot", lobby_phone)

    reg("cue_sirens", [], "own", "synthetic: two police cars' two-tone sirens coming up the hill (getting nearer and brighter)", "oneshot",
        siren_near())

    def latch():
        y = np.zeros(int(3.0 * SR))
        place(y, kload("metalLatch") * 1.0, 0.0)
        ring = pitch(kload("impactMetal_heavy_004"), 0.8)
        ring = resonator(ring, 410, 30) * 0.5 + resonator(ring, 1220, 40) * 0.3 + ring * 0.3
        place(y, ring * 0.6, 0.02)                                                    # the shaft rings like a bell
        return to_peak(fade(room(y, 2.0, 0.5, 3000), 0.002, 0.6), -3)
    reg("cue_latch", [kenney("metalLatch"), kenney("impactMetal_heavy_004")], "kenney+own",
        "A stiff catch forced home (Kenney latch) and the shaft ringing (Kenney metal through two resonances)", "oneshot", latch)

    def paper():
        y = np.zeros(int(2.5 * SR))
        place(y, kload("bookFlip2") * 0.5, 0.0)
        d = t(1.2)
        crackle = hp(noise(1.2), 2500) * (rng.random(len(d)) > 0.992) * 6
        peel = bp(noise(1.2), 1500, 7000) * env(len(d), 0.15, 1.0, 1.5) * 0.25
        place(y, crackle + peel, 0.3)
        return to_peak(fade(room(y, 0.5, 0.15), 0.002, 0.3), -6)
    reg("cue_paper", [kenney("bookFlip2")], "kenney+own", "Photographic paper peeled off a line: a page (Kenney) and a sticky crackle (synthesised)", "oneshot", paper)

    def run_down():
        tick = trim(load(S(P_CLOCK, "CLOCKTick_InsJ_Clock-07")), -40)
        gear = load(S(P_MECH, "CLOCKMisc_Wall Clock Handling Gearwheel"), 6.0, 1.2)
        y = np.zeros(int(9.0 * SR))
        at, gap = 0.0, 1.0
        for k in range(5):                                                            # the last ticks, slower and weaker
            place(y, tick * (1 - 0.15 * k), at)
            gap *= 1.18
            at += gap
        place(y, lp(gear, 3000) * env(len(gear), 0.01, 0.9, 3) * 0.25 / max(np.max(np.abs(gear)), 1e-9) * np.max(np.abs(tick)), at - 0.3)
        return to_peak(fade(y, 0.002, 0.3), -4)
    reg("clock_run_down", [S(P_CLOCK, "CLOCKTick_InsJ_Clock-07"), S(P_MECH, "CLOCKMisc_Wall Clock Handling Gearwheel")], "sonniss",
        "A clock running down: five last ticks slowing (InspectorJ single tick), the movement's wheel spinning free (JSE)", "oneshot", run_down)

    def tick_loop():
        x = load(S(P_CLOCK, "CLOCKTick_InsJ_Clock-03"), 0.0, 2.0)
        x = np.concatenate([x, np.zeros(max(0, 2 * SR - len(x)))])[: 2 * SR]
        return to_rms(hp(x, 120), -26, -2)
    reg("clock_tick_wall", [S(P_CLOCK, "CLOCKTick_InsJ_Clock-03")], "sonniss",
        "Two seconds of a wall clock (InspectorJ): the Echo Law's clocks tick with it", "loop", tick_loop)


def siren_near():
    def make():
        secs = 13.0
        y = np.zeros(int((secs + 2.5) * SR))
        for c in range(2):
            d = t(secs)
            hi, lo = (650.0, 490.0) if c == 0 else (700.0, 525.0)
            f = np.where((d + 0.37 * c) % 1.2 < 0.6, hi, lo)
            f = signal.lfilter([0.02], [1, -0.98], f) * (1 + 0.01 * (1 - d / secs))     # coming nearer: a hair sharp
            ph = 2 * np.pi * np.cumsum(f) / SR
            tone = bp(sum(np.sin(k * ph) / k for k in range(1, 10)), 350, 5000)
            near = np.linspace(0, 1, len(d)) ** 1.5
            far = lp(tone, 900)
            mixd = far * (1 - near) + tone * near
            place(y, mixd * (0.08 + 0.92 * near) * env(len(d), 0.3, secs, 0.1), 1.9 * c)
        return to_peak(fade(sfx.reverb(y, 2.2, 0.35, 4000), 0.5, 1.5), -3)
    return make


# ---- stage stingers

def define_stingers():
    tick = S(P_CLOCK, "CLOCKTick_InsJ_Clock-07")
    drone = S(P_ATROX, "Dark Ambience Drone Sanctuary Of Death")
    rclock = S(P_TENSION, "CCTS - 099 - R Clock")

    def tomorrow():
        # the building holds its breath: a low swell from nothing that is cut, then one tick in the silence
        dr = load(drone, 30.0, 6.0)
        sub = np.sin(2 * np.pi * 36 * t(6.0)) * 0.4
        x = (lp(dr, 1500) / rms(dr) * 0.15 + sub * 0.1) * np.linspace(0, 1, int(6.0 * SR)) ** 2.5
        y = pad(x, 3.0)
        place(y, lp(pitch(kload("impactMetal_heavy_002"), 0.35), 200) * 0.8, 5.95)     # a dull blow under the floor
        place(y, trim(load(tick), -40) * 0.6, 7.6)
        return to_peak(fade(room(y, 1.5, 0.2, 2000), 0.5, 0.4), -2)
    reg("sting_tomorrow", [drone, tick, kenney("impactMetal_heavy_002")], "sonniss+kenney+own",
        "Tomorrow begins: a dark drone (Systematic Sound Atrox) and a 36 Hz sub swelling, cut by a dull blow (Kenney metal, slowed), then one tick (InspectorJ)",
        "oneshot", tomorrow)

    def today():
        # the building wakes: a soft swell of its life through the walls, a lift far off, the first tick
        life = wall(load(LIFE(), 40.0, 6.0), 400, 0)
        dr = lp(load(drone, 80.0, 6.0), 800)
        x = (life / rms(life) * 0.12 + dr / rms(dr) * 0.06) * np.sin(np.linspace(0, np.pi, int(6.0 * SR))) ** 1.5
        y = pad(x, 1.5)
        place(y, trim(load(tick), -40) * 0.35, 6.2)
        return to_peak(fade(room(y, 1.2, 0.2), 0.3, 1.0), -4)
    reg("sting_today", [LIFE(), drone, tick], "sonniss",
        "Today begins: the building's life through a wall swelling in over a low drone (Atrox), then a clock's tick", "oneshot", today)

    def deadline():
        # the clock you cannot stop: a tension clock (Federico Soler) tightening over a sub pulse, cut dead
        rc = load(rclock, 6.0, 7.0)
        d = t(7.0)
        pulse = np.sin(2 * np.pi * 42 * d) * (np.sin(2 * np.pi * (1.2 + 0.6 * d / 7) * d) > 0.6) * 0.5
        x = rc / rms(rc) * 0.2 * np.linspace(0.4, 1, len(d)) + lp(pulse, 120) * 0.25
        y = pad(x * np.minimum(1, (7.0 - d) / 0.03), 1.0)
        return to_peak(fade(y, 0.2, 0.05), -2)
    reg("sting_deadline", [rclock], "sonniss+own",
        "The Deadline: a cinematic tension clock (Federico Soler Fernandez) tightening over a synthesised 42 Hz pulse, cut dead", "oneshot", deadline)


# ---- the office phone (D-23: text and a radio-style sound, no voice actors, no synthetic speech)

def define_phone():
    reg("ph_bell_ring", [], "own", "synthetic: a GPO telephone bell (two gongs' inharmonic modes struck at 25 a second) in the UK cadence, 3 s loop",
        "loop", lambda: to_peak(room(uk_cadence(1, 0.0)[: 3 * SR], 0.5, 0.12)[: 3 * SR], -4))

    def ring_three():
        y = uk_cadence(3, 1.2)
        y = np.concatenate([y, uk_cadence(1, 1.0)])                                  # three times, stops, rings again
        return to_peak(fade(room(y, 0.6, 0.15), 0.002, 0.4), -4)
    reg("ph_bell_ring_once", [], "own", "synthetic: the telephone bell three times, a pause, then once more", "oneshot", ring_three)

    def pickup():
        y = np.zeros(int(1.2 * SR))
        place(y, kload("impactGeneric_light_002") * 0.6, 0.0)                         # the handset lifted off the cradle
        place(y, hp(kload("metalClick"), 800) * 0.5, 0.05)                           # the hook switch
        line = telephone(noise(1.0) * 0.02) + 0.01 * np.sin(2 * np.pi * 50 * t(1.0))
        place(y, line * env(len(line), 0.02, 1.0, 1.0), 0.15)
        return to_peak(fade(y, 0.002, 0.2), -5)
    reg("ph_pickup", [kenney("impactGeneric_light_002"), kenney("metalClick")], "kenney+own",
        "The handset lifted (Kenney impact) and the hook switch (Kenney click), the line opening (synthesised)", "oneshot", pickup)

    def line_bed():
        n = 20.0
        r = load(RAIN(), steadiest(RAIN(), 22), 22)
        hiss = noise_n(len(r)) * 0.3
        x = telephone(r / rms(r) * 0.4 + hiss, 1.2)
        crack = np.zeros(len(x))
        for at in rng.uniform(0.5, n, 14):
            c = hp(noise(0.03), 1500) * env(int(0.03 * SR), 0.0005, 0.01, 6) * rng.uniform(1, 4)
            place(crack, c, at)
        return to_rms(loop(x + telephone(crack), 2.0), -36)
    reg("ph_line_bed", [RAIN()], "sonniss+own", "Rain on the line: rain (InspectorJ) and hiss through a synthesised 1960s telephone band, crackles; loop",
        "loop", line_bed)

    def tape_bed():
        n = 20.0
        tt = t(n + 2)
        hiss = hp(noise(n + 2), 2000) * 0.3 + bp(noise(n + 2), 200, 2000) * 0.1
        motor = (np.sin(2 * np.pi * 50 * tt) * 0.05 + np.sin(2 * np.pi * 100 * tt) * 0.03) * (1 + 0.2 * np.sin(2 * np.pi * 0.8 * tt))
        return to_rms(loop(lp(hiss + motor, 7000), 2.0), -38)
    reg("ph_tape_bed", [], "own", "synthetic: an answering machine's cassette: tape hiss and the capstan motor's hum, loop", "loop", tape_bed)

    def line_hiss():
        r = load(RAIN(), 3.0, 4.0)
        b = noise(4.0) * 0.3
        brth = breath_one(seed=5)
        x = telephone(r / rms(r) * 0.5 + b, 1.2)
        place(x, telephone(brth) * 2.5 * rms(x) / max(rms(brth), 1e-9), 1.5)
        return to_peak(fade(x * env(len(x), 0.3, 4.0, 0.6), 0.2, 0.5), -8)
    reg("ph_line_hiss", [RAIN()], "sonniss+own", "Rain on the line (InspectorJ through a telephone band) and someone breathing close (synthetic)", "oneshot", line_hiss)

    def static():
        n = 1.6
        x = bp(noise(n), 300, 3400) * 0.5
        bursts = np.zeros(len(x))
        for at in rng.uniform(0, n - 0.1, 30):
            place(bursts, hp(noise(0.02), 1000) * rng.uniform(1, 5), at)
        y = (x + bursts) * env(len(x), 0.01, n, 0.6)
        return to_peak(telephone(y, 2.5), -6)
    reg("ph_static", [], "own", "synthetic: a burst of line static (band noise and crackle through the telephone band)", "oneshot", static)

    reg("ph_breath", [], "own", "synthetic: a breath close to the mouthpiece (shaped noise through vocal-tract resonances), through the line",
        "oneshot", lambda: to_peak(fade(telephone(breath_pair(), 1.2), 0.05, 0.3), -8))

    def dead():
        y = np.zeros(int(2.0 * SR))
        place(y, hp(kload("metalClick"), 600) * 0.6, 0.0)
        hum = telephone(noise(0.5) * 0.02) + 0.01 * np.sin(2 * np.pi * 50 * t(0.5))
        place(y, hum * np.linspace(1, 0, len(hum)), 0.02)                             # the line drops away to nothing
        return to_peak(fade(y, 0.001, 0.2), -8)
    reg("ph_line_dead", [kenney("metalClick")], "kenney+own", "The line goes dead: a click (Kenney) and the line's hum falling away", "oneshot", dead)

    def beep():
        d = t(0.7)
        tone = np.sin(2 * np.pi * 1020 * d) * env(len(d), 0.005, 0.7, 0.2) * np.minimum(1, (0.7 - d) / 0.01)
        y = np.zeros(int(1.6 * SR))
        place(y, kload("metalClick") * 0.3, 0.0)                                     # the machine's relay
        place(y, tone * 0.6, 0.35)
        hiss = hp(noise_n(len(y)), 2000) * 0.02
        return to_peak(lp(y + hiss, 6000), -6)
    reg("ph_machine_beep", [kenney("metalClick")], "own+kenney", "An answering machine's 1 kHz beep (synthesised) after its relay click (Kenney), on tape", "oneshot", beep)

    def hang_up():
        y = np.zeros(int(1.0 * SR))
        clunk = kload("impactPlate_heavy_001")
        place(y, telephone(lp(clunk, 2500), 2.0) * 0.8, 0.0)
        place(y, hp(kload("metalClick"), 600) * 0.4, 0.08)
        return to_peak(fade(y, 0.001, 0.2), -6)
    reg("ph_hang_up", [kenney("impactPlate_heavy_001"), kenney("metalClick")], "kenney", "A receiver put down at the far end, heard down the line (Kenney impact and click)",
        "oneshot", hang_up)

    def kitchen():
        x = lp(load(ROOM_BED(), 70.0, 8.0), 3000)
        y = x / rms(x) * 0.05
        for k, at in enumerate(np.cumsum(rng.uniform(0.6, 1.6, 7))):
            place(y, hp(pitch(kload(f"impactMetal_light_00{k % 4 + 1}"), 1.6), 1200)[: int(0.06 * SR)] * 0.15, at)   # the kettle ticks as it cools
        for at in (1.3, 3.9, 6.6):
            d = t(0.2)
            place(y, np.sin(2 * np.pi * 1300 * (1 - 0.3 * d / 0.2) * d) * env(len(d), 0.001, 0.07, 6) * 0.1, at)   # the tap drips
        return to_peak(fade(telephone(room(y, 0.6, 0.2), 1.3), 0.3, 0.8), -10)
    reg("ph_kitchen_on_the_line", [ROOM_BED(), kenney("impactMetal_light_001")], "sonniss+kenney+own",
        "A kitchen down the line: a room tone (344 Audio), a kettle ticking as it cools (Kenney), a tap dripping (synthesised)", "oneshot", kitchen)

    def hatch():
        x = echo_clip("echo_hatch_knock")
        return to_peak(fade(telephone(room(x, 0.8, 0.3), 1.4), 0.002, 0.3), -8)
    reg("ph_hatch_knock_on_the_line", [], "own", "The Echo's hatch knock (tools/hl/sfx_echo.py, own synthesis) heard down the line", "oneshot", hatch)

    def steps_out():
        y = np.zeros(int(4.5 * SR))
        for k in range(6):
            place(y, kload(f"footstep_concrete_00{k % 5}") * (0.5 + 0.1 * k), 0.2 + 0.62 * k)
        return to_peak(fade(telephone(room(lp(y, 2500), 1.4, 0.35), 1.3), 0.01, 0.4), -8)
    reg("ph_steps_on_the_line", [kenney(f"footstep_concrete_00{k}") for k in range(5)], "kenney",
        "Steps coming along a corridor outside the room the phone is in (Kenney concrete), down the line", "oneshot", steps_out)

    def steps_above():
        y = np.zeros(int(4.5 * SR))
        for k in range(6):
            place(y, kload(f"footstep_wood_00{k % 5}") * 0.8, 0.2 + 0.6 * k)
        return to_peak(fade(telephone(ceiling(y, 260) * 4, 1.6), 0.01, 0.4), -8)
    reg("ph_steps_above_on_the_line", [kenney(f"footstep_wood_00{k}") for k in range(5)], "kenney",
        "Steps on the floor above the phone (Kenney wood through a ceiling), down the line", "oneshot", steps_above)

    def shutter():
        y = np.zeros(int(0.8 * SR))
        place(y, hp(kload("metalClick"), 1500) * 0.8, 0.0)
        place(y, hp(pitch(kload("metalClick"), 1.3), 1500) * 0.6, 0.06)
        d = t(0.35)
        wind = bp(noise(0.35), 1500, 6000) * (np.sin(2 * np.pi * 38 * d) > 0) * env(len(d), 0.01, 0.3, 2) * 0.15
        place(y, wind, 0.15)                                                          # the film advanced
        return to_peak(fade(room(y, 0.4, 0.15), 0.001, 0.2), -6)
    reg("ph_shutter", [kenney("metalClick")], "kenney+own", "A camera shutter (two Kenney clicks) and the film wound on (synthesised ratchet)", "oneshot", shutter)

    # the radio-style voices (D-23): a voice on a bad line, never words
    kinds = {
        "close": dict(f0=215, vow=VOWELS_F, breath=0.9, n=4, rate=3.4, drive=1.5),
        "low": dict(f0=112, vow=VOWELS_M, breath=0.5, n=3, rate=4.0, drive=1.8),
        "thin": dict(f0=195, vow=VOWELS_F, breath=0.6, n=3, rate=3.8, drive=2.2),
    }
    for kind, k in kinds.items():
        for i in range(k["n"]):
            def make(k=k, i=i, kind=kind):
                dur = 2.6 + 0.4 * i
                contour = (lambda tt, s=i: 1 + 0.08 * np.sin(2 * np.pi * 0.6 * tt + s) - 0.06 * tt / dur)
                v = voice(dur, k["f0"], contour, k["vow"], breath=k["breath"], raised=0.0, seed=300 + i + 10 * len(kind), syll_rate=k["rate"])
                y = pad(v / max(rms(v), 1e-9) * 0.25, 0.6)
                y = y + noise_n(len(y)) * 0.06
                y = telephone(y, k["drive"])
                return to_peak(fade(y, 0.08, 0.3), -9)
            reg(f"ph_voice_{kind}_{i}", [], "own",
                f"synthetic (D-23 radio-style line sound): noise shaped like a {kind} voice on a bad 1960s line (glottal pulses, moving formants, no words)",
                "oneshot", make)


def breath_one(seed=0, inhale=True, dur=1.1):
    g = np.random.default_rng(seed)
    n = int(dur * SR)
    x = g.standard_normal(n)
    y = resonator(x, 650 if inhale else 520, 3) * 0.6 + resonator(x, 1700, 4) * 0.4 + resonator(x, 2700, 6) * 0.2 + hp(x, 3500) * 0.15
    shape = np.sin(np.linspace(0, np.pi, n)) ** (1.6 if inhale else 1.1)
    return y * shape


def breath_pair():
    y = np.zeros(int(3.2 * SR))
    place(y, breath_one(1, True, 1.0) * 0.8, 0.1)
    place(y, breath_one(2, False, 1.5) * 0.6, 1.4)
    return y


# ---------------------------------------------------------------- build

def define_all():
    define_beds()
    define_synth_loops()
    define_oneshots()
    define_steps()
    define_cues()
    define_stingers()
    define_phone()
    from tools.hl import sfx_harrow_day                 # the afternoon/night additions and the hunt music: last, own seeds
    sfx_harrow_day.define_all(sys.modules[__name__])
    from tools.hl import sfx_harrow_unease              # Tomorrow's incidents (the unease): after those, own seeds
    sfx_harrow_unease.define_all(sys.modules[__name__])


def save(name, x):
    import wave
    OUT.mkdir(parents=True, exist_ok=True)
    y = np.clip(x, -1, 1)
    path = OUT / f"{name}.wav"
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((y * 32767).astype(np.int16).tobytes())
    return path


def log(name, path, sources, licence, note):
    lic = " + ".join(LIC[k] for k in licence.split("+"))
    rel = path.relative_to(ROOT / "unity").as_posix()
    cmd = [str(ROOT / "tools/provenance"), "add", "--asset", name, "--path", rel, "--replace",
           "--tool", "tools/hl/sfx_harrow.py (cut, filter, layer, loop, normalise; numpy/scipy synthesis)",
           "--licence", lic, "--prompt", "none (no AI generation)", "--human-edits", note, "--plan", "n/a"]
    if sources:
        cmd += ["--sources", "; ".join(sources)]
    subprocess.run(cmd, check=True, stdout=subprocess.DEVNULL)


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("--log", action="store_true", help="write a provenance line per file (tools/provenance add)")
    ap.add_argument("--only", default="", help="only clips whose names start with this (several: comma-separated)")
    a = ap.parse_args(argv)
    define_all()
    bad = []
    for name, (fn, sources, licence, note, kind) in R.items():
        if a.only and not name.startswith(tuple(p for p in a.only.split(",") if p)):
            continue
        x = np.asarray(fn(), dtype=np.float64)
        if not np.all(np.isfinite(x)) or np.max(np.abs(x)) < 1e-4:
            bad.append(f"{name}: silent or not finite")
            continue
        if kind == "loop" and not seam_ok(x):
            bad.append(f"{name}: loop seam is not clean")
        path = save(name, x)
        print(f"{name:30s} {kind:7s} {len(x) / SR:6.1f}s  peak {20 * np.log10(np.max(np.abs(x)) + 1e-9):6.1f} dB  rms {db(x):6.1f} dB")
        if a.log:
            log(name, path, sources, licence, note)
    for b in bad:
        print("PROBLEM:", b)
    print(f"sfx_harrow: {len(list(OUT.glob('*.wav')))} files -> {OUT}")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())

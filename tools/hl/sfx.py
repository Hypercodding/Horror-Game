"""Hollow Laws sound effects, synthesised here (own work: no recordings, no samples, no AI).

    tools/.venv/bin/python -m tools.hl.sfx            -> unity/Assets/Art/Audio/*.wav (48 kHz mono 16-bit)

Every sound is built from noise, oscillators, filters and envelopes; loops are made seamless with a crossfade.
Design notes per sound are on each function. Owner brief: "very horror and tense", "no voices".
"""
from __future__ import annotations

from pathlib import Path

import numpy as np
from scipy import signal

SR = 48000
OUT = Path(__file__).resolve().parents[2] / "unity/Assets/Art/Audio"
rng = np.random.default_rng(1979)


# ---------------------------------------------------------------- building blocks

def t(seconds):
    return np.arange(int(seconds * SR)) / SR


def noise(seconds):
    return rng.standard_normal(int(seconds * SR))


def bp(x, lo, hi, order=2):
    sos = signal.butter(order, [lo, hi], btype="bandpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def lp(x, hz, order=2):
    return signal.sosfilt(signal.butter(order, hz, btype="lowpass", fs=SR, output="sos"), x)


def hp(x, hz, order=2):
    return signal.sosfilt(signal.butter(order, hz, btype="highpass", fs=SR, output="sos"), x)


def resonator(x, hz, q):
    b, a = signal.iirpeak(hz, q, fs=SR)
    return signal.lfilter(b, a, x)


def env(n, attack, decay, curve=4.0):
    """Attack (s) then exponential-ish decay over `decay` seconds, as an array of length n."""
    a = int(attack * SR)
    e = np.ones(n)
    if a > 0:
        e[:a] = np.linspace(0, 1, a)
    k = np.arange(n - a) / SR
    e[a:] = np.exp(-curve * k / max(decay, 1e-3))
    return e


def adsr(n, a, d, s, r):
    e = np.full(n, s)
    ai, di, ri = int(a * SR), int(d * SR), int(r * SR)
    e[:ai] = np.linspace(0, 1, ai)
    e[ai:ai + di] = np.linspace(1, s, di)
    e[n - ri:] = np.linspace(s, 0, ri)
    return e


def norm(x, peak=0.9):
    m = np.max(np.abs(x)) or 1.0
    return x / m * peak


def reverb(x, seconds=1.2, wet=0.25, bright=4000):
    """A cheap tiled-room tail: exponentially decaying filtered noise as an impulse response. The tail's energy is
    normalised to `wet` of the dry sound whatever its length (a long tail must not swamp a short click)."""
    n = int(seconds * SR)
    tail = lp(noise(seconds), bright) * np.exp(-6.0 * t(seconds) / seconds)
    tail *= wet / max(np.sqrt(np.sum(tail ** 2)), 1e-9)
    ir = tail
    ir[0] += 1.0
    return signal.fftconvolve(x, ir)[: len(x) + int(n * 0.6)]


def loopable(x, fade=1.0):
    """Crossfade the tail into the head so the clip loops with no seam."""
    f = int(fade * SR)
    head, tail = x[:f], x[-f:]
    w = np.linspace(0, 1, f)
    y = x[f:].copy()
    y[-f:] = tail * (1 - w) + head * w
    return y


def save(name, x, peak=0.9):
    import wave
    OUT.mkdir(parents=True, exist_ok=True)
    data = (np.clip(norm(x, peak), -1, 1) * 32767).astype(np.int16)
    with wave.open(str(OUT / f"{name}.wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    return name


# ---------------------------------------------------------------- the building

def building_drone():
    """60 s loop. A building that breathes: sub rumble, two low tones a few tenths of a hertz apart (slow beating =
    unease), wind in the gaps rising and falling, and a far metallic groan now and then."""
    n = 62
    x = lp(noise(n), 90, 4) * 3.0
    tt = t(n)
    x += 0.35 * np.sin(2 * np.pi * 55.0 * tt) + 0.3 * np.sin(2 * np.pi * 55.37 * tt) + 0.12 * np.sin(2 * np.pi * 82.6 * tt)
    wind = bp(noise(n), 300, 900) * (0.4 + 0.6 * (0.5 + 0.5 * np.sin(2 * np.pi * tt / 17 + 1.3)) ** 2)
    x += wind * 0.5
    for start in (9.0, 31.0, 48.0):
        g = t(3.2)
        groan = np.sin(2 * np.pi * (140 + 25 * np.sin(2 * np.pi * 0.7 * g)) * g + 3 * np.sin(2 * np.pi * 3.1 * g))
        groan = bp(groan + 0.3 * noise(3.2), 100, 900) * adsr(len(g), 0.8, 0.5, 0.6, 1.5) * 0.25
        i = int(start * SR)
        x[i:i + len(groan)] += groan
    return save("amb_building_drone", loopable(x, 2.0), 0.7)


def pipe_drips():
    """30 s loop: water dripping in the pipes, each drop a tiny falling 'plink' in a resonant pipe, plus a hiss."""
    n = 31
    x = hp(noise(n), 3000) * 0.015
    for _ in range(38):
        start = rng.uniform(0, n - 1)
        d = t(0.25)
        f = rng.uniform(900, 2200)
        drop = np.sin(2 * np.pi * (f * (1 - 0.35 * d / 0.25)) * d) * env(len(d), 0.001, 0.08, 6)
        drop *= rng.uniform(0.2, 1.0)
        i = int(start * SR)
        x[i:i + len(drop)] += drop
    x = reverb(x, 1.4, 0.35)
    return save("amb_pipe_drips", loopable(x[: int(n * SR)], 1.0), 0.5)


def sodium_buzz():
    """4 s loop: the one working lamp: 100 Hz mains buzz with harmonics and a nervous flutter."""
    n = 4.2
    tt = t(n)
    flutter = 1 + 0.25 * (np.sin(2 * np.pi * 7.3 * tt) > 0.92)
    x = sum(np.sin(2 * np.pi * 100 * k * tt) / k ** 1.3 for k in range(1, 12))
    x = np.sign(x) * np.abs(x) ** 0.7 * flutter
    return save("amb_sodium_buzz", loopable(bp(x, 90, 4000), 0.2), 0.35)


def window_wind():
    """20 s loop: wind leaning on the window glass: whistle and gusts."""
    n = 21
    tt = t(n)
    gust = 0.5 + 0.5 * np.sin(2 * np.pi * tt / 6.0) * np.sin(2 * np.pi * tt / 2.3 + 1)
    x = bp(noise(n), 500, 1400) * gust
    whistle = np.sin(2 * np.pi * (1250 + 80 * np.sin(2 * np.pi * tt / 3.1)) * tt) * gust ** 3 * 0.15
    return save("amb_window_wind", loopable(x + whistle, 1.5), 0.5)


# ---------------------------------------------------------------- the player and doors

def footsteps():
    """Shoes on glazed tile: a sharp heel transient, a body thump, and the hard room answering. 6 variants."""
    names = []
    for i in range(6):
        d = t(0.35)
        click = hp(noise(0.35), 2500) * env(len(d), 0.0005, 0.012, 8)
        body = resonator(noise(0.35), rng.uniform(140, 220), 3) * env(len(d), 0.002, 0.06, 6) * 2.0
        grit = bp(noise(0.35), 1200, 3500) * env(len(d), 0.003, 0.05, 5) * 0.4
        x = reverb(click + body + grit, 0.6, 0.18)
        names.append(save(f"sfx_step_tile_{i}", x, rng.uniform(0.6, 0.8)))
    return names


def creak(seconds, base, name, slow=False):
    """Stick-slip friction of an old hinge: pulses whose rate wanders, through wooden formants."""
    n = int(seconds * SR)
    rate = base * (1 + 0.6 * np.sin(np.linspace(0, np.pi * (1.3 if slow else 2.4), n)) + 0.2 * rng.standard_normal(n).cumsum() / np.sqrt(n))
    phase = np.cumsum(np.clip(rate, 8, 2000) / SR)
    pulses = (np.diff(np.floor(phase), prepend=0) > 0).astype(float)
    x = np.zeros(n)
    for f, q, g in ((420, 6, 1.0), (980, 8, 0.7), (1650, 10, 0.4), (2600, 12, 0.2)):
        x += resonator(pulses, f * rng.uniform(0.95, 1.05), q) * g
    x *= adsr(n, 0.05, 0.2, 0.8, 0.3)
    return save(name, reverb(x, 0.9, 0.22), 0.8)


def door_sounds():
    creak(1.4, 60, "sfx_door_creak_open")
    creak(1.1, 90, "sfx_door_creak_close", slow=True)
    d = t(0.9)
    thud = np.sin(2 * np.pi * 70 * d) * env(len(d), 0.001, 0.18, 5) * 1.2 + lp(noise(0.9), 600) * env(len(d), 0.001, 0.08, 6)
    latch = hp(noise(0.9), 3000) * env(len(d), 0.0005, 0.01, 8) * 0.6
    save("sfx_door_shut", reverb(thud + np.roll(latch, int(0.03 * SR)), 1.0, 0.25), 0.85)
    r = np.zeros(int(0.6 * SR))
    for k in range(5):
        hit = (lp(noise(0.08), 1500) * env(int(0.08 * SR), 0.0005, 0.03, 6) + hp(noise(0.08), 2500) * env(int(0.08 * SR), 0.0005, 0.008, 8) * 0.5)
        i = int((0.03 + k * 0.1 + rng.uniform(-0.01, 0.01)) * SR)
        r[i:i + len(hit)] += hit * (1 - k * 0.12)
    save("sfx_door_locked_rattle", reverb(r, 0.8, 0.2), 0.8)


def heartbeat():
    """1 s loop at 60 bpm (Unity speeds it up as she nears): lub-dub, felt more than heard."""
    n = 1.0
    x = np.zeros(int(n * SR))
    for start, f, g in ((0.0, 52, 1.0), (0.22, 64, 0.7)):
        d = t(0.25)
        beat = np.sin(2 * np.pi * f * d * (1 - 0.3 * d / 0.25)) * env(len(d), 0.004, 0.12, 5) * g
        i = int(start * SR)
        x[i:i + len(beat)] += beat
    return save("sfx_heartbeat", lp(x, 180), 0.9)


# ---------------------------------------------------------------- the Matron

def heels():
    """A hard heel on tile, deliberate: a crack and a ringing tail. Her near tell (data/bodies/matron.yaml). 4 variants."""
    for i in range(4):
        d = t(1.2)
        crack = hp(noise(1.2), 3000) * env(len(d), 0.0003, 0.006, 8) * 1.4
        ring = resonator(noise(1.2), rng.uniform(2300, 2900), 25) * env(len(d), 0.001, 0.12, 5) * 0.6
        body = resonator(noise(1.2), 260, 4) * env(len(d), 0.001, 0.04, 6)
        save(f"sfx_matron_heel_{i}", reverb(crack + ring + body, 1.4, 0.3), 0.8)


def rustle():
    """3 s loop: starched fabric moving: stiff crackling bursts in the upper mids."""
    n = 3.2
    x = np.zeros(int(n * SR))
    for _ in range(40):
        d = t(rng.uniform(0.04, 0.18))
        burst = bp(rng.standard_normal(len(d)), 1800, 6000) * env(len(d), 0.005, len(d) / SR, 3) * rng.uniform(0.2, 1)
        i = int(rng.uniform(0, n - 0.2) * SR)
        x[i:i + len(burst)] += burst
    return save("sfx_matron_rustle", loopable(x, 0.2), 0.45)


def breath():
    """6 s loop: slow, wet, wrong breathing: noise through vowel-like formants, the inhale catching."""
    n = 6.2
    tt = t(n)
    cycle = (np.sin(2 * np.pi * tt / 3.1 - np.pi / 2) + 1) / 2
    src = noise(n) * cycle ** 1.5
    x = resonator(src, 600, 4) + resonator(src, 1100, 6) * 0.6 + resonator(src, 2500, 8) * 0.25
    catch = (np.sin(2 * np.pi * tt / 3.1 * 9) > 0.7) * (cycle > 0.6) * 0.4
    x = x * (1 + catch) + lp(noise(n), 300) * cycle * 0.3
    return save("sfx_matron_breath", loopable(x, 0.4), 0.55)


def whispers():
    """Whispers with no words: breathy noise shaped into syllables by moving formants. 3 variants, ~3 s each."""
    vowels = [(700, 1200), (400, 2000), (300, 900), (550, 1700), (350, 2300)]
    for v in range(3):
        n = 3.0
        out = np.zeros(int(n * SR))
        pos = 0.1
        while pos < n - 0.4:
            dur = rng.uniform(0.12, 0.3)
            d = t(dur)
            f1, f2 = vowels[rng.integers(len(vowels))]
            src = hp(noise(dur), 300)
            syl = resonator(src, f1, 5) + resonator(src, f2, 7) * 0.7 + bp(src, 4000, 8000) * 0.3
            syl *= adsr(len(d), 0.02, 0.05, 0.6, 0.06)
            i = int(pos * SR)
            out[i:i + len(syl)] += syl
            pos += dur + rng.uniform(0.02, 0.25)
        save(f"sfx_matron_whisper_{v}", reverb(out, 1.6, 0.4), 0.5)


def gurney():
    """A gurney wheel squeaking somewhere far off: her far tell. Rhythmic chirps from a dry caster."""
    n = 3.5
    out = np.zeros(int(n * SR))
    for k in range(7):
        d = t(0.22)
        f = 2100 + 300 * np.sin(2 * np.pi * 6 * d)
        chirp = np.sin(2 * np.pi * np.cumsum(f) / SR) * adsr(len(d), 0.02, 0.05, 0.6, 0.08)
        i = int((0.1 + k * 0.45 + rng.uniform(-0.03, 0.03)) * SR)
        out[i:i + len(chirp)] += chirp * rng.uniform(0.5, 1)
    out += lp(noise(n), 400) * 0.05
    return save("sfx_matron_gurney", reverb(out, 2.0, 0.45, 3000), 0.6)


def stings():
    """Spotted: a scraped-string screech cluster that swells. Windup: rising dissonant cluster + her intake of breath
    (0.8 s, matched to the windup clip). Hit: an impact with a distorted burst and a low boom."""
    d = t(2.2)
    cluster = sum(np.sign(np.sin(2 * np.pi * f * d + 2 * np.sin(2 * np.pi * 5.5 * d))) for f in (466, 493, 523, 554))
    screech = bp(cluster, 400, 5000) * adsr(len(d), 0.05, 0.3, 0.5, 1.4)
    save("sfx_sting_spotted", reverb(screech, 1.8, 0.35), 0.75)

    d = t(0.85)
    rise = sum(np.sin(2 * np.pi * np.cumsum(f0 * (1 + 0.6 * d / 0.85)) / SR) for f0 in (180, 191, 270, 287))
    gasp = bp(noise(0.85), 700, 3000) * np.linspace(0, 1, len(d)) ** 2
    windup = (rise * 0.4 + gasp) * np.linspace(0.2, 1, len(d)) ** 1.5
    save("sfx_matron_windup", reverb(windup, 0.6, 0.2), 0.85)

    d = t(1.6)
    boom = np.sin(2 * np.pi * 45 * d * (1 - 0.4 * d / 1.6)) * env(len(d), 0.001, 0.6, 4) * 1.5
    crash = np.tanh(6 * bp(noise(1.6), 200, 6000)) * env(len(d), 0.001, 0.25, 5)
    save("sfx_matron_hit", reverb(boom + crash, 1.5, 0.3), 0.95)


def clock():
    """2 s loop for the office: an old wall clock, tick and a slightly different tock."""
    x = np.zeros(int(2.0 * SR))
    for start, f in ((0.0, 2600), (1.0, 2200)):
        d = t(0.12)
        tick = resonator(hp(noise(0.12), 1500), f, 18) * env(len(d), 0.0005, 0.03, 7)
        i = int(start * SR)
        x[i:i + len(tick)] += tick
    return save("amb_office_clock", reverb(x, 0.5, 0.15)[: len(x)], 0.5)


def main():
    clock()
    building_drone(); pipe_drips(); sodium_buzz(); window_wind()
    footsteps(); door_sounds(); heartbeat()
    heels(); rustle(); breath(); whispers(); gurney(); stings()
    files = sorted(p.name for p in OUT.glob("*.wav"))
    print(f"sfx: {len(files)} files -> {OUT}")


if __name__ == "__main__":
    main()

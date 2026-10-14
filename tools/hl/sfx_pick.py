"""Builds the game's sounds from licensed recordings (owner 2026-10-13: the synthesised set was "not horror, very low").

Sources (raw files in audio_incoming/, git-ignored; terms in provenance/terms/):
  - Sonniss #GameAudioGDC 2023 bundle: royalty-free, commercial, no attribution, editing allowed (EULA saved)
  - Kenney Impact Sounds + RPG Audio: CC0
  - OpenGameArt "Horror Hit Soundpack 1": CC0
Each game sound is a small recipe: pick, trim, pitch, layer, filter, then normalise to a set loudness so the mix is
loud and consistent. Output replaces unity/Assets/Art/Audio/<name>.wav (same names, so the scene wiring stays).
Sounds without a recipe keep their synthesised version (tools/hl/sfx.py).

    tools/.venv/bin/python -m tools.hl.sfx_pick
"""
from __future__ import annotations

import datetime
import hashlib
import json
from fractions import Fraction
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy import signal

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "audio_incoming"
OUT = ROOT / "unity/Assets/Art/Audio"
PROV = ROOT / "provenance/assets.jsonl"
SR = 48000
SON = "sonniss_gdc2023"
KEN_I = "kenney/impact-sounds/Audio"
KEN_R = "kenney/rpg-audio/Audio"
OGA = "oga/horror_hit/Horror Hit Soundpack 1/Sound"
LICENCE = {
    "sonniss": "Sonniss #GameAudioGDC 2023 EULA: royalty-free, commercial, no attribution (provenance/terms/Sonniss_GDC2023_License.pdf)",
    "kenney": "CC0 1.0 (provenance/terms/Kenney_CC0_License.txt)",
    "own": "own work (synthesised in tools/hl/sfx_pick.py)",
    "oga": "CC0 1.0 (provenance/terms/OGA_HorrorHitSoundpack1_CC0.txt)",
}


# ---------------------------------------------------------------- audio helpers

def load(rel: str, start: float = 0.0, end: float | None = None) -> np.ndarray:
    data, sr = sf.read(str(SRC / rel), always_2d=True, dtype="float32")
    x = data[:, :2].mean(axis=1) if data.shape[1] <= 2 else data[:, :2].mean(axis=1)   # 5.1: front L/R only
    if sr != SR:
        fr = Fraction(SR, sr).limit_denominator(1000)
        x = signal.resample_poly(x, fr.numerator, fr.denominator)
    a, b = int(start * SR), (int(end * SR) if end else len(x))
    return x[a:b].astype(np.float64)


def trim(x, db=-50.0):
    thr = 10 ** (db / 20) * max(np.max(np.abs(x)), 1e-9)
    idx = np.where(np.abs(x) > thr)[0]
    return x[idx[0]: idx[-1] + 1] if len(idx) else x


def pitch(x, factor):
    """Resample: factor < 1 is slower and deeper."""
    fr = Fraction(factor).limit_denominator(200)
    return signal.resample_poly(x, fr.denominator, fr.numerator)


def fade(x, fin=0.005, fout=0.05):
    y = x.copy()
    a, b = int(fin * SR), int(fout * SR)
    if a:
        y[:a] *= np.linspace(0, 1, a)
    if b:
        y[-b:] *= np.linspace(1, 0, b)
    return y


def lp(x, hz):
    return signal.sosfilt(signal.butter(2, hz, "lowpass", fs=SR, output="sos"), x)


def hp(x, hz):
    return signal.sosfilt(signal.butter(2, hz, "highpass", fs=SR, output="sos"), x)


def mix(*layers):
    """layers: (signal, offset_seconds, gain_db)."""
    n = max(int(o * SR) + len(s) for s, o, _ in layers)
    out = np.zeros(n)
    for s, o, g in layers:
        i = int(o * SR)
        out[i:i + len(s)] += s * 10 ** (g / 20)
    return out


def room(x, seconds=0.9, wet=0.18):
    rng = np.random.default_rng(7)
    n = int(seconds * SR)
    tail = lp(rng.standard_normal(n), 5000) * np.exp(-6 * np.arange(n) / n)
    tail *= wet / np.sqrt(np.sum(tail ** 2))
    tail[0] += 1.0
    return signal.fftconvolve(x, tail)[: len(x) + int(n * 0.6)]


def loop(x, xfade=2.0):
    f = int(xfade * SR)
    y = x[f:].copy()
    w = np.linspace(0, 1, f)
    y[-f:] = x[-f:] * (1 - w) + x[:f] * w
    return y


def peak_to(x, db):
    return x / max(np.max(np.abs(x)), 1e-9) * 10 ** (db / 20)


def rms_to(x, db, ceiling=-1.0):
    y = x / max(np.sqrt(np.mean(x ** 2)), 1e-9) * 10 ** (db / 20)
    lim = 10 ** (ceiling / 20)
    return np.where(np.abs(y) > lim * 0.7, np.sign(y) * (lim * 0.7 + (lim * 0.3) * np.tanh((np.abs(y) - lim * 0.7) / (lim * 0.3))), y)


def loud(x, db=-1.0, drive=2.0):
    """Jump-scare loudness: soft-clip saturation, then peak to `db`."""
    return peak_to(np.tanh(drive * peak_to(x, 0.0)), db)


# ---------------------------------------------------------------- recipes

def recipes():
    R = {}
    conc = [f"{KEN_I}/footstep_concrete_00{i}.ogg" for i in range(5)]
    for i in range(6):
        s = trim(load(conc[i % 5]))
        if i == 5:
            s = pitch(s, 0.92)
        R[f"sfx_step_tile_{i}"] = (peak_to(fade(room(s, 0.5, 0.12)), -3), [conc[i % 5]], "kenney",
                                   "Kenney concrete footstep + small tiled-room tail")
    for i in range(4):
        s = hp(pitch(trim(load(conc[(i + 2) % 5])), 1.35), 500)
        R[f"sfx_matron_heel_{i}"] = (peak_to(fade(room(s, 1.2, 0.3)), -2), [conc[(i + 2) % 5]], "kenney",
                                     "Kenney concrete step pitched up into a hard heel click + corridor tail")

    squeal = f"{SON}/Justsoundeffects - Metal Movements/METLFric_Metal Squeal 02_JSE_MM_Stereo.flac"
    opn = mix((trim(load(f"{KEN_R}/doorOpen_2.ogg")), 0, 0), (pitch(trim(load(f"{KEN_R}/creak2.ogg")), 0.8), 0.12, -3),
              (lp(pitch(load(squeal, 0.4, 1.8), 0.7), 2500), 0.2, -12))
    R["sfx_door_creak_open"] = (peak_to(fade(room(opn, 0.9, 0.2), 0.002, 0.2), -2), [f"{KEN_R}/doorOpen_2.ogg", f"{KEN_R}/creak2.ogg", squeal],
                                "kenney+sonniss", "Kenney door open + creak (slowed) + a low metal squeal")
    cls = mix((pitch(trim(load(f"{KEN_R}/creak1.ogg")), 0.85), 0, 0), (pitch(trim(load(f"{KEN_R}/creak3.ogg")), 0.75), 0.35, -4))
    R["sfx_door_creak_close"] = (peak_to(fade(room(cls, 0.8, 0.2)), -3), [f"{KEN_R}/creak1.ogg", f"{KEN_R}/creak3.ogg"], "kenney",
                                 "Kenney creaks, slowed")
    shut = mix((trim(load(f"{KEN_R}/doorClose_3.ogg")), 0, 0), (lp(trim(load(f"{KEN_I}/impactWood_heavy_000.ogg")), 900), 0, -2))
    R["sfx_door_shut"] = (peak_to(fade(room(shut, 1.1, 0.22)), -1), [f"{KEN_R}/doorClose_3.ogg", f"{KEN_I}/impactWood_heavy_000.ogg"],
                          "kenney", "Kenney door close + heavy wood impact, boomed in the corridor")
    handle = f"{SON}/Sonic Bat - Videogame Foley Essentials Vol. I/SBvfe1_Door Handle D 002.flac"
    R["sfx_door_locked_rattle"] = (peak_to(fade(trim(load(handle))), -3), [handle], "sonniss", "Sonic Bat door handle (locked)")

    breath_a = f"{SON}/344 Audio - Zombie Specimens Vol. 2/CREAHmn_Test Subject 2  12_344 Audio_Zombie Specimens Vol 2.flac"
    breath_b = f"{SON}/344 Audio - Zombie Specimens Vol. 2/CREAHmn_Test Subject 6 09_344 Audio_Zombie Specimens Vol 2.flac"
    b = np.concatenate([pitch(trim(load(breath_a)), 0.82), np.zeros(int(0.6 * SR)), pitch(trim(load(breath_b)), 0.8), np.zeros(int(0.8 * SR))])
    R["sfx_matron_breath"] = (rms_to(loop(lp(b, 6000), 0.3), -20), [breath_a, breath_b], "sonniss", "344 Audio creature breaths, slowed and darkened, looped")

    widow = f"{SON}/344 Audio - Screaming/VOXScrm_Weeping Widow, Crying, Heartbreak, Perspective_344 Audio_Screaming_02.flac"
    subj3 = f"{SON}/344 Audio - Zombie Specimens Vol. 2/CREAHmn_Test Subject 3 10_344 Audio_Zombie Specimens Vol 2.flac"
    call = f"{SON}/David Dumais Audio - Monster Sound FX Pack 2/MonsterPack2_Monster10_Call09.flac"
    R["sfx_matron_whisper_0"] = (peak_to(fade(room(pitch(load(widow, 2.0, 9.0), 0.9), 1.6, 0.35), 0.3, 0.8), -4), [widow], "sonniss",
                                 "344 Audio weeping widow (distant), slowed: she sobs in the dark")
    R["sfx_matron_whisper_1"] = (peak_to(fade(room(pitch(trim(load(subj3)), 0.78), 1.4, 0.3)), -4), [subj3], "sonniss", "344 Audio creature gasp, deepened")
    R["sfx_matron_whisper_2"] = (peak_to(fade(room(pitch(trim(load(call)), 0.65), 1.8, 0.35)), -5), [call], "sonniss", "David Dumais monster call, slowed into a low moan")

    gate = f"{SON}/Justsoundeffects - Metal Movements/DOORHdwr_Big Metal Gate Pushbar Squeak 02_JSE_MM_Stereo.flac"
    R["sfx_matron_gurney"] = (peak_to(fade(room(pitch(load(gate, 0.0, 4.5), 1.15), 2.0, 0.4), 0.05, 0.6), -4), [gate], "sonniss",
                              "Justsoundeffects metal squeak, pitched up: a dry gurney caster far away")

    stinger = f"{SON}/Marek Klemczak - Horror Stingers From Hell/DSGNStngr_HSFH Stinger 22_MarkTheChef_Horror.flac"
    R["sfx_sting_spotted"] = (loud(fade(trim(load(stinger)), 0.002, 0.4), -1, 1.4), [stinger], "sonniss", "Marek Klemczak horror stinger")

    riser = f"{SON}/Justsoundeffects - Horror Jumpscares/DSGNRise_String Riser 13_JSE_HJS.flac"
    gasp = f"{SON}/344 Audio - Zombie Specimens Vol. 2/CREAHmn_Test Subject 4 05_344 Audio_Zombie Specimens Vol 2.flac"
    r = load(riser)
    env = np.convolve(np.abs(r), np.ones(2400) / 2400, mode="same")
    pk = int(np.argmax(env))
    seg = r[max(0, pk - int(0.85 * SR)): pk]
    windup = mix((seg, 0, 0), (trim(load(gasp)), 0.0, -3))[: int(0.85 * SR)]
    R["sfx_matron_windup"] = (loud(fade(windup, 0.01, 0.01), -1, 1.6), [riser, gasp], "sonniss",
                              "string riser cut to end at its peak (0.85 s = the windup) + a creature gasp")

    scream = f"{SON}/344 Audio - Jump Scares/Mangled Scream 12.flac"
    slash = f"{SON}/344 Audio - Jump Scares/Slasher Hit  05.flac"
    crunch = f"{SON}/344 Audio - Flesh, Bones & Gore/Heavy Body Crunch 02.flac"
    bass = f"{OGA}/Pitches/Very Bassy/Very Bassy 4.wav"
    hit_layers = [(trim(load(scream)), 0, 0), (trim(load(slash)), 0, -2), (load(crunch, 0, 1.4), 0.05, -8)]
    srcs = [scream, slash, crunch]
    if (SRC / bass).exists():
        hit_layers.append((trim(load(bass)), 0, -3))
        srcs.append(bass)
    R["sfx_matron_hit"] = (loud(fade(mix(*hit_layers), 0.001, 0.5), -0.5, 2.5), srcs, "sonniss+oga",
                           "jump scare: mangled scream + slasher hit + body crunch + sub hit, saturated")

    drone = f"{SON}/Systematic Sound - Tonal Elements Atrox – Horror & Tension Elements/Dark Ambience Drone Sanctuary Of Death.flac"
    rumble = f"{SON}/344 Audio - Haunting Ambiences Vol. 2/Super Low Rumbles, Apocalypse, Underwater, Groans.flac"
    bed = mix((load(drone, 20, 86), 0, 0), (load(rumble, 30, 96), 0, -5))
    R["amb_building_drone"] = (rms_to(loop(bed, 4.0), -22), [drone, rumble], "sonniss", "Systematic Sound dark drone + 344 Audio low rumbles, looped")
    groans = f"{SON}/344 Audio - Haunting Ambiences Vol. 2/Monster Ambience, Distant Destruction, Huge Groans.flac"
    R["amb_distant_groans"] = (rms_to(loop(load(groans, 10, 100), 4.0), -26), [groans], "sonniss", "344 Audio distant groans, looped")
    wind = f"{SON}/toneglowlibraries - Wind and Rain Interior/Wind, Interior, Rooftop, Soft, Whoosh.flac"
    R["amb_window_wind"] = (rms_to(loop(load(wind, 10, 52), 3.0), -22), [wind], "sonniss", "toneglow interior wind, looped")
    rain = f"{SON}/toneglowlibraries - Wind and Rain Interior/Rain, Interior, Window, fat raindrops.flac"
    R["amb_rain_window"] = (rms_to(loop(load(rain, 20, 70), 3.0), -24), [rain], "sonniss", "toneglow rain on a window, looped")
    clock = f"{SON}/InspectorJ - Essentials 02 Clocks/CLOCKTick_InsJ_Clock-03_Ticking_Multi_LOOP.flac"
    R["amb_office_clock"] = (rms_to(load(clock), -26), [clock], "sonniss", "InspectorJ wall clock loop")
    chase = f"{SON}/Federico Soler Fernandez - Complex Cinematic Tension Sounds/CCTS - H - Full Mix.flac"
    R["amb_chase_layer"] = (rms_to(loop(load(chase), 2.0), -18), [chase], "sonniss", "Federico Soler cinematic tension, looped: the chase layer")

    # the office (home screen) and the splash
    sting14 = f"{SON}/Marek Klemczak - Horror Stingers From Hell/DSGNStngr_HSFH Stinger 14_MarkTheChef_Horror.flac"
    R["sfx_splash_sting"] = (peak_to(fade(trim(load(sting14)), 0.002, 0.8), -2), [sting14], "sonniss", "Marek Klemczak horror stinger (the title)")
    knock = f"{SON}/Justsoundeffects - Doors/DOORKnck-INT_Glass Frontdoor Knock_JSE_DO_Distance Mono.flac"
    k = trim(load(knock))
    R["sfx_office_knock"] = (peak_to(fade(room(lp(pitch(k[: int(3.2 * SR)], 0.8), 2500), 1.5, 0.35), 0.002, 0.6), -4), [knock], "sonniss",
                             "Justsoundeffects distant knock, slowed and darkened: someone at the office door")
    music = f"{SON}/Federico Soler Fernandez - Complex CInematic Mystery Sounds/CCMS - Scene 002 - Full Mix.flac"
    R["amb_office_music"] = (rms_to(loop(load(music), 3.0), -24), [music], "sonniss", "Federico Soler cinematic mystery bed, looped (home screen)")
    R["sfx_ui_paper"] = (peak_to(fade(trim(load(f"{KEN_R}/bookFlip1.ogg"))), -6), [f"{KEN_R}/bookFlip1.ogg"], "kenney", "Kenney page flip (menu taps)")
    R["sfx_lamp_click"] = (peak_to(fade(trim(load(f"{KEN_R}/metalClick.ogg"))), -6), [f"{KEN_R}/metalClick.ogg"], "kenney", "Kenney metal click (desk lamp)")

    # ---- the capture (research/30_CAPTURE_SPEC.md): her own voice, no weapon sounds
    VOX = f"{SON}/344 Audio - Screaming"
    JSE = f"{SON}/Justsoundeffects - Horror Jumpscares"
    ZS = f"{SON}/344 Audio - Zombie Specimens Vol. 2"
    fem = f"{VOX}/VOXScrm_Female Scream in Pain, Agony, Wounded 2_344 Audio_Screaming.flac"
    horr = f"{JSE}/DSGNStngr_Horrifying Scream 04_JSE_HJS.flac"
    mang = f"{SON}/344 Audio - Jump Scares/Mangled Scream 12.flac"
    mon = f"{SON}/David Dumais Audio - Monster Sound FX Pack 2/MonsterPack2_Monster06_Attack13.flac"
    thump = f"{SON}/344 Audio - Flesh, Bones & Gore/Heavy Body Crunch 02.flac"

    def scream(main, extra=None, semis=-3.0):
        """Four layers (spec): her scream; a -5 semitone copy for weight; a distorted 2-4 kHz band that phone speakers
        carry; a low thump at the onset. Limited loud, never clipped hard."""
        m = trim(load(main))[: int(1.8 * SR)]
        m = pitch(m, 2 ** (semis / 12))
        low = pitch(m, 2 ** (-5 / 12))
        band = np.tanh(4 * hp(lp(m, 4000), 2000))
        th = lp(trim(load(thump))[: int(0.35 * SR)], 180)
        layers = [(m, 0.0, 0), (low, 0.0, -5), (band, 0.0, -9), (th, 0.0, -2)]
        if extra:
            layers.append((pitch(trim(load(extra))[: int(1.6 * SR)], 0.9), 0.04, -4))
        return loud(fade(mix(*layers), 0.001, 0.25), -0.8, 1.8)

    R["sfx_capture_scream_0"] = (scream(fem, horr, -3), [fem, horr, thump], "sonniss", "capture scream: female scream -3 st + horrifying scream + -5 st copy + 2-4 kHz band + thump")
    R["sfx_capture_scream_1"] = (scream(horr, None, -2), [horr, thump], "sonniss", "capture scream: horrifying scream, layered (spec)")
    R["sfx_capture_scream_2"] = (scream(mang, fem, -1), [mang, fem, thump], "sonniss", "capture scream: mangled scream + female scream, layered")
    R["sfx_capture_scream_3"] = (scream(fem, mon, -4), [fem, mon, thump], "sonniss", "capture scream: female scream -4 st + monster attack, layered")

    inhale = f"{ZS}/CREAHmn_Test Subject 4 05_344 Audio_Zombie Specimens Vol 2.flac"
    R["sfx_matron_inhale"] = (peak_to(fade(pitch(trim(load(inhale))[: int(0.7 * SR)], 0.85), 0.005, 0.12), -2), [inhale], "sonniss",
                              "creature gasp cut to a sharp wet inhale (her windup tell)")
    close = f"{ZS}/CREAHmn_Test Subject 2  12_344 Audio_Zombie Specimens Vol 2.flac"
    R["sfx_capture_breath"] = (peak_to(fade(lp(pitch(trim(load(close)), 0.7), 5000), 0.05, 0.3), -4), [close], "sonniss",
                               "creature breath slowed, dry and close: her breath on your face")
    peel = f"{SON}/344 Audio - Flesh, Bones & Gore/Skin Peel 04.flac"
    gasp = f"{VOX}/VOXScrm_Male in Shock 4_344 Audio_Screaming.flac"
    grab = mix((trim(load(peel))[: int(0.5 * SR)], 0, -2), (trim(load(gasp))[: int(0.45 * SR)], 0.03, -6), (trim(load(f"{KEN_R}/cloth3.ogg")), 0, 0))
    R["sfx_capture_grab"] = (loud(fade(grab, 0.001, 0.1), -1, 1.3), [peel, gasp, f"{KEN_R}/cloth3.ogg"], "sonniss+kenney", "her hand closing on you: cloth, wet grip, a gasp")
    hiss = f"{ZS}/CREAHmn_Test Subject 6 09_344 Audio_Zombie Specimens Vol 2.flac"
    R["sfx_matron_hiss"] = (peak_to(fade(hp(pitch(trim(load(hiss))[: int(1.0 * SR)], 1.1), 300), 0.005, 0.2), -3), [hiss], "sonniss", "creature hiss (she missed)")
    slam = mix((lp(trim(load(f"{KEN_I}/impactWood_heavy_002.ogg")), 2500), 0, 0), (hp(trim(load(f"{KEN_I}/impactPlate_heavy_001.ogg")), 600), 0.0, -10))
    R["sfx_matron_slam"] = (peak_to(fade(room(slam, 1.0, 0.3)), -1), [f"{KEN_I}/impactWood_heavy_002.ogg", f"{KEN_I}/impactPlate_heavy_001.ogg"], "kenney",
                            "her hand slamming the wall where you were")
    quiet = f"{ZS}/CREAHmn_Test Subject 3 10_344 Audio_Zombie Specimens Vol 2.flac"
    R["sfx_capture_quiet"] = (peak_to(fade(pitch(trim(load(quiet))[::-1], 0.75), 0.2, 0.4), -6), [quiet], "sonniss", "reversed, slowed creature breath: the rare silent capture")
    # ---- the scare director's incidents (research/29): sharp, physical, loud; each one a real event in the building
    rng = np.random.default_rng(29)
    def synth_zap(dur=0.35, f=90.0):
        t = np.arange(int(dur * SR)) / SR
        crackle = rng.standard_normal(len(t)) * (rng.random(len(t)) < 0.06)
        hum = np.sign(np.sin(2 * np.pi * f * t)) * 0.4
        return hp(crackle * 3 + hum, 120) * np.exp(-t / (dur * 0.5))
    rattle = f"{SON}/Justsoundeffects - Metal Movements/METLMvmt_Metal Rattle 11_JSE_MM_Mono.flac"
    crash = mix((trim(load(f"{KEN_I}/impactMetal_heavy_001.ogg")), 0, 0), (trim(load(f"{KEN_I}/impactPlate_heavy_002.ogg")), 0.04, -2),
                (trim(load(rattle))[: int(1.4 * SR)], 0.06, -3), (lp(pitch(load(squeal, 0.4, 1.2), 0.9), 3000), 0.0, -9))
    R["sfx_inc_gurney_crash"] = (loud(fade(room(crash, 1.6, 0.35), 0.001, 0.4), -0.5, 1.6), [f"{KEN_I}/impactMetal_heavy_001.ogg", f"{KEN_I}/impactPlate_heavy_002.ogg", rattle, squeal],
                                 "kenney+sonniss", "a gurney smashing into a wall: metal impacts, plate crash, rattle, squeal")
    slam = mix((trim(load(f"{KEN_R}/doorClose_4.ogg")), 0, 0), (trim(load(f"{KEN_I}/impactWood_heavy_003.ogg")), 0, -1), (lp(trim(load(f"{KEN_I}/impactPunch_heavy_000.ogg")), 200), 0, -2))
    R["sfx_inc_door_slam"] = (loud(fade(room(slam, 1.8, 0.4), 0.001, 0.5), -0.5, 1.5), [f"{KEN_R}/doorClose_4.ogg", f"{KEN_I}/impactWood_heavy_003.ogg", f"{KEN_I}/impactPunch_heavy_000.ogg"],
                              "kenney", "a door slammed hard enough to shake the frame")
    R["sfx_omen_door_far"] = (peak_to(fade(room(lp(slam, 900), 2.4, 0.6), 0.01, 0.8), -9), [f"{KEN_R}/doorClose_4.ogg", f"{KEN_I}/impactWood_heavy_003.ogg"],
                              "kenney", "the same slam far away in the building")
    drawer = mix((trim(load(f"{KEN_I}/impactWood_medium_001.ogg")), 0, 0), (trim(load(f"{KEN_I}/impactPlank_medium_002.ogg")), 0.09, -2),
                 (trim(load(f"{KEN_R}/metalLatch.ogg")), 0.0, -4), (trim(load(f"{KEN_R}/bookFlip2.ogg")), 0.25, -6), (trim(load(f"{KEN_R}/bookPlace1.ogg")), 0.4, -6),
                 (trim(load(f"{KEN_I}/impactWood_light_003.ogg")), 0.55, -6))
    R["sfx_inc_drawer_burst"] = (loud(fade(room(drawer, 1.2, 0.3), 0.001, 0.3), -1, 1.3), [f"{KEN_I}/impactWood_medium_001.ogg", f"{KEN_I}/impactPlank_medium_002.ogg", f"{KEN_R}/metalLatch.ogg", f"{KEN_R}/bookFlip2.ogg", f"{KEN_R}/bookPlace1.ogg"],
                                 "kenney", "a drawer shooting open, its files spilling")
    dist = f"{SON}/344 Audio - Jump Scares/Radioactive Distortion  19.flac"
    t = np.arange(int(2.2 * SR)) / SR
    fb = np.tanh(6 * np.sin(2 * np.pi * (2600 + 500 * t) * t)) * np.minimum(1, t / 0.15) * np.exp(-np.maximum(0, t - 1.6) / 0.2)
    R["sfx_inc_pa_shriek"] = (loud(fade(mix((fb, 0, -4), (trim(load(dist))[: int(2.2 * SR)], 0.0, 0)), 0.005, 0.2), -0.5, 1.4), [dist],
                              "sonniss+own", "PA feedback shriek: synthesised feedback over 344 Audio radioactive distortion")
    burst = mix((trim(load(f"{KEN_I}/impactGlass_heavy_002.ogg")), 0, 0), (synth_zap(0.25, 120), 0, -6),
                (trim(load(f"{KEN_I}/impactGlass_light_001.ogg")), 0.35, -8), (trim(load(f"{KEN_I}/impactGlass_light_003.ogg")), 0.6, -10))
    R["sfx_inc_bulb_burst"] = (loud(fade(room(burst, 1.0, 0.25), 0.001, 0.3), -1, 1.3), [f"{KEN_I}/impactGlass_heavy_002.ogg", f"{KEN_I}/impactGlass_light_001.ogg", f"{KEN_I}/impactGlass_light_003.ogg"],
                               "kenney+own", "a bulb exploding (glass) with an electric pop, glass raining down")
    fuse = mix((synth_zap(0.6, 60), 0, 0), (trim(load(f"{KEN_I}/impactMetal_medium_002.ogg")), 0.02, -3), (lp(synth_zap(1.2, 50), 400), 0.1, -12))
    R["sfx_inc_fuse_blows"] = (loud(fade(room(fuse, 1.2, 0.3), 0.001, 0.4), -1, 1.6), [f"{KEN_I}/impactMetal_medium_002.ogg"],
                               "kenney+own", "a fuse box cracking and sparking (synthesised arc + metal impact)")
    t = np.arange(int(1.8 * SR)) / SR
    gate = (np.sin(2 * np.pi * 7 * t + 3 * np.sin(2 * np.pi * 1.3 * t)) > -0.2).astype(float)
    static = signal.sosfilt(signal.butter(2, [500, 4500], "bandpass", fs=SR, output="sos"), rng.standard_normal(len(t))) * (0.4 + 0.6 * gate)
    R["sfx_inc_radio_static"] = (loud(fade(static, 0.002, 0.15), -2, 1.8), [], "own", "your radio bursting into static (synthesised)")
    t = np.arange(int(2.6 * SR)) / SR
    tin = (np.sin(2 * np.pi * 6150 * t) + 0.3 * np.sin(2 * np.pi * 6230 * t)) * np.exp(-t / 1.4) * np.minimum(1, t / 0.08)
    R["sfx_tinnitus"] = (peak_to(tin, -14), [], "own", "synthesised ear ring after the cut (two close sines, slow decay)")

    # ---- a Warden's counters (owner 2026-10-14: salt, candles, the bell, the valves must be usable, and heard)
    trng = np.random.default_rng(41)

    def bell_strike(f0=392.0, dur=4.5):
        t = np.arange(int(dur * SR)) / SR
        # an iron call bell: inharmonic partials (hum, prime, tierce, quint, nominal, upper), higher ones die faster
        parts = [(0.5, 0.5, 1.1), (1.0, 1.0, 1.6), (1.19, 0.6, 2.2), (1.5, 0.45, 2.8), (2.0, 0.7, 3.5), (2.74, 0.3, 5.0), (3.4, 0.2, 7.0)]
        x = sum(a * np.sin(2 * np.pi * f0 * r * t * (1 + 0.0008 * np.sin(2 * np.pi * 0.9 * t))) * np.exp(-d * t) for r, a, d in parts)
        return x * (1 - np.exp(-t * 900))

    clang = trim(load(f"{KEN_I}/impactBell_heavy_001.ogg"))
    bell = mix((bell_strike(), 0, 0), (clang, 0, -8), (bell_strike(), 0.62, -2), (clang, 0.62, -10), (bell_strike(), 1.3, -5))
    R["sfx_tool_bell"] = (peak_to(fade(room(bell, 2.5, 0.35), 0.001, 0.8), -1), [f"{KEN_I}/impactBell_heavy_001.ogg"],
                          "kenney+own", "the iron call bell rung three times by its rope (synthesised bell partials + Kenney bell clang), hall tail")

    def grains(dur, rate, env):
        n = int(dur * SR)
        x = np.zeros(n)
        k = trng.poisson(rate * dur)
        for at in trng.integers(0, n - 200, k):
            g = trng.standard_normal(80) * np.exp(-np.arange(80) / (8 + 20 * trng.random()))
            x[at:at + 80] += g * (0.3 + trng.random())
        t = np.arange(n) / n
        return hp(lp(x * env(t), 9000), 1800)

    pour = mix((grains(1.7, 2600, lambda t: np.minimum(t * 6, 1) * np.minimum((1 - t) * 4, 1)), 0, 0),
               (lp(trng.standard_normal(int(1.7 * SR)), 900) * 0.04, 0, -6))
    R["sfx_tool_salt_pour"] = (peak_to(fade(room(pour, 0.5, 0.1), 0.01, 0.2), -6), [], "own",
                               "rock salt poured in a line across a floor (synthesised grains)")
    scoop = mix((trim(load(f"{KEN_I}/impactMetal_light_002.ogg")), 0, -10), (grains(0.6, 3500, lambda t: np.exp(-t * 4)), 0.03, 0))
    R["sfx_tool_salt_scoop"] = (peak_to(fade(room(scoop, 0.4, 0.1)), -6), [f"{KEN_I}/impactMetal_light_002.ogg"],
                                "kenney+own", "an iron scoop into a bin of rock salt")

    n = int(1.6 * SR); t = np.arange(n) / SR
    strike = signal.sosfilt(signal.butter(2, [1500, 7000], "bandpass", fs=SR, output="sos"), trng.standard_normal(n)) * np.exp(-((t - 0.08) / 0.05) ** 2)
    flare = lp(trng.standard_normal(n), 700) * np.clip((t - 0.1) / 0.08, 0, 1) * np.exp(-np.clip(t - 0.18, 0, None) * 3) * 0.8
    flutter = lp(trng.standard_normal(n), 300) * (0.15 + 0.1 * np.sin(2 * np.pi * 5.5 * t)) * np.clip((t - 0.4) / 0.3, 0, 1)
    R["sfx_tool_match"] = (peak_to(fade(strike + flare + flutter, 0.002, 0.3), -4), [], "own",
                           "a match struck, its flare, candle wicks catching (synthesised)")

    squeak = load(f"{SON}/Justsoundeffects - Metal Movements/DOORHdwr_Big Metal Gate Pushbar Squeak 02_JSE_MM_Stereo.flac")
    squeak = fade(trim(squeak)[: int(1.4 * SR)], 0.01, 0.3)
    n = int(3.0 * SR); t = np.arange(n) / SR
    rush = lp(trng.standard_normal(n), 2500) * np.clip((t - 1.0) / 1.2, 0, 1) * 0.5
    valve = mix((pitch(squeak, 0.8), 0, 0), (trim(load(f"{KEN_I}/impactMetal_heavy_003.ogg")), 1.1, -4), (rush, 0, -6))
    R["sfx_tool_valve"] = (peak_to(fade(room(valve, 1.2, 0.3), 0.01, 0.6), -2),
                           [f"{SON}/Justsoundeffects - Metal Movements/DOORHdwr_Big Metal Gate Pushbar Squeak 02_JSE_MM_Stereo.flac", f"{KEN_I}/impactMetal_heavy_003.ogg"],
                           "sonniss+kenney+own", "a seized valve wheel forced round (pitched-down gate squeak), a clunk, then water starting to run")

    n = int(8.0 * SR); t = np.arange(n) / SR
    water = signal.sosfilt(signal.butter(2, [200, 3200], "bandpass", fs=SR, output="sos"), trng.standard_normal(n)) * (0.6 + 0.4 * lp(trng.standard_normal(n), 3) * 8)
    for at in trng.uniform(0, 7.8, 70):                            # bubbles and gurgles: short rising chirps
        m = int(0.03 * SR); tt = np.arange(m) / SR; f = trng.uniform(300, 900)
        i = int(at * SR)
        water[i:i + m] += np.sin(2 * np.pi * (f * tt + 4000 * tt ** 2)) * np.hanning(m) * trng.uniform(0.3, 1.0)
    R["amb_water_run"] = (rms_to(loop(water, 1.0), -24), [], "own", "water running fast along a floor channel, looped (synthesised)")

    # ---- the night shift's radios: each warden's handset keys up with its own click and band of static
    for k, (lo, hi, f0) in enumerate([(700, 3200, 1180.0), (500, 2600, 940.0), (900, 3800, 1420.0), (600, 3000, 1060.0)]):
        n = int(0.42 * SR); t = np.arange(n) / SR
        click = np.sin(2 * np.pi * f0 * t) * np.exp(-t * 90) * 0.6 + trng.standard_normal(n) * np.exp(-t * 160) * 0.5
        hiss = signal.sosfilt(signal.butter(2, [lo, hi], "bandpass", fs=SR, output="sos"), trng.standard_normal(n)) \
            * np.clip((t - 0.02) / 0.03, 0, 1) * np.exp(-np.clip(t - 0.25, 0, None) * 18) * 0.35
        R[f"sfx_radio_key_{k}"] = (peak_to(fade(click + hiss, 0.001, 0.05), -6), [], "own",
                                  f"warden {k}'s radio keying up: a click and a band of static (synthesised)")
    return R


def save(name, x):
    import wave
    OUT.mkdir(parents=True, exist_ok=True)
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    path = OUT / f"{name}.wav"
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    return path


def provenance(name, path, sources, licence, note):
    lines = [json.loads(l) for l in PROV.read_text().splitlines() if l.strip()] if PROV.exists() else []
    lines = [l for l in lines if l.get("asset") != name]
    lic = " + ".join(LICENCE[k] for k in licence.split("+"))
    lines.append({"asset": name, "path": str(path.relative_to(ROOT / "unity")), "date": datetime.date.today().isoformat(),
                  "tool": "tools/hl/sfx_pick.py (trim, pitch, layer, filter, normalise)", "plan": "n/a", "licence": lic,
                  "prompt": "none (no AI generation)", "human_edits": note, "sources": sources,
                  "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    PROV.write_text("".join(json.dumps(l) + "\n" for l in lines))


def main():
    for name, (x, sources, licence, note) in recipes().items():
        path = save(name, x)
        provenance(name, path, sources, licence, note)
        print(f"{name:26s} {len(x) / SR:5.1f}s  peak {20 * np.log10(np.max(np.abs(x)) + 1e-9):6.1f} dB  rms {20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-9):6.1f} dB")


if __name__ == "__main__":
    main()

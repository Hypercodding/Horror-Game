"""Which motion-capture takes become which clips for the Tomorrow's Files people (CMU Graphics Lab Motion Capture
Database, mocap.cs.cmu.edu; terms: provenance/terms/CMU_mocap_terms.txt). Every take is checksummed in
cmu_takes.sha256 (scripts/fetch_cmu.sh fetches both lists).

The Wardens' takes (warden/mocap_clips.py) with both arms captured (nobody here carries a torch), plus:
  137_33 "Old Man Walk", 142_07 "Elderlyman"                     -> the elderly walk and slow walk (137_32 "Old Man
         Wait" was tried for the idle: the actor leans on something, bent double; the standing idle + the stoop reads better)
  114_05 "Sitting in chair"                                        -> Sit (Irene at the kitchen table)
  18_08  "conversation - explain with hand gestures"               -> Talk (standing in dialogue)
  91_10  "SlowWalk" (the porter's measured round), 91_22 "CasualQuickWalk" (a brisk walk)
Windows were picked from each take's pelvis height and speed per second (steady stretches only).
Per look (data/people gait): stoop_deg bends the upper back forward (the head is brought back to the horizon),
arm_swing scales the arms' motion about their mean, head_tilt is the mean head tilt.
"""

FPS60 = ("77", "139", "143")

NO_AIM = (0.0, 0.0, None)
BASE = {
    "Idle": dict(trial="77_02", kind="idle", t0=0.3, t1=8.0, loop_s=6.0),
    "Idle2": dict(trial="77_02", kind="idle", t0=7.5, t1=15.5, loop_s=6.0),
    "LookAround": dict(trial="77_04", kind="idle", t0=0.5, t1=14.5, loop_s=6.0),
    "Talk": dict(trial="18_08", kind="idle", t0=2.5, t1=16.0, loop_s=7.0),
    "WalkCareful": dict(trial="77_28", kind="cycle", t0=42.0, t1=48.0, strides=1),
    "Walk": dict(trial="35_01", kind="cycle", t0=0.6, t1=3.0, strides=1),
    "Jog": dict(trial="16_35", kind="cycle", t0=0.0, t1=1.45, strides=1),
    "Run": dict(trial="35_22", kind="cycle", t0=0.3, t1=1.4, strides=1),
    "WalkStop": dict(trial="16_33", kind="oneshot", t0=1.0, t1=2.37),
    "TurnL": dict(trial="76_10", kind="oneshot", t0=0.0, t1=1.6),
    "TurnR": dict(trial="76_10", kind="oneshot", t0=0.0, t1=1.6, mirror=True),
    "Turn180R": dict(trial="36_02", kind="oneshot", t0=2.6, t1=4.6),
    "Turn180L": dict(trial="36_02", kind="oneshot", t0=2.6, t1=4.6, mirror=True),
}
STYLE = {
    "normal": {},
    "heavy": {},
    "brisk": {"Walk": dict(trial="91_22", kind="cycle", t0=4.2, t1=6.9, strides=1)},
    "patrol": {"WalkCareful": dict(trial="91_10", kind="cycle", t0=4.0, t1=11.0, strides=1)},
    "elderly": {
        "WalkCareful": dict(trial="142_07", kind="cycle", t0=3.0, t1=12.0, strides=1),
        "Walk": dict(trial="137_33", kind="cycle", t0=3.0, t1=12.0, strides=1),
        "Jog": None, "Run": None,
    },
}
EXTRA = {
    "sit_table": ("Sit", dict(trial="114_05", kind="idle", t0=1.0, t1=12.5, loop_s=6.0)),
    "sit_chair": ("Sit", dict(trial="114_05", kind="idle", t0=1.0, t1=12.5, loop_s=6.0)),
}
# the takes these use, beyond the Wardens' (cmu_takes.sha256)
TAKES = ("137_33", "142_07", "114_05", "18_08", "91_10", "91_22")


def specs(gait: dict):
    """Clip specs for a look's gait: names Person_<clip>, both arms captured, no torch aim."""
    clips = dict(BASE)
    for k, v in STYLE.get(gait.get("style", "normal"), {}).items():
        if v is None:
            clips.pop(k, None)
        else:
            clips[k] = v
    for e in gait.get("extra_clips", []):
        if e in EXTRA:
            name, sp = EXTRA[e]
            clips[name] = sp
    out = []
    for name, sp in clips.items():
        s = dict(sp)
        s["name"] = "Person_" + name
        s["arm"] = ("mocap",)
        s["aim"] = NO_AIM
        s["head_tilt"] = gait.get("head_tilt", 4.0)
        acted_old = sp["trial"] in ("137_32", "137_33", "142_07")          # an actor already playing the age
        s["stoop"] = 0.0 if name == "Sit" else gait.get("stoop_deg", 0.0) * (0.4 if acted_old else 1.0)
        s["swing"] = 1.0 if name in ("Talk", "Sit", "LookAround") else gait.get("arm_swing", 1.0)
        out.append(s)
    return out

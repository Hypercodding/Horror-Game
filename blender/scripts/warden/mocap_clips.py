"""Which motion-capture takes become which Warden clips (CMU Graphics Lab Motion Capture Database, mocap.cs.cmu.edu).

Every take is listed in provenance (subject_trial, the window used). Frame rates: the database lists subjects 77,
139 and 143 at 120 Hz, but 139 duplicates 77 file for file and both fall at 60 Hz (free-flight of a run fits g only
at 60 Hz; their walk cadence is human only at 60 Hz), so they are read at 60; the others at 120.

kind: cycle (in place, loops, measured speed), idle (loops through the best-matching pair of poses), oneshot (keeps
its travel and turn as a root profile the game applies). arm: ("carry", hand-keyed clip whose torch carry to use,
share of the captured arm swing) or ("mocap",) when the subject holds a torch. aim: (beam pitch below the heading,
strength of the wrist re-aim, share of the head's yaw the beam follows). head_tilt: the take's mean head tilt (deg).
"""

FPS60 = ("77", "139", "143")

SPECS = [
    # standing
    dict(name="Warden_Idle", trial="77_02", kind="idle", t0=0.3, t1=8.0, loop_s=6.0,
         arm=("carry", "Warden_Idle", 0.0), aim=(14.0, 0.7, 0.3), head_tilt=6.0),
    dict(name="Warden_Idle2", trial="77_02", kind="idle", t0=7.5, t1=15.5, loop_s=6.0,
         arm=("carry", "Warden_Idle", 0.0), aim=(14.0, 0.7, 0.3), head_tilt=8.0),
    dict(name="Warden_LookAround", trial="77_04", kind="idle", t0=0.5, t1=14.5, loop_s=6.0,
         arm=("carry", "Warden_LookAround", 0.0), aim=(8.0, 0.85, 0.8), head_tilt=6.0),
    # walking and running (speeds measured on the Warden's own legs)
    dict(name="Warden_WalkCareful", trial="77_28", kind="cycle", t0=42.0, t1=48.0, strides=1,
         arm=("carry", "Warden_Walk", 0.25), aim=(14.0, 0.7, 0.3), head_tilt=8.0),
    dict(name="Warden_Walk", trial="35_01", kind="cycle", t0=0.6, t1=3.0, strides=1,
         arm=("carry", "Warden_Walk", 0.35), aim=(12.0, 0.7, None), head_tilt=5.0),
    dict(name="Warden_Jog", trial="16_35", kind="cycle", t0=0.0, t1=1.45, strides=1,
         arm=("carry", "Warden_Run", 0.4), aim=(16.0, 0.5, None), head_tilt=4.0, carry="run"),
    dict(name="Warden_Run", trial="35_22", kind="cycle", t0=0.3, t1=1.4, strides=1,
         arm=("carry", "Warden_Run", 0.5), aim=(18.0, 0.4, None), head_tilt=4.0, carry="run"),
    # crouched: standing takes lowered and leaning, the legs solved back onto the captured footfalls
    dict(name="Warden_Crouch", trial="77_28", kind="cycle", t0=30.0, t1=36.0, strides=1, crouch=(0.24, 18.0),
         arm=("carry", "Warden_Crouch", 0.2), aim=(18.0, 0.7, 0.3), head_tilt=4.0),
    dict(name="Warden_CrouchFast", trial="16_15", kind="cycle", t0=0.8, t1=3.9, strides=1, crouch=(0.2, 15.0),
         arm=("carry", "Warden_Crouch", 0.3), aim=(16.0, 0.7, None), head_tilt=4.0),
    dict(name="Warden_CrouchIdle", trial="77_02", kind="idle", t0=0.3, t1=8.0, loop_s=5.0, crouch=(0.24, 16.0),
         arm=("carry", "Warden_Crouch", 0.0), aim=(18.0, 0.7, 0.4), head_tilt=4.0),
    # one-shots: their travel and turn go to the game as a root profile (right, forward, yaw right)
    dict(name="Warden_WalkStop", trial="16_33", kind="oneshot", t0=1.0, t1=2.37,
         arm=("carry", "Warden_Walk", 0.2), aim=(12.0, 0.7, None), head_tilt=5.0),
    dict(name="Warden_TurnL", trial="76_10", kind="oneshot", t0=0.0, t1=1.6,
         arm=("carry", "Warden_Idle", 0.0), aim=(12.0, 0.7, 0.5), head_tilt=6.0),
    dict(name="Warden_TurnR", trial="76_10", kind="oneshot", t0=0.0, t1=1.6, mirror=True,
         arm=("carry", "Warden_Idle", 0.0), aim=(12.0, 0.7, 0.5), head_tilt=6.0),
    dict(name="Warden_Turn180R", trial="36_02", kind="oneshot", t0=2.6, t1=4.6,
         arm=("carry", "Warden_Idle", 0.0), aim=(12.0, 0.7, 0.5), head_tilt=6.0),
    dict(name="Warden_Turn180L", trial="36_02", kind="oneshot", t0=2.6, t1=4.6, mirror=True,
         arm=("carry", "Warden_Idle", 0.0), aim=(12.0, 0.7, 0.5), head_tilt=6.0),
]

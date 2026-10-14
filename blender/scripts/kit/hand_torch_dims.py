"""Dimensions of SM_HandTorch shared by its builder (hand_torch.py) and the first-person grip solver
(warden/fp_grip.py), so the fingers close on exactly the barrel the game shows.

Kit axes, before the kit's floor_origin: the torch lies along Y with the beam toward -Y; +Z is the top (the switch);
y = 0 is the centre of the grip (torch_socket.R's origin, the middle of the hand). After floor_origin the model's
origin is its lowest point, R_HEAD below the axis: that is the 0.034 the game's FirstPersonArms/TeammateView offset by.
"""

R_HEAD = 0.034          # bezel radius: must stay 0.034 (the game parents the model 0.034 below the grip axis)
R_BARREL = 0.0186       # painted barrel
R_KNURL = 0.0189        # knurled grip band (peaks)
Y_TAIL = 0.113          # tail cap end
Y_KNURL = (-0.040, 0.050)
Y_NECK = -0.062         # where the head starts to flare
Y_BEZEL = (-0.1135, -0.1295)
Y_LENS = -0.1275        # lens face (the game's light sits at the lens: 0.13 in front of the grip centre)

# radius profile (y, r) from the tail to the bezel lip, for collision tests (fp_grip) and the lathe (hand_torch)
PROFILE = [
    (0.1135, 0.0000), (0.1133, 0.0080), (0.1127, 0.0150), (0.1115, 0.0185), (0.1095, 0.0196),
    (0.0975, 0.0196), (0.0960, 0.0188), (0.0950, 0.0183), (0.0940, 0.0187), (0.0925, R_BARREL),
    (0.0530, R_BARREL), (0.0520, 0.0181), (0.0510, R_KNURL), (-0.0410, R_KNURL), (-0.0420, 0.0181),
    (-0.0430, R_BARREL), (-0.0600, R_BARREL), (-0.0640, 0.0192), (-0.0700, 0.0203), (-0.0850, 0.0245),
    (-0.1000, 0.0292), (-0.1100, 0.0322), (-0.1125, 0.0330), (-0.1135, 0.0338), (-0.1140, R_HEAD),
    (-0.1280, R_HEAD), (-0.1290, 0.0336), (-0.1297, 0.0326), (-0.1300, 0.0310), (-0.1293, 0.0298),
]


def radius_at(y):
    """Outer radius of the torch at kit y (0 outside the torch)."""
    pts = sorted(PROFILE, key=lambda p: p[0])
    if y < pts[0][0] or y > pts[-1][0]:
        return 0.0
    for (y0, r0), (y1, r1) in zip(pts, pts[1:]):
        if y0 <= y <= y1:
            return r0 + (r1 - r0) * (y - y0) / max(y1 - y0, 1e-9)
    return 0.0

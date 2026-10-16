"""CMU Graphics Lab Motion Capture Database (mocap.cs.cmu.edu) ASF/AMC reader and forward kinematics, numpy only.

Used by mocap_retarget.py (outside Blender, tools/.venv) and so by mocap.py (inside Blender). Own code; the format is
the Acclaim ASF/AMC one the database ships (one .asf skeleton per subject, one .amc per trial):

  * ASF: per bone a rest `direction` (world, unit), a `length`, an `axis` (Euler XYZ, degrees) giving the bone's local
    frame C, and its `dof` (rx/ry/rz); `:hierarchy` gives the parents. Units: lengths * (1/0.45) * 2.54/100 = metres.
  * AMC: per frame, per bone, the dof values in the listed order (degrees); `root` is TX TY TZ RX RY RZ.
  * FK: the global rotation of a bone is G = G_parent C M C^-1 (M = Rz Ry Rx of its dof); its end is the parent's end
    + length * G direction. At rest every G is the identity (the database's T-pose).

Coordinates are converted to Blender's: CMU is Y-up with the subject facing +Z and its left at +X; Blender's Warden is
Z-up facing -Y with the left at +X, so (x, y, z)_cmu -> (x, -z, y).
"""
from __future__ import annotations

import math
from pathlib import Path

import numpy as np

SCALE = (1.0 / 0.45) * 2.54 / 100.0
P = np.array([[1.0, 0.0, 0.0], [0.0, 0.0, -1.0], [0.0, 1.0, 0.0]])   # CMU -> Blender


def _rx(a):
    c, s = math.cos(a), math.sin(a)
    return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])


def _ry(a):
    c, s = math.cos(a), math.sin(a)
    return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])


def _rz(a):
    c, s = math.cos(a), math.sin(a)
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


def euler_xyz(x, y, z):
    """Acclaim 'XYZ' order: rotate about X first, then Y, then Z (fixed axes): Rz Ry Rx. Degrees."""
    return _rz(math.radians(z)) @ _ry(math.radians(y)) @ _rx(math.radians(x))


class Skeleton:
    def __init__(self, path: str | Path):
        self.bones: dict[str, dict] = {}
        self.parent: dict[str, str] = {}
        self.order: list[str] = []
        self.root_order = ["TX", "TY", "TZ", "RX", "RY", "RZ"]
        self.root_axis = (0.0, 0.0, 0.0)
        lines = Path(path).read_text(errors="ignore").splitlines()
        sec, cur = None, None
        for raw in lines:
            ln = raw.strip()
            if not ln or ln.startswith("#"):
                continue
            if ln.startswith(":"):
                sec = ln.split()[0]
                if sec == ":root":
                    pass
                continue
            tok = ln.split()
            if sec == ":root":
                if tok[0] == "order":
                    self.root_order = [t.upper() for t in tok[1:]]
                elif tok[0] == "orientation":
                    self.root_axis = tuple(float(v) for v in tok[1:4])
            elif sec == ":bonedata":
                if tok[0] == "begin":
                    cur = {"dof": [], "axis": (0.0, 0.0, 0.0), "direction": np.zeros(3), "length": 0.0}
                elif tok[0] == "end":
                    self.bones[cur["name"]] = cur
                elif tok[0] == "name":
                    cur["name"] = tok[1]
                elif tok[0] == "direction":
                    cur["direction"] = np.array([float(v) for v in tok[1:4]])
                elif tok[0] == "length":
                    cur["length"] = float(tok[1]) * SCALE
                elif tok[0] == "axis":
                    cur["axis"] = tuple(float(v) for v in tok[1:4])
                elif tok[0] == "dof":
                    cur["dof"] = [t.lower() for t in tok[1:]]
            elif sec == ":hierarchy":
                if tok[0] in ("begin", "end"):
                    continue
                for child in tok[1:]:
                    self.parent[child] = tok[0]
        # topological order from the root
        kids: dict[str, list[str]] = {}
        for c, p in self.parent.items():
            kids.setdefault(p, []).append(c)
        stack = ["root"]
        while stack:
            b = stack.pop(0)
            if b != "root":
                self.order.append(b)
            stack.extend(kids.get(b, []))
        for b in self.bones.values():
            b["C"] = euler_xyz(*b["axis"])
            b["Cinv"] = b["C"].T

    def rest_dir(self, bone: str) -> np.ndarray:
        """Rest direction in Blender space."""
        return P @ self.bones[bone]["direction"]


def read_amc(path: str | Path) -> list[dict[str, list[float]]]:
    frames: list[dict[str, list[float]]] = []
    cur = None
    for raw in Path(path).read_text(errors="ignore").splitlines():
        ln = raw.strip()
        if not ln or ln.startswith("#") or ln.startswith(":"):
            continue
        tok = ln.split()
        if len(tok) == 1 and tok[0].isdigit():
            cur = {}
            frames.append(cur)
            continue
        if cur is not None:
            cur[tok[0]] = [float(v) for v in tok[1:]]
    return frames


class Motion:
    """FK of a whole trial, in Blender space and metres.
    rot[bone]: (N,3,3) global rotation relative to the CMU rest (T-pose); pos[bone]: (N,3) end point of the bone;
    root_pos: (N,3); root_rot: (N,3,3). `fps` from the database listing (120 for most subjects, 60 for some)."""

    def __init__(self, skel: Skeleton, amc: str | Path, fps: float):
        self.skel, self.fps = skel, fps
        frames = read_amc(amc)
        n = len(frames)
        self.n = n
        self.root_pos = np.zeros((n, 3))
        self.root_rot = np.zeros((n, 3, 3))
        self.rot = {b: np.zeros((n, 3, 3)) for b in skel.order}
        self.pos = {b: np.zeros((n, 3)) for b in skel.order}
        rC = euler_xyz(*skel.root_axis)
        for i, fr in enumerate(frames):
            r = fr["root"]
            vals = dict(zip(skel.root_order, r))
            t = np.array([vals.get("TX", 0.0), vals.get("TY", 0.0), vals.get("TZ", 0.0)]) * SCALE
            M = euler_xyz(vals.get("RX", 0.0), vals.get("RY", 0.0), vals.get("RZ", 0.0))
            G = rC @ M @ rC.T
            self.root_pos[i] = P @ t
            self.root_rot[i] = P @ G @ P.T
            gl = {"root": G}
            end = {"root": t}
            for b in skel.order:
                bd = skel.bones[b]
                d = dict(zip(bd["dof"], fr.get(b, [])))
                M = euler_xyz(d.get("rx", 0.0), d.get("ry", 0.0), d.get("rz", 0.0))
                Gb = gl[skel.parent[b]] @ bd["C"] @ M @ bd["Cinv"]
                gl[b] = Gb
                end[b] = end[skel.parent[b]] + bd["length"] * (Gb @ bd["direction"])
                self.rot[b][i] = P @ Gb @ P.T
                self.pos[b][i] = P @ end[b]

    def start(self, bone: str) -> np.ndarray:
        """Start point of a bone (its parent's end; the root's position for the root's children)."""
        p = self.skel.parent[bone]
        return self.root_pos if p == "root" else self.pos[p]

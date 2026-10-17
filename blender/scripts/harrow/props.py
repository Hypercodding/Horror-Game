"""Harrow Court hero props (Tomorrow's Files P6, research/31 sections 3, 4 and 10): flat 2B's 1960s kitchen and the
fixtures the Echo's Laws read (the stopped kitchen clock, the darkroom safelight), the dumbwaiter hatch, the opal
ceiling light of the halls. Own work: modelled from real period dimensions with the golden helpers
(blender/scripts/kit/golden/gold.py), textures baked from procedural shading into one atlas per prop. No AI, no images.

Kit axes: +Z up, origin on the floor (or, for wall pieces, at the bottom centre of the back), centred in X, the BACK on
y = 0 and the FRONT toward -Y (Unity -Z after export). Wall pieces hang from their back plane.

    blender -b --factory-startup -P blender/scripts/harrow/props.py -- --out blender/harrow [--bake] [--only SM_HwCooker ...]
then per prop: scripts/asset_pipeline.sh blender/harrow/<name>.blend --class harrow_prop --no-unity
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "kit" / "golden"))
import gold as G  # noqa: E402

TEX = G.ROOT / "unity/Assets/Art/Environment/Harrow/Props"

# zones (shared by every prop; each prop's shader reads the ones it uses)
ENAMEL, STEEL, CHROME, BLACK, LAMINATE, ALU, WOOD, PAINT, RUBBER, DIAL, HANDS, RED, BRASS, OPAL, FILTER, BAKELITE, GLASS, DOOR, DOORIN, FABRIC, RUG, PHOTO, TICKING, BLANKET, LINEN = range(25)
# the 1970s living-room set (cared-for homes, not decay): teak, tweed, lamp shades, the television, the gas fire, books
(TEAK, TWEED, SHADE, CERAMIC, SCREEN, TILE, RADIANT, BOOKA, BOOKB, BOOKC, BOOKD, BOOKE, PAGES, LEAF, SOIL, IVORY, MIRROR,
 PRINT, GRILLE, MAGAZINE, SMOKED, CHROMEC, CREAM, GLOSSW, LINING, VELOUR) = range(25, 51)
BOOKS = (BOOKA, BOOKB, BOOKC, BOOKD, BOOKE)

# zone -> (colour, second colour, roughness, metallic, chip amount (paint off to the under colour), under colour)
LOOK = {
    ENAMEL: ("#D9CDAE", "#CBBE9C", 0.32, 0.0, 0.25, "#2B2622"),       # cream stove enamel / steel cabinets, chips go black
    STEEL: ("#8E8C86", "#A9A7A0", 0.38, 1.0, 0.0, "#55524C"),         # stainless, brushed, water marks
    CHROME: ("#C4C4C0", "#D6D6D2", 0.12, 1.0, 0.25, "#6B5A3A"),       # chrome worn through to the brass
    BLACK: ("#121110", "#1C1A18", 0.45, 0.0, 0.15, "#5A5650"),        # black enamel hob, plinth
    LAMINATE: ("#B9B39C", "#A9A28A", 0.4, 0.0, 0.0, "#B9B39C"),      # 1960s grey-cream formica (fine spatter below)
    ALU: ("#9A9890", "#B3B1A9", 0.35, 1.0, 0.0, "#9A9890"),
    WOOD: ("#4E3524", "#6A4A31", 0.55, 0.0, 0.0, "#4E3524"),          # beech / teak
    PAINT: ("#A9B39C", "#9DA790", 0.35, 0.0, 0.3, "#C9BFA4"),         # eau-de-nil gloss (the hatch), cream under
    RUBBER: ("#1A1816", "#24211E", 0.8, 0.0, 0.0, "#1A1816"),
    DIAL: ("#E9E2CF", "#DED5BE", 0.5, 0.0, 0.0, "#E9E2CF"),
    HANDS: ("#151414", "#151414", 0.5, 0.2, 0.0, "#151414"),
    RED: ("#8E1C17", "#A32A20", 0.5, 0.0, 0.0, "#8E1C17"),
    BRASS: ("#7A6234", "#9B7F48", 0.35, 1.0, 0.0, "#5F4B2A"),
    OPAL: ("#E7E1D3", "#DCD5C4", 0.25, 0.0, 0.0, "#E7E1D3"),
    FILTER: ("#4A0806", "#5C0B08", 0.2, 0.0, 0.0, "#4A0806"),
    BAKELITE: ("#2A1A12", "#3A2418", 0.3, 0.0, 0.1, "#5A3A28"),
    DOOR: ("#3E211B", "#4A2A22", 0.3, 0.0, 0.18, "#B8AC8E"),          # council front-door gloss, oxblood; cream undercoat in chips
    DOORIN: ("#E6E0D0", "#DED7C5", 0.28, 0.0, 0.0, "#E6E0D0"),        # flats' inside doors: clean warm-white gloss (kept)
    FABRIC: ("#A4532A", "#B05E30", 0.85, 0.0, 0.0, "#A4532A"),        # lined 1970s curtain: burnt orange, mustard flowers
    RUG: ("#93432A", "#A04C2E", 0.95, 0.0, 0.0, "#93432A"),            # wool rug: terracotta field, cream and navy borders
    PHOTO: ("#3A3632", "#8E8576", 0.35, 0.0, 0.0, "#3A3632"),         # a black-and-white photograph under glass
    TICKING: ("#B8AE96", "#A89E86", 0.9, 0.0, 0.0, "#B8AE96"),        # mattress ticking
    BLANKET: ("#4A3A30", "#5A4636", 0.95, 0.0, 0.0, "#4A3A30"),       # a brown wool blanket, a candlewick bedspread's worn twin
    LINEN: ("#CFC8B6", "#C2BAA6", 0.85, 0.0, 0.0, "#CFC8B6"),         # sheets and pillow, grey-white with age
    # the 1970s set (no chips: polished, dusted, looked after)
    TEAK: ("#8E5631", "#A7683C", 0.36, 0.0, 0.0, "#8E5631"),          # oiled teak / afrormosia veneer
    TWEED: ("#6E6A32", "#7C773A", 0.92, 0.0, 0.0, "#6E6A32"),         # olive-gold wool tweed, oatmeal and brown flecks
    SHADE: ("#DCC9A0", "#D2BD92", 0.9, 0.0, 0.0, "#DCC9A0"),          # oatmeal linen lampshade
    CERAMIC: ("#B0571F", "#C2672A", 0.14, 0.0, 0.0, "#B0571F"),       # burnt-orange drip glaze
    SCREEN: ("#232825", "#2A2F2C", 0.07, 0.0, 0.0, "#232825"),        # a switched-off CRT: dark grey-green glass
    TILE: ("#A3825A", "#B9976C", 0.2, 0.0, 0.0, "#A3825A"),           # mottled brown-beige glazed fireplace tiles
    RADIANT: ("#E4DACA", "#D8CDBB", 0.9, 0.0, 0.0, "#E4DACA"),        # gas-fire radiants (fireclay honeycomb)
    BOOKA: ("#7C2622", "#8A2E28", 0.7, 0.0, 0.0, "#7C2622"),          # cloth bindings: oxblood
    BOOKB: ("#25344E", "#2C3C58", 0.7, 0.0, 0.0, "#25344E"),          # navy
    BOOKC: ("#34503A", "#3C5A42", 0.7, 0.0, 0.0, "#34503A"),          # bottle green
    BOOKD: ("#C0963E", "#CCA24A", 0.6, 0.0, 0.0, "#C0963E"),          # mustard (paperbacks, the directory)
    BOOKE: ("#CBB78E", "#D6C49C", 0.6, 0.0, 0.0, "#CBB78E"),          # cream / tan dust jackets
    PAGES: ("#E2D8C0", "#D8CDB2", 0.8, 0.0, 0.0, "#E2D8C0"),
    LEAF: ("#2F4F22", "#3E6229", 0.28, 0.0, 0.0, "#2F4F22"),          # rubber-plant leaves, polished
    SOIL: ("#2E2219", "#3A2B1F", 0.95, 0.0, 0.0, "#2E2219"),
    IVORY: ("#E3D7B8", "#DCCFAE", 0.22, 0.0, 0.0, "#E3D7B8"),         # ivory telephone plastic
    MIRROR: ("#D4D4D0", "#DADAD6", 0.04, 1.0, 0.0, "#D4D4D0"),
    PRINT: ("#E8B060", "#F2DCA0", 0.5, 0.0, 0.0, "#E8B060"),          # a 1970s landscape print (painted in the shader)
    GRILLE: ("#3A2C22", "#46362A", 0.9, 0.0, 0.0, "#3A2C22"),         # speaker cloth, shade braid
    MAGAZINE: ("#D8D0C0", "#C8C0B0", 0.3, 0.0, 0.0, "#D8D0C0"),      # glossy covers
    SMOKED: ("#6E3A12", "#7E4618", 0.05, 0.0, 0.0, "#6E3A12"),        # amber smoked glass (ashtray, scent bottles)
    CHROMEC: ("#C8C8C4", "#D2D2CE", 0.08, 1.0, 0.0, "#C8C8C4"),       # clean chrome / bright trim
    CREAM: ("#E0D3B6", "#D8CBAE", 0.25, 0.0, 0.0, "#E0D3B6"),         # cream stove enamel (gas fire), clean
    GLOSSW: ("#EEEAE0", "#E8E3D8", 0.2, 0.0, 0.0, "#EEEAE0"),         # white gloss joinery
    LINING: ("#DCD2BA", "#D2C8AE", 0.9, 0.0, 0.0, "#DCD2BA"),         # curtain lining (cream cotton sateen)
    VELOUR: ("#B3862E", "#C0923A", 0.75, 0.0, 0.0, "#B3862E"),        # mustard dralon velour (padded headboard)
}
GLOW = {OPAL: ("#FFE6C2", 1.0), FILTER: ("#FF1A0A", 1.0), SHADE: ("#FFD49A", 0.9)}   # what lights up (emission map)
# kept homes: little grime in the recesses, none on the low parts (the old kit grime stays on the rest)
CLEAN = {DOORIN, FABRIC, RUG, TEAK, TWEED, SHADE, CERAMIC, SCREEN, TILE, RADIANT, *BOOKS, PAGES, LEAF, IVORY, MIRROR, PRINT,
         GRILLE, MAGAZINE, SMOKED, CHROMEC, CREAM, GLOSSW, LINING, VELOUR}


def shader_for(zones):
    def shader(S):
        srgb = G.srgb
        edge = S.edge(0.003)
        cav = S.cavity(0.02)
        n1 = S.noise(45.0, None, 8.0, 0.65, 0.2)
        n2 = S.noise(160.0, None, 5.0, 0.6)
        n3 = S.noise(600.0, None, 3.0, 0.5)
        big = S.noise(6.0, None, 3.0, 0.5)
        z = S.z
        col = (0.0, 0.0, 0.0)
        rough = 0.0
        metal = 0.0
        height = S.mul(n3, 0.05)
        emit = (0.0, 0.0, 0.0)
        first = True
        for k in zones:
            c0, c1, r, mt, chip_amt, under = LOOK[k]
            zm = S.zm(k)
            base = S.mix(srgb(c0), srgb(c1), S.ss(0.3, 0.7, big))
            r_k = S.add(r, S.mul(n2, 0.12))
            if k == STEEL:      # brushed grain, water marks, a dull film
                grain = S.noise(900.0, S.scale3(0.03, 1.0, 1.0), 2.0, 0.5)
                base = S.mix(base, srgb("#6F6D66"), S.mul(S.ss(0.55, 0.75, n1), 0.5))
                r_k = S.add(r_k, S.mul(grain, 0.15), S.mul(S.ss(0.5, 0.8, n1), 0.2))
            if k == LAMINATE:   # the spatter pattern formica had, and a cup ring or two
                spat = S.ss(0.62, 0.64, S.noise(900.0, None, 1.0, 0.3))
                base = S.mix(base, srgb("#6A6455"), S.mul(spat, 0.6))
            if k == WOOD:       # grain along X
                grain = S.noise(40.0, S.scale3(0.15, 6.0, 6.0), 6.0, 0.6, 1.5)
                base = S.mix(srgb(c0), srgb(c1), grain)
            if k == FABRIC:     # a 1970s print: big mustard flowers ringed in brown on burnt orange, a fine weave
                # a staggered repeat (0.25 m) of six-petal flowers: petal radius 0.28 + 0.09 cos(6 theta) of the cell
                v = S.mul(S.z, 4.0)
                u = S.add(S.mul(S.x, 4.0), S.mul(S.m("FLOOR", v), 0.5))
                dx, dz = S.m("SUBTRACT", S.m("FRACT", u), 0.5), S.m("SUBTRACT", S.m("FRACT", v), 0.5)
                rr = S.m("SQRT", S.add(S.mul(dx, dx), S.mul(dz, dz)))
                th = S.m("ARCTAN2", dz, dx)
                rp = S.add(0.28, S.mul(S.m("COSINE", S.mul(th, 6.0)), 0.09))
                d = S.m("SUBTRACT", rr, rp)
                petal = S.ss(0.012, -0.012, d)
                edge_l = S.mul(S.ss(-0.035, -0.015, d), S.ss(0.015, 0.0, d))
                heart = S.ss(0.085, 0.07, rr)
                base = S.mix(base, srgb("#C99A3E"), S.mul(petal, 0.92))
                base = S.mix(base, srgb("#6A3A1C"), S.mul(edge_l, 0.6))
                base = S.mix(base, srgb("#6A3A1C"), S.mul(heart, 0.9))
                weave = S.noise(1200.0, None, 2.0, 0.5)
                base = S.mix(base, srgb("#C07A48"), S.mul(weave, 0.1))
            if k == LINING:     # cotton sateen lining, a fine weave
                base = S.mix(base, srgb("#BFB49A"), S.mul(S.noise(900.0, None, 2.0, 0.5), 0.2))
            if k == RUG:        # field, two borders, a medallion; a soft pile, lightly walked
                ax, ay = S.m("ABSOLUTE", S.x), S.m("ABSOLUTE", S.y)
                edge_d = S.m("MINIMUM", S.m("SUBTRACT", 0.7, ax), S.m("SUBTRACT", 1.0, ay))
                band1 = S.mul(S.ss(0.05, 0.06, edge_d), S.ss(0.16, 0.15, edge_d))
                band2 = S.mul(S.ss(0.19, 0.2, edge_d), S.ss(0.25, 0.24, edge_d))
                medal = S.ss(0.36, 0.33, S.m("ADD", ax, S.mul(ay, 0.6)))
                medal_in = S.ss(0.22, 0.2, S.m("ADD", ax, S.mul(ay, 0.6)))
                base = S.mix(base, srgb("#CDB98E"), S.mul(band1, 0.9))
                base = S.mix(base, srgb("#34405E"), S.mul(band2, 0.85))
                base = S.mix(base, srgb("#34405E"), S.mul(medal, 0.8))
                base = S.mix(base, srgb("#C49237"), S.mul(medal_in, 0.9))
                pile = S.noise(300.0, None, 3.0, 0.6)
                base = S.mix(base, srgb("#5A2A1A"), S.mul(pile, 0.15))
                worn = S.mul(S.ss(0.55, 0.0, ax), S.ss(0.9, 0.1, ay), S.ss(0.25, 0.7, n1))
                base = S.mix(base, srgb("#A87A5E"), S.mul(worn, 0.15))
            if k == TEAK:       # straight grain along X, darker figure, an oiled sheen
                grain = S.noise(40.0, S.scale3(0.15, 6.0, 6.0), 6.0, 0.6, 1.5)
                base = S.mix(srgb(c0), srgb(c1), grain)
                figure = S.ss(0.56, 0.62, S.noise(22.0, S.scale3(0.08, 3.0, 3.0), 3.0, 0.5, 4.0))
                base = S.mix(base, srgb("#5E351B"), S.mul(figure, 0.4))
                r_k = S.add(r_k, S.mul(figure, 0.1))
            if k == TWEED:      # oatmeal and dark flecks in the weave
                f1 = S.ss(0.68, 0.74, S.noise(1400.0, None, 2.0, 0.5))
                f2 = S.ss(0.33, 0.27, S.noise(1100.0, S.scale3(1.0, 1.3, 0.8), 2.0, 0.5))
                base = S.mix(base, srgb("#C8A97C"), S.mul(f1, 0.55))
                base = S.mix(base, srgb("#3E2416"), S.mul(f2, 0.5))
            if k == VELOUR:     # pile sheen: lighter where the nap lies one way
                base = S.mix(base, srgb("#D8AE5A"), S.mul(S.ss(0.45, 0.75, S.noise(12.0, None, 3.0, 0.5)), 0.3))
            if k == SHADE:      # linen weave, slubs
                base = S.mix(base, srgb("#BBA67C"), S.mul(S.noise(700.0, S.scale3(1.0, 1.0, 0.3), 2.0, 0.5), 0.25))
            if k == CERAMIC:    # drip glaze: dark runs down from the shoulder, paler on the swell
                streak = S.noise(9.0, S.scale3(1.0, 1.0, 0.12), 3.0, 0.5)
                base = S.mix(base, srgb("#5E2810"), S.mul(S.ss(0.45, 0.68, streak), 0.75))
            if k == SCREEN:     # a faint grey-green phosphor bloom in the middle
                base = S.mix(base, srgb("#3A423D"), S.mul(S.ss(0.6, 0.2, S.add(S.m("ABSOLUTE", S.x), S.m("ABSOLUTE", S.m("SUBTRACT", S.z, 0.69)))), 0.6))
            if k == TILE:       # 6-inch tiles, grout lines on the front and the hearth
                gx = S.ss(0.05, 0.12, S.m("ABSOLUTE", S.m("SINE", S.mul(S.x, math.pi / 0.152))))
                gz = S.ss(0.05, 0.12, S.m("ABSOLUTE", S.m("SINE", S.mul(S.add(S.z, S.y), math.pi / 0.152))))
                tile = S.mul(gx, gz)
                base = S.mix(base, srgb("#6E4E30"), S.mul(S.ss(0.5, 0.75, S.noise(14.0, None, 3.0, 0.6)), 0.5))
                base = S.mix(srgb("#8C8272"), base, tile)
                r_k = S.add(S.mul(tile, 0.18), S.mul(S.inv(tile), 0.9))
            if k == RADIANT:    # the honeycomb of burner holes
                holes = S.ss(0.22, 0.12, S.voronoi(220.0, S.scale3(1.0, 0.0, 1.0)))
                base = S.mix(base, srgb("#8A7C6C"), S.mul(holes, 0.6))
            if k == PAGES:
                base = S.mix(base, srgb("#B8AC90"), S.mul(S.noise(400.0, S.scale3(1.0, 1.0, 60.0), 2.0, 0.5), 0.3))
            if k in BOOKS:      # cloth weave, a faded top edge
                base = S.mix(base, srgb("#1E1A16"), S.mul(S.noise(600.0, None, 2.0, 0.5), 0.15))
            if k == LEAF:
                base = S.mix(base, srgb("#5A7A34"), S.mul(S.ss(0.55, 0.8, S.noise(25.0)), 0.3))
            if k == PRINT:      # a sunset over hills (no one's painting): sky, sun, three ridges
                x, z = S.x, S.z
                h1 = S.add(0.215, S.mul(S.m("SINE", S.add(S.mul(x, 11.0), 0.5)), 0.022), S.mul(S.m("SINE", S.mul(x, 29.0)), 0.01))
                h2 = S.add(0.165, S.mul(S.m("SINE", S.add(S.mul(x, 7.0), 2.0)), 0.03))
                sky = S.mix(srgb("#D9773A"), srgb("#F2D79A"), S.ss(0.2, 0.37, z))
                dx, dz = S.m("SUBTRACT", x, 0.08), S.m("SUBTRACT", z, 0.275)
                sun = S.ss(0.0011, 0.0008, S.add(S.mul(dx, dx), S.mul(dz, dz)))
                base = S.mix(sky, srgb("#FBEFD0"), sun)
                base = S.mix(base, srgb("#7A5A3A"), S.ss(0.002, -0.002, S.m("SUBTRACT", z, h1)))
                base = S.mix(base, srgb("#4A3E26"), S.ss(0.002, -0.002, S.m("SUBTRACT", z, h2)))
                base = S.mix(base, srgb("#2E2A18"), S.ss(0.105, 0.1, z))
            if k == GRILLE:
                base = S.mix(base, srgb("#22180F"), S.mul(S.noise(900.0, None, 2.0, 0.5), 0.3))
            if k == MAGAZINE:   # printed covers: blocks of colour, a masthead band
                base = S.mix(base, S.voronoi(28.0, None, "F1", "Color"), 0.55)
            if k == MIRROR:     # a faint smear
                r_k = S.add(r_k, S.mul(S.ss(0.6, 0.8, S.noise(6.0)), 0.05))
            if k == PHOTO:      # a soft black-and-white figure group (no one you could name), silvered at the edges
                blobs = S.ss(0.45, 0.6, S.noise(9.0, None, 2.0, 0.4))
                base = S.mix(srgb("#C9C0AE"), srgb("#2A2622"), blobs)
                base = S.mix(base, srgb("#6E6A60"), S.mul(S.noise(30.0), 0.25))
            if k == TICKING:    # blue-grey ticking stripes along the mattress
                stripe = S.ss(0.3, 0.35, S.m("ABSOLUTE", S.m("SINE", S.mul(S.x, 180.0))))
                base = S.mix(base, srgb("#5E6470"), S.mul(stripe, 0.5))
            if k == BLANKET:    # the weave, and pilling
                base = S.mix(base, srgb("#2E241E"), S.mul(S.noise(500.0, None, 2.0, 0.6), 0.35))
            if chip_amt > 0:
                wear = S.add(S.mul(edge, 0.7), S.mul(S.ss(0.12, 0.0, z), 0.3))
                chip = S.mul(S.ss(0.66, 0.7, S.add(S.mul(n1, 0.85), S.mul(wear, chip_amt * 1.6))), 1.0)
                base = S.mix(base, srgb(under), chip)
                r_k = S.add(r_k, S.mul(chip, 0.3))
                height = S.add(height, S.mul(S.mul(chip, zm), -0.5))
            # grime in the recesses, more on the low parts (mop water, feet); kept homes only a little in the recesses
            if k in CLEAN:
                base = S.mix(base, srgb("#2E2A22"), S.mul(cav, 0.12))
            else:
                base = S.mix(base, srgb("#2E2A22"), S.mul(S.add(S.mul(cav, 0.55), S.mul(S.ss(0.15, 0.0, z), 0.25)), 0.8))
            col = base if first else S.mix(col, base, zm)
            rough = S.mul(zm, r_k) if first else S.add(rough, S.mul(zm, r_k))
            metal = S.mul(zm, mt) if first else S.add(metal, S.mul(zm, mt))
            if k in GLOW:
                hexc, s = GLOW[k]
                emit = S.mix(emit, srgb(hexc), S.mul(zm, s))
            first = False
        return S.finish(col, rough, metal, height, 0.0004, emit=emit)
    return shader


# ------------------------------------------------------------------ geometry helpers

def handle_d(m, x, z, w=0.1, vertical=False, depth=0.03, y0=-0.598):
    """A chrome D handle standing off a door face at y0 (y < 0 is out)."""
    m.cur = CHROME
    r = 0.005
    if vertical:
        pts = [(x, y0, z - w / 2), (x, y0 - depth, z - w / 2 + 0.01), (x, y0 - depth, z + w / 2 - 0.01), (x, y0, z + w / 2)]
    else:
        pts = [(x - w / 2, y0, z), (x - w / 2 + 0.01, y0 - depth, z), (x + w / 2 - 0.01, y0 - depth, z), (x + w / 2, y0, z)]
    m.tube(pts, r, seg=8)


def carcase(m, w, d, h, plinth=0.1, top=None):
    """A kitchen cabinet body: recessed black plinth, cream enamel box (front at y = -d)."""
    m.cur = BLACK
    m.box((-w / 2 + 0.01, -d + 0.06, 0.0), (w / 2 - 0.01, -0.02, plinth))
    m.cur = ENAMEL
    m.box((-w / 2, -d + 0.02, plinth), (w / 2, 0.0, h if top is None else top), bevel=0.004)


def door_panel(m, x0, x1, z0, z1, y, zone=ENAMEL, t=0.018):
    m.cur = zone
    m.box((x0 + 0.002, y - t, z0 + 0.002), (x1 - 0.002, y, z1 - 0.002), bevel=0.004, segments=2)


# ------------------------------------------------------------------ the props

def sink_unit():
    """1.0 m pressed-steel sink unit: two doors, a stainless one-bowl sink top with a ribbed drainer, pillar taps."""
    m = G.Mesh()
    W, D, H = 1.0, 0.6, 0.9
    carcase(m, W, D, H - 0.035)
    door_panel(m, -W / 2, 0.0, 0.11, H - 0.045, -D + 0.02)
    door_panel(m, 0.0, W / 2, 0.11, H - 0.045, -D + 0.02)
    handle_d(m, -0.05, 0.72, 0.09, vertical=True, depth=0.025)
    handle_d(m, 0.05, 0.72, 0.09, vertical=True, depth=0.025)
    # the sink top: a 3.5 cm pressed tray, the bowl on the left, drainer ribs on the right
    m.cur = STEEL
    t0, t1 = H - 0.035, H
    bx0, bx1, by0, by1 = -0.44, -0.02, -0.5, -0.12
    m.box((-W / 2 - 0.01, -D - 0.015, t0), (W / 2 + 0.01, 0.0, t1), skip=("+z",))
    # top surface around the bowl (four plates)
    m.box((-W / 2 - 0.01, -D - 0.015, t1 - 0.002), (bx0, 0.0, t1), skip=("-z",))
    m.box((bx1, -D - 0.015, t1 - 0.002), (W / 2 + 0.01, 0.0, t1), skip=("-z",))
    m.box((bx0, -D - 0.015, t1 - 0.002), (bx1, by0, t1), skip=("-z",))
    m.box((bx0, by1, t1 - 0.002), (bx1, 0.0, t1), skip=("-z",))
    # the bowl: open box hanging under the hole, a drain
    bd = 0.17
    m.face([(bx0, by0, t1), (bx0, by1, t1), (bx0, by1, t1 - bd), (bx0, by0, t1 - bd)], normal=(1, 0, 0))
    m.face([(bx1, by0, t1), (bx1, by0, t1 - bd), (bx1, by1, t1 - bd), (bx1, by1, t1)], normal=(-1, 0, 0))
    m.face([(bx0, by0, t1), (bx0, by0, t1 - bd), (bx1, by0, t1 - bd), (bx1, by0, t1)], normal=(0, 1, 0))
    m.face([(bx0, by1, t1), (bx1, by1, t1), (bx1, by1, t1 - bd), (bx0, by1, t1 - bd)], normal=(0, -1, 0))
    m.face([(bx0, by0, t1 - bd), (bx0, by1, t1 - bd), (bx1, by1, t1 - bd), (bx1, by0, t1 - bd)], normal=(0, 0, 1))
    m.cur = CHROME
    m.lathe([(0.0, t1 - bd + 0.001), (0.022, t1 - bd + 0.001), (0.024, t1 - bd + 0.003), (0.0, t1 - bd + 0.003)], seg=16,
            centre=((bx0 + bx1) / 2, (by0 + by1) / 2, 0))
    # drainer ribs
    m.cur = STEEL
    for k in range(9):
        x = 0.06 + k * 0.045
        m.box((x - 0.006, -0.5, t1), (x + 0.006, -0.12, t1 + 0.004), bevel=0.002)
    # upstand at the back
    m.box((-W / 2 - 0.01, -0.012, t1), (W / 2 + 0.01, 0.0, t1 + 0.06), bevel=0.003)
    # two pillar taps (cross heads), behind the bowl
    for x, hot in ((-0.31, True), (-0.15, False)):
        m.cur = CHROME
        m.lathe([(0.0, t1), (0.024, t1), (0.022, t1 + 0.012), (0.015, t1 + 0.02), (0.014, t1 + 0.09), (0.017, t1 + 0.1),
                 (0.017, t1 + 0.11), (0.006, t1 + 0.115), (0.0, t1 + 0.116)], seg=14, centre=(x, -0.07, 0))
        m.tube([(x, -0.07, t1 + 0.075), (x, -0.13, t1 + 0.07), (x, -0.15, t1 + 0.045)], 0.008, seg=10)
        for a in range(4):
            ang = math.radians(45 + 90 * a)
            m.tube([(x, -0.07, t1 + 0.116), (x + math.cos(ang) * 0.035, -0.07 + math.sin(ang) * 0.035, t1 + 0.118)], 0.005, seg=6)
        m.cur = RED if hot else DIAL
        m.lathe([(0.0, t1 + 0.118), (0.007, t1 + 0.118), (0.007, t1 + 0.124), (0.0, t1 + 0.125)], seg=10, centre=(x, -0.07, 0))
    return m, [ENAMEL, BLACK, STEEL, CHROME, RED, DIAL]


def base_unit():
    """0.5 m base unit: a drawer over a door, a formica worktop with an aluminium edge."""
    m = G.Mesh()
    W, D, H = 0.5, 0.6, 0.9
    carcase(m, W, D, H - 0.03)
    door_panel(m, -W / 2, W / 2, H - 0.2, H - 0.035, -D + 0.02)
    door_panel(m, -W / 2, W / 2, 0.11, H - 0.21, -D + 0.02)
    handle_d(m, 0.0, H - 0.115, 0.12, depth=0.025)
    handle_d(m, 0.17, 0.6, 0.09, vertical=True, depth=0.025)
    m.cur = LAMINATE
    m.box((-W / 2, -D - 0.02, H - 0.03), (W / 2, 0.0, H), skip=("-y",))
    m.cur = ALU
    m.box((-W / 2, -D - 0.024, H - 0.03), (W / 2, -D - 0.02, H), bevel=0.0015)
    return m, [ENAMEL, BLACK, CHROME, LAMINATE, ALU]


def wall_unit():
    """1.0 m wall cupboard, two doors (origin at its bottom, back on the wall)."""
    m = G.Mesh()
    W, D, H = 1.0, 0.32, 0.6
    m.cur = ENAMEL
    m.box((-W / 2, -D + 0.02, 0.0), (W / 2, 0.0, H), bevel=0.004)
    door_panel(m, -W / 2, 0.0, 0.004, H - 0.004, -D + 0.02)
    door_panel(m, 0.0, W / 2, 0.004, H - 0.004, -D + 0.02)
    handle_d(m, -0.05, 0.1, 0.09, vertical=True, depth=0.025, y0=-0.318)
    handle_d(m, 0.05, 0.1, 0.09, vertical=True, depth=0.025, y0=-0.318)
    return m, [ENAMEL, CHROME]


def cooker():
    """A 1960s free-standing gas cooker: cream enamel, black hob with four burners and pan supports, a splashback with
    the knobs, oven door with a window and a chrome bar, a grill drawer under the hob."""
    m = G.Mesh()
    W, D, H = 0.55, 0.6, 0.9
    carcase(m, W, D, H - 0.02)
    # oven door and grill drawer
    door_panel(m, -W / 2, W / 2, 0.12, 0.62, -D + 0.02)
    door_panel(m, -W / 2, W / 2, 0.64, 0.82, -D + 0.02)
    m.cur = GLASS
    m.box((-0.16, -D - 0.002, 0.3), (0.16, -D + 0.001, 0.5))
    m.cur = CHROME
    m.tube([(-0.22, -D + 0.002, 0.59), (-0.2, -D - 0.035, 0.59), (0.2, -D - 0.035, 0.59), (0.22, -D + 0.002, 0.59)], 0.007, seg=8)
    handle_d(m, 0.0, 0.79, 0.16, depth=0.022)
    # the hob
    m.cur = BLACK
    m.box((-W / 2, -D, H - 0.02), (W / 2, 0.0, H), bevel=0.004)
    for bx, by, r in ((-0.13, -0.42, 0.045), (0.13, -0.42, 0.04), (-0.13, -0.18, 0.04), (0.13, -0.18, 0.05)):
        m.cur = STEEL
        m.lathe([(0.0, H + 0.012), (r * 0.6, H + 0.012), (r * 0.62, H + 0.008), (r, H + 0.006), (r * 1.05, H), (r * 1.25, H)],
                seg=16, centre=(bx, by, 0))
        m.cur = BLACK
        m.lathe([(r * 0.35, H + 0.012), (r * 0.5, H + 0.016), (r * 0.5, H + 0.019), (0.0, H + 0.02)], seg=12, centre=(bx, by, 0))
        # cast pan support: four fingers on a ring
        pts = [(bx + 0.085 * math.cos(2 * math.pi * i / 24 * 0.995), by + 0.085 * math.sin(2 * math.pi * i / 24 * 0.995), H + 0.03)
               for i in range(25)]
        m.tube(pts, 0.005, seg=6)
        for a in range(4):
            ang = math.radians(45 + 90 * a)
            m.tube([(bx + 0.085 * math.cos(ang), by + 0.085 * math.sin(ang), H + 0.0),
                    (bx + 0.085 * math.cos(ang), by + 0.085 * math.sin(ang), H + 0.032),
                    (bx + 0.04 * math.cos(ang), by + 0.04 * math.sin(ang), H + 0.034)], 0.005, seg=6)
    # splashback with five knobs
    m.cur = ENAMEL
    m.box((-W / 2, -0.06, H), (W / 2, 0.0, H + 0.17), bevel=0.006, segments=2)
    for k in range(5):
        x = -0.2 + k * 0.1
        m.cur = BAKELITE
        fs = m.lathe([(0.0, 0.0), (0.019, 0.0), (0.02, 0.008), (0.017, 0.022), (0.0, 0.025)], seg=14)
        m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (x, -0.06, H + 0.09))
        m.cur = CHROME
        m.box((x - 0.002, -0.087, H + 0.075), (x + 0.002, -0.084, H + 0.105))
    return m, [ENAMEL, BLACK, STEEL, CHROME, BAKELITE]


def safelight():
    """Darkroom safelight: a black pressed-steel lamp house (26 x 21 x 10 cm) with a red filter in a slide-in frame, on a
    wall bracket, its flex hanging to a switch."""
    m = G.Mesh()
    m.cur = BLACK
    m.box((-0.03, -0.03, 1.0), (0.03, 0.0, 1.12), bevel=0.003)                   # (lifted 0.7 m below: hung at head height)                   # bracket plate
    m.box((-0.012, -0.11, 1.05), (0.012, -0.03, 1.065))                         # arm
    m.box((-0.13, -0.21, 0.94), (0.13, -0.11, 1.15), bevel=0.01, segments=2)     # lamp house
    for k in range(5):                                                         # vents on top
        x = -0.08 + k * 0.04
        m.box((x - 0.012, -0.19, 1.15), (x + 0.012, -0.13, 1.158), bevel=0.002)
    m.cur = ALU
    m.box((-0.115, -0.215, 0.955), (0.115, -0.209, 1.135), skip=("+y",))       # filter frame
    m.cur = FILTER
    m.box((-0.1, -0.218, 0.97), (0.1, -0.212, 1.12))                            # the red filter
    m.cur = RUBBER                                                              # the flex
    lift = list({v for f in m.bm.faces for v in f.verts})
    import bmesh
    bmesh.ops.translate(m.bm, verts=lift, vec=(0, 0, 0.7))
    m.tube([(0.1, -0.16, 1.64), (0.11, -0.16, 1.58), (0.12, -0.03, 1.4), (0.12, -0.01, 0.6), (0.12, -0.01, 0.35)], 0.004, seg=6)
    return m, [BLACK, ALU, FILTER, RUBBER]


def knife_block():
    """A beech knife block (slanted front), four riveted black handles and one empty slot."""
    m = G.Mesh()
    m.cur = WOOD
    prof = [(0.0, 0.0), (0.0, 0.2), (-0.06, 0.24), (-0.16, 0.24), (-0.16, 0.0)]      # (y, z): slanted top toward the front
    m.extrude([(p[0], p[1]) for p in prof], (-0.055, 0.0, 0.0), (0, 1, 0), (0, 0, 1), 0.0, 0.11)
    a = math.radians(-40)
    for k in range(5):
        x = -0.04 + k * 0.02
        if k == 2:      # the empty slot: a dark gash in the slanted top
            m.cur = BLACK
            fs = m.box((x - 0.0015, -0.05, -0.0005), (x + 0.0015, 0.05, 0.0005))
            m.move(fs, Matrix.Rotation(math.atan2(0.04, 0.06), 3, "X"), (0, -0.03, 0.22))
            continue
        m.cur = BAKELITE
        fs = m.box((-0.007, -0.011, 0.0), (0.007, 0.011, 0.11))
        m.move(fs, Matrix.Rotation(a, 3, "X"), (x, -0.03 - 0.02 * (k % 2), 0.215))
    return m, [WOOD, BAKELITE, BLACK]


def hatch_frame():
    """The dumbwaiter hatch in the kitchen wall: a painted timber lining and architrave round a 0.6 m square opening
    (the panel is SM_HwHatchPanel). Origin at the opening's bottom centre on the wall face."""
    m = G.Mesh()
    m.cur = PAINT
    O, A, T = 0.3, 0.06, 0.02
    m.box((-O - A, -T, -A), (-O, 0.0, 2 * O + A), bevel=0.004)
    m.box((O, -T, -A), (O + A, 0.0, 2 * O + A), bevel=0.004)
    m.box((-O, -T, 2 * O), (O, 0.0, 2 * O + A), bevel=0.004)
    m.box((-O - 0.02, -0.06, -A), (O + 0.02, 0.0, 0.0), bevel=0.004)            # the sill
    # the lining (into the wall) and the dark shaft behind
    m.box((-O, 0.0, 0.0), (-O + 0.012, 0.14, 2 * O))
    m.box((O - 0.012, 0.0, 0.0), (O, 0.14, 2 * O))
    m.cur = BLACK
    m.face([(-O, 0.14, 0.0), (O, 0.14, 0.0), (O, 0.14, 2 * O), (-O, 0.14, 2 * O)], normal=(0, -1, 0))
    m.cur = BRASS                                                               # the latch keep
    m.box((-0.02, -0.03, 2 * O + 0.005), (0.02, -0.01, 2 * O + 0.025))
    return m, [PAINT, BLACK, BRASS]


def hatch_panel():
    """The hatch's sliding panel (rises in its grooves): a painted plywood panel with a brass finger pull and latch."""
    m = G.Mesh()
    m.cur = PAINT
    m.box((-0.296, 0.004, 0.0), (0.296, 0.022, 0.6), bevel=0.003)
    m.cur = BRASS
    m.box((-0.05, -0.004, 0.05), (0.05, 0.004, 0.08), bevel=0.003)
    m.box((-0.012, -0.012, 0.56), (0.012, 0.004, 0.6), bevel=0.002)
    return m, [PAINT, BRASS]


def kitchen_clock():
    """A 1960s electric kitchen clock, 28 cm: cream plastic case, baton dial, black hands stopped at 11:20, a red
    second hand at 47 s, a domed glass."""
    m = G.Mesh()
    R = 0.14
    m.cur = ENAMEL
    fs = m.lathe([(0.0, 0.0), (R - 0.01, 0.0), (R, 0.006), (R + 0.004, 0.025), (R, 0.045), (R - 0.012, 0.05), (R - 0.014, 0.044)], seg=40)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0, 0, 0))
    m.cur = DIAL
    fs = m.lathe([(0.0, 0.04), (R - 0.014, 0.04)], seg=40)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0, 0, 0))
    m.cur = HANDS
    for k in range(12):                                         # batons; double at 12
        a = math.radians(90 - 30 * k)
        L = 0.022 if k % 3 == 0 else 0.013
        for off in ((-0.004, 0.004) if k == 0 else (0.0,)):
            cx, cz = math.cos(a) * (R - 0.03 - L / 2) + off, math.sin(a) * (R - 0.03 - L / 2)
            fs = m.box((-0.0022, -0.0005, -L / 2), (0.0022, 0.0, L / 2))
            m.move(fs, Matrix.Rotation(math.radians(30 * k), 3, "Y"), (cx, -0.0405, cz))

    def hand(angle_deg, length, width, y, zone):
        m.cur = zone
        fs = m.box((-width / 2, -0.0008, -0.015), (width / 2, 0.0, length))
        m.move(fs, Matrix.Rotation(math.radians(angle_deg), 3, "Y"), (0, y, 0))
    hand(30 * 11 + 20 * 0.5, 0.07, 0.007, -0.042, HANDS)          # 11:20
    hand(20 * 6, 0.1, 0.005, -0.0435, HANDS)
    hand(47 * 6, 0.105, 0.0015, -0.045, RED)
    m.cur = RED
    fs = m.lathe([(0.0, 0.0), (0.004, 0.0), (0.004, 0.004), (0.0, 0.005)], seg=10)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0, -0.0455, 0))
    m.slot, m.cur = 1, GLASS
    fs = m.lathe([(0.0, 0.058), (0.06, 0.056), (0.1, 0.052), (R - 0.012, 0.047)], seg=40)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0, 0, 0))
    m.slot = 0
    return m, [ENAMEL, DIAL, HANDS, RED]


def ceiling_light():
    """The halls' opal flush light (1960s): a pressed-steel ceiling plate and gallery, an opal glass bowl held by three
    screws. Origin under the bowl; the plate is 0.196 m above it (on the ceiling)."""
    m = G.Mesh()
    m.cur = ENAMEL
    m.lathe([(0.0, 0.0), (0.12, 0.0), (0.125, -0.006), (0.118, -0.012), (0.1, -0.03), (0.098, -0.04), (0.0, -0.04)], seg=32)
    m.cur = BRASS
    for k in range(3):
        a = 2 * math.pi * k / 3
        m.lathe([(0.0, -0.045), (0.006, -0.045), (0.006, -0.03), (0.0, -0.03)], seg=8, centre=(0.098 * math.cos(a), 0.098 * math.sin(a), 0))
    m.cur = OPAL
    m.lathe([(0.093, -0.035), (0.096, -0.06), (0.094, -0.1), (0.085, -0.14), (0.068, -0.17), (0.042, -0.19), (0.0, -0.196)], seg=32)
    import bmesh
    bmesh.ops.translate(m.bm, verts=list(m.bm.verts), vec=(0, 0, 0.196))     # origin under the bowl (pivot on the floor rule)
    return m, [ENAMEL, BRASS, OPAL]


def kitchen_table():
    """A 1960s kitchen table, 0.9 x 0.75 m: a formica top in an aluminium edge band on a chrome tube frame, rubber feet.
    Free-standing: centred on the origin."""
    m = G.Mesh()
    W, D, H = 0.9, 0.75, 0.74
    m.cur = LAMINATE
    m.box((-W / 2, -D / 2, H - 0.028), (W / 2, D / 2, H), skip=("-x", "+x", "-y", "+y"))
    m.box((-W / 2 + 0.002, -D / 2 + 0.002, H - 0.028), (W / 2 - 0.002, D / 2 - 0.002, H - 0.001), skip=("+z",))
    m.cur = ALU
    for lo, hi in (((-W / 2 - 0.003, -D / 2 - 0.003), (W / 2 + 0.003, -D / 2)), ((-W / 2 - 0.003, D / 2), (W / 2 + 0.003, D / 2 + 0.003)),
                   ((-W / 2 - 0.003, -D / 2), (-W / 2, D / 2)), ((W / 2, -D / 2), (W / 2 + 0.003, D / 2))):
        m.box((lo[0], lo[1], H - 0.03), (hi[0], hi[1], H + 0.001))
    m.cur = ENAMEL                                                      # the apron under the top
    m.box((-W / 2 + 0.05, -D / 2 + 0.05, H - 0.1), (W / 2 - 0.05, D / 2 - 0.05, H - 0.028), skip=("+z", "-z"))
    m.cur = CHROME
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (W / 2 - 0.06), sy * (D / 2 - 0.06)
            m.tube([(x * 1.03, y * 1.03, 0.012), (x, y, H - 0.03)], 0.0125, seg=12)
            m.cur = RUBBER
            m.lathe([(0.0, 0.0), (0.014, 0.0), (0.014, 0.014), (0.0, 0.014)], seg=10, centre=(x * 1.03, y * 1.03, 0))
            m.cur = CHROME
    m.tube([(-W / 2 + 0.06, -D / 2 + 0.07, 0.16), (W / 2 - 0.06, -D / 2 + 0.07, 0.16)], 0.008, seg=8)    # foot rail
    m.tube([(-W / 2 + 0.06, D / 2 - 0.07, 0.16), (W / 2 - 0.06, D / 2 - 0.07, 0.16)], 0.008, seg=8)
    return m, [LAMINATE, ALU, ENAMEL, CHROME, RUBBER]


def flat_door(front=True):
    """A flat's door leaf, same axes as the kit's SM_DoorLeaf (hinge on the origin, the leaf toward +X, 0.974 x 2.17 m,
    45 mm, both faces at y = +/-0.0225) so DoorView hangs it unchanged. Flush ply faces with a planted bead making two
    panels. The front door: brass letter plate at 1.0 m, a peephole at 1.5 m, a Yale night latch above a brass knob, on
    both faces (inside: the latch's case). Inside doors: a brass knob only."""
    m = G.Mesh()
    X0, X1, Z0, Z1, T = 0.003, 0.977, 0.006, 2.176, 0.0225
    zone = DOOR if front else DOORIN
    m.cur = zone
    m.box((X0, -T, Z0), (X1, T, Z1), bevel=0.003)
    for s in (-1, 1):
        for (a, b) in ((0.12, 0.85), (0.98, 2.04)):            # two planted-bead panels
            x0, x1 = 0.12, 0.857
            for lo, hi in (((x0, a), (x1, a + 0.018)), ((x0, b - 0.018), (x1, b)), ((x0, a), (x0 + 0.018, b)), ((x1 - 0.018, a), (x1, b))):
                y0, y1 = (T, T + 0.007) if s > 0 else (-T - 0.007, -T)
                m.box((lo[0], y0, lo[1]), (hi[0], y1, hi[1]), bevel=0.002)
        y = T if s > 0 else -T
        m.cur = BRASS
        # knob on a rose (60 mm backset from the latch edge)
        kx = X1 - 0.065
        fs = m.lathe([(0.0, 0.0), (0.028, 0.0), (0.029, 0.004), (0.012, 0.008), (0.009, 0.03), (0.024, 0.045), (0.026, 0.06), (0.018, 0.07), (0.0, 0.072)], seg=16)
        m.move(fs, Matrix.Rotation(math.radians(-90 if s > 0 else 90), 3, "X"), (kx, y, 0.98))
        if front:
            # letter plate with its flap
            m.box((0.37, y if s > 0 else y - 0.006, 1.02), (0.63, y + 0.006 if s > 0 else y, 1.075), bevel=0.002)
            m.cur = BLACK
            m.box((0.39, y + (0.0062 if s > 0 else -0.0068), 1.035), (0.61, y + (0.0068 if s > 0 else -0.0062), 1.06))
            m.cur = BRASS
            # peephole: a brass ring with a dark lens
            fs = m.lathe([(0.0, 0.0), (0.011, 0.0), (0.011, 0.004), (0.006, 0.006), (0.0, 0.006)], seg=12)
            m.move(fs, Matrix.Rotation(math.radians(-90 if s > 0 else 90), 3, "X"), (0.49, y, 1.52))
            m.cur = BLACK
            fs = m.lathe([(0.0, 0.0061), (0.0055, 0.0061)], seg=12)
            m.move(fs, Matrix.Rotation(math.radians(-90 if s > 0 else 90), 3, "X"), (0.49, y, 1.52))
            # Yale night latch: the cylinder outside, the case inside
            m.cur = BRASS
            if s < 0:
                fs = m.lathe([(0.0, 0.0), (0.017, 0.0), (0.016, 0.01), (0.0, 0.012)], seg=14)
                m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (kx, y, 1.32))
            else:
                m.box((kx - 0.045, y, 1.27), (kx + 0.03, y + 0.028, 1.37), bevel=0.003)
        m.cur = zone
    return m, [zone, BRASS, BLACK]


def curtain():
    """One floor-length lined curtain panel (burnt-orange 1970s print, cream lining), 0.75 m gathered on a rail: pleated folds deepest at the top, hanging slack at
    the hem. Back toward the wall (y = 0), origin at the hem."""
    import bmesh
    m = G.Mesh()
    m.cur = FABRIC
    nx, nz, W, H = 48, 18, 0.75, 2.38
    rows = []
    for j in range(nz + 1):
        t = j / nz
        z = 0.02 + H * t
        amp = 0.035 + 0.02 * t
        rows.append([(W * i / nx - W / 2, -0.06 - amp * (0.5 + 0.5 * math.sin(2 * math.pi * 7 * i / nx + 0.3 * math.sin(3 * t))), z) for i in range(nx + 1)])
    # front and back sheets (both seen: from the room, and the cream lining through the glass)
    m.quad_strip(rows)
    m.cur = LINING
    back = [[(x, y + 0.004, z) for (x, y, z) in r] for r in rows]
    fs = m.quad_strip(back)
    for f in fs:
        f.normal_flip()
    # the rail and its end finials
    m.cur = BRASS
    m.tube([(-W / 2 - 0.06, -0.07, H + 0.06), (W / 2 + 0.06, -0.07, H + 0.06)], 0.009, seg=10)
    return m, [FABRIC, LINING, BRASS]


def rug():
    """A wool rug, 1.4 x 2.0 m (terracotta field, cream and navy borders, a mustard medallion), 8 mm pile, a fringe at the short ends. Centred on the origin."""
    m = G.Mesh()
    m.cur = RUG
    m.box((-0.7, -1.0, 0.0), (0.7, 1.0, 0.008), bevel=0.003)
    m.cur = DIAL
    for sy in (-1, 1):
        for i in range(28):
            x = -0.68 + i * 0.05
            m.box((x - 0.006, sy * 1.0 - (0.04 if sy < 0 else 0), 0.0), (x + 0.006, sy * 1.0 + (0.04 if sy > 0 else 0), 0.003))
    return m, [RUG, DIAL]


def photo_frame():
    """A framed black-and-white photograph for a wall, 0.3 x 0.4 m: a dark stained moulding, a cream mount, glass.
    Back on the wall (y = 0), origin at the bottom."""
    m = G.Mesh()
    m.cur = WOOD
    w, h, f = 0.3, 0.4, 0.025
    for lo, hi in (((-w / 2, -0.02, 0.0), (w / 2, 0.0, f)), ((-w / 2, -0.02, h - f), (w / 2, 0.0, h)),
                   ((-w / 2, -0.02, 0.0), (-w / 2 + f, 0.0, h)), ((w / 2 - f, -0.02, 0.0), (w / 2, 0.0, h))):
        m.box(lo, hi, bevel=0.003)
    m.cur = DIAL
    m.box((-w / 2 + f, -0.012, f), (w / 2 - f, -0.006, h - f))
    m.cur = PHOTO
    m.box((-0.07, -0.0125, 0.1), (0.07, -0.012, 0.3))
    m.slot, m.cur = 1, GLASS
    m.face([(-w / 2 + f, -0.016, f), (w / 2 - f, -0.016, f), (w / 2 - f, -0.016, h - f), (-w / 2 + f, -0.016, h - f)], normal=(0, -1, 0))
    m.slot = 0
    return m, [WOOD, DIAL, PHOTO]


def wardrobe():
    """A 1960s teak-veneer wardrobe, 1.2 x 0.6 x 1.95 m on short splayed legs: two doors, brass pulls, a drawer below,
    a plinth moulding. Back on y = 0, front toward -Y."""
    m = G.Mesh()
    W, D, H, L = 1.2, 0.58, 1.95, 0.12
    m.cur = WOOD
    m.box((-W / 2, -D, L), (W / 2, 0.0, H), bevel=0.006, segments=2)
    for x0, x1 in ((-W / 2 + 0.01, -0.003), (0.003, W / 2 - 0.01)):
        m.box((x0, -D - 0.018, L + 0.27), (x1, -D, H - 0.03), bevel=0.003)
    m.box((-W / 2 + 0.01, -D - 0.018, L + 0.02), (W / 2 - 0.01, -D, L + 0.25), bevel=0.003)
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (W / 2 - 0.06), -D / 2 + sy * (D / 2 - 0.06)
            m.tube([(x, y, L), (x + sx * 0.02, y + sy * 0.015, 0.0)], 0.014, seg=8)
    m.cur = BRASS
    for x in (-0.04, 0.04):
        m.box((x - 0.006, -D - 0.032, L + 1.0), (x + 0.006, -D - 0.018, L + 1.16), bevel=0.002)
    m.box((-0.07, -D - 0.03, L + 0.13), (0.07, -D - 0.018, L + 0.145), bevel=0.002)
    return m, [WOOD, BRASS]


def chest():
    """A 1960s teak chest of four drawers, 0.8 x 0.45 x 0.88 m, brass ring pulls. Back on y = 0."""
    m = G.Mesh()
    W, D, H, L = 0.8, 0.45, 0.88, 0.08
    m.cur = WOOD
    m.box((-W / 2, -D, L), (W / 2, 0.0, H), bevel=0.005, segments=2)
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (W / 2 - 0.05), -D / 2 + sy * (D / 2 - 0.05)
            m.tube([(x, y, L), (x + sx * 0.015, y + sy * 0.01, 0.0)], 0.012, seg=8)
    hh = (H - L - 0.04) / 4
    for k in range(4):
        z0 = L + 0.02 + k * hh
        m.box((-W / 2 + 0.015, -D - 0.016, z0 + 0.004), (W / 2 - 0.015, -D, z0 + hh - 0.004), bevel=0.003)
        m.cur = BRASS
        for x in (-0.2, 0.2):
            m.tube([(x - 0.03, -D - 0.02, z0 + hh / 2), (x, -D - 0.028, z0 + hh / 2 - 0.012), (x + 0.03, -D - 0.02, z0 + hh / 2)], 0.004, seg=6)
        m.cur = WOOD
    return m, [WOOD, BRASS]


def bedding():
    """What lies on a single iron bed: a ticking mattress (0.9 x 1.9 m), a sheet, a brown wool blanket folded back,
    a pillow with a dent. Centred, origin under the mattress."""
    m = G.Mesh()
    m.cur = TICKING
    m.box((-0.44, -0.95, 0.0), (0.44, 0.95, 0.15), bevel=0.04, segments=3)
    m.cur = LINEN
    m.box((-0.46, -0.85, 0.12), (0.46, 0.6, 0.165), bevel=0.02, segments=2)
    # the blanket, with a soft fold back near the pillow
    m.cur = BLANKET
    rows = []
    for j in range(13):
        t = j / 12
        y = -0.97 + t * 1.45
        sag = 0.006 * math.sin(t * 9.0)
        # draped: flat over the top, falling over the mattress' sides
        rows.append([(-0.5 + 1.0 * i / 10, y, (0.19 if 1 <= i <= 9 else 0.1) + sag + 0.004 * math.sin(i * 1.3 + j)) for i in range(11)])
    m.quad_strip(rows)
    m.box((-0.47, 0.44, 0.17), (0.47, 0.6, 0.215), bevel=0.02, segments=2)   # the turned-down band
    m.cur = LINEN
    m.box((-0.33, 0.66, 0.15), (0.33, 0.93, 0.27), bevel=0.05, segments=3)  # pillow
    return m, [TICKING, LINEN, BLANKET]


def mailboxes():
    """The lobby's wall of letterboxes, 2.4 x 0.3 x 1.6 m: a stained timber case of 4 x 6 brass-fronted boxes, each with
    a slot, a lock and a card holder. Back on y = 0."""
    m = G.Mesh()
    W, D, H, Z0 = 2.4, 0.3, 1.6, 0.3
    m.cur = WOOD
    m.box((-W / 2, -D, Z0), (W / 2, 0.0, Z0 + H), bevel=0.006)
    m.box((-W / 2 + 0.03, -D + 0.03, 0.0), (W / 2 - 0.03, -0.02, Z0))       # plinth
    cols, rows = 6, 4
    cw, rh = (W - 0.08) / cols, (H - 0.08) / rows
    for i in range(cols):
        for j in range(rows):
            x0 = -W / 2 + 0.04 + i * cw + 0.008
            z0 = Z0 + 0.04 + j * rh + 0.008
            x1, z1 = x0 + cw - 0.016, z0 + rh - 0.016
            m.cur = BRASS
            m.box((x0, -D - 0.006, z0), (x1, -D, z1), bevel=0.002)
            m.cur = BLACK
            m.box((x0 + 0.04, -D - 0.0065, z1 - 0.07), (x1 - 0.04, -D - 0.0055, z1 - 0.05))     # the slot
            m.cur = DIAL
            m.box((x0 + 0.05, -D - 0.008, z0 + 0.06), (x1 - 0.05, -D - 0.006, z0 + 0.1))       # name card
            m.cur = BRASS
            m.box((x1 - 0.035, -D - 0.014, z0 + 0.03), (x1 - 0.02, -D - 0.006, z0 + 0.045))    # lock
    return m, [WOOD, BRASS, BLACK, DIAL]


def basin():
    """A pedestal wash basin in white vitreous china (0.55 x 0.42 m, rim at 0.82 m), two brass-and-chrome pillar taps,
    crazed and stained under the taps. Back on y = 0."""
    m = G.Mesh()
    m.cur = ENAMEL
    m.lathe([(0.11, 0.0), (0.12, 0.01), (0.1, 0.05), (0.085, 0.4), (0.09, 0.62), (0.12, 0.66)], seg=20, centre=(0, -0.2, 0))
    m.box((-0.275, -0.42, 0.68), (0.275, 0.0, 0.82), bevel=0.03, segments=3, skip=("+z",))
    # the bowl's rim and a shallow sunk bowl
    m.box((-0.275, -0.42, 0.8), (0.275, 0.0, 0.82), bevel=0.01, skip=("-z",))
    m.cur = STEEL
    m.lathe([(0.0, 0.822), (0.17, 0.822)], seg=24, centre=(0, -0.22, 0))
    for x in (-0.12, 0.12):
        m.cur = CHROME
        m.lathe([(0.0, 0.82), (0.022, 0.82), (0.016, 0.84), (0.014, 0.9), (0.02, 0.92), (0.0, 0.93)], seg=12, centre=(x, -0.05, 0))
        m.tube([(x, -0.05, 0.89), (x, -0.11, 0.885), (x, -0.12, 0.865)], 0.007, seg=8)
    return m, [ENAMEL, STEEL, CHROME]


# ------------------------------------------------------------------ the 1970s living-room set (Today: homes people keep)

def rrect(hx, hy, rc, n=2, side=2):
    """A rounded rectangle (half sizes hx, hy, corner radius rc) as a CCW ring of (x, y): n segments per corner, `side`
    extra points along each straight side (so every ring of a shape has the same count)."""
    rc = max(0.002, min(rc, hx - 0.001, hy - 0.001))
    cs = [(hx - rc, hy - rc, 0.0), (-(hx - rc), hy - rc, 90.0), (-(hx - rc), -(hy - rc), 180.0), (hx - rc, -(hy - rc), 270.0)]
    pts = []
    for i, (cx, cy, a0) in enumerate(cs):
        for k in range(n + 1):
            a = math.radians(a0 + 90.0 * k / n)
            pts.append((cx + rc * math.cos(a), cy + rc * math.sin(a)))
        nx, ny, na = cs[(i + 1) % 4]
        e, b = pts[-1], (nx + rc * math.cos(math.radians(na)), ny + rc * math.sin(math.radians(na)))
        for j in range(1, side + 1):
            t = j / (side + 1)
            pts.append((e[0] + (b[0] - e[0]) * t, e[1] + (b[1] - e[1]) * t))
    return pts


def cushion(m, w, d, t, rc, er, bulge=None, side_bulge=0.0, n=2, side=2):
    """A soft block centred on the origin (w along X, d along Y, t thick along Z): rounded corners rc, edges rolled over
    er, the top swelling by `bulge` (None: a flat slab, a table top) and the sides by side_bulge. Returns its faces."""
    hx, hy = w / 2, d / 2

    def ring(f, e, z):
        return [(x * f, y * f, z) for (x, y) in rrect(hx - e, hy - e, rc - e, n, side)]
    rings = [ring(1, er, -t / 2)]
    for a in (45, 90):
        r = math.radians(a)
        rings.append(ring(1, er * (1 - math.sin(r)), -t / 2 + er * (1 - math.cos(r))))
    if side_bulge:
        rings.append(ring(1, -side_bulge, 0.0))
    for a in (90, 45, 0):
        r = math.radians(a)
        rings.append(ring(1, er * (1 - math.sin(r)), t / 2 - er * (1 - math.cos(r))))
    if bulge:
        for f, b in ((0.8, 0.45), (0.5, 0.82), (0.18, 1.0)):
            rings.append(ring(f, er, t / 2 + bulge * b))
    return m.quad_strip(rings, closed=True, cap0=True, cap1=True)


def mark(m):
    """How many faces the mesh has now (see since)."""
    return len(m.bm.faces)


def since(m, n0):
    """The faces made after mark(m) returned n0 (new faces are appended, nothing is deleted while building)."""
    m.bm.faces.ensure_lookup_table()
    return [m.bm.faces[i] for i in range(n0, len(m.bm.faces))]


def leg(m, top, length, r_top, r_bot, splay_x=0.0, splay_y=0.0, seg=8, ferrule=None):
    """A tapered round leg hanging from `top`, its foot kicked out by splay_x / splay_y degrees (toward +X / +Y); an
    optional brass ferrule (zone) on the foot."""
    fs = m.lathe([(r_bot, -length), (r_top, 0.0)], seg=seg, cap0=True)
    if ferrule is not None:
        keep = m.cur
        m.cur = ferrule
        fs += m.lathe([(r_bot * 1.08, -length), (r_bot * 1.12, -length + 0.03)], seg=seg, cap0=True)
        m.cur = keep
    rot = Matrix.Rotation(math.radians(splay_y), 3, "X") @ Matrix.Rotation(math.radians(-splay_x), 3, "Y")
    m.move(fs, rot, top)
    return fs


def splayed_legs(m, xs, ys, top_z, r_top, r_bot, splay=7.0, seg=8, ferrule=BRASS):
    """Four legs under a carcase at (+/-xs, ys[0] front / ys[1] back), each kicked out from the centre."""
    yc = (ys[0] + ys[1]) / 2
    for sx in (-1, 1):
        for y in ys:
            sy = 1 if y > yc else -1
            L = top_z / (math.cos(math.radians(splay)) ** 2)
            leg(m, (sx * xs, y, top_z), L, r_top, r_bot, sx * splay, sy * splay * 0.8, seg, ferrule)


def sofa_like(seats, W):
    """A 1970s three-piece-suite piece, W wide x 0.86 deep: a rust tweed body on short tapered teak legs with brass
    ferrules, square arms capped in teak, loose bun-cushioned seats and leaning back cushions (one per seat), the
    seams read from the crevices. Back on y = 0."""
    m = G.Mesh()
    D, L, AW = 0.86, 0.13, 0.16
    SW = W - 2 * AW
    m.cur = TWEED
    m.box((-SW / 2 - 0.01, -D + 0.03, L), (SW / 2 + 0.01, -0.1, 0.31), bevel=0.02, segments=2, skip=("-z",))     # seat deck
    m.box((-SW / 2 - 0.01, -0.21, L), (SW / 2 + 0.01, 0.0, 0.66), bevel=0.035, segments=3, skip=("-z",))     # back
    for s in (-1, 1):
        x0, x1 = sorted((s * W / 2, s * (W / 2 - AW)))
        m.box((x0, -D, L), (x1, 0.0, 0.6), bevel=0.035, segments=3, skip=("-z",))
        m.cur = TEAK
        m.box((x0 - 0.006, -D - 0.012, 0.6), (x1 + 0.006, 0.004, 0.626), bevel=0.008, segments=2)
        m.cur = TWEED
    cw = SW / seats
    for i in range(seats):
        cx = -SW / 2 + cw * (i + 0.5)
        fs = cushion(m, cw - 0.008, 0.66, 0.13, 0.06, 0.035, bulge=0.02, side_bulge=0.006)
        m.move(fs, None, (cx, -D + 0.02 + 0.33, 0.31 + 0.065))
        fs = cushion(m, cw - 0.008, 0.44, 0.16, 0.06, 0.045, bulge=0.026, side_bulge=0.006)
        m.move(fs, Matrix.Rotation(math.radians(78), 3, "X"), (cx, -0.29, 0.44 + 0.215))
    m.cur = TEAK
    for sx in (-1, 1):
        for y in (-D + 0.06, -0.06):
            leg(m, (sx * (W / 2 - 0.06), y, L), L, 0.024, 0.016, sx * 4, (-4 if y < -0.4 else 4), 10, BRASS)
    return m, [TWEED, TEAK, BRASS]


def sofa():
    return sofa_like(3, 2.0)


def armchair():
    return sofa_like(1, 0.86)


def tv_rings(hx, hy, rc):
    return rrect(hx, hy, rc, n=3, side=3)


def television():
    """A 1970s 22-inch colour set (about 1975): a teak-effect cabinet on four splayed legs with brass ferrules, a black
    fascia, the domed tube face in a bright trim, a speaker grille and the channel push-buttons and knobs on the right,
    a moulded back over the tube's neck, a set-top aerial. Back on y = 0."""
    m = G.Mesh()
    W, Z0, Z1, yF = 0.68, 0.44, 0.92, -0.44
    m.cur = TEAK
    m.box((-W / 2, yF, Z0), (W / 2, -0.15, Z1), bevel=0.016, segments=3)
    m.cur = BAKELITE
    m.box((-0.25, -0.16, Z0 + 0.05), (0.25, 0.0, Z1 - 0.06), bevel=0.03, segments=2)          # the back over the neck
    m.cur = BLACK
    m.box((-W / 2 + 0.022, yF - 0.006, Z0 + 0.022), (W / 2 - 0.022, yF + 0.01, Z1 - 0.022), bevel=0.005, segments=2)
    # the tube: a trim ring, a black lip, then the domed face (built facing +Z, turned to face -Y)
    hx, hy, rc, b = 0.215, 0.165, 0.045, 0.012
    zc, xc = (Z0 + Z1) / 2, -0.07

    def ring(hx_, hy_, rc_, z, f=1.0):
        return [(x * f, y * f, z) for (x, y) in tv_rings(hx_, hy_, rc_)]
    parts = []
    m.cur = CHROMEC
    parts += m.quad_strip([ring(hx + 0.028, hy + 0.028, rc + 0.028, 0.0), ring(hx + 0.012, hy + 0.012, rc + 0.012, 0.004)], closed=True)
    m.cur = BLACK
    parts += m.quad_strip([ring(hx + 0.012, hy + 0.012, rc + 0.012, 0.004), ring(hx, hy, rc, -0.002)], closed=True)
    m.cur = SCREEN
    parts += m.quad_strip([ring(hx, hy, rc, -0.002), ring(hx, hy, rc, b * 0.5, 0.75), ring(hx, hy, rc, b * 0.85, 0.45),
                           ring(hx, hy, rc, b, 0.15)], closed=True, cap1=True)
    m.move(parts, Matrix.Rotation(math.radians(90), 3, "X"), (xc, yF - 0.006, zc))
    # the control strip on the right: grille with bright slats, push-buttons, two knobs
    x0, x1 = 0.19, 0.31
    m.cur = GRILLE
    m.box((x0, yF - 0.009, 0.66), (x1, yF - 0.006, 0.88))
    m.cur = CHROMEC
    for k in range(8):
        z = 0.67 + k * 0.027
        m.box((x0, yF - 0.012, z), (x1, yF - 0.009, z + 0.006))
    for i in range(2):
        for j in range(3):
            x = x0 + 0.03 + i * 0.06
            z = 0.56 + j * 0.03
            m.box((x - 0.022, yF - 0.02, z), (x + 0.022, yF - 0.006, z + 0.018), bevel=0.002)
    m.cur = BAKELITE
    for x in (x0 + 0.03, x0 + 0.09):
        fs = m.lathe([(0.0, 0.0), (0.016, 0.0), (0.017, 0.004), (0.015, 0.018), (0.0, 0.02)], seg=14)
        m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (x, yF - 0.006, 0.505))
    m.cur = CHROMEC
    m.box((-0.05, yF - 0.009, Z0 + 0.03), (0.05, yF - 0.006, Z0 + 0.042))                     # the maker's badge strip
    # legs
    m.cur = TEAK
    for sx in (-1, 1):
        for y, sy in ((-0.39, -1), (-0.2, 1)):
            leg(m, (sx * 0.27, y, Z0), Z0 / 0.985, 0.02, 0.012, sx * 8, sy * 5, 10, BRASS)
    # a set-top aerial: a black base, two chrome rods in a V
    m.cur = BLACK
    m.lathe([(0.0, Z1), (0.05, Z1), (0.05, Z1 + 0.012), (0.035, Z1 + 0.025), (0.0, Z1 + 0.028)], seg=14, centre=(0.17, -0.27, 0))
    m.cur = CHROMEC
    for s in (-1, 1):
        m.tube([(0.17, -0.27, Z1 + 0.026), (0.17 + s * 0.2, -0.24, Z1 + 0.36)], 0.0025, seg=5)
    return m, [TEAK, BAKELITE, BLACK, CHROMEC, SCREEN, GRILLE, BRASS]


def sideboard():
    """A teak sideboard, 1.6 x 0.45 x 0.76 m on splayed tapered legs: three drawers with long lip pulls on the left, two
    sliding doors with round brass finger pulls on the right, the top overhanging. Back on y = 0."""
    m = G.Mesh()
    W, D, H, L = 1.6, 0.45, 0.76, 0.2
    m.cur = TEAK
    m.box((-W / 2, -D + 0.02, L), (W / 2, 0.0, H - 0.025), bevel=0.004)
    m.box((-W / 2 - 0.012, -D - 0.008, H - 0.025), (W / 2 + 0.012, 0.004, H), bevel=0.008, segments=2)
    xa, xb = -W / 2 + 0.02, -W / 2 + 0.52
    hh = (H - 0.025 - L - 0.03) / 3
    for k in range(3):
        z0 = L + 0.015 + k * hh
        m.box((xa, -D, z0 + 0.003), (xb, -D + 0.02, z0 + hh - 0.003), bevel=0.003)
        m.box((xa + 0.1, -D - 0.02, z0 + hh - 0.03), (xb - 0.1, -D, z0 + hh - 0.012), bevel=0.005, segments=2)
    dx0, dx1 = xb + 0.02, W / 2 - 0.02
    half = (dx1 - dx0) / 2
    for i, (y0, y1) in enumerate(((-D + 0.002, -D + 0.02), (-D - 0.016, -D + 0.002))):
        a = dx0 + i * (half - 0.015)
        b = a + half + 0.015
        m.cur = TEAK
        m.box((a, y0, L + 0.018), (b, y1, H - 0.03), bevel=0.003)
        m.cur = BRASS
        px = a + 0.06 if i == 0 else b - 0.06
        fs = m.lathe([(0.0, 0.0), (0.02, 0.0), (0.02, 0.003), (0.014, 0.004), (0.012, -0.001), (0.0, -0.001)], seg=16)
        m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (px, y0, (L + H) / 2))
    m.cur = BLACK                                                                       # the plinth shadow gap
    m.box((-W / 2 + 0.03, -D + 0.04, L - 0.02), (W / 2 - 0.03, -0.03, L))
    m.cur = TEAK
    splayed_legs(m, W / 2 - 0.07, (-D + 0.07, -0.07), L, 0.022, 0.013, splay=7.0)
    return m, [TEAK, BRASS, BLACK]


def coffee_table():
    """A teak coffee table, 1.05 x 0.5 m, 0.42 high: a soft-cornered top, a magazine shelf, splayed legs; an amber
    glass ashtray on top and the week's magazines underneath. Centred on the origin."""
    m = G.Mesh()
    W, D, H = 1.05, 0.5, 0.42
    m.cur = TEAK
    fs = cushion(m, W, D, 0.026, 0.09, 0.008)
    m.move(fs, None, (0, 0, H - 0.013))
    fs = cushion(m, W - 0.16, D - 0.12, 0.018, 0.05, 0.005)
    m.move(fs, None, (0, 0, 0.13))
    splayed_legs(m, W / 2 - 0.1, (-D / 2 + 0.07, D / 2 - 0.07), H - 0.026, 0.02, 0.013, splay=8.0)
    m.cur = SMOKED
    m.lathe([(0.0, H), (0.065, H), (0.07, H + 0.01), (0.068, H + 0.032), (0.055, H + 0.034), (0.05, H + 0.014), (0.0, H + 0.014)],
            seg=20, centre=(0.3, -0.07, 0))
    m.cur = MAGAZINE
    for k, (x, y, a) in enumerate(((-0.15, 0.0, 8.0), (-0.13, 0.01, -5.0), (0.12, -0.02, 20.0))):
        fs = m.box((-0.105, -0.148, 0.0), (0.105, 0.148, 0.006))
        m.move(fs, Matrix.Rotation(math.radians(a + 90), 3, "Z"), (x, y, 0.139 + 0.006 * (k if k < 2 else 0)))
    fs = m.box((-0.105, -0.148, 0.0), (0.105, 0.148, 0.005))
    m.move(fs, Matrix.Rotation(math.radians(-12), 3, "Z"), (-0.25, 0.04, H))
    return m, [TEAK, SMOKED, MAGAZINE]


def shade(m, r_bot, r_top, z0, z1, holder_z, seg=32):
    """A tapered drum lampshade, outside and lining, a braid at both rims, its ring fitting on the lamp holder."""
    m.cur = SHADE
    zm = (z0 + z1) / 2
    rm = (r_bot + r_top) / 2
    m.lathe([(r_bot, z0), (rm, zm), (r_top, z1)], seg=seg)
    m.lathe([(r_top - 0.002, z1), (rm - 0.002, zm), (r_bot - 0.002, z0)], seg=seg)
    m.cur = GRILLE
    m.lathe([(r_bot + 0.003, z0 - 0.001), (r_bot + 0.0015, z0 + 0.012)], seg=seg)
    m.lathe([(r_top + 0.0015, z1 - 0.012), (r_top + 0.003, z1 + 0.001)], seg=seg)
    m.cur = BRASS                                                       # the fitting: three struts to the bottom ring
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.4
        m.tube([(0.02 * math.cos(a), 0.02 * math.sin(a), holder_z), (r_bot * math.cos(a), r_bot * math.sin(a), z0 + 0.006)], 0.0018, seg=4)


def bulb(m, z, r=0.03):
    m.cur = OPAL
    m.lathe([(0.0, z - r * 1.4), (r * 0.5, z - r * 1.3), (r, z - r * 0.6), (r, z), (r * 0.7, z + r * 0.7), (0.0, z + r)], seg=14)


def standard_lamp():
    """A standard lamp (1970s): a turned teak column on a round teak base, a brass switch collar and lamp holder, a pearl
    bulb in a tapered oatmeal drum shade (lit or off: M_HwStandardLamp / _Off). 1.62 m. Centred."""
    m = G.Mesh()
    m.cur = TEAK
    m.lathe([(0.0, 0.0), (0.17, 0.0), (0.172, 0.014), (0.162, 0.03), (0.12, 0.042), (0.05, 0.052), (0.036, 0.07), (0.03, 0.09)], seg=28)
    m.lathe([(0.03, 0.09), (0.024, 0.14), (0.02, 0.6), (0.028, 0.64), (0.028, 0.67), (0.019, 0.71), (0.016, 1.2), (0.02, 1.22)], seg=12)
    m.cur = BRASS
    m.lathe([(0.02, 1.22), (0.024, 1.23), (0.024, 1.27), (0.014, 1.28), (0.014, 1.36), (0.018, 1.37), (0.0, 1.38)], seg=12)
    bulb(m, 1.42)
    shade(m, 0.23, 0.155, 1.3, 1.62, 1.355)
    return m, [TEAK, BRASS, OPAL, SHADE, GRILLE]


def table_lamp():
    """A table lamp: a burnt-orange glazed gourd base, brass neck, pearl bulb, oatmeal drum shade (lit or off). 0.53 m."""
    m = G.Mesh()
    m.cur = CERAMIC
    m.lathe([(0.0, 0.0), (0.068, 0.0), (0.074, 0.008), (0.094, 0.05), (0.1, 0.1), (0.09, 0.16), (0.062, 0.205), (0.032, 0.24),
             (0.022, 0.255), (0.0, 0.258)], seg=24)
    m.cur = BRASS
    m.lathe([(0.012, 0.25), (0.012, 0.29), (0.016, 0.292), (0.016, 0.33), (0.0, 0.335)], seg=10)
    bulb(m, 0.37, 0.026)
    shade(m, 0.16, 0.12, 0.29, 0.53, 0.325, seg=28)
    return m, [CERAMIC, BRASS, OPAL, SHADE, GRILLE]


def bookcase():
    """A teak bookcase, 0.9 x 0.3 x 1.5 m: a cupboard with two doors below, three open shelves of books (cloth bindings,
    paperbacks, a leaning one, a lying stack), a glazed vase and a brass carriage clock. Back on y = 0."""
    import numpy as _np
    rng = _np.random.default_rng(1975)
    m = G.Mesh()
    W, D, H, t = 0.9, 0.3, 1.5, 0.018
    m.cur = TEAK
    for s in (-1, 1):
        x0, x1 = sorted((s * W / 2, s * (W / 2 - t)))
        m.box((x0, -D, 0.0), (x1, 0.0, H), bevel=0.003)
    m.box((-W / 2 + t, -D + 0.03, 0.0), (W / 2 - t, -0.01, 0.06))
    m.box((-W / 2 + t, -0.008, 0.06), (W / 2 - t, 0.0, H - t))
    m.box((-W / 2 - 0.006, -D - 0.008, H - t), (W / 2 + 0.006, 0.0, H), bevel=0.005, segments=2)
    shelves = (0.06, 0.5, 0.84, 1.18)
    for z in shelves:
        m.box((-W / 2 + t, -D + 0.005, z), (W / 2 - t, -0.008, z + t))
    for i in (0, 1):
        a, b = (-W / 2 + t + 0.002, -0.002) if i == 0 else (0.002, W / 2 - t - 0.002)
        m.box((a, -D - 0.016, 0.078), (b, -D + 0.002, 0.498), bevel=0.003)
        m.cur = BRASS
        fs = m.lathe([(0.0, 0.0), (0.011, 0.0), (0.012, 0.012), (0.008, 0.02), (0.0, 0.021)], seg=10)
        m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), ((b - 0.04) if i == 0 else (a + 0.04), -D - 0.016, 0.42))
        m.cur = TEAK

    def book(x, z0, th, h, dp, zone, band):
        m.cur = zone
        y0 = -D + 0.02 + rng.uniform(0.0, 0.025)
        m.box((x, y0, z0), (x + th, min(y0 + dp, -0.01), z0 + h))
        if band:
            m.cur = BRASS if rng.random() < 0.5 else PAGES
            for zz in (z0 + h * 0.8, z0 + h * 0.15):
                m.box((x + 0.002, y0 - 0.0008, zz), (x + th - 0.002, y0, zz + 0.01))

    x_lo, x_hi = -W / 2 + t + 0.004, W / 2 - t - 0.004
    for bay, z0 in enumerate((0.5 + t, 0.84 + t, 1.18 + t)):
        clear = (0.322, 0.322, H - t - z0)[bay]
        x = x_lo
        end = x_hi if bay < 2 else 0.02
        last_h = 0.2
        while True:
            th = float(rng.uniform(0.016, 0.045))
            h = float(rng.uniform(0.17, min(0.29, clear - 0.025)))
            if x + th > end - (0.07 if bay == 1 else 0.0):
                break
            book(x, z0, th, h, float(rng.uniform(0.14, 0.21)), BOOKS[int(rng.integers(0, 5))], rng.random() < 0.4)
            x += th + (0.004 if rng.random() < 0.2 else 0.0005)
            last_h = h
        if bay == 1:            # one leaning into the gap
            th, h = 0.03, 0.25
            m.cur = BOOKC
            fs = m.box((0.0, -D + 0.03, 0.0), (th, -D + 0.22, h))
            c = min(last_h, 0.9 * h)
            m.move(fs, Matrix.Rotation(math.radians(-20), 3, "Y"), (x + c * math.tan(math.radians(20)) + 0.002, 0, z0))
    # top shelf, right: a lying stack, a vase, a carriage clock
    z0 = 1.18 + t
    for k, (w_, th, zone) in enumerate(((0.24, 0.035, BOOKB), (0.22, 0.03, BOOKE), (0.2, 0.025, BOOKA))):
        m.cur = zone
        zz = z0 + sum((0.035, 0.03, 0.025)[:k])
        m.box((0.05, -D + 0.04, zz), (0.05 + w_, -D + 0.04 + 0.16, zz + th))
    m.cur = CERAMIC
    m.lathe([(0.0, 0.0), (0.035, 0.0), (0.05, 0.04), (0.045, 0.1), (0.022, 0.15), (0.018, 0.2), (0.024, 0.215), (0.0, 0.215)],
            seg=18, centre=(0.35, -0.14, z0))
    m.cur = BRASS
    m.box((0.12, -D + 0.05, z0 + 0.09), (0.22, -D + 0.12, z0 + 0.21), bevel=0.006, segments=2)
    m.tube([(0.14, -D + 0.085, z0 + 0.21), (0.17, -D + 0.085, z0 + 0.24), (0.2, -D + 0.085, z0 + 0.21)], 0.003, seg=5)
    m.cur = DIAL
    m.box((0.135, -D + 0.047, z0 + 0.11), (0.205, -D + 0.05, z0 + 0.18))
    return m, [TEAK, BRASS, *BOOKS, PAGES, CERAMIC, DIAL]


def gas_fire():
    """The living room's gas fire (about 1972): a tiled surround and raised hearth in mottled brown 6-inch tiles framed
    in teak with a teak mantel shelf; the fire a cream-enamel cabinet with five fireclay radiants behind a chrome guard,
    a louvred canopy and its control knobs; a carriage clock and two glazed ornaments on the mantel. Back on y = 0."""
    m = G.Mesh()
    m.cur = TILE
    m.box((-0.64, -0.36, 0.0), (0.64, 0.0, 0.045), bevel=0.006, segments=2)
    for s in (-1, 1):
        x0, x1 = sorted((s * 0.57, s * 0.3))
        m.box((x0, -0.07, 0.045), (x1, 0.0, 1.0))
    m.box((-0.3, -0.07, 0.66), (0.3, 0.0, 1.0))
    m.cur = BLACK
    m.face([(-0.3, -0.004, 0.045), (0.3, -0.004, 0.045), (0.3, -0.004, 0.66), (-0.3, -0.004, 0.66)], normal=(0, -1, 0))
    m.face([(-0.3, -0.07, 0.66), (0.3, -0.07, 0.66), (0.3, 0.0, 0.66), (-0.3, 0.0, 0.66)], normal=(0, 0, -1))
    for s in (-1, 1):
        m.face([(s * 0.3, -0.07, 0.045), (s * 0.3, 0.0, 0.045), (s * 0.3, 0.0, 0.66), (s * 0.3, -0.07, 0.66)], normal=(-s, 0, 0))
    m.cur = TEAK
    for s in (-1, 1):
        x0, x1 = sorted((s * 0.57, s * 0.6))
        m.box((x0, -0.085, 0.045), (x1, 0.0, 1.0), bevel=0.004)
    m.box((-0.6, -0.085, 0.97), (0.6, 0.0, 1.0), bevel=0.004)
    m.box((-0.68, -0.19, 1.0), (0.68, 0.0, 1.045), bevel=0.01, segments=2)
    # the fire
    m.cur = CREAM
    m.box((-0.26, -0.25, 0.05), (0.26, -0.02, 0.62), bevel=0.012, segments=2)
    m.cur = BLACK
    m.box((-0.21, -0.252, 0.11), (0.21, -0.24, 0.44))
    m.cur = RADIANT
    for k in range(5):
        x = -0.16 + 0.08 * k
        m.box((x - 0.033, -0.262, 0.125), (x + 0.033, -0.245, 0.42), bevel=0.008, segments=2)
    m.cur = CHROMEC
    for k in range(11):
        x = -0.2 + 0.04 * k
        m.tube([(x, -0.282, 0.11), (x, -0.282, 0.44)], 0.0022, seg=5)
    for z in (0.112, 0.276, 0.438):
        m.tube([(-0.205, -0.282, z), (0.205, -0.282, z)], 0.003, seg=5)
    m.cur = BLACK
    m.box((-0.21, -0.253, 0.46), (0.21, -0.24, 0.6))
    m.cur = CHROMEC
    for k in range(5):
        z = 0.47 + k * 0.026
        fs = m.box((-0.205, -0.012, -0.004), (0.205, 0.012, 0.004))
        m.move(fs, Matrix.Rotation(math.radians(-25), 3, "X"), (0, -0.262, z + 0.006))
    m.cur = BAKELITE
    for x in (0.12, 0.2):
        m.lathe([(0.0, 0.62), (0.018, 0.62), (0.019, 0.63), (0.016, 0.645), (0.0, 0.648)], seg=14, centre=(x, -0.2, 0))
    m.box((-0.27, -0.27, 0.045), (0.27, -0.01, 0.075), bevel=0.006)
    # the mantel: carriage clock, two glazed ornaments
    m.cur = BRASS
    zt = 1.045
    m.box((-0.06, -0.13, zt), (0.06, -0.06, zt + 0.13), bevel=0.006, segments=2)
    m.tube([(-0.035, -0.095, zt + 0.13), (0.0, -0.095, zt + 0.16), (0.035, -0.095, zt + 0.13)], 0.003, seg=5)
    m.cur = DIAL
    m.box((-0.04, -0.132, zt + 0.03), (0.04, -0.129, zt + 0.1))
    m.cur = CERAMIC
    for x in (-0.45, 0.45):
        m.lathe([(0.0, zt), (0.04, zt), (0.05, zt + 0.05), (0.04, zt + 0.12), (0.02, zt + 0.17), (0.026, zt + 0.19), (0.0, zt + 0.19)],
                seg=16, centre=(x, -0.1, 0))
    return m, [TILE, BLACK, TEAK, CREAM, RADIANT, CHROMEC, BAKELITE, BRASS, DIAL, CERAMIC]


def framed(m, hx, hy, rc, frame, depth, zone_frame, zone_face, n=3, side=3):
    """A moulded frame round a rounded-rect face (mirror glass, a print), built facing +Z on the origin. Returns faces."""
    def ring(a, b, r, z):
        return [(x, y, z) for (x, y) in rrect(a, b, r, n, side)]
    out = []
    m.cur = zone_frame
    out += m.quad_strip([ring(hx + frame, hy + frame, rc + frame, 0.0), ring(hx + frame, hy + frame, rc + frame, depth * 0.7),
                         ring(hx + frame * 0.75, hy + frame * 0.75, rc + frame * 0.75, depth),
                         ring(hx + frame * 0.3, hy + frame * 0.3, rc + frame * 0.3, depth * 0.85),
                         ring(hx, hy, rc, depth * 0.45)], closed=True)
    m.cur = zone_face
    out += m.quad_strip([ring(hx, hy, rc, depth * 0.45), ring(hx * 0.5, hy * 0.5, rc * 0.5, depth * 0.45)], closed=True, cap1=True)
    return out


def mirror():
    """An over-mantel mirror, 0.9 x 0.55 m: a soft-cornered moulded teak frame, silvered glass. Back on the wall,
    origin at the bottom."""
    m = G.Mesh()
    hx, hy = 0.42, 0.245
    fs = framed(m, hx, hy, 0.06, 0.035, 0.03, TEAK, MIRROR)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0, 0, hy + 0.035))
    return m, [TEAK, MIRROR]


def picture():
    """A framed 1970s print, 0.56 x 0.44 m: a sunset over hills behind glass, a cream mount in a slim teak frame with a
    gilt slip. Back on the wall (y = 0), origin at the bottom."""
    m = G.Mesh()
    w, h, f = 0.56, 0.44, 0.03
    m.cur = TEAK
    for lo, hi in (((-w / 2, -0.024, 0.0), (w / 2, 0.0, f)), ((-w / 2, -0.024, h - f), (w / 2, 0.0, h)),
                   ((-w / 2, -0.024, 0.0), (-w / 2 + f, 0.0, h)), ((w / 2 - f, -0.024, 0.0), (w / 2, 0.0, h))):
        m.box(lo, hi, bevel=0.004, segments=2)
    m.cur = BRASS
    i = f
    for lo, hi in (((-w / 2 + i, -0.018, i), (w / 2 - i, -0.012, i + 0.006)), ((-w / 2 + i, -0.018, h - i - 0.006), (w / 2 - i, -0.012, h - i)),
                   ((-w / 2 + i, -0.018, i), (-w / 2 + i + 0.006, -0.012, h - i)), ((w / 2 - i - 0.006, -0.018, i), (w / 2 - i, -0.012, h - i))):
        m.box(lo, hi)
    m.cur = DIAL
    m.box((-w / 2 + f, -0.012, f), (w / 2 - f, -0.008, h - f))
    m.cur = PRINT
    m.box((-0.2, -0.0124, 0.075), (0.2, -0.012, 0.365))
    m.slot, m.cur = 1, GLASS
    m.face([(-w / 2 + f, -0.019, f), (w / 2 - f, -0.019, f), (w / 2 - f, -0.019, h - f), (-w / 2 + f, -0.019, h - f)], normal=(0, -1, 0))
    m.slot = 0
    return m, [TEAK, BRASS, DIAL, PRINT]


def plant():
    """A rubber plant (Ficus elastica) in a burnt-orange glazed pot: two stems, broad glossy leaves spiralling up, the
    young ones small and upright at the tips. 1.15 m. Centred."""
    import numpy as _np
    rng = _np.random.default_rng(1974)
    m = G.Mesh()
    m.cur = CERAMIC
    m.lathe([(0.0, 0.0), (0.1, 0.0), (0.106, 0.01), (0.13, 0.22), (0.142, 0.235), (0.14, 0.248), (0.126, 0.248), (0.12, 0.236)], seg=24)
    m.cur = SOIL
    m.lathe([(0.121, 0.215), (0.06, 0.218), (0.0, 0.22)], seg=24)
    m.cur = LEAF
    stems = [[(0.0, 0.0, 0.215), (0.01, 0.0, 0.5), (0.03, 0.02, 0.8), (0.04, 0.03, 1.02)],
             [(-0.02, 0.01, 0.215), (-0.05, 0.0, 0.45), (-0.1, -0.03, 0.66), (-0.12, -0.04, 0.78)]]
    for path in stems:
        m.tube(path, 0.008, seg=6)
    for si, path in enumerate(stems):
        P = [_np.array(p) for p in path]
        nleaf = 13 if si == 0 else 9
        for k in range(nleaf):
            t = 0.12 + 0.88 * k / (nleaf - 1)
            seg_f = t * (len(P) - 1)
            i0 = min(int(seg_f), len(P) - 2)
            q = P[i0] + (P[i0 + 1] - P[i0]) * (seg_f - i0)
            young = t > 0.85
            Lf = (0.15 if young else 0.3 - 0.07 * t) * float(rng.uniform(0.9, 1.1))
            Wf = Lf * 0.55
            tilt = math.radians(60 if young else 32 - 22 * (1 - t))
            phi = math.radians(137.5 * k + si * 60 + float(rng.uniform(-12, 12)))
            stations = (0.0, 0.12, 0.3, 0.5, 0.7, 0.86, 1.0)
            L_, M_, R_ = [], [], []
            for u in stations:
                half = Wf * 0.5 * max(0.03, math.sin(math.pi * min(0.97, max(0.03, u ** 0.85))) ** 0.6)
                droop = -0.22 * Lf * u * u * (0.3 if young else 1.0)
                fold = 0.008 * math.sin(math.pi * u)
                x = 0.02 + u * Lf
                L_.append((x, -half, droop))
                M_.append((x, 0.0, droop + fold))
                R_.append((x, half, droop))
            rot = Matrix.Rotation(phi, 3, "Z") @ Matrix.Rotation(-tilt, 3, "Y")
            from mathutils import Vector as _V
            T = lambda p: tuple(rot @ _V(p) + _V(tuple(q)))
            up = rot @ _V((0, 0, 1))
            for a, b in ((L_, M_), (M_, R_)):
                for j in range(len(stations) - 1):
                    quad = [T(a[j]), T(a[j + 1]), T(b[j + 1]), T(b[j])]
                    m.face(quad, normal=tuple(up))
                    off = [tuple(_np.array(p) - _np.array(tuple(up)) * 0.0012) for p in quad]
                    m.face(off, normal=tuple(-up))
            m.tube([tuple(q), T((0.025, 0.0, 0.0))], 0.003, seg=4)
    return m, [CERAMIC, SOIL, LEAF]


def phone(m, x0, y0, z0):
    """A GPO 746 dial telephone in ivory (on the hall table): the sloped body, the dial, the handset on its rests and its
    cord. Built at (x0, y0, z0)."""
    start = mark(m)
    m.cur = IVORY
    prof = [(0.11, 0.0), (0.115, 0.04), (0.11, 0.09), (0.08, 0.105), (0.0, 0.1), (-0.06, 0.085), (-0.1, 0.05), (-0.115, 0.02),
            (-0.11, 0.0)]
    m.extrude(prof, (0.0, 0.0, 0.0), (0, 1, 0), (0, 0, 1), -0.09, 0.09)
    # the dial on the sloping front
    ang = math.atan2(0.035, 0.04)
    fs = []
    m.cur = DIAL
    fs += m.lathe([(0.043, 0.0), (0.04, 0.002), (0.0, 0.002)], seg=24)
    m.cur = BLACK
    for k in range(10):
        a = math.radians(60 + 30 * k)
        fs += m.lathe([(0.006, 0.002), (0.0055, 0.0035), (0.0, 0.0035)], seg=8, centre=(0.029 * math.cos(a), 0.029 * math.sin(a), 0))
    m.cur = CHROMEC
    fs += m.box((0.03, -0.036, 0.002), (0.036, -0.03, 0.008))
    m.cur = IVORY
    fs += m.lathe([(0.015, 0.002), (0.013, 0.005), (0.0, 0.005)], seg=14)
    m.move(fs, Matrix.Rotation(ang, 3, "X"), (0.0, -0.08, 0.0675))
    # the handset across the top, its two cups resting on the body
    m.cur = IVORY
    m.tube([(-0.1, 0.03, 0.128), (-0.065, 0.03, 0.143), (0.065, 0.03, 0.143), (0.1, 0.03, 0.128)], 0.015, seg=8)
    for x in (-0.095, 0.095):
        m.lathe([(0.0, 0.092), (0.026, 0.092), (0.03, 0.104), (0.026, 0.122), (0.014, 0.134)], seg=14, centre=(x, 0.03, 0))
    # the curly cord, from the handset's end down to the body's side
    pts = []
    from mathutils import Vector as _V
    c0, c1, c2, c3 = _V((-0.1, 0.03, 0.1)), _V((-0.17, 0.0, 0.06)), _V((-0.16, 0.07, 0.01)), _V((-0.09, 0.07, 0.03))
    N = 70
    for i in range(N + 1):
        t = i / N
        b = c0 * (1 - t) ** 3 + c1 * 3 * t * (1 - t) ** 2 + c2 * 3 * t * t * (1 - t) + c3 * t ** 3
        pts.append(tuple(b))
    m.tube(pts[::5], 0.0035, seg=6)        # (a smooth cord: a coiled one folds onto itself in the unique-UV unwrap)
    m.move(since(m, start), None, (x0, y0, z0))


def hall_table():
    """A teak telephone table, 0.56 x 0.32 x 0.76 m (it fits a council hall's corner): a drawer with a brass knob, a shelf holding the telephone directories,
    splayed legs; the ivory dial telephone on top. Back on y = 0."""
    m = G.Mesh()
    W, D, H = 0.56, 0.32, 0.76
    m.cur = TEAK
    m.box((-W / 2, -D, H - 0.024), (W / 2, 0.0, H), bevel=0.006, segments=2)
    m.box((-W / 2 + 0.03, -D + 0.03, H - 0.13), (W / 2 - 0.03, -0.02, H - 0.024))
    m.box((-0.18, -D + 0.012, H - 0.118), (0.18, -D + 0.03, H - 0.034), bevel=0.003)
    fs = cushion(m, W - 0.12, D - 0.08, 0.016, 0.03, 0.004)
    m.move(fs, None, (0, -D / 2 - 0.005, 0.2))
    splayed_legs(m, W / 2 - 0.06, (-D + 0.06, -0.05), H - 0.024, 0.018, 0.012, splay=6.0)
    m.cur = BRASS
    fs = m.lathe([(0.0, 0.0), (0.012, 0.0), (0.013, 0.012), (0.009, 0.02), (0.0, 0.021)], seg=10)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0.0, -D + 0.012, H - 0.076))
    for k, (zone, th) in enumerate(((BOOKD, 0.045), (PAGES, 0.035))):
        m.cur = zone
        zz = 0.208 + (0.045 if k else 0.0)
        fs = m.box((-0.11, -0.15, 0.0), (0.11, 0.15, th))
        m.move(fs, Matrix.Rotation(math.radians(90 + (4 if k else -3)), 3, "Z"), (-0.03, -D / 2 - 0.005, zz))
    phone(m, 0.1, -0.15, H)
    return m, [TEAK, BRASS, BOOKD, PAGES, IVORY, DIAL, BLACK, CHROMEC]


def dressing_table():
    """A teak dressing table, 1.1 x 0.45 x 0.74 m: two pedestals of three drawers round a kneehole drawer, short splayed
    legs, a soft-cornered mirror swung between two uprights; a lace doily with two scent bottles, a jewellery box. Back
    on y = 0."""
    m = G.Mesh()
    W, D, H, L = 1.1, 0.45, 0.74, 0.12
    m.cur = TEAK
    m.box((-W / 2 - 0.01, -D - 0.008, H - 0.025), (W / 2 + 0.01, 0.004, H), bevel=0.008, segments=2)
    for s in (-1, 1):
        x0, x1 = sorted((s * W / 2, s * 0.17))
        m.box((x0, -D + 0.02, L), (x1, 0.0, H - 0.025), bevel=0.004)
        hh = (H - 0.025 - L - 0.02) / 3
        for k in range(3):
            z0 = L + 0.01 + k * hh
            m.cur = TEAK
            m.box((x0 + 0.012, -D, z0 + 0.003), (x1 - 0.012, -D + 0.02, z0 + hh - 0.003), bevel=0.003)
            m.cur = BRASS
            cx = (x0 + x1) / 2
            m.box((cx - 0.05, -D - 0.016, z0 + hh / 2 - 0.006), (cx + 0.05, -D, z0 + hh / 2 + 0.006), bevel=0.003)
        m.cur = TEAK
        legs_x = (x0 + 0.05, x1 - 0.05)
        for lx in legs_x:
            for y, sy in ((-D + 0.06, -1), (-0.06, 1)):
                leg(m, (lx, y, L), L / 0.99, 0.018, 0.012, (lx > 0) * 6 - (lx < 0) * 6, sy * 5, 8, BRASS)
    m.box((-0.17, -0.06, H - 0.14), (0.17, 0.0, H - 0.025))                                     # kneehole back rail
    m.box((-0.165, -D, H - 0.14), (0.165, -D + 0.02, H - 0.028), bevel=0.003)                  # kneehole drawer
    m.cur = BRASS
    m.box((-0.05, -D - 0.016, H - 0.09), (0.05, -D, H - 0.078), bevel=0.003)
    # the mirror between two uprights
    m.cur = TEAK
    for s in (-1, 1):
        m.box((s * 0.36 - 0.018, -0.07, H), (s * 0.36 + 0.018, -0.035, H + 0.62), bevel=0.006, segments=2)
        m.cur = BRASS
        fs = m.lathe([(0.0, 0.0), (0.014, 0.0), (0.014, 0.012), (0.0, 0.016)], seg=10)
        m.move(fs, Matrix.Rotation(math.radians(90 * s), 3, "Y"), (s * 0.378, -0.052, H + 0.4))
        m.cur = TEAK
    fs = framed(m, 0.31, 0.25, 0.08, 0.025, 0.022, TEAK, MIRROR)
    m.move(fs, Matrix.Rotation(math.radians(86), 3, "X"), (0, -0.05, H + 0.4))
    # on the top
    zt = H
    m.cur = LINEN
    m.lathe([(0.14, zt + 0.0005), (0.13, zt + 0.0015), (0.0, zt + 0.0015)], seg=24, centre=(-0.3, -0.24, 0))
    m.cur = SMOKED
    for dx, dy, hgt in ((-0.33, -0.22, 0.12), (-0.25, -0.27, 0.09)):
        m.lathe([(0.0, zt), (0.03, zt), (0.032, zt + hgt * 0.7), (0.012, zt + hgt * 0.8), (0.01, zt + hgt), (0.0, zt + hgt)],
                seg=14, centre=(dx, dy, 0))
        m.cur = BRASS
        m.lathe([(0.012, zt + hgt), (0.014, zt + hgt + 0.025), (0.0, zt + hgt + 0.03)], seg=10, centre=(dx, dy, 0))
        m.cur = SMOKED
    m.cur = TEAK
    m.box((0.2, -0.3, zt), (0.38, -0.18, zt + 0.08), bevel=0.006, segments=2)
    m.cur = BRASS
    m.box((0.28, -0.302, zt + 0.05), (0.3, -0.298, zt + 0.07))
    return m, [TEAK, BRASS, MIRROR, LINEN, SMOKED]


def bedside():
    """A teak bedside cabinet, 0.42 x 0.36 x 0.5 m on splayed legs: a drawer over an open shelf with a paperback. Back
    on y = 0."""
    m = G.Mesh()
    W, D, H, L = 0.42, 0.36, 0.5, 0.13
    m.cur = TEAK
    m.box((-W / 2 - 0.006, -D - 0.006, H - 0.022), (W / 2 + 0.006, 0.004, H), bevel=0.006, segments=2)
    for s in (-1, 1):
        x0, x1 = sorted((s * W / 2, s * (W / 2 - 0.016)))
        m.box((x0, -D, L), (x1, 0.0, H - 0.022))
    m.box((-W / 2 + 0.016, -D + 0.01, L), (W / 2 - 0.016, 0.0, L + 0.016))
    m.box((-W / 2 + 0.016, -0.012, L), (W / 2 - 0.016, 0.0, H - 0.022))
    m.box((-W / 2 + 0.016, -D + 0.01, H - 0.15), (W / 2 - 0.016, -0.012, H - 0.134))
    m.box((-W / 2 + 0.018, -D - 0.004, H - 0.132), (W / 2 - 0.018, -D + 0.014, H - 0.026), bevel=0.003)
    m.cur = BRASS
    m.box((-0.045, -D - 0.018, H - 0.085), (0.045, -D - 0.004, H - 0.073), bevel=0.003)
    m.cur = BOOKD
    m.box((-0.12, -D + 0.05, L + 0.016), (0.06, -D + 0.16, L + 0.036))
    m.cur = TEAK
    splayed_legs(m, W / 2 - 0.045, (-D + 0.045, -0.045), L, 0.016, 0.011, splay=6.0)
    return m, [TEAK, BRASS, BOOKD]


def bed():
    """A 1970s single divan bed (3 ft, the iron bed's footprint: 0.91 x 2.0 m, the mattress resting at 0.5 m so
    SM_HwBedding lies on it as on the iron bed): an olive tweed divan base on recessed teak feet, a teak headboard with a
    buttoned mustard velour panel at the +Y (pillow) end. Centred on the origin."""
    m = G.Mesh()
    W, L, Z = 0.912, 2.0, 0.5
    m.cur = TWEED
    m.box((-W / 2 + 0.005, -L / 2, 0.08), (W / 2 - 0.005, L / 2 - 0.05, Z), bevel=0.025, segments=3, skip=("-z",))
    m.cur = BLACK
    m.box((-W / 2 + 0.06, -L / 2 + 0.06, 0.0), (W / 2 - 0.06, L / 2 - 0.11, 0.08))          # recessed plinth (shadow)
    m.cur = TEAK
    for x in (-W / 2 + 0.1, W / 2 - 0.1):
        for y in (-L / 2 + 0.1, L / 2 - 0.15):
            m.lathe([(0.0, 0.0), (0.022, 0.0), (0.026, 0.08), (0.0, 0.08)], seg=10, centre=(x, y, 0))
    # the headboard: teak frame, padded panel, a rounded cap
    y0, y1 = L / 2 - 0.045, L / 2
    for s in (-1, 1):
        x0, x1 = sorted((s * W / 2, s * (W / 2 - 0.05)))
        m.box((x0, y0, 0.0), (x1, y1, 1.02), bevel=0.006, segments=2)
    m.box((-W / 2 + 0.05, y0, Z - 0.05), (W / 2 - 0.05, y1, Z + 0.06), bevel=0.004)
    m.box((-W / 2 - 0.01, y0 - 0.01, 1.02), (W / 2 + 0.01, y1 + 0.005, 1.05), bevel=0.012, segments=2)
    m.cur = VELOUR
    fs = cushion(m, W - 0.1, 1.02 - Z - 0.06, 0.05, 0.03, 0.02, bulge=0.014)
    for bx in (-0.25, 0.0, 0.25):                                               # buttons
        fs += m.lathe([(0.012, 0.031), (0.009, 0.038), (0.0, 0.04)], seg=8, centre=(bx, 0.0, 0.0))
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0, y0 - 0.004, (1.02 + Z + 0.06) / 2))
    return m, [TWEED, BLACK, TEAK, VELOUR]


def door_frame():
    """The flats' inside door frame and architraves, the same as the kit's SM_DoorFrame (opening 1.0 x 2.2 m in a 0.2 m
    wall, lining faces at x = +/-0.494, architraves to +/-0.6, plinth blocks) so the builder hangs the leaves unchanged,
    in clean white gloss with a brass strike plate (homes' joinery is kept painted, not the ward's peeling green)."""
    m = G.Mesh()
    m.cur = GLOSSW
    hy = 0.1
    m.face([(-0.494, -hy, 0.0), (-0.494, hy, 0.0), (-0.494, hy, 2.194), (-0.494, -hy, 2.194)], normal=(1, 0, 0))
    m.face([(0.494, hy, 0.0), (0.494, -hy, 0.0), (0.494, -hy, 2.194), (0.494, hy, 2.194)], normal=(-1, 0, 0))
    m.face([(-0.494, -hy, 2.194), (-0.494, hy, 2.194), (0.494, hy, 2.194), (0.494, -hy, 2.194)], normal=(0, 0, -1))
    m.box((0.481, 0.026, 0.0), (0.4945, 0.07, 2.181), bevel=0.0025, segments=2)
    m.box((-0.4945, 0.026, 2.181), (0.4945, 0.07, 2.1945), bevel=0.0025, segments=2)
    arch = [(0.0, 0.0), (0.0, 0.013), (0.0015, 0.0175), (0.005, 0.0205), (0.010, 0.022), (0.03, 0.0218), (0.055, 0.0205),
            (0.075, 0.0185), (0.088, 0.0165), (0.096, 0.0135), (0.101, 0.0095), (0.104, 0.005), (0.106, 0.0)]
    Wa = arch[-1][0]
    for s in (-1, 1):
        for side in (-1, 1):
            for (w0, t0), (w1, t1) in zip(arch, arch[1:]):
                x0, x1 = side * (0.494 + w0), side * (0.494 + w1)
                y0, y1 = s * (hy + t0), s * (hy + t1)
                nw, nt = -(t1 - t0), (w1 - w0)
                m.face([(x0, y0, 0.17), (x1, y1, 0.17), (x1, y1, 2.194 + w1), (x0, y0, 2.194 + w0)], normal=(side * nw, s * nt, 0))
        for (w0, t0), (w1, t1) in zip(arch, arch[1:]):
            y0, y1 = s * (hy + t0), s * (hy + t1)
            nw, nt = -(t1 - t0), (w1 - w0)
            m.face([(-(0.494 + w0), y0, 2.194 + w0), (0.494 + w0, y0, 2.194 + w0), (0.494 + w1, y1, 2.194 + w1), (-(0.494 + w1), y1, 2.194 + w1)],
                   normal=(0, s * nt, nw))
        for side in (-1, 1):
            xa, xb = sorted((side * 0.489, side * (0.494 + Wa + 0.006)))
            ya, yb = sorted((s * hy, s * (hy + 0.038)))
            m.box((xa, ya, 0.0), (xb, yb, 0.19), bevel=0.004, segments=2, skip=("-z",))
    m.cur = BRASS
    m.box((0.4925, -0.016, 0.97), (0.4942, 0.016, 1.09), bevel=0.0004)
    return m, [GLOSSW, BRASS]


PROPS = {
    "SM_HwSinkUnit": sink_unit, "SM_HwBaseUnit": base_unit, "SM_HwWallUnit": wall_unit, "SM_HwCooker": cooker,
    "SM_HwSafelight": safelight, "SM_HwKnifeBlock": knife_block, "SM_HwHatchFrame": hatch_frame,
    "SM_HwHatchPanel": hatch_panel, "SM_HwKitchenClock": kitchen_clock, "SM_HwCeilingLight": ceiling_light,
    "SM_HwKitchenTable": kitchen_table, "SM_HwFlatDoor": lambda: flat_door(True), "SM_HwRoomDoor": lambda: flat_door(False),
    "SM_HwCurtain": curtain, "SM_HwRug": rug, "SM_HwPhotoFrame": photo_frame,
    "SM_HwWardrobe": wardrobe, "SM_HwChest": chest, "SM_HwBedding": bedding,
    "SM_HwMailboxes": mailboxes, "SM_HwBasin": basin,
    # the 1970s set (Today's homes)
    "SM_HwSofa": sofa, "SM_HwArmchair": armchair, "SM_HwTV": television, "SM_HwSideboard": sideboard,
    "SM_HwCoffeeTable": coffee_table, "SM_HwStandardLamp": standard_lamp, "SM_HwTableLamp": table_lamp,
    "SM_HwBookcase": bookcase, "SM_HwGasFire": gas_fire, "SM_HwPicture": picture, "SM_HwMirror": mirror,
    "SM_HwPlant": plant, "SM_HwHallTable": hall_table, "SM_HwDressingTable": dressing_table, "SM_HwBedside": bedside,
    "SM_HwDoorFrame": door_frame, "SM_HwBed": bed,
}
SIZES = {"SM_HwPhotoFrame": 512, "SM_HwKnifeBlock": 512, "SM_HwHatchPanel": 512, "SM_HwKitchenClock": 512, "SM_HwCeilingLight": 512, "SM_HwSafelight": 512,
         "SM_HwPicture": 512, "SM_HwMirror": 512, "SM_HwTableLamp": 512, "SM_HwBedside": 512}
SEVENTIES = ["SM_HwSofa", "SM_HwArmchair", "SM_HwTV", "SM_HwSideboard", "SM_HwCoffeeTable", "SM_HwStandardLamp", "SM_HwTableLamp",
             "SM_HwBookcase", "SM_HwGasFire", "SM_HwPicture", "SM_HwMirror", "SM_HwPlant", "SM_HwHallTable",
             "SM_HwDressingTable", "SM_HwBedside", "SM_HwDoorFrame", "SM_HwBed"]


def glass_texture(tex_dir, size=256):
    """Shared old glass (oven window, clock glass): faintly grey, dust and grease film, alpha by film."""
    rng = np.random.default_rng(1964)
    # smooth tileable film: low-frequency noise built in the Fourier domain (no blocks), plus fine dust specks
    f = np.fft.fftfreq(size) * size
    fx, fy = np.meshgrid(f, f)
    spec = np.fft.fft2(rng.standard_normal((size, size))) * np.exp(-(np.sqrt(fx ** 2 + fy ** 2) / 6.0) ** 2)
    g = np.real(np.fft.ifft2(spec)).astype(np.float32)
    g = (g - g.min()) / (g.max() - g.min() + 1e-6)
    g = np.clip(g * 0.85 + (rng.random((size, size)) > 0.995) * 0.6, 0, 1)
    film = np.clip((g - 0.35) * 1.4, 0, 1)
    rgb = np.dstack([0.55 + film * 0.1, 0.56 + film * 0.08, 0.53 + film * 0.04])
    G.save_png(Path(tex_dir) / "T_HarrowGlass_A.png", np.dstack([rgb, 0.12 + film * 0.35]).astype(np.float32), True)
    ms = np.dstack([np.zeros_like(film)] * 3 + [0.92 - film * 0.4])
    G.save_png(Path(tex_dir) / "T_HarrowGlass_MS.png", ms.astype(np.float32), False)


def provenance(name):
    return {"tool": "Blender 4.2 LTS (procedural, scripted by Claude: blender/scripts/harrow/props.py)", "plan": "n/a",
            "licence": "own work", "prompt": "none (no AI generation)",
            "human_edits": f"Harrow Court hero prop ({name}, Tomorrow's Files P6): modelled to real "
                           f"{'1970s' if name in SEVENTIES else '1960s'} dimensions; textures baked from procedural shading (own work)"}


def build(name, bake, out):
    G.reset()
    m, zones = PROPS[name]()
    obj = m.to_object(name + "_LOD0", smooth_angle=35.0)
    set_name = name[3:]
    obj.data.materials.append(G.material(set_name, TEX))
    has_glass = any(f.material_index == 1 for f in obj.data.polygons)
    if has_glass:
        obj.data.materials.append(G.material("HarrowGlass", TEX))
    # the oven window is a box on slot 0 by construction: move GLASS faces to the glass slot
    zl = np.zeros(len(obj.data.polygons), np.int32)
    obj.data.attributes["hl_zone"].data.foreach_get("value", zl)
    if (zl == GLASS).any():
        if not has_glass:
            obj.data.materials.append(G.material("HarrowGlass", TEX))
        for p in obj.data.polygons:
            if zl[p.index] == GLASS:
                p.material_index = 1
    G.unwrap([obj], margin=0.004, angle=40.0)
    if bake:
        kinds = ("A", "N", "MS", "AO") + (("E",) if any(z in GLOW for z in zones) else ())
        G.bake([obj], shader_for(zones), set_name, SIZES.get(name, 1024), tex_dir=TEX, kinds=kinds)
        mat = bpy.data.materials["M_" + set_name]
        for n in list(mat.node_tree.nodes):
            if n.type == "TEX_IMAGE":
                mat.node_tree.nodes.remove(n)
        G.material(set_name, TEX)
    bpy.context.scene["hl_provenance"] = json.dumps(provenance(name))
    print(f"[harrow_props] {name}: {G.tris(obj)} tris")
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(out) / f"{name}.blend"))


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--bake", action="store_true")
    ap.add_argument("--only", nargs="*")
    a = ap.parse_args(argv)
    Path(a.out).mkdir(parents=True, exist_ok=True)
    TEX.mkdir(parents=True, exist_ok=True)
    if a.bake:
        glass_texture(TEX)
    for name in a.only or PROPS:
        build(name, a.bake, a.out)


if __name__ == "__main__":
    main()

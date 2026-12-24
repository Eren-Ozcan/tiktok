"""Four more themes for render.py: Teams, Island, Phone, GoldDollar. Same models, solids and output folders.

Usage: python -X utf8 Tools/ArtRender/more_themes.py [theme ...] [--sheet file.png]
Seen from the front, +x is on the LEFT of the picture; that matters for the dollar sign only.
"""
import math, random, sys
import numpy as np
from PIL import Image, ImageDraw
import render as R
from render import DARK, GOLD, SKIN, STEEL, WHITE, WOOD, arm, ball, body, box, cone, head, move, rgb, rod, turn

FRONT = turn("x", -math.pi / 2)  # turns a standing cone so that its end looks at the viewer
FUR, STRAW, BAMBOO, PALE = rgb(0x5b4a48), rgb(0xe9cf86), rgb(0xd9b566), rgb(0xe8ecf2)


# ---- pieces ----
def disc(r, thick, y, z, n=10, x=0.):
    """A coin that looks at the viewer; y is its back."""
    return cone(r, r, thick, (x, y, z), FRONT, n)


def eyes(y, z, gap=.2, r=.13):
    p = []
    for s in (-1, 1): p += [(*ball(r, (s * gap, y, z), 6, 4, 1.25), WHITE), (*ball(r * .62, (s * gap, y + r * .72, z), 5, 4, 1.25), DARK)]
    return p


def mouth(y, z, w=.3): return [(*box(w, .06, .08, (0, y, z)), DARK)]


def legs(gap=.25, long=.42, r=.15, shoe=WHITE):
    p = []
    for s in (-1, 1): p += [(*cone(r, r, long, (s * gap, 0, .04)), DARK), (*box(r * 2.1, r * 3.2, r * 1.1, (s * gap, r * .6, 0)), shoe)]
    return p


def limb(col, a, b, r=.12, hand=.17): return [(*rod(a, b, r), col), (*ball(hand, b, 6, 4), WHITE)]


def chain(points, r, col): return [(*rod(a, b, r), col) for a, b in zip(points, points[1:])]


def dollar(y, z, h, col):
    """A plain blocky S with a bar through it."""
    w, t = h * .62, h * .15
    p = [(*box(w, .05, t, (0, y, z + k * (h - t) / 2 - t / 2)), col) for k in (-1, 0, 1)]
    p += [(*box(t, .05, h / 2, (s * (w - t) / 2, y, z + (0 if s > 0 else -h / 2))), col) for s in (-1, 1)]
    return p + [(*box(t * .9, .05, h * 1.34, (0, y, z - h * .67)), col)]


# ---- Teams: fans ----
def beanie(c, z=1.7): return [(*cone(.42, .41, .17, (0, 0, z)), GOLD), (*cone(.4, .2, .34, (0, 0, z + .17)), c), (*ball(.16, (0, 0, z + .58), 6, 4), GOLD)]


def scarf_fan(c):
    p = body(c) + head(moustache=False) + beanie(c)
    for s in (-1, 1):
        p += [(*rod((s * .4, 0, 1.1), (s * .82, .1, 1.95), .14), c * .85), (*ball(.15, (s * .84, .1, 2.02), 5, 3), SKIN)]
        p += [(*box(.62, .1, .56, (s * .32, .06, 2.34), turn("y", s * -.12)), c), (*box(.3, .1, .56, (s * .76, .06, 2.37), turn("y", s * .1)), GOLD), (*box(.24, .1, .56, (s * 1.03, .06, 2.33), turn("y", s * .2)), c)]
    return p


def megaphone_fan(c):
    q = turn("x", -1.35)
    at = np.array((.12, .42, 1.36))
    horn = [(*cone(.14, .2, .3, at, q, 8), c), (*cone(.2, .62, .85, at + q @ np.array((0, 0, .28)), q, 8), c * 1.1), (*cone(.68, .68, .13, at + q @ np.array((0, 0, 1.1)), q, 8), GOLD), (*cone(.5, .5, .03, at + q @ np.array((0, 0, 1.22)), q, 8), DARK)]
    hand = at + q @ np.array((.1, -.2, .3))
    return body(c) + head(moustache=False) + R.cap(c) + [(*rod((.38, 0, 1.12), hand, .14), c * .82), (*ball(.15, hand, 5, 3), SKIN)] + arm(c, -1, .1) + horn


def drummer(c):
    p = body(c) + head(moustache=False) + [(*cone(.6, .5, .1, (0, 0, 1.7)), GOLD), (*cone(.4, .32, .36, (0, 0, 1.78)), c)]
    p += [(*disc(.8, .75, .42, .98), c), (*disc(.86, .13, .4, .98), GOLD), (*disc(.86, .13, 1.08, .98), GOLD), (*disc(.72, .03, 1.2, .98), WHITE), (*disc(.5, .03, 1.22, .98), c)]
    for s in (-1, 1):
        hand = np.array((s * .98, .55, 1.62 + .12 * s))
        p += [(*rod((s * .38, 0, 1.12), hand, .14), c * .82), (*ball(.15, hand, 5, 3), SKIN), (*rod(hand, hand + (-s * .42, .55, .3), .055), WOOD), (*ball(.13, hand + (-s * .42, .55, .3), 5, 3), WHITE)]
    return p


def flag_giant(c):
    p = [(*cone(.3, .26, .5, (s * .4, 0, 0)), DARK) for s in (-1, 1)]
    p += [(*cone(1.02, .74, 1.3, (0, 0, .4), n=7, deep=.8), c), (*cone(.99, .95, .18, (0, 0, .85), n=7, deep=.83), GOLD)]
    p += [(*ball(.52, (0, 0, 2.05), 7, 5), SKIN), (*box(.4, .08, .12, (0, .5, 1.84)), DARK)] + [(*ball(.09, (s * .19, .47, 2.14), 5, 3), DARK) for s in (-1, 1)]
    p += [(*cone(.6, .5, .24, (0, 0, 1.58), n=7), GOLD), (*box(.34, .12, .8, (-.3, .72, .85), turn("x", .22)), GOLD), (*cone(.57, .55, .18, (0, 0, 2.24), n=7), GOLD), (*cone(.54, .26, .36, (0, 0, 2.42), n=7), c)]
    p += [(*rod((-.72, 0, 1.5), (-1.12, .25, .85), .24), c * .82), (*ball(.27, (-1.14, .28, .76)), SKIN)]
    p += [(*rod((.72, 0, 1.5), (1.18, .3, 1.75), .24), c * .82), (*ball(.27, (1.24, .34, 1.8)), SKIN)]
    # The flag flies over the head, so the figure stays in the middle of its picture.
    p += [(*rod((1.3, .34, .5), (1.2, .1, 4.5), .08), WOOD), (*ball(.15, (1.2, .1, 4.55), 6, 4), GOLD)]
    for k in range(4):
        q = turn("z", (.4, -.4)[k % 2])
        p += [(*box(.68, .07, 1.0, (.88 - k * .61, .1, 3.36 - .05 * k), q), c * (1.12 if k % 2 else 1)), (*box(.68, .075, .26, (.88 - k * .61, .1, 3.1 - .05 * k), q), GOLD)]
    return p


# ---- Island ----
def bandana(c): return [(*cone(.4, .39, .19, (0, 0, 1.62)), c), (*box(.34, .08, .14, (-.44, -.12, 1.6), turn("y", .7)), c * .85)]
def hair(col, z=1.72): return [(*ball(.4, (0, -.07, z), 6, 4, .85), col)]
def necklace(): return [(*cone(.43, .36, .12, (0, 0, 1.13)), WHITE)]


def flame(at, s=1.):
    at = np.array(at, float)
    return [(*cone(.2 * s, .34 * s, .3 * s, at), rgb(0xff7a1a)), (*cone(.34 * s, 0, .75 * s, at + (0, 0, .3 * s)), rgb(0xffb020)), (*cone(.2 * s, 0, .55 * s, at + (0, .2 * s, .12 * s)), rgb(0xfff0a0))]


def torch_bearer(c):
    hand = np.array((.78, .3, 1.45))
    p = body(c) + arm(c, -1, .1) + head(moustache=False) + hair(rgb(0x3d2a22)) + bandana(c) + necklace()
    p += [(*rod((.38, 0, 1.12), hand, .14), c * .82), (*rod(hand - (.0, .05, .7), hand + (.06, .05, .72), .1), WOOD), (*ball(.16, hand, 5, 3), SKIN)]
    return p + [(*cone(.15, .23, .24, hand + (.06, .05, .6)), rgb(0x4a3428))] + flame(hand + (.06, .05, .8), 1.05)


def spearman(c):
    # Throwing pose under a wide hat.
    hand = np.array((.72, .1, 1.95))
    p = body(c) + arm(c, -1, .7) + head(moustache=False) + necklace()
    p += [(*cone(.84, .3, .3, (0, 0, 1.72), n=8), STRAW), (*cone(.38, .34, .14, (0, 0, 1.96), n=8), c), (*cone(.32, .05, .3, (0, 0, 2.08), n=8), STRAW)]
    p += [(*rod((.38, 0, 1.12), hand, .14), c * .82), (*ball(.17, hand, 5, 3), SKIN)]
    return p + [(*rod((1.12, .1, .55), (.62, .1, 2.65), .07), WOOD), (*cone(.2, 0, .55, (.63, .1, 2.6), turn("y", -.23), 4), STEEL), (*cone(.14, .14, .16, (.65, .1, 2.48), turn("y", -.23), 5), c)]


def raft(c):
    p = []
    for k in range(5):
        x = -.72 + k * .36
        p += [(*cone(.2, .2, 2.5 - .3 * abs(k - 2) * .5, (x, -1.2 + .08 * abs(k - 2), .24), FRONT, 7), WOOD * (1.05 + .1 * (k % 2))), (*cone(.13, .13, .02, (x, 1.27 - .07 * abs(k - 2), .24), FRONT, 7), STRAW)]
    p += [(*box(1.95, .16, .1, (0, y, .4)), STRAW) for y in (-.75, .8)]
    p += [(*cone(.08, .06, 2.9, (0, -.35, .4), n=5), WOOD), (*rod((-.95, -.3, 1.25), (.95, -.3, 1.25), .06), WOOD), (*rod((-.75, -.3, 3.0), (.75, -.3, 3.0), .06), WOOD)]
    # A bellied sail: two leaning halves.
    p += [(*cone(1.27, 1.22, .88, (0, -.2, 1.27), turn("x", -.16), 4, .06), c), (*cone(1.22, 1.02, .9, (0, -.06, 2.13), turn("x", .16), 4, .06), c * 1.1)]
    sailor = body(c, legs=False) + head(moustache=False) + hair(rgb(0x3d2a22)) + bandana(WHITE) + arm(c, 1, .5) + arm(c, -1, .5)
    return p + move(sailor, (0, .5, .15), .78) + [(*rod((.95, .95, .1), (.35, .85, 1.45), .06), WOOD), (*box(.3, .08, .5, (.98, .97, -.02), turn("y", -.35)), STRAW)]


def gorilla(c):
    p = [(*cone(.36, .33, .62, (s * .46, 0, 0)), FUR * .85) for s in (-1, 1)] + [(*box(.5, .7, .16, (s * .48, .12, 0)), FUR * .7) for s in (-1, 1)]
    p += [(*cone(.92, 1.12, .7, (0, 0, .5), n=8, deep=.72), c * .85), (*cone(1.12, .82, .85, (0, 0, 1.2), n=8, deep=.72), c), (*cone(1.0, 1.02, .16, (0, 0, .78), n=8, deep=.8), WOOD)]
    p += [(*ball(.56, (0, .12, 2.35), 7, 5, 1.05), FUR), (*ball(.38, (0, .42, 2.2), 7, 5, .85), rgb(0xc79a7c)), (*box(.7, .2, .13, (0, .5, 2.52)), FUR * .75), (*box(.36, .08, .08, (0, .79, 2.08)), DARK), (*cone(.57, .5, .2, (0, .1, 2.62), n=7), c)]
    p += [(*ball(.1, (s * .18, .67, 2.42), 5, 4), WHITE) for s in (-1, 1)] + [(*ball(.065, (s * .18, .76, 2.42), 5, 3), DARK) for s in (-1, 1)]
    # One fist on the ground, the other arm throws.
    p += [(*ball(.42, (s * 1.02, 0, 1.75), 6, 4), FUR) for s in (-1, 1)]
    p += [(*rod((-1.05, 0, 1.75), (-1.5, .2, 1.0), .32), FUR), (*rod((-1.5, .2, 1.05), (-1.4, .4, .3), .3), FUR * .9), (*ball(.36, (-1.4, .42, .32), 6, 4), FUR * .7)]
    p += [(*rod((1.05, 0, 1.75), (1.55, .05, 2.45), .32), FUR), (*rod((1.52, .05, 2.4), (1.2, .2, 3.05), .28), FUR * .9), (*ball(.32, (1.2, .2, 3.1), 6, 4), FUR * .7)]
    p.append((*ball(.55, (1.12, .25, 3.62), 7, 5), rgb(0x8a5a34)))
    return p + [(*ball(.09, (1.12 + x, .74, 3.6 + z), 5, 3), DARK) for x, z in ((-.14, .1), (.14, .1), (0, -.12))]


# ---- Phone: the left side has round shapes, the right side has square ones ----
def slab(w, d, h, at, soft, col):
    """An upright block; soft ones have cut corners."""
    if not soft: return (*box(w, d, h, at), col)
    a, b = w / 2, d / 2
    k = min(a, b) * .55
    ring = [(a, b - k), (a - k, b), (k - a, b), (-a, b - k), (-a, k - b), (k - a, -b), (a - k, -b), (a, k - b)]
    v, f = cone(1, 1, h, n=8)
    v = np.array([(x, y, z) for z in (0, h) for x, y in ring], float) + np.array(at)
    return v, f, col


def cable(soft):
    def unit(c):
        p = legs(.22, .4) + [slab(.98, .66, 1.05, (0, 0, .36), soft, c), slab(.72, .5, .2, (0, 0, 1.4), soft, c * .8)]
        if soft: p += [slab(.4, .22, .52, (0, 0, 1.58), True, STEEL), (*box(.24, .03, .1, (0, .11, 1.82)), GOLD)]
        else: p += [(*box(.66, .34, .52, (0, 0, 1.58)), STEEL)] + [(*box(.15, .03, .16, (s * .17, .17, 1.8)), DARK) for s in (-1, 1)]
        p += eyes(.36, 1.02, .22, .16) + mouth(.34, .66)
        p += limb(c * .8, (-.45, 0, .95), (-.85, .25, .62)) + limb(c * .8, (.45, 0, .95), (.9, .25, 1.3))
        # The lead swings from the back to the raised hand like a whip.
        lead = [(.0, -.4, .45), (.45, -.45, .22), (.85, -.3, .35), (1.08, 0, .8), (.92, .25, 1.35), (.98, .25, 1.75), (.8, .2, 2.12)]
        return p + chain(lead, .1, c * .62) + [(*box(.36, .28, .4, (.68, .2, 2.12), turn("y", -.6)), c), (*box(.2, .16, .22, (.45, .2, 2.44), turn("y", -.6)), STEEL)]
    return unit


def headphones(soft):
    def unit(c):
        p = legs(.22, .4) + [(*ball(.66, (0, 0, .98), 8, 6), c)] if soft else legs(.22, .4) + [(*box(1.12, .95, 1.1, (0, 0, .4)), c)]
        p += eyes(.6 if soft else .5, 1.08, .23, .18) + mouth(.62 if soft else .49, .7)
        n, r = (8, .52) if soft else (4, .62)
        arc = [(.98 * math.cos(a), 0, 1.12 + 1.12 * math.sin(a)) for a in np.linspace(0, math.pi, 8 if soft else 5)]
        p += chain(arc, .17, c * .72)
        for s in (-1, 1):
            q = turn("y", s * math.pi / 2)
            p += [(*cone(r * .92, r * .92, .2, (s * .62, 0, 1.02), q, n), DARK), (*cone(r, r * .85, .34, (s * .8, 0, 1.02), q, n), c * .9), (*cone(r * .55, r * .5, .06, (s * 1.12, 0, 1.02), q, n), WHITE)]
        return p
    return unit


def bolt(y, z, s):
    top = [(.12, .62), (-.24, .62), (.36, -.08), (.02, -.08)]
    p = []
    for sign in (1, -1):
        v = np.array([(sign * x * s, y + d, z + sign * h * s) for d in (0, .06) for x, h in (top[0], top[1], top[3], top[2])], float)
        p.append((v, box(1, 1, 1)[1], rgb(0xffe03a)))
    return p


def power_bank(soft):
    def unit(c):
        p = legs(.42, .4, .2) + [slab(1.75, .8, 1.75, (0, 0, .34), soft, c), slab(1.82, .86, .2, (0, 0, .5), soft, WHITE), slab(1.82, .86, .16, (0, 0, 1.86), soft, c * .72)]
        p += eyes(.42, 1.62, .32, .2) + bolt(.42, 1.06, .52)
        p += [(*box(.34, .3, .1, (s * .45, 0, 2.04)), DARK) for s in (-1, 1)]
        for s in (-1, 1): p += limb(c * .8, (s * .85, 0, 1.4), (s * 1.28, .35, .92), .17, .3)
        return p
    return unit


def old_phone(soft):
    def unit(c):
        p = [(*cone(.34, .28, .5, (s * .48, 0, 0)), DARK) for s in (-1, 1)]
        p += [slab(1.95, .85, 3.0, (0, 0, .42), soft, c), slab(1.62, .1, 1.05, (0, .42, 2.05), soft, DARK), (*box(1.42, .06, .86, (0, .47, 2.15)), rgb(0xc9e8a0))]
        # Eyes and mouth are pixels on the old screen.
        p += [(*box(.2, .05, .34, (s * .32, .5, 2.5)), DARK) for s in (-1, 1)] + [(*box(.56, .05, .11, (0, .5, 2.24)), DARK)]
        for j in range(3):
            for i in (-1, 0, 1):
                key = cone(.24, .2, .12, (i * .56, .41, 1.66 - j * .4), FRONT, 8, .72) if soft else box(.44, .12, .27, (i * .56, .47, 1.53 - j * .4))
                p.append((*key, PALE))
        p += [(*cone(.2, .16, .75, (.66, -.1, 3.4), n=8 if soft else 4), DARK)]
        for s in (-1, 1): p += limb(c * .8, (s * .95, 0, 2.0), (s * 1.5, .35, 1.25 if s < 0 else 2.55), .22, .38)
        return p
    return unit


# ---- Gold ----
def coin(c, r, z, thick=.34, n=10): return [(*disc(r, thick, -thick / 2, z, n), c * .85), (*disc(r * .8, .05, thick / 2 - .01, z, n), c * 1.12)]


def gram(c):
    return legs(.2, .4) + coin(c, .66, .98) + eyes(.24, 1.1, .2, .16) + mouth(.22, .76) + limb(c * .72, (-.55, 0, .95), (-.92, .25, .7)) + limb(c * .72, (.55, 0, .95), (.86, .25, .98)) + R.sword(.88, 1.0)


def quarter(c):
    # The red ribbon is how these coins are pinned on at Turkish weddings.
    red = rgb(0xd8303c)
    p = legs(.22, .4) + coin(c, .78, 1.1) + eyes(.24, 1.22, .24, .18) + mouth(.22, .82)
    p += [(*cone(.1, .34, .5, (s * .06, .1, 1.98), turn("y", s * 1.15), 4, .5), red) for s in (-1, 1)] + [(*ball(.15, (0, .16, 1.98), 5, 4), red * .8)]
    return p + limb(c * .72, (.65, 0, 1.05), (.92, .25, .75)) + limb(c * .72, (-.65, 0, 1.05), (-1.0, .4, 1.1)) + move(R.bow(), (-.32, .05, 0), 1.05)


def half(c):
    p = legs(.36, .42, .2) + coin(c, 1.05, 1.36, .5, 12) + eyes(.34, 1.56, .32, .23) + mouth(.3, 1.02, .46)
    p += [(*cone(.56, .62, .24, (0, 0, 2.3), n=8), WHITE)] + [(*cone(.16, 0, .4, (.46 * math.cos(a), .46 * math.sin(a), 2.5), n=4), WHITE) for a in np.arange(6) * math.pi / 3 + .52]
    p += limb(c * .72, (.95, 0, 1.3), (1.28, .3, 1.0), .15, .22) + R.spear(1.28, .25, 1.9)
    q = turn("z", .1) @ FRONT
    return p + [(*cone(.62, .62, .16, (-1.12, .4, 1.05), q, 8), WOOD), (*cone(.48, .4, .1, (-1.12, .55, 1.05), q, 8), WHITE)]


def bar(c, w, d, h, at=(0, 0, 0)):
    """An ingot: wide foot, narrow top."""
    x, y = w / 2, d / 2
    v = np.array([(i * x * k, j * y * k2, z) for z, k, k2 in ((0, 1, 1), (h, .78, .62)) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))], float) + np.array(at)
    return v, box(1, 1, 1)[1], c


def ingot(c):
    p = [(*cone(.34, .28, .5, (s * .62, 0, 0)), DARK) for s in (-1, 1)] + [bar(c, 3.1, 1.7, 1.95, (0, 0, .42)), bar(c * .82, 3.2, 1.8, .3, (0, 0, .42)), bar(c * 1.12, 1.5, .9, .62, (0, -.05, 2.3))]
    p += eyes(.72, 1.72, .42, .28) + [(*box(.8, .1, .14, (0, .78, 1.05)), DARK)]
    p += [(*box(.62, .12, .14, (s * .44, .66, 2.08), turn("y", s * -.3)), c * .5) for s in (-1, 1)]
    for s in (-1, 1): p += limb(c * .72, (s * 1.35, 0, 1.5), (s * 1.85, .45, .85 if s < 0 else 2.2), .22, .38)
    return p


# ---- Dollar ----
def note(c, w, h, at, rot=None):
    return move([(*box(w, .12, h), c), (*box(w * .86, .04, h * .76, (0, .07, h * .12)), rgb(0xd5efcf))], at, 1., rot)


def banknote(c):
    p = legs(.3, .42) + note(c, 1.75, 1.15, (0, 0, .4)) + eyes(.14, 1.2, .5, .17) + dollar(.12, .95, .6, c * .85)
    return p + limb(c * .72, (-.82, 0, .9), (-1.1, .25, .62)) + limb(c * .72, (.82, 0, .9), (1.08, .25, .98)) + R.sword(1.1, .95)


def bundle(c):
    p = legs(.24, .42)
    for k in range(5): p.append((*box(1.05, .17, 1.6, (0, -.36 + k * .18, .38 + .03 * (k % 2))), c if k % 2 == 0 else rgb(0xd5efcf)))
    p += [(*box(1.11, .95, .5, (0, 0, .72)), WHITE)] + dollar(.5, .97, .34, c * .8) + eyes(.46, 1.62, .24, .18)
    p += limb(c * .72, (.5, 0, 1.15), (.95, .3, 1.75)) + limb(c * .72, (-.5, 0, 1.15), (-.92, .3, .85))
    return p + note(c, .85, .5, (.95, .38, 1.78), turn("y", .35)) + note(c * 1.15, .85, .5, (1.02, .3, 1.88), turn("y", -.15))


def money_bag(c):
    p = legs(.42, .42, .2)
    p += [(*cone(.92, 1.16, .5, (0, 0, .32), n=8, deep=.85), c * .92), (*cone(1.16, .5, 1.02, (0, 0, .82), n=8, deep=.85), c), (*cone(.54, .54, .17, (0, 0, 1.82), n=8), GOLD), (*cone(.42, .74, .38, (0, 0, 1.97), n=8), c * 1.1)]
    p += [part for s in (-1, 0, 1) for part in note(rgb(0x5fbf72), .5, .62, (s * .34, .1 * s, 2.12), turn("y", s * .35))]
    p += eyes(.8, 1.42, .28, .2) + move(dollar(0, 0, .56, WHITE), (0, 1.02, .86), 1., turn("x", .1))
    for s in (-1, 1): p += limb(c * .72, (s * .85, 0, 1.25), (s * 1.38, .35, 1.0 if s < 0 else 1.65), .16, .26)
    return p


def safe(c):
    p = [(*box(.62, .7, .45, (s * .7, 0, 0)), DARK) for s in (-1, 1)] + [(*box(2.7, 1.6, 2.7, (0, 0, .4)), c), (*box(2.78, 1.68, .2, (0, 0, .4)), c * .7), (*box(2.78, 1.68, .2, (0, 0, 2.95)), c * .7)]
    p += [(*box(2.2, .12, 2.1, (0, .82, .72)), c * .62), (*box(2.0, .14, 1.9, (0, .87, .82)), c * 1.22)]
    p += eyes(.98, 2.24, .44, .28) + [(*box(.62, .12, .14, (s * .46, .98, 2.6), turn("y", s * -.3)), DARK) for s in (-1, 1)]
    p += [(*cone(.52, .46, .16, (0, .9, 1.38), FRONT, 10), GOLD), (*cone(.3, .26, .1, (0, 1.05, 1.38), FRONT, 10), DARK)]
    for a in (.52, 2.62, 4.71): p += [(*ball(.13, (.62 * math.cos(a), 1.02, 1.38 + .62 * math.sin(a)), 5, 4), GOLD)]
    for s in (-1, 1): p += limb(c * .72, (s * 1.35, 0, 2.0), (s * 1.95, .45, 1.1 if s < 0 else 2.7), .24, .42)
    return p


# ---- guards: grey and without a living face, so nobody takes them for a viewer's unit ----
def mascot(c):
    """A football for a head and a corner flag in the hand."""
    ball = move([(*R.ball(.5, (0, 0, 0), 8, 6), WHITE), (*cone(.2, .2, .06, (0, .44, .06), FRONT, 5), DARK)], (0, 0, 1.68))
    spots = [(*R.ball(.16, (.38 * math.cos(a) * math.cos(b), .38 * math.sin(a) * math.cos(b), 1.68 + .38 * math.sin(b)), 6, 4), DARK) for a, b in ((.45, .1), (2.7, .1), (1.0, .85), (2.14, .85), (1.57, -.75))]
    return R.greyed(body(c) + arm(c, 1, .2) + arm(c, -1) + [(*rod((.7, .18, 0), (.7, .18, 2.6), .06), WHITE), (*box(.6, .05, .42, (1.02, .18, 2.15)), c)]) + ball + spots


def stone_idol(c):
    """A carved stone head on short legs, with a wreath in the colour of its side."""
    stone = rgb(0x9a9a98)
    p = [(*box(.36, .5, .34, (s * .27, .04, 0)), stone * .8) for s in (-1, 1)]
    p += [(*cone(.66, .54, .5, (0, 0, .3), n=8, deep=.8), stone * .92), (*cone(.6, .5, 1.25, (0, 0, .76), n=8, deep=.85), stone), (*box(.95, .34, .2, (0, .36, 1.5)), stone * 1.12)]
    p += [(*box(.2, .3, .5, (0, .5, 1.05)), stone * 1.15), (*box(.5, .2, .1, (0, .46, .86)), stone * .6)] + [(*box(.2, .06, .13, (s * .25, .49, 1.36)), DARK) for s in (-1, 1)]
    p += [(*cone(.56, .55, .17, (0, 0, 1.94), n=8, deep=.88), c * .5 + stone * .4)]
    return p + [(*rod((.45, 0, 1.0), (.76, .2, 1.0), .13), stone * .85)] + R.greyed(R.spear(.78, 0, 2.0))


def sim_card(soft):
    def unit(c):
        grey = c * .35 + rgb(0x8d929c) * .65
        p = legs(.24, .4, .13, rgb(0x6a707c)) + [slab(1.12, .34, 1.35, (0, 0, .38), soft, grey), slab(.72, .1, .62, (0, .16, .72), soft, rgb(0xb9b3a0))]
        p += [(*box(.05, .04, .62, (0, .22, .72)), DARK), (*box(.72, .04, .05, (0, .22, 1.0)), DARK), (*box(.34, .05, .1, (-.24, .17, 1.52)), WHITE * .8)]
        p += [(*rod((s * .5, 0, 1.0), (s * .82, .2, .8 if s < 0 else 1.05), .1), grey * .8) for s in (-1, 1)]
        return p + [(*rod((.84, .2, .1), (.84, .2, 1.95), .06), DARK), (*cone(.12, 0, .3, (.84, .2, 1.95), n=5), WHITE * .85)]
    return unit


def padlock(c):
    grey = c * .35 + rgb(0x8d929c) * .65
    p = legs(.28, .4, .15, rgb(0x5d626c)) + [(*box(1.2, .62, 1.0, (0, 0, .36)), grey), (*box(1.28, .7, .14, (0, 0, .44)), grey * .75), (*box(1.28, .7, .14, (0, 0, 1.2)), grey * .75)]
    arc = [(.4 * math.cos(a), 0, 1.6 + .42 * math.sin(a)) for a in np.linspace(0, math.pi, 7)]
    p += chain([(.4, 0, 1.25)] + arc + [(-.4, 0, 1.25)], .11, STEEL)
    p += [(*cone(.17, .17, .05, (0, .31, .98), FRONT, 8), DARK), (*box(.15, .05, .34, (0, .33, .62)), DARK)]
    p += [(*rod((s * .58, 0, .95), (s * .92, .2, .72 if s < 0 else 1.0), .1), grey * .8) for s in (-1, 1)]
    # The key is its spear.
    return p + [(*rod((.94, .22, .2), (.94, .22, 1.85), .07), STEEL), (*box(.26, .08, .12, (1.08, .22, .24)), STEEL), (*box(.2, .08, .12, (1.05, .22, .48)), STEEL), (*cone(.26, .26, .1, (.94, .17, 2.05), FRONT, 8), STEEL), (*cone(.12, .12, .12, (.94, .18, 2.05), FRONT, 8), DARK)]


for unit, view in ((scarf_fan, (.8, .35)), (megaphone_fan, (1.75, .3)), (drummer, (1, .35)), (flag_giant, (.6, .3)), (raft, (1.1, .38)), (gorilla, (.6, .3)),
                   (gram, (.8, .3)), (quarter, (.7, .3)), (half, (.7, .3)), (ingot, (.7, .4)), (banknote, (.6, .25)), (bundle, (1, .38)), (money_bag, (.7, .35)), (safe, (.75, .35))):
    unit.view = view


def phones(soft):
    units = cable(soft), headphones(soft), power_bank(soft), old_phone(soft)
    for unit, view in zip(units, ((.8, .3), (.75, .3), (.8, .35), (.8, .3))): unit.view = view
    return units


# ---- castles: same outline and same name board as render.castle ----
TOWERS = ((-6.75, .62, 1.3), (6.75, .62, 1.3), (-3.6, .52, 1.15), (3.6, .52, 1.15))


def gatehouse(c, wall, top, gate=WOOD, lamp=None):
    p = [(*box(3.0, 1.2, 1.62, (0, .2, 0)), wall), (*box(2.95, .1, .66, (0, .8, .9)), c * .92), (*box(3.15, 1.3, .16, (0, .2, 1.56)), c)]
    p += [(*box(1.3, .1, .9, (0, .81, 0)), wall * .78), (*box(1.1, .1, .84, (0, .84, 0)), gate)] + [(*box(.05, .11, .84, (x, .85, 0)), DARK) for x in (-.33, 0, .33)] + [(*box(1.1, .12, .09, (0, .85, z)), DARK) for z in (.18, .58)]
    for s in (-1, 1): p += [(*cone(.05, .07, .3, (s * .95, .85, .3), n=5), WOOD), (*cone(.12, 0, .26, (s * .95, .87, .56), n=5), rgb(0xff9a2e))] if lamp is None else [(*box(.22, .08, .4, (s * .95, .83, .3)), DARK), (*box(.14, .1, .3, (s * .95, .85, .35)), lamp)]
    return p + [(*box(.42, 1.25, .28, (-1.3 + i * .65, .2, 1.72)), top) for i in range(5)]


def windows(at=((-6.75, .62, 1.3), (6.75, .62, 1.3), (-3.6, .52, 1.15), (3.6, .52, 1.15))):
    return [part for x, r, h in at for part in ((*box(.2, .1, .36, (x, .25 + r * .93, h * .45)), DARK), (*box(.12, .11, .2, (x, .26 + r * .93, h * .5)), rgb(0xffd66b)))]


def stadium(c, _):
    wall = rgb(0xdfe3ea)
    p = [(*box(14.5, .8, .62), wall), (*box(14.6, .9, .16, (0, 0, .56)), GOLD), (*box(14.4, .5, .5, (0, -.35, .6)), c * .7), (*box(14.6, .95, .14, (0, -.1, 1.08)), c)]
    p += [(*box(.16, .9, .5, (-7 + i * 1.0, -.08, .62)), wall) for i in range(15)]
    p += [(*box(.5, .1, .4, (s * (2.1 + i * .82), .4, 0)), DARK) for s in (-1, 1) for i in (0, 2, 3, 4)]
    for x, r, h in TOWERS:  # floodlights
        p += [(*cone(r * .8, r * .5, h, (x, .25, 0), n=6), wall * .95), (*cone(r, r * .85, .3, (x, .25, 0), n=6), c)]
        p += [(*box(r * 2.3, .3, .62, (x, .4, h - .02)), c)] + [(*box(r * .58, .08, .2, (x + i * r * .7, .57, h + .06 + j * .27)), rgb(0xfff6c8)) for i in (-1, 0, 1) for j in (0, 1)]
    p += [(*box(14.6, .95, .12), wall * .7)]
    return p + gatehouse(c, wall, GOLD, STEEL * .8, rgb(0xfff6c8))


def log_fort(c, _):
    rnd, p = random.Random(4), []
    for i in range(39):
        x, tall = -7.03 + i * .37, .98 + rnd.uniform(-.06, .08)
        tone = BAMBOO * rnd.uniform(.88, 1.06)
        p += [(*cone(.2, .19, tall, (x, .1, 0), n=6), tone), (*cone(.19, .02, .26, (x, .1, tall), n=6), tone * 1.08)]
    p += [(*box(14.4, .16, .17, (0, .34, .66)), c), (*box(14.4, .16, .1, (0, .34, .22)), WOOD)]
    for x, r, h in TOWERS:
        for k in range(7): p.append((*cone(.17, .16, h, (x + r * .8 * math.cos(k * .9), .25 + r * .8 * math.sin(k * .9), 0), n=6), BAMBOO * (.85 + .05 * (k % 3))))
        p += [(*cone(r * 1.08, r * 1.08, .14, (x, .25, h * .55), n=8), WOOD), (*cone(r * 1.35, r * .75, .34, (x, .25, h), n=8), c), (*cone(r * .82, 0, .5, (x, .25, h + .32), n=8), c * 1.1)]
    return p + windows() + gatehouse(c, BAMBOO * .92, WOOD * 1.1) + [(*cone(.17, .15, 1.6, (s * 1.5, .75, 0), n=6), WOOD) for s in (-1, 1)]


def phone_fort(c, square):
    wall = rgb(0xdde2ea)
    p = [(*box(14.5, .8, 1.02), wall), (*box(14.6, .9, .16, (0, 0, .86)), c), (*box(14.55, .85, .12), DARK * 1.6)]
    for i in range(16):  # keys as battlements
        x = -7 + i * .933
        p.append((*(box(.52, .8, .26, (x, 0, 1.02)) if square else cone(.31, .27, .26, (x, 0, 1.02), n=8)), WHITE))
    p += [(*box(.62, .06, .3, (s * (2.15 + i * .62 + (.9 if i > 0 else 0)), .4, .36)), c * .8) for s in (-1, 1) for i in (0, 1, 2, 3)]
    for x, r, h in TOWERS:  # standing phones with lit screens
        tall = h + .68
        p += [slab(r * 1.9, .7, tall, (x, .3, 0), not square, c), (*box(r * 1.55, .06, tall * .74, (x, .65, tall * .15)), rgb(0xd8f1f6)), (*box(r * .5, .08, .07, (x, .66, tall * .93)), DARK)]
        p += [(*box(r * .36, .04, .17, (x + i * r * .46, .69, tall * .24 + j * .3)), c if (i + j) % 2 else c * .7) for i in (-1, 0, 1) for j in range(3)]
    return p + gatehouse(c, wall, WHITE, STEEL, rgb(0xa8f0ff))


def treasury(c, dollars):
    p = []
    if dollars:  # a bank with columns; towers of bundled notes
        wall = rgb(0xe6e6dc)
        p += [(*box(14.5, .6, 1.0, (0, -.1, 0)), wall * .78), (*box(14.6, .9, .14), wall), (*box(14.6, .95, .2, (0, 0, .86)), c), (*box(14.4, .7, .14, (0, -.05, 1.06)), wall)]
        p += [(*cone(.15, .13, .74, (s * (1.95 + i * .42), .28, .13), n=6), WHITE) for s in (-1, 1) for i in range(12)]
        for x, r, h in TOWERS:
            for k in range(4):
                z, step = k * (h + .62) / 4, (h + .62) / 4
                p += [(*box(r * 2.05, .95, step * .86, (x + .04 * (-1) ** k, .3, z)), c * (1.1 if k % 2 else .95)), (*box(r * .62, .99, step * .87, (x + .04 * (-1) ** k, .3, z)), WHITE), (*box(r * 1.95, .9, step * .2, (x, .3, z + step * .83)), rgb(0xd5efcf))]
        return p + gatehouse(c, wall, WHITE, STEEL * .75, rgb(0xffe9a0))
    for row, (z, n) in enumerate(((0, 14), (.38, 13), (.76, 14))):  # walls of ingots, towers of coins
        for i in range(n): p.append(bar(c * (.8 + .1 * ((i + row) % 3)), 1.03, .9 - .1 * row, .36, ((i - (n - 1) / 2) * 1.04, 0, z)))
    p += [bar(c * 1.1, .7, .6, .26, (-6.7 + i * 1.03, 0, 1.12)) for i in range(14)] + [(*box(14.3, .5, 1.05, (0, -.12, 0)), c * .5)]
    for x, r, h in TOWERS:
        for k in range(7): p.append((*cone(r * 1.08, r * 1.08, (h + .6) / 7 * .9, (x + .05 * (-1) ** k, .25, k * (h + .6) / 7), n=10), c * (1.12 if k % 2 else .82)))
    return p + gatehouse(c, rgb(0xf2e6c4), WHITE, WOOD, rgb(0xffe9a0))


# ---- things that stand beside the battle ----
def floodlight(c): return [(*cone(.3, .22, .2, n=6), c * .7), (*cone(.09, .07, 2.2, (0, 0, .15), n=5), c), (*box(1.0, .16, .62, (0, .05, 2.2)), c * .6)] + [(*box(.24, .06, .2, (i * .31, .15, 2.28 + j * .27)), rgb(0xfff3c0)) for i in (-1, 0, 1) for j in (0, 1)]
def football(c): return [(*ball(.5, (0, 0, .5), 8, 6), c), (*cone(.17, .17, .05, (0, .44, .55), FRONT, 5), DARK)] + [(*ball(.13, (s * .36, .26, .62), 5, 4), DARK) for s in (-1, 1)]
def bench(c): return [(*box(2.2, .7, .14, (0, 0, .5)), c), (*box(2.2, .12, .55, (0, -.32, .75)), c * 1.08)] + [(*box(.14, .6, .5, (s * .85, 0, 0)), DARK) for s in (-1, 1)]
def marker(c): return [(*box(.9, .9, .1), c * .85), (*cone(.34, .05, .95, (0, 0, .1), n=7), c), (*cone(.27, .2, .2, (0, 0, .4), n=7), WHITE)]


def palm(c):
    points = [(0, 0, 0), (.1, 0, .6), (.26, 0, 1.15), (.5, 0, 1.65)]
    p = [(*rod(a, b, .13 - .015 * k), WOOD * (1.15 - .1 * (k % 2))) for k, (a, b) in enumerate(zip(points, points[1:]))]
    for k in range(7):
        a = k * 2 * math.pi / 7 + .3
        way = np.array((math.cos(a), math.sin(a), 0))
        middle = np.array((.5, 0, 1.68)) + way * .55 + (0, 0, .16)
        p += [(*cone(.1, .22, .56, (.5, 0, 1.68), turn("z", a) @ turn("y", 1.28), 4, 1.), c * (1 + .06 * (k % 2))), (*cone(.22, .02, .75, middle, turn("z", a) @ turn("y", 2.15), 4, 1.), c * (.9 + .06 * (k % 2)))]
    return p + [(*ball(.13, (.5 + x, .16, 1.55), 5, 4), rgb(0x7a4c2c)) for x in (-.12, .12)]


def islet(c): return [(*cone(1.1, .85, .22, n=8), c)] + move(palm(rgb(0x4aa04e)), (-.15, 0, .2), .95) + [(*ball(.22, (.55, .3, .25), 5, 4), rgb(0x9c9488))]
def crate(c): return [(*box(.9, .9, .8), c), (*box(.96, .96, .12, (0, 0, .72)), c * 1.15), (*box(.96, .96, .12), c * .8)]
def chip(c): return [(*box(1.2, 1.2, .24, (0, 0, .1)), DARK * 1.5), (*box(.6, .6, .06, (0, 0, .34)), c)] + [(*box(.12, 1.5, .1, (i * .3, 0, .06)), c) for i in (-1, 0, 1)]
def battery(c): return [(*cone(.42, .42, 1.15, n=8), c), (*cone(.435, .435, .3, (0, 0, .85), n=8), rgb(0xd9a45a)), (*cone(.16, .16, .14, (0, 0, 1.15), n=8), STEEL)]
def mast(c): return [(*rod((s * .5, 0, 0), (0, 0, 1.9), .06), c) for s in (-1, 1)] + [(*box(.7, .08, .08, (0, 0, .6)), c), (*box(.42, .08, .08, (0, 0, 1.15)), c), (*ball(.15, (0, 0, 2.0), 6, 4), rgb(0xf0f4f8))] + [(*box(.16, .16, .6, (s * .28, 0, 1.6)), WHITE) for s in (-1, 1)]
def key(c): return [(*box(1., 1., .2), DARK * 1.6), (*cone(.62, .48, .34, (0, 0, .18), n=4), c)]
def column(c): return [(*box(.95, .95, .2), c * .9), (*cone(.36, .32, 1.6, (0, 0, .2), n=8), c), (*box(.9, .9, .2, (0, 0, 1.8)), c * 1.05)]
def chest(c): return [(*box(1.3, .8, .6), c), (*cone(.46, .46, 1.3, (-.65, 0, .58), turn("y", math.pi / 2), 8), c * 1.12), (*box(.2, .1, .3, (0, .42, .42)), STEEL)] + [(*box(.14, .86, .62, (s * .45, 0, 0)), STEEL * .8) for s in (-1, 1)]
def coins(c): return [(*cone(.36, .36, .17, (x + .03 * (-1) ** k, y, k * .19), n=9), c * (1.06 if k % 2 else .86)) for x, y, n in ((-.4, 0, 6), (.36, -.1, 4), (.05, .5, 2)) for k in range(n)]
def plant(c): return [(*cone(.28, .4, .5, n=7), rgb(0x9a6a4c))] + [(*cone(.2, 0, 1.0, (0, 0, .45), turn("z", k * 1.26) @ turn("y", .55), 4, .5), c * (.9 + .08 * (k % 3))) for k in range(5)] + [(*cone(.22, 0, 1.1, (0, 0, .45), n=4), c)]


# ---- grounds: render.field with a quiet pattern between the ground and the props ----
def pattern(image, draw_on, strength):
    """Lightens (white) or darkens (black) the ground by a drawn mask; grey 128 leaves it alone."""
    mask = Image.new("L", (2160, 3840), 128)
    draw_on(ImageDraw.Draw(mask))
    m = (np.asarray(mask.resize((1080, 1920), Image.LANCZOS), float) - 128) / 127 * strength
    return Image.fromarray(np.clip(np.asarray(image, float) * (1 + m[..., None]), 0, 255).astype("uint8"))


def ground(base, seed, path, props, *patterns):
    plain, full = R.field(base, seed, path), R.field(base, seed, path, props)  # the same seed gives the same ground
    prop = (np.asarray(plain) != np.asarray(full)).any(2)
    for draw_on, strength in patterns: plain = pattern(plain, draw_on, strength)
    return Image.fromarray(np.where(prop[..., None], np.asarray(full), np.asarray(plain)))


def pitch(base, seed, path, props):
    def stripes(d):
        for k in range(30): d.rectangle((0, k * 136 - 20, 2160, k * 136 + 115), fill=170 if k % 2 else 86)
    def lines(d):
        d.rectangle((150, 560, 2010, 2670), outline=255, width=9)
        d.line((150, 1612, 2010, 1612), fill=255, width=9)
        d.ellipse((800, 1332, 1360, 1892), outline=255, width=9)
        d.ellipse((1062, 1594, 1098, 1630), fill=255)
    return ground(base, seed, path, props, (stripes, .13), (lines, .28))


def beach(base, seed, path, props):
    rnd = random.Random(seed)
    top = [(x, 268 + rnd.uniform(-9, 9)) for x in range(-20, 1200, 100)]
    low = [(x, 1348 + rnd.uniform(-9, 9)) for x in range(-20, 1200, 100)]
    def shore(grow):
        mask = Image.new("L", (2160, 3840), 0)
        ImageDraw.Draw(mask).polygon([(x * 2, (y - grow) * 2) for x, y in top] + [(x * 2, (y + grow) * 2) for x, y in low[::-1]], fill=255)
        return mask.resize((1080, 1920), Image.LANCZOS)
    def shells(d):
        for _ in range(26):
            x, y, r = rnd.uniform(180, 1980), rnd.uniform(960, 2420), rnd.uniform(7, 13)
            d.polygon([(x + r * math.cos(a), y + r * math.sin(a)) for a in np.arange(5) * 1.2566], fill=rnd.choice((225, 40)))
    sea = R.field(0x3486a0, seed + 1, 0x3486a0, ((islet, 0xe2cb98, 120), (R.rock, 0x8f9aa0, 44)))
    for grow, colour in ((26, (45, 104, 122)), (12, (140, 190, 198))): sea.paste(colour, (0, 0, *sea.size), shore(grow))
    sand = np.asarray(ground(base, seed, path, props, (shells, .2))).copy()
    sand[230:300], sand[1325:1395] = sand[300:370][::-1].copy(), sand[1255:1325][::-1].copy()  # no dark text area on the beach
    sea.paste(Image.fromarray(sand), (0, 0), shore(0))
    return sea


def circuit(base, seed, path, props):
    rnd = random.Random(seed)
    def traces(d):
        for side in (0, 1):
            for k in range(26):
                y, reach, drop = 40 + k * 148, rnd.uniform(120, 460), rnd.choice((-1, 1)) * rnd.uniform(40, 110)
                pts = [(0, y), (reach * .5, y), (reach * .5 + abs(drop), y + drop), (reach + abs(drop), y + drop)]
                pts = [(2160 - x if side else x, v) for x, v in pts]
                d.line(pts, fill=255, width=10, joint="curve")
                x, v = pts[-1]
                d.ellipse((x - 20, v - 20, x + 20, v + 20), fill=255)
                d.ellipse((x - 8, v - 8, x + 8, v + 8), fill=60)
    return ground(base, seed, path, props, (traces, .13))


def vault(base, seed, path, props):
    def door(d):
        for k in range(-12, 24):
            d.line((0, k * 360, 2160, k * 360 + 2160), fill=60, width=6)
            d.line((0, k * 360 + 2160, 2160, k * 360), fill=60, width=6)
        d.ellipse((560, 1092, 1600, 2132), fill=128, outline=235, width=26)
        d.ellipse((800, 1332, 1360, 1892), outline=215, width=16)
        for a in np.arange(12) * math.pi / 6:
            x, y = 1080 + 455 * math.cos(a), 1612 + 455 * math.sin(a)
            d.ellipse((x - 20, y - 20, x + 20, y + 20), fill=225)
    return ground(base, seed, path, props, (door, .13))


THEMES = {
    "Teams": dict(ground=(0x6fae5a, 21, 0x76b45f, ((floodlight, 0x9aa4ae, 125), (bench, 0x8a97a3, 46), (football, 0xf2f2ee, 34), (marker, 0xe08a3a, 36))), dome=(False, False), castle=stadium, field=pitch, guard=(mascot, mascot), sides={
        "Bottom": (0x223a9e, scarf_fan, megaphone_fan, drummer, flag_giant), "Top": (0xe5282d, scarf_fan, megaphone_fan, drummer, flag_giant)}),
    "Island": dict(ground=(0xdfc794, 31, 0xecd9ab, ((palm, 0x4aa04e, 125), (palm, 0x5fae4c, 100), (R.rock, 0xb3a58e, 42), (crate, 0xa4703f, 44))), dome=(False, False), castle=log_fort, field=beach, guard=(stone_idol, stone_idol), sides={
        "Bottom": (0xff7414, torch_bearer, spearman, raft, gorilla), "Top": (0x6a2fc4, torch_bearer, spearman, raft, gorilla)}),
    "Phone": dict(ground=(0x9fabbb, 41, 0xb4bfcc, ((mast, 0x77828f, 120), (battery, 0x4d5663, 66), (chip, 0xd8c08a, 46), (key, 0xf0f2f5, 38))), dome=(False, True), castle=phone_fort, field=circuit, guard=(sim_card(True), sim_card(False)), sides={
        "Bottom": (0x5a35e0, *phones(True)), "Top": (0x4fc92f, *phones(False))}),
    "GoldDollar": dict(ground=(0x8791a8, 51, 0x9ca6ba, ((column, 0xd5d4cc, 110), (plant, 0x7a9a78, 80), (chest, 0x80563a, 56), (coins, 0xb9c0c8, 52))), dome=(False, True), castle=treasury, field=vault, guard=(padlock, padlock), sides={
        "Bottom": (0xffb914, gram, quarter, half, ingot), "Top": (0x14803f, banknote, bundle, money_bag, safe)}),
}


if __name__ == "__main__":
    R.THEMES.update(THEMES)
    args = sys.argv[1:]
    if not [a for i, a in enumerate(args) if a != "--sheet" and (i == 0 or args[i - 1] != "--sheet")]: sys.argv[1:] = list(THEMES) + args
    R.main()

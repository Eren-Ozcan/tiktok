"""Renders the flat low poly pictures of the themes into Assets/Art.

Needs numpy and Pillow. Usage: python Tools/ArtRender/render.py [theme ...] [--sheet file.png]
Models are built from simple solids below; x is right, y points to the viewer, z is up, feet stand at z = 0.
"""
import math, random, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[2] / "Assets" / "Art"
SUPERSAMPLE = 3
SUN, SHADE = np.array([1.03, 1., .95]), np.array([.93, .95, 1.1])
LIGHT = np.array([.4, .95, .55]) / np.linalg.norm([.4, .95, .55])


def rgb(h): return np.array([(h >> 16) & 255, (h >> 8) & 255, h & 255]) / 255.


LEATHER = rgb(0x6e4326)
SKIN, DARK, WHITE, STEEL = rgb(0xf0bd94), rgb(0x2c2635), rgb(0xfaf5e8), rgb(0xc9d2de)
BRONZE, GOLD, WOOD, STONE = rgb(0xe0a040), rgb(0xffca3a), rgb(0x8a5630), rgb(0xecdcb8)


# ---- solids: each returns (vertices, triangles) ----
def turn(axis, a):
    c, s = math.cos(a), math.sin(a)
    return np.array({"x": [[1, 0, 0], [0, c, -s], [0, s, c]], "y": [[c, 0, s], [0, 1, 0], [-s, 0, c]], "z": [[c, -s, 0], [s, c, 0], [0, 0, 1]]}[axis])


def cone(r0, r1, h, at=(0, 0, 0), rot=None, n=6, deep=1.):
    a = np.arange(n) * 2 * math.pi / n + math.pi / n
    v = np.r_[np.c_[r0 * np.cos(a), deep * r0 * np.sin(a), 0 * a], np.c_[r1 * np.cos(a), deep * r1 * np.sin(a), 0 * a + h]]
    f = []
    for i in range(n):
        j = (i + 1) % n
        f += [(i, j, n + j), (i, n + j, n + i)]
        if 0 < i < n - 1: f += [(0, i + 1, i), (n, n + i, n + i + 1)]
    return (v if rot is None else v @ rot.T) + np.array(at), f


def box(w, d, h, at=(0, 0, 0), rot=None):
    v = np.array([(x * w / 2, y * d / 2, z * h) for z in (0, 1) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], float)
    f = [(0, 2, 1), (0, 3, 2), (4, 5, 6), (4, 6, 7)]
    for i in range(4): f += [(i, (i + 1) % 4, 4 + (i + 1) % 4), (i, 4 + (i + 1) % 4, 4 + i)]
    return (v if rot is None else v @ rot.T) + np.array(at), f


def ball(r, at=(0, 0, 0), n=6, m=4, tall=1.):
    v = [(0, 0, -r * tall)]
    for k in range(1, m):
        p = -math.pi / 2 + math.pi * k / m
        for i in range(n):
            a = 2 * math.pi * (i + .5 * (k % 2)) / n
            v.append((r * math.cos(p) * math.cos(a), r * math.cos(p) * math.sin(a), r * tall * math.sin(p)))
    v.append((0, 0, r * tall))
    f, top = [], len(v) - 1
    for i in range(n):
        j = (i + 1) % n
        f += [(0, 1 + j, 1 + i), (top, 1 + (m - 2) * n + i, 1 + (m - 2) * n + j)]
        for k in range(m - 2):
            a, b = 1 + k * n + i, 1 + k * n + j
            f += [(a, b, b + n), (a, b + n, a + n)]
    return np.array(v, float) + np.array(at), f


def move(parts, at=(0, 0, 0), scale=1., rot=None):
    return [((v * scale if rot is None else v * scale @ rot.T) + np.array(at), f, c) for v, f, c in parts]


# ---- pieces shared by the units ----
def body(col, legs=True):
    p = []
    if legs:
        for s in (-1, 1): p += [(*cone(.17, .16, .4, (s * .21, 0, .05)), DARK), (*box(.32, .5, .17, (s * .21, .08, 0)), LEATHER)]
    p += [(*cone(.66, .6, .13, (0, 0, .3), deep=.8), col * .72), (*cone(.62, .36, .9, (0, 0, .36), deep=.8), col)]
    p += [(*cone(.54, .51, .13, (0, 0, .74), deep=.84), LEATHER), (*box(.2, .08, .19, (0, .44, .71)), GOLD)]
    return p + [(*cone(.42, .3, .14, (0, 0, 1.17), deep=.85), col * 1.12 + .06)]


def cape(col): return [(*cone(.6, .3, 1.0, (0, -.24, .24), turn("x", -.12), 5, .45), col * .7)]


def arm(col, side, lift=0.):
    # lift 0 hangs down, 1 points at the viewer
    return [(*cone(.16, .13, .55, (side * .38, 0, 1.12), turn("x", -math.pi / 2 * lift) @ turn("y", side * (2.5 - .9 * lift))), col * .82),
            (*ball(.13, np.array((side * .38, 0, 1.12)) + (turn("x", -math.pi / 2 * lift) @ turn("y", side * (2.5 - .9 * lift))) @ np.array((0, 0, .58)), 5, 3), SKIN)]


def head(z=1.52, moustache=True):
    p = [(*ball(.36, (0, 0, z)), SKIN)]
    p += [(*ball(.07, (s * .14, .33, z + .03), 5, 3), DARK) for s in (-1, 1)]
    if moustache: p.append((*box(.36, .08, .08, (0, .34, z - .16)), rgb(0x4a2c1c)))
    return p


def sword(x=.68, long=1.15): return [(*box(.13, .06, long, (x, .28, .72), turn("x", .15) @ turn("y", .28)), STEEL), (*box(.34, .1, .09, (x, .28, .72)), GOLD)]
def pennant(col, x=.7, z=2.05): return [(*box(.62, .05, .34, (x - .33, .18, z)), col), (*box(.62, .06, .08, (x - .33, .18, z + .13)), WHITE)]
def spear(x=.7, z=0., long=2.5): return [(*cone(.06, .06, long, (x, .18, z), n=5), WOOD), (*cone(.15, 0, .4, (x, .18, z + long), n=4), STEEL)]


def shield(col, x=-.55):
    q = turn("x", -1.45)
    return [(*cone(.45, .4, .1, (x, .32, .92), q), GOLD), (*cone(.35, .28, .12, (x, .39, .93), q), col), (*ball(.1, (x, .52, .95), 5, 3), GOLD)]


def rod(a, b, r):
    """A straight stick from a to b."""
    a, b = np.array(a, float), np.array(b, float)
    d = b - a
    long = np.linalg.norm(d)
    z = d / long
    x = np.cross((0, 1, 0), z)
    x /= np.linalg.norm(x)
    return cone(r, r, long, a, np.c_[x, np.cross(z, x), z], 5)


def bow(x=-.72):
    points = [(x - .42 * math.cos(a) + .3, .38, 1.02 + .85 * math.sin(a)) for a in np.linspace(-1.25, 1.25, 6)]
    return [(*rod(p, q, .075), rgb(0xa8662f)) for p, q in zip(points, points[1:])] + [(*rod(points[0], points[-1], .025), WHITE)]


def quiver(col): return [(*cone(.16, .2, .8, (.28, -.42, .85), turn("y", .35)), WOOD)] + [(*cone(.05, .1, .28, (.52 + .1 * k, -.42, 1.6), n=4), col) for k in (0, 1)]


def musket(): return [(*box(.13, .13, 1.75, (.6, .3, .5), turn("y", .16)), WOOD), (*cone(.055, .055, 1.0, (.8, .34, 1.7), turn("y", .16), n=5), STEEL)]


# ---- hats ----
def bork(col, z=1.68):
    return [(*cone(.39, .38, .2, (0, 0, z)), GOLD), (*cone(.36, .43, .36, (0, 0, z + .18)), col), (*cone(.43, .4, .4, (0, 0, z + .54)), WHITE), (*box(.5, .12, .8, (0, -.42, z - .05), turn("x", -.2)), WHITE * .9)]


def turban(col, z=1.7): return [(*cone(.42, .47, .16, (0, 0, z)), WHITE), (*cone(.47, .36, .2, (0, 0, z + .16)), WHITE), (*cone(.27, .1, .34, (0, 0, z + .34)), col), (*ball(.09, (0, .43, z + .2), 5, 3), GOLD)]
def helmet(col, z=1.66): return [(*cone(.42, .4, .24, (0, 0, z)), col), (*cone(.4, .05, .72, (0, 0, z + .24)), STEEL), (*ball(.1, (0, 0, z + 1.0), 5, 3), GOLD)]
def furhat(col, z=1.66): return [(*cone(.45, .43, .24, (0, 0, z)), rgb(0x6b4428)), (*cone(.38, .1, .5, (0, 0, z + .24)), col)]
def cap(col, z=1.72): return [(*cone(.42, .3, .34, (0, 0, z)), col), (*box(.5, .3, .07, (0, .4, z)), col * .8)]
def hood(col, z=1.62): return [(*cone(.44, .06, .78, (0, -.06, z)), col)]


def great_helm(col, z=1.5):
    return [(*cone(.41, .39, .62, (0, 0, z - .28), n=8), STEEL), (*box(.56, .06, .09, (0, .39, z + .02)), DARK), (*cone(.13, .2, .5, (0, -.05, z + .34), n=5), col)]


# ---- units ----
def yeniceri(c): return cape(c) + body(c) + arm(c, 1, .2) + arm(c, -1) + head() + bork(c) + sword()
def tufekci(c): return body(c) + arm(c, 1, .4) + arm(c, -1, .3) + head() + turban(c) + musket()
def gulam(c): return cape(c) + body(c) + arm(c, 1, .2) + arm(c, -1, .2) + head() + helmet(c) + spear() + shield(c)
def seljuk_archer(c): return body(c) + arm(c, 1) + arm(c, -1, .5) + head() + furhat(c) + bow() + quiver(c)
def soldier(c): return body(c) + arm(c, 1, .2) + arm(c, -1, .2) + head(moustache=False) + cap(c) + sword() + shield(c)
def archer(c): return body(c) + arm(c, 1) + arm(c, -1, .5) + head(moustache=False) + hood(c) + bow() + quiver(c)


def knight(c):
    plate = [(*cone(.3, .16, .24, (s * .42, 0, 1.08)), STEEL) for s in (-1, 1)]
    return cape(c) + body(c) + arm(c, 1, .2) + arm(c, -1, .2) + plate + great_helm(c) + sword(long=1.35) + shield(c)


def guard(c):
    # Stone-grey and faceless, so nobody takes it for a viewer's unit.
    grey = c * .35 + rgb(0x8d929c) * .65
    return body(grey) + arm(grey, 1, .2) + arm(grey, -1) + great_helm(grey) + spear(long=2.0)


def greyed(parts):
    """Guards keep only a third of their colour, so they step back behind the viewers' units."""
    return [(v, f, col if np.allclose(col, DARK) else col * .4 + rgb(0x8d929c) * .6) for v, f, col in parts]


def masked_guard(hat):
    """A guard under the hat of its own side; mail hides the face."""
    def unit(c):
        mask = [(*cone(.47, .37, .56, (0, 0, 1.2), n=8), STEEL * .85), (*box(.52, .07, .1, (0, .37, 1.52)), DARK)]
        return greyed(body(c) + arm(c, 1, .2) + arm(c, -1) + hat(c) + spear(long=2.0)) + mask
    return unit


def rider(c, hat, coat, weapon):
    h = [(*cone(.52, .46, 1.7, (0, -.85, 1.05), turn("x", -math.pi / 2), n=7), coat)]
    h += [(*cone(.17, .12, .95, (s * .3, y, 0), n=5), coat * .78) for s in (-1, 1) for y in (-.65, .65)]
    h += [(*cone(.36, .24, .95, (0, .7, 1.2), turn("x", -.55)), coat), (*cone(.27, .17, .72, (0, 1.0, 2.05), turn("x", -1.95)), coat)]
    h += [(*cone(.09, 0, .25, (s * .13, 1.0, 2.15), n=4), coat * .8) for s in (-1, 1)] + [(*box(.12, .6, .75, (0, .72, 1.6), turn("x", -.5)), DARK)]
    h += [(*cone(.2, .19, .2, (s * .3, y, 0), n=5), DARK) for s in (-1, 1) for y in (-.65, .65)] + [(*cone(.64, .64, .1, (0, -.4, 1.03), turn("x", -math.pi / 2), n=7), GOLD), (*cone(.3, .29, .1, (0, 1.32, 1.98), turn("x", -1.95)), c)]
    h += [(*cone(.1, .2, .95, (0, -.9, 1.35), turn("x", 2.75), n=5), DARK), (*cone(.6, .56, .75, (0, -.42, 1.03), turn("x", -math.pi / 2), n=7), c)]
    top = body(c, legs=False) + arm(c, 1, .2) + arm(c, -1, .4) + head() + hat + weapon
    return h + move(top, (0, -.05, 1.15), .95)


def sipahi(c): return rider(c, turban(c), rgb(0xf3e6d0), sword(long=1.4) + shield(c))
def atli(c): return rider(c, helmet(c), rgb(0x9a6238), spear(long=2.3) + pennant(c, z=1.85) + shield(c))


def cannon(c):
    n, tilt = 8, turn("x", -1.5)  # the barrel points down the stage, at the enemy
    base = np.array((0, -.85, 1.2))
    p = [(*box(.85, 1.6, .34, (0, -.3, .5)), c), (*box(.62, 1.0, .28, (0, -1.05, .3), turn("x", .3)), c * .85), (*cone(.46, .36, 2.1, base, tilt, n), BRONZE)]
    p += [(*cone(q, q, .17, base + tilt @ np.array((0, 0, z)), tilt, n), GOLD) for z, q in ((0, .54), (.72, .48), (1.4, .45), (1.95, .5))]
    p.append((*cone(.3, .3, .03, base + tilt @ np.array((0, 0, 2.12)), tilt, n), DARK))
    for s in (-1, 1):
        q = turn("y", s * math.pi / 2)
        p += [(*cone(.72, .72, .18, (s * .48, 0, .72), q, n), WOOD), (*cone(.54, .54, .1, (s * .59, 0, .72), q, n), c), (*cone(.2, .2, .16, (s * .6, 0, .72), q, n), GOLD)]
    return p


def eagle(c):
    """The two-headed eagle as a crest: symmetrical, heads turned away from each other, wings raised."""
    p = [(*ball(.58, (0, 0, 1.3), 7, 5, 1.35), c), (*cone(.4, .3, .1, (0, .5, 1.3), turn("x", -math.pi / 2), 6), GOLD), (*cone(.28, .2, .1, (0, .58, 1.3), turn("x", -math.pi / 2), 6), WHITE)]
    for s in (-1, 1):
        at = np.array((s * .5, .05, 2.5))
        p += [(*cone(.3, .22, .85, (s * .12, 0, 1.7), turn("y", s * .48)), c), (*ball(.32, at), c * 1.1), (*ball(.09, at + (s * .1, .29, .07), 5, 3), WHITE), (*ball(.055, at + (s * .13, .37, .07), 5, 3), DARK)]
        p += [(*cone(.19, .1, .3, at + (s * .2, .06, -.02), turn("y", s * 1.6), 5), GOLD), (*cone(.1, 0, .3, at + (s * .47, .06, -.01), turn("y", s * 2.6), 5), GOLD)]
        p.append((*cone(.09, 0, .34, at + (-s * .08, 0, .26), turn("y", -s * .5), 4), GOLD))
        joint = np.array((s * 1.05, -.1, 2.05))
        p.append((*rod((s * .35, -.1, 1.75), joint, .24), c * 1.08))
        for k, (long, a) in enumerate(((1.15, .12), (1.3, .5), (1.25, .92), (1.1, 1.38), (.95, 1.9))):
            q, start = turn("y", s * a), joint + (0, -.04 * k, 0)
            p.append((*cone(.27, .2, long, start, q, 4, .3), c * (1.06 - .1 * k)))
            p.append((*cone(.2, 0, .32, start + q @ np.array((0, 0, long)), q, 4, .3), WHITE * (1 - .04 * k)))
        p += [(*cone(.13, .16, .5, (s * .3, .12, .2), n=5), GOLD), (*box(.4, .34, .12, (s * .32, .2, .08)), GOLD)]
    return p + [(*cone(.24, .1, .85, (0, -.25, .9), turn("y", math.pi - k * .42), 4, .3), c * (.85 - .08 * abs(k))) for k in (-1, 0, 1)]


def giant(c):
    p = [(*cone(.28, .24, .5, (s * .36, 0, 0)), DARK) for s in (-1, 1)] + [(*cone(.98, .72, 1.25, (0, 0, .4), n=7, deep=.8), c), (*cone(.95, .91, .18, (0, 0, .85), n=7, deep=.83), GOLD)]
    for s in (-1, 1):
        p += [(*ball(.34, (s * .82, 0, 1.55)), STEEL), (*cone(.26, .22, .85, (s * .88, .05, 1.5), turn("y", s * 2.75)), SKIN), (*ball(.27, (s * 1.15, .08, .62)), SKIN)]
        p.append((*cone(.18, 0, .7, (s * .38, 0, 2.35), turn("y", s * .75), 5), WHITE))
        p.append((*ball(.08, (s * .19, .46, 2.12), 5, 3), DARK))
    p += [(*ball(.52, (0, 0, 2.05), 7, 5), SKIN), (*cone(.55, .3, .42, (0, 0, 2.25), n=7), STEEL), (*box(.42, .08, .1, (0, .5, 1.82)), DARK)]
    p += [(*cone(.13, 0, .3, (s * .86, 0, 1.8), turn("y", s * .5), 4), GOLD) for s in (-1, 1)] + [(*box(.5, .08, .36, (0, .74, .76)), GOLD), (*cone(.5, .36, .22, (0, .1, 1.62), n=7), LEATHER)]
    p += [(*cone(.09, 0, .26, (1.52 + .34 * math.cos(a), .3 + .34 * math.sin(a), 1.95), turn("z", a) @ turn("y", 1.6), 4), STEEL) for a in (0, .8, 1.6, 2.4, 3.2)]
    return p + [(*cone(.1, .13, 1.3, (1.2, .3, .35), turn("y", .2), 5), WOOD), (*cone(.3, .42, .75, (1.44, .3, 1.55), turn("y", .2)), WOOD * .85)]


# How a unit is seen: share of the side's yaw, camera pitch. Units without an entry get (1, .42).
for unit, view in ((sipahi, (1.7, .42)), (atli, (1.7, .42)), (cannon, (1.35, .42)), (eagle, (.2, .15))): unit.view = view


def castle(c, dome):
    rnd = random.Random(3)
    p = [(*box(14.5, .8, 1.02), STONE), (*box(14.6, .9, .16, (0, 0, .86)), c), (*box(14.6, .95, .14), STONE * .74)]
    p += [(*box(.5, .86, .28, (-7 + i * .933, 0, 1.02)), STONE * 1.03) for i in range(16)]
    # Single stones that stick out, instead of a brick pattern that would flicker in the video.
    for _ in range(26):
        x = rnd.uniform(-6.1, 6.1)
        if abs(x) > 1.8: p.append((*box(rnd.uniform(.28, .5), .06, .15, (x, .41, rnd.choice((.2, .4, .6)))), STONE * rnd.choice((.86, .92, 1.07))))
    for x in (-5.2, -2.45, 2.45, 5.2):
        p += [(*box(.62, .05, .56, (x, .45, .24)), c), (*box(.62, .06, .09, (x, .45, .72)), GOLD), (*cone(.13, .13, .05, (x, .48, .5), turn("x", -math.pi / 2), 4), GOLD)]
    for x, r, h in ((-6.75, .62, 1.3), (6.75, .62, 1.3), (-3.6, .52, 1.15), (3.6, .52, 1.15)):
        p += [(*cone(r * 1.1, r * 1.04, .2, (x, .25, 0), n=8), STONE * .74), (*cone(r, r * .93, h, (x, .25, 0), n=8), STONE * .97), (*cone(r * 1.14, r * 1.14, .13, (x, .25, h), n=8), GOLD)]
        p += [(*box(.2, .1, .36, (x, .25 + r * .93, h * .45)), DARK), (*box(.12, .11, .2, (x, .26 + r * .93, h * .5)), rgb(0xffd66b))]
        if dome: p += [(*cone(r * 1.02, r * .86, .24, (x, .25, h + .13), n=8), c), (*cone(r * .86, r * .42, .22, (x, .25, h + .37), n=8), c), (*cone(r * .42, 0, .2, (x, .25, h + .59), n=8), c), (*cone(.05, 0, .22, (x, .25, h + .72), n=4), GOLD)]
        else: p += [(*cone(r * 1.18, 0, .72, (x, .25, h + .13), n=8), c)]
    # The front of the gatehouse is plain team colour, because the name of the side is written on it.
    p += [(*box(3.0, 1.2, 1.62, (0, .2, 0)), STONE), (*box(2.95, .1, .66, (0, .8, .9)), c * .92), (*box(3.15, 1.3, .16, (0, .2, 1.56)), c)]
    p += [(*box(1.3, .1, .9, (0, .81, 0)), STONE * .8), (*box(1.1, .1, .84, (0, .84, 0)), WOOD)] + [(*box(.05, .11, .84, (x, .85, 0)), DARK) for x in (-.33, 0, .33)] + [(*box(1.1, .12, .09, (0, .85, z)), DARK) for z in (.18, .58)]
    for s in (-1, 1): p += [(*cone(.05, .07, .3, (s * .95, .85, .3), n=5), WOOD), (*cone(.12, 0, .26, (s * .95, .87, .56), n=5), rgb(0xff9a2e)), (*cone(.06, 0, .16, (s * .95, .95, .57), n=5), rgb(0xffe27a))]
    return p + [(*box(.42, 1.25, .28, (-1.3 + i * .65, .2, 1.72)), STONE * 1.03) for i in range(5)]


# ---- things that stand beside the battle ----
def pine(c): return [(*cone(.16, .13, .5, n=5), WOOD)] + [(*cone(r, r * .12, .8, (0, 0, z), n=6), c * k) for r, z, k in ((.8, .4, .86), (.64, .85, .96), (.45, 1.3, 1.08))]
def tree(c): return [(*cone(.17, .12, .8, n=5), WOOD), (*ball(.62, (0, 0, 1.25), 6, 4), c), (*ball(.42, (.42, .1, 1.0), 5, 4), c * .9), (*ball(.4, (-.4, .05, 1.05), 5, 4), c * 1.08)]
def rock(c): return [(*ball(.6, (0, 0, .18), 6, 4, .75), c), (*ball(.34, (.55, .2, .08), 5, 4, .8), c * 1.08)]
def bush(c): return [(*ball(.45, (0, 0, .22), 6, 4, .8), c), (*ball(.32, (.42, .1, .15), 5, 4, .8), c * 1.1)]
def tent(c): return [(*cone(.95, .75, .7, n=8), WHITE), (*cone(1.05, 0, .75, (0, 0, .7), n=8), c), (*box(.4, .1, .55, (0, .82, 0)), DARK), (*ball(.09, (0, 0, 1.48), 5, 3), GOLD)]
def dry_tree(c): return [(*rod((0, 0, 0), (.05, 0, .8), .12), WOOD), (*rod((.05, 0, .75), (.5, 0, 1.3), .07), WOOD), (*rod((.05, 0, .6), (-.4, 0, 1.15), .07), WOOD), (*ball(.34, (.5, 0, 1.4), 5, 4, .6), c), (*ball(.32, (-.42, 0, 1.25), 5, 4, .6), c * 1.1)]


# ---- rendering ----
def render(parts, height, yaw, pitch):
    """Orthographic, one tone per triangle: warm light, cool shade, darker towards the ground. height is the longer edge in pixels, x = 0 lands in the middle."""
    view = turn("x", -pitch) @ turn("z", yaw)  # seen from above
    solids = [v @ view.T for v, _, _ in parts]
    every = np.concatenate(solids)
    x0, x1, z0, z1 = (-every[:, 0]).min(), (-every[:, 0]).max(), every[:, 2].min(), every[:, 2].max()
    x1 = max(-x0, x1)  # the body stays in the middle, however long the sword is
    x0 = -x1
    s = (height - 4) * SUPERSAMPLE / max(x1 - x0, z1 - z0)
    pad = 2 * SUPERSAMPLE
    size = [int(math.ceil(((b - a) * s + 2 * pad) / SUPERSAMPLE)) * SUPERSAMPLE for a, b in ((z0, z1), (x0, x1))]
    image, depth = np.zeros((*size, 4)), np.full(size, -1e9)
    for v, (_, faces, colour) in zip(solids, parts):
        middle = v.mean(0)
        for t in faces:
            p = v[list(t)]
            n = np.cross(p[1] - p[0], p[2] - p[0])
            length = np.linalg.norm(n)
            if length < 1e-9: continue
            n /= length
            if n @ (p.mean(0) - middle) < 0: n = -n
            if n[1] <= 0: continue
            x, y = (-p[:, 0] - x0) * s + pad, (z1 - p[:, 2]) * s + pad
            a0, a1, b0, b1 = max(int(x.min()), 0), min(int(x.max()) + 2, size[1]), max(int(y.min()), 0), min(int(y.max()) + 2, size[0])
            gx, gy = np.meshgrid(np.arange(a0, a1) + .5, np.arange(b0, b1) + .5)
            d = (y[1] - y[2]) * (x[0] - x[2]) + (x[2] - x[1]) * (y[0] - y[2])
            if abs(d) < 1e-9: continue
            u = ((y[1] - y[2]) * (gx - x[2]) + (x[2] - x[1]) * (gy - y[2])) / d
            w = ((y[2] - y[0]) * (gx - x[2]) + (x[0] - x[2]) * (gy - y[2])) / d
            q = 1 - u - w
            z = u * p[0, 1] + w * p[1, 1] + q * p[2, 1]
            hit = (u >= -1e-6) & (w >= -1e-6) & (q >= -1e-6) & (z > depth[b0:b1, a0:a1])
            lit = max(n @ LIGHT, 0)
            tint = SHADE * (1 - lit) + SUN * lit
            foot = .84 + .16 * min(1, (p[:, 2].mean() - z0) / (.45 * (z1 - z0)))
            image[b0:b1, a0:a1][hit] = np.append(np.clip(colour * (.52 + .62 * lit) * tint * foot, 0, 1), 1)
            depth[b0:b1, a0:a1][hit] = z[hit]
    k = SUPERSAMPLE
    small = image.reshape(size[0] // k, k, size[1] // k, k, 4).mean((1, 3))  # colours are zero where empty, so this is premultiplied
    small[..., :3] /= np.maximum(small[..., 3:], 1e-6)
    return Image.fromarray((small * 255 + .5).astype("uint8"), "RGBA")


# The lit ground between and behind the two castles (Stage.cs draws them at 398 and 1106); above and below stand texts and TikTok's chat.
FIELD_TOP, FIELD_LOW = 262, 1170


def field(base, seed, path, props=()):
    """Faceted ground with a trodden road, quiet enough for names and units on top of it. props: (model, colour, height)."""
    rnd, step = random.Random(seed), 90
    image = Image.new("RGB", (2160, 3840))
    draw = ImageDraw.Draw(image)
    points = {(i, j): ((i + (.5 if j % 2 else 0) + rnd.uniform(-.28, .28)) * step - step, (j + rnd.uniform(-.25, .25)) * step - step) for i in range(16) for j in range(26)}
    for j in range(25):
        for i in range(15):
            a, b, c, d = points[i, j], points[i + 1, j], points[i, j + 1], points[i + 1, j + 1]
            for tri in ((a, b, d), (a, d, c)) if j % 2 else ((a, b, c), (b, d, c)):
                x, y = sum(p[0] for p in tri) / 3, sum(p[1] for p in tri) / 3
                tone = rgb(base) * (1 + rnd.uniform(-.04, .04))
                off = abs(x - 540 - 70 * math.sin(y / 190))
                near = 0. if not 380 < y < 1150 else .8 if off < 95 else .35 if off < 190 else 0.
                tone = tone * (1 - near) + rgb(path) * near * (1 + rnd.uniform(-.03, .03))
                # A soft shade below the top castle and beside the stage leads the eye to the middle.
                tone = tone * (1 - .1 * max(0, abs(x - 540) - 330) / 210)
                if y < FIELD_TOP or y > FIELD_LOW: tone = tone * .5 * (1 - .25 * min(1, max(0, abs(y - 733) - 700) / 400))
                draw.polygon([(px * 2, py * 2) for px, py in tri], fill=tuple(int(v * 255) for v in np.clip(tone, 0, 1)))
    image = image.resize((1080, 1920), Image.LANCZOS).convert("RGBA")
    if not props: return image.convert("RGB")
    pictures = [render(model(rgb(c)), size, rnd.uniform(-.6, .6), .42) for model, c, size in props]
    # Along the edges only: names and units need the middle.
    spots = [(side * rnd.uniform(505, 548) + 540, y + rnd.uniform(-22, 22)) for side in (-1, 1) for y in range(500, 1010, 84)]
    spots += [(rnd.uniform(20, 1060), rnd.uniform(1755, 1900)) for _ in range(16)] + [(540 + side * rnd.uniform(400, 545), rnd.uniform(40, 235)) for side in (-1, 1) for _ in range(7)]
    for x, y in sorted(spots, key=lambda q: q[1]):
        picture = rnd.choice(pictures)
        shadow = Image.new("RGBA", image.size)
        ImageDraw.Draw(shadow).ellipse((x - picture.width * .38, y - picture.width * .12, x + picture.width * .46, y + picture.width * .14), fill=(20, 25, 30, 70))
        image.alpha_composite(shadow)
        if y < FIELD_TOP or y > FIELD_LOW: picture = Image.merge("RGBA", [v.point(lambda q: int(q * .55)) for v in picture.split()[:3]] + [picture.split()[3]])
        layer = Image.new("RGBA", image.size)
        layer.paste(picture, (int(x - picture.width / 2), int(y - picture.height)))
        image.alpha_composite(layer)
    return image.convert("RGB")


# Yaw turns the unit: bottom units look to the upper right, top units to the lower left.
THEMES = {
    "BlueRed": dict(ground=(0x7fbf5f, 11, 0xc9c17c, ((pine, 0x3f8f4e, 120), (pine, 0x4ca052, 95), (tree, 0x5bb04a, 105), (rock, 0x9aa3a8, 42), (bush, 0x58a848, 40))), dome=(False, False), sides={
        "Bottom": (0x2f7df6, soldier, archer, knight, giant), "Top": (0xea4040, soldier, archer, knight, giant)}),
    "OttomanSeljuk": dict(ground=(0xcdb478, 5, 0xe6d6a4, ((tent, 0xb9853f, 95), (dry_tree, 0x8c9a4a, 95), (rock, 0xb09a78, 46), (rock, 0x9c8768, 34), (bush, 0xa3a35a, 36))), guard=(masked_guard(helmet), masked_guard(bork)), dome=(False, True), sides={
        "Bottom": (0x12b9c4, gulam, seljuk_archer, atli, eagle), "Top": (0xd62828, yeniceri, tufekci, sipahi, cannon)}),
}
UNITS = (("Soldier", 160), ("Archer", 170), ("Knight", 230), ("Giant", 400))


def main():
    """A theme may bring its own "castle" and "field" functions with the same arguments as the ones above."""
    args = sys.argv[1:]
    sheet = args.pop(args.index("--sheet") + 1) if "--sheet" in args else None
    names = [a for a in args if a != "--sheet"] or list(THEMES)
    made = []
    for name in names:
        theme, folder = THEMES[name], ART / name
        folder.mkdir(parents=True, exist_ok=True)
        theme.get("field", field)(*theme["ground"]).save(folder / "Background.png")
        for k, (side, (colour, *units)) in enumerate(theme["sides"].items()):
            c, yaw, row = rgb(colour), (-.55, .55)[k], []
            for (kind, size), unit in zip(UNITS, units):
                turned, pitch = getattr(unit, "view", (1, .42))
                row.append((kind, render(unit(c), size, yaw * turned, pitch)))
            row.append(("Guard", render(theme.get("guard", (guard, guard))[k](c), 140, yaw, .42)))
            row.append(("Castle", render(theme.get("castle", castle)(c, theme["dome"][k]), 1440, 0, .3)))
            for kind, picture in row: picture.save(folder / f"{side}{kind}.png")
            made.append(row)
    if sheet:
        out = Image.new("RGB", (1700, 460 * len(made)), (150, 175, 110))
        for y, row in enumerate(made):
            x = 10
            for kind, p in row[:-1]:
                out.paste(p, (x, y * 460 + 420 - p.height), p)
                x += p.width + 25
            p = row[-1][1].resize((480, row[-1][1].height * 480 // row[-1][1].width))
            out.paste(p, (1200, y * 460 + 420 - p.height), p)
        out.save(sheet)


if __name__ == "__main__":
    main()

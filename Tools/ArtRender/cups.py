"""Pictures for the two knockout tournaments: Turkic states (States) and coloured city teams (Cities).

Usage: python -X utf8 Tools/ArtRender/cups.py [States] [Cities] [Look ...]
Writes Assets/Art/<cup>/<Look>/{Bottom,Top}{Soldier,Archer,Knight,Giant,Guard,Castle}.png and one Background.png per cup.
A sheet per cup goes to Screenshots/cups-<cup>.png whenever all of its looks are rendered.
"""
import math, random, sys
from multiprocessing import Pool
import numpy as np
from PIL import Image, ImageDraw
import render as R
import more_themes as M
from render import DARK, GOLD, LEATHER, STEEL, WHITE, WOOD, arm, ball, body, box, cape, cone, head, move, pennant, rgb, rod, shield, spear, sword, turn

FRONT = M.FRONT
FUR = rgb(0x6b4428)
SHEETS = R.ART.parents[1] / "Screenshots"


# ---- hats and weapons ----
def fur_cap(c, fur=FUR, z=1.64): return [(*cone(.5, .52, .36, (0, 0, z), n=7), fur), (*cone(.42, .2, .26, (0, 0, z + .36), n=7), c)]
def felt_hat(c, fur=WHITE, z=1.66): return [(*cone(.46, .44, .2, (0, 0, z)), fur), (*cone(.4, .09, .92, (0, -.03, z + .2), turn("x", .1)), c), (*ball(.1, (0, -.13, z + 1.12), 5, 3), GOLD)]
def plume_helmet(c, z=1.66): return [(*cone(.44, .42, .24, (0, 0, z)), GOLD), (*cone(.42, .14, .5, (0, 0, z + .24)), STEEL), (*cone(.1, .24, .55, (0, -.05, z + .68), turn("x", .35), 5), c)]
def wide_turban(c, z=1.68): return [(*cone(.44, .58, .2, (0, 0, z), n=8), WHITE), (*cone(.58, .4, .22, (0, 0, z + .2), n=8), WHITE * .95), (*cone(.3, .16, .36, (0, 0, z + .36)), c)]
def flat_turban(c, z=1.68): return [(*cone(.44, .55, .2, (0, 0, z), n=8), c * 1.1), (*cone(.55, .34, .22, (0, 0, z + .2), n=8), c), (*cone(.07, .15, .42, (0, .36, z + .26), n=4), WHITE), (*ball(.1, (0, .46, z + .2), 5, 3), GOLD)]
def braids(): return [(*cone(.09, .06, .6, (s * .33, .12, 1.0), n=5), rgb(0x2f2320)) for s in (-1, 1)]
def axe(x=.72): return [(*cone(.06, .06, 1.75, (x, .24, .3), n=5), WOOD), (*box(.52, .09, .46, (x + .22, .24, 1.55)), STEEL), (*box(.16, .1, .2, (x - .12, .24, 1.68)), STEEL)]
def mace(x=.72): return [(*cone(.06, .06, 1.3, (x, .24, .5), n=5), WOOD), (*ball(.25, (x, .24, 1.9), 6, 4), GOLD)]


def sabre(x=.68):
    points = [(x, .28, .72), (x + .16, .3, 1.15), (x + .2, .32, 1.55), (x + .08, .34, 1.95)]
    return [(*rod(a, b, .085 - .015 * k), STEEL) for k, (a, b) in enumerate(zip(points, points[1:]))] + [(*box(.34, .12, .09, (x, .28, .7)), GOLD)]


def fighter(hat, weapon, extra=lambda c: []):
    return lambda c: cape(c) + body(c) + arm(c, 1, .2) + arm(c, -1, .2) + head() + hat(c) + weapon + shield(c) + extra(c)


def bowman(hat): return lambda c: body(c) + arm(c, 1) + arm(c, -1, .5) + head() + hat(c) + R.bow() + R.quiver(c)
def gunner(hat): return lambda c: body(c) + arm(c, 1, .4) + arm(c, -1, .3) + head() + hat(c) + R.musket()


def horseman(hat, coat, weapon):
    def unit(c): return R.rider(c, hat(c), rgb(coat), weapon(c))
    unit.view = (1.7, .42)
    return unit


def lance(c): return spear(long=2.3) + pennant(c, z=1.85) + shield(c)


# ---- giants; all of them look along y ----
def seen(turned, pitch):
    def mark(unit):
        unit.view = (turned, pitch)
        return unit
    return mark


def prism(points, x, thick):
    """A flat convex plate in the y-z plane."""
    n = len(points)
    v = np.array([(x + d, y, z) for d in (-thick / 2, thick / 2) for y, z in points], float)
    f = [(0, i, i + 1) for i in range(1, n - 1)] + [(n, n + i, n + i + 1) for i in range(1, n - 1)]
    for i in range(n):
        j = (i + 1) % n
        f += [(i, j, n + j), (i, n + j, n + i)]
    return v, f


def wheels(r, x, ys, c):
    p = []
    for s in (-1, 1):
        q = turn("y", s * math.pi / 2)
        for y in ys: p += [(*cone(r, r, .16, (s * x, y, r), q, 9), WOOD * .9), (*cone(r * .72, r * .72, .06, (s * (x + .13), y, r), q, 9), c), (*cone(r * .26, r * .26, .12, (s * (x + .16), y, r), q, 6), GOLD)]
    return p


@seen(1.45, .32)
def wolf(c):
    grey, pale = rgb(0x8c96a3), rgb(0xd7dce2)
    p = [(*cone(.56, .64, 1.7, (0, -1.15, 1.4), FRONT, 7), grey), (*ball(.78, (0, .62, 1.48), 7, 5), grey * 1.05), (*cone(.5, .3, .3, (0, 1.12, 1.42), FRONT, 6), pale)]
    for s in (-1, 1):
        p += [(*cone(.16, .27, 1.2, (s * .36, .72, .08), n=5), grey * .92), (*box(.36, .52, .18, (s * .36, .84, 0)), pale)]
        p += [(*cone(.14, .18, .7, (s * .36, -1.12, .08), turn("x", -.12), 5), grey * .85), (*cone(.2, .36, .7, (s * .34, -1.05, .7), n=5), grey * .95), (*box(.34, .5, .18, (s * .36, -1.0, 0)), pale)]
    # Neck, head, ears and tail.
    p += [(*cone(.66, .44, .95, (0, .72, 1.65), turn("x", -.55), 7), grey), (*ball(.52, (0, 1.35, 2.62), 7, 5), grey * 1.08), (*cone(.34, .2, .62, (0, 1.68, 2.52), turn("x", -1.7), 6), pale), (*ball(.13, (0, 2.32, 2.5), 5, 4), DARK)]
    p += [(*box(.36, .5, .05, (0, 1.95, 2.3)), DARK)]
    for s in (-1, 1): p += [(*cone(.2, 0, .58, (s * .28, 1.2, 2.95), turn("y", s * .16), 4), grey * .9), (*ball(.1, (s * .27, 1.75, 2.76), 5, 4), GOLD), (*ball(.05, (s * .29, 1.84, 2.76), 5, 3), DARK)]
    p += [(*cone(.2, .33, .8, (0, -1.15, 1.6), turn("x", 1.0), 6), grey), (*cone(.33, 0, .85, (0, -1.82, 2.03), turn("x", .75), 6), pale)]
    # Side colour: saddle cloth and a thick collar.
    p += [(*cone(.8, .82, 1.15, (0, -.85, 1.38), FRONT, 8), c)] + [(*cone(.86, .86, .12, (0, y, 1.38), FRONT, 8), GOLD) for y in (-.9, .27)]
    return p + [(*cone(.7, .6, .34, (0, .86, 1.87), turn("x", -.55), 8), c), (*ball(.17, (0, 1.6, 1.8), 5, 4), GOLD)]


def elephant(c, skin, top):
    p = [(*cone(.88, .98, 1.9, (0, -1.25, 1.75), FRONT, 8), skin), (*ball(.9, (0, -1.1, 1.72), 8, 5), skin * .97)]
    for s in (-1, 1):
        for y in (-1.05, .5): p += [(*cone(.34, .3, 1.25, (s * .5, y, 0), n=7), skin * .9), (*cone(.38, .36, .2, (s * .5, y, 0), n=7), skin * .72)]
        p += [(*cone(.66, .6, .1, (s * .72, 1.0, 2.2), turn("z", s * .45) @ FRONT, 7), skin * 1.1), (*cone(.13, .1, .5, (s * .32, 1.75, 1.78), turn("x", -1.9), 5), WHITE), (*cone(.1, .02, .5, (s * .32, 2.2, 1.63), turn("x", -1.05), 5), WHITE)]
        p += [(*ball(.1, (s * .4, 1.82, 2.4), 5, 4), WHITE), (*ball(.065, (s * .42, 1.9, 2.4), 5, 3), DARK)]
    p += [(*ball(.72, (0, 1.3, 2.25), 7, 5, 1.05), skin * 1.05), (*cone(.6, .3, .5, (0, 1.25, 2.72), n=7), c), (*box(.4, .1, .5, (0, 1.9, 2.4), turn("x", .35)), c), (*ball(.12, (0, 2.0, 2.5), 5, 4), GOLD)]
    points = [(0, 1.75, 2.1), (0, 2.12, 1.45), (0, 2.18, .8), (0, 2.5, .42), (0, 2.85, .55)]
    p += [(*rod(a, b, .27 - .045 * k), skin * (1.04 - .03 * k)) for k, (a, b) in enumerate(zip(points, points[1:]))]
    p += [(*rod((0, -1.95, 1.9), (0, -2.2, 1.0), .07), skin * .8)]
    # The cloth hangs far down, because it carries the side colour.
    p += [(*cone(1.07, 1.08, 1.35, (0, -.95, 1.75), FRONT, 8), c)] + [(*cone(1.13, 1.13, .13, (0, y, 1.75), FRONT, 8), GOLD) for y in (-1.0, .37)]
    p += [(*box(.12, 1.2, .95, (s * 1.02, -.28, .82)), c * .94) for s in (-1, 1)] + [(*box(.14, 1.24, .12, (s * 1.02, -.28, .78)), GOLD) for s in (-1, 1)]
    return p + move(top, (0, -.28, 2.68))


@seen(1.35, .32)
def tower_elephant(c):
    top = [(*box(1.35, 1.35, .75), WOOD), (*box(1.45, 1.45, .16, (0, 0, .7)), c), (*box(1.45, 1.45, .12), LEATHER)]
    top += [(*box(.34, .34, .26, (x * .53, y * .53, .86)), WOOD * 1.15) for x in (-1, 0, 1) for y in (-1, 0, 1) if x or y]
    top += [(*cone(.3, .24, .1, (s * .7, 0, .38), turn("y", s * math.pi / 2), 6), GOLD) for s in (-1, 1)]
    return elephant(c, rgb(0x7d8590), top + move(body(c, legs=False) + head() + plume_helmet(c), (0, 0, .1), .72))


@seen(1.35, .32)
def canopy_elephant(c):
    top = [(*box(1.4, 1.4, .36), GOLD), (*box(1.2, 1.2, .1, (0, 0, .34)), c)]
    top += [(*cone(.07, .07, 1.25, (x * .58, y * .58, .3), n=5), GOLD) for x in (-1, 1) for y in (-1, 1)]
    top += [(*cone(1.0, .9, .16, (0, 0, 1.5), n=8), GOLD), (*cone(.88, .8, .28, (0, 0, 1.66), n=8), c), (*cone(.8, .42, .3, (0, 0, 1.94), n=8), c * 1.08), (*cone(.42, 0, .3, (0, 0, 2.24), n=8), c * 1.15), (*ball(.13, (0, 0, 2.6), 5, 4), GOLD)]
    return elephant(c, rgb(0xa9a4a6), top + move(body(c, legs=False) + head() + flat_turban(c), (0, 0, .1), .58))


@seen(1.2, .36)
def ram(c):
    p = wheels(.52, .98, (-1.0, 1.0), c) + [(*box(.24, 3.0, .24, (s * .82, 0, .5)), WOOD) for s in (-1, 1)] + [(*box(1.8, .24, .22, (0, y, .5)), WOOD * .9) for y in (-1.3, 1.3)]
    p += [(*cone(.11, .1, 1.6, (s * .82, y, .7), n=5), WOOD * 1.1) for s in (-1, 1) for y in (-1.2, 1.2)]
    # The log hangs on ropes below the roof.
    p += [(*cone(.33, .33, 3.7, (0, -1.7, 1.3), FRONT, 8), rgb(0xa8703f)), (*cone(.44, .46, .5, (0, 1.75, 1.3), FRONT, 8), STEEL), (*cone(.46, .12, .55, (0, 2.24, 1.3), FRONT, 8), STEEL * .9)]
    p += [(*cone(.38, .38, .16, (0, y, 1.3), FRONT, 8), DARK) for y in (-1.3, -.2, 1.25)] + [(*rod((s * .3, y, 1.4), (s * .5, y, 2.3), .05), WHITE) for s in (-1, 1) for y in (-.7, .8)]
    for s in (-1, 1):
        q = turn("y", s * .72)
        p += [(*box(1.62, 3.0, .16, (s * .6, 0, 2.62), q), c), (*box(.16, 3.06, .2, (s * 1.2, 0, 2.08), q), GOLD)]
        p += [(*box(1.62, .14, .2, (s * .6, y, 2.62), q), c * .7) for y in (-.75, .75)] + [(*box(.1, 2.3, .5, (s * .9, 0, 1.62)), c * .85)]
    return p + [(*box(.26, 3.1, .2, (0, 0, 3.1)), GOLD)]


@seen(1.35, .3)
def trebuchet(c):
    p = wheels(.4, .92, (-1.15, 1.15), c) + [(*box(.26, 3.3, .26, (s * .74, 0, .5)), WOOD) for s in (-1, 1)] + [(*box(1.7, .26, .24, (0, y, .5)), WOOD * .9) for y in (-1.45, 0, 1.45)]
    for s in (-1, 1):
        p += [(*rod((s * .74, y, .6), (s * .66, 0, 2.75), .12), WOOD * 1.1) for y in (-1.2, 1.2)]
        p += [(*prism(((-.9, .78), (.9, .78), (.18, 2.2), (-.18, 2.2)), s * .72, .08), c), (*cone(.26, .26, .1, (s * .77, 0, 1.25), turn("y", s * math.pi / 2), 6), GOLD)]
    p += [(*rod((-.85, 0, 2.75), (.85, 0, 2.75), .13), STEEL)]
    p += [(*rod((0, .95, 2.05), (0, -1.05, 3.5), .17), rgb(0xa8703f)), (*rod((0, -1.0, 3.46), (0, -2.1, 4.28), .12), rgb(0xa8703f)), (*rod((0, -.95, 3.42), (0, -1.15, 3.57), .21), GOLD)]
    p += [(*box(1.05, .95, .95, (0, 1.05, 1.05)), c), (*box(1.12, 1.02, .16, (0, 1.05, 1.42)), GOLD), (*rod((0, 1.02, 1.9), (0, .93, 2.15), .16), STEEL)]
    return p + [(*rod((s * .05, -2.08, 4.25), (s * .2, -2.3, 3.3), .04), WHITE) for s in (-1, 1)] + [(*ball(.42, (0, -2.32, 3.0), 7, 5), rgb(0x9aa0a8))]


@seen(1.0, .36)
def yurt_wagon(c):
    p = wheels(.6, 1.22, (-1.0, 1.0), c * .8) + [(*box(2.4, 3.1, .24, (0, 0, .78)), WOOD), (*box(2.5, 3.2, .1, (0, 0, .98)), LEATHER)]
    at = (0, -.35)
    p += [(*cone(1.2, 1.16, 1.0, (*at, 1.05), n=10), c), (*cone(1.24, 1.24, .17, (*at, 1.32), n=10), WHITE), (*cone(1.32, 1.3, .15, (*at, 1.98), n=10), WHITE)]
    p += [(*cone(1.28, .4, .85, (*at, 2.12), n=10), c * 1.08), (*cone(.44, .4, .2, (*at, 2.95), n=8), WOOD), (*cone(.05, .05, .95, (*at, 3.1), n=5), WOOD), (*box(.8, .06, .42, (-.4, at[1], 3.6)), c), (*box(.8, .07, .1, (-.4, at[1], 3.6)), WHITE)]
    # A huge crossbow stands in front of the door.
    p += [(*box(.62, .1, .8, (0, .78, 1.05)), WOOD * .8), (*box(.26, 1.7, .22, (0, 1.25, 1.42)), WOOD), (*cone(.14, .18, .5, (0, 1.4, 1.0), n=5), WOOD * .8)]
    points = [(1.3 * math.sin(a), 1.25 + .75 * math.cos(a), 1.6) for a in np.linspace(-1.2, 1.2, 6)]
    p += [(*rod(a, b, .11), rgb(0xa8662f)) for a, b in zip(points, points[1:])] + [(*rod(points[0], points[-1], .04), WHITE)]
    return p + [(*cone(.07, .07, 1.2, (0, 1.1, 1.7), FRONT, 5), STEEL), (*cone(.18, 0, .42, (0, 2.3, 1.7), FRONT, 4), STEEL)]


# ---- things that stand beside the battle ----
def yurt(c): return [(*cone(.95, .92, .62, n=9), c), (*cone(.98, .98, .1, (0, 0, .3), n=9), rgb(0x9a6a48)), (*cone(1.02, .3, .5, (0, 0, .62), n=9), c * 1.06), (*cone(.3, .28, .1, (0, 0, 1.1), n=7), WOOD), (*box(.4, .1, .52, (0, .9, 0)), WOOD)]
def hill(c): return [(*cone(1.5, .5, .75, n=8), c), (*cone(1.0, .3, .5, (1.0, .2, 0), n=7), c * 1.06)]
def grass(c): return [(*cone(.12, 0, .8 + .1 * (k % 3), (.18 * math.cos(k * 1.26), .18 * math.sin(k * 1.26), 0), turn("z", k * 1.26) @ turn("y", .4), 4), c * (.9 + .08 * (k % 3))) for k in range(5)] + [(*cone(.12, 0, 1.0, n=4), c)]
def poplar(c): return [(*cone(.12, .1, .5, n=5), WOOD), (*cone(.3, .42, .7, (0, 0, .4), n=6), c * .88), (*cone(.42, .3, 1.1, (0, 0, 1.1), n=6), c), (*cone(.3, 0, .9, (0, 0, 2.2), n=6), c * 1.08)]
def haystack(c): return [(*cone(.7, .62, .5, n=8), c * .92), (*cone(.66, .1, .6, (0, 0, .5), n=8), c), (*cone(.71, .7, .1, (0, 0, .4), n=8), c * .72)]
def sheaf(c): return [(*cone(.32, .17, .5, n=7), c * .9), (*cone(.17, .42, .6, (0, 0, .5), n=7), c), (*cone(.21, .21, .12, (0, 0, .45), n=7), WOOD)]


def cottage(c):
    p = [(*box(1.5, 1.2, .85), rgb(0xe9dfca)), (*box(.34, .08, .55, (-.3, .6, 0)), WOOD), (*box(.3, .08, .28, (.35, .6, .35)), DARK), (*prism(((-.58, .85), (.58, .85), (0, 1.38)), 0, 1.46), rgb(0xe9dfca))]
    return p + [(*box(1.7, .95, .1, (0, s * .36, 1.08), turn("x", -s * .72)), c) for s in (-1, 1)]


# ---- grounds ----
def steppe():
    def tracks(d):  # long, soft waves of wind in the grass
        for k in range(24):
            y = 60 + k * 160
            d.line([(x, y + 34 * math.sin(x / 260 + k * 1.7)) for x in range(-20, 2200, 40)], fill=190 if k % 2 else 70, width=20, joint="curve")
    return M.ground(0xa7a06c, 61, 0xbdb085, ((yurt, 0xe6dcc6, 78), (hill, 0x8f8c5c, 74), (R.rock, 0xa39c8c, 40), (grass, 0xc9b878, 44), (R.dry_tree, 0x7f8a4c, 92)), (tracks, .07))


def farmland():
    """Wheat grows in strips along the edges only; the middle stays plain."""
    args = 0xa3b07a, 71, 0xc2b58c
    props = (poplar, 0x5d8f4e, 128), (poplar, 0x6d9c52, 108), (haystack, 0xd0ac5c, 50), (sheaf, 0xd9b765, 42), (cottage, 0xa8674a, 66)
    plain, full = R.field(*args), R.field(*args, props)
    prop = (np.asarray(plain) != np.asarray(full)).any(2)
    rnd = random.Random(8)
    mask, rows = Image.new("L", (2160, 3840), 0), Image.new("L", (2160, 3840), 128)
    d, e = ImageDraw.Draw(mask), ImageDraw.Draw(rows)
    for side in (0, 1):
        for top, low in ((40, 420), (980, 1420), (1500, 1900), (1980, 2320), (2620, 3060), (3180, 3780)):
            reach = rnd.uniform(130, 200) if 540 < top < 2400 else rnd.uniform(420, 640)
            corners = [(-20, top + rnd.uniform(-30, 30)), (reach, top + rnd.uniform(-20, 50)), (reach - rnd.uniform(20, 90), low), (-20, low + rnd.uniform(-40, 40))]
            d.polygon([(2160 - x if side else x, y) for x, y in corners], fill=255)
    for k in range(-60, 160): e.line((0, k * 44, 2160, k * 44 + 700), fill=60 if k % 2 else 190, width=16)
    small = lambda m: np.asarray(m.resize((1080, 1920), Image.LANCZOS), float)[..., None]
    m, base = small(mask) / 255, np.asarray(plain, float)
    shade = base.sum(2, keepdims=True) / (rgb(args[0]).sum() * 255)
    wheat = rgb(0xcdb068) * 255 * shade * (1 + (small(rows) - 128) / 127 * .09)
    ground = np.clip(base * (1 - m) + wheat * m, 0, 255).astype("uint8")
    return Image.fromarray(np.where(prop[..., None], np.asarray(full), ground))


# ---- castles ----
def contrast_with_white(c):
    linear = np.where(c <= .04045, c / 12.92, ((np.clip(c, 0, 1) + .055) / 1.055) ** 2.4)
    return 1.05 / (linear @ (.2126, .7152, .0722) + .05)


def is_yellow(c): return c[0] > .8 and c[1] > .6


def trimmed(parts, c):
    """Golden belts, rims and shields would vanish on a yellow side; there they become brown."""
    return [(v, f, WOOD if is_yellow(c) and np.allclose(col, GOLD) else col) for v, f, col in parts]


def castle(c, dome):
    """render.castle; on bright colours only the name board gets darker, because the name on it is white."""
    board = c * .92 if not is_yellow(c) else rgb(0xc98312)
    while contrast_with_white(board) < 3.2: board = board * .97
    return [(v, f, board if np.allclose(col, c * .92) else col) for v, f, col in R.castle(c, dome)]


# ---- looks: colour, dome, soldier, archer, knight, giant ----
CLASSIC = False, R.soldier, R.archer, R.knight, R.giant
CUPS = {
    "States": (steppe, {
        "Ottoman": (0xd62828, True, R.yeniceri, R.tufekci, R.sipahi, R.cannon),
        "Seljuk": (0x12b9c4, False, R.gulam, R.seljuk_archer, R.atli, R.eagle),
        "Gokturk": (0x2f5fe0, False, fighter(R.furhat, sword(), lambda c: braids()), bowman(felt_hat), horseman(R.furhat, 0x5a5f6b, lance), wolf),
        "Hun": (0xf07a1a, False, fighter(fur_cap, axe()), bowman(R.furhat), horseman(fur_cap, 0x5b3a26, lambda c: R.bow() + R.quiver(c)), ram),
        "Timurid": (0x2fa84f, True, fighter(plume_helmet, spear()), bowman(R.hood), horseman(plume_helmet, 0x3f3a40, lambda c: sword(long=1.4) + shield(c)), tower_elephant),
        "Mamluk": (0xc23a8a, True, fighter(wide_turban, sabre()), bowman(R.helmet), horseman(wide_turban, 0xe9dcc6, lance), trebuchet),
        "Mughal": (0x7a3fd0, True, fighter(flat_turban, mace()), gunner(R.turban), horseman(flat_turban, 0xb9b4bc, lambda c: sabre() + shield(c)), canopy_elephant),
        "GoldenHorde": (0xf2b81e, False, fighter(lambda c: felt_hat(c, FUR), spear()), bowman(fur_cap), horseman(lambda c: felt_hat(c, FUR), 0x8a5a38, lance), yurt_wagon),
    }),
    "Cities": (farmland, {name: (colour, *CLASSIC) for name, colour in (("Red", 0xe03131), ("Orange", 0xf0801a), ("Yellow", 0xf2c21a), ("Green", 0x3aa845), ("Teal", 0x14b3b0), ("Blue", 0x2f6fe8), ("Purple", 0x7d3fd6), ("Pink", 0xe0489f))}),
}


# The cities keep the plain medieval guard, like their other units.
GUARDS = {look: R.masked_guard(hat) for look, hat in (("Ottoman", R.bork), ("Seljuk", R.helmet), ("Gokturk", R.furhat), ("Hun", fur_cap), ("Timurid", plume_helmet), ("Mamluk", wide_turban), ("Mughal", flat_turban), ("GoldenHorde", lambda c: felt_hat(c, FUR)))}


def make(job):
    cup, look = job
    paint, looks = CUPS[cup]
    folder = R.ART / cup / (look or "")
    folder.mkdir(parents=True, exist_ok=True)
    if look is None:
        paint().save(folder / "Background.png")
        return
    colour, dome, *units = looks[look]
    c = rgb(colour)
    gate = R.render(trimmed(castle(c, dome), c), 1440, 0, .3)
    for side, yaw in (("Bottom", -.55), ("Top", .55)):
        for (kind, size), unit in zip(R.UNITS, units):
            turned, pitch = getattr(unit, "view", (1, .42))
            R.render(trimmed(unit(c), c), size, yaw * turned, pitch).save(folder / f"{side}{kind}.png")
        R.render(GUARDS.get(look, R.guard)(c), 140, yaw, .42).save(folder / f"{side}Guard.png")
        gate.save(folder / f"{side}Castle.png")


def sheet(cup):
    """One row per look: bottom units, top units, castle."""
    looks = CUPS[cup][1]
    out = Image.new("RGB", (2300, 330 * len(looks)), (167, 165, 115))
    for row, look in enumerate(looks):
        x, foot = 10, row * 330 + 315
        ImageDraw.Draw(out).text((1820, row * 330 + 40), look, fill="white", font_size=44)
        for side in ("Bottom", "Top"):
            for kind in ("Soldier", "Archer", "Knight", "Giant", "Guard"):
                p = Image.open(R.ART / cup / look / f"{side}{kind}.png")
                p = p.resize((round(p.width * .75), round(p.height * .75)), Image.LANCZOS)
                out.paste(p, (x, foot - p.height), p)
                x += p.width + 10
        p = Image.open(R.ART / cup / look / "BottomCastle.png").resize((480, 78), Image.LANCZOS)
        out.paste(p, (1810, foot - 78), p)
    out.save(SHEETS / f"cups-{cup}.png")


if __name__ == "__main__":
    args = sys.argv[1:]
    cups = [a for a in args if a in CUPS] or list(CUPS)
    names = [a for a in args if a not in CUPS]
    jobs = [(cup, look) for cup in cups for look in (None, *CUPS[cup][1]) if not names or look in names]
    with Pool(4) as pool: pool.map(make, jobs, 1)
    for cup in cups:
        if all((R.ART / cup / look / "TopCastle.png").exists() for look in CUPS[cup][1]): sheet(cup)

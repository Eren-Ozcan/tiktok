"""Writes the sounds of the game into Assets/Audio, made from noise and sine waves, so nothing has to be licensed.

Needs numpy and scipy. Usage: python Tools/Sounds/make.py
"""
import wave
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt

OUT = Path(__file__).resolve().parents[2] / "Assets" / "Audio"
RATE = 44100
rnd = np.random.default_rng(5)


def time(s): return np.arange(int(s * RATE)) / RATE
def fade(s, rate, attack=.002): t = time(s); return np.minimum(t / attack, 1) * np.exp(-t * rate)
def band(x, low, high): return sosfilt(butter(2, [low, high], "band", fs=RATE, output="sos"), x)
def noise(s): return rnd.uniform(-1, 1, int(s * RATE))


def tone(s, start, end=None, shape=0.):
    """A sine that slides from start to end; shape adds overtones for a brassy sound."""
    f = np.geomspace(start, end or start, int(s * RATE))
    p = 2 * np.pi * np.cumsum(f) / RATE
    return np.sin(p) + sum(shape ** k * np.sin((k + 1) * p) for k in range(1, 7) if shape)


def mix(*parts):
    """Parts are (start second, sound)."""
    out = np.zeros(max(int(at * RATE) + len(x) for at, x in parts))
    for at, x in parts: out[int(at * RATE):int(at * RATE) + len(x)] += x
    return out


def room(x, size=.03, amount=.35, tail=.5):
    """A few fading echoes make a dry sound stand in a place."""
    parts = [(0, x)] + [(size * k * 1.37 ** (k % 2), x * amount * .62 ** k) for k in range(1, 7)]
    return mix(*parts, (0, np.zeros(int(len(x) + tail * RATE))))


def drum(s=.55, f=95, hit=.35): return tone(s, f * 1.9, f * .8) * fade(s, 9) + hit * band(noise(s), 200, 1800) * fade(s, 45)


def horn(s, f, swell=.06):
    t = time(s)
    wobble = 1 + .004 * np.sin(2 * np.pi * 5.5 * t)
    p = 2 * np.pi * np.cumsum(f * wobble) / RATE
    body = sum(.62 ** k * np.sin((k + 1) * p) for k in range(9))
    return body * np.minimum(t / swell, 1) * np.minimum((s - t) / .09, 1)


def sword():
    s = .3
    ring = sum(a * tone(s, f) * fade(s, r) for f, a, r in ((2350, .5, 17), (3720, .4, 21), (5180, .3, 27), (6900, .16, 34)))
    return ring + 1.1 * band(noise(s), 1800, 8000) * fade(s, 70)


def arrow():
    s = .22
    return mix((0, band(noise(s), 900, 4200) * np.sin(np.pi * time(s) / s) ** 2), (.165, .8 * tone(.05, 420, 150) * fade(.05, 60)))


def appear(): return tone(.16, 330, 760) * fade(.16, 17, .006) + .25 * band(noise(.16), 700, 3000) * fade(.16, 40)
def fall(): return tone(.26, 210, 70) * fade(.26, 14) + .8 * band(noise(.26), 150, 1100) * fade(.26, 20)
def giant(): return room(mix((0, horn(.95, 98) * .8), (.0, horn(.95, 146.8) * .5), (.05, drum(.7, 60) * 1.6), (.42, drum(.7, 52) * 1.6)), .05)


def castle():
    s = .42
    rubble = [(at, .4 * band(noise(.08), 600, 3500) * fade(.08, 60)) for at in (.09, .16, .27)]
    return mix((0, tone(s, 130, 48) * fade(s, 11) * 1.2 + band(noise(s), 90, 900) * fade(s, 16)), *rubble)


def alarm():
    def bell(f): return sum(a * tone(.9, f * k) * fade(.9, r) for k, a, r in ((1, .6, 4), (2.01, .5, 5), (2.98, .35, 7), (4.2, .25, 10), (5.4, .15, 14)))
    return room(mix(*[(k * .3, bell(523)) for k in range(4)]), .045, .25)


def start(): return room(mix(*[(at, drum(.5, f) * a) for at, f, a in ((0, 80, .8), (.22, 80, .7), (.44, 80, .8), (.55, 95, .6), (.66, 80, 1), (.88, 62, 1.3))], (.88, horn(.9, 196) * .45), (.88, horn(.9, 293.7) * .35)), .04)


def win():
    notes = ((0, .17, 392), (.18, .17, 392), (.36, .17, 392), (.54, .5, 523.3), (1.06, .22, 440), (1.3, 1.15, 587.3))
    lead = [(at, horn(s, f, .02) * .6) for at, s, f in notes]
    low = [(at, horn(s, f / 2, .02) * .35) for at, s, f in notes] + [(1.3, horn(1.15, 392, .02) * .35), (1.3, horn(1.15, 493.9, .02) * .35)]
    return room(mix(*lead, *low, *[(at, drum(.5, 80) * .9) for at in (0, .36, .54, 1.3)]), .05)


def draw(): return room(mix((0, horn(.4, 330, .03) * .6), (.42, horn(.4, 294, .03) * .6), (.84, horn(.8, 262, .03) * .6), (.84, drum(.6, 60))), .05)
def join(): return mix((0, tone(.2, 880) * fade(.2, 20, .004)), (.07, tone(.32, 1318.5) * fade(.32, 13, .004)))


def loudest(x):
    """The loudest 50 ms, which is close to how loud a short sound seems."""
    n = int(.05 * RATE)
    return max(np.sqrt(np.mean(x[i:i + n] ** 2)) for i in range(0, max(1, len(x) - n), n // 2))


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for make in (sword, arrow, appear, fall, giant, castle, alarm, start, win, draw, join):
        x = make()
        x = x - x.mean()
        x *= .2 / loudest(x)
        x = np.tanh(x * 1.1) / 1.1  # rounds off the peaks
        x[-300:] *= np.linspace(1, 0, 300)
        with wave.open(str(OUT / (make.__name__ + ".wav")), "wb") as f:
            f.setnchannels(1)
            f.setsampwidth(2)
            f.setframerate(RATE)
            f.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
        print(f"{make.__name__}: {len(x) / RATE:.2f} s, peak {np.abs(x).max():.2f}, loudest {loudest(x):.2f}")

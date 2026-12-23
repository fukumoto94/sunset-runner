"""Generates the game's sprites and sounds. Run from the project root: python Tools/generate_art.py"""
import math, struct, wave
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

ART, SND = Path("Assets/Runner/Art"), Path("Assets/Runner/Audio")
SS = 4  # supersampling
NIGHT, DEEP = "#4a1845", "#1d0a22"
CORAL, PEACH, CYAN, TEAL = "#ff6f52", "#ffc6a3", "#4be3e0", "#149aa3"


def canvas(w, h, color=(0, 0, 0, 0)):
    im = Image.new("RGBA", (w * SS, h * SS), color)
    return im, ImageDraw.Draw(im)


def s(*v):
    return [x * SS for x in v]


def pts(*p):
    return [(x * SS, y * SS) for x, y in p]


def save(im, name):
    im.resize((im.width // SS, im.height // SS), Image.LANCZOS).save(ART / f"{name}.png")


def curve(p0, p1, p2, n=24):
    return [((1-t)**2*p0[0]+2*(1-t)*t*p1[0]+t*t*p2[0], (1-t)**2*p0[1]+2*(1-t)*t*p1[1]+t*t*p2[1])
            for t in (i/n for i in range(n+1))]


def body(d, ox=0, oy=0, k=1.0):
    r = lambda x0, y0, x1, y1: s(ox+x0*k, oy+y0*k, ox+x1*k, oy+y1*k)
    d.rounded_rectangle(r(0, 0, 80, 104), 36*k*SS, fill="#c3d3de")
    d.rounded_rectangle(r(0, 0, 66, 104), 32*k*SS, fill="#ffffff")
    d.rounded_rectangle(r(26, 20, 84, 52), 16*k*SS, fill=DEEP)
    d.rounded_rectangle(r(54, 27, 72, 35), 4*k*SS, fill=CYAN)


im, d = canvas(88, 106); body(d, 2, 1); save(im, "player_body")
im, d = canvas(28, 34); d.rounded_rectangle(s(2, -10, 26, 33), 8*SS, fill=DEEP); save(im, "player_leg")
im, d = canvas(84, 56)
d.polygon(pts(*curve((83, 2), (40, -2), (2, 30)), *curve((2, 30), (34, 34), (83, 44))), fill=CORAL)
d.polygon(pts(*curve((2, 30), (34, 34), (83, 44)), *curve((83, 32), (40, 28), (2, 30))), fill="#d9482f")
save(im, "player_cape")

im, d = canvas(128, 128, NIGHT)
d.rectangle(s(0, 0, 128, 18), fill=CORAL); d.rectangle(s(0, 18, 128, 24), fill="#a63352")
save(im, "ground")
im, d = canvas(128, 128)
d.rounded_rectangle(s(0, 0, 128, 128), 10*SS, fill="#8f2a55"); d.rectangle(s(0, 14, 128, 24), fill="#b9405f")
d.rounded_rectangle(s(0, 0, 128, 18), 8*SS, fill=PEACH); d.rectangle(s(116, 18, 128, 118), fill="#6d1d45")
save(im, "block")
im, d = canvas(70, 76)
d.polygon(pts((3, 76), (35, 3), (67, 76)), fill="#fff1d6"); d.polygon(pts((35, 3), (67, 76), (42, 76)), fill="#e58f7c")
save(im, "spike")
im, d = canvas(56, 72)
d.polygon(pts((28, 1), (28, 71), (1, 36)), fill=CYAN); d.polygon(pts((28, 1), (55, 36), (28, 71)), fill=TEAL)
d.polygon(pts((28, 1), (28, 26), (11, 36), (1, 36)), fill="#b4f8f6"); save(im, "crystal")
im, d = canvas(32, 32); d.ellipse(s(1, 1, 31, 31), fill="white"); save(im, "dot")
im, d = canvas(512, 512); d.ellipse(s(2, 2, 510, 510), fill="#fff1d6"); save(im, "sun")

top, low = np.array([255, 111, 82]), np.array([255, 198, 163])
g = np.linspace(0, 1, 256)[:, None]
sky = np.repeat((top + (low - top) * g)[:, None, :], 8, axis=1).round().astype(np.uint8)
Image.fromarray(sky, "RGB").save(ART / "sky.png")

# Hills repeat every 2048 px because each wave completes a whole number of cycles.
for name, color, amp, waves in [("hills_far", "#fba488", 60, (2, 5)), ("hills_mid", "#ea7272", 64, (3, 7)), ("hills_near", "#b9405f", 50, (4, 9))]:
    im = Image.new("RGB", (2048, 512), color).convert("RGBA")
    big = Image.new("L", (4096, 1024)); bd = ImageDraw.Draw(big)
    line = [(x, 2 * (150 - amp * (math.sin(2*math.pi*waves[0]*x/4096) + .5*math.sin(2*math.pi*waves[1]*x/4096 + 1)))) for x in range(0, 4097, 4)]
    bd.polygon([(0, 1024), *line, (4096, 1024)], fill=255)
    im.putalpha(big.resize(im.size, Image.LANCZOS)); im.save(ART / f"{name}.png")

im = Image.new("RGBA", (512*SS, 512*SS)); im.paste(Image.fromarray(sky, "RGB").resize(im.size), (0, 0)); d = ImageDraw.Draw(im)
d.ellipse(s(170, 70, 470, 370), fill="#fff1d6"); d.rectangle(s(0, 400, 512, 512), fill=NIGHT); d.rectangle(s(0, 400, 512, 424), fill=CORAL)
d.polygon(pts(*curve((150, 230), (90, 235), (40, 300)), *curve((40, 300), (90, 300), (150, 310))), fill=CORAL)
d.rounded_rectangle(s(168, 330, 208, 402), 12*SS, fill=DEEP); d.rounded_rectangle(s(236, 330, 276, 402), 12*SS, fill=DEEP)
body(d, 140, 150, 2.1); im.convert("RGB").resize((512, 512), Image.LANCZOS).save(ART / "icon.png")

RATE = 44100


def sound(name, seconds, fn, volume):
    t = np.arange(int(RATE * seconds)) / RATE
    a = fn(t, t / seconds) * np.minimum(1, t / .004) * np.minimum(1, (seconds - t) / .01)
    data = (np.clip(a * volume, -1, 1) * 32767).astype("<i2").tobytes()
    with wave.open(str(SND / f"{name}.wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(data)


sweep = lambda t, a, b: np.sin(2*np.pi*np.cumsum(a + (b - a) * t / t[-1]) / RATE)
rng = np.random.default_rng(7)
sound("jump", .16, lambda t, p: sweep(t, 330, 720) * (1 - p) ** 1.5, .45)
sound("land", .09, lambda t, p: sweep(t, 170, 70) * (1 - p) ** 2, .6)
sound("crystal", .28, lambda t, p: (np.sin(2*np.pi*np.where(t < .06, 988, 1319)*t) + .3*np.sin(2*np.pi*np.where(t < .06, 1976, 2638)*t)) * (1 - p) ** 2, .3)
sound("crash", .45, lambda t, p: (sweep(t, 220, 45) + .6*np.convolve(rng.uniform(-1, 1, t.size), np.ones(12)/12, "same")) * (1 - p) ** 2, .6)

"""까마귀 인트로의 뒷부분(전깃줄에서 날아오르는 까마귀, 시신 옆으로 떨어지는 깃털, 감식반 책상의 쟁반)를 320x180 흑백 점 무늬 칸으로 그린다. 실행은 make.py로 한다."""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from dots import H, W, capd, ell, fade, fbm, out, rbox, ss

FONT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Fonts", "Galmuri11.ttf")
yy, xx = np.mgrid[0:H, 0:W].astype(float)


def crow(x, y, cx, cy, s, look=0., bob=0., face=1):
    """앉아 있는 까마귀 한 마리의 거리. face가 1이면 왼쪽, -1이면 오른쪽을 본다. look만큼 고개를 숙인다."""
    X = (x - cx) / s * face; Y = (y - cy) / s - bob
    a = -.5; bx = X * np.cos(a) - Y * np.sin(a); by = X * np.sin(a) + Y * np.cos(a)
    d = ell(bx, by, 0, 0, 9, 4.8)
    hx, hy = -8.5 + 1.5 * look, -7.5 + 3.0 * look
    d = np.minimum(d, capd(X, Y, (-4, -3), (hx + 1, hy + 1)) - 3.2)
    d = np.minimum(d, ell(X, Y, hx, hy, 3.8, 3.0))
    d = np.minimum(d, capd(X, Y, (hx - 1.5, hy + 1.2), (hx + 1.5, hy + 4.5)) - 1.8)
    tip = (hx - 8, hy + 1.4 + 3.5 * look)
    d = np.minimum(d, capd(X, Y, (hx - 3, hy + .2), ((hx - 3 + tip[0]) / 2, (hy + .2 + tip[1]) / 2)) - 1.5)
    d = np.minimum(d, capd(X, Y, ((hx - 3 + tip[0]) / 2, (hy + .2 + tip[1]) / 2), tip) - .7)
    d = np.minimum(d, capd(X, Y, (6, 3.5), (11, 7.5)) - 2.3)
    d = np.minimum(d, capd(X, Y, (10, 7), (14.5, 10.5)) - 2.1)
    for lx in (-1.5, 1.2):
        d = np.minimum(d, capd(X, Y, (lx, 3.5), (lx - .5, 8.5)) - .6)
    return d * s


# ---- 전깃줄에서 날아오르는 까마귀 ----
def flyer(X, Y, cx, cy, s, flap, face=1):
    """옆에서 본, 날아오르는 까마귀의 거리. flap은 -1..1로 날개의 높이, face가 1이면 오른쪽을 본다."""
    Xl = (X - cx) / s * face; Yl = (Y - cy) / s
    r = -.35; bx = Xl * np.cos(r) - Yl * np.sin(r); by = Xl * np.sin(r) + Yl * np.cos(r)
    d = ell(bx, by, 0, 0, 9, 4.2)
    d = np.minimum(d, ell(Xl, Yl, 9.5, -4.5, 3.6, 2.9))
    d = np.minimum(d, capd(Xl, Yl, (12, -4.3), (15.5, -3.6)) - 1.4)
    d = np.minimum(d, capd(Xl, Yl, (15.5, -3.6), (18.5, -2.6)) - .6)
    d = np.minimum(d, capd(Xl, Yl, (-7, 2.5), (-15, 5.5)) - 2.3)
    mid = (-1, -2 - 10 * flap); tip = (-8, -2 - 19 * flap)
    d = np.minimum(d, capd(Xl, Yl, (2, -1), mid) - 3.4)
    d = np.minimum(d, capd(Xl, Yl, mid, tip) - 2.4)
    for k in range(4):
        d = np.minimum(d, capd(Xl, Yl, tip, (tip[0] - 3 - k * 1.6, tip[1] + (k - 1.5) * 2.4 - 2 * flap)) - .9)
    return d * s


def feather(X, Y, cx, cy, a, s=1.):
    """깃털 하나의 밝기 덮개. 안쪽은 1, 바깥은 0이다."""
    c, si = np.cos(a), np.sin(a)
    u = ((X - cx) * c + (Y - cy) * si) / s; v = (-(X - cx) * si + (Y - cy) * c) / s
    w = 4.2 * np.sqrt(np.clip(1 - (u / 15) ** 2, 0, 1)) * (1 - .25 * (u > 0) * u / 15)
    vane = (np.abs(v) < w) & (u > -15) & (u < 15)
    barb = np.sin((u + np.abs(v) * 1.2) * 1.6) > -.3
    shaft = (np.abs(v) < .55) & (u > -19) & (u < 15)
    return (vane & barb) | shaft


BIRDS = [(92, 1.25, 1, 0.), (124, 1.1, 1, 2.), (150, 1.35, -1, 4.), (196, 1.2, 1, 1.), (233, 1.4, 1, 3.), (270, 1.15, -1, 5.)]
WIRE_Y, WIRE_K = 78, 14


def wire(x):
    """위쪽 전깃줄이 x에서 처진 높이."""
    return WIRE_Y + WIRE_K * ((x - 190) / 100) ** 2


def sky(X, Y, f):
    """달과 구름이 있는 밤하늘의 밝기."""
    I = .16 + .22 * ss(180, 0, Y) + .2 * ss(.45, .8, fbm(X * .012 + f * .01, Y * .03, 5))
    m = np.hypot(X - 252, Y - 40)
    I = np.where(m < 17, .95 - .2 * ss(.5, .7, fbm(X * .15, Y * .15, 3)), I)
    return I + .25 * np.exp(-(m / 40) ** 2)


TAKEOFF = 12


def shotWireTakeoff():
    n = 48; res = []
    for f in range(n):
        X = xx - f * .15; Y = yy
        I = sky(X, Y, f)
        for y0, k in ((78, 14), (96, 12)):
            I = np.where((np.abs(Y - (y0 + k * ((X - 190) / 100) ** 2)) < .7) & (X > 34), .03, I)
        I = np.where((np.abs(X - 34) < 4) & (Y > 40), .02, I)
        I = np.where(rbox(X, Y, 34, 62, 26, 2, 1) < 0, .02, I)
        for bx, sc, fc, p in BIRDS:
            sc = sc * .8
            if bx == 196 and f >= TAKEOFF:
                t = f - TAKEOFF; up = t / 30
                c = flyer(X, Y, bx + 70 * up ** 1.3, wire(bx) - 9 * sc - 90 * up ** 1.2, sc * (1 + .4 * up), np.sin(t * 1.2 + 1))
            else:
                look = float(ss(.6, .95, np.sin(f * .13 + p))) if bx != 196 else float(ss(2, 8, f))
                bob = .4 * np.sin(f * .5 + p) * (np.sin(f * .21 + p) > .4)
                if bx in (150, 233) and f > TAKEOFF:
                    look = float(ss(TAKEOFF, TAKEOFF + 4, f)) * .3; bob = .8 * float(np.sin(f * 1.5) > 0) * (f < TAKEOFF + 6)
                c = crow(X, Y, bx, wire(bx) - 8.2 * sc, sc, look, bob, fc)
            I = np.where(c < 0, .015, I)
        if f >= TAKEOFF + 2:
            t = f - TAKEOFF - 2
            fx = 198 + 6 * np.sin(t * .11) + f * .15; fy = wire(196) - 8 + t * .55
            I = np.where(feather(xx, yy, fx, fy, .4 * np.sin(t * .11) + .25, .7), .02, I)
        I = np.where(Y > 160 + 6 * fbm(X * .03, np.zeros_like(X), 3), .02, I)
        res.append(out(I * fade(f, n, 3, 0)))
    return res


# ---- 시신 옆으로 떨어지는 깃털 ----
GROUND = 300


def shotFeatherFall():
    """하늘에서 땅까지 세로로 긴 장면을 깃털을 따라 내려가며 그린다. 세로 좌표 GROUND가 강 건너편 땅의 높이다."""
    n = 108; res = []
    for f in range(n):
        k = float(ss(0, 92, f))
        fy = 70 + 346 * (k * .85 + .15 * k * k)
        sway = 1 - float(ss(80, 92, f))
        fx = 176 + 34 * np.sin(f * .1) * sway - 66 * k
        cam = min(fy, 352) + 8 * (1 - k)
        X = xx; Y = yy - 90 + cam
        I = sky(X, Y + 20, f)
        far = Y > GROUND + 3 * fbm(X * .04, np.zeros_like(X) + 3, 2)
        I = np.where(far, .06, I)
        r = np.random.default_rng(4)
        for _ in range(30):
            lx, ly = r.random() * 340 - 10, GROUND - 6 + r.random() * 6
            I = np.where((np.abs(X - lx) < .8) & (np.abs(Y - ly) < .8), .9, I)
        river = (Y > GROUND + 5) & (Y < GROUND + 34)
        I = np.where(river, .12 + .12 * (np.sin(Y * 1.6 + X * .02 + f * .3) > .6), I)
        ground = Y >= GROUND + 34 + 3 * np.sin(X * .04)
        land = float(ss(66, 94, f)); lx_, ly_ = 214 + 18 * np.sin(f * .06) * (1 - land) - 78 * land, 396 + 4 * np.sin(f * .09) + 14 * land
        spot = np.exp(-((X - lx_) / 66) ** 2 - ((Y - ly_) / 22) ** 2)
        g = (.18 + .18 * fbm(X * .15, Y * .3, 3)) * (.5 + 2.2 * spot)
        I = np.where(ground, g, I)
        lump = np.minimum(ell(X, Y, 226, 398, 64, 13), ell(X, Y, 168, 394, 14, 10))
        lump = np.minimum(lump, ell(X, Y, 266, 392, 18, 9))
        sheet = (.5 + .2 * np.sin(X * .3 + fbm(X * .08, Y * .2) * 5)) * (.5 + 1.2 * spot)
        I = np.where(lump < 0, sheet, I)
        I = np.where((lump < 0) & (lump > -1.2) & (Y > 398), .1, I)
        t = (X + 10) / 340; ty = GROUND + 46 + 8 * t + 10 * 4 * t * (1 - t) + .9 * np.sin(X * .2 + f * .5)
        I = np.where(np.abs(Y - ty) < 1.4, np.where(((X + 300) // 7) % 2 == 0, .95, .1), I)
        fm = feather(X, Y, fx, fy, (.5 * np.sin(f * .1 + .6) + .25) * sway + .1 * (1 - sway), 1.2)
        if k > .98:
            I = np.where(feather(X, Y, fx + 2, fy + 2.5, .1, 1.2) & ~fm & ground, I * .45, I)
        I = np.where(fm, .02, I)
        I = np.where(fm & (feather(X + 1, Y + 1, fx, fy, (.5 * np.sin(f * .1 + .6) + .25) * sway + .1 * (1 - sway), 1.2) == 0) & (Y > GROUND), .4, I)
        res.append(out(I * fade(f, n, 0, 5)))
    return res


# ---- 감식반 책상의 쟁반 ----
def mech_eye(X, Y, cx, cy, R, f):
    """위에서 본 기계눈의 밝기와 안쪽 덮개를 돌려준다."""
    dx, dy = X - cx, Y - cy; rr = np.hypot(dx, dy)
    z = np.sqrt(np.clip(R * R - rr ** 2, 0, None)) / R
    lx, ly, lz = -.45 + .1 * np.sin(f * .05), -.55, .7
    lam = np.clip((dx / R * lx + dy / R * ly + z * lz) / np.sqrt(lx * lx + ly * ly + lz * lz), 0, 1)
    I = .16 + .66 * lam
    I = np.where(np.abs(rr - R * .8) < .6, I * .35, I)
    iris = rr < R * .53
    blades = ((np.arctan2(dy, dx) * 8 / (2 * np.pi) + rr * .12) % 1) < .5
    I = np.where(iris, np.where(blades, .32, .5) * (.5 + .6 * lam), I)
    I = np.where(np.abs(rr - R * .53) < .7, .85 * lam + .1, I)
    I = np.where(rr < R * .2, 0., I)
    I = np.where(ell(X, Y, cx - R * .33, cy - R * .38, R * .13 + .8, R * .07 + .6) < 0, 1., I)
    return I, rr < R


DIGITS = None


def digit(X, Y, x0, y0, k):
    """쟁반 번호표의 숫자 k를 점으로 찍은 덮개."""
    global DIGITS
    if DIGITS is None:
        DIGITS = []
        for d in range(10):
            img = Image.new("L", (8, 13), 0); dr = ImageDraw.Draw(img); dr.fontmode = "1"
            dr.text((1, 0), str(d), font=ImageFont.truetype(FONT, 12), fill=255)
            DIGITS.append(np.array(img) > 127)
    g = DIGITS[k]; ix = (X - x0).astype(int); iy = (Y - y0).astype(int)
    m = (ix >= 0) & (ix < 8) & (iy >= 0) & (iy < 13)
    return m & g[np.clip(iy, 0, 12), np.clip(ix, 0, 7)]


def shotTrays():
    n = 108; res = []; gap = 96
    for f in range(n):
        pan = float(ss(0, 84, f)); camx = 160 + pan * gap * 6; s = 1. + .35 * float(ss(70, 104, f))
        X = (xx - 160) / s + camx; Y = (yy - 92) / s + 92
        I = .1 + .06 * fbm(X * .03, Y * .03, 4)
        lamp = .35 + .9 * np.exp(-((X - camx) ** 2 + ((Y - 92) * 1.6) ** 2) / 120 ** 2)
        for k in range(7):
            tx = 160 + k * gap
            tray = rbox(X, Y, tx, 92, 38, 30, 6)
            I = np.where(tray < 0, .46 + .1 * ss(-6, 0, tray), I)
            I = np.where((tray < -3) & (tray > -4.2), .22, I)
            I = np.where(np.abs(tray) < .8, .82, I)
            I = np.where((tray > .8) & (tray < 3.5) & (Y > 92), .03, I)
            tag = rbox(X, Y, tx + 26, 62, 7, 8, 1)
            I = np.where(tag < 0, .9, I)
            I = np.where(digit(X, Y, tx + 23, 55, k + 1), .02, I)
            e, inside = mech_eye(X, Y, tx - 2, 96, 15, f)
            I = np.where(inside, e, I)
            I = np.where((np.hypot(X - tx + 2 - 4, Y - 96 - 5) < 17) & ~inside & (tray < -4), I * .55, I)
        res.append(out(I * lamp * fade(f, n, 4, 8)))
    return res

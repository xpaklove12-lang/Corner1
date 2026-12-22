"""까마귀 사건 기사들이 점점 빠르게 쏟아지는 몽타주를 320x180 흑백 점 무늬 칸으로 그린다. 실행은 make.py로 한다."""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from dots import H, W, ell, fbm, out, rbox, ss

FONT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Fonts", "Galmuri11.ttf")
yy, xx = np.mgrid[0:H, 0:W].astype(float)

# 기사 제목 초안. 앞에서부터 차례로 크게 나오고, 쏟아지는 구간에서는 섞어 쓴다.
HEADLINES = [
    "강변서 실종자 숨진 채 발견",
    "시신에서 두 눈 사라져",
    "두 번째 시신 발견… 같은 수법",
    "경찰, 연쇄 범행 가능성 수사",
    "눈을 먹는\n연쇄살인마.\n일명 '까마귀'",
    "'까마귀' 세 번째 피해자",
    "'까마귀' 네 번째 피해자… 수사 난항",
    "실종 신고 잇따라… 시민 불안",
    "'까마귀' 다섯 번째 범행",
    "'까마귀' 여섯 번째 피해자",
]
LAST = "'까마귀' 일곱 번째 피해자 발견"
PHOTOS = ("tape", "sheet", "river", "car")


def text_mask(text, width, scale=1):
    """제목 글을 width 안에서 줄을 바꿔 점으로 찍은 덮개를 만든다. 글 안의 \n에서는 반드시 줄을 바꾼다."""
    font = ImageFont.truetype(FONT, 12)
    lines = []
    for part in text.split("\n"):
        line = ""
        for word in part.split(" "):
            test = (line + " " + word).strip()
            if font.getlength(test) * scale > width and line:
                lines.append(line); line = word
            else:
                line = test
        lines.append(line)
    img = Image.new("L", (int(width / scale) + 2, 14 * len(lines)), 0); d = ImageDraw.Draw(img); d.fontmode = "1"
    for i, l in enumerate(lines):
        d.text((0, i * 14), l, font=font, fill=255)
    m = np.array(img) > 127
    return np.kron(m, np.ones((scale, scale), bool)) if scale > 1 else m


def photo(kind, w, h, seed):
    """기사 사진 한 장의 밝기를 만든다."""
    v, u = np.mgrid[0:h, 0:w].astype(float)
    r = np.random.default_rng(seed)
    if kind == "tape":
        I = .22 + .1 * fbm(u * .1 + seed, v * .1, 3); I = np.where(v > h * .55, .12, I)
        ty = h * .45 + (u - w / 2) * .15
        I = np.where(np.abs(v - ty) < 1.6, np.where((u // 4) % 2 == 0, .95, .1), I)
        for ox in (w * .3, w * .7):
            I = np.where(np.minimum(np.hypot(u - ox, v - h * .38) - 2.4, rbox(u, v, ox, h * .62, 3, 7, 1)) < 0, .02, I)
    elif kind == "sheet":
        I = .14 + .1 * fbm(u * .2 + seed, v * .2, 3)
        lump = ell(u, v, w * .55, h * .62, w * .32, h * .14)
        I = np.where(lump < 0, .7 + .12 * np.sin(u * .6), I)
        I = I * (.5 + .9 * np.exp(-((u - w * .5) ** 2 + (v - h * .6) ** 2) / (w * .4) ** 2))
    elif kind == "river":
        I = .3 + .1 * fbm(u * .05 + seed, v * .1, 3)
        I = np.where(v > h * .45, .08, I)
        I = np.where((v > h * .5) & (v < h * .75), .2 + .2 * (np.sin(v * 2 + u * .1) > .6), I)
        for lx in r.random(8) * w:
            I = np.where((np.abs(u - lx) < .8) & (np.abs(v - h * .44) < .8), .95, I)
    else:
        I = .3 + .08 * fbm(u * .1 + seed, v * .1, 3); I = np.where(v > h * .7, .15, I)
        car = np.minimum(rbox(u, v, w * .5, h * .62, w * .32, h * .12, 2), rbox(u, v, w * .48, h * .45, w * .18, h * .09, 2))
        I = np.where(car < 0, .03, I)
        I = np.where(rbox(u, v, w * .48, h * .34, 4, 1.4, .5) < 0, .95, I)
    I = np.where((u < 1) | (v < 1) | (u > w - 2) | (v > h - 2), .02, I)
    return I


def article(text, seed, big=False):
    """제목, 사진, 본문 줄로 된 신문 기사 한 장의 밝기를 만든다."""
    r = np.random.default_rng(seed)
    w, h = (236, 150) if big else (150, 104)
    v, u = np.mgrid[0:h, 0:w].astype(float)
    I = .97 + .03 * (fbm(u * .2 + seed, v * .2, 2) - .5)
    I = np.where((u < 1) | (v < 1) | (u > w - 2) | (v > h - 2), .55, I)
    I = np.where((np.abs(v - 5) < 1) & (u > 6) & (u < w - 6), .1, I)
    I = np.where((np.abs(v - 9) < .5) & (u > 6) & (u < w - 6), .35, I)
    t = text_mask(text, w - 14, 2 if big else 1)
    th, tw = t.shape
    I[13:13 + th, 7:7 + tw] = np.where(t, .03, I[13:13 + th, 7:7 + tw])
    top = 13 + th + 5
    pw, ph = int(w * .48), h - top - 7
    if ph > 16:
        I[top:top + ph, 7:7 + pw] = photo(PHOTOS[r.integers(len(PHOTOS))], pw, ph, seed)
    x0 = 7 + pw + 6 if ph > 16 else 7
    rows = np.arange(top + 1, h - 6, 4)
    for k, y in enumerate(rows):
        end = w - 7 - (r.random() * 30 if k == len(rows) - 1 else 0)
        I[y, x0:int(end)] = np.where((np.arange(x0, int(end)) // 5) % 7 != 6, .4, I[y, x0:int(end)])
    return I


def missing(seed):
    """"실종" 글과 인물 사진이 있는 실종자 전단 한 장의 밝기를 만든다."""
    w, h = 84, 116
    v, u = np.mgrid[0:h, 0:w].astype(float)
    I = .97 + .03 * (fbm(u * .2 + seed, v * .2, 2) - .5)
    I = np.where((u < 1) | (v < 1) | (u > w - 2) | (v > h - 2), .55, I)
    t = text_mask("실종", w, 2); th, tw = t.shape
    x = (w - 24 * 2) // 2
    I[6:6 + th, x:x + tw] = np.where(t[:, :min(tw, w - x)], .03, I[6:6 + th, x:x + tw])
    px, py, pw, ph = 16, 36, 52, 50
    face = .62 + .06 * fbm(u * .1 + seed, v * .1, 2)
    head = ell(u, v, w / 2, py + 20, 9 + seed % 3, 11)
    face = np.where(head < 0, .25, face)
    face = np.where(rbox(u, v, w / 2, py + ph + 6, 18, 16, 8) < 0, .2, face)
    box = (u >= px) & (u < px + pw) & (v >= py) & (v < py + ph)
    I = np.where(box, face, I)
    I = np.where(box & ((u == px) | (u == px + pw - 1) | (v == py) | (v == py + ph - 1)), .05, I)
    for y in range(92, 110, 4):
        I[y, 12:w - 12] = .4
    return I


def place(I, card, cx, cy, rot, sc, Z, cam, shadow=True):
    """기사 한 장을 화면에 놓는다. cx,cy는 세계 좌표, rot는 기울기, sc는 크기, Z와 cam은 카메라 배율과 위치다."""
    h, w = card.shape
    c, s = np.cos(rot), np.sin(rot)
    S = Z * sc
    corners = [(-w / 2, -h / 2), (w / 2, -h / 2), (-w / 2, h / 2), (w / 2, h / 2)]
    pts = [((cx + (a * c - b * s) * sc - cam[0]) * Z + 160, (cy + (a * s + b * c) * sc - cam[1]) * Z + 90) for a, b in corners]
    x0 = max(0, int(min(p[0] for p in pts)) - 4); x1 = min(W, int(max(p[0] for p in pts)) + 6)
    y0 = max(0, int(min(p[1] for p in pts)) - 4); y1 = min(H, int(max(p[1] for p in pts)) + 6)
    if x0 >= x1 or y0 >= y1:
        return
    X = xx[y0:y1, x0:x1]; Y = yy[y0:y1, x0:x1]
    for off, is_shadow in (((3, 4), True), ((0, 0), False)) if shadow else (((0, 0), False),):
        dx = (X - off[0] - 160) / S + (cam[0] - cx) / sc; dy = (Y - off[1] - 90) / S + (cam[1] - cy) / sc
        lu = dx * c + dy * s + w / 2; lv = -dx * s + dy * c + h / 2
        inside = (lu >= 0) & (lu < w) & (lv >= 0) & (lv < h)
        sub = I[y0:y1, x0:x1]
        if is_shadow:
            sub[inside] *= .35
        else:
            sub[inside] = card[lv[inside].astype(int), lu[inside].astype(int)]


def schedule():
    """기사가 나오는 칸, 위치, 기울기, 크기를 정한다. 앞쪽은 천천히, 뒤로 갈수록 빠르게 쏟아진다."""
    r = np.random.default_rng(77); ev = []
    ev.append((6, ("a", 0), 160, 90, 0., 1.))
    # 별명이 붙는 기사는 크게 똑바로 놓고, 쏟아지기 전까지 아무것도 덮지 않게 오래 둔다.
    slots = [(44, 1, 108, 60, 0.), (64, 2, 214, 116, 0.), (82, 3, 120, 126, 0.), (98, ("m", 0), 236, 52, -.1),
             (112, 4, 160, 90, 0.)]
    for f, k, x, y, rot in slots:
        ev.append((f, ("a", k) if isinstance(k, int) else k, x, y, rot, 1.))
    # 쏟아지는 구간은 한 번에 한 장씩, 화면 가장자리 쪽으로 성기게 놓는다.
    f = 166.; gap = 9.
    while f < 236:
        k = ("m", int(r.integers(9))) if r.random() < .22 else ("a", int(r.integers(len(HEADLINES))) + 100 * int(r.integers(1, 9)))
        spread = 1 + (f - 166) / 70 * .6
        ev.append((int(f), k, 160 + (r.random() - .5) * 320 * spread, 90 + (r.random() - .5) * 180 * spread, (r.random() - .5) * .5, .9 + r.random() * .3))
        f += gap; gap = max(4.5, gap * .9)
    ev.append((240, ("last", 0), 160, 90, 0., 1.))
    return ev


def zoom(f):
    """칸 f의 카메라 배율. 기사가 쏟아지는 동안 멀어지고, 마지막 기사에서 처음 배율로 돌아온다."""
    return 1 - .3 * float(ss(164, 236, f))


def shotHeadlines():
    n = 276; ev = schedule(); cards = {}
    for _, k, *_ in ev:
        if k in cards:
            continue
        if k[0] == "m":
            cards[k] = missing(k[1])
        elif k[0] == "last":
            cards[k] = article(LAST, 7, True)
        else:
            cards[k] = article(HEADLINES[k[1] % 100], k[1] + 3, k in (("a", 0), ("a", 4)))
    res = []
    for f in range(n):
        Z = zoom(f); cam = (160 + 6 * np.sin(f * .02), 90 + 4 * np.sin(f * .03))
        shake = 0
        for fs, k, *_ in ev:
            if 0 <= f - fs < 2 and (fs < 166 or k[0] == "last"):
                shake = 2 if k[0] == "last" else 1
        if shake:
            cam = (cam[0] + shake * (1 if f % 2 else -1), cam[1] + shake * .5)
        I = .05 + .04 * fbm(xx * .02, yy * .02, 3)
        last = None
        for fs, k, x, y, rot, sc in ev:
            if f < fs:
                continue
            age = f - fs; slam = 1 + .45 * (1 - float(ss(0, 3, age)))
            if k[0] == "last":
                last = (k, x, y, rot, sc * slam)
                continue
            place(I, cards[k], x, y, rot, sc * slam, Z, cam)
        if last:
            I *= .35 + .65 * (1 - float(ss(240, 246, f)))
            k, x, y, rot, sc = last
            place(I, cards[k], x, y, rot, sc, 1., (160, 90))
        a = min(1., f / 6) * min(1., max(0., (n - 1 - f) / 5))
        res.append(out(I * a))
    return res

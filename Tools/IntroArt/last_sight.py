"""이름을 맞힌 뒤 눈 안에 펼쳐지는 죽기 직전의 시야를 흑백 도트로 그린다. 기억 그림과 같은 크기로, 여섯 칸을 가로로 이어 저장한다.

리포 루트에서 실행한다 (uv 필요):
    uv run --no-project --with pillow --with numpy python Tools/IntroArt/last_sight.py
7번 눈의 판마다 나오는 기억(SMALLS)은 판독기에 남는 작은 그림도 저장한다.
Assets/Arts/Memory에 저장한다. 다른 폴더에 만들기: --out 폴더. 칸들을 모아 보기: --preview 파일
천장(Bell, Train)은 두 눈이 같은 그림을 쓴다. 같은 곳에 갇혀 있었다는 뜻이다.
"""
import argparse
import os

import numpy as np
from PIL import Image

from dots import capd, ell, fbm, rbox, ss
from memories import FRAMES, fist, glow, lens, open_hand, put, scar, x, y

TAU = 2 * np.pi
# 천장 널빤지 사이의 틈. 소실점(80, -70)에서 아래로 벌어진다.
GAPS = (-2.35, -1.4, -.5, .45, 1.35, 2.3)


def boards(px=x, py=y):
    """올려다본 천장 널빤지의 밝기와, 가장 가까운 틈까지의 거리, 틈 번호를 구한다."""
    spread = (py + 70) / 150
    away = np.stack([np.abs(px - 80 - g * 30 * spread) / spread for g in GAPS])
    grain = fbm((px - 80) / spread * .32, py * .025, 3)
    I = .13 + .26 * ss(.42, .68, grain)
    return I, away.min(0), away.argmin(0)


def beams(I, light=0):
    """천장을 가로지르는 들보 두 개를 얹는다. light는 아래 모서리에 걸리는 빛이다."""
    for by, h in ((44, 8), (118, 11)):
        d = np.abs(y - by - (x - 80) * .03) - h
        I = np.where(d < 1.6, 0, I)
        I = np.where(d < 0, .1 + .12 * fbm(x * .06, y * .5, 2), I)
        I = np.where(np.abs(d + 1) < .9, np.where(y > by, .5 + light, .2), I)
    return I


def floor(t):
    """젖은 흙바닥에 고인 기름. 바닥에 모로 누워 가까이 본 모습이다."""
    I = np.where(y < 58, .03 + .1 * (np.abs((x + 6) % 27 - 13) < 12) * fbm(x * .2, y * .04, 2), 0)
    mud = fbm(x * .07, y * .16, 4)
    I = np.where(y >= 58, (.05 + .5 * ss(.42, .72, mud)) * (.45 + .55 * ss(58, 130, y)), I)
    I = np.where(np.abs(y - 58) < .9, .45, I)
    # 벽에 기대어 놓인 기름통
    lid = ell(x, y, 114, 26, 19, 5)
    can = np.minimum.reduce([lid, rbox(x, y, 114, 46, 19, 20, 1), ell(x, y, 114, 66, 19, 5)])
    I = put(I, can, .14 + .5 * np.exp(-((x - 104) / 4) ** 2), 2.2)
    for cy in (40, 54):
        rib = ell(x, y, 114, cy, 19, 5)
        I = np.where((np.abs(rib) < .9) & (y > cy), .9, I)
    I = np.where(np.abs(can + .6) < 1, .95, I)
    I = np.where(lid < 0, .4, I)
    I = np.where(np.abs(lid) < .9, .95, I)
    I = np.where(ell(x, y, 121, 26, 3.5, 1.6) < 0, 0, I)
    # 통에서 새어 나온 방울
    drop = 70 + 20 * ((t * 2) % 1)
    I = np.where(capd(x, y, (107, 70), (107, 84)) < 1, .75, I)
    I = np.where(ell(x, y, 107, drop, 2, 3) < 0, .97, I)
    # 번들거리는 웅덩이
    edge = ell(x, y, 82, 103, 52, 19) + 9 * (fbm(x * .06, y * .09, 3) - .5)
    I = np.where(edge < 2, .03, I)
    I = np.where(np.abs(edge) < 1, .9, I)
    swirl = np.sin(edge * .85 + 3 * fbm(x * .04 + .3 * np.sin(t * TAU), y * .08, 3) - t * TAU)
    I = np.where((edge < -2.5) & (swirl > .72), .8 * glow(92, 98, 44, 18) + .1, I)
    ring = np.abs(np.hypot((x - 107) / 2.6, y - 95) - 2 - 5 * ((t * 2 + .3) % 1))
    return np.where((ring < .7) & (edge < -1), .95, I)


def ceiling(t, train):
    """어둠 속에서 올려다본 천장. train이면 틈으로 기차 불빛이 지나가고, 아니면 종소리에 먼지가 떨어진다."""
    # 종이 울릴 때마다 천장이 조금 떤다.
    shake = 0 if train else .9 * np.sin(t * TAU * 3) * (1 - t)
    I, gap, which = boards(x + shake, y)
    width = 1.5 + .6 * (which % 2)
    if not train:
        I = I * (.2 + .5 * glow(80, 70, 66, 70))
        I = np.where(gap < width, .62, np.where(gap < width + 1.6, 0, I))
        I = beams(I, .4)
        rng = np.random.default_rng(4)
        for k in range(26):
            g = GAPS[k % len(GAPS)]
            sy = rng.uniform(0, 60)
            fall = (rng.random() + t) % 1
            py = sy + fall * 85
            px = 80 + g * 30 * (sy + 70) / 150 + rng.uniform(-3, 3) + 2 * np.sin(fall * 5 + k)
            I = np.where(ell(x, y, px, py, 1.3 + fall * .9, 1.6 + fall * 1.2) < 0, 1 - .3 * fall, I)
        # 틈에서 쏟아지는 고운 먼지 줄기
        for k in (1, 3, 4):
            cx = 80 + GAPS[k] * 30 * (y + 70) / 150
            haze = np.exp(-((x - cx) / (3 + y * .06)) ** 2) * ss(20, 60, y) * (1 - ss(100, 150, y))
            I = I + .42 * haze * (fbm(x * .3, y * .12 - t * 6, 2) > .5)
        return I
    # 차창 불빛이 왼쪽에서 오른쪽으로 줄지어 지나간다.
    lit = np.stack([ss(-.35, .1, np.sin((i / 2 - t) * TAU)) for i in range(len(GAPS))])[which]
    windows = (np.sin((y * .045 + which * .5 - t * 2) * TAU / 2) > -.55)
    I = I * (.3 + .5 * lit)
    I = np.where(gap < width + 6, I + .55 * lit * np.exp(-((gap - width) / 3.2) ** 2), I)
    I = np.where(gap < width + .5, np.where(windows, .25 + .75 * lit, .12), I)
    I = beams(I, .4)
    # 어둠 속으로 비껴드는 빛줄기
    for i, g in enumerate(GAPS):
        on = ss(-.35, .1, np.sin((i / 2 - t) * TAU))
        cx = 80 + g * 30 + (y - 56) * .35
        shaft = (np.abs(x - cx) < 4 + (y - 56) * .05) & (y > 56)
        I = np.where(shaft, I + .3 * on * (1 - ss(90, 150, y)), I)
    return I


def bell(t):
    """종소리에 천장이 울리며 먼지가 떨어진다."""
    return ceiling(t, False)


def train(t):
    """천장 틈으로 기차 불빛이 줄지어 지나간다."""
    return ceiling(t, True)


def tears(t):
    """눈물이 차올라 천장이 일그러지고 번진다."""
    swell = .5 + .5 * np.sin(t * TAU)
    level = 74 - 5 * swell + 3 * np.sin(x * .09 + t * TAU)
    wet = ss(level - 3, level + 3, y)
    bend = wet * (5 + 2 * swell)
    px = x + bend * np.sin(y * .13 + t * TAU) + wet * 4 * np.sin(x * .1 + y * .05)
    py = y + bend * np.sin(x * .11 - t * TAU)
    I, gap, which = boards(px, py)
    I = I * (.35 + .4 * glow(80, 60, 66, 70))
    soft = 1.8 + 3.6 * wet
    I = I * (1 - .6 * wet) + (.55 + .35 * wet) * np.exp(-(gap / soft) ** 2)
    # 아직 젖지 않은 위쪽에는 앞의 천장과 같은 들보가 보인다.
    I = np.where((wet < .5) & (y < 58), beams(I, .4), I)
    I = np.where((np.abs(y - level) < 1.1) & (np.sin(x * .12 + t * TAU) > -.5), .95, I)
    # 눈물에 맺혀 번진 빛
    for bx, by, r in ((50, 112, 11), (92, 122, 14), (116, 98, 8), (72, 92, 6)):
        d = np.hypot(x - bx - 1.5 * np.sin(t * TAU + bx), y - by - swell) - r
        I = np.where(d < 0, np.maximum(I, .34), I)
        I = np.where(np.abs(d) < .9, .9, I)
    return I


def dark_room(t):
    """웅크리고 앉아 내려다본 어두운 바닥과, 가슴 앞에 세운 두 무릎."""
    I = .04 + .3 * ss(.45, .75, fbm(x * .06, y * .12, 4)) * glow(80, 40, 70, 40)
    # 젖은 벽을 타고 흐르는 물기
    for k, wx in enumerate((34, 58, 103, 127)):
        run = ((y - t * 40 + k * 11) % 40) < 9
        I = np.where((np.abs(x - wx - 1.5 * np.sin(y * .1 + k)) < .8) & (y < 62) & run, .8, I)
    I = np.where(np.abs(y - 62) < .8, .4, I)
    breath = .8 * np.sin(t * TAU)
    for s in (-1, 1):
        leg = capd(x, y, (80 + s * 25, 98 + breath), (80 + s * 34, 180)) - 21
        fold = .09 * np.sin((x * s + y * .7) * .3)
        I = put(I, leg, .34 + fold + .3 * np.exp(-(((x - 80 - s * 22) / 13) ** 2 + ((y - 86 - breath) / 9) ** 2)), 2.2)
        I = np.where(np.abs(leg + 1) < .8, .7, I)
    return I


def knees(t):
    """축축한 어둠 속에 앉아 무릎에 올린 흉터 난 오른손을 본다."""
    breath = .8 * np.sin(t * TAU)
    I = dark_room(t)
    I = fist(I, 104, 108 + breath, 1.15, .74, (156, 172))
    return scar(I, [(98, 118 + breath), (106, 113 + breath), (113, 115 + breath), (121, 108 + breath)])


def grasp(t):
    """어둠 속에서 뻗어 온 다른 손이 내 오른손을 더듬어 잡는다."""
    grope = np.sin(t * TAU)
    I = dark_room(t)
    I = fist(I, 104, 112, 1.15, .74, (156, 176))
    I = scar(I, [(98, 124), (106, 119), (113, 121), (121, 114)])
    # 왼쪽 어둠에서 온 팔과, 내 손등을 덮는 손가락
    px, py = 70 + 2.5 * grope, 97 + .8 * grope
    arm = capd(x, y, (px, py), (-6, 66)) - 10.5
    I = put(I, arm, .5 * ss(-4, 60, x) + .04, 2.2)
    I = put(I, ell(x, y, px + 3, py, 17, 14), .55, 2.2)
    for k in range(4):
        a = (px + 11, py - 9 + k * 6.5)
        tip = (px + 34 - abs(k - 1.2) * 3, py - 7 + k * 7.5 + 1.2 * np.sin(t * TAU + k))
        I = put(I, capd(x, y, a, tip) - 3.9, .55, 1.6)
        I = np.where(ell(x, y, tip[0] + 1.5, tip[1], 2, 1.7) < 0, .95, I)
    return put(I, capd(x, y, (px - 2, py + 10), (px + 15, py + 23)) - 4.3, .55, 1.6)


SCENES = {"Floor": floor, "Bell": bell, "Train": train, "Tears": tears, "Knees": knees, "Grasp": grasp}
SMALLS = ("Floor", "Bell", "Train")


if __name__ == "__main__":
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=os.path.join(root, "Assets", "Arts", "Memory"))
    parser.add_argument("--preview", default=None)
    args = parser.parse_args()
    os.makedirs(args.out, exist_ok=True)
    rows = []
    for name, draw in SCENES.items():
        cells = [lens(draw(f / FRAMES)) for f in range(FRAMES)]
        Image.fromarray(np.hstack(cells), "RGBA").save(os.path.join(args.out, f"Sight_{name}.png"))
        if name in SMALLS:
            Image.fromarray(lens(draw(0), True), "RGBA").save(os.path.join(args.out, f"Sight_{name}Small.png"))
        rows.append(np.hstack([cells[0][..., 0], cells[2][..., 0]]))
    if args.preview:
        sheet = np.vstack([np.hstack(rows[i:i + 2]) for i in range(0, len(rows), 2)])
        Image.fromarray(sheet).resize((sheet.shape[1] * 3, sheet.shape[0] * 3), Image.NEAREST).save(args.preview)

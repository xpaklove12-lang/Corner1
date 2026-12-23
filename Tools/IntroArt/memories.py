"""눈 속에서 펼쳐지는 기억 그림 여섯 장을 흑백 도트로 그린다. 눈 주인이 본 1인칭 장면이고, 여섯 칸을 가로로 이어 저장한다.

리포 루트에서 실행한다 (uv 필요):
    uv run --no-project --with pillow --with numpy python Tools/IntroArt/memories.py
Assets/Arts/Memory에 저장한다. 다른 폴더에 만들기: --out 폴더. 첫 칸들을 모아 보기: --preview 파일
한 칸은 SIZE x SIZE 도트이고 1도트가 화면의 6픽셀이다. 그림 속 자리는 160x160 기준으로 적는다.
"""
import argparse
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from dots import BAYER, capd, ell, fbm, rbox, ss

SIZE = 136
FRAMES = 6
FONT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Fonts", "NeoDunggeunmo.ttf")
DOT = 160 / SIZE
y, x = np.mgrid[0:SIZE, 0:SIZE].astype(float) * DOT + DOT / 2
DOTS = np.tile(BAYER[:8, :8], (SIZE // 8 + 1, SIZE // 8 + 1))[:SIZE, :SIZE]
# 손가락의 뿌리와 끝, 굵기. 엄지는 따로 둔다. 손가락이 위로 뻗은 오른손 손등 기준으로 엄지가 왼쪽이다.
FINGERS = [((-11, -9), (-14, -31), 3.7), ((-4, -12), (-5, -38), 3.9), ((4, -12), (5, -37), 3.9), ((11, -9), (13, -31), 3.6)]
THUMB = ((-12, 5), (-26, -9), 4.5)


def put(I, d, tone, edge=1.8):
    """거리 d의 안쪽을 tone으로 칠하고, 바깥에 검은 테두리를 둘러 뒤와 떼어 놓는다."""
    return np.where(d < 0, tone, np.where(d < edge, 0, I))


def glow(cx, cy, rx, ry):
    """가운데가 밝은 둥근 빛."""
    return np.exp(-(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2))


def write(I, text, cx, cy, angle=0, ink=0):
    """도트 글꼴로 글을 그림 도트 크기 그대로 적는다. cx, cy는 글 가운데다."""
    im = Image.new("L", (SIZE, SIZE))
    d = ImageDraw.Draw(im)
    d.fontmode = "1"
    font = ImageFont.truetype(FONT, 16)
    d.text((round(cx / DOT - font.getlength(text) / 2), round(cy / DOT - 8)), text, font=font, fill=255)
    if angle:
        im = im.rotate(angle, center=(cx / DOT, cy / DOT))
    return np.where(np.array(im) > 127, ink, I)


def open_hand(I, cx, cy, s, thumb_left, tone, wrist):
    """손가락을 편 손. thumb_left면 엄지가 왼쪽이다."""
    f = 1 if thumb_left else -1
    at = lambda p: (cx + f * p[0] * s, cy + p[1] * s)
    parts = [capd(x, y, at(a), at(b)) - r * s for a, b, r in FINGERS + [THUMB]]
    palm = np.minimum(ell(x, y, cx, cy, 15.5 * s, 16 * s), capd(x, y, (cx, cy + 8 * s), wrist) - 10.5 * s)
    I = put(I, np.minimum.reduce([palm, *parts]), tone)
    # 이웃한 손가락 사이를 검은 선으로 가른다.
    for k in range(3):
        a, b = FINGERS[k][0], FINGERS[k + 1][0]
        c, d = FINGERS[k][1], FINGERS[k + 1][1]
        I = np.where(capd(x, y, at(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)), at(((c[0] + d[0]) / 2, max(c[1], d[1])))) < .8, 0, I)
    return I


def fist(I, cx, cy, s, tone, wrist):
    """손등이 보이게 쥔 오른손. 손가락 마디가 왼쪽 위로 말려 있다."""
    I = put(I, capd(x, y, (cx + 6 * s, cy + 8 * s), wrist) - 11 * s, tone)
    I = put(I, ell(x, y, cx + 3 * s, cy + 2 * s, 17 * s, 14 * s), tone)
    for k in range(4):
        a = (cx + (-13 + k * 7) * s, cy + (-6 - 2.5 * (k in (1, 2))) * s)
        I = put(I, capd(x, y, a, (a[0] - 4 * s, a[1] + 11 * s)) - 4 * s, tone, 1.3)
    return I


def scar(I, points):
    """꿰맨 자국이 있는 흉터."""
    for a, b in zip(points, points[1:]):
        I = np.where(capd(x, y, a, b) < 1.3, 0, I)
        mx, my = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
        dx, dy = b[0] - a[0], b[1] - a[1]
        n = np.hypot(dx, dy)
        I = np.where(capd(x, y, (mx - dy / n * 4, my + dx / n * 4), (mx + dy / n * 4, my - dx / n * 4)) < .8, 0, I)
    return I


def bread(t):
    """붉은 오븐 앞에서 반죽을 치대는 두 손."""
    push = np.sin(t * 2 * np.pi)
    light = 1 + .08 * np.sin(t * 4 * np.pi)
    I = .02 + 0 * x
    brick = (y % 10 < 1.3) | ((x + (y // 10 % 2) * 9) % 18 < 1.3)
    I = np.where(y < 92, glow(80, 48, 58, 40) * .5 * light * np.where(brick, .1, 1), I)
    mouth = np.where(y < 46, np.hypot(x - 80, y - 46) - 32, np.maximum(np.abs(x - 80) - 32, y - 68))
    I = np.where(mouth < 4, .95, I)
    I = np.where(mouth < 1.6, 0, I)
    fire = np.clip((y - 40 + 30 * (fbm(x * .11, y * .05 + t * 3, 3) - .5)) / 20, 0, 1)
    I = np.where(mouth < 0, .06 + .85 * fire * light, I)
    for lx in (61, 80, 99):
        I = put(I, ell(x, y, lx, 61, 8.5, 6), .85)
    table = .12 + .4 * glow(80, 96, 62, 44)
    I = np.where(y > 92, table, I)
    I = np.where(np.abs(y - 92) < 1, .95, I)
    I = put(I, ell(x, y, 80, 122 + push, 42 + 2 * push, 18 - push), .97 - .25 * ss(114, 140, y))
    I = open_hand(I, 47 + push, 147 - 2 * push, .82, False, .5, (30, 178))
    return open_hand(I, 113 - push, 147 - 2 * push, .82, True, .5, (130, 178))


def burn(t):
    """덴 자국이 겹겹이 남은 왼손바닥. 내 손바닥이라 엄지가 왼쪽이다."""
    sway = .8 * np.sin(t * 2 * np.pi)
    I = .02 + .22 * glow(24, 18, 46, 46)
    I = open_hand(I, 82 + sway, 88, 1.55, True, .88, (80, 180))
    for cx, cy, l, a in ((78, 78, 18, .3), (86, 90, 19, .25), (76, 101, 16, .4), (88, 110, 12, .2)):
        dx, dy = x - cx - sway, y - cy
        e = ell(dx * np.cos(a) + dy * np.sin(a), -dx * np.sin(a) + dy * np.cos(a), 0, 0, l, 4.6)
        I = np.where(np.abs(e) < 1.1, 0, np.where(e < 0, .45, I))
    # 덴 자리에서 오르는 김
    for k, sx in enumerate((62, 84, 106)):
        rise = (y + t * 24) % 24 / 24
        curl = np.abs(x - sx - 4 * np.sin(y * .16 + t * 2 * np.pi + k)) < 1
        I = np.where(curl & (y > 12) & (y < 38) & (rise < .55), .95, I)
    return I


def wrap(t):
    """아이의 글씨가 있는 종이에 따로 싼 빵 하나."""
    light = 1 + .06 * np.sin(t * 2 * np.pi)
    I = (.12 + .45 * glow(80, 66, 74, 60)) * light
    I = np.where(y % 30 < 1.3, 0, I)
    tilt = lambda px, py: ((x - px) + .08 * (y - py), (y - py) - .08 * (x - px))
    u, v = tilt(80, 82)
    I = put(I, np.maximum(np.abs(u) - 50, np.abs(v) - 45), .97)
    I = np.where((np.abs(np.abs(u) - 50 + 9 + v * 0) < .7) & (v < -6), .3, I)
    I = put(I, ell(x, y, 80, 60, 37, 17), np.clip(.72 - .4 * ss(56, 77, y) + .2 * glow(72, 51, 22, 7), 0, 1))
    for k in (-17, 0, 17):
        I = np.where(capd(x, y, (75 + k, 66), (84 + k, 50)) < 1.5, 0, I)
    I = write(I, "엄마 오늘", 80, 92, -5)
    I = write(I, "일찍 와", 80, 112, -5)
    move = np.sin(t * 2 * np.pi)
    I = open_hand(I, 17 + move, 126, .95, False, .62, (0, 172))
    return open_hand(I, 143 - move, 126, .95, True, .62, (160, 172))


def notebook(t):
    """스탠드 불빛 아래, 흉터 난 오른손이 경찰수첩에 글을 적는다."""
    I = .04 + .5 * glow(70, 66, 66, 56)
    I = put(I, rbox(x, y, 70, 84, 47, 50, 4), .97)
    # 수첩 윗부분은 경찰 표지가 찍힌 검은 덮개다.
    I = np.where(rbox(x, y, 70, 53, 47, 19, 4) < 0, 0, I)
    I = np.where(np.abs(rbox(x, y, 70, 53, 44, 16, 3)) < .8, .9, I)
    I = write(I, "경찰수첩", 70, 53, 0, 1)
    for hx in range(30, 114, 10):
        I = np.where(np.hypot(x - hx, y - 74) < 2, .05, I)
    move = 5 * np.sin(t * 2 * np.pi)
    for k, ly in enumerate((86, 97, 108, 119)):
        end = 108 - k * 6 if k < 2 else 72 + move if k == 2 else 0
        blur = np.abs(y - ly - 1.8 * np.sin(x * .9 + k * 2)) < 1.2
        I = np.where(blur & (x > 30) & (x < end) & (x % 17 > 3), .3, I)
    tip = (76 + move, 108)
    I = put(I, capd(x, y, tip, (104 + move, 72)) - 2, .95)
    I = fist(I, 104 + move, 112, 1.15, .66, (150, 172))
    return scar(I, [(98 + move, 122), (106 + move, 117), (113 + move, 119), (121 + move, 112)])


def vacation(t):
    """책상 너머에서 호통치는 사람에게 휴가 신청서를 내민다."""
    shout = np.sin(t * 2 * np.pi)
    I = .1 + .08 * glow(80, 40, 80, 60)
    # 햇살이 드는 창
    for wx in (22, 138):
        I = np.where(rbox(x, y, wx, 40, 15, 24, 1) < 0, .9, I)
        I = np.where((np.abs(x - wx) < 1) | (np.abs(y - 40) < 1), np.where(rbox(x, y, wx, 40, 15, 24, 1) < 0, 0, I), I)
    I = put(I, np.minimum(rbox(x, y, 80, 84, 35, 24, 12), capd(x, y, (80, 50), (80, 66)) - 7), .35)
    I = np.where((np.abs(x - 80) < 11 - (y - 62) * .45) & (y > 62) & (y < 88), .9, I)
    I = np.where((np.abs(x - 80) < 2.6) & (y > 65) & (y < 88), 0, I)
    head = ell(x, y, 80, 38 + shout * .6, 15, 19)
    I = put(I, head, .8)
    I = np.where((head < 1) & (y < 27 + 2 * np.cos((x - 80) * .3)), 0, I)
    for s in (-1, 1):
        I = np.where(capd(x, y, (80 + s * 11, 31), (80 + s * 3, 36)) < 1.5, 0, I)
        I = np.where(np.hypot(x - 80 - s * 6.5, y - 39) < 1.7, 0, I)
    I = np.where(ell(x, y, 80, 49, 6, 4 + shout) < 0, 0, I)
    # 호통이 튀는 선
    for k, a in enumerate((-2.55, -2.95, -.6, -.2)):
        r0 = 25 + 2 * shout * (1 if k % 2 else -1)
        I = np.where(capd(x, y, (80 + r0 * np.cos(a), 40 + r0 * np.sin(a)), (80 + (r0 + 11) * np.cos(a), 40 + (r0 + 11) * np.sin(a))) < 1.3, .97, I)
    I = np.where(y > 94, .25 + .3 * glow(80, 100, 70, 30), I)
    I = np.where(np.abs(y - 94) < 1, .95, I)
    I = put(I, np.maximum(np.abs(x - 80) - 55 - (y - 118) * .12, np.abs(y - 118) - 22), .97)
    I = write(I, "휴가 신청서", 80, 109)
    for ly in (123, 130):
        I = np.where((np.abs(y - ly) < .8) & (np.abs(x - 80) < 40), .3, I)
    I = open_hand(I, 32, 157, .9, False, .62, (20, 186))
    return open_hand(I, 128, 157, .9, True, .62, (140, 186))


def alley(t):
    """꺼진 가로등 아래에 선 사람과, 오른손에 든 채 떨리는 서류 가방."""
    shake = 1.3 * (-1) ** int(round(t * FRAMES))
    I = .05 + .5 * glow(80, 62, 26, 58)
    # 양쪽 벽돌 벽이 가운데로 모인다.
    wall = np.abs(x - 80) > 26 + (y - 60) * .14
    deep = np.maximum(np.abs(x - 80) - 20, 1) / 60
    rows = np.abs(((y - 70) / (deep + .35)) % 16) < 2
    I = np.where(wall, np.where(rows, .32 * glow(80, 70, 74, 70), .02), I)
    I = np.where((y > 104) & ~wall, .3 * glow(80, 106, 40, 30), I)
    for s in (-1, 1):
        I = np.where((np.abs(np.abs(x - 80) - 26 - (y - 60) * .14) < .9), .7, I)
    # 꺼진 가로등
    I = np.where(np.abs(x - 47) < 1.6, .85, I)
    I = np.where(capd(x, y, (47, 16), (62, 13)) < 1.4, .85, I)
    lamp = rbox(x, y, 64, 17, 6, 4, 1)
    I = np.where(lamp < 1.2, .85, I)
    I = np.where(lamp < 0, 0, I)
    # 모자를 쓴 사람 그림자
    man = np.minimum.reduce([ell(x, y, 72, 48, 6.5, 8), rbox(x, y, 72, 41, 12, 1.4, 1), rbox(x, y, 72, 36, 7, 5, 2), rbox(x, y, 72, 76, 13 + (y - 76) * .08, 21, 8), capd(x, y, (68, 92), (67, 112)) - 4, capd(x, y, (77, 92), (78, 112)) - 4])
    I = np.where(man < 1.4, .95, I)
    I = np.where(man < 0, 0, I)
    # 오른손의 서류 가방
    bx, by = 104 + shake, 131
    I = put(I, rbox(x, y, bx, by, 28, 16, 3), .92)
    I = np.where((np.abs(y - by + 4) < .9) & (np.abs(x - bx) < 28), 0, I)
    for s in (-1, 1):
        I = np.where(rbox(x, y, bx + s * 15, by - 4, 3, 4, 1) < 0, 0, I)
    I = np.where(np.abs(rbox(x, y, bx, by - 20, 13, 7, 4)) < 2, .95, I)
    I = fist(I, bx + 1, by - 28, .85, .7, (170 + shake, 76))
    # 떨리는 선
    for s in (-1, 1):
        I = np.where((np.abs(x - bx - s * 33 - 1.5 * np.sin(y * .7)) < .9) & (np.abs(y - 128) < 9), .9, I)
    return I


SCENES = {"Bread": bread, "Burn": burn, "Wrap": wrap, "Notebook": notebook, "Vacation": vacation, "Alley": alley}


def lens(I, small=False):
    """가장자리가 어두워지는 둥근 그림으로 바꾼다. 원 바깥은 비운다. small이면 도트 수를 반으로 줄인다."""
    r = np.hypot(x - 80, y - 80)
    v = np.clip((I * (1 - ss(66, 80, r)) - .08) / .82, 0, 1) ** 1.1
    rim = 2.2
    if small:
        half = lambda a: a.reshape(SIZE // 2, 2, SIZE // 2, 2).mean((1, 3))
        # 줄이면 흐려지는 선이 살아나게 명암을 벌린다.
        v, r, rim = np.clip((half(v) - .5) * 1.5 + .5, 0, 1), half(r), 2.6
    ink = np.where(v > DOTS[:len(v), :len(v)], 255, 0)
    ink = np.where((r > 79.6 - rim) & (r < 79.6), 255, ink).astype(np.uint8)
    return np.dstack([ink, ink, ink, np.where(r < 79.6, 255, 0).astype(np.uint8)])


if __name__ == "__main__":
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=os.path.join(root, "Assets", "Arts", "Memory"))
    parser.add_argument("--preview", default=None)
    args = parser.parse_args()
    os.makedirs(args.out, exist_ok=True)
    firsts, smalls = [], []
    for name, draw in SCENES.items():
        cells = [lens(draw(f / FRAMES)) for f in range(FRAMES)]
        Image.fromarray(np.hstack(cells), "RGBA").save(os.path.join(args.out, f"Memory_{name}.png"))
        # 판독기의 모은 단서에 남는 작은 그림
        small = lens(draw(0), True)
        Image.fromarray(small, "RGBA").save(os.path.join(args.out, f"Memory_{name}Small.png"))
        smalls.append(small[..., 0])
        firsts.append(cells[1][..., 0])
    if args.preview:
        sheet = np.vstack([np.hstack(firsts[:3]), np.hstack(firsts[3:]), np.hstack(smalls)])
        Image.fromarray(sheet).resize((sheet.shape[1] * 4, sheet.shape[0] * 4), Image.NEAREST).save(args.preview)

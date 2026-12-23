"""흑백 도트 지하실의 그림을 만든다. 방, 책상, 판독기, 전선, 터미널, 투입구, 환풍기와 다가가서 보는 터미널, 판독기 옆 창의 틀과 손잡이를 따로 저장한다.

리포 루트에서 실행한다 (uv 필요):
    uv run --no-project --with pillow --with numpy python Tools/IntroArt/basement.py
Assets/Arts/Basement에 저장한다. 다른 폴더에 만들기: --out 폴더. 합친 모습도 보기: --preview 파일
화면은 320x180이고 그림마다 화면 속 자리를 출력한다.
"""
import argparse
import os

import numpy as np
from PIL import Image, ImageDraw

from dots import BAYER, H, W, fbm, ss

# 도트 무늬 8칸이 딱 떨어지도록 그리는 판을 화면보다 길게 잡는다.
CH = 208
Y, X = np.mgrid[0:CH, 0:W].astype(float)
DOTS = np.tile(BAYER[:8, :8], (CH // 8, W // 8))
# 판독기 가운데가 놓일 자리와, 원래 판독기 그림 1픽셀이 차지하는 방의 도트 수. 씬의 판독기 자리, 크기와 맞아야 한다.
READER_AT = (160.5, 95)
READER_DOT = .562
LAMP = (160, 27)


class Layer:
    """밝기와 가리는 범위를 함께 갖는 그림 한 겹."""

    def __init__(self):
        self.light = np.zeros((CH, W))
        self.mask = np.zeros((CH, W), bool)

    def _area(self, draw):
        im = Image.new("1", (W, CH))
        draw(ImageDraw.Draw(im))
        return np.array(im)

    def put(self, area, value):
        """area를 value 밝기로 칠한다. value는 숫자나 화면 크기의 배열이다."""
        self.light = np.where(area, value, self.light)
        self.mask |= area

    def poly(self, points, value, line=None):
        self.put(self._area(lambda d: d.polygon(points, fill=1)), value)
        if line is not None:
            self.line([*points, points[0]], line)

    def box(self, x0, y0, x1, y1, value, line=None):
        self.poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], value, line)

    def line(self, points, value, width=1):
        self.put(self._area(lambda d: d.line(points, fill=1, width=width)), value)

    def disc(self, cx, cy, r, value, line=None):
        area = lambda d: d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=1)
        self.put(self._area(area), value)
        if line is not None:
            self.put(self._area(lambda d: d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=1)), line)

    def halo(self):
        """그림 둘레에 검은 틈 1도트를 둘러 뒤의 선과 붙어 보이지 않게 한다."""
        m = np.pad(self.mask, 1)
        wide = m.copy()
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                wide |= np.roll(m, (dy, dx), (0, 1))
        self.put(wide[1:-1, 1:-1] & ~self.mask, 0)
        return self

    def image(self):
        """점 무늬를 거친 RGBA 그림. 아주 어두운 곳은 검정, 아주 밝은 곳은 흰색으로 둔다."""
        v = np.clip((self.light - .1) / .78, 0, 1)
        ink = np.where(v > DOTS, 255, 0).astype(np.uint8)
        return np.dstack([ink, ink, ink, np.where(self.mask, 255, 0).astype(np.uint8)])


def room():
    """벽돌 벽, 천장 배관, 매단 전등, 철제 선반이 있는 방."""
    r = Layer()
    r.box(0, 0, W - 1, H - 1, 0)
    # 전등 아래로 퍼지는 빛. 벽에는 둥근 웅덩이만 남기고 나머지는 검정이다.
    pool = 1 - ss(.35, 1.0, np.hypot((X - 160) / 150, (Y - 62) / 84))
    back = (X > 24) & (X < 296) & (Y > 18) & (Y < 126)
    r.put(back, .4 * (1 - ss(.1, 1.0, np.hypot((X - 160) / 92, (Y - 36) / 40))))
    # 줄눈은 빛이 닿는 만큼만 보인다. 군데군데 떨어져 나갔다.
    row = ((Y - 18) // 8).astype(int)
    joint = ((Y - 18) % 8 == 0) | (((X + (row % 2) * 9) % 18 == 0) & ((Y - 18) % 8 != 0))
    worn = fbm(X / 13, Y / 13) > .37
    r.put(back & joint & worn, np.where(pool > .22, 1, 0))
    # 옆벽과 천장의 모서리. 바닥은 벽에 붙은 책상에 가려 보이지 않는다.
    for a, b in [((24, 18), (0, 6)), ((296, 18), (319, 6))]:
        r.line([a, b], 1)
    r.line([(24, 18), (296, 18)], 1)
    r.line([(24, 18), (24, 126)], 1)
    r.line([(296, 18), (296, 126)], 1)
    # 천장 배관과 이음쇠, 벽을 타고 내려오는 관
    r.box(0, 6, W - 1, 12, 0)
    r.line([(0, 6), (319, 6)], .8)
    r.line([(0, 12), (319, 12)], 1)
    for x in (38, 118, 214, 292):
        r.box(x, 4, x + 6, 14, 0, 1)
    r.box(56, 13, 61, 126, 0)
    r.line([(56, 13), (56, 126)], 1)
    r.line([(61, 13), (61, 126)], 1)
    for y in (40, 88):
        r.box(54, y, 63, y + 5, 0, 1)
    # 오른쪽 벽에 건 철제 선반과 서류 상자. 아래쪽은 터미널에 가린다.
    r.box(224, 24, 284, 60, 0)
    for x in (224, 284):
        r.line([(x, 22), (x, 66)], 1)
    r.line([(224, 45), (284, 45)], 1)
    for x0, y0, x1, y1 in [(228, 31, 246, 44), (250, 27, 270, 44)]:
        r.box(x0, y0, x1, y1, 1, 1)
        r.line([(x0 + 1, y0 + 3), (x1 - 1, y0 + 3)], 0)
        r.box((x0 + x1) // 2 - 3, y0 + 6, (x0 + x1) // 2 + 3, y0 + 8, 0)
    # 매단 전등: 전선, 갓, 전구
    r.line([(160, 0), (160, 19)], .9)
    r.poly([(156, 19), (164, 19), (175, 27), (145, 27)], 0, 1)
    r.box(155, 28, 165, 29, 1)
    r.box(157, 30, 163, 30, 1)
    return r


def desk():
    """전등 빛이 가운데에만 떨어지는 책상 윗면과 앞면."""
    d = Layer()
    # 뒷선이 벽 아랫선이고, 양옆이 옆벽에 닿는다.
    top = [(24, 126), (296, 126), (319, 148), (319, 166), (0, 166), (0, 148)]
    glow = 1 - ss(.45, 1.0, np.hypot((X - 160) / 150, (Y - 143) / 25))
    grain = .06 * np.sin(Y * 2.1 + 3 * fbm(X / 40, Y / 5))
    d.poly(top, np.clip(glow * .68 + grain * glow, 0, 1))
    d.line([top[0], top[1]], .95)
    d.line([top[0], top[5]], 1)
    d.line([top[1], top[2]], 1)
    d.box(0, 167, 319, 179, 0)
    d.line([(0, 166), (319, 166)], 1)
    # 물건이 책상에 붙어 보이게 바닥에 까만 그림자를 둔다.
    d.poly([(106, 140), (214, 140), (222, 151), (98, 151)], 0)
    d.poly([(219, 137), (311, 137), (316, 151), (214, 151)], 0)
    # 신문 더미 밑의 그림자와 옆의 연필
    d.poly([(40, 150), (92, 147), (94, 160), (40, 163)], 0)
    d.line([(96, 147), (104, 156)], 1)
    return d


def reader():
    """책상 가운데의 기계눈 판독기 몸체. 책상에서 볼 때도 다가가서 볼 때도 이 그림 하나를 쓴다.
    자리는 원래 판독기 그림(242x200)의 것을 방의 도트로 옮긴 것이다. 눈과 글은 게임이 위에 그린다."""
    m = Layer()
    px = lambda v: int(np.floor(READER_AT[0] + (v + .5 - 121) * READER_DOT))
    py = lambda v: int(np.floor(READER_AT[1] + (v + .5 - 100) * READER_DOT))

    def box(x0, y0, x1, y1, value, line=None):
        m.box(px(x0), py(y0), px(x1), py(y1), value, line)

    x0, y0, x1, y1 = px(44), py(20), px(198), py(191)
    m.poly([(x0 + 7, py(8)), (x1 - 7, py(8)), (x1, y0), (x0, y0)], 1, 1)
    m.box(x0, y0, x1, y1, 0, 1)
    for x in (x0 + 4, x1 - 20):
        m.box(x, y1 + 1, x + 16, y1 + 3, 0, 1)
    for i in range(8):
        m.line([(px(52) + i * 2, py(26)), (px(52) + i * 2, py(34))], 1)
    for x in (156, 167):
        m.disc(px(x), py(30), 2, 0, 1)
    m.disc(px(184), py(30), 3, 0, 1)
    box(50, 39, 134, 48, 0, 1)
    # 눈 창
    box(50, 53, 134, 129, 0, 1)
    for x in (px(50) + 2, px(134) - 2):
        for y in (py(52) + 2, py(129) - 2):
            m.put((X == x) & (Y == y), 1)
    m.disc(px(92.1), py(90.3), 19, 0, 1)
    # 글 칸 둘
    box(138, 38, 192, 129, 0, 1)
    box(50, 135, 192, 187, 0, 1)
    return m.halo()


def terminal():
    """오른쪽의 낡은 터미널. 폭과 키보드까지의 높이가 판독기와 같다. 화면에 받은 글 줄과 커서가 있다."""
    t = Layer()
    t.poly([(229, 52), (302, 52), (309, 59), (222, 59)], 1, 1)
    t.box(222, 59, 309, 135, 0, 1)
    t.box(227, 64, 304, 125, 0, 1)
    for i, w in enumerate((50, 36, 58, 28)):
        t.line([(233, 73 + i * 9), (236, 73 + i * 9)], 1)
        t.line([(240, 73 + i * 9), (240 + w, 73 + i * 9)], .95)
    t.box(233, 109, 237, 117, 1)
    for x in range(229, 246, 3):
        t.line([(x, 128), (x, 132)], 1)
    t.disc(301, 130, 2, 0, 1)
    t.box(244, 136, 287, 138, 0, 1)
    t.poly([(226, 141), (305, 141), (311, 158), (220, 158)], 0, 1)
    for j in range(4):
        for i in range(13):
            x = 230 - j * 1.4 + i * (5.6 + j * .22)
            t.box(int(x), 144 + j * 3, int(x) + 3, 145 + j * 3, .95)
    return t.halo()


# 판독기 옆구리에서 책상으로 늘어졌다가 터미널 뒤로 들어가는 전선이 지나는 자리들. 씬의 전선 빛도 이 자리를 따라간다.
WIRE = [(204, 124), (207, 127), (208, 134), (209, 141), (211, 146), (214, 147), (216, 143), (217, 137), (219, 132), (225, 130)]


def wire():
    """판독기와 터미널을 잇는 굵은 전선. 검은 줄에 흰 테두리를 두른다."""
    c = Layer()
    c.line(WIRE, 1, width=4)
    c.line(WIRE, 0, width=2)
    # 판독기 옆구리의 꽂개
    c.box(202, 121, 206, 127, 0, 1)
    return c.halo()


def spark():
    """전선 위로 흘러가는 빛 한 점."""
    k = Layer()
    k.box(0, 0, 2, 2, 1)
    return k


def slot():
    """왼쪽 벽의 증거 투입구. 덮개 아래에 상자와 신문이 떨어지는 받침이 있다."""
    s = Layer()
    s.box(72, 58, 104, 100, 0, 1)
    for x, y in [(75, 61), (101, 61), (75, 97), (101, 97)]:
        s.put((X == x) & (Y == y), 1)
    s.box(77, 65, 99, 79, 0, 1)
    s.box(78, 66, 98, 72, 1)
    s.line([(77, 73), (99, 73)], 1)
    s.box(85, 75, 91, 76, 1)
    s.poly([(77, 84), (99, 84), (102, 94), (74, 94)], 0, 1)
    s.line([(74, 96), (102, 96)], .9)
    return s.halo()


# 날개가 네 장이라 4분의 1바퀴만 그리면 이어서 돈다.
FAN_FRAMES = 6


def fan(step):
    """왼쪽 위 벽의 환풍기. step(0부터 FAN_FRAMES 전까지)만큼 날개가 돌아간 그림 한 장이다."""
    f = Layer()
    f.box(72, 22, 104, 54, 0, 1)
    for x, y in [(74, 24), (102, 24), (74, 52), (102, 52)]:
        f.put((X == x) & (Y == y), 1)
    cx, cy = 88, 38
    f.disc(cx, cy, 14, 0, 1)
    dist = np.hypot(X - cx, Y - cy)
    # 날개는 바깥으로 갈수록 넓고 도는 쪽으로 휘어 있다.
    turn = np.arctan2(Y - cy, X - cx) - np.pi / 2 * step / FAN_FRAMES - dist * .045
    blade = np.mod(turn, np.pi / 2) < .5 + dist * .022
    f.put(blade & (dist > 3.6) & (dist < 12.4), 1)
    f.disc(cx, cy, 2, 0, 1)
    return f.halo()


def panel():
    """판독기 옆으로 나오는 창의 틀. 가장자리 3도트를 두고 가운데를 늘여 쓴다."""
    p = Layer()
    p.box(0, 0, 15, 15, 0)
    p.box(1, 1, 14, 14, 0, 1)
    return p


def frame():
    """옆 창 안의 칸과 버튼에 두르는 테두리. 가운데는 비어 있다. 글이 작아 선 굵기를 기계의 절반으로 쓴다."""
    f = Layer()
    f.box(0, 0, 7, 7, 1)
    f.mask &= ~((X > 0) & (X < 7) & (Y > 0) & (Y < 7))
    return f


def bubble(filled):
    """터미널 대화의 말풍선. 모서리 한 도트를 깎았고 가운데를 늘여 쓴다. filled면 바탕이고, 아니면 테두리만 있다."""
    b = Layer()
    b.box(0, 0, 7, 7, 1)
    corner = ((X == 0) | (X == 7)) & ((Y == 0) | (Y == 7))
    inside = (X > 0) & (X < 7) & (Y > 0) & (Y < 7)
    b.mask &= ~(corner if filled else corner | inside)
    return b


def portrait():
    """터미널 대화에서 상대의 말 옆에 붙는 그림. 얼굴은 비워 두고 머리와 어깨만 보인다."""
    p = Layer()
    p.box(0, 0, 15, 15, 1)
    p.box(1, 1, 14, 14, 0)
    p.put(((X == 0) | (X == 15)) & ((Y == 0) | (Y == 15)), 0)
    # 단발머리, 비워 둔 얼굴, 목과 어깨
    art = ("................", "................", ".....######.....", "....########....", "...##########...", "...####...###...", "...##......##...", "...##......##...",
           "...##......##...", "...##......##...", "...###....###...", "...##.####.##...", "......####......", "...##########...", "..############..", "................")
    p.put((X < 16) & (Y < 16) & np.pad(np.array([[c == "#" for c in row] for row in art]), ((0, CH - 16), (0, W - 16))), 1)
    p.mask &= ~(((X == 0) | (X == 15)) & ((Y == 0) | (Y == 15)))
    return p


def button():
    """판독기의 둥근 입력 버튼. 색은 게임이 정한다."""
    b = Layer()
    b.disc(6.5, 6.5, 6.5, 1)
    return b


def handle():
    """옆 창의 손잡이. 왼쪽 창의 것이고, 오른쪽 창은 좌우를 뒤집어 쓴다. 이름은 게임이 위에 적는다."""
    h = Layer()
    h.box(0, 0, 7, 26, 0)
    h.box(1, 1, 7, 25, 1)
    for y in (1, 25):
        h.put((X == 1) & (Y == y), 0)
    for y in (4, 6, 8, 18, 20, 22):
        h.line([(3, y), (5, y)], 0)
    return h


def terminal_alert():
    """새 메시지가 온 터미널 화면. 흰 바탕에 검은 줄로, 깜빡이는 동안 터미널 화면 위에 겹친다."""
    a = Layer()
    a.box(229, 66, 302, 123, 1)
    for i, w in enumerate((56, 42, 64, 34)):
        a.line([(234, 73 + i * 9), (234 + w, 73 + i * 9)], 0)
    a.box(234, 109, 238, 117, 0)
    return a


def parcel(lit):
    """투입구 받침에 놓인, 노끈으로 묶은 작은 상자. lit이면 희고, 아니면 테두리만 있다."""
    p = Layer()
    face, ink = (1, 0) if lit else (0, 1)
    p.poly([(80, 74), (96, 74), (99, 78), (77, 78)], face, 1)
    p.box(77, 78, 99, 92, face, 1)
    p.line([(77, 81), (99, 81)], ink)
    p.line([(88, 74), (88, 92)], ink)
    return p.halo()


def folded_paper():
    """투입구 받침에 비스듬히 기대어 놓인 접힌 신문."""
    n = Layer()
    n.poly([(74, 80), (101, 76), (103, 88), (76, 92)], 1, 0)
    n.line([(77, 82), (98, 79)], 0, 2)
    n.poly([(78, 85), (87, 84), (88, 89), (79, 90)], .35, 0)
    for i in range(3):
        n.line([(90, 83 + i * 2), (100, 82 + i * 2)], 0)
    return n.halo()


def eye_jar(lit):
    """판독기 앞에 놓인, 눈이 든 유리병. lit이면 테두리만 희고, 아니면 병 속이 희다."""
    j = Layer()
    fill, eye = (0, 1) if lit else (1, 0)
    j.poly([(108, 137), (120, 137), (123, 141), (123, 159), (121, 161), (107, 161), (105, 159), (105, 141)], fill, 1)
    j.line([(107, 144), (121, 144)], eye)
    j.box(108, 132, 120, 136, 1, 1)
    j.disc(114, 152, 5, eye)
    j.disc(114, 152, 2, fill)
    return j.halo()


def newspapers():
    """책상 왼쪽에 쌓인 접힌 신문 세 부. 맨 위 신문에 제목 줄과 사진이 보인다."""
    n = Layer()
    n.poly([(45, 146), (84, 144), (91, 158), (47, 161)], 1, 0)
    n.poly([(42, 143), (82, 143), (88, 156), (41, 157)], 1, 0)
    n.poly([(46, 139), (83, 138), (90, 152), (47, 154)], 1, 0)
    n.line([(50, 141), (80, 140)], 0)
    n.line([(50, 143), (81, 142)], 0, 2)
    n.poly([(51, 146), (64, 146), (65, 151), (51, 151)], .35, 0)
    for i in range(3):
        n.line([(68, 146 + i * 2), (83 + i, 145 + i * 2)], 0)
    return n.halo()


def terminal_near():
    """다가가서 보는 터미널. 탭이 놓일 위 칸과 글이 나올 화면을 비워 두고, 글은 게임이 위에 적는다."""
    m = Layer()
    m.box(0, 0, 319, 179, 0)
    m.poly([(11, 1), (309, 1), (316, 6), (4, 6)], 1, 1)
    m.box(4, 6, 316, 177, 0, 1)
    m.box(8, 10, 312, 170, 0, 1)
    m.line([(8, 23), (312, 23)], 1)
    m.box(306, 173, 308, 175, 1)
    return m


def outline(draw, width=2):
    """마우스로 가리켰을 때 물건의 실루엣 바깥에 두르는 흰 테두리. 가운데가 원래 그림과 같아 그대로 겹쳐 놓는다."""
    m = np.pad(draw().mask, width)
    wide = m
    for _ in range(width):
        wide = np.logical_or.reduce([np.roll(wide, (dy, dx), (0, 1)) for dy in (-1, 0, 1) for dx in (-1, 0, 1)])
    o = Layer()
    o.put((wide & ~m)[width:-width, width:-width], 1)
    return o


# 테두리를 두를 물건들. 상자와 신문은 투입구 선과 엉키지 않게 투입구 전체에 두른다.
CLICKABLE = (("Reader", reader), ("Terminal", terminal), ("Slot", slot), ("Newspapers", newspapers))
LAYERS = [("Room", room), ("Slot", slot), *[(f"Fan{i + 1}", lambda i=i: fan(i)) for i in range(FAN_FRAMES)], ("Desk", desk), ("Wire", wire), ("Reader", reader), ("Terminal", terminal), ("Newspapers", newspapers), ("TerminalAlert", terminal_alert), ("FoldedPaper", folded_paper), ("Parcel", lambda: parcel(True)), ("ParcelBlink", lambda: parcel(False)), ("Jar", lambda: eye_jar(True)), ("JarBlink", lambda: eye_jar(False))]
# 때에 따라 겹치는 그림이라 전체 미리 보기에는 넣지 않는다.
OVERLAYS = ("TerminalAlert", "FoldedPaper", "Parcel", "ParcelBlink", "Jar", "JarBlink", *[f"Fan{i + 1}" for i in range(1, FAN_FRAMES)])


if __name__ == "__main__":
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=os.path.join(root, "Assets", "Arts", "Basement"))
    parser.add_argument("--preview", default=None)
    parser.add_argument("--outlines", action="store_true", help="미리 보기에 테두리도 겹친다")
    args = parser.parse_args()
    os.makedirs(args.out, exist_ok=True)
    whole = Image.new("RGBA", (W, H), (0, 0, 0, 255))
    for name, draw in LAYERS:
        im = Image.fromarray(draw().image(), "RGBA").crop((0, 0, W, H))
        box = im.getchannel("A").getbbox()
        im.crop(box).save(os.path.join(args.out, f"Basement_{name}.png"))
        if name not in OVERLAYS:
            whole.alpha_composite(im)
        # 화면 가운데가 원점이고 16도트가 1유닛인 자리
        print(name, box, ((box[0] + box[2]) / 2 - W / 2) / 16, (H / 2 - (box[1] + box[3]) / 2) / 16)
    for name, draw in CLICKABLE:
        im = Image.fromarray(outline(draw).image(), "RGBA").crop((0, 0, W, H))
        im.crop(im.getchannel("A").getbbox()).save(os.path.join(args.out, f"Basement_{name}Outline.png"))
        if args.outlines:
            whole.alpha_composite(im)
    for name, draw, size in (("Panel", panel, (16, 16)), ("Handle", handle, (8, 27)), ("Frame", frame, (8, 8)), ("Button", button, (14, 14)), ("Spark", spark, (3, 3)), ("Bubble", lambda: bubble(True), (8, 8)), ("BubbleLine", lambda: bubble(False), (8, 8)), ("Portrait", portrait, (16, 16))):
        Image.fromarray(draw().image(), "RGBA").crop((0, 0, *size)).save(os.path.join(args.out, f"Basement_{name}.png"))
    close = Image.fromarray(terminal_near().image(), "RGBA").crop((0, 0, W, H))
    close.save(os.path.join(args.out, "Basement_TerminalNear.png"))
    if args.preview:
        whole.convert("RGB").resize((W * 4, H * 4), Image.NEAREST).save(args.preview)
        print("white", (np.array(whole)[..., 0] > 0).mean())

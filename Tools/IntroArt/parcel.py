"""까마귀가 보내는 상자와 유리병 속의 눈, 다음 날로 넘어가는 장면을 320x180 흑백 점 무늬 칸으로 그린다. 인트로의 끝과 상자를 여는 화면, 다음 날 장면이 같이 쓴다. 실행은 make.py로 한다."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont

import articles
from dots import H, W, capd, ell, fade, fbm, out, rbox, ss
from found import HEADLINE, glove

yy, xx = np.mgrid[0:H, 0:W].astype(float)


# ---- 유리병 속의 눈 ----
def eyeball(I, X, Y, cx, cy, R, yaw, pitch):
    """I 위에 진짜 눈알을 그린다. yaw와 pitch는 눈이 보는 방향이고, 둘 다 0이면 화면을 본다."""
    dx, dy = (X - cx) / R, (Y - cy) / R
    rr = dx * dx + dy * dy
    z = np.sqrt(np.clip(1 - rr, 0, None))
    g = np.array([np.sin(yaw) * np.cos(pitch), np.sin(pitch), np.cos(yaw) * np.cos(pitch)])
    ang = np.arccos(np.clip(dx * g[0] + dy * g[1] + z * g[2], -1, 1))
    lam = np.clip(-.45 * dx - .5 * dy + .74 * z, 0, 1)
    E = .42 + .58 * lam
    # 홍채: 바깥 테두리는 어둡고 안쪽에 방사형 결이 있다.
    turn = np.arctan2(dy - g[1], dx - g[0])
    fiber = .42 + .16 * (np.sin(turn * 17 + 3 * np.sin(turn * 5)) > 0)
    E = np.where(ang < .56, fiber * (.55 + .6 * lam), E)
    E = np.where(np.abs(ang - .56) < .07, .06, E)
    E = np.where(ang < .25, 0., E)
    E = np.where(ell(dx, dy, g[0] * .8 - .17, g[1] * .8 - .2, .12, .09) < 0, np.where(ang < .6, 1., E), E)
    return np.where(rr < 1, E, I)


def jar(I, X, Y, cx, cy, s, yaw, pitch, bob):
    """액체가 담긴 유리병을 그린다. cx,cy는 병의 가운데, s는 크기, bob은 눈이 떠 있는 높이의 흔들림이다."""
    x, y = (X - cx) / s, (Y - cy) / s
    body = rbox(x, y, 0, 4, 27, 34, 9)
    level = -17 + .8 * np.sin(x * .12 + bob)
    inside = body < -1.6
    I = np.where(body < 0, .1 + .25 * I, I)
    I = np.where(inside & (y > level), .16 + .1 * (1 - np.abs(x) / 27) + .04 * fbm(x * .08 + 5, y * .08, 2), I)
    I = np.where(inside & (np.abs(y - level) < .7), .75, I)
    I = eyeball(I, x, y, 0, 8 + bob, 15.5, yaw, pitch)
    I = np.where(np.abs(body + .8) < .9, .85, I)
    I = np.where(inside & (np.abs(x + 21) < 1.3) & (y > -20) & (y < 26), .95, I)
    I = np.where(inside & (np.abs(x - 21) < .7) & (y > -8) & (y < 30), .55, I)
    lid = rbox(x, y, 0, -35, 22, 6, 2)
    I = np.where(lid < 0, .3 + .35 * (np.abs(((x + 40) % 5) - 2.5) < 1.2) + .2 * (y < -38), I)
    return np.where(np.abs(lid) < .7, .75, I)


# ---- 노끈으로 묶은 상자 ----
def box(I, X, Y, cx, cy, s, lift=0., lid=True):
    """앞에서 조금 내려다본 작은 종이 상자를 그린다. cx,cy는 앞면의 가운데, lift는 뚜껑이 들린 높이다."""
    x, y = (X - cx) / s, (Y - cy) / s
    front = (np.abs(x) < 38) & (np.abs(y) < 23)
    I = np.where((np.abs(x) < 43) & (y > 21) & (y < 27), I * .3, I)
    paper = .62 + .08 * fbm(x * .15 + 3, y * .4, 2)
    I = np.where(front, paper - .1 * (np.abs(x) > 36), I)
    I = np.where(front & (np.abs(y - 22) < 1.1), .2, I)
    if not lid:
        # 열린 상자의 안쪽
        depth = (y < -23) & (y > -35) & (np.abs(x) < 38 + (y + 23) * .5)
        I = np.where(depth, .05, I)
        rim = depth & ((y < -33.4) | (np.abs(np.abs(x) - 38 - (y + 23) * .5) < 1.6))
        return np.where(rim, .7, I)
    t = y + lift
    top = (t < -23) & (t > -35) & (np.abs(x) < 40 + (t + 23) * .5)
    skirt = (t >= -23) & (t < -13) & (np.abs(x) < 40)
    I = np.where(top, .86, I)
    I = np.where(skirt, .7, I)
    I = np.where((top | skirt) & ((np.abs(t + 23) < .7) | (np.abs(t + 13) < .8)), .15, I)
    # 노끈
    return np.where((np.abs(x) < 1.3) & ((t > -35) & (t < -13) | front & (y > -13)), .12, I)


def shotOpenAs(gloved, n=60):
    """상자의 뚜껑이 들려 나가고 유리병이 올라온다. 병 속의 눈이 천천히 돌아 화면을 본다. gloved면 장갑 낀 손이 뚜껑과 병을 든다. 뒤의 24칸은 이어서 되풀이할 수 있다."""
    res = []
    for f in range(n):
        near = float(ss(14, 36, f))
        I = .07 + .06 * fbm(xx * .03, yy * .03, 3)
        I = np.where(yy > 118 + 30 * near, .2 + .08 * fbm(xx * .02, yy * .3, 3), I)
        # 양옆은 완전히 어둡게 두어, 게임에서 오른쪽 아래의 안내 글이 점 무늬에 묻히지 않게 한다.
        I = I * (.4 + .9 * np.exp(-((xx - 160) ** 2 + ((yy - 110) * 1.4) ** 2) / 110 ** 2)) * ss(112, 48, np.abs(xx - 160))
        lift = 150 * float(ss(6, 20, f)); up = float(ss(16, 34, f))
        cy = 122 + 44 * near; s = 1.35 + .35 * near
        opened = f > 6
        if opened:
            I = box(I, xx, yy, 160, cy, s, lid=False)
            # 병은 상자 안에서 올라오므로 상자 입구 위쪽만 보인다.
            jy = cy + 6 - (84 + 20 * near) * up; bob = 1.3 * np.sin((f - 36) / 24 * 2 * np.pi)
            yaw = 2.5 * (1 - float(ss(22, 36, f))); pitch = .12 * np.sin((f - 36) / 24 * 2 * np.pi)
            J = jar(I.copy(), xx, yy, 160, jy, 1.5, yaw, pitch, bob)
            I = np.where(yy < cy - 25 * s, J, I)
            L = box(np.full_like(I, -1.), xx, yy, 160, cy, s, lift=lift / s)
            carried = yy < cy - lift - 11 * s
            I = np.where((L >= 0) & carried & (lift < 145), L, I)
            hx, hy = (190, cy - lift - 34 * s) if f < 18 else (176, jy - 52 - 60 * float(ss(33, 42, f)))
        else:
            I = box(I, xx, yy, 160, cy, s)
            hx, hy = 190 + 60 * (1 - f / 6), cy - 34 * s - 40 * (1 - f / 6)
        if gloved and f < 42:
            # 손이 화면 가운데로 와도 팔이 끊겨 보이지 않게 더 길게 잇는다.
            hand = np.minimum(glove(xx, yy, hx, hy), capd(xx, yy, (hx + 46, hy - 26), (hx + 240, hy - 89)) - 13)
            I = np.where(hand < 0, .5 + .18 * fbm(xx * .15, yy * .15, 2) - .3 * (hand > -1.5), I)
        res.append(I)
    return res


def shotOpen():
    """인트로: 장갑 낀 손이 상자를 연다."""
    frames = shotOpenAs(True)
    return [out(I * fade(f, 60, 3, 8)) for f, I in enumerate(frames)]


def shotWindow():
    """게임: 플레이어가 상자를 연다. 손은 보이지 않는다."""
    return [out(I) for I in shotOpenAs(False)]


# ---- 경찰서의 책상 ----
def desk(f, zoom, daylight=0.):
    """우편물이 쌓인 경찰서 책상의 밝기를 만든다. 상자는 늘 같은 자리에 있다. daylight가 크면 창밖이 밝다."""
    X = (xx - 176) / zoom + 176; Y = (yy - 104) / zoom + 104
    I = .05 + .03 * fbm(X * .02, Y * .05, 2)
    # 블라인드가 내려진 창
    win = rbox(X, Y, 62, 40, 44, 34, 0)
    slat = (Y % 7) < 4.5
    I = np.where(win < 0, np.where(slat, .1 + .12 * daylight, .45 + .45 * daylight), I)
    I = np.where(np.abs(win) < 1.2, .4, I)
    # 서류장
    cab = rbox(X, Y, 274, 44, 34, 48, 0)
    I = np.where(cab < 0, .12, I)
    I = np.where((cab < 0) & ((np.abs(Y - 28) < .8) | (np.abs(Y - 60) < .8)), .35, I)
    I = np.where((rbox(X, Y, 274, 40, 7, 1.6, 0) < 0) | (rbox(X, Y, 274, 72, 7, 1.6, 0) < 0), .6, I)
    I = np.where(np.abs(cab) < .8, .3, I)
    # 책상과 스탠드 불빛
    top = Y > 88
    pool = np.exp(-((X - 178) / 105) ** 2 - ((Y - 122) / 46) ** 2)
    I = np.where(top, .1 + .34 * pool + .05 * fbm(X * .02, Y * .4, 3), I)
    I = np.where(np.abs(Y - 88) < .9, .5, I)
    cone = (Y > 34) & (Y < 88) & (np.abs(X - 214) < 10 + (Y - 34) * .9)
    I = np.where(cone & (cab > 0), I + .07, I)
    I = np.where(capd(X, Y, (246, 100), (240, 34)) - 1.4 < 0, .5, I)
    I = np.where(capd(X, Y, (240, 34), (218, 24)) - 1.4 < 0, .5, I)
    shade = (Y > 18) & (Y < 34) & (np.abs(X - 214) < 7 + (Y - 18) * .8)
    I = np.where(shade, .55, I)
    I = np.where((np.abs(Y - 34) < 1.2) & (np.abs(X - 214) < 19), .98, I)
    I = np.where(ell(X, Y, 247, 101, 14, 3.5) < 0, .5, I)
    # 흩어진 우편물
    for ex, ey, w, h, r in ((72, 118, 34, 15, .12), (96, 142, 38, 17, -.16), (58, 148, 34, 15, .3), (262, 142, 38, 17, .14), (236, 158, 36, 15, -.1)):
        c, s = np.cos(r), np.sin(r)
        u, v = (X - ex) * c + (Y - ey) * s, -(X - ex) * s + (Y - ey) * c
        d = rbox(u, v, 0, 0, w, h, 1)
        I = np.where(rbox(u - 2, v - 3, 0, 0, w, h, 1) < 0, I * .4, I)
        I = np.where(d < 0, .5 + .45 * pool, I)
        I = np.where((d < 0) & (np.abs(v + h - np.abs(np.abs(u) - w) * h / w) < .8) & (v < 0), .2, I)
        I = np.where((np.abs(d) < .8), .12, I)
        I = np.where(rbox(u, v, w - 7, -h + 6, 4, 4, 0) < 0, .25, I)
    return box(I, X, Y, 172, 122, 1.)


def shotDesk():
    """밤의 경찰서 책상. 우편물 사이에 노끈으로 묶은 작은 상자가 있고, 화면이 천천히 다가간다."""
    n = 48
    return [out(desk(f, 1 + .22 * float(ss(4, 47, f))) * fade(f, n, 5, 3)) for f in range(n)]


# ---- 다음 날 ----
def shotTitle():
    """검은 화면에 "다음 날"이 떠올랐다 사라진다."""
    n = 24; res = []
    img = Image.new("L", (80, 14), 0); d = ImageDraw.Draw(img); d.fontmode = "1"
    d.text((0, 0), "다음 날", font=ImageFont.truetype(articles.FONT, 12), fill=255)
    m = np.array(img) > 127; m = m[:, :np.nonzero(m.any(0))[0].max() + 1]
    m = np.kron(m, np.ones((2, 2), bool)); h, w = m.shape
    for f in range(n):
        I = np.zeros((H, W)); a = float(ss(0, 5, f)) * (1 - float(ss(19, 23, f)))
        I[90 - h // 2:90 - h // 2 + h, 160 - w // 2:160 - w // 2 + w][m] = a
        res.append(out(I))
    return res


def shotStreet():
    """새벽 거리의 돌바닥에 신문 한 장이 탁 놓인다."""
    n = 36; res = []; card = articles.article(HEADLINE, 11, True)
    # 앞으로 갈수록 돌이 커지는 길바닥. 길 끝은 화면 위쪽 밖에 있다.
    deep = 9000 / (yy + 62); gx = (xx - 160) * deep / 60
    row = np.floor(deep / 7); u = (gx + (row % 2) * 9) % 18 - 9; v = deep % 7 - 3.5
    stone = np.maximum(np.abs(u) / 8.2, np.abs(v) / 3.1) ** 2 + (np.minimum(np.abs(u) / 8.2, np.abs(v) / 3.1)) ** 4
    tone = np.sin(np.floor((gx + (row % 2) * 9) / 18) * 7.3 + row * 3.1) * .07
    for f in range(n):
        # 낮은 해가 왼쪽 위에서 비스듬히 들어온다.
        sun = ss(-60, 150, xx * .5 - yy + 100 + f * .6)
        I = np.where(stone > 1, .03, (.2 + tone + .26 * (1 - sun)) * (1.25 - .5 * stone) + .08 * (v < -1.2))
        # 길가의 가로등 그림자가 비스듬히 길게 눕는다.
        I = np.where(np.abs(xx - 286 + (yy - 20) * .7) < 3 + yy * .02, I * .3, I)
        k = f - 8
        if k >= 0:
            slam = 1 + .6 * (1 - float(ss(0, 3, k)))
            cam = (160 + (1 if f % 2 else -1) * 2 * (3 <= k < 5), 90)
            articles.place(I, card, 160, 90, -.05, slam, 1., cam)
        res.append(out(I * fade(f, n, 4, 3)))
    return res


def shotDeskAgain():
    """이튿날 아침의 같은 책상. 같은 자리에 같은 상자가 또 놓여 있다."""
    n = 36
    return [out(desk(f, 1 + .22 * float(ss(0, 35, f)), 1.) * fade(f, n, 4, 3)) for f in range(n)]


def shotChute():
    """상자가 어두운 관을 따라 미끄러져 내려가 어둠 속으로 사라진다. 끝의 8칸은 검은 화면이다."""
    n = 24; res = []; tilt = .5
    c, s = np.cos(tilt), np.sin(tilt)
    u = (xx - 160) * c + (yy - 90) * s; v = -(xx - 160) * s + (yy - 90) * c
    for f in range(n):
        if f >= 16:
            res.append(out(np.zeros((H, W)))); continue
        run = 26 * f
        wall = np.abs(v) > 40
        ring = np.abs(((u + run) % 74) - 37) < 3
        I = np.where(wall, .05 + .03 * fbm((u + run) * .05, v * .05, 2), .1 + .1 * ss(-40, 40, v))
        I = np.where(~wall & ring, .3 + .2 * ss(-40, 40, v), I)
        I = np.where(np.abs(np.abs(v) - 40) < 1.3, .75, I)
        # 속도를 보이는 줄
        I = np.where(~wall & (np.abs(v % 17 - 8) < .6) & (((u + run * 1.6 + np.floor(v / 17) * 53) % 150) < 40), .6, I)
        bu = -150 + 300 * float(ss(-2, 17, f))
        I = box(I, u, v, bu, 17 + (f % 2), .95)
        res.append(out(I * (1 - .8 * float(ss(9, 16, f))) * fade(f, n, 2, 0)))
    return res

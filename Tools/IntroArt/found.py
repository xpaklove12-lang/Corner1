"""시신을 찾았을 때의 보상 장면(철길 아래 창고, 손전등, 증거 봉투, 다음 날 기사, 8번 쟁반)을 320x180 흑백 점 무늬 칸으로 그린다. 실행은 make.py로 한다."""
import numpy as np

import articles
import crow
from dots import H, W, capd, ell, fade, fbm, out, rbox, ss

yy, xx = np.mgrid[0:H, 0:W].astype(float)

HEADLINE = "경찰, '까마귀' 다음 현장 처음으로 먼저 찾아"


# ---- 철길 아래 창고 입구 ----
def shotOutside():
    """철길 다리 아래 창고 입구. 다리 위로 기차 창 불빛이 줄지어 지나가고, 멀리 종탑이 보인다."""
    n = 36; res = []
    for f in range(n):
        X = xx + f * .2; Y = yy
        I = .1 + .12 * ss(120, 0, Y) + .12 * ss(.5, .8, fbm(X * .01 + f * .01, Y * .03, 4))
        # 멀리 보이는 종탑
        tower = np.minimum(rbox(X, Y, 262, 70, 6, 30, 0), capd(X, Y, (262, 30), (262, 38)) - 5)
        I = np.where(tower < 0, .05, I)
        I = np.where(rbox(X, Y, 262, 52, 2.2, 3, 1) < 0, .35, I)
        # 창고 벽과 문
        wall = rbox(X, Y, 130, 128, 120, 40, 0)
        I = np.where(wall < 0, .08 + .05 * (((X // 9) % 2) == 0) * ss(90, 160, Y), I)
        door = rbox(X, Y, 118, 140, 22, 30, 0)
        I = np.where(door < 0, .015, I)
        I = np.where((door > 0) & (door < 1.2) & (Y > 108), .3, I)
        # 경찰 통제선
        ty = 150 + (X - 118) * .04
        I = np.where((np.abs(Y - ty) < 1.2) & (np.abs(X - 118) < 46), np.where((X // 4) % 2 == 0, .95, .1), I)
        # 땅
        I = np.where(Y > 168, .04 + .05 * fbm(X * .2, Y * .5, 2), I)
        # 다리: 상판과 기둥
        deck = (Y > 54) & (Y < 72)
        I = np.where(deck, .03, I)
        I = np.where((np.abs(Y - 54) < .8), .4, I)
        for px in range(-40, 420, 110):
            I = np.where((np.abs(X - px) < 7) & (Y > 72) & (Y < 168), .025, I)
        # 지나가는 기차: 다리 위의 차량과 줄지은 창 불빛
        car_y = 44
        tx = X - (f * 9 - 120)
        train = (Y > car_y - 10) & (Y < 54) & (tx > 0) & (tx < 520)
        I = np.where(train, .02, I)
        win = train & (np.abs(Y - (car_y - 3)) < 3) & ((tx % 26) > 6) & ((tx % 26) < 20) & ((tx % 130) > 10)
        I = np.where(win, .9, I)
        # 다리 아래로 떨어지는 창 불빛 자국
        glow = ((tx % 26) > 6) & ((tx % 26) < 20) & (tx > 0) & (tx < 520) & (Y > 72) & (Y < 92)
        I = np.where(glow & (wall >= 0), I + .12 * ss(92, 72, Y), I)
        res.append(out(I * fade(f, n, 6, 3)))
    return res


# ---- 창고 안의 손전등 ----
def cone(X, Y, ox, oy, ang, half=.16, reach=260):
    """ox,oy에서 ang 쪽으로 뻗는 손전등 빛의 밝기 0..1."""
    dx, dy = X - ox, Y - oy
    d = np.hypot(dx, dy) + 1e-6
    a = np.arctan2(dy, dx) - ang
    a = (a + np.pi) % (2 * np.pi) - np.pi
    return ss(half, half * .55, np.abs(a)) * ss(reach, 30, d)


def shotInside():
    """어두운 창고 안을 손전등 빛 세 줄기가 훑다가, 기름 얼룩진 바닥 위의 덮인 천에서 멈춘다."""
    n = 48; res = []
    body = (196, 128)
    for f in range(n):
        X = xx; Y = yy
        base = .015 + .02 * fbm(X * .05, Y * .05, 3)
        floor = Y > 96 + .02 * X
        # 바닥의 기름 얼룩과 벽의 선반
        stain = ss(.58, .64, fbm(X * .03 + 4, Y * .09, 4)) * floor
        tex = np.where(floor, .5 + .25 * fbm(X * .2, Y * .4, 3) - .35 * stain, .4 + .2 * (((X // 22) % 2) == 0) * (Y > 40) * (Y < 90))
        tex = np.where(~floor & (np.abs(Y - 62) < 1.2), .7, tex)
        # 덮인 천
        lump = np.minimum(ell(X, Y, body[0], body[1], 58, 11), ell(X, Y, body[0] - 52, body[1] - 3, 12, 9))
        lump = np.minimum(lump, ell(X, Y, body[0] + 40, body[1] - 6, 14, 7))
        tex = np.where(lump < 0, .85 + .12 * np.sin(X * .35 + fbm(X * .08, Y * .2) * 5), tex)
        tex = np.where((lump < 0) & (lump > -1.4) & (Y > body[1]), .3, tex)
        # 세 줄기의 빛이 바닥에 둥근 자국을 그리며 훑다가 천에 모인다. 빛 줄기 자체는 옅게 보인다.
        settle = float(ss(20, 38, f))
        light = np.zeros_like(X); haze = np.zeros_like(X)
        for k, (ox, oy, ph) in enumerate(((-40, 200, 0.), (360, 200, 2.1), (160, 240, 4.2))):
            wander = np.array([160 + 110 * np.sin(f * .11 + ph), 120 + 26 * np.sin(f * .19 + ph * 1.7)])
            sx, sy = wander * (1 - settle) + np.array([body[0] + (k - 1) * 30, body[1] - 2]) * settle
            pool = np.hypot((X - sx) / (40 + 16 * settle), (Y - sy) / (22 + 6 * settle))
            light = np.maximum(light, ss(1., .7, pool))
            ang = np.arctan2(sy - oy, sx - ox)
            beam = cone(X, Y, ox, oy, ang, .09, 900) * (np.hypot(X - ox, Y - oy) < np.hypot(sx - ox, sy - oy))
            haze = np.maximum(haze, beam)
        I = base + .1 * haze + tex * light * 1.05
        # 빛 줄기 안 먼지
        r = np.random.default_rng(f // 2)
        for _ in range(40):
            px, py = r.random() * W, r.random() * H
            I = np.where((np.abs(X - px) < .6) & (np.abs(Y - py) < .6) & (haze > .3), .9, I)
        res.append(out(I * fade(f, n, 4, 4)))
    return res


# ---- 증거 봉투에 담기는 기계눈 ----
def glove(X, Y, cx, cy):
    """장갑 낀 손의 거리. 엄지와 검지가 cx,cy에서 무언가를 집는다."""
    d = ell(X, Y, cx + 34, cy - 26, 24, 15)
    d = np.minimum(d, capd(X, Y, (cx + 46, cy - 26), (cx + 120, cy - 50)) - 13)
    d = np.minimum(d, capd(X, Y, (cx + 22, cy - 16), (cx + 6, cy - 4)) - 5)
    d = np.minimum(d, capd(X, Y, (cx + 18, cy - 34), (cx + 4, cy - 14)) - 4.5)
    for k in range(3):
        d = np.minimum(d, capd(X, Y, (cx + 32 + k * 8, cy - 32), (cx + 24 + k * 9, cy - 12 + k * 2)) - 4)
    return d


def shotBag():
    """장갑 낀 손이 기계눈을 집어 "8"이 적힌 증거 봉투에 넣는다."""
    n = 36; res = []
    for f in range(n):
        X = xx; Y = yy
        I = .06 + .04 * fbm(X * .03, Y * .03, 3)
        # 증거 봉투: 투명한 비닐과 흰 표
        bag = rbox(X, Y, 150, 128, 56, 46, 4)
        inbag = bag < 0
        I = np.where(inbag, I + .1 + .06 * (np.sin(X * .2 + Y * .1) > .8), I)
        I = np.where(np.abs(bag) < .8, .7, I)
        I = np.where(inbag & (np.abs(Y - 92) < 2.5), .35, I)
        label = rbox(X, Y, 172, 150, 24, 14, 1)
        I = np.where(label < 0, .92, I)
        for k in range(3):
            I = np.where((np.abs(Y - (142 + k * 5)) < .5) & (X > 152) & (X < 178), .35, I)
        I = np.where(crow.digit(X, Y, 184, 138, 8), .02, I)
        I = np.where(crow.digit(X + 1, Y, 184, 138, 8), .02, I)
        # 눈이 손에서 봉투 안으로 내려간다.
        drop = float(ss(10, 26, f))
        ex, ey = 132, 52 + 70 * drop
        e, inside = crow.mech_eye(X, Y, ex, ey, 16, f)
        I = np.where(inside, e * (1 - .25 * (ey > 92) * inbag), I)
        hy = 52 + 30 * drop - 10 * float(ss(26, 34, f))
        hx = ex - 8 * float(ss(26, 34, f))
        hand = glove(X, Y, hx, hy)
        I = np.where(hand < 0, .5 + .18 * fbm(X * .15, Y * .15, 2) - .2 * (hand > -1.5), I)
        light = .35 + .8 * np.exp(-((X - 150) ** 2 + (Y - 100) ** 2) / 110 ** 2)
        res.append(out(I * light * fade(f, n, 3, 3)))
    return res


# ---- 다음 날 기사 ----
def shotNews():
    """다음 날의 기사 한 장이 어두운 바닥에 탁 놓인다."""
    n = 24; res = []
    card = articles.article(HEADLINE, 11, True)
    for f in range(n):
        I = .05 + .04 * fbm(xx * .02, yy * .02, 3)
        slam = 1 + .45 * (1 - float(ss(0, 3, f)))
        cam = (160 + (1 if f % 2 else -1) * 2 * (f < 2), 90)
        articles.place(I, card, 160, 90, 0., slam, 1., cam)
        res.append(out(I * fade(f, n, 0, 3)))
    return res


# ---- 감식반 책상의 8번 쟁반 ----
def shotTray():
    """인트로의 7번 쟁반 옆 빈 8번 쟁반에 기계눈이 놓이고, 화면이 어두워진다."""
    n = 24; res = []; gap = 96
    for f in range(n):
        camx = 160 + 6.5 * gap + 30 * float(ss(0, 18, f)); s = 1.35
        X = (xx - 160) / s + camx; Y = (yy - 92) / s + 92
        I = .1 + .06 * fbm(X * .03, Y * .03, 4)
        lamp = .35 + .9 * np.exp(-((X - camx) ** 2 + ((Y - 92) * 1.6) ** 2) / 120 ** 2)
        for k in range(5, 8):
            tx = 160 + k * gap
            tray = rbox(X, Y, tx, 92, 38, 30, 6)
            I = np.where(tray < 0, .46 + .1 * ss(-6, 0, tray), I)
            I = np.where((tray < -3) & (tray > -4.2), .22, I)
            I = np.where(np.abs(tray) < .8, .82, I)
            I = np.where((tray > .8) & (tray < 3.5) & (Y > 92), .03, I)
            tag = rbox(X, Y, tx + 26, 62, 7, 8, 1)
            I = np.where(tag < 0, .9, I)
            I = np.where(crow.digit(X, Y, tx + 23, 55, k + 1), .02, I)
            if k < 7:
                e, inside = crow.mech_eye(X, Y, tx - 2, 96, 15, f)
            else:
                # 8번 쟁반의 눈은 위에서 내려와 놓인다.
                land = float(ss(4, 12, f))
                R = 15 * (1.5 - .5 * land)
                e, inside = crow.mech_eye(X, Y, tx - 2, 96 - 14 * (1 - land), R, f)
                if land > .99:
                    I = np.where((np.hypot(X - tx + 2 - 4, Y - 96 - 5) < 17) & ~inside & (tray < -4), I * .55, I)
            I = np.where(inside, e, I)
            if k < 7:
                I = np.where((np.hypot(X - tx + 2 - 4, Y - 96 - 5) < 17) & ~inside & (tray < -4), I * .55, I)
        res.append(out(I * lamp * fade(f, n, 3, 8)))
    return res


# ---- 헛걸음 ----
def shotEmpty():
    """어두운 빈터를 손전등 빛 세 개가 흩어져 훑다가, 아무것도 찾지 못하고 하나씩 아래로 내려가며 꺼진다. 어느 장소에나 쓰도록 배경을 알아볼 것은 그리지 않는다."""
    n = 48; res = []
    for f in range(n):
        X = xx; Y = yy
        base = .012 + .015 * fbm(X * .05, Y * .05, 3)
        floor = Y > 92 + .03 * X
        tex = np.where(floor, .42 + .25 * fbm(X * .18 + 9, Y * .35, 3), .25 + .1 * fbm(X * .05, Y * .05, 2))
        # 바닥에 흩어진 잔돌과 풀
        tex = np.where(floor & (fbm(X * .6, Y * .9, 2) > .72), .8, tex)
        light = np.zeros_like(X); haze = np.zeros_like(X)
        for k, (ox, oy, ph) in enumerate(((-40, 200, 0.), (360, 200, 2.1), (160, 240, 4.2))):
            # 빛마다 조금씩 늦게 아래로 내려가며 꺼진다.
            drop = float(ss(22 + k * 4, 32 + k * 4, f))
            spread = 1 - .6 * drop
            sx = 160 + 120 * np.sin(f * .14 + ph) * spread + (k - 1) * 60 * drop
            sy = 118 + 28 * np.sin(f * .23 + ph * 1.7) + 60 * drop
            on = 1 - float(ss(28 + k * 4, 34 + k * 4, f))
            pool = np.hypot((X - sx) / 40, (Y - sy) / 22)
            light = np.maximum(light, ss(1., .7, pool) * on)
            ang = np.arctan2(sy - oy, sx - ox)
            beam = cone(X, Y, ox, oy, ang, .09, 900) * (np.hypot(X - ox, Y - oy) < np.hypot(sx - ox, sy - oy))
            haze = np.maximum(haze, beam * on)
        I = base + .1 * haze + tex * light * 1.05
        res.append(out(I * fade(f, n, 3, 10)))
    return res

"""시신을 찾았을 때의 보상 장면(철길 아래 창고, 손전등, 시신의 왼손)을 320x180 흑백 점 무늬 칸으로 그린다. 실행은 make.py로 한다."""
import numpy as np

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


# ---- 시신의 왼손 ----
def glove(X, Y, cx, cy):
    """장갑 낀 손의 거리. 엄지와 검지가 cx,cy에서 무언가를 집는다."""
    d = ell(X, Y, cx + 34, cy - 26, 24, 15)
    d = np.minimum(d, capd(X, Y, (cx + 46, cy - 26), (cx + 120, cy - 50)) - 13)
    d = np.minimum(d, capd(X, Y, (cx + 22, cy - 16), (cx + 6, cy - 4)) - 5)
    d = np.minimum(d, capd(X, Y, (cx + 18, cy - 34), (cx + 4, cy - 14)) - 4.5)
    for k in range(3):
        d = np.minimum(d, capd(X, Y, (cx + 32 + k * 8, cy - 32), (cx + 24 + k * 9, cy - 12 + k * 2)) - 4)
    return d


def dead_hand(X, Y, cx, cy):
    """천 밖으로 나온 왼손의 거리. 손바닥이 보이고 손가락은 오른쪽, 엄지는 위쪽이다. cx,cy는 손바닥 가운데다."""
    d = ell(X, Y, cx, cy, 25, 20)
    d = np.minimum(d, capd(X, Y, (cx - 14, cy + 1), (cx - 110, cy - 4)) - 14)
    for k, (dy, reach, drop) in enumerate(((-14, 44, 5), (-5, 52, 9), (4, 49, 12), (12, 40, 14))):
        knuckle = (cx + 15, cy + dy); mid = (cx + 15 + reach * .5, cy + dy + drop * .2)
        d = np.minimum(d, np.minimum(capd(X, Y, knuckle, mid) - 5.2, capd(X, Y, mid, (cx + 12 + reach, cy + dy + drop)) - 4.6))
    thumb = np.minimum(capd(X, Y, (cx - 12, cy - 11), (cx + 4, cy - 25)) - 7, capd(X, Y, (cx + 4, cy - 25), (cx + 20, cy - 31)) - 5)
    return np.minimum(d, thumb)


def shotHand():
    """장갑 낀 손이 천 밖으로 나온 시신의 왼손을 살짝 든다. 손바닥에 덴 자국이 겹겹이 보인다."""
    n = 36; res = []
    for f in range(n):
        X, Y = xx, yy
        lift = 14 * float(ss(8, 22, f)); s = 1.25 + .2 * float(ss(14, 35, f))
        X = (X - 170) / s + 170; Y = (Y - 92) / s + 92
        I = .07 + .07 * fbm(X * .12, Y * .25, 3)
        cx, cy = 168, 100 - lift
        d = dead_hand(X, Y, cx, cy)
        shadow = dead_hand(X - 4, Y - 7 - lift, cx, cy)
        I = np.where(shadow < 0, .02, I)
        skin = .74 + .1 * fbm(X * .1, Y * .1, 2) - .25 * ss(-6, 0, d) * (Y > cy)
        # 손가락 사이와 마디의 골
        for dy, reach in ((-9.5, 30), (-.5, 34), (8, 30)):
            skin = np.where((np.abs(Y - (cy + dy + (X - cx - 20) * .13)) < .8) & (X > cx + 20) & (X < cx + 22 + reach), .1, skin)
        # 손금
        crease = np.abs(np.hypot(X - cx + 16, Y - cy + 22) - 24)
        skin = np.where((crease < .7) & (X < cx + 6) & (Y > cy - 12), .25, skin)
        # 덴 자국: 뜨거운 판에 닿은 길쭉한 흉터가 손바닥에 겹겹이 나 있다. 오래된 것은 옅고 새것은 짙다.
        for bx, by, tilt, long, tone in ((-6, 9, .15, 15, .56), (7, 5, -.2, 17, .48), (0, -3, .1, 16, .4), (11, -8, -.12, 13, .3)):
            u = (X - cx - bx) * np.cos(tilt) + (Y - cy - by) * np.sin(tilt); v = -(X - cx - bx) * np.sin(tilt) + (Y - cy - by) * np.cos(tilt)
            scar = rbox(u, v, 0, 0, long, 3.6, 3.4) + 1.2 * (fbm(X * .25 + bx, Y * .25, 2) - .5)
            skin = np.where(scar < 0, tone, skin)
            skin = np.where(np.abs(scar) < .55, .08, skin)
        I = np.where(d < 0, skin, I)
        I = np.where(np.abs(d) < .8, .05, I)
        # 손목을 덮은 천
        fold = 104 + 4 * np.sin(Y * .13) + 2 * np.sin(Y * .4)
        cloth = X < fold
        I = np.where(cloth, .62 + .25 * np.sin(X * .16 + fbm(X * .05, Y * .05, 2) * 6 + Y * .05), I)
        I = np.where(np.abs(X - fold) < 1.2, .08, I)
        # 아래에서 손끝을 받치는 장갑
        gx, gy = cx + 38, cy + 24 + 26 * (1 - float(ss(0, 8, f)))
        g = np.minimum(capd(X, Y, (gx, gy), (gx + 70, gy + 44)) - 15, ell(X, Y, gx + 4, gy + 2, 22, 12))
        for k in range(3):
            g = np.minimum(g, capd(X, Y, (gx - 4 + k * 9, gy - 2), (gx - 20 + k * 9, gy - 7)) - 5)
        thumb = capd(X, Y, (gx + 16, gy - 2), (gx + 10, gy - 22)) - 5
        g = np.where(d < -1, 1, g); g = np.minimum(g, thumb)
        I = np.where(g < 0, .42 + .14 * fbm(X * .15, Y * .15, 2), I)
        I = np.where(np.abs(g) < .8, .03, I)
        light = .25 + .95 * np.exp(-((X - 172) ** 2 + ((Y - 92) * 1.3) ** 2) / 88 ** 2)
        res.append(out(I * light * fade(f, n, 3, 6)))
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

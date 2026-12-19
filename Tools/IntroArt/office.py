"""큰 집무실. 불타는 바깥이 보이는 창을 등지고 책상 앞에 앉은 사람이 책상 위의 권총을 들어 머리에 겨눈다."""
from camp import *
from people import Body, hand, ik, person, unit

OX, OY, OZ = 4., 3.6, 8.                                   # 방의 반폭, 높이, 깊이
WX, WY0, WY1 = 2.1, .72, 3.05                              # 창의 반폭, 아래, 위
DESK_Y, GUN_AT = .775, V(-.10, .797, 1.93)


def office(ro, rd):
    """집무실 안쪽 면의 거리, 위치, 법선, 밝기, 번호. 창은 6번이다."""
    d = np.where(np.abs(rd) < 1e-9, 1e-9, rd); lo, hi = V(-OX, 0, 0), V(OX, OY, OZ)
    t3 = np.where(d > 0, (hi - ro) / d, (lo - ro) / d); k = t3.argmin(1); t = t3.min(1)
    x = ro + rd * t[:, None]; n = np.zeros_like(x); r = np.arange(len(x)); n[r, k] = -np.sign(d[r, k]); X, Y, Z = x.T
    side, back, floor, ceil = k == 0, (k == 2) & (d[:, 2] < 0), (k == 1) & (d[:, 1] < 0), (k == 1) & (d[:, 1] > 0)
    al = .42 + .16 * fbm(X * 2 + Z, Y * 2)
    win = back & (np.abs(X) < WX) & (Y > WY0) & (Y < WY1)
    bar = win & ((np.abs((X + WX) % 1.05 - .02) < .035) | (np.abs(Y - 2.3) < .03))
    drape = back & ~win & (np.abs(X) < WX + .62) & (np.abs(X) > WX - .02) & (Y < 3.25); al = np.where(drape, .30 + .30 * np.sin(X * 46 + 2 * np.sin(Y * 1.3)), al)
    al = np.where(back & (np.abs(X) < WX + .7) & (Y > WY1) & (Y < 3.25), .35, al)
    wain = (back & ~win & ~drape | side) & (Y < .95); u = np.where(side, Z, X); al = np.where(wain, .30, al)
    al = np.where(wain & ((np.abs(Y - .93) < .02) | (((u + 50) % .8 > .08) & ((u + 50) % .8 < .10)) | (((u + 50) % .8 > .70) & ((u + 50) % .8 < .72))), .7, al)
    shelf = side & (Z > .7) & (Z < 5.2) & (Y < 2.9)                                  # 책장
    row = np.floor(Y / .41); col = np.floor(Z / .052 + row * 7); tall = .24 + .12 * LAT[row.astype(int) % 64, col.astype(int) % 64]
    book = (Y % .41 < tall) & (LAT[col.astype(int) % 64, (row.astype(int) + 9) % 64] > .12); al = np.where(shelf, np.where(book, .18 + .75 * LAT[(col * 3).astype(int) % 64, row.astype(int) % 64], .04), al)
    al = np.where(shelf & ((Y % .41 > .385) | (Z % 1.125 < .05)), .55, al)
    rug = floor & (np.abs(X) < 2.5) & (Z > .8) & (Z < 5.6); al = np.where(floor, .50 * (.6 + .7 * fbm(X * 9, Z * 1.2)), al); al = np.where(floor & (X % .22 < .012), .12, al)
    al = np.where(rug, .34 + .10 * fbm(X * 12, Z * 12), al); al = np.where(rug & ((np.abs(np.abs(X) - 2.3) < .05) | (np.abs(Z - 5.4) < .05)), .75, al)
    al = np.where(ceil, .16, al); al = np.where(bar, .04, al)
    ident = np.where(side, 1, np.where(back, np.where(bar, 7, np.where(win, 6, 3)), np.where(floor, 4, np.where(ceil, 5, 7))))
    return t, x, n, al, ident


def outside(X, Y, f):
    """창밖의 불타는 수용소. 아래는 불, 위는 불빛을 받은 연기"""
    smoke = fbm(X * .9 - f * .012, Y * 1.1 - f * .03, 5); I = .20 + .75 * ss(.35, .75, smoke) * np.exp(-np.maximum(Y - 1.1, 0) * .75)
    top = .95 + 1.05 * ss(.3, .75, fbm(X * 1.5 + 5, np.full_like(X, f * .07), 3)); n = fbm(X * 2.6, Y * 2.2 - f * .16, 4)
    I = np.maximum(I, ss(-.15, .5, top - Y + (n - .5) * 1.1) * (.62 + .5 * n))
    roof = .80 + .16 * (np.floor(X * 1.4 + 3) % 2) + .05 * (np.floor(X * 5) % 3 == 0); return np.where(Y < roof, .30, I)


def gun(sc, c, fwd, up, ident=70):
    """권총. c는 손잡이 가운데, fwd는 총구 쪽, up은 가늠쇠 쪽"""
    s = np.cross(fwd, up); A = [fwd, up, s]; at = lambda f, u: c + fwd * f + up * u
    sc.box(at(.065, .078), (.112, .0175, .0145), A, ident, .50); sc.box(at(.060, .052), (.100, .010, .012), A, ident, .22)
    sc.box(at(.168, .099), (.006, .005, .003), A, ident, .9); sc.box(at(-.036, .099), (.006, .005, .008), A, ident, .9)
    g = unit(up + fwd * .22); sc.box(c - fwd * .004, (.024, .058, .0165), [unit(np.cross(g, s)), g, s], ident, .14)
    for a, b in (((.030, .040), (.040, .010)), ((.040, .010), (.074, .012)), ((.074, .012), (.082, .042))): sc.cap(at(*a), at(*b), .0042, ident, .35)
    sc.cap(at(.048, .042), at(.053, .020), .0036, ident, .6)


def furniture(sc):
    I3 = np.eye(3)
    sc.box((0, DESK_Y - .03, 2.22), (1.32, .03, .56), I3, 60, .62)                    # 상판
    sc.box((0, DESK_Y - .085, 2.22), (1.26, .025, .51), I3, 61, .30)
    for s in (-1, 1): sc.box((s * .92, .34, 2.22), (.32, .34, .48), I3, 62, .46)
    sc.box((0, .42, 2.60), (.62, .27, .03), I3, 62, .40)
    for s in (-1, 1):
        for y, h in ((.53, .11), (.22, .15)): sc.box((s * .92, y, 2.705), (.25, h, .008), I3, 63, .62)
    for x in (-.31, .31): sc.box((x, .42, 2.635), (.25, .19, .008), I3, 63, .56)
    sc.box((0, .80, 1.02), (.33, .30, .06), I3, 64, .10)                              # 의자 등받이
    for s in (-1, 1): sc.cap((s * .36, .70, 1.1), (s * .36, .68, 1.5), .035, 64, .12)
    sc.cap((.86, DESK_Y, 2.1), (.86, DESK_Y + .02, 2.1), .085, 65, .35); sc.cap((.86, DESK_Y, 2.1), (.86, 1.12, 2.1), .012, 65, .8)    # 책상 등
    sc.cap((.70, 1.13, 2.1), (1.02, 1.13, 2.1), .055, 66, .9)
    for i, (x, z, a) in enumerate(((-.72, 2.25, .1), (-.70, 2.22, -.15), (-.74, 2.24, .25))): sc.box((x, DESK_Y + .012 + i * .022, z), (.12, .010, .16), [[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]], 67 + i % 2, (.85, .3, .7)[i])
    sc.box((.52, DESK_Y + .003, 2.42), (.11, .002, .15), [[.97, 0, .24], [0, 1, 0], [-.24, 0, .97]], 68, .95)


def sitter(lean, wr, fwd, palm, curl, shake=0., holding=False):
    """책상 앞에 앉아 고개를 숙인 사람. lean이 1이면 책상 쪽으로 숙이고 0이면 등을 세운다."""
    b = Body(24, .30); b.holding = holding; m = lambda p, q: V(*p) * (1 - lean) + V(*q) * lean; h = V(shake, 0, 0)
    sR, sL = m((-.205, 1.10, 1.34), (-.205, 1.03, 1.50)), m((.205, 1.09, 1.34), (.205, 1.02, 1.50)); wl = V(.27, DESK_Y + .035, 1.93)
    j = dict(pelvis=V(0, .53, 1.24), chest=m((0, .95, 1.33), (0, .90, 1.45)), neck=m((0, 1.15, 1.37), (0, 1.08, 1.53)), head=m((.0, 1.285, 1.455), (0, 1.18, 1.655)) + h,
             shR=sR, wrR=wr, elR=ik(sR, wr, .30, .275, V(-1, -.75, .1)), shL=sL, wrL=wl, elL=ik(sL, wl, .30, .275, V(1, -.5, 0)))
    up = unit(m((0, .90, .44), (0, .72, .69))); person(b, j, V(0, -.1, 1), up, unit(m((0, -.44, .90), (0, -.69, .72))), hands=False)
    hand(b, wr, fwd, palm, curl, 1, 1.08); hand(b, wl, V(-.90, -.04, .42), V(0, -1, 0), .22, -1, 1.1, 1.5); return b


def held(c, fwd, up):
    """권총을 쥔 손목 위치와 손바닥 방향"""
    s = np.cross(fwd, up); return c - fwd * .088 + s * .036 - up * .004, -s


def frame(cam, body, f, gunpose, outline=0., fill=.55):
    """한 칸. 창밖의 불이 뒤에서, 책상 등이 책상 위를 비춘다."""
    sc = Scene(); furniture(sc); gun(sc, *gunpose); sc.body(body); g = gbuf(sc, cam, office); X, Y, Z = g['x'].T; i = g['id']
    wood = (i >= 60) & (i <= 63); g['al'] = np.where(wood, g['al'] * (.55 + .85 * fbm(X * 1.6 + 3 * fbm(X * .7, Z * 2, 2), Z * 16 + Y * 22, 3)), g['al'])
    k = flick(f, 4); I = lit(sc, g, V(0, 2.1, .25), 1.15, 2.6, .05) * (.65 + .5 * k)
    lamp = lit(sc, g, V(.86, 1.06, 2.1), 1.7, .75, .1) * ss(1.10, .98, Y)
    shade, sc.sh = sc.sh, []; lamp = .3 * lamp + .7 * lit(sc, g, V(.86, 1.06, 2.1), 1.7, .75, .1) * ss(1.10, .98, Y); sc.sh = shade    # 사람의 그림자는 옅게
    I = I + lamp + lit(sc, g, V(2.2, 2.9, 6.2), fill, 4.5, .3) + .05 * g['al'] + np.where((i == 3) | (i == 64), .24 if fill < 1 else .10, 0)    # 벽과 의자는 실루엣보다 밝게
    facing = np.abs((g['n'] * g['rd']).sum(1)); I = I + (i == 70) * (1 - facing) ** 2.2 * (.50 + .3 * k)
    c, _, up = gunpose; butt = (i == 70) & ((g['x'] - c) @ up < .028) & body.holding; I = np.where((i >= 200) | butt, 0, I)                                                   # 사람은 옷도 얼굴도 보이지 않는 검은 그림자다
    I = np.where(i == 66, .8, I); I = np.where(i == 6, outside(X, Y, f), I)
    im = I.reshape(H, W); e = contour(g); im = np.where(e, im * .15, im); im = tone(im)
    if outline:                                                                    # 권총 둘레를 밝은 선으로 살린다
        q = ((i == 70) & ~butt).reshape(H, W); dark = (i != 6).reshape(H, W); o = np.zeros_like(q)
        for ax in (0, 1):
            for s in (-1, 1): o |= q & ~np.roll(q, s, ax)
        im = np.where(o & dark, outline, im)
    return im


def shotC():
    cam = camera((.70, 1.46, 5.0), (.06, 1.16, 1.2), 41); fwd, up = unit(V(1, 0, .12)), V(0, 0, -1); up = unit(up - (up @ fwd) * fwd); sp = Sparks(0, 1); out = []
    body = sitter(.6, V(-.37, DESK_Y + .035, 1.90), unit(V(.80, -.05, .60)), V(0, -1, 0), .35)
    for f in range(72): out.append(dither(frame(cam, body, f, (GUN_AT, fwd, up), .95, 1.5) - .012))
    return out


def shotD():
    """0~29: 책상 위에서 권총을 쥔다. 30~83: 들어서 머리에 겨눈다."""
    out = []; f0 = unit(V(1, 0, .12)); u0 = V(0, 0, -1); u0 = unit(u0 - (u0 @ f0) * f0); rest = V(-.37, DESK_Y + .035, 1.90)
    near = camera((.30, 1.36, 2.80), (-.06, .80, 1.90), 27); mid = camera((.28, 1.33, 3.55), (-.06, 1.13, 1.4), 31)
    for f in range(84):
        if f < 30:
            a, lift = ss(2, 12, f), ss(17, 31, f); th = lift * .5; fw = unit(f0 + V(0, .12 * lift, 0)); up = unit(u0 * np.cos(th) + V(0, 1, 0) * np.sin(th)); up = unit(up - (up @ fw) * fw)
            c = GUN_AT + V(-.03, .20, -.03) * lift; wr, palm = held(c, fw, up); away = 1 - a
            w = rest * away + wr * a + V(0, .07 * np.sin(np.pi * a), 0); hf = unit(unit(V(.80, -.05, .60)) * away + fw * a); body = sitter(1, w, hf, palm, .35 + .75 * ss(9, 16, f), holding=f > 12); cam = near
        else:
            t = ss(28, 50, f); th = np.pi / 2 * ss(0, .7, t); shake = .0016 * np.sin(f * 2.1) * (f > 50); fw = unit(f0 * (1 - t) + V(1, .10, .06) * t); up = unit(u0 * np.cos(th) + V(0, 1, 0) * np.sin(th)); up = unit(up - (up @ fw) * fw)
            end = V(-.295, 1.215, 1.43); c = GUN_AT + V(-.06, .20, -.05); c = c * (1 - t) + end * t + V(-.10, 0, .05) * np.sin(np.pi * t) + V(shake, shake, 0); wr, palm = held(c, fw, up)
            body = sitter(1 - t, wr, fw, palm, 1.1, shake * .5, True); cam = mid
        out.append(dither(frame(cam, body, f, (c, fw, up), .95) - .012))
    return out

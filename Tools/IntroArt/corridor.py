"""불타는 복도. 밖에서 잠긴 문, 쓰러진 한 사람, 시신이 가득한 복도."""
from camp import *
from people import lying, slumped


def flame(u, v, f, seed, asp=3.):
    """불꽃 하나의 밝기. u는 -1~1(가로), v는 0~1(아래에서 위), asp는 높이/반폭. 여러 갈래의 혀가 따로 오르내린다."""
    vv = np.clip(v, 0, 1.2); y = vv * asp
    x = u + (fbm(y * .8 - f * .22 + seed * 3.1, u * .6 + seed * 5.3, 3) - .5) * 1.5 * vv ** .8
    top = (.18 + 1.25 * ss(.28, .74, fbm(x * 2.3 + seed * 7.7, np.full_like(v, f * .13 + seed), 3))) * np.clip(1 - x * x, 0, 1) ** .6
    b = 1 - vv / np.maximum(top, .02); n = fbm(x * 3.2 + seed, y * 1.3 - f * .34, 4)
    I = ss(-.05, .55, b + (n - .5) * 1.5) * (.42 + .95 * ss(.32, .66, n))
    foot = .05 * fbm(u * 5 + seed, np.full_like(v, f * .2), 2)
    return np.where((v > foot - .03) & (b > -.4) & (np.abs(x) < 1), I, 0)


def fires_on(cam, g, fires):
    """불꽃마다 화면 좌표와 가려짐을 미리 구한다."""
    pos, fw, r, u, k = cam['pos'], cam['f'], cam['r'], cam['u'], cam['s']; py, px = np.mgrid[0:H, 0:W]; T = g['t'].reshape(H, W); out = []
    for i, (p, w, h) in enumerate(fires):
        d = V(*p) - pos; z = d @ fw
        if z < .3: continue
        sc_ = H / 2 / (k * z); cx = W / 2 + (d @ r) * sc_; by = H / 2 - (d @ u) * sc_
        out.append(((px + .5 - cx) / (w * sc_), (by - py) / (h * sc_), T > np.linalg.norm(d) - .25, i * 1.37 + p[2], h / w))
    return out


def burning(sc, cam, L, n, start, fires, lights, width=.75, power=2.2, reach=3., ceil=.0, seed=1, spark=40, extra=None, gain=1., floor=.5):
    """비상등과 불빛이 함께 비추는 장면"""
    L = V(*L); g = gbuf(sc, cam); g['al'] = np.where(g['id'] == 4, g['al'] * floor, g['al']); s0 = lit(sc, g, L, power, reach); az = np.arctan2(*(g['x'] - L)[:, [0, 2]].T); bz, bd = beamprep(g, L)
    ls = [lit(sc, g, V(*p), q, rr) for p, q, rr in lights]; e = contour(g); fl = fires_on(cam, g, fires); sp = Sparks(spark, seed); out = []
    X, Y, Z = g['x'].T; top = (g['id'] == 5) | ((g['id'] < 3) & (Y > 1.75)); yy, xx = np.mgrid[0:H, 0:W]; fog = np.exp(-g['t'] * .03)
    for f in range(n):
        a = start + 2 * np.pi * f / TURN
        I = s0 * (beam(az, a, width) + .01) * fog + .30 * (bd * beam(bz, a, width * .55)).sum(1)
        for i, q in enumerate(ls): I = I + q * flick(f, seed + i * 3.7) * gain
        im = I.reshape(H, W); im = np.where(e, im * .12, im)
        if ceil:                                           # 천장과 벽 위쪽을 타고 흐르는 불
            c = ss(.50, .72, fbm(np.where(g['id'] == 5, X, Y) * 1.7 + 3, Z * .9 - f * .075, 4)) * top * ss(10.5, 8.0, Z) * ceil * (.55 + .45 * ss(1.75, 2.4, Y)); im = np.maximum(im, c.reshape(H, W))
        if extra is not None: im = np.maximum(im, extra(g, f))
        im = tone(im)
        for u, v, vis, sd, asp in fl: q = flame(u, v, f, sd, asp) * vis; im = np.maximum(im * (1 - .6 * (q > .05)), q)
        o = dither(im - .012); sp.draw(o, f); out.append(o)
    return out


def shotDoor():
    sc = Scene(); L = (.1, 2.6, 8.7); fixtures(sc, L); rubble(sc, 14, 3, 6, 10); I3 = np.eye(3); z = 7.3
    sc.box((-1.275, 1.12, z), (.028, .055, .66), I3, 80, .85)
    for s in (-1, 1): sc.box((-1.30, 1.10, z + s * .55), (.05, .10, .035), I3, 81, .45)
    sc.cap((-1.225, 1.07, z - .045), (-1.225, 1.0, z - .045), .011, 82, .9); sc.cap((-1.225, 1.07, z + .045), (-1.225, 1.0, z + .045), .011, 82, .9); sc.cap((-1.225, 1.07, z - .045), (-1.225, 1.07, z + .045), .011, 82, .9)
    sc.box((-1.225, .93, z), (.025, .075, .075), I3, 83, 1.); sc.cap((-1.199, .935, z), (-1.197, .905, z), .011, 84, .0)

    def leak(g, f):                                        # 문 안쪽의 불빛이 문틈, 감시창, 문 아래로 샌다
        X, Y, Z = g['x'].T; w = (g['id'] == 2); dz = np.abs(Z - z); n = fbm(Z * 5, Y * 4 - f * .28, 3)
        gap = w & (((np.abs(dz - .455) < .016) & (Y < 2.06)) | ((np.abs(Y - 2.055) < .016) & (dz < .46)) | ((Y < .045) & (dz < .46)) | ((dz < .17) & (np.abs(Y - 1.55) < .07)))
        fl = (g['id'] == 4) * np.exp(-((X + 1.35) / .32) ** 2) * ss(.62, .40, dz) * .8
        halo = w * (np.exp(-(np.abs(dz - .47) / .05) ** 2) * (Y < 2.1) + np.exp(-((Y - 1.55) / .16) ** 2 - (dz / .26) ** 2)) * .28
        return ((gap * (.45 + 1.1 * n) + fl + halo) * (.6 + .5 * flick(f, 2))).reshape(H, W)
    return burning(sc, camera((.75, 1.38, 8.35), (-1.35, 1.08, 7.22), 44), L, 24, np.pi * .33, [((-1.28, 0, 8.35), .26, 1.25), ((-1.25, 0, 5.2), .5, 2.0), ((-1.15, 0, 4.3), .5, 2.2)], [((-.85, .9, 8.4), .75, 1.4), ((-.9, 1.1, 5.3), 1.2, 1.6)], seed=1, power=2.6, extra=leak)


def shotBody():
    sc = Scene(); L = (.2, 2.6, 10.2); fixtures(sc, L); rubble(sc, 22, 4, 6, 10.6); sc.body(lying(20, -.22, 8.95, 1.62, 'prone', .85, -1))
    fires = [((-1.1, 0, 7.6), .5, 1.5), ((-.4, 0, 6.6), .7, 2.0), ((.5, 0, 6.3), .7, 2.2), ((1.1, 0, 7.5), .5, 1.7)]
    return burning(sc, camera((.05, 1.30, 11.1), (.02, .28, 8.7), 38), L, 24, np.pi * .1, fires, [((.5, 1.5, 10.6), 1.1, 1.7), ((.7, .8, 7.6), 1.3, 1.5), ((-.8, .8, 7.6), 1.3, 1.5)], seed=2, power=1.7)


def shotCrowd():
    sc = Scene(); L = (0, 2.62, 9.6); fixtures(sc, L); rubble(sc, 60, 5, 2, 12)
    for a in ((33, .50, 11.35, 1.3, 'side', .72, -1), (34, -.72, 11.5, -.35, 'supine', .85, 1), (35, -.10, 12.35, 1.75, 'reach', .65, 1), (20, -.42, 10.2, 2.7, 'prone', .82, 1), (37, .18, 9.25, -1.0, 'reach', .8, -1),
              (21, .70, 9.7, .4, 'supine', .62, -1), (23, .10, 8.1, 1.9, 'side', .85, -1), (25, -.50, 7.0, -.4, 'prone', .6, -1), (26, .50, 6.2, 2.9, 'supine', .8, 1), (28, -.10, 5.2, 1.3, 'side', .82, 1), (29, .62, 4.3, .1, 'prone', .7, 1), (30, -.70, 3.9, 3.3, 'supine', .85, -1)):
        sc.body(lying(*a))
    for a in ((36, 1.35, 1, 10.55, .68, .12), (22, 1.35, -1, 8.75, .75, .12), (24, 1.35, 1, 7.2, .8, -.12), (27, 1.35, -1, 5.6, .65, -.1)): sc.body(slumped(*a))
    fires = [((-1.25, 0, 9.75), .24, 1.1), ((1.22, 0, 8.6), .34, 1.7), ((-1.2, 0, 7.5), .42, 2.0), ((1.2, 0, 5.8), .45, 2.2), ((-1.15, 0, 4.4), .5, 2.3), ((-.75, 0, 2.2), .65, 2.5), ((.0, 0, 1.8), .7, 2.3), ((.8, 0, 2.2), .65, 2.6)]
    return burning(sc, camera((.08, 2.25, 14.2), (-.02, .42, 8.1), 40), L, 60, np.pi * .1, fires, [((1.0, 1., 8.7), 1.5, 1.7), ((-1., 1.1, 7.4), 1.7, 1.8), ((0, 1.4, 3.0), 2.6, 2.4), ((-.95, .8, 10.0), .9, 1.5), ((-.5, 2.3, 13.4), 1.9, 1.9)], seed=3, power=2.6, reach=3.6, ceil=.95, spark=60, floor=.3)

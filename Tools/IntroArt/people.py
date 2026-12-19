"""사람 모습. 관절 위치로 이어진 몸, 옷 주름, 머리카락, 손가락, 신발을 만든다."""
import numpy as np

CLOTH, SKIN, HAIR, SHOE, PANTS = 0, 1, 2, 3, 4
ALBEDO = {CLOTH: .78, SKIN: .95, HAIR: .05, SHOE: .10, PANTS: .58}
BLEND = {CLOTH: .05, SKIN: .008, HAIR: .03, SHOE: .03, PANTS: .05}


def vec(*a):
    return np.array(a, float)


def unit(v):
    return v / np.linalg.norm(v)


def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * .25


def wrinkle(p):
    """옷 주름. 서로 휘감는 사인 물결이라 결이 한 방향으로 반복되지 않는다."""
    x, y, z = p[:, 0], p[:, 1], p[:, 2]
    a = np.abs(np.sin(30 * x + 17 * y + 1.8 * np.sin(11 * z + 7 * y))) * np.abs(np.sin(24 * z - 15 * y + 1.8 * np.sin(9 * x)))
    return .010 * (a - .35) + .0025 * np.sin(75 * y + 30 * x + 3 * np.sin(21 * z))


def crease(p):
    """옷이 접힌 골의 어두운 정도(0.4~1)"""
    w = np.clip((wrinkle(p) + .0052) / .0034, 0, 1); return .4 + .6 * w


def strands(p):
    x, y, z = p[:, 0], p[:, 1], p[:, 2]
    return .007 * np.sin(95 * x + 3 * np.sin(40 * y)) + .006 * np.sin(80 * z + 60 * y + 2 * np.sin(50 * x)) + .004 * np.sin(170 * y)


class Body:
    """한 사람(또는 손 하나). 부품은 굵기가 변하는 막대이고, 같은 재질끼리 부드럽게 이어진다."""

    def __init__(self, ident, cloth=.78):
        self.id, self.cloth, self.parts = ident, cloth, []

    def add(self, mat, a, b, ra, rb, flat=None, squash=1., shadow=True):
        self.parts.append((mat, np.array(a, float), np.array(b, float), ra, rb, None if flat is None else unit(np.array(flat, float)), squash, shadow))

    def bounds(self):
        lo = np.min([np.minimum(q[1], q[2]) - max(q[3], q[4]) for q in self.parts], 0)
        hi = np.max([np.maximum(q[1], q[2]) + max(q[3], q[4]) for q in self.parts], 0)
        return (lo + hi) / 2, np.linalg.norm(hi - lo) / 2 + .03

    def field(self, p):
        """점들의 거리와 재질"""
        best = {}
        for mat, a, b, ra, rb, flat, squash, _ in self.parts:
            q, ba = p - a, b - a
            if flat is not None:
                q = q + ((squash - 1) * (q @ flat))[:, None] * flat
            h = np.clip((q @ ba) / (ba @ ba + 1e-12), 0, 1)
            d = np.sqrt(((q - h[:, None] * ba) ** 2).sum(1)) - (ra + (rb - ra) * h)
            best[mat] = d if mat not in best else smin(best[mat], d, BLEND[mat])
        for m in (CLOTH, PANTS):
            if m in best: best[m] = best[m] + wrinkle(p)
        if HAIR in best:
            best[HAIR] = best[HAIR] + strands(p)
        mats = np.array(list(best)); ds = np.stack(list(best.values()))
        k = ds.argmin(0)
        return ds[k, np.arange(len(p))], mats[k]

    def trace(self, ro, rd, tmax):
        """광선이 처음 닿는 거리(없으면 inf), 법선, 재질"""
        n = len(rd); t = np.full(n, np.inf); nor = np.zeros((n, 3)); mat = np.zeros(n, int)
        c, r = self.bounds(); oc = ro - c; b = (oc * rd).sum(1); h = b * b - ((oc * oc).sum(1) - r * r)
        idx = np.where((h > 0) & (-b + np.sqrt(np.maximum(h, 0)) > 0))[0]
        if not len(idx): return t, nor, mat
        s = np.sqrt(h[idx]); cur = np.maximum(-b[idx] - s, .02); end = np.minimum(-b[idx] + s, tmax[idx])
        live = np.where(cur < end)[0]
        for _ in range(70):
            if not len(live): break
            j = idx[live]; d, m = self.field(ro[j] + rd[j] * cur[live][:, None])
            hit = d < .0016; hj = j[hit]; t[hj] = cur[live][hit]; mat[hj] = m[hit]
            cur[live] += np.maximum(d * .62, .0012)
            live = live[~hit & (cur[live] < end[live])]
        hit = np.where(np.isfinite(t))[0]
        if len(hit):
            p = ro[hit] + rd[hit] * t[hit][:, None]; e = .0022; g = np.zeros_like(p)
            for k in ((1, -1, -1), (-1, -1, 1), (-1, 1, -1), (1, 1, 1)):
                k = np.array(k, float); g += k * self.field(p + e * k)[0][:, None]
            nor[hit] = g / (np.linalg.norm(g, axis=1, keepdims=True) + 1e-12)
        return t, nor, mat


def hand(body, wrist, fwd, palm, curl=.35, side=1, s=1., spread=1., fine=True):
    """손. fwd는 손목에서 손가락 쪽, palm은 손바닥이 향하는 쪽, curl은 손가락을 굽힌 정도(라디안)"""
    fwd = unit(np.array(fwd, float)); palm = np.array(palm, float); palm = unit(palm - (palm @ fwd) * fwd); lat = np.cross(fwd, palm) * side
    at = lambda f, l, n=0.: wrist + s * (f * fwd + l * lat + n * palm)
    body.add(SKIN, at(-.02, 0), at(.02, 0), .027 * s, .030 * s, palm, 1.3, False)
    for l in (-.027, 0, .027): body.add(SKIN, at(.02, l * .7), at(.082, l), .020 * s, .0165 * s, palm, 1.25, l == 0)
    for i, (l, k) in enumerate(zip((-.033, -.011, .011, .032), (.80, .98, 1.04, .95))):
        p = at(.086, l); a = curl * .7; q = fwd * np.cos(a) + palm * np.sin(a) + lat * l * 2.6 * spread * np.cos(a)
        for j, n in enumerate((.044, .028, .022)):
            e = p + unit(q) * n * k * s; body.add(SKIN, p, e, (.0105 - .0012 * j) * s, (.0098 - .0014 * j) * s, None, 1., False); p = e
            a += curl * (1.15 if fine else 1.); q = fwd * np.cos(a) + palm * np.sin(a) + lat * l * 2.0 * spread * np.cos(a)
    p = at(.018, .030, .004); e = at(.052, .058, .012 + .02 * curl); body.add(SKIN, p, e, .0155 * s, .0125 * s, None, 1., False)
    body.add(SKIN, e, at(.085, .058 - .016 * curl, .016 + .035 * curl), .0118 * s, .0095 * s, None, 1., False)


def head(body, c, up, face, s=1.):
    up = unit(np.array(up, float)); face = np.array(face, float); face = unit(face - (face @ up) * up); lat = np.cross(up, face)
    at = lambda u, f, l=0.: c + s * (u * up + f * face + l * lat)
    body.add(SKIN, at(.030, -.020), at(.032, .028), .076 * s, .070 * s, lat, 1.10)
    body.add(SKIN, at(.0, .040), at(-.078, .058), .058 * s, .030 * s, lat, 1.08)
    for l in (-1, 1):
        body.add(SKIN, at(-.035, .012, .046 * l), at(-.074, .048, .020 * l), .026 * s, .020 * s)
        body.add(SKIN, at(.012, -.004, .080 * l), at(-.018, .002, .077 * l), .014 * s, .009 * s, lat, 1.7, False)
        body.add(SKIN, at(.022, .086, .030 * l), at(.020, .092, .010 * l), .010 * s, .010 * s, None, 1., False)
    body.add(SKIN, at(.012, .098), at(-.022, .112), .008 * s, .013 * s, None, 1., False)
    body.add(HAIR, at(.066, -.012), at(.030, -.050), .068 * s, .070 * s, lat, 1.04)
    body.add(HAIR, at(.030, -.050), at(-.040, -.062), .064 * s, .036 * s, lat, 1.02)
    body.add(HAIR, at(.084, .020), at(.072, .064, .018), .040 * s, .022 * s, None, 1., False)
    for l in (-1, 1): body.add(HAIR, at(.048, .0, .060 * l), at(.004, -.014, .070 * l), .026 * s, .013 * s, None, 1., False)


def person(body, j, front, up_head, face, curls=(.4, .4), hands=True, shoes=True, s=1.):
    """관절 j로 옷 입은 몸을 만든다. front는 가슴이 향하는 쪽이다."""
    P = {k: np.array(v, float) for k, v in j.items()}; a = body.add; front = np.array(front, float)
    across = unit(P['shR'] - P['shL']); mid = (P['pelvis'] + P['chest']) / 2
    a(CLOTH, P['pelvis'] - across * .055 * s, P['pelvis'] + across * .055 * s, .118 * s, .118 * s, front, 1.22)
    a(CLOTH, P['pelvis'], mid, .132 * s, .122 * s, front, 1.30)
    for q in (-1, 1): a(CLOTH, mid + across * .030 * q * s, P['chest'] + across * .075 * q * s, .112 * s, .112 * s, front, 1.28)
    for q in (-1, 1):
        a(CLOTH, P['chest'] + across * .098 * q * s, P['pelvis'] + across * .105 * q * s, .098 * s, .108 * s, front, 1.22)
        a(CLOTH, P['pelvis'] + across * .105 * q * s, P['pelvis'] + across * .11 * q * s - (P['chest'] - P['pelvis']) * .22, .108 * s, .104 * s, front, 1.15, False)
    neck = P['neck']; body.neck = neck
    for q in ('shL', 'shR'):
        a(CLOTH, neck - (neck - P['chest']) * .25, P[q], .070 * s, .070 * s)
        a(CLOTH, P['chest'], P[q], .115 * s, .070 * s, front, 1.2)
    h = P['head']; nu = unit(h - neck)
    a(SKIN, neck - nu * .03, h - np.array(up_head, float) * .05, .052 * s, .046 * s)
    for q in (-1, 1): a(CLOTH, neck + across * .050 * q * s - nu * .012, neck + unit(front) * .055 * s + across * .018 * q * s - nu * .02, .034 * s, .024 * s, None, 1., False)
    head(body, h, up_head, face, s)
    for q, curl in (('L', curls[0]), ('R', curls[1])):
        sh, el, wr = P['sh' + q], P['el' + q], P['wr' + q]; d = unit(wr - el)
        a(CLOTH, sh, el, .070 * s, .061 * s); a(CLOTH, el, wr - d * .035, .061 * s, .050 * s); a(CLOTH, wr - d * .055, wr - d * .022, .050 * s, .052 * s, None, 1., False)
        if hands: hand(body, wr, P.get('hd' + q, d), P.get('pm' + q, vec(0, -1, 0)), curl, 1 if q == 'L' else -1, s)
        if 'hip' + q not in P: continue
        hp, kn, an = P['hip' + q], P['kn' + q], P['an' + q]; d = unit(an - kn)
        a(PANTS, hp, kn, .086 * s, .066 * s); a(PANTS, kn, an - d * .03, .066 * s, .054 * s); a(PANTS, an - d * .06, an - d * .015, .052 * s, .057 * s, None, 1., False)
        toe = P['toe' + q]; f = unit(toe - an); a(SKIN, an - d * .03, an, .034 * s, .036 * s, None, 1., False)
        a(SHOE if shoes else SKIN, an - f * .035, an + f * .06, .040 * s, .042 * s); a(SHOE if shoes else SKIN, an + f * .06, toe, .042 * s, .030 * s, vec(0, 1, 0) if abs(f[1]) < .7 else None, 1.2)


# 바닥에 쓰러진 자세. (u 머리 쪽, v 옆, h 높이)
POSES = {
    'prone': dict(front=(0, 0, -1), face=(0, 1, -.15), hh=.10, arms=(((.66, -.36, .06), (.93, -.31, .045)), ((.25, .40, .07), (.0, .33, .045))),
                  legs=(((-.46, -.15, .08), (-.90, -.19, .07), (-1.04, -.13, .04)), ((-.40, .30, .10), (-.72, .10, .07), (-.86, .17, .04)))),
    'supine': dict(front=(0, 0, 1), face=(0, -.55, .85), hh=.11, arms=(((.36, -.40, .06), (.60, -.56, .05)), ((.28, .33, .08), (.16, .08, .25))),
                   legs=(((-.40, -.20, .30), (-.74, -.24, .06), (-.94, -.27, .07)), ((-.47, .14, .09), (-.92, .20, .07), (-.96, .24, .17)))),
    'side': dict(front=(.0, 1, .12), face=(-.1, 1, -.1), hh=.16, arms=(((.36, .28, .06), (.60, .40, .045)), ((.22, .17, .24), (.14, .42, .12))),
                 legs=(((-.16, .42, .09), (-.55, .28, .07), (-.62, .40, .05)), ((-.10, .38, .26), (-.46, .10, .16), (-.55, .22, .13)))),
    'reach': dict(front=(0, 0, -1), face=(.2, -1, -.1), hh=.10, arms=(((.72, -.22, .06), (1.0, -.30, .045)), ((.70, .30, .06), (.98, .16, .045))),
                  legs=(((-.30, -.36, .11), (-.62, -.14, .07), (-.76, -.20, .04)), ((-.46, .12, .08), (-.91, .17, .07), (-1.04, .11, .04)))),
}


def lying(ident, x, z, turn, pose, cloth=.78, mir=1, s=1., shoes=True):
    q = POSES[pose]; c, sn = np.cos(turn), np.sin(turn)
    P = lambda a: vec(x + s * (a[0] * sn + a[1] * mir * c), a[2] * s, z + s * (a[0] * c - a[1] * mir * sn))
    D = lambda a: vec(a[0] * sn + a[1] * mir * c, a[2], a[0] * c - a[1] * mir * sn)
    up = pose == 'side'; w = .07 if up else .18; lift = .12 if up else 0
    j = dict(pelvis=P((0, 0, .125)), chest=P((.36, .0, .13)), neck=P((.53, .02 if up else 0, .12 + lift * .3)), head=P((.70, .05, q['hh'])))
    for k, sg, (e, h), (kn, an, toe) in zip('LR', (-1, 1), q['arms'], q['legs']):
        hi = .08 + (lift * 1.5 if sg > 0 else 0)
        j.update({'sh' + k: P((.47, sg * w, .10 + (lift * 1.5 if sg > 0 else 0))), 'el' + k: P(e), 'wr' + k: P(h), 'hip' + k: P((-.03, sg * (.04 if up else .085), hi + .02)), 'kn' + k: P(kn), 'an' + k: P(an), 'toe' + k: P(toe)})
    b = Body(ident, cloth); r = np.random.default_rng(ident)
    person(b, j, D(q['front']), D((1, .12, 0)), D(q['face']), (.25 + .5 * r.random(), .25 + .5 * r.random()), shoes=shoes, s=s)
    return b


def slumped(ident, wall, sg, z, cloth=.75, lean=.1, s=1., mir=1):
    """벽에 기대앉아 고개를 떨군 사람. wall은 벽까지의 거리, sg는 벽의 방향"""
    X = lambda d: sg * (wall - d * s); P = lambda d, y, q: vec(X(d), y * s, z + q * mir * s); F = vec(-sg, 0, 0)
    j = dict(pelvis=P(.19, .13, 0), chest=P(.17, .46, lean * .6), neck=P(.20, .62, lean), head=P(.31, .74, lean * 1.7),
             shL=P(.18, .57, -.18 + lean), elL=P(.25, .31, -.30), wrL=P(.42, .06, -.33), shR=P(.20, .55, .18 + lean), elR=P(.33, .36, .28), wrR=P(.55, .30, .16),
             hipL=P(.2, .12, -.09), knL=P(.62, .17, -.20), anL=P(1.02, .07, -.25), toeL=P(1.08, .19, -.30), hipR=P(.2, .12, .09), knR=P(.56, .42, .16), anR=P(.74, .08, .20), toeR=P(.90, .05, .23))
    b = Body(ident, cloth); person(b, j, F + vec(0, .15, 0), -F * -.62 + vec(0, .72, lean * .9 * mir), F * .7 + vec(0, -.75, lean * mir), (.5, .3), s=s)
    return b


def ik(a, b, l1, l2, pole):
    d = b - a; D = min(np.linalg.norm(d), l1 + l2 - 1e-3); u = unit(d); x = (l1 * l1 - l2 * l2 + D * D) / (2 * D); h = np.sqrt(max(l1 * l1 - x * x, 0))
    q = unit(pole - (pole @ u) * u); return a + u * x + q * h

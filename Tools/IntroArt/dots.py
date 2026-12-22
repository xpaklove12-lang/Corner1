"""인트로 도트 그림들이 함께 쓰는 도구: 점 무늬, 잡음, 도형 거리. 실행은 make.py로 한다."""
import numpy as np

W, H, FPS = 320, 180, 12
B = np.array([[0]])
for _ in range(3):
    B = np.block([[4 * B, 4 * B + 2], [4 * B + 3, 4 * B + 1]])
BAYER = np.tile((B + .5) / 64, (H // 8 + 1, W // 8 + 1))[:H, :W]
LAT = np.random.default_rng(7).random((64, 64))


def dither(v):
    """0..1 밝기를 검정과 흰색 점 무늬로 바꾼다."""
    return np.where(v > BAYER, 255, 0).astype(np.uint8)


def noise(x, y):
    """부드러운 값 잡음."""
    xi = np.floor(x).astype(int); yi = np.floor(y).astype(int)
    fx = x - xi; fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    a = LAT[yi % 64, xi % 64]; b = LAT[yi % 64, (xi + 1) % 64]; c = LAT[(yi + 1) % 64, xi % 64]; d = LAT[(yi + 1) % 64, (xi + 1) % 64]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(x, y, o=4):
    """잡음을 o겹 쌓은 구름 무늬."""
    s = 0; a = .5
    for i in range(o):
        s = s + a * noise(x * 2 ** i + i * 17.3, y * 2 ** i + i * 9.1); a /= 2
    return s / (1 - .5 ** o)


def ss(a, b, x):
    """a에서 b로 부드럽게 0..1을 오르는 값."""
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def capd(x, y, a, b):
    """점 a와 b를 잇는 선분까지의 거리."""
    pa = np.stack([x - a[0], y - a[1]]); ba = np.array([b[0] - a[0], b[1] - a[1]], float)
    h = np.clip((pa[0] * ba[0] + pa[1] * ba[1]) / (ba @ ba + 1e-9), 0, 1)
    return np.hypot(pa[0] - ba[0] * h, pa[1] - ba[1] * h)


def rbox(x, y, cx, cy, hx, hy, r):
    """모서리가 둥근 사각형의 거리. 안쪽이 음수다."""
    qx = np.abs(x - cx) - hx + r; qy = np.abs(y - cy) - hy + r
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r


def ell(x, y, cx, cy, rx, ry):
    """타원의 대략적인 거리. 안쪽이 음수다."""
    return (np.sqrt(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2) - 1) * np.minimum(rx, ry)


def fade(f, n, a=0, b=4):
    """장면 처음 a칸과 끝 b칸을 검게 이어 준다."""
    fin = 1. if a == 0 else min(1., (f + 1) / (a + 1))
    fout = 1. if b == 0 else min(1., max(0., (n - 1 - f) / b))
    return fin * fout


# 어두운 바탕이 고른 흰 점 격자로 깔려 화면이 뭉개지지 않게, 이 밝기 아래는 검정으로 누르고 그 위를 다시 0..1로 편다.
SHADOW = .08
# 종이처럼 거의 흰 곳에 검은 점이 깔려 글씨를 덮지 않게, 이 밝기 위는 흰색으로 올린다.
HIGHLIGHT = .9
# 1보다 크면 중간 밝기의 점이 조금 성겨진다.
GAMMA = 1.15


def out(I):
    v = np.clip((np.clip(I, 0, 1) - SHADOW) / (HIGHLIGHT - SHADOW), 0, 1) ** GAMMA
    return dither(v)

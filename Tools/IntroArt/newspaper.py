"""책상에서 펼쳐 읽는 신문의 종이와 사진 네 장을 흑백 도트로 그린다. 제목과 기사는 게임이 위에 적는다.

리포 루트에서 실행한다 (uv 필요):
    uv run --no-project --with pillow --with numpy python Tools/IntroArt/newspaper.py
Assets/Arts/Newspaper에 저장한다. 다른 폴더에 만들기: --out 폴더. 1도트가 화면의 6픽셀이다.
"""
import argparse
import os

import numpy as np
from PIL import Image

from articles import photo
from dots import H, W, out

PAPER = (200, 160)
PHOTO = (88, 94)
PHOTOS = {"River": ("river", 3), "Crow": ("tape", 11), "School": ("sheet", 5), "Warehouse": ("car", 8)}


def paper():
    """가장자리 선과 신문 이름 자리의 두 줄, 접힌 자국이 있는 종이."""
    w, h = PAPER
    v = np.full((h, w), 255, np.uint8)
    v[[1, h - 2], 1:w - 1] = 0
    v[1:h - 1, [1, w - 2]] = 0
    v[5:7, 6:w - 6] = 0
    v[9, 6:w - 6] = 0
    v[52, 6:w - 6] = 0
    v[h // 2, 2:5] = 0
    v[h // 2, w - 5:w - 2] = 0
    return v


def dotted(kind, seed):
    """기사 사진 하나를 점 무늬로 바꾼다."""
    w, h = PHOTO
    board = np.zeros((H, W))
    board[:h, :w] = photo(kind, w, h, seed)
    return out(board)[:h, :w]


if __name__ == "__main__":
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=os.path.join(root, "Assets", "Arts", "Newspaper"))
    args = parser.parse_args()
    os.makedirs(args.out, exist_ok=True)
    Image.fromarray(paper()).convert("RGBA").save(os.path.join(args.out, "Newspaper_Paper.png"))
    for name, (kind, seed) in PHOTOS.items():
        Image.fromarray(dotted(kind, seed)).convert("RGBA").save(os.path.join(args.out, f"Newspaper_{name}.png"))

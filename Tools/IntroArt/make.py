"""인트로 도트 그림을 다시 만든다.

리포 루트에서 실행한다 (uv 필요, 몇 분 걸림):
    uv run --no-project --with pillow --with numpy python Tools/IntroArt/make.py
그림 하나만 만들기: 끝에 TV, Room, Building, Corridor, Chair 가운데 이름을 적는다.
다른 폴더에 만들기: --out 폴더

그림 한 장은 320x180 칸을 가로 10개씩 놓은 것이고, 한 칸이 1/12초다.
칸 수를 그대로 두면 파일만 바꿔도 Unity의 스프라이트와 타임라인이 그대로 쓴다.
칸 수를 바꾸면 스프라이트 자르기, 애니메이션 클립, 타임라인도 함께 고쳐야 한다.
"""
import argparse
import os
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from PIL import Image

import broadcast
import camp
import corridor
import office

# 그림 이름: (장면 함수, 쓸 칸의 처음, 끝) 목록. 적은 순서대로 이어 붙인다.
SHEETS = {
    "TV": [("shotTV", 0, 168)],
    "Room": [("shotRoom", 0, 48)],
    "Building": [("shotA", 30, 54), ("shotWindow", 0, 36)],
    "Corridor": [("shotDoor", 0, 24), ("shotBody", 0, 24), ("shotCrowd", 0, 60)],
    "Chair": [("shotC", 0, 72), ("shotD", 0, 84)],
}
COLUMNS = 10


def render(shot):
    """장면 하나의 모든 칸을 그려 돌려준다."""
    module = next(m for m in (broadcast, corridor, office, camp) if hasattr(m, shot))
    return np.array(getattr(module, shot)())


def save(name, frames, out):
    """칸들을 가로 10개씩 놓아 Intro_이름.png로 저장한다."""
    rows = -(-len(frames) // COLUMNS)
    sheet = np.zeros((rows * camp.H, COLUMNS * camp.W), np.uint8)
    for i, f in enumerate(frames):
        y, x = i // COLUMNS * camp.H, i % COLUMNS * camp.W
        sheet[y:y + camp.H, x:x + camp.W] = f
    path = os.path.join(out, f"Intro_{name}.png")
    Image.fromarray(sheet).convert("RGB").save(path)
    print(path, len(frames))


if __name__ == "__main__":
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    parser = argparse.ArgumentParser()
    parser.add_argument("names", nargs="*", choices=[*SHEETS, []], default=[])
    parser.add_argument("--out", default=os.path.join(root, "Assets", "Arts", "Intro"))
    args = parser.parse_args()
    names = args.names or list(SHEETS)
    # 빈 방 장면이 복도 크기 값을 바꾸므로 장면마다 새 프로세스에서 그린다.
    with ProcessPoolExecutor(max_workers=4, max_tasks_per_child=1) as pool:
        jobs = {n: [(pool.submit(render, s), a, b) for s, a, b in SHEETS[n]] for n in names}
        for n in names:
            save(n, np.concatenate([j.result()[a:b] for j, a, b in jobs[n]]), args.out)

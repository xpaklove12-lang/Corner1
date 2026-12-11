# 눈 들여다보기 실험

접두어 `PEEK` · 다음 번호 `PEEK-25`

`EyeMazeTest` 씬에서 미로 만남과 따로, 손님의 눈을 들여다보는 새 기믹을 실험한다. 눈 그림만 함께 쓰고 흐름은 이 영역의 매니저가 맡는다.

## 흐름

```mermaid
flowchart TD
    A[EyeMazeTest Play] --> B[눈 그림만 보임 PEEK-01]
    B --> C[새 기믹 정해지면 이어 붙임]
```

미로 만남의 디렉터와 게임 흐름은 이 씬에 두지 않는다.

## 기능

### 링 미로가 잘 보이게 (PEEK-18)

링 미로의 길, 노드, 내 자리, 갈 길이 홍채 무늬나 다른 그림에 묻히지 않고 한눈에 읽힌다. 미로의 모든 그림은 2D 스프라이트 프리팹 조각이라 프리팹과 그림 파일을 고쳐 모양을 바꾼다.

- 미로가 나타나면 미로 영역에 반투명한 어두운 바탕이 깔리고, 눈과 미로가 화면에 크게 보인다. 벽은 모두 흰색이고 고른 층만 옅은 노란 벽과 띠로 표시된다.
- 회전 노드는 하늘색 원이고, 고정 노드는 놓인 칸 모양 그대로의 초록 판이다. 속은 옅게 차 있고, 가운데의 꺾쇠가 날아갈 방향을 가리키며, 뒤에 어두운 그림자가 깔린다. 한 번 떠나면 사라지는 노드는 테두리가 짧은 선으로 끊겨 있다.
- 영혼이 노드에 서 있으면 영혼은 숨고 노드 속에 노드 모양의 빛이 가운데에서 가장자리로 되풀이해 차오르며, 날아가면 지날 길이 옅은 점선으로 흐른다. 고정 노드가 놓인 층을 돌리는 동안 그 고정 노드가 밝아지며 버틴다. 대화 중 동공 둘레를 도는 목소리 글은 대화창 위에서 겹치지 않는다.
- 벽과 호는 막대 조각, 바탕과 고른 층 띠는 원 조각이고, 노드, 워프홀, 링 미로가 각각 프리팹이라 여러 씬이 같은 모양을 쓴다. 견본 씬 `RingNodeGallery`는 노드 종류를 모두 놓은 견본 스테이지를 Play 전에도 보여 준다.

### 링 미로 에디터 (PEEK-21)

메뉴 "EyeMaze > 링 미로 에디터"로 링 미로 스테이지 에셋을 둥근 격자로 보며 고친다.

- 칸을 클릭해 고르면 왼쪽 벽, 오른쪽 벽, 안쪽 길을 켜고 끈다.
- 고른 칸에 놓을 수 있는 노드(회전, 고정)와 워프홀을 보여 주고, 못 놓는 것은 이유를 적는다. 놓은 노드는 날아갈 방향, 한 번 떠나면 사라짐, 시작 노드를 정한다.
- 되돌리기, 다시 하기 버튼이 있고, 고칠 때마다 풀 수 있는지와 갇히는 상태를 검사해 보여 준다.

### 링 미로 스테이지 만들기와 씬 연결 (PEEK-22)

링 미로 에디터에서 스테이지를 새로 만들고, 도구 버튼으로 칸에 바로 놓고, 씬의 스테이지 목록과 확인 씬을 쓴다.

- 위쪽 도구 줄에서 선택, 벽, 안쪽 길, 회전 노드, 고정 노드, 워프홀, 방향, 지우기 중 하나를 고르고 칸을 누르면 바로 적용된다. 벽은 칸의 왼쪽 절반이 왼쪽 벽, 오른쪽 절반이 오른쪽 벽이다. 워프홀은 두 칸을 차례로 눌러 한 쌍을 놓는다.
- 노드의 날아갈 방향은 격자에서 화살표로 보이고, 방향 도구로 노드를 누를 때마다 동공 쪽, 바깥쪽, 시계, 반시계 순으로 돈다. 오른쪽 패널의 "놓을 방향" 화살표 버튼으로 새 노드의 처음 방향을 정한다.
- 벽은 굵은 노란 선, 닫힌 안쪽 경계는 가는 회색 선으로 그린다. 벽 도구와 안쪽 길 도구에서는 마우스를 올린 칸에서 눌렀을 때 바뀔 자리가 청록색으로 밝아진다.
- 왼쪽에서 층 수와 칸 수를 정해 빈 스테이지를 만든다. 만든 뒤에는 층과 칸 수를 바꾸지 않는다.
- 왼쪽 목록은 열린 씬의 링 미로가 쓰는 스테이지다. 이름을 눌러 고치고, 순서를 옮기고, 빼고, 지금 스테이지를 더한다.
- "확인 씬 열기"로 `RingMazeEditor` 씬을 연다. 고치는 스테이지가 씬 목록에 들어가 Play 없이 실제 그림으로 보이고 고칠 때마다 바뀌며, Play하면 그 스테이지를 해 볼 수 있다.

### 씬 화면에서 바로 고치기 (PEEK-23)

확인 씬의 씬 화면에서 실제 링 미로 그림을 눌러 바로 고친다.

- 링 미로 위에 마우스를 올리면 칸과 벽 자리가 밝아지고, 클릭하면 창의 격자에서 누른 것과 똑같이 적용되어 그림이 바로 바뀐다.
- 씬 화면 위쪽에 도구 줄과 놓을 방향 버튼이 떠서 창으로 가지 않고 도구를 바꾼다.
- 에디터 창이 열려 있고 확인 씬일 때만 작동하며, 되돌리기는 창에서와 같다.

---

## 자세히

<details>
<summary>개발자용: 고칠 때 볼 것 (주의, 구성, 코드 단서, 메모)</summary>

### 주의

- `PEEK-18` 고정 노드의 판 그림(속, 그림자, 서 있음 표시)은 칸 크기에 맞춰 그 자리에서 텍스처로 만들고 노드가 없어질 때 지운다. 판 테두리는 막대 조각이다.
- `PEEK-18` 노드와 워프홀 그림은 프리팹 안의 스프라이트 색을 원래 색으로 기억해 진하기, 커짐, 버티기를 곱한다. 런타임에 스프라이트 색을 직접 바꾸면 다음 갱신에서 덮인다.
- `PEEK-18` 막대 조각은 둥근 끝이 늘어나지 않게 크기를 두께로 키우고 길이를 슬라이스 가로 크기로 맞춘다. 막대의 세로 크기를 따로 바꾸면 끝 모양이 찌그러진다.
- `PEEK-18` 스테이지가 바뀌는 파동은 바깥 테두리 반지름에서 멈춘다. 옛 조각의 거리를 그보다 크게 재면 먼지가 되지 않고 남으므로, 거리를 바깥 반지름 이하로 맞춘다.
- `PEEK-18` 미로가 숨어 있는 동안에는 고른 층 띠도 함께 숨긴다. 막대처럼 굵기를 바꾸면 띠가 찌그러져 진하기만 바꾼다.
- `PEEK-18` 에디트 모드 미리보기는 씬에 저장하지 않는 오브젝트로 그린다. 미리보기를 켠 씬을 열어도 저장할 것이 생기지 않아야 한다.

### 구성

- 프리팹은 `Assets/Prefabs/EyePeek/`에 있다. `RingMaze`(링 미로, 플레이어와 스테이지 바뀜 포함), `RingNodeRotating`, `RingNodeFixed`(노드, `모양` 아래 그림자, 속, 테두리, 끊긴 테두리, 방향/꺾쇠, 서 있음 표시), `RingWarpHole`, `RingMazeBar`, `RingMazeDisc`, `RingMazeBand`(원 + 안쪽 `SpriteMask`).
- 스프라이트는 `Assets/Arts/EyeMaze/RingNode/`(노드, 워프홀)와 `Assets/Arts/EyeMaze/RingMaze/`(막대, 원)에 있다. 노드와 워프홀 그림은 흰색이고 색은 SpriteRenderer 색으로 준다.
- EyeMazeTest의 링 미로는 프리팹 인스턴스이고, 씬에는 스테이지 목록, 위치, 씬 오브젝트 연결(봉인된 동공, 마음의 목소리, 조각 합치기, 조각 설명 대화)만 덮어쓴다. EyeMazeTest만 Main Camera의 보는 범위를 따로 줄여 눈을 크게 보인다.
- 견본 씬 `Assets/Scenes/Experiments/RingNodeGallery`는 견본 스테이지 `RingMazeStageNodeGallery`만 덮어쓰고, 시작 연출을 끄고 에디트 모드 미리보기를 켠다.

### 코드 단서

| 기능 | 찾을 곳 |
|---|---|
| PEEK-21 | `RingMazeEditorWindow`, `RingMazeEditRules.CanPlaceFixed`, `RingMazeEditOps.ToggleWall` |
| PEEK-22 | `RingMazeToolApplier.Apply`, `RingMazeStageFactory.Create`, `RingMazeSceneLink.OpenPreviewScene`, `RingMaze.RequestPreviewRefresh` |
| PEEK-23 | `RingMazeSceneGeometry.HitTest`, `RingMazeEditorWindow.OnSceneGUI` |
| PEEK-18 | `RingMaze.PlaceBar`, `RingMaze.PlaceArc`, `RingMaze.AnimateBackdrop`, `RingNodeView.Setup`, `RingMaze.BuildTile`, `RingWarpView.SetColor`, `RingMazePlayer.PlaceRestMark`, `RingMazePlayer.PlacePreview`, `RingMaze.AnimateHold`, `RingMazeStageChange.CaptureGhosts`, `RingMaze.RefreshEditPreview`, `PupilVoice.SquashAboveFloor` |

### 메모

- 확인 씬 `Assets/Scenes/Experiments/RingMazeEditor`는 시스템, 카메라, 월드 묶음에 공통 프리팹(GameSettings, MainCamera, RingMaze)을 놓았고 링 미로 미리보기를 켜 두었다. 창이 이 씬에서 고르는 스테이지를 씬 목록과 시작 스테이지로 바꾸는데, 저장하지 않아도 된다.
- 다른 PEEK 작업 문서(PEEK-01~13)의 기능은 아직 이 스펙에 옮기지 않았다.

</details>

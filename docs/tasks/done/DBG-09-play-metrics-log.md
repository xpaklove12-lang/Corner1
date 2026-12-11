# [완료] 장면 전환, 퍼즐, 대사 시간을 로그에 남기기

대상: DBG-09, DBG-10, DBG-11 · 영역: [디버그 창](../specs/debug-window.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

사용자 요청: "프롤로그 나 씬들 전환하는 타이밍 로그 찍어주고, 각각 퍼즐을 할때 클리어까지 몇초, 몇번 동작(움직임) 및 스페이스바 횟수 등등 기록하고, 그리고 대사 나올때 끝날때까지 시간도"

모두 DBG-06의 로그 파일에 한 줄씩 남는다. 줄마다 `[Metric]` 표시가 붙어 파일에서 `Metric`으로 검색하면 모아 볼 수 있다. 시간은 초 단위 소수 한 자리다.

### 장면 전환 시각 (DBG-09)

프롤로그와 각 씬이 시작하고 끝나는 순간을 남긴다.

- 씬이 로드될 때 씬 이름을 남긴다. 예: `[Metric] Scene start Prologue`
- 씬 사이를 넘어갈 때 어느 씬에서 어느 씬으로 가는지와 그 씬에 머문 시간을 남긴다.
- 프롤로그(시작 독백)가 시작하고 끝나는 순간도 남긴다.

### 퍼즐 클리어 기록 (DBG-10)

퍼즐을 열어서 풀 때까지 걸린 시간과 조작 횟수를 남긴다.

- 퍼즐이 열릴 때 시작하고, 풀리거나 닫힐 때 한 줄을 남긴다. 예: `[Metric] Puzzle RingPuzzle cleared 42.3s moves=57 space=4`
- 남기는 것: 퍼즐 이름, 클리어 여부(풀림 / 중간에 닫음), 걸린 초, 움직임 횟수, 스페이스바 횟수.
- 대상 퍼즐: 링 퍼즐, 링 미로의 각 단계, 스토리 기믹 퍼즐(파편 안에서 하는 게임). 단서 조합과 파편 합치기는 퍼즐이 아니라 연출이라 이번에 뺀다.
- 움직임은 퍼즐마다 의미가 다르다(링 돌리기 한 번, 미로 한 칸 이동 등). 퍼즐마다 "움직임 한 번"의 기준은 어떻게 만드나에서 정한다.

### 대사 시간 (DBG-11)

대사 한 줄이 나올 때부터 넘어갈 때까지의 시간을 남긴다.

- 대사 한 줄마다 한 줄을 남긴다. 예: `[Metric] Line 3.8s typing=1.2s skipped=true`
- 남기는 것: 줄이 나온 때부터 다음으로 넘어간 때까지의 초, 글자가 다 써지는 데 걸린 초, 빨리 넘김(스페이스바 등)으로 글자 쓰기를 건너뛰었는지.
- 화자와 대사 내용은 남기지 않는다. 줄 번호나 식별만 남긴다. (내용을 남길지는 확인 필요)

## 확인 방법

- Play에서 프롤로그를 지나 다음 씬으로 가면 바탕화면 로그 파일에 장면 시작, 전환, 머문 시간이 찍힌다.
- 퍼즐을 풀면 걸린 초, 움직임 횟수, 스페이스바 횟수가 한 줄로 찍힌다. 풀지 않고 닫아도 한 줄이 찍힌다.
- 대사를 몇 줄 넘기면 줄마다 시간이 찍힌다.

## 범위 밖

- 디버그 창이나 화면에 이 기록을 보여주지 않는다.
- 기록을 서버로 보내지 않는다. DBG-06의 출력처 틀만 쓴다.
- 기록 때문에 게임 동작이 바뀌어서는 안 된다.
- 퍼즐 외 화면(미로 이동 전반, 필드 걷기)의 조작 횟수는 남기지 않는다.

## 어떻게 만드나

`Assets/Scripts/Runtime/Debug/PlayMetrics.cs` 정적 클래스가 `Debug.Log("[Metric] ...")`로 찍는다. LogManager가 로그를 받으므로 출력처를 따로 만들지 않았다. 시간은 `Time.realtimeSinceStartup`(게임 시간이 멈춰도 센다).

- 장면(DBG-09): `PlayMetrics`가 씬 로드 이벤트를 스스로 구독한다. 첫 씬은 이벤트를 놓쳐 `AfterSceneLoad`에서 따로 남긴다. 프롤로그는 `OpeningMonologue.Begin`과 `FinishMonologue`가 시작과 끝을 알린다.
- 퍼즐(DBG-10): `PuzzleBegin / PuzzleMove / PuzzleSpace / PuzzleEnd(이름)`. 이름이 열쇠라 퍼즐이 겹쳐도 따로 센다.
  - 링 퍼즐(`RingPuzzle`): 열릴 때 시작, 층 돌리기 한 번이 움직임 한 번, 다 맞추면 cleared, Esc로 닫으면 left. 스페이스바는 쓰지 않아 0.
  - 링 미로(`RingMazePlayer`): 조작할 수 있는 상태가 되면 스테이지별로 시작, 층 고르기(바뀐 때만)와 층 돌리기가 움직임, 발사가 스페이스바, 동공에 닿으면 cleared, R로 다시 하면 left.
  - 스토리 기믹(`StoryGimmick`): 열릴 때 시작, 방향 입력이 움직임, 확인 키가 스페이스바, 풀면 cleared, Esc로 그만두면 left.
- 대사(DBG-11): 모든 글이 거치는 `Typewriter`가 줄이 나온 때, 다 찍힌 때, 바뀌거나 꺼진 때를 재 한 줄을 남긴다. 글 칸 이름(예: "반응")만 남기고 내용은 남기지 않는다. 대사 말고 `Typewriter`를 쓰는 글(상황 창, 선택지 글)도 같이 남는다.

## 결과

- DBG-09: `PlayMetrics.OnSceneLoaded`, `PlayMetrics.LogFirstScene`, `OpeningMonologue.Begin`, `OpeningMonologue.FinishMonologue`.
- DBG-10: `PlayMetrics.PuzzleBegin`/`PuzzleEnd`, `RingMazePlayer`, `RingPuzzle`, `StoryGimmick`.
- DBG-11: `Typewriter`의 줄 기록, `PlayMetrics.ChoiceShown`/`ChoiceMade`(`DialogueUI`, `DialogueRunner`, `FragmentDialogue`, `OpeningChoices`).
- 확인한 것: 컴파일 오류 없음. Play(EyeMazeTest)에서 씬 시작·전환·끝, 링 미로의 진입·중도 포기·클리어(개발용 즉시 클리어), 대사 줄 시간, 파편 대화 선택지 시간.
- 확인하지 못한 것: 프롤로그 시작·끝, 링 퍼즐, 스토리 기믹 퍼즐, 일반 대화와 시작 선택지의 기록. 후크만 달았다.
- 바뀐 범위: 단서 조합과 파편 합치기는 퍼즐이 아니라 연출이라 뺐다.

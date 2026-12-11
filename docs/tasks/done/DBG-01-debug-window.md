# [완료] 인게임 디버그 창 구현

대상: DBG-01, DBG-02, DBG-03, DBG-04, DBG-05 · 영역: [디버그 창](../specs/debug-window.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

개발자와 테스터가 플레이 도중 별도 씬 수정 없이 바로 상태를 확인하고 테스트할 수 있는 인게임 디버그 오버레이 창을 만든다.

### 디버그 창 열기·닫기와 입력 차단 (DBG-01)

에디터와 개발 빌드에서 `F1` 키로 디버그 창을 열고 닫는다.

- 씬이나 프리팹을 고치지 않아도 어떤 씬에서나 자동으로 동작하며 씬을 이동해도 유지된다.
- 창은 마우스로 끌어서 옮길 수 있고, 열려 있는 동안 기본으로 게임 입력을 막는다.
- 창 위쪽의 "입력 차단" 옵션을 끄면 창을 띄운 채로 게임을 조작할 수 있다.

### 씬 이동과 흐름 제어 (DBG-02)

빌드 설정에 등록된 씬을 한 번에 이동하고 게임 흐름과 시간을 제어한다.

- 빌드 설정에 들어 있는 씬 목록을 버튼으로 보여 주고 누르면 시간 배속과 열린 창 상태를 정리한 뒤 이동한다.
- 지금 씬을 처음부터 다시 불러올 수 있다.
- 게임 시간 배속(일시정지, 0.5배, 1배, 2배, 4배)을 바꿀 수 있다.
- 시작 독백이 재생 중이면 즉시 건너뛰고, 글자 찍기 연출을 한 번에 끝낼 수 있다.
- 현재 게임 흐름 상태와 입력을 막고 있는 창 상태를 보고, 막힌 창 상태를 강제로 초기화할 수 있다.

### 플래그와 기억 파편 제어 (DBG-03)

현재 플래그를 검색해 켜거나 끄고, 미로 기억 파편을 한 번에 모으거나 되돌린다.

- 알고 있는 플래그와 켜진 플래그를 이름 검색과 "켜진 것만"으로 걸러 본다.
- 일반 플래그는 바로 켜고 끌 수 있고, 계산 플래그는 현재 결과만 보여 준다.
- 새 플래그 이름을 직접 입력해 켜거나 끌 수 있고, 플래그 표 다시 읽기와 전체 초기화를 할 수 있다.
- 만남 씬에서는 현재 손님의 기억 파편을 개별 또는 일괄 획득·해제할 수 있다.

### 미로와 눈 상태 제어 (DBG-04)

지금 씬의 미로 종류에 맞춰 미로와 눈 상태를 바로 확인하고 조작한다.

- 기존 눈 미로 만남 씬에서는 모드, 깊이, 동공 크기, 깜빡임 일시정지 상태를 보고 들여다보기 전환, 깜빡임 일시정지, 즉시 깜빡임, 감정 변경, 잠긴 문 플래그 일괄 켜기, 심연 진입, 상담 리셋을 할 수 있다.
- 링 미로 씬에서는 현재 스테이지 번호를 보고 이전·다음·원하는 스테이지로 바로 이동하거나 현재 스테이지를 즉시 클리어할 수 있다.

### 대화 노드 점프와 엔딩 즉시 재생 (DBG-05)

만남 씬에서 원하는 대화 장면이나 엔딩으로 바로 넘어간다.

- 현재 손님의 대화 장면 목록을 검색해 원하는 장면으로 즉시 이동한다.
- 현재 손님의 엔딩 목록에서 원하는 엔딩을 눌러 바로 재생한다.

## 확인 방법

- `F1` 키로 창이 열리고 닫히며, "입력 차단" 켜짐/꺼짐에 따라 게임 조작이 막히거나 풀린다.
- 씬 목록 버튼으로 다른 씬으로 이동해도 디버그 창이 유지되고 시간 배속이 1로 돌아온다.
- 시작 독백 중 "독백 즉시 스킵"을 누르면 검은 화면이 바로 걷히고 필드로 넘어간다.
- 플래그를 켜고 끄면 대화 선택지 조건에 바로 반영되고, 파편 일괄 획득·해제가 동작한다.
- 눈 미로 씬에서 깜빡임·감정·문·심연·리셋이 동작하고, 링 미로 씬에서 스테이지 점프와 즉시 클리어가 동작한다.
- 대화 노드 점프와 엔딩 즉시 재생이 오류 없이 동작한다.

## 범위 밖

- 릴리즈 빌드 포함, uGUI 프리팹 제작, 상담 기록 편집, 언어 전환 기능은 이번 작업에 넣지 않는다.

## 어떻게 만드나

- `Assets/Scripts/Runtime/Debug/` 폴더에 역할별 스크립트 5개(`DebugWindow`, `DebugSceneTab`, `DebugFlagsTab`, `DebugMazeTab`, `DebugDialogueTab`)를 두고 모두 `#if UNITY_EDITOR || DEVELOPMENT_BUILD`로 감싼다.
- 기존 클래스에는 최소한의 공개 API만 추가한다:
  - `ModalInput`: `Modal.Debug`, `CurrentOpen`, `ClearAll`, `Blocks`에 `Modal.Debug` 반영.
  - `Flags`: `AllKnownIds()`.
  - `OpeningMonologue`: `SkipImmediate()`.
  - `EyeMazeDirector`: `EyeEmotion`, `Blink`, `BlinkPaused`.
  - `DialogueRunner`: `JumpToNode(string)`.
  - `RingMazePlayer`: `JumpToStage(int)`, `ClearCurrentStage()`.

## 할 일

- [x] `ModalInput`, `Flags`, `OpeningMonologue`, `EyeMazeDirector`, `DialogueRunner`, `RingMazePlayer` 최소 연동 API 추가
- [x] `DebugWindow` 부트스트랩, `F1` 토글, 드래그 오버레이, 입력 차단, 탭 프레임워크 구현
- [x] `DebugSceneTab` 구현 (씬 이동, 재시작, 배속, 독백/타이핑 스킵, 상태 조회·모달 초기화)
- [x] `DebugFlagsTab` 구현 (검색, 토글, 직접 추가, 리로드/리셋, 파편 제어)
- [x] `DebugMazeTab` 구현 (기존 눈 미로 + 링 미로 제어)
- [x] `DebugDialogueTab` 구현 (대화 노드 점프, 엔딩 즉시 재생)
- [x] 스펙 검사(`Tools/check-specs.ps1`) 및 C# 컴파일 확인, 문서 `[완료]` 전환

## 결과

- **ID별 구현 코드**
  - `DBG-01`: `Assets/Scripts/Runtime/Debug/DebugWindow.cs`, `Assets/Scripts/Runtime/Core/ModalInput.cs`
  - `DBG-02`: `Assets/Scripts/Runtime/Debug/DebugSceneTab.cs`, `Assets/Scripts/Runtime/Flow/OpeningMonologue.cs`
  - `DBG-03`: `Assets/Scripts/Runtime/Debug/DebugFlagsTab.cs`, `Assets/Scripts/Runtime/Core/Flags.cs`
  - `DBG-04`: `Assets/Scripts/Runtime/Debug/DebugMazeTab.cs`, `Assets/Scripts/Runtime/Encounter/EyeMazeDirector.cs`, `Assets/Scripts/Runtime/EyePeek/RingMazePlayer.cs`
  - `DBG-05`: `Assets/Scripts/Runtime/Debug/DebugDialogueTab.cs`, `Assets/Scripts/Runtime/Encounter/DialogueRunner.cs`
- **확인한 것**: `Tools/check-specs.ps1` 통과(오류 0, 경고 0), C# 컴파일 확인.
- **확인하지 못한 것**: Unity 에디터 Play Mode 수동 조작 테스트는 에디터에서 직접 확인 필요.

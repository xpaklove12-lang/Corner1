# 코드 구조 정리 계획

`refresh-project` 브랜치에서 클래스를 객체 지향 원칙에 맞게 다시 나누는 계획이다. 게임 동작은 바꾸지 않는다. 단계마다 컴파일을 확인하고 커밋하며, Play 확인은 사용자가 한다.

## 지금 문제

| 문제 | 어디 | 원칙 |
|---|---|---|
| 한 클래스가 대화 진행, 단서와 조합, 문 질문과 결론, 엔딩, 파편 줍기, 말풍선, 리셋을 다 맡는다. public 멤버가 127개다 | `EyeMazeDirector`(2839줄) | 단일 책임 |
| 다른 클래스가 디렉터 상태를 직접 바꾼다. `Message`를 5개 클래스가, `AcceptInput`을 `GameFlow`가 10곳에서 쓴다 | `ClueActionMenu`, `ClueCombiner`, `MazeBoomField`, `EyeMazeMovement`, `GameFlow` | 캡슐화 |
| 디렉터에서 떼어 낸 컴포넌트가 다시 디렉터 메서드를 부른다. 서로가 서로를 안다 | `EyeMazeMovement`, `EyeMazeBlink`, `EyeMazeDoorFx` | 의존 방향 |
| "열려 있으면 입력 막기"가 창마다 static으로 따로 있고, 디렉터가 그 창 클래스를 하나하나 안다 | `DialogueLog`, `FragmentRecapUI`, `SituationPopupUI`, `HologramUI`, `CallHologram` | 중복, 의존 역전 |
| UI가 디렉터 하나에 매달려 필요한 값을 다 꺼내 쓴다 | `ClueActionMenu`(14개), `GameFlow`(22개), `GateClueOrbit`(13개) | 인터페이스 분리 |
| `GameFlow`가 매 프레임 디렉터의 표시 옵션 넷을 다시 켠다 | `GameFlow.Update` | 캡슐화 |
| 필드가 없어졌는데 `FieldNPC`가 손님 정보와 걷기·앉기 동작을 함께 든다. 걷기·앉기는 부르는 곳이 없다 | `FieldNPC`, `FieldInteractable` | 단일 책임, 죽은 코드 |
| 상태 판정이 `_mode ==` 42곳과 조합 bool 수십 개로 흩어져 있다 | `EyeMazeDirector` | 응집 |
| 500줄을 넘는 클래스가 여럿이다 | `RingPuzzle`, `HologramUI`, `EyeMazeMovement`, `IrisMaze`, `BoomSquareMaze`, `GameFlow`, `MazeBoomField`, `RhythmRepairGimmick` | 단일 책임 |

잘된 곳은 그대로 둔다. 퍼즐은 `FragmentPuzzle` 추상 클래스를 `RingPuzzle`과 `StoryGimmick` 3종이 상속하는 구조이고, 싱글턴이나 `Find`로 남을 찾는 코드가 거의 없다.

## 지킬 것

- 게임 동작, Inspector 값, 씬과 프리팹에 저장된 연결을 바꾸지 않는다.
- 새로 나누는 클래스는 되도록 MonoBehaviour가 아닌 일반 C# 클래스로 만들어 디렉터가 가진다. 그러면 씬과 프리팹을 고치지 않아도 된다.
- Inspector에 있는 값은 원래 컴포넌트에 남기고, 나눈 클래스에는 만들 때 넘긴다. 직렬화 경로가 바뀌어 값이 사라지는 일을 막는다.
- MonoBehaviour 클래스 이름을 바꿀 때는 파일과 `.meta`를 함께 옮겨 GUID를 지킨다.
- 코드 규칙(AGENTS.md)의 summary 주석, 필드 이름, 500줄 규칙을 따른다.

## 단계

각 단계는 따로 커밋한다. 한 단계가 끝날 때마다 Play 확인을 부탁하고, 확인을 기다리는 동안 다음 단계를 진행한다. 문제가 나오면 그 단계 커밋만 되돌릴 수 있다.

### 1. 입력 막기 한곳으로 모으기

- `ModalInput`(static)을 만든다. 창이 열릴 때 `Open(this)`, 닫힐 때 `Close(this)`를 부르고, 닫은 프레임까지 막는 규칙을 여기서 한 번만 처리한다.
- 다섯 창의 `IsOpen`, `ClosedFrame`, `BlocksInput` 중복을 지우고 `ModalInput`을 쓴다. 디렉터와 `GameFlow`는 `ModalInput.Blocks` 하나만 본다.

### 2. 디렉터 상태를 메서드로만 바꾸기

- `Message` setter를 없애고 `ShowMessage(text)`로 바꾼다.
- `AcceptInput` setter를 없애고 `GameFlow`가 만남에 들어가고 나올 때 `SetInputEnabled(bool)`를 부른다.
- `SituationInDialogue`, `ClientFaceHidden`, `AfterLineInEnding`은 `GameFlow`가 시작할 때 한 번 `Configure(EncounterPresentation)`로 넘긴다. 매 프레임 다시 쓰지 않는다.
- `BlinkPaused`, `GazeLocked`, `ForceDoubtCleared`, `CoreTouchOverride` 가운데 쓰는 곳이 없는 것은 지운다.

### 3. 컴포넌트가 디렉터를 모르게 하기

- `EyeMazeMovement`, `EyeMazeBlink`, `EyeMazeDoorFx`는 일이 생기면 이벤트를 낸다(예: `Moved`, `GateHit`, `EnteredAbyss`, `CoreReached`, `DoorTalkReady`). 디렉터가 구독한다.
- 컴포넌트가 읽어야 하는 상태(이동을 막는지, 심연인지 등)는 `IGazeContext` 인터페이스로 받는다. 디렉터가 이 인터페이스를 구현한다.
- 의존이 디렉터에서 컴포넌트 쪽으로만 흐른다.

### 4. 디렉터 나누기

디렉터는 조율만 하고, 일은 아래 클래스가 한다. 모두 일반 C# 클래스다.

| 새 클래스 | 맡는 것 | 디렉터에서 가져갈 것 |
|---|---|---|
| `ClueInventory` | 단서 목록, 제목·글·색, 쓴 단서, 조합한 구슬, 조각 크기, 조합이 필요한지 | `Clues`, `ClueTitle/Text/Color`, `IsClueConsumed`, `NeedsCombining`, `CluePortion`, `_madeKeys`, `_consumedClues` 등 |
| `DialogueRunner` | 지금 장면, 지나온 장면, 보일 선택지, 대답 줄 넘기기, goto와 뒤로가기 | `CurrentNode`, `CurrentChoices`, `ChooseOption`, `ShowResponse`, `NextResponseLine`, `GoTo`, `GoBack` 등 |
| `TriggerQueue` | 계기 기다리기와 한 번만 나오게 하기 | `QueueTrigger`, `ProcessTriggers`, `FireTrigger`, `_firedTriggers` |
| `MazeMessages` | 대화 칸 글, 말풍선 시간, 조사 글 차례 | `ShowBark`, `AppendBark`, `TickBark`, `_lineQueue`, `_message` |
| `GateSequence` | 문 질문, 결론 구슬, 문 열림 공개 | `StartGateAsk`, `StartConclusion`, `FinishConclusion`, `TickGateReveal`, `GateRevealZoom` 등 |
| `EndingRunner` | 엔딩 줄 만들기와 넘기기 | `StartEnding`, `NextHeartLine`, `BuildEndingLines`, `HeartFinished` |

- 목표는 디렉터 800줄 이하, 나눈 클래스는 각각 500줄 이하다.
- 상태 판정(`SteerBlocked`, `CanOpenRecap`, `MessageHoldsMaze` 등)은 디렉터의 한 부분에 모아 두고, 다른 클래스는 판정 결과만 받는다.

### 5. UI가 필요한 것만 보게 하기

- `ClueActionMenu`, `ClueCombiner`, `DialogueUI`, `MazeUI`, `GateClueOrbit`은 디렉터 대신 `ClueInventory`, `DialogueRunner`, `GateSequence`를 디렉터의 속성으로 받아 쓴다.
- 씬의 연결(디렉터 참조)은 그대로 두고, 코드에서 디렉터를 통해 해당 객체를 꺼낸다.

### 6. 손님 정보 정리

- `FieldNPC`에서 부르는 곳이 없는 걷기·앉기·서기 코드를 지운다.
- 이름을 `Client`로 바꾸고(파일과 `.meta`를 함께 옮겨 GUID 유지), 필드 상호작용 바탕인 `FieldInteractable`은 다른 상속이 없으면 합친다.
- 영향이 크면 이름 바꾸기는 빼고 죽은 코드만 지운다.

### 7. 500줄 넘는 나머지 클래스 나누기

| 클래스 | 나눌 방향 |
|---|---|
| `EyeMazeMovement`(944) | 원형 이동과 칸 이동(격자)을 나눈다 |
| `RingPuzzle`(1140) | 퍼즐 상태와 판정, 입력, 그리기를 나눈다 |
| `HologramUI`(1025) | 목록, 큰 창, 스크롤과 열고 닫기를 나눈다 |
| `IrisMaze`(884) | 미로 만들기, 벽 그리기, 칸 질의를 나눈다 |
| `BoomSquareMaze`(883), `MazeBoomField`(610) | 격자 만들기와 폭발 판정, 그리기를 나눈다 |
| `GameFlow`(734) | 장면 상태 흐름과 카메라, 대화 상자 표시를 나눈다 |
| `RhythmRepairGimmick`(554) | 박자 판정과 그리기를 나눈다 |

MonoBehaviour를 둘로 나눠야 하면 새 컴포넌트를 같은 오브젝트에 붙이고 Inspector 값을 옮기는 1회용 에디터 도구를 쓴다. 옮기기 전후 값을 비교하고 씬 저장 뒤 git diff로 확인한다.

### 8. 영역 스펙의 코드 단서 고치기

나누며 메서드가 옮겨 간 곳을 영역 스펙의 "코드 단서" 표에 반영한다. `Tools/check-specs.ps1`이 없는 이름을 경고하므로 경고가 0이 될 때까지 고친다.

## 하지 않는 것

- 디렉터의 `Mode`를 상태 패턴 클래스로 바꾸지 않는다. 판정을 한곳에 모으는 데서 멈춘다. 4단계가 끝난 뒤 필요하면 따로 정한다.
- 기능 추가, 대사와 데이터 수정, 씬 배치 변경은 하지 않는다.
- 테스트 코드를 만들지 않는다.

## 진행 상황

2026-12-03 기준. 단계마다 커밋했고, 컴파일과 Play(FacilityEyeMaze의 파편 줍기·조합·열쇠·문 앞 대화·엔딩, FacilityCall·FacilityEnd의 책상 대화와 입력 막기)를 확인했다.

- 1단계 끝: `ModalInput`
- 2단계 끝: `ShowMessage`, `SetInputEnabled`, `SetBlinkPaused`, `UseDeskView`, `SetDeskTalk`
- 3단계 끝: `IGazeContext`와 컴포넌트 이벤트
- 4단계 일부: `ClueInventory`, `EndingRunner`, `BarkTimer`, `TriggerQueue`, `GateReveal`, `ResponsePager`, `ChoiceFilter`(고른 선택지와 보일 선택지), `GateConclusion`(결론 구슬과 미룬 정답 반응), `KeyGateTalk`(열쇠 사용 대기와 문 앞 자동 대화)로 나눔. 디렉터 2839줄 → 2525줄. `ChoiceFilter`부터는 컴파일까지만 확인했고 Play 확인이 남았다
- 6단계 끝: `FieldNPC`의 죽은 걷기 코드 삭제, `Client`로 이름 변경(GUID 유지)

남은 것

- 4단계 나머지: 디렉터에는 아직 상태를 읽고 여러 객체를 잇는 메서드(`ChooseOption`, `FinishConclusion`, `StartKeyTalk` 등)가 남아 800줄 목표와 멀다. 더 나누려면 조율 메서드 자체를 옮겨야 하므로 5단계와 함께 정한다
- 5단계: UI가 `Inventory` 말고도 필요한 객체만 보게 하기
- 7단계: 500줄 넘는 클래스 나누기
- 8단계: 영역 스펙 코드 단서 고치기

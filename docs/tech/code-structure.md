# 코드 구조 정리 계획

`refresh-project` 브랜치에서 클래스를 객체 지향 원칙에 맞게 다시 나누는 계획이다. 게임 동작은 바꾸지 않는다. 단계마다 컴파일을 확인하고 커밋하며, Play 확인은 사용자가 한다.

## 지금 문제

| 문제 | 어디 | 원칙 |
|---|---|---|
| 한 클래스가 대화 진행, 단서와 조합, 문 질문과 결론, 엔딩, 파편 줍기, 말풍선, 리셋을 다 맡는다. public 멤버가 127개다 | `EyeMazeDirector`(2839줄) | 단일 책임 |
| 다른 클래스가 디렉터 상태를 직접 바꾼다. `Message`를 5개 클래스가, `AcceptInput`을 `GameFlow`가 10곳에서 쓴다 | `ClueActionMenu`, `ClueCombiner`, `MazeBoomField`, `EyeMazeMovement`, `GameFlow` | 캡슐화 |
| 디렉터에서 떼어 낸 컴포넌트가 다시 디렉터 메서드를 부른다. 서로가 서로를 안다 | `EyeMazeMovement`, `EyeMazeBlink`, `EyeMazeDoorFx` | 의존 방향 |
| "열려 있으면 입력 막기"가 창마다 static으로 따로 있고, 디렉터가 그 창 클래스를 하나하나 안다 | `DialogueLog`, `FragmentRecapUI`, `SituationPopupUI`, `MonitorUI`, `CallHologram` | 중복, 의존 역전 |
| UI가 디렉터 하나에 매달려 필요한 값을 다 꺼내 쓴다 | `ClueActionMenu`(14개), `GameFlow`(22개), `GateClueOrbit`(13개) | 인터페이스 분리 |
| `GameFlow`가 매 프레임 디렉터의 표시 옵션 넷을 다시 켠다 | `GameFlow.Update` | 캡슐화 |
| 필드가 없어졌는데 `FieldNPC`가 손님 정보와 걷기·앉기 동작을 함께 든다. 걷기·앉기는 부르는 곳이 없다 | `FieldNPC`, `FieldInteractable` | 단일 책임, 죽은 코드 |
| 상태 판정이 `_mode ==` 42곳과 조합 bool 수십 개로 흩어져 있다 | `EyeMazeDirector` | 응집 |
| 여러 역할을 함께 맡은 큰 클래스가 여럿이다 | `RingPuzzle`, `MonitorUI`, `EyeMazeMovement`, `IrisMaze`, `BoomSquareMaze`, `GameFlow`, `MazeBoomField`, `RhythmRepairGimmick` | 단일 책임 |

잘된 곳은 그대로 둔다. 퍼즐은 `FragmentPuzzle` 추상 클래스를 `RingPuzzle`과 `StoryGimmick` 3종이 상속하는 구조이고, 싱글턴이나 `Find`로 남을 찾는 코드가 거의 없다.

## 지킬 것

- 게임 동작, Inspector 값, 씬과 프리팹에 저장된 연결을 바꾸지 않는다.
- 새로 나누는 클래스는 되도록 MonoBehaviour가 아닌 일반 C# 클래스로 만들어 디렉터가 가진다. 그러면 씬과 프리팹을 고치지 않아도 된다.
- Inspector에 있는 값은 원래 컴포넌트에 남기고, 나눈 클래스에는 만들 때 넘긴다. 직렬화 경로가 바뀌어 값이 사라지는 일을 막는다.
- MonoBehaviour 클래스 이름을 바꿀 때는 파일과 `.meta`를 함께 옮겨 GUID를 지킨다.
- 코드 규칙(AGENTS.md)의 summary 주석, 필드 이름 규칙을 따른다. 클래스는 줄 수가 아니라 역할로 나눈다.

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

디렉터가 만남 전체(손님, 대화, 미로, 파편, 문 질문, 조합, 열쇠, 심연, 엔딩, 다시 하기, 입력)를 혼자 맡지 않게 역할별 클래스로 나눈다. 모두 일반 C# 클래스이고, 디렉터는 이들을 만들고 연결하고 Update 순서와 다시 하기 순서만 정한다.

| 클래스 | 맡는 것 |
|---|---|
| `EncounterState` | 모드, 미로 단계, 심연, 파편 읽기, 지금 장면 id와 지나온 장면, 대화 칸 글. 디렉터에 직렬화해 둔다 |
| `EncounterJudge` | 상황 판단. 움직여도 되는지, 단서 칸을 열어도 되는지, 계기를 띄워도 되는지, 깜빡임 시간을 세는지 같은 판정을 여기서만 한다 |
| `EncounterContext` | 상태, 씬 부품(미로, 시선, 깜빡임, 이동, 문 연출 등), 나눈 클래스들을 한곳에 모아 서로 찾게 한다 |
| `ClientSession` | 지금 손님, 케이스 불러오기, 이름 숨기기, 문구의 손님 이름 채우기, 손님별 문구, 결말 목록 |
| `EncounterMessages` | 대화 칸 글, 한마디 시간, 파편 조사 글 차례, 움직여도 되는 한마디 |
| `DialogueRunner` | 지금 장면, 보일 선택지, 고르기, 대답 줄 넘기기, 장면 이동과 뒤로가기, 공통 선택지, 상황 글 |
| `EncounterGuide` | 만남을 시작할 때의 안내, 먼저 하는 말, 들여다보기 시작 한마디 |
| `MazeExplorer` | 들여다보기 시작과 끝, 미로 단계, 미로 다시 만들기, 상처 단계, 숨은 벽, 잠긴 문 막힘, 깜빡임 시간 |
| `FragmentPickup` | 파편 줍기, 층 맞추기 퍼즐, 줍고 난 뒤 처리, 새로 나타나는 파편, 파편 요약 |
| `MazeTriggers` | 미로 계기 차례와 장면 띄우기 |
| `GateInquiry` | 잠긴 문의 의문 문장, 문 질문 대화, 결론 구슬, 빨간 문 구슬 |
| `GateOpening` | 열린 문 세기, 문 열림 연출, 이야기를 꺼낼 수 있는 문, 문 앞 대화 선택지 찾기 |
| `CombineTalk` | 조합 화면 상태, 조합 대화, 조합 안내 |
| `KeyGate` | 열쇠 쓰기, 문 여는 장면 뒤 문 열기, 문 앞 자동 대화 |
| `AbyssEnding` | 심연 들어가기, 가장 반짝이는 파편, 엔딩 줄 |
| `EncounterInput` | 키 입력을 받아 위 클래스에 넘기기 |

- 이미 떼어 낸 작은 상태 클래스(`ClueInventory`, `EndingRunner`, `BarkTimer`, `TriggerQueue`, `GateReveal`, `ResponsePager`, `ChoiceFilter`, `GateConclusion`, `KeyGateTalk`)는 위 클래스가 가진다.
- Inspector 값과 씬 연결은 디렉터에 남기고, 나눈 클래스는 `IEncounterSetup`으로 읽는다. 씬과 프리팹을 고치지 않는다.
- 바깥(UI, GameFlow, 에디터)은 디렉터의 속성으로 해당 클래스를 꺼내 쓴다. 이동·깜빡임·문 연출 컴포넌트는 지금처럼 `IGazeContext`만 본다.
- 기준은 줄 수가 아니라 역할이다. 한 클래스가 여러 역할을 맡지 않게 나눈다.

### 5. UI가 필요한 것만 보게 하기

- `ClueActionMenu`, `ClueCombiner`, `DialogueUI`, `MazeUI`, `GateClueOrbit`은 디렉터 대신 `ClueInventory`, `DialogueRunner`, `GateSequence`를 디렉터의 속성으로 받아 쓴다.
- 씬의 연결(디렉터 참조)은 그대로 두고, 코드에서 디렉터를 통해 해당 객체를 꺼낸다.

### 6. 손님 정보 정리

- `FieldNPC`에서 부르는 곳이 없는 걷기·앉기·서기 코드를 지운다.
- 이름을 `Client`로 바꾸고(파일과 `.meta`를 함께 옮겨 GUID 유지), 필드 상호작용 바탕인 `FieldInteractable`은 다른 상속이 없으면 합친다.
- 영향이 크면 이름 바꾸기는 빼고 죽은 코드만 지운다.

### 7. 여러 역할을 맡은 나머지 클래스 나누기

| 클래스 | 나눌 방향 |
|---|---|
| `EyeMazeMovement`(944) | 원형 이동과 칸 이동(격자)을 나눈다 |
| `RingPuzzle`(1140) | 퍼즐 상태와 판정, 입력, 그리기를 나눈다 |
| `MonitorUI`(1025, 옛 이름 `HologramUI`) | 목록, 큰 창, 스크롤과 열고 닫기를 나눈다 |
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

2026-12-03 기준. 1~8단계를 모두 끝내고 단계마다 커밋했다. Play로 확인한 것은 다음과 같다.

- FacilityEyeMaze: 정리 전(75d8825)과 지금 코드에서 같은 시나리오(조합 틀린 답·맞는 답, 열쇠로 문 열기와 문 앞 자동 대화, 빨간 문 질문 틀린 답·정답과 결론 구슬, 심연)를 돌려 19단계의 상태 기록이 똑같았다. 칸 단위 걸음, 층 맞추기 퍼즐 열고 닫기, 멈춘 수리 목록 게임 열고 되돌리기도 오류 없이 돌았다.
- FacilityCall: 시작 독백, 손님 입장, 책상 대화와 선택지, 거짓말 순간 눈으로 들어가기, 다음 씬(FacilityEyeMaze)의 미로로 바로 시작까지.
- FacilityEnd: 책상 대화, 엔딩, 손님 퇴장, 혼자 남은 시간, 홀로그램 큰 창 열기·기록 쓰기·닫기, 화면이 어두워지며 끝나기까지.
- 입력은 키 대신 해당 메서드를 직접 불러 진행했다. 실제 키·마우스·패드 입력 경로는 확인하지 않았다.

- 1단계 끝: `ModalInput`
- 2단계 끝: `ShowMessage`, `SetInputEnabled`, `SetBlinkPaused`, `UseDeskView`, `SetDeskTalk`
- 3단계 끝: `IGazeContext`와 컴포넌트 이벤트
- 4단계 끝: 디렉터를 위 표의 클래스로 나눔. 디렉터 2839줄 → 425줄(Inspector 필드와 연결, Update 순서, 다시 하기 순서). 나눈 클래스는 모두 500줄 이하다
- 5단계 끝: UI, GameFlow, 에디터가 디렉터의 속성으로 해당 클래스를 꺼내 쓴다. 결론 구슬과 열쇠 대화 상태는 읽기 전용 인터페이스(`IConclusionView`, `IKeyGateTalkView`)로만 보인다
- 6단계 끝: `FieldNPC`의 죽은 걷기 코드 삭제, `Client`로 이름 변경(GUID 유지)
- 7단계 끝: 쓰지 않는 폭발 미로 코드와 프리팹을 지웠다. `RingPuzzle`(1140 → 522), `HologramUI`(1008 → 542, 지금 `MonitorUI`), `IrisMaze`(884 → 575), `EyeMazeMovement`(864 → 545), `GameFlow`(732 → 580), `RhythmRepairGimmick`(554 → 528)에서 역할이 분명한 부분을 일반 클래스로 뺐다. 남은 줄은 대부분 Inspector 필드와 그 컴포넌트 자체의 일이라 partial로 파일만 쪼개지는 않았다
- 8단계 끝: 영역 스펙 코드 단서를 옮겨 간 클래스 이름으로 고쳤다

남은 것

- 원래부터 있던 문제를 고쳤다: 문 열림 연출을 진행하는 `GateOpening.TickReveal`(옛 `TickGateReveal`)을 부르는 곳이 정리 전부터 빠져 있어, 디렉터 Update의 원래 자리(문 의문 문장 갱신 뒤)에 되돌렸다. 구슬을 줍지 않고 단서 플래그만 켠 채 빨간 문 질문의 정답을 고르면 일반 결론 처리로 넘어가는데, 이때 문 열림 연출이 끝난 뒤 미뤄 둔 정답 반응이 대화 칸에 나오는 것을 Play로 확인했다(고치기 전에는 반응이 나오지 않았다)

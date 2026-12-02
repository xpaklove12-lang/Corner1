# 시작 독백과 첫 손님 입장

접두어 `OPEN` · 다음 번호 `OPEN-09`

주인공의 독백으로 이야기의 전제를 알리고, 초인종과 혼잣말로 첫 손님이 왔음을 느끼게 한다. 플레이어가 문을 열어 은재 어머니를 맞고, 사연을 들은 뒤 은재와 마주 앉는다.

## 흐름

```mermaid
flowchart TD
    A[시작 독백 6줄 OPEN-01] --> B["잠시 멈춤 OPEN-02, OPEN-07"]
    B --> C[혼잣말 A, B OPEN-02]
    C --> D["문 앞 안내 OPEN-03"]
    D -->|문과 상호작용| E[어머니 등장, 서로 한 걸음 OPEN-04]
    E -->|잠시 뒤| F[어머니 대사 10줄 OPEN-04]
    F --> G[어머니 퇴장, 은재 착석, 서술 3줄 OPEN-04]
    G --> H[은재 상담 시작]
```

첫 손님이 들어오는 과정은 정해진 순서대로 흘러가는 컷신이고, 그동안 플레이어는 움직일 수 없다. 문을 열어 주기를 기다리는 동안만 움직일 수 있다. 대사는 모두 대사 파일에 들어 있다.

## 기능

### 시작 독백 (OPEN-01)

새 게임을 시작하면 검은 화면에 주인공의 독백 6줄이 한 줄씩 나온다. 그동안 필드에서는 움직일 수 없다.

### 초인종과 혼잣말 (OPEN-02)

독백이 끝나고 잠시 뒤 주인공의 혼잣말 두 줄이 한 대사창에 이어진다.

### 문 앞 안내 (OPEN-03)

혼잣말이 끝나면 "문을 열어서 손님을 맞이하세요."가 보이고 플레이어가 움직일 수 있다. 문을 열기 전에는 손님이 들어오지 않는다.

### 첫 손님 입장 (OPEN-04)

문을 열면 은재 어머니가 들어와 사연을 이야기하고, 은재가 들어와 앉는다.

- 주인공은 한 걸음 물러서고, 어머니는 잠깐 서 있다가 한 걸음 들어온다.
- 둘 다 멈추고 잠시 뒤 어머니 대사 10줄이 나온다. 첫 줄 이름은 "???"다.
- 어머니가 나가고 은재가 앉은 뒤 서술 3줄이 이어진다.

### 대사 넘김 표시 (OPEN-05)

필드 대사창에서 한 줄이 다 나오면 오른쪽 아래에 ▼가 오르내린다.

### 독백 한 글자씩 찍기와 넘기기 (OPEN-08)

시작 독백 한 줄이 한 글자씩 찍히고, 다 찍히면 마지막 글자 오른쪽 아래에 ▼가 깜빡인다. 플레이어가 키를 눌러 읽는 속도를 정한다.

- ▼는 그 줄의 끝을 따라간다. 대사 길이나 줄 수가 달라도 간격이 같고, 여러 줄이면 마지막 줄 끝에 붙는다.
- 찍히는 중에 아무 키를 누르면 그 줄이 바로 다 나오고, ▼가 보일 때 누르면 다음 줄로 넘어간다. 마우스 왼쪽 클릭과 패드 A 버튼도 같다.
- Ctrl·Alt·Shift·Windows 키로는 넘어가지 않는다. Ctrl은 누르고 있으면 빨리감기다.

---

## 자세히

<details>
<summary>개발자용: 고칠 때 볼 것 (주의, 하지 않는 것, 구성, 코드 단서, 메모)</summary>

### 주의

- `OPEN-04` 이동 중 반복 입력으로 어머니가 다시 나타나거나 대사가 중복 시작되지 않는다. 한 걸음 거리와 시간은 씬 값을 쓰고 재생 시작 때 덮어쓰지 않는다.
- `OPEN-04` 한쪽 이동이 먼저 끝나도 둘 다 끝나기 전에는 대기 시간을 세지 않는다. 첫 줄 이름 가리기는 CSV `speaker` 칸의 `???`로 정한다.
- `OPEN-08` 줄과 줄 사이 짧은 빈 화면에서는 키를 무시해 두 줄이 연달아 넘어가지 않는다. 따옴표로 끝나는 줄도 ▼ 높이가 같도록 마지막 글자가 아니라 그 줄의 아래쪽을 기준으로 놓는다. 다른 키(Ctrl 빨리감기 등)를 누르고 있어도 새로 누른 키로 넘어간다.

### 하지 않는 것

- 문짝과 손잡이 열림 연출을 넣지 않는다.
- 호출 글씨를 씬의 `TextMesh`로 두지 않는다.
- TextMeshPro를 쓰지 않는다. 처음에는 한글 TMP 글꼴 에셋이 없어 uGUI 레거시 `Text`를 썼고, 지금도 다른 화면 글과 맞춰 `Text`(KoPub바탕)를 쓴다. 한글 TMP 글꼴(`KoPub Batang Medium SDF`)은 만남 대화의 이름 칸만 쓴다. `AGENTS.md` TMP 규칙의 예외다.
- 혼잣말 A 뒤에 창을 닫았다 B를 열지 않는다. 같은 창에 이어진다.
- "띵-동" 글자를 독백 줄이나 문 위 글씨로 띄우지 않는다(OPEN-07). 문 위 글씨 오브젝트는 씬에 남아 있지만 켜지 않는다.
- 독백 ▼를 씬의 고정 자리에 두지 않는다(OPEN-08). 대사 길이와 줄 수가 바뀌면 글 끝과의 간격이 달라진다.

### 구성

- `띵-동`은 화면 전체로 늘어난 `필드 UI` 아래 uGUI `Text`이고, `FieldDoor`가 문 월드 위치와 Inspector 오프셋으로 화면 위치를 맞춘다.
- `▼`는 `텍스트 상자/속지` 아래 uGUI `Text`이고 `GameFlowUI._advanceMark`로 연결한다.
- 문 안내는 새 UI 없이 `GameFlowUI._fieldHint`를 쓴다.
- 시작 독백(`FacilityCall`): `시작 독백 (Opening)/독백` 글에 `Typewriter`(초당 22자, 문장부호 뒤 0.25초)가 켜져 있다. `다음 표시 ▼`는 `OpeningMonologue._nextMark`로 연결하고 `_markFollowsText`를 켜며 `_markOffset`은 (45, -20)이다. 대사는 `_useScriptLines`를 꺼서 `Loc/UI.csv`의 `opening`이 아니라 Inspector의 `_lines`를 쓴다. 독백을 재생하지 않는 `FacilityEyeMaze`, `NavigatorTest`는 `_markFollowsText`가 꺼져 있다.
- 대사 원문은 `Data/Loc/UI.csv`(`opening`, `field.call_first`, `field.call_second`, `hint.door`)와 `Dialogue/Eunjae_Day1.csv`의 talk `enter`, `reveal`이다.

### 코드 단서

기능을 고칠 때 먼저 볼 곳이다.

| 기능 | 찾을 곳 |
|---|---|
| OPEN-01 | `OpeningMonologue` |
| OPEN-02 | `FieldCutscene`, `FieldDoor.Ring` |
| OPEN-03 | `FieldCutscene`, `FieldDoor.Interact` |
| OPEN-04 | `FieldCutscene.BeginArrival` |
| OPEN-05 | `GameFlowUI.UpdateAdvanceMark` |
| OPEN-08 | `OpeningMonologue.PlaceMarkAtTextEnd`, `OpeningMonologue.Pressed`, `Typewriter` |

### 메모

- `_inwardSign`의 뜻은 확인하지 못함.

</details>

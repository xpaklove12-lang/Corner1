# 시작 독백

접두어 `OPEN` · 다음 번호 `OPEN-09`

주인공의 독백으로 이야기의 전제를 알린다. 예전에는 초인종과 혼잣말, 문 앞 안내, 은재 어머니가 들어오는 필드 컷신(OPEN-02~04)도 다뤘지만, 세 씬이 책상 화면으로 바뀌며 필드 사이드뷰와 함께 없앴다. 그 코드는 `Legacy/Scripts`에 있다. 없앤 기능의 ID는 다시 쓰지 않는다.

## 흐름

```mermaid
flowchart TD
    A[시작 독백 OPEN-01] -->|한 글자씩 찍고 키로 넘김 OPEN-08| B[첫 상담 시작]
```

## 기능

### 시작 독백 (OPEN-01)

새 게임을 시작하면 검은 화면에 주인공의 독백이 한 줄씩 나온다. 그동안 다른 입력은 받지 않는다.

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

- `OPEN-08` 줄과 줄 사이 짧은 빈 화면에서는 키를 무시해 두 줄이 연달아 넘어가지 않는다. 따옴표로 끝나는 줄도 ▼ 높이가 같도록 마지막 글자가 아니라 그 줄의 아래쪽을 기준으로 놓는다. 다른 키(Ctrl 빨리감기 등)를 누르고 있어도 새로 누른 키로 넘어간다.

### 하지 않는 것

- TextMeshPro를 쓰지 않는다. 처음에는 한글 TMP 글꼴 에셋이 없어 uGUI 레거시 `Text`를 썼고, 지금도 다른 화면 글과 맞춰 `Text`(KoPub바탕)를 쓴다. 한글 TMP 글꼴(`KoPub Batang Medium SDF`)은 만남 대화의 이름 칸만 쓴다. `AGENTS.md` TMP 규칙의 예외다.
- 독백 ▼를 씬의 고정 자리에 두지 않는다(OPEN-08). 대사 길이와 줄 수가 바뀌면 글 끝과의 간격이 달라진다.

### 구성

- `▼`는 `텍스트 상자/속지` 아래 uGUI `Text`이고 `GameFlowUI._advanceMark`로 연결한다.
- 시작 독백(`FacilityCall`): `시작 독백 (Opening)/독백` 글에 `Typewriter`(초당 22자, 문장부호 뒤 0.25초)가 켜져 있다. `다음 표시 ▼`는 `OpeningMonologue._nextMark`로 연결하고 `_markFollowsText`를 켜며 `_markOffset`은 (45, -20)이다. 대사는 `_useScriptLines`를 꺼서 `Loc/UI.csv`의 `opening`이 아니라 Inspector의 `_lines`를 쓴다. 독백을 재생하지 않는 `FacilityEyeMaze`, `NavigatorTest`는 `_markFollowsText`가 꺼져 있다.
- 대사 원문은 `Data/Loc/UI.csv`의 `opening`이고, 통화 씬은 대사 파일의 `@wake` 줄을 쓴다.

### 코드 단서

기능을 고칠 때 먼저 볼 곳이다.

| 기능 | 찾을 곳 |
|---|---|
| OPEN-01 | `OpeningMonologue` |
| OPEN-05 | `GameFlowUI.UpdateAdvanceMark` |
| OPEN-08 | `OpeningMonologue.PlaceMarkAtTextEnd`, `OpeningMonologue.Pressed`, `Typewriter` |

### 메모

- `_inwardSign`의 뜻은 확인하지 못함.

</details>

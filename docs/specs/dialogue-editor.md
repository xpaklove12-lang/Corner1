# 대사 파일

접두어 `EDITOR` · 다음 번호 `EDITOR-28`

한 인물·회차의 등장 대화, 상담 선택지, 결말을 대사 CSV 하나에 적고, 게임이 그 파일로 상담과 결말을 실행한다. 대사 원본은 같은 이름의 Markdown이고, Obsidian과 Unity 대사 편집기에서 고친 뒤 "게임에 반영"으로 CSV를 만든다.

## 흐름

```mermaid
flowchart TD
    S["Obsidian 시나리오 노트"] -->|Unity에 적용 EDITOR-21| M
    E -->|시나리오에 적용 EDITOR-22| S
    M["DialogueSource/인물_DayN.md (Markdown 원본 EDITOR-18)"] --> E[Obsidian 또는 대사 편집기에서 고침 EDITOR-19]
    E --> P[게임에 반영: 검사 뒤 CSV 생성 EDITOR-20]
    P --> A
    A["Dialogue/인물_DayN.csv (게임 순서대로 적음 EDITOR-16)"] --> B[게임이 같은 CSV로 상담·엔딩·필드 대사 실행 EDITOR-08]
    B --> C[선택지를 고르면 반응을 한 줄씩 EDITOR-11]
    C --> D[결말 조건으로 결말을 정함 EDITOR-10]
```

인물·회차마다 Markdown 문서 하나가 원본이고, 게임은 그 문서에서 만든 CSV만 읽는다. 저장은 Markdown만 바꾸고, CSV는 반영을 눌렀을 때 검사를 통과해야 바뀐다. Script Writer 시나리오 노트와 대사 문서는 양쪽의 적용 버튼으로만 서로 바뀐다.

## 기능

### 게임 연결 (EDITOR-08)

씬의 손님과 필드 인물은 연결된 대사 파일로 상담, 결말, 필드 대화를 실행한다.

### 결말 조건 (EDITOR-10)

게임은 대사 파일에 적힌 조건으로 결말을 정한다.

- 심연 핵심에 닿아 truth 결말로 가던 길은 깊이 미로와 함께 없앴다. 결말은 선택지나 판독기 같은 장면이 id로 부른다.
- 선택지로 바로 가는 결말은 그 선택지를 고를 수 있는 조건과, 고른 뒤 결말로 갈 조건을 따로 둔다.

### 여러 줄 결과 (EDITOR-11)

선택지를 고른 뒤의 반응을 여러 줄로 쓸 수 있고, 게임에서는 한 줄씩 넘기며 보여 준다.

### 게임 순서대로 읽히는 대사 파일 (EDITOR-16)

대사 파일은 위에서 아래로 읽으면 게임에서 나오는 순서가 되도록 적는다. 첫 칸이 줄의 종류를 말한다.

- `line`: 정해진 순간에 한 번 나오는 글(기상 독백 `@wake`, 호출 서술 `@call`, 인사 `@greet`, 기다릴 때 `@idle`, 미로 첫 문구 `@intro`, 미로 첫마디 `@gaze`, 심연 `@abyss`).
- `scene`: 대화 장면의 시작과 그 장면의 상황 글. `choice`: 바로 위 장면의 선택지. `reply`: 바로 위 선택지의 반응 한 줄.
- `ending`: 상담 결말. `talk`: 필드 대사.
- 반응은 한 줄에 하나씩 적고, 칸 안에 줄바꿈 표기를 쓰지 않는다. 파일마다 쓰지 않는 칸은 두지 않는다.

### 씬 대사를 대사 파일에서 읽기 (EDITOR-17)

기상 독백은 씬에 대사 파일이 연결돼 있으면 그 파일의 `@wake` 줄을 쓴다. 호출 단말은 FIELD-09로 지워져 `@call` 줄은 지금 쓰는 곳이 없다. FacilityCall은 `Facility_Call.csv`에서 읽는다. 홀로그램의 관리자 이름 같은 화면 글은 씬에 둔다.

기상 독백의 장소 선택은 같은 파일의 `wake_choice` 줄을 쓴다. 선택과 독백 치환은 OPEN-10을 따른다.

### Markdown 대사 원본 (EDITOR-18)

대사 원본은 `Assets/Data/DialogueSource/`의 Markdown이고, 이름은 대사 CSV와 같다. 이 폴더는 Obsidian 볼트로 열 수 있다.

- 제목이 줄의 종류와 ID다. `line`, `scene`, `talk`, `ending`은 `##`, `choice`와 `wake_choice`는 `###`, `reply`는 `####`로 쓰고, 적은 순서가 CSV 줄 순서다.
- 조건, 감정, 화자, 다음 장면, 메모는 제목 바로 아래 `dialogue` 설정 블록에 `이름: 값`으로 쓴다. 대사는 본문 문단이고, `line`·`ending`·`talk`·`wake_choice`는 문단 하나가 한 줄이다.
- 모르는 설정이나 문법 오류는 Markdown 줄과 함께 알린다. 기존 대사 CSV를 옮긴 문서는 다시 CSV로 만들어도 모든 줄과 칸 값이 같다.

### 대사 편집기 (EDITOR-19)

`EyeMaze/대사 편집기` 창에서 Markdown 대사를 노드로 보고 고친다.

- 왼쪽은 문서 목록, 가운데는 노드 흐름, 오른쪽은 고른 노드의 대사, 설정, 이동 대상, 반응이다. 장면, 선택지, 반응, 결말, 독백, 장소 선택, 필드 대사를 추가, 수정, 삭제하고 순서를 바꾼다.
- 노드는 장면(대사) → 선택지(주황) → 반응(대사) → 다음 장면 순서로 이어진다. 선택지 노드에는 열리는 조건, 선택지 글, 이동 대상과 수치가 들어간다. 오프닝 장소 선택지도 하나씩 주황 노드다. 노드 안의 줄은 번갈아 칠한 배경과 구분선으로 나눈다.
- 노드는 게임에서 나오는 순서대로 위에서 아래로 한 줄로 놓는다. 오프닝 독백과 장소 선택, 필드 대사, 만남 문구, 장면, 심연 문구, 결말, 혼자 남은 독백 순서이고 같은 단계 안에서는 문서 순서다. 문구 줄에는 나오는 순간을 표시하고, 차례로 나오는 문구 줄과 시작 장면을 점선으로 잇는다. 장면 아래에 선택지를 가로로, 선택지 아래에 반응을 둔다.
- 위치와 크기는 빈 곳 우클릭의 "자동 배치로 되돌리기"와 "모든 노드 크기 자동으로"로 한꺼번에 되돌린다. 선은 노드 아래쪽에서 나가 다음 노드 위쪽으로 들어간다.
- 노드 안의 줄을 더블클릭하면 그 자리에서 글을 고친다. Enter로 확정하고 Shift+Enter로 줄을 바꾸며, 여러 줄 항목은 바꾼 자리에서 줄이 나뉜다.
- 대사가 두 줄 이상인 노드에서는 대사 줄을 끌어 같은 노드 안에서 순서를 바꾼다. 들어갈 자리에 선이 보이고, 노드 밖에 놓거나 Esc를 누르면 그대로다. 이런 노드는 제목을 끌어 옮긴다. 반응은 설정도 함께 옮겨지고, 다른 대사의 설정은 첫 줄에 남는다.
- 반응 노드(반응이 없으면 선택지 노드) 아래쪽의 연결점을 끌어 장면, 결말, "미로로 들어감", "다음 씬" 노드에 놓으면 이동 대상이 바뀐다. 시작 장면, 미로 계기 장면, 조건부 결말, 오프닝 장소 선택의 `[choice]` 치환을 표시한다.
- 장면이나 결말의 ID를 바꾸면 같은 문서에서 그것을 가리키는 선택지도 바뀐다. 가리키는 선택지가 있는 장면을 지울 때는 끊길 연결을 보여 주고 확인한다.
- 빈 곳을 끌어 여러 노드를 고르고 함께 옮긴다. 노드 모서리를 끌어 크기를 바꾸고, 줄인 노드의 글은 노드 안으로 잘린다.
- 오른쪽 칸의 왼쪽 경계를 끌면 너비가 바뀐다. 파편의 목소리와 설명, 메모처럼 긴 설정은 여러 줄로 보이는 큰 칸에서 고치고, Enter를 누르거나, 칸을 벗어나거나, 다른 항목을 고르거나 저장하면 쓰던 항목에 확정된다.
- 노드 위치, 크기, 확대, 접기, 오른쪽 칸의 너비는 내 컴퓨터에만 저장하고 Markdown에는 쓰지 않는다. 저장(Ctrl+S)은 Markdown만 쓰고, Ctrl+Z와 Ctrl+Y로 되돌린다.
- Markdown이 다른 곳에서 바뀌면, 저장하지 않은 수정이 없을 때 다시 읽고 있으면 다시 읽을지 내 수정을 둘지 묻는다. 문법 오류가 있는 문서는 읽기 전용으로 연다.

### 게임에 반영 (EDITOR-20)

"게임에 반영"을 누르면 Markdown을 저장하고, 검사를 통과할 때만 같은 이름의 대사 CSV 내용을 바꾼다.

- 생성한 CSV를 게임의 대화, 결말, 필드 대사 규칙과 오프닝 장소 선택 규칙으로 검사한다. 오류가 있으면 Markdown 줄과 노드를 알려 주고 CSV를 그대로 둔다.
- 마지막 반영 뒤 CSV가 다른 곳에서 바뀌었으면 달라지는 줄을 보여 주고 확인을 받는다. CSV에서 고친 내용은 Markdown으로 가져오지 않는다.
- 오프닝 독백 줄의 수나 순서가 바뀌면 줄 번호에 걸린 효과음과 함께 알린다.
- 파일 내용만 바꾸므로 `.meta`와 씬의 연결은 그대로다. 반영 뒤 대화, 결말, 필드 대사의 읽은 결과를 비운다.
- "모두 게임에 반영"을 누르면 `DialogueSource`의 모든 Markdown 문서를 차례로 검사해 변경된 CSV를 한꺼번에 반영하고, 오류가 있는 문서는 건너뛰고 목록에 표시한다.

### 시나리오 가져오기 (EDITOR-21)

Obsidian Script Writer 노트에서 "Unity에 적용"을 누르면 노트가 프로젝트로 복사되고, 대사 편집기가 그 내용으로 대사 문서를 바꾼다.

- 노트의 `[파일 이름]` 챕터가 같은 이름의 대사 문서가 된다. `[문구 @…]`, `:장면ID`, `* 선택지`, `[결말 id]`, `[talk id]`와 `[goto x]` 같은 설정 명령으로 게임 정보를 적는다.
- 다른 인물의 대사는 큰따옴표 말, 주인공의 괄호 줄은 생각, 지문은 서술이 된다. 라벨 없이 시작한 선택지 묶음은 앞 줄을 상황 글로 하는 장면이 되고, 묶음 뒤 공통 줄은 각 선택지 반응 끝에 붙는다.
- Unity에서 고치고 시나리오에 적용하지 않은 문서가 있으면 가져오기 전에 묻는다. 문법 오류는 시나리오 줄 번호와 함께 알리고 가져오지 않는다.

### 시나리오에 적용 (EDITOR-22)

대사 편집기의 "시나리오에 적용"을 누르면 고친 대사를 Obsidian 노트와 프로젝트 사본에 되돌려 쓴다.

- 고친 줄만 바뀌고, 씬 제목, 메모, 게임플레이 블록, 등장인물 줄과 원래 줄 모양은 그대로 남는다. 고친 것이 없으면 노트는 바뀌지 않는다.
- Obsidian에서 고치고 적용하지 않은 내용이 노트에 있으면 차이를 보여 주고 덮어쓸지 묻는다.

### 화살표 자유 연결·떼기와 오프닝 분기 편집 (EDITOR-24)

대사 편집기에서 선택지와 대사창 사이의 화살표를 자유롭게 떼고 붙이며, 오프닝 독백에서도 선택지별 분기 대사창과 메인 독백 합류를 편집한다.

- 포트에서 끌어 다른 유효한 노드에 놓으면 이동 대상이 연결되거나 바뀌고, 빈 곳에 놓으면 기존 연결이 끊어진다.
- 이미 그려진 실선 화살표, 점선(`[choice]` 치환·순차 독백), 흐름선(독백→장소 선택, 장면→선택지) 모두 마우스를 올리면 강조되고, 직접 잡아 다른 노드로 옮기거나 빈 곳에 놓아 뗄 수 있다.
- 오프닝 장소 선택지와 오프닝 독백 노드에도 연결점이 있어 독백 → 장소 선택 → 분기 대사창 → 메인 독백 또는 장면으로 자유롭게 잇거나 뗄 수 있다.
- 빈 곳 우클릭 메뉴에서 "독백·문구 줄(line) 추가"를 고르면 앞뒤로 연결되지 않은 독립 독백 칸이 생성되고, 화살표를 연결한 순서대로 흐름이 정해지며, "게임에 반영" 시 존재하지 않는 대상, 빈 독백 대사창, 오프닝·상담 순환 갇힘 등 진행 불가 오류가 있으면 해당 노드와 연결선을 빨간색으로 강조한다.
- 오프닝 독백 줄에는 인스펙터의 `♪` 버튼이나 `sound` 설정으로 효과음(`SoundCue`)을 직접 지정할 수 있으며, `sound`를 지정한 문서는 줄 수가 바뀌어도 줄 번호 효과음 경고를 띄우지 않는다.
- Markdown 저장 시 오프닝 독백·분기·합류 블록과 상담 장면을 화살표(`goto`) 순서대로 정렬해 기록하고, `wake_choice`는 `###` 제목으로 쓴다.

### 미로 조합·동요 문구를 대사 파일에서 읽기 (EDITOR-23)

미로 조합 단계의 의문 문장, 결론 문장, 대화 중 심정 문구와 실패 선택지 동요 문구를 대사 Markdown 원본과 CSV에서 관리하고 게임이 그 대사 파일에서 읽는다.

- `fusion` 항목(`## fusion 결과플래그ID`)의 설정 블록에 `question`과 `conclusion`을 적고, 본문 문단으로 대화 중 심정 문구를 한 줄씩 적는다.
- `line @panic` 항목의 본문 문단으로 실패 시 눈 둘레에 뜨는 동요 문구를 한 줄씩 적는다.
- 대사 편집기에서 `fusion`과 `@panic`을 노드와 속성 칸으로 보고 편집·반영할 수 있다. 대사 파일이 연결되지 않았거나 해당 항목이 없으면 인스펙터 값을 쓴다.

### 파편·플래그 글과 UI 문구를 대사 편집기에서 보고 반영하기 (EDITOR-25)

파편 조사 글·파편별 마음의 목소리·결론 구슬 설명(`Flags.asset`)과 공용 UI·홀로그램·안내 문구(`Game 표`)를 별도 Markdown 원본(`Flags.md`, `UI.md`)으로 두고 대사 편집기에서 보고 수정해 게임 CSV에 반영한다.

- `Flags.md`는 `## flag ID` 형식으로 파편·결론·플래그 항목을 담으며, "게임에 반영" 시 `Assets/Localization/Data/Flags.asset`를 갱신하고 플래그 정의를 다시 읽는다.
- `UI.md`는 `## ui 키` 형식으로 공용 UI·홀로그램 문구를 담으며, "게임에 반영" 시 `Game 표`를 갱신하고 공용 문구를 다시 읽는다.

### 여러 줄 상황글 (EDITOR-26)

장면(`scene`)의 상황글도 여러 줄(문단)로 적을 수 있고, 게임에서는 Space/클릭으로 한 줄씩 넘기며 보여 준 뒤 마지막 줄에서 선택지를 띄운다.

- Markdown(`## scene ID`)에서 빈 줄로 문단을 나누면 CSV에 같은 `scene` ID의 연속 줄로 나가고, `back`·`trigger` 같은 장면 설정은 첫 줄에만 붙는다.
- 대사 편집기에서 `scene` 노드의 속성 칸(`+ 줄 추가`)과 더블클릭(Shift+Enter)으로 상황글 줄을 여러 개 편집할 수 있다.
- 책상 상담(`DialogueRunner`)과 미로 내담자 대화(`ClientTalk`) 모두 상황글 앞 줄을 한 줄씩 넘긴 뒤 마지막 줄과 함께 선택지를 보여 준다.

## 레거시

### 에디터 도구 없음 (EDITOR-15)

Unity 에디터 메뉴에 `EyeMaze` 항목이 없다. 대사 편집기, 기획 데이터 검사, 새 대화 CSV 만들기, 플래그 관리자, 번역 도구, 씬 만들기 도구를 두지 않는다. EDITOR-19로 대사 편집기가 다시 생겼다. 플래그, 번역, 씬 만들기 도구는 여전히 없다.

---

## 자세히

<details>
<summary>개발자용: 고칠 때 볼 것 (주의, 하지 않는 것, 구성, 코드 단서, 메모)</summary>

### 주의

- `EDITOR-19` Unity의 글 칸은 화면에서의 순서로 쓰던 글을 기억한다. 고른 항목이나 줄의 순서, 수를 바꾸는 코드는 먼저 쓰던 값을 넣고 입력을 끝내야(`DialogueEntryInspector.CommitDraft`, `StopTyping`) 앞의 글이 다른 줄에 들어가지 않는다. 같은 까닭으로 `DelayedTextField`는 쓰지 않는다.
- `EDITOR-10` 조건 수치에 쓰는 계산 플래그는 `dilation_0_5`, `dilation_le_0_2` 같은 ID로 `Flags.asset`에 둔다.
- `EDITOR-10` `ending`이 없는 선택지에 `ending_need`를 쓰지 않는다. 판정은 그 선택지의 수치와 `set`을 반영한 뒤 한다.
- `EDITOR-11` 빈 `reply` 줄을 두지 않는다.
- `EDITOR-16` `reply`는 바로 위 `choice`에, `choice`는 바로 위 `scene`에 붙는다. 사이에 다른 종류의 줄이 끼면 끊긴다.
- `EDITOR-16` 옛 형식(`dialogue` 줄, `response` 칸, `ending` 줄의 `@` 문구)은 읽지 않고 오류로 알린다.
- `EDITOR-17` 대사 파일이 연결된 컴포넌트는 인스펙터의 독백 줄과 호출 서술을 쓰지 않는다. FacilityCall 씬에서는 둘 다 비워 두었다.
- `EDITOR-18` 대사 CSV를 직접 고치면 다음 반영 때 덮어써진다. 대사는 Markdown에서 고친다.
- `EDITOR-18` 한 문단 안에서 줄을 바꾸면 오류다. Obsidian의 줄바꿈도 그대로 오류가 되므로 줄을 나눌 때는 빈 줄을 둔다.
- `EDITOR-18` `choice`의 `id`는 쓰지 않는다. CSV로 나갈 때 위 장면 ID가 들어간다.
- `EDITOR-20` 검사 위치는 생성한 CSV의 줄 번호로 찾는다. 생성 CSV는 칸 안에 줄바꿈이 없어야 n행이 (n-2)번째 줄이 된다.
- `EDITOR-20` 외부 수정 판단은 내 컴퓨터에 남긴 마지막 반영 해시로 한다. 다른 컴퓨터에서 처음 반영하면 내용이 다를 때 확인 창이 뜬다.
- `EDITOR-11` 결과 줄을 넘기는 동안 선택지 버튼을 숨기고 들여다보기와 숫자 선택을 받지 않는다. 수치 안내 문구는 마지막 줄 뒤에 붙인다.

- `EDITOR-21` 자동 장면 ID(`auto_번호`)는 파일 안 장면 순서로 정해진다. 시나리오 앞쪽에 장면을 더하면 뒤 자동 장면의 ID와 노드 위치 기억이 바뀐다. 오래 쓸 장면은 `:라벨`을 붙인다.
- `EDITOR-22` 되돌리기는 기기의 기준본(`UserSettings/DialogueEditor/scenario/`)을 바탕으로 한다. 기준본이 없는 기기에서는 프로젝트 사본을 기준으로 한다.
- `EDITOR-22` 고친 줄의 화자는 고치기 전 줄을, 새로 더한 큰따옴표 말은 앞선 다른 인물(없으면 머리말 `characters`의 첫 인물)을 쓴다.
- `EDITOR-24` 묶여 있는 `wake_choice` 중 하나에 화살표를 연결하면 해당 선택지만 별도 `wake_choice` 항목으로 분리해 개별 `goto`를 저장한다. 이름이 같은 두 번째 이후 `@wake` 노드에 화살표를 놓으면 `@wake.part_N` 고유 ID를 자동으로 부여한다.

### 하지 않는 것

- CSV에서 고친 내용을 Markdown으로 자동으로 가져오지 않는다.
- 옛 편집기의 텍스트 뷰, 신뢰도·부담감 표시는 두지 않는다.
- 시나리오와 대사 문서를 실시간으로 맞추지 않는다. 시나리오의 중첩 선택지와 Unity에서 새 챕터 만들기는 지원하지 않는다.
- 날짜에 따른 회차 전환은 하지 않는다. Day2 이후 파일도 같은 형식으로 둔다.

### 구성

- 씬의 `ClientCase._dialogueCsv`가 회차 CSV를 가리키고, 그 손님의 `Client._talkCsv`가 같은 파일을, `_dialogueActorId`로 자기 Talk 행을 고른다.
- `OpeningMonologue._dialogueCsv`가 같은 씬의 대사 파일을 가리키면 `@wake` 줄을 쓴다.
- `Assets/Data/DialogueSource/X.md`는 `Assets/Data/Dialogue/X.csv`로 반영된다. 이름으로만 짝을 맞춘다.
- `.obsidian/`은 Git에서 빠지고, Unity는 점으로 시작하는 폴더를 읽지 않는다.
- 시나리오 사본은 `Assets/Data/Scenario/<노트 이름>.md`이고 Git에 들어간다. Obsidian 노트 경로는 기기마다 `UserSettings/DialogueEditor.json`에 둔다. Obsidian 쪽 버튼은 사용자 보관함의 Script Writer 플러그인에 있다.

### 코드 단서

기능을 고칠 때 먼저 볼 곳이다.

| 기능 | 찾을 곳 |
|---|---|
| EDITOR-08 | `ClientCase.DialogueCsv`, `Client.Talk` |
| EDITOR-10 | `AbyssEnding.StartEnding`, `EndingScript` |
| EDITOR-11 | `DialogueRunner.NextResponseLine` |
| EDITOR-16 | `DialogueScript.Parse`, `DialogueScript.ReadScene`, `DialogueScript.AddReply`, `EndingScript.Parse` |
| EDITOR-17 | `OpeningMonologue.UseDialogueLines` |
| EDITOR-18 | `DialogueMarkdown.Parse`, `DialogueSourceCsv.ToRows` |
| EDITOR-19 | `DialogueEditorWindow`, `DialogueGraphView` |
| EDITOR-20 | `DialogueSourcePublisher.Publish` |
| EDITOR-21 | `ScenarioFormat.Parse`, `ScenarioSync.Import` |
| EDITOR-22 | `ScenarioFormat.Render`, `ScenarioSync.ApplyToScenario` |
| EDITOR-24 | `DialogueGraphView.HitEdge`, `DialogueGraphView.DropLink`, `DialogueSourceEdits.LinkWakeChoice`, `DialogueSourceEdits.LinkLine` |
| EDITOR-23 | `EndingScript.Parse`, `FragmentFusion.FusionDataOf`, `EyePanic.LoadWords` |
| EDITOR-25 | `DialogueSourcePublisher.SaveDocument`, `DialogueSourceCsv.ToRows`, `DialogueSourceDocument.IsFlagDocument` |
| EDITOR-26 | `DialogueScript.AddSceneLine`, `DialogueRunner.ShowSituationInDialogue`, `ClientTalk.Enter` |

### 메모

- 대사 편집기 창, 텍스트 뷰, 노드 트리, 트리 편집, 저장과 오류, 실행 취소, 화면 조절, 선택지 수치, 기억 파편 추가, 모르는 칸 보존(EDITOR-01~07, 09, 12, 13)은 EDITOR-15에서 도구와 함께 지웠다. 지운 번호는 다시 쓰지 않는다.

</details>

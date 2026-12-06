# 기획 데이터 (대화 / 플래그 / 문구)

화면에 나오는 글은 모두 Unity 문구 표(Localization 패키지의 String Table)에 있습니다. CSV에는 글 대신 그 글의 key만 적고, 순서·조건·이동 같은 구조만 둡니다. 글 고치는 법은 3절에 있습니다.

모든 CSV는 **UTF-8**로 저장합니다.
- 엑셀: `파일 → 다른 이름으로 저장 → CSV UTF-8(쉼표로 분리)(*.csv)`
  - 그냥 `CSV(쉼표로 분리)`로 저장하면 CP949로 저장돼 한글이 깨집니다. Unity Console에 "UTF-8이 아니다" 오류가 뜹니다.
- 구글 시트: `파일 → 다운로드 → 쉼표로 구분된 값(.csv)` (항상 UTF-8)

```
Data/
  Flags.csv            ← 플래그 목록 (전체 공용). 파편 이름과 힌트 글은 Flags 문구 표
  Flashbacks.csv       ← 회상 대본 구조. 글은 Flashbacks 문구 표
  Loc/LocalizationSettings.asset ← 지원 언어(Locale)와 시작 언어 규칙
  Loc/Locales/         ← 언어 에셋 (ko 원문, en, ja)
  Loc/Tables/          ← 문구 표. UI(공용 문구), Scene(씬 인스펙터 문구), Glossary(번역 용어집), Flags(파편 힌트), Flashbacks(회상), Dialogue_<대사 파일 이름>(대사)
  Loc/LocConfig.asset  ← 언어별 폰트
  Dialogue/            ← 인물·회차 또는 씬 파일. 한 파일에 필드 대사(talk), 정해진 순간의 글(line), 상담 장면·선택지·반응(scene, choice, reply), 결말(ending)을 게임 순서대로 둔다. 글은 Dialogue_<파일 이름> 문구 표
    Eunjae_Day1.csv    ← 은재 1회차 (은재 어머니의 필드 대사 포함)
    Navigator_Day1.csv ← 항로 관리자 1회차 (테스트 씬 NavigatorTest)
    Facility_Call.csv  ← FacilityCall: 기상 독백, 호출, 나디아 첫 만남
    Facility_Maze.csv  ← FacilityEyeMaze: 나디아 미로 속 질문과 문 대화
    Facility_End.csv   ← FacilityEnd: 미로 뒤 나디아와의 대화
```

CSV는 텍스트 편집기나 스프레드시트로 직접 고칩니다. Unity 에디터에는 이 파일들을 편집하거나 검사하는 메뉴가 없습니다. 잘못된 줄은 게임을 실행할 때 Console에 나옵니다. 문구 표는 3절처럼 내려받아 고치고 올려넣습니다.

---

## 1. Flags.csv — 플래그 목록

| 열 | 뜻 |
|---|---|
| id | 플래그 이름. 영문 소문자, 숫자, `_`만 사용 (공백, `|`, 쉼표 금지) |
| description | 설명 (기획 메모) |
| source | 어디서 켜지는지 메모 (파편 / 대화 / 계산) |
| condition | 비워 두면 일반 플래그입니다. 채우면 **계산 플래그**가 됩니다 (아래 참고) |
| memo | 자유 |

플래그가 켜지는 곳은 세 군데입니다.
1. **기억 파편**을 주우면: 파편 인스펙터의 `Flag` 칸
2. **대화 선택지**를 고르면: 인물·회차 CSV의 `set` 칸
3. **필드 대사**를 끝까지 보면: 인물·회차 CSV `talk` 줄의 `set` 칸

### 계산 플래그 (condition)
수치 조건이나 "아직 안 했을 때" 같은 조건도 **플래그로 이름을 붙여** 씁니다. 대화 CSV에는 계속 이름만 적습니다.

| id | condition | 뜻 |
|---|---|---|
| dilation_0_5 | `dilation>=0.5` | 동공 0.5 이상 |
| not_asked_piano | `!asked_piano` | asked_piano가 **꺼져** 있을 때 |
| eunjae_piano_ready | `dilation>=0.5 & clue_sheet_music` | 둘 다 만족 (`&` = 그리고) |

- 쓸 수 있는 수치: `dilation`(동공 0~1)
- 비교: `>=` `<=` `>` `<` `==` `!=`
- 다른 플래그 이름이나 `!플래그`를 `&`로 섞어도 됩니다.
- 계산 플래그는 지금 값으로 계속 계산되므로, `set`으로 켤 수 없습니다.

새 플래그는 Flags.csv에 한 줄 추가한 뒤 위 세 곳 중 하나에서 켜고, 대화 CSV의 `need`에 적어 쓰면 됩니다.
Flags.csv에 없는 이름을 쓰면 검사 오류가 납니다(오타 방지).

### 힌트 글
파편은 각각 플래그 하나와 연결돼 있으므로, `Flags` 문구 표의 `<플래그 id>.title`(파편 이름), `<플래그 id>.text`(주웠을 때 힌트 글)에 글을 적습니다.
항목이 없으면 파편 인스펙터의 문구 칸에 연결한 글을 씁니다.

## 2. Dialogue/인물_DayN.csv — 한 인물의 한 회차

인물 한 명의 한 회차(예: `Eunjae_Day1.csv`), 또는 한 씬(예: `Facility_Call.csv`)에 필요한 대사를 한 파일에 둡니다. **위에서 아래로 읽으면 게임에서 나오는 순서**가 되도록 적습니다.

첫 칸 `section`이 그 줄이 무엇인지 말합니다.

| section | 뜻 |
|---|---|
| `talk` | 필드에서 말을 걸었을 때의 대사 한 줄 (2-4) |
| `line` | 정해진 순간에 한 번 나오는 글 한 줄. 기상 독백, 호출 서술, 인사 등 (2-1) |
| `scene` | 대화 장면의 시작. `key`가 그 장면의 상황 글 (2-2) |
| `choice` | 바로 위 장면의 선택지 하나 (2-2) |
| `reply` | 바로 위 선택지를 고른 뒤 나오는 반응 한 줄 (2-2) |
| `ending` | 상담 결말 대사 한 줄 (2-5) |

대사 구조를 고칠 때 보는 칸은 왼쪽의 `section`, `id`, `key`, `goto`입니다. 조건과 수치 칸은 오른쪽에 있습니다.

`key` 칸에는 글 대신 그 줄의 글 key를 적습니다. 글은 `Dialogue_<파일 이름>` 문구 표의 그 key 항목에 있습니다. key는 파일 안에서 겹치지 않게 짓고, 한 번 정하면 바꾸지 않습니다(번역이 key로 짝을 맞춥니다). 지금 파일은 다음 규칙으로 지었습니다.

| 줄 | key |
|---|---|
| `line` | `<id>.<번호>` (예: `@greet.1`) |
| `scene` | 장면 id (예: `arm`) |
| `choice` | `<장면 id>.c<번호>` (예: `arm.c1`) |
| `reply` | `<선택지 key>.r<번호>` (예: `arm.c1.r1`) |
| `ending` | `ending.<id>.<번호>` (예: `ending.truth.1`) |
| `talk` | `talk.<actor>.<id>.<번호>` |

```
section,id,key,goto,dilation,emotion,back,memo
line,@greet,@greet.1
line,@greet,@greet.2
scene,start,start
choice,start,start.c1,arm
reply,,start.c1.r1
reply,,start.c1.r2
choice,start,start.c2,arm
reply,,start.c2.r1
scene,arm,arm
...
```

새 줄을 더할 때는 CSV에 줄과 key를 적고, 대사 문구 표에 같은 key로 글을 넣습니다(3절).

- 열 순서는 바꿔도 됩니다. 파일에 없는 열은 빈칸으로 읽으므로, 그 파일에서 쓰지 않는 열은 없어도 됩니다. 새 조건이 필요하면 그 열(예: `need`)을 머리글에 더합니다.
- 큰따옴표가 있는 줄은 인물의 말, 없는 줄은 주인공의 생각이나 서술입니다.
- 주인공의 생각인 줄(`line`, `scene`, `reply`)에는 `speaker` 칸에 `player`를 적습니다. 책상 화면에서 이 줄이 떠 있는 동안에만 손님 그림이 어두워집니다. 손님의 몸짓이나 표정을 보여 주는 서술 줄은 비워 둡니다.
- 첫 칸이 `#`으로 시작하는 줄은 주석으로 처리됩니다.
- `actor` 열은 필드 대사(`talk`)가 있는 파일에만 둡니다.
- 씬 연결: 손님(ClientCase)의 `Dialogue Csv`에 이 파일을 놓으면 상담, 엔딩, 문구를 이 파일에서 읽습니다. 필드 NPC(Client)의 `Talk Csv`에 같은 파일을, `Dialogue Actor Id`에 그 NPC의 actor ID를 적으면 그 actor의 `talk` 줄만 읽습니다. 기상 독백(OpeningMonologue)과 호출 단말(DeskCallTerminal)의 `Dialogue Csv`에 놓으면 `@wake`, `@call` 줄을 씁니다.
- 회차 번호(`Day2` 등)는 파일 이름으로만 나눕니다. 날짜에 따라 회차 파일을 바꾸는 기능은 아직 없습니다.

### 2-1. line — 정해진 순간의 글

`id`에 아래 이름을 쓰고 `key`에 글의 key를 적습니다. 같은 `id`를 여러 줄 쓰면 한 줄씩 이어집니다.

| id | 언제 |
|---|---|
| `@wake` | 씬이 시작될 때 검은 화면의 독백. 한 줄씩 넘긴다 (OpeningMonologue에 이 파일을 연결했을 때) |
| `@call` | 책상의 호출 단말로 사람을 부를 때의 서술 (DeskCallTerminal에 이 파일을 연결했을 때) |
| `@greet` | 처음 마주 앉자마자 나오는 말. 줄마다 한 줄씩 넘기고, 다 넘기면 시작 장면의 선택지가 나온다 |
| `@idle` | 대화 장면이 없을 때 상황 칸 |
| `@intro` | 이 사람 눈 속(만남 화면)에 처음 들어왔을 때 |
| `@gaze` | 미로를 처음 들여다볼 때 안내 한 줄 아래에 붙는 상대의 첫마디 |
| `@abyss` | 미로를 지나 심연(동공 안)에 들어왔을 때 |

### 2-2. scene, choice, reply — 눈 속 상담

- `scene` 줄이 장면 하나를 엽니다. `id`가 장면 이름이고 `key` 항목이 그 장면의 상황 글입니다. **`trigger`가 비어 있는 첫 장면이 시작 장면**입니다.
- `choice` 줄은 바로 위 장면의 선택지입니다. `id`는 비워도 되고, 적으면 위 장면 id와 같아야 합니다.
- `reply` 줄은 바로 위 선택지를 고른 뒤 나오는 반응 한 줄입니다. 반응이 여러 줄이면 `reply`를 여러 줄 씁니다. 게임에서 한 줄씩 넘깁니다. 빈 `reply`는 쓰지 않습니다.
- 줄 사이에 다른 종류의 줄(`line`, `ending`, `talk`)이 끼면 위 장면과 선택지는 거기서 끝납니다.
- 장면 하나에 선택지는 **최대 3개**입니다(뒤로가기 제외).

상담은 시작 대화 → 미로 스테이지 순서로 흐릅니다. 시작 대화에서 `goto`가 `@maze`인 선택지를 고르면 미로 스테이지가 시작되고, 그 뒤로는 `trigger` 장면만 나옵니다(2-3).

`scene` 줄에 쓰는 칸:

| 열 | 뜻 | 예 |
|---|---|---|
| id | 장면 id | `window` |
| key | 장면 상황 글의 key | `window` |
| back | 뒤로가기를 붙이지 않을 때 `-` 또는 `none` (아래 참고) | `-` |
| trigger | 미로 스테이지에서 이 장면이 나오는 계기 (2-3) | `gate:eunjae_gate_1` |
| speaker | 한마디 장면(선택지 없음)을 말하는 사람. 비우면 서술, `player`면 주인공, 그 밖에는 인물 이름. 시작 대화의 장면이면 `player`일 때 상황 글을 주인공의 생각으로 본다 | `player` |

`choice` 줄에 쓰는 칸:

| 열 | 뜻 | 예 |
|---|---|---|
| key | 내가 하는 말(선택지)의 key | `window.c1` |
| goto | 고르면 이동할 장면 id. 비우면 시작 대화에서는 그 장면에 머물고, 미로 스테이지에서는 미로로 돌아갑니다. `@maze`면 미로 스테이지를 시작하고, `@next`면 반응 마지막 줄에서 눈을 들여다본 뒤 `GameFlow`에 정한 다음 씬의 미로로 넘어갑니다 | `phone` / `@maze` / `@next` |
| need | 이 선택지를 고르는 데 필요한 플래그. 여러 개면 `\|`로 구분하고, 모두 켜져야 합니다. 안 켜져 있으면 그 선택지는 보이지 않습니다 | `eunjae_piano_hands` |
| set | 고르면 켜지는 플래그 (`\|`로 여러 개) | `asked_piano` |
| dilation | 동공 변화 (-1 ~ 1) | `0.15` |
| ending | 고르면 바로 이 엔딩으로 끝. 같은 파일 `ending` 줄의 id (goto와 같이 쓰지 않음) | `expose` |
| ending_need | `ending`이 있는 선택지에만. 채우면 고른 뒤 이 플래그가 모두 켜져 있을 때만 엔딩으로 가고, 아니면 반응과 goto로 진행합니다. 이때는 goto와 같이 쓸 수 있습니다 (need는 선택지가 열리는 조건) | `dilation_0_5` |
| emotion | 고른 뒤 내담자의 감정. `calm`(평온), `guarded`(경계), `anxious`(불안), `sad`(슬픔), `relieved`(안도) 중 하나. 비우면 감정을 바꾸지 않습니다. 감정이 바뀌면 눈 표현이 바뀝니다 | `anxious` |
| memo | 자유. 게임에서 읽지 않습니다 | |

`reply` 줄은 `key` 칸과, 주인공의 생각인 줄이면 `speaker` 칸(`player`)을 씁니다.

### 2-3. 미로 스테이지의 장면 (trigger)

미로를 걷다가 계기가 생기면 그 `trigger`의 장면이 나옵니다. 같은 계기의 장면이 여럿이면 위에 있는 장면이 나옵니다.

- **선택지가 있는 장면**: 미로가 멈추고 상황 창과 선택지가 나옵니다. 미로로 그냥 돌아가는 선택지는 붙지 않으므로 하나를 골라야 합니다(고를 수 있는 선택지가 하나도 없을 때만 `(말없이 다시 눈을 들여다본다.)`가 붙습니다). 뒤로가기는 붙지 않습니다. 고른 선택지에 `goto`가 없으면 반응 뒤 미로로 돌아갑니다.
- **선택지가 없는 장면(한마디)**: 상황 글이 대화 칸에 잠깐 흐르고 사라집니다. 미로는 멈추지 않습니다. `choice` 없이 `key`와 `trigger`를 적은 `scene` 줄 하나로 만듭니다.

| trigger | 나오는 때 | 횟수 |
|---|---|---|
| `gate:플래그` | 그 플래그로 여는 잠긴 문에 막혔고, 이 장면에 그 플래그를 `set`하는 고를 수 있는 선택지가 있을 때 | 다가갈 때마다 |
| `gate_wait:플래그` | 그 문에 막혔지만 위 조건이 안 될 때 (단서가 모자람) | 처음 한 번 |
| `gate_question:플래그` | 그 문에 막혔지만 위 조건이 안 될 때. 선택지 없이 상황 글(내담자에 대한 의문)을 대화 칸 대신 **화면 가운데 자막**으로 띄우고, 문 옆 칸을 벗어나면 사라집니다. 미로는 멈추지 않습니다. 이 장면에 선택지를 두면 **추리 질문 문**이 되어, 문에 닿을 때마다 미로가 멈추고 상황 글이 대화 칸에, 선택지가 답으로 나옵니다. 문 플래그를 `set`하는 선택지가 맞는 답이고 구슬은 쓰지 않습니다 | 문 옆에 있는 동안 |
| `pickup:파편플래그` | 그 파편을 주웠을 때 (미로 스테이지에서는 회상이나 글 읽기 없이 바로 기억 목록에 들어간다) | 한 번 |
| `layer:번호` | 그 층(바깥이 0)에 처음 들어섰을 때. 미로 스테이지가 시작될 때 시작한 층에 들어선 것으로 친다 | 한 번 |
| `combine:플래그A+플래그B` | 단서 칸에서 두 구슬을 조합할 때(순서 상관없음). 상황 글이 추리 질문, 선택지가 답이다. 합친 구슬 플래그를 `set`하는 선택지가 맞는 답이고, 맞으면 두 구슬이 그 구슬 하나가 된다. 합친 구슬의 이름과 설명은 `Flags` 문구 표에 둔다 | 조합할 때마다 |

- 파편을 읽어 어떤 문의 `gate:` 장면 선택지를 새로 고를 수 있게 되면, 그 파편의 한마디 아래에 "(닫혀 있던 문 앞에서 이 이야기를 꺼낼 수 있을 것 같다.)"가 붙습니다.

### 뒤로가기 ("다른 질문을 해볼까요?")
- 시작 대화에서 **시작 장면이 아닌 모든 장면**에 자동으로 마지막 선택지 `다른 질문을 해볼까요?`가 붙습니다. 고르면 바로 전 장면으로 돌아갑니다.
- 문구를 바꾸려면 대사 문구 표에 `<장면 key>.back` 항목을 더해 원하는 문구를 적습니다.
- 그 장면에서 뒤로 못 가게 하려면 `back` 칸에 `-`를 적습니다. 대신 `다른 이야기를 해볼까요?`(처음 장면으로 돌아가기)가 붙습니다.
- 둘 다 붙이지 않으려면 `back` 칸에 `none`을 적습니다. 고백처럼 끊지 않고 이어 가는 장면에 씁니다. 이 장면의 선택지에는 모두 `goto`나 `ending`을 넣어 막히지 않게 합니다.
- 좋은 말(동공이 오르는 선택지)은 한 번만 수치가 오릅니다. 뒤로 갔다가 같은 선택지로 다시 들어가면 수치 변화 없이 장면만 이동합니다.
- 장면 이동, 엔딩, set, emotion이 하나도 없는 선택지와 동공이 줄어드는 선택지는 한 번 고르면 목록에서 빠집니다.

### 허브 구조 예시
```
section,id,key,goto,need,set,dilation,back
scene,hub,hub
choice,hub,hub.c1,piano,,,0
reply,,hub.c1.r1
choice,hub,hub.c2,phone,eunjae_phone_flipped,,0.1
reply,,hub.c2.r1
scene,piano,piano
choice,piano,piano.c1,,,asked_piano,0.1
reply,,piano.c1.r1
scene,phone,phone
choice,phone,phone.c1,,asked_piano,,0.2
reply,,phone.c1.r1
```
→ `piano`, `phone`에는 뒤로가기가 자동으로 붙어 `hub`로 돌아갑니다. `phone`의 질문은 `piano`에서 `asked_piano`를 켜야 열립니다.

### 2-4. talk — 필드에서 말 걸었을 때

**한 줄 = 대사 한 줄.** 같은 actor·`id`를 가진 줄들이 한 번의 대화가 되며, Space를 누를 때마다 한 줄씩 넘어갑니다.

| 열 | 뜻 |
|---|---|
| actor | 이 대사를 하는 필드 NPC의 actor ID |
| id | 대화 이름 |
| need | 이 대화가 나오는 데 필요한 플래그 (`\|`로 여러 개) |
| set | 이 대화를 끝까지 보면 켜지는 플래그 |
| speaker | 비우면 말을 건 사람, `-`이면 이름 없는 서술, `???`이면 이름 자리에 ???를 보임(초상화는 말을 건 사람 것, 아직 누군지 모를 때), 다른 이름을 쓰면 그 사람이 말함(초상화도 그 사람 것) |
| key | 대사의 key |
| memo | 자유 |

- 말을 걸면 그 actor의 대화 중 **위에서부터** need가 모두 켜진 첫 대화가 나옵니다. 그래서 "다시 말 걸었을 때"처럼 조건이 있는 대화를 위쪽에 둡니다.
- 예약된 id:
  - `enter`: 컷신으로 들어와서 하는 말 (은재 어머니의 첫 대사 등)
  - `reveal`: 이 사람과 이야기한 뒤 다음 사람이 들어올 때의 서술
- 상담 손님(은재)은 상담이 끝난 뒤에만 자기 actor의 talk 대화가 나옵니다. 맞는 대화가 없으면 엔딩의 after가 나옵니다.

```
section,actor,id,key,need,set,speaker
talk,EunjaeMom,again,talk.EunjaeMom.again.1,eunjae_mom_talked,,
talk,EunjaeMom,enter,talk.EunjaeMom.enter.1,,eunjae_mom_talked,
talk,EunjaeMom,enter,talk.EunjaeMom.enter.2,,,
talk,EunjaeMom,reveal,talk.EunjaeMom.reveal.1,,,-
```

### 2-5. ending — 상담 결말

**한 줄 = 엔딩 대사 한 줄.** 같은 `id`끼리 한 엔딩입니다.

| 열 | 뜻 |
|---|---|
| id | 엔딩 id. `choice` 줄의 `ending` 칸에서 부르는 이름 |
| key | 엔딩 대사의 key |
| memo | 자유 |

- 엔딩 동안 상황 칸 문장은 대사 문구 표의 `<첫 줄 key>.situation`, 필드로 돌아온 뒤 이 사람에게 말을 걸면 나오는 말은 `<첫 줄 key>.after` 항목에 둡니다.

- `truth`는 심연 핵심에 닿으면 게임이 직접 부르는 엔딩이라 꼭 있어야 합니다.
- 그 밖의 엔딩(`expose` 등)은 `choice` 줄의 `ending` 칸에서 부릅니다.
- `@`로 시작하는 문구는 `ending`이 아니라 `line` 줄에 씁니다.

## 3. 문구 표 — 글과 번역 고치기

화면에 나오는 글은 `Loc/Tables/`의 문구 표에 있습니다. 한 항목(key)에 원문(`ko`)과 번역(`en`, `ja`)이 나란히 있습니다. 번역이 비어 있으면 원문이 나옵니다. 규칙은 스펙 `docs/specs/localization.md`에 있습니다.

| 표 | 담는 글 |
|---|---|
| UI | 공용 문구 (오프닝, 안내, 시스템 메시지, 층 이름, 잠긴 문, 인물 이름 `name.`, 대명사 `pron.`) |
| Scene | 씬 인스펙터 문구 칸에 연결한 글 (파편 예비 글, NPC 재대화, 호출 단말 등) |
| Flags | 파편 이름(`<id>.title`)과 힌트 글(`<id>.text`) |
| Flashbacks | 회상 대사 |
| Dialogue_<대사 파일 이름> | 그 대사 파일의 글 |
| Glossary | 번역 용어집. 게임은 읽지 않고 번역할 때 참고한다 |

**내려받고 올려넣기.** 글은 CSV로 내려받아 고치고 다시 올려넣습니다. 프로젝트에는 글 CSV를 두지 않습니다.
1. `Window > Asset Management > Localization Tables`를 열고 고칠 표를 고릅니다.
2. 창 위쪽 `Export > CSV(With Comments)...`로 내려받습니다(메모 칸 포함). 구글 시트에서는 `파일 → 가져오기`로 열고, 고친 뒤 `파일 → 다운로드 → 쉼표로 구분된 값(.csv)`으로 받습니다.
3. 같은 창의 `Import > CSV...`로 올려넣습니다. key가 같은 항목의 글이 바뀌고, **파일에 없는 항목은 지워집니다.** 표 일부만 올릴 때는 `Import > CSV(Merge)...`를 씁니다.
4. 내려받은 CSV는 작업용 임시 파일이라 저장소에 넣지 않습니다.
- 작은 고침은 Localization Tables 창에서 칸을 바로 고쳐도 됩니다.
- 코드가 부르는 key(`msg.`, `ui.`, `hint.`, `holo.` 등)는 이름을 바꾸면 안 됩니다. 인스펙터의 문구 칸은 key를 바꾸면 그 칸에서 다시 골라 연결합니다.

- `{name}`, `{n}`, `{layer}` 같은 칸은 게임이 채웁니다. key마다 쓸 수 있는 칸은 그 key를 쓰는 인스펙터 문구 칸 설명이나 원문 항목의 메모를 참고하세요. 번역에도 같은 칸을 그대로 둡니다.
- 한 줄씩 넘기는 글은 `opening.1`, `opening.2`처럼 번호를 붙인 key로 나눕니다. 번호가 끊기는 곳까지 읽습니다.
- 인스펙터나 코드에 기본 글이 있는 key(`layer.0`, `gate.first` 등)는 표에서 항목을 지우면 그 기본 글이 나옵니다.
- 지원 언어와 시작 언어 규칙은 `Loc/LocalizationSettings.asset`, 언어별 폰트는 `Loc/LocConfig.asset`에 있습니다.
- 공용 문구에서 지금 손님을 가리킬 때는 `{client}`(이름), `{client_pron}`(그녀/그)을 씁니다. 이름은 `name.<이름>`, 대명사는 `pron.<이름>` 줄의 글로 바뀝니다.
- 이름 뒤 조사는 `{client|이/가}`, `{name|은/는}`, `{client|을/를}`처럼 적으면 받침에 맞춰 붙습니다(앞쪽 = 받침 있을 때).
- 화면에 보이는 인물·대상 이름은 `name.<원래 이름>` 줄로 번역합니다(예: `name.은재 어머니`). 줄이 없으면 원래 이름이 보입니다.
- 코드가 기본 글 없이 부르는 key가 표에 없으면 화면에 "No translation found"나 key 이름이 보입니다. 항목을 지우기 전에 코드와 인스펙터에서 쓰는지 확인하세요.

## 4. 새 인물·회차 추가
1. 기존 회차 파일(예: `Facility_Call.csv`)을 복사해 `인물_Day1` 같은 이름으로 저장하고, 머리글만 남기고 줄을 새로 적습니다. Unity가 새 `.meta`를 만들게 둡니다.
2. Localization Tables 창에서 `New Table Collection`으로 `Dialogue_<파일 이름>` 문구 표(String Table, 언어 ko·en·ja, 위치 `Loc/Tables`, Preload 켬)를 만들고 줄마다 key와 글을 넣습니다.
3. 씬의 손님(ClientCase) 인스펙터 `Dialogue Csv` 칸에 그 파일을 끌어다 놓습니다. 엔딩과 문구도 이 파일에서 읽습니다.
4. 필드 대사가 있는 사람(Client)마다 `Talk Csv` 칸에 같은 파일을 놓고 `Dialogue Actor Id`에 그 사람의 actor ID를 적습니다. 보호자처럼 상담 인물이 아닌 사람의 대사도 같은 파일에 다른 actor로 적습니다.
5. Play로 대화를 진행해 흐름을 확인하고, Console에 `[대화 CSV]` 오류가 없는지 봅니다.

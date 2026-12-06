# 대사 파일

접두어 `EDITOR` · 다음 번호 `EDITOR-18`

한 인물·회차의 등장 대화, 상담 선택지, 결말을 대사 CSV 하나에 적고, 게임이 그 파일로 상담과 결말을 실행한다. 대사 파일은 텍스트 편집기나 스프레드시트로 고치고, 글은 대사 문구 표(LOC-13)에 있다.

## 흐름

```mermaid
flowchart TD
    A["Dialogue/인물_DayN.csv (게임 순서대로 적음 EDITOR-16)"] --> B[게임이 같은 CSV로 상담·엔딩·필드 대사 실행 EDITOR-08]
    B --> C[선택지를 고르면 반응을 한 줄씩 EDITOR-11]
    C --> D[결말 조건으로 결말을 정함 EDITOR-10]
```

인물·회차마다 대사 파일 하나가 순서와 조건의 원본이고, 그 글은 같은 이름의 대사 문구 표(`Dialogue_파일 이름`)에 있다. Unity 에디터에는 대사 파일을 편집하거나 검사하는 메뉴와 도구가 없다(EDITOR-15).

## 기능

### 게임 연결 (EDITOR-08)

씬의 손님과 필드 인물은 연결된 대사 파일로 상담, 결말, 필드 대화를 실행한다.

### 결말 조건 (EDITOR-10)

게임은 대사 파일에 적힌 조건으로 결말을 정한다.

- truth: 심연 핵심에 닿으면 언제나 이 결말이다.
- 선택지로 바로 가는 결말은 그 선택지를 고를 수 있는 조건과, 고른 뒤 결말로 갈 조건을 따로 둔다.

### 여러 줄 결과 (EDITOR-11)

선택지를 고른 뒤의 반응을 여러 줄로 쓸 수 있고, 게임에서는 한 줄씩 넘기며 보여 준다.

### 게임 순서대로 읽히는 대사 파일 (EDITOR-16)

대사 파일은 위에서 아래로 읽으면 게임에서 나오는 순서가 되도록 적는다. 첫 칸이 줄의 종류를 말한다.

- `line`: 정해진 순간에 한 번 나오는 글(기상 독백 `@wake`, 호출 서술 `@call`, 인사 `@greet`, 기다릴 때 `@idle`, 미로 첫 문구 `@intro`, 미로 첫마디 `@gaze`, 심연 `@abyss`).
- `scene`: 대화 장면의 시작과 그 장면의 상황 글. `choice`: 바로 위 장면의 선택지. `reply`: 바로 위 선택지의 반응 한 줄.
- `ending`: 상담 결말. `talk`: 필드 대사.
- 반응은 한 줄에 하나씩 적는다. 파일마다 쓰지 않는 칸은 두지 않는다.
- 줄마다 `key` 칸에 글의 key를 적고, 글은 대사 문구 표의 그 항목에 둔다. 결말의 상황 글과 필드 뒤 대사, 장면의 뒤로가기 말은 key 뒤에 `.situation`, `.after`, `.back`을 붙인 항목이다.

### 씬 대사를 대사 파일에서 읽기 (EDITOR-17)

기상 독백은 씬에 대사 파일이 연결돼 있으면 그 파일의 `@wake` 줄을 쓴다. 호출 단말은 FIELD-09로 지워져 `@call` 줄은 지금 쓰는 곳이 없다. FacilityCall은 `Facility_Call.csv`에서 읽는다. 홀로그램의 관리자 이름 같은 화면 글은 씬에 둔다.

### 에디터 도구 없음 (EDITOR-15)

Unity 에디터 메뉴에 `EyeMaze` 항목이 없다. 대사 편집기, 기획 데이터 검사, 새 대화 CSV 만들기, 플래그 관리자, 번역 도구, 씬 만들기 도구를 두지 않는다.

- 대사 파일, `Flags.csv`는 텍스트 편집기나 스프레드시트로 직접 고친다. 글은 문구 표를 내려받아 고치고 올려넣는다(LOC-13).
- 파일을 저장해도 에디터가 따로 검사하지 않는다. 잘못된 줄은 게임을 실행할 때 Console에 나온다.

---

## 자세히

<details>
<summary>개발자용: 고칠 때 볼 것 (주의, 하지 않는 것, 구성, 코드 단서, 메모)</summary>

### 주의

- `EDITOR-10` `truth`는 게임이 직접 부르는 결말이라 회차 파일에 꼭 둔다.
- `EDITOR-10` 조건 수치에 쓰는 계산 플래그는 `dilation_0_5`, `dilation_le_0_2` 같은 ID로 `Flags.csv`에 둔다.
- `EDITOR-10` `ending`이 없는 선택지에 `ending_need`를 쓰지 않는다. 판정은 그 선택지의 수치와 `set`을 반영한 뒤 한다.
- `EDITOR-11` 빈 `reply` 줄을 두지 않는다.
- `EDITOR-16` `reply`는 바로 위 `choice`에, `choice`는 바로 위 `scene`에 붙는다. 사이에 다른 종류의 줄이 끼면 끊긴다.
- `EDITOR-16` 옛 형식(`dialogue` 줄, `response` 칸, `ending` 줄의 `@` 문구)은 읽지 않고 오류로 알린다.
- `EDITOR-16` `key`는 파일 안에서 겹치지 않게 짓고 바꾸지 않는다. `back` 칸에는 `-`, `none`만 쓴다.
- `EDITOR-17` 대사 파일이 연결된 컴포넌트는 인스펙터의 독백 줄과 호출 서술을 쓰지 않는다. FacilityCall 씬에서는 둘 다 비워 두었다.
- `EDITOR-11` 결과 줄을 넘기는 동안 선택지 버튼을 숨기고 들여다보기와 숫자 선택을 받지 않는다. 수치 안내 문구는 마지막 줄 뒤에 붙인다.

### 하지 않는 것

- Unity 에디터 메뉴나 편집 창으로 대사 파일을 고치지 않는다(EDITOR-15).
- 날짜에 따른 회차 전환은 하지 않는다. Day2 이후 파일도 같은 형식으로 둔다.

### 구성

- 씬의 `ClientCase._dialogueCsv`가 회차 CSV를 가리키고, 그 손님의 `Client._talkCsv`가 같은 파일을, `_dialogueActorId`로 자기 Talk 행을 고른다.
- `OpeningMonologue._dialogueCsv`가 같은 씬의 대사 파일을 가리키면 `@wake` 줄을 쓴다.

### 코드 단서

기능을 고칠 때 먼저 볼 곳이다.

| 기능 | 찾을 곳 |
|---|---|
| EDITOR-08 | `ClientCase.DialogueCsv`, `Client.Talk` |
| EDITOR-10 | `AbyssEnding.TouchCore`, `EndingScript` |
| EDITOR-11 | `DialogueRunner.NextResponseLine` |
| EDITOR-15 | 없음 |
| EDITOR-16 | `DialogueScript.Parse`, `DialogueScript.ReadScene`, `DialogueScript.AddReply`, `EndingScript.Parse` |
| EDITOR-17 | `OpeningMonologue.UseDialogueLines` |

### 메모

- 대사 편집기 창, 텍스트 뷰, 노드 트리, 트리 편집, 저장과 오류, 실행 취소, 화면 조절, 선택지 수치, 기억 파편 추가, 모르는 칸 보존(EDITOR-01~07, 09, 12, 13)은 EDITOR-15에서 도구와 함께 지웠다. 지운 번호는 다시 쓰지 않는다.

</details>

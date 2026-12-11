# [완료] 파편·플래그 글(Flags)과 UI 문구(UI)를 대사 편집기 Markdown으로 연동

대상: EDITOR-25 · 영역: [대사 파일](../specs/dialogue-editor.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

### 파편·플래그 글과 UI 문구를 대사 편집기에서 보고 반영하기 (EDITOR-25)

게임의 파편 조사 글·파편별 마음의 목소리·결론 구슬 설명(`Flags.csv`)과 공용 UI·홀로그램·안내 문구(`Loc/UI.csv`)도 별도 Markdown 원본(`Flags.md`, `UI.md`)으로 두고 Unity 대사 편집기에서 보고 수정해 게임 CSV에 반영한다.

- `Assets/Data/DialogueSource/Flags.md`는 `## flag ID` 형식으로 파편·결론·플래그 항목을 담고, 설정 블록에 `description`, `source`, `condition`, `title`, `voice`, `memo`를, 본문 문단에 조사·설명 글(`text`)을 적는다. "게임에 반영"을 누르면 `Assets/Data/Flags.csv`에 반영한다.
- `Assets/Data/DialogueSource/UI.md`는 `## ui 키` 형식으로 공용 UI·안내·홀로그램 문구를 담고, 설정 블록에 `context`, `maxlen`, `en`, `ja`, `note`, `en_ok`, `ja_ok`, `ko_synced`를, 본문 문단에 한국어 원문(`ko`)을 적는다. 같은 키가 여러 줄이면 문단 여러 개로 적는다. "게임에 반영"을 누르면 `Assets/Data/Loc/UI.csv`에 반영한다.
- 대사 편집기의 왼쪽 문서 목록에서 `Flags`와 `UI`를 다른 대사 문서와 함께 열어 노드와 속성 칸으로 보고 편집·저장·반영할 수 있다.

## 확인 방법

- `EyeMaze → 대사 편집기`에서 `Flags`와 `UI` 문서를 열면 파편 글·마음의 목소리·결론 설명과 UI·홀로그램 문구가 노드로 보이고, 속성 칸과 더블클릭으로 고칠 수 있다.
- `Flags.md`에서 파편 글이나 마음의 목소리를 고치고 "게임에 반영"을 누르면 `Assets/Data/Flags.csv`가 갱신된다.
- `UI.md`에서 UI 문구나 상담 기록 글을 고치고 "게임에 반영"을 누르면 `Assets/Data/Loc/UI.csv`가 갱신된다.

## 범위 밖

- Script Writer 시나리오 가져오기/적용(`EDITOR-21`, `EDITOR-22`)에서 `Flags.md`·`UI.md`를 변환하는 기능은 이번 작업에서 다루지 않는다.
- `Scene.csv`·`Glossary.csv`는 이번 작업 대상에 포함하지 않는다.

## 어떻게 만드나

- `DialogueSourceDocument`에 `SECTION_FLAG = "flag"`, `SECTION_UI = "ui"` 및 해당 설정 키(`description`, `source`, `condition`, `title`, `voice`, `context`, `maxlen`, `en`, `ja`, `note`, `en_ok`, `ja_ok`, `ko_synced`)를 추가한다.
- `DialogueSourceCsv.ToRows`와 `ColumnsOf`가 문서 종류(`Flags` / `UI` / 일반 대사)에 맞게 헤더(`section` 제외 여부, `id`→`key`, `text`→`ko`)를 출력하도록 확장한다.
- `DialogueSourcePublisher.CsvPathOf`가 `Flags.md`는 `Assets/Data/Flags.csv`, `UI.md`는 `Assets/Data/Loc/UI.csv`를 반환하도록 하고, `Validate`·`Publish`에서 각 CSV 규칙 검사 및 `Flags.ReloadDefinitions()` / `Strings.Reload()`를 호출한다.
- `DialogueSourceEdits`, `DialogueEntryInspector`, `DialogueGraphView`에서 `flag`와 `ui` 항목의 노드 표시, 색상, 라벨, 추가 메뉴를 지원한다.
- 현재 `Assets/Data/Flags.csv`와 `Assets/Data/Loc/UI.csv` 내용 그대로 `Assets/Data/DialogueSource/Flags.md`와 `UI.md`를 생성한다.

## 할 일

- [x] `DialogueSourceDocument`, `DialogueSourceCsv`, `DialogueSourcePublisher`에 `flag`/`ui` 문서 및 CSV 경로·검증·반영 추가
- [x] `DialogueSourceEdits`, `DialogueEntryInspector`, `DialogueGraphView`에 `flag`/`ui` 표시·편집 지원 추가
- [x] `Assets/Data/DialogueSource/Flags.md`, `Assets/Data/DialogueSource/UI.md` 생성 및 원본 CSV 정합성 검증
- [x] 영역 스펙(`dialogue-editor.md`) 업데이트 및 스펙 검사 통과 확인

## 결과

- **ID별 충족 코드 (`EDITOR-25`)**:
  - `Assets/Scripts/Editor/DialogueSource/DialogueSourceDocument.cs`: `SECTION_FLAG`, `SECTION_UI`, 관련 설정 키, `IsFlagDocument`/`IsUiDocument` 추가
  - `Assets/Scripts/Editor/DialogueSource/DialogueSourceCsv.cs`: `Flags.csv`/`Loc/UI.csv` 열 구조에 맞는 `ToFlagRows`, `ToUiRows`, `ColumnsOf` 분기 추가
  - `Assets/Scripts/Editor/DialogueSource/DialogueSourcePublisher.cs`: `CsvPathOf` 경로 분기(`Flags.csv`, `Loc/UI.csv`), `ValidateFlags`/`ValidateUi` 검사, 반영 후 `Flags.ReloadDefinitions()`/`Strings.Reload()` 호출 추가
  - `Assets/Scripts/Editor/DialogueSource/DialogueSourceEdits.cs`, `DialogueEntryInspector.cs`, `DialogueGraphView.cs`: `flag`/`ui` 노드 색상·태그·라벨·우클릭 추가 메뉴 지원
  - `Assets/Data/DialogueSource/Flags.md` (16개 항목), `Assets/Data/DialogueSource/UI.md` (93개 키 항목) 생성
- **확인한 것**:
  - `Tools/check-specs.ps1` 스펙 규칙 검사 통과 (신규 코드 단서 포함)
  - `Flags.csv` → `Flags.md`, `Loc/UI.csv` → `UI.md` 전체 항목 누락 없이 변환 확인
- **확인하지 못한 것**:
  - Unity 에디터에서의 실제 컴파일 및 `EyeMaze → 대사 편집기`에서 `Flags`·`UI` 문서 열기·수정·"게임에 반영" 동작 검증 (에디터에서 확인 필요)

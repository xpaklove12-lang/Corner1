# [완료] 장면 상황글 여러 줄 작성 및 한 줄씩 넘기기

대상: EDITOR-26 · 영역: [대사 파일](../specs/dialogue-editor.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

### 여러 줄 상황글 (EDITOR-26)

장면(`scene`)의 상황글도 `line`·`ending`·`reply`처럼 여러 줄(문단)로 적을 수 있고, 게임에서는 Space/클릭으로 한 줄씩 넘기며 보여 준 뒤 마지막 줄에서 선택지를 띄운다.

- Markdown(`## scene ID`)에서 빈 줄로 문단을 여러 개 적으면 CSV에는 같은 `scene` ID의 연속 줄로 나간다. `back`, `trigger`, `speaker`, `memo` 같은 장면 설정은 첫 줄에만 붙는다.
- 대사 편집기에서 `scene` 노드의 속성 칸과 노드 본문 더블클릭(Shift+Enter)으로 상황글 줄을 추가·수정·순서 변경·삭제할 수 있다.
- 인게임(책상 상담 `DialogueRunner`와 미로 내담자 대화 `ClientTalk`)에서 상황글이 여러 줄이면 앞 줄들을 한 줄씩 넘긴 뒤 마지막 줄과 함께 선택지를 보여 준다.

## 확인 방법

- `EyeMaze → 대사 편집기`에서 `scene` 노드의 상황글을 Shift+Enter 또는 속성 칸 `+ 줄 추가`로 2줄 이상 작성하고 저장·"게임에 반영"하면 오류 없이 CSV에 연속 `scene` 줄로 반영된다.
- 상황글이 2줄 이상인 장면을 인게임(책상 상담 및 미로 내담자 대화)에서 실행하면 첫 줄부터 Space/클릭으로 한 줄씩 넘어가고, 마지막 줄에서 선택지가 표시된다.
- 기존 1줄짜리 상황글 장면은 이전과 완전히 동일하게 동작한다.

## 범위 밖

- 선택지(`choice`) 자체의 여러 줄 분할은 다루지 않는다.
- Script Writer 시나리오 변환(`EDITOR-21`, `EDITOR-22`)의 다중 상황글 규칙은 이번 작업에 포함하지 않는다.

## 어떻게 만드나

- `DialogueScript.Node`에 `SituationLines` (`List<string>`)를 추가하고, `DialogueScript.Parse`에서 바로 위 장면과 같은 `id`의 `scene` 줄이 선택지 나오기 전에 이어지면 그 장면의 `SituationLines`에 추가한다(`Situation`은 마지막 줄로 유지해 기존 단일 참조와 호환).
- `DialogueRunner`: 장면 진입(`ShowSituationInDialogue` / `NextResponseLine`) 시 상황글이 2줄 이상이면 앞 줄들을 `_response` 줄 넘기기로 먼저 보여 준 뒤 마지막 줄(`node.Situation`)과 함께 선택지를 노출한다.
- `ClientTalk`: `ShowNode`에서 `node.SituationLines`가 2줄 이상이면 앞 줄들을 먼저 한 줄씩 보여 주는 단계를 거친 뒤 마지막 줄에서 `Ask`로 선택지를 띄운다.
- 대사 편집기: `DialogueSourceDocument.IsMultiRow`에 `SECTION_SCENE`을 추가하고, `DialogueEntryInspector`·`DialogueGraphView`·`DialogueSourceCsv.FromCsv`·`DialogueMarkdown`에서 `scene`이 여러 문단을 갖도록 맞춘다.

## 할 일

- [x] `DialogueScript`에서 연속된 같은 ID의 `scene` 줄 파싱 및 `SituationLines` 추가
- [x] `DialogueRunner`와 `ClientTalk`에서 다중 상황글 한 줄씩 넘기기 구현
- [x] 대사 편집기(`DialogueSourceDocument`, `DialogueSourceCsv`, `DialogueEntryInspector`, `DialogueGraphView`) 다중 상황글 지원
- [x] 영역 스펙(`dialogue-editor.md`)과 `Assets/Data/README.md` 업데이트 및 스펙 검사 통과 확인

## 결과

- **ID별 충족 코드 (`EDITOR-26`)**:
  - `Assets/Scripts/Runtime/Dialogue/DialogueScript.cs`: `Node.SituationLines` 및 `AddSceneLine` 추가(연속된 같은 ID의 `scene` 줄 누적, `Situation`은 마지막 줄 유지)
  - `Assets/Scripts/Runtime/Encounter/DialogueRunner.cs`: `ShowSituationInDialogue`에서 다중 상황글 앞 줄을 `_response` 줄 넘기기로 순차 표시 후 마지막 줄과 선택지 노출
  - `Assets/Scripts/Runtime/EyePeek/ClientTalk.cs`: `Phase.Situation` 추가, `Enter`/`NextLine`에서 앞 줄들을 한 줄씩 넘긴 뒤 마지막 줄에서 선택지 표시
  - `Assets/Scripts/Editor/DialogueSource/DialogueSourceDocument.cs`, `DialogueEntryInspector.cs`, `DialogueGraphView.cs`: `SECTION_SCENE` 다중 문단(`IsMultiRow`) 허용, 속성 칸 `+ 줄 추가`·노드 본문 다중 줄 표시 및 Shift+Enter 줄 분할 지원
- **확인한 것**:
  - `Tools/check-specs.ps1` 스펙 규칙 검사 통과 (신규 코드 단서 포함)
- **확인하지 못한 것**:
  - Unity 에디터에서의 실제 컴파일, 대사 편집기 `scene` 다중 줄 편집·반영 및 Play 모드 검증 (에디터에서 확인 필요)

# [완료] 미로 조합·동요 문구를 대사 Markdown과 CSV로 연동

대상: EDITOR-23 · 영역: [대사 파일](../specs/dialogue-editor.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

### 미로 조합·동요 문구를 대사 파일에서 읽기 (EDITOR-23)

미로 씬 인스펙터에 직접 적어 두던 조합 단계 문구(의문, 결론, 대화 중 심정)와 실패 선택지 동요 문구를 대사 Markdown 원본과 CSV에서 관리하고, 게임이 그 대사 파일에서 읽는다.

- `fusion` 항목(`## fusion 결과플래그ID`): `question`(합치는 동안 띄우는 의문)과 `conclusion`(결론 문장)을 설정 블록에 적고, 본문 문단으로 대화 중 눈 둘레 심정 문구를 한 줄씩 적는다. 심정 문구가 없는 단계는 본문을 비워 둔다.
- `line @panic` 항목(`## line @panic`): 실패 선택지를 골랐을 때 눈 둘레에 떠오르는 동요 문구를 문단마다 한 줄씩 적는다.
- 대사 편집기에서 `fusion`과 `@panic` 항목을 노드와 속성 칸으로 보고 추가·수정·삭제할 수 있으며, "게임에 반영"으로 검사 뒤 CSV에 반영한다.
- 대사 파일이 연결된 씬은 CSV의 문구를 우선 사용하고, 대사 파일이 없거나 해당 항목이 비어 있으면 기존 인스펙터 값을 쓴다.
- `EyeMazeTest` 씬의 기존 조합 의문·결론·심정과 동요 문구를 `Facility_Maze.md`와 `Facility_Maze.csv`로 옮기고 대사 파일을 연결한다.

## 확인 방법

- `EyeMaze → 대사 편집기`에서 `Facility_Maze`를 열면 조합 단계(`fac_key_elsewhere`, `fac_key_lost_people`, `fac_key_self_wound`)와 `@panic` 동요 문구 노드가 보이고, 의문·결론·심정·동요 문구를 수정하고 저장·"게임에 반영"할 수 있다.
- `Facility_Maze.md`에서 조합 의문, 결론, 대화 중 심정, 동요 문구를 고치고 "게임에 반영"한 뒤 `EyeMazeTest` 씬을 Play하면 변경한 문구가 화면에 나온다.
- 대사 파일이 연결되지 않았거나 해당 `fusion`/`@panic` 항목이 없는 씬에서는 기존 인스펙터 문구로 오류 없이 동작한다.

## 범위 밖

- Script Writer 시나리오 가져오기/적용(`EDITOR-21`, `EDITOR-22`)의 `fusion`·`@panic` 변환 규칙 추가는 이번 작업에서 다루지 않는다.
- `Flags.csv`(파편 힌트·파편별 마음의 목소리)와 `Loc/UI.csv`(공용 UI 문구)는 기존 위치를 유지한다.

## 어떻게 만드나

- `Csv`에 `SECTION_FUSION = "fusion"`을 추가하고, `EndingScript`에 `Panic = "@panic"` 문구 ID와 `FusionDef`(`Question`, `Conclusion`, `Thoughts`) 파싱·검증을 추가한다.
- `FragmentFusion`과 `EyePanic`에 `_dialogueCsv`를 추가해 CSV가 연결되고 해당 항목이 있으면 CSV 문구를 쓰고, 없으면 기존 인스펙터 값을 fallback으로 사용한다.
- `DialogueSourceDocument`, `DialogueSourceEdits`, `DialogueEntryInspector`, `DialogueGraphView`에 `fusion` 섹션(`question`, `conclusion` 설정 + 본문 심정 줄)과 `@panic` 문구 ID를 추가한다.
- `Facility_Maze.md`와 `Facility_Maze.csv`에 `EyeMazeTest`의 조합 3단계(`fac_key_elsewhere`, `fac_key_lost_people`, `fac_key_self_wound`)와 `@panic` 동요 문구를 옮기고, `EyeMazeTest.unity`의 `FragmentFusion`·`EyePanic`에 `Facility_Maze.csv`를 연결한다.

## 할 일

- [x] 런타임 파서(`Csv`, `EndingScript`)에 `fusion`과 `@panic` 파싱·검증 추가
- [x] `FragmentFusion`, `EyePanic`에서 대사 CSV 우선 읽기 및 fallback 구현
- [x] 대사 편집기(`DialogueSourceDocument`, `DialogueSourceEdits`, `DialogueEntryInspector`, `DialogueGraphView`)에 `fusion`·`@panic` 지원 추가
- [x] `Facility_Maze.md`, `Facility_Maze.csv`에 조합·동요 문구 반영 및 `EyeMazeTest.unity` 연결
- [x] 영역 스펙(`dialogue-editor.md`) 반영, `Assets/Data/README.md` 업데이트, 스펙 검사 통과 확인

## 결과

- **ID별 충족 코드 (`EDITOR-23`)**:
  - `Assets/Scripts/Runtime/Core/Csv.cs`: `SECTION_FUSION` 추가
  - `Assets/Scripts/Runtime/Case/EndingScript.cs`: `Panic = "@panic"`, `FusionDef`, `Fusion(string id)`, `fusion`·`@panic` 파싱 및 검증 추가
  - `Assets/Scripts/Runtime/EyePeek/FragmentFusion.cs`: `_dialogueCsv` 추가, `FusionDataOf`/`QuestionOf`/`ConclusionOf`/`TalkThoughtsOf`에서 CSV 우선 읽기(미연결·미정의 시 인스펙터 fallback)
  - `Assets/Scripts/Runtime/EyePeek/EyePanic.cs`: `_dialogueCsv` 추가, `LoadWords`에서 `@panic` 줄 우선 읽기(미연결·미정의 시 인스펙터 fallback)
  - `Assets/Scripts/Editor/DialogueSource/DialogueSourceDocument.cs`, `DialogueSourceEdits.cs`, `DialogueEntryInspector.cs`, `DialogueGraphView.cs`: `fusion` 섹션(`question`, `conclusion`, 심정 줄)과 `@panic` 문구 ID 편집·표시 지원
  - `Assets/Data/DialogueSource/Facility_Maze.md`, `Assets/Data/Dialogue/Facility_Maze.csv`, `Assets/Scenes/CoreLoop/EyeMazeTest.unity`: `EyeMazeTest`의 조합 3단계와 동요 문구 이관 및 `_dialogueCsv` 연결
- **확인한 것**:
  - `Tools/check-specs.ps1` 스펙 규칙 검사 통과 (코드 단서 이름 존재 확인 포함)
  - `Facility_Maze.md` ↔ `Facility_Maze.csv` 열 순서·쉼표·따옴표 정합성 검증
- **확인하지 못한 것**:
  - Unity 에디터 실행 환경에서의 실제 컴파일, `EyeMaze → 대사 편집기` UI 확인 및 `EyeMazeTest` Play 모드 검증 (에디터에서 확인 필요)

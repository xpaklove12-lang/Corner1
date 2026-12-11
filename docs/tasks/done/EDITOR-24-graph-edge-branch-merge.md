# [완료] 대사 편집기 화살표 분기·합류 및 자유 연결/해제

대상: EDITOR-24, OPEN-11 · 영역: [대사 파일](../specs/dialogue-editor.md), [시작 독백](../specs/opening.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

### 화살표 자유 연결·떼기와 오프닝 분기 편집 (EDITOR-24)

대사 편집기에서 선택지와 대사창 사이의 화살표를 자유롭게 떼고 붙이며, 오프닝 독백에서도 선택지별 분기 대사창과 메인 독백 재합류를 편집한다.

- 포트에서 끌어 다른 유효한 노드에 놓으면 이동 대상이 연결되거나 바뀌고, 빈 곳에 놓으면 기존 연결이 끊어진다.
- 이미 그려진 화살표의 선이나 끝점에 마우스를 올리면 강조되고, 직접 잡아 다른 노드로 옮기거나 빈 곳에 놓아 뗄 수 있다.
- 오프닝 장소 선택지 노드와 오프닝 독백 노드에도 연결점을 두어 선택지 → 분기 대사창 → 메인 독백으로 화살표를 잇거나 뗄 수 있다.
- 빈 곳 우클릭 메뉴에서 오프닝 분기 대사창을 새로 추가할 수 있다.

### 기상 독백 선택지 분기와 메인 독백 합류 (OPEN-11)

기상 독백의 선택지마다 서로 다른 분기 대사창으로 이어지고, 분기 대사가 끝난 뒤 화살표로 연결한 메인 독백에 다시 합류해 이어서 재생한다.

- 선택지에 이어지는 분기 대사가 지정되어 있으면 그 대사들을 먼저 보여 준다.
- 선택지에 분기 대사가 없으면 기존처럼 바로 다음 메인 독백으로 이어지며, 고른 장소의 `[choice]` 치환도 그대로 동작한다.
- 분기 대사 끝에 메인 독백(또는 다른 분기)이 연결되어 있으면 그 자리로 합류해 계속 재생하고, 연결이 없으면 그 분기 대사를 끝으로 기상 독백을 마친다.

## 확인 방법

- 대사 편집기에서 오프닝 분기 대사창을 추가하고 장소 선택지의 화살표를 분기 대사창에, 분기 대사창의 화살표를 메인 독백 후반부에 연결한다.
- 포트나 기존 화살표를 끌어 빈 곳에 놓으면 연결이 끊어지고, 다른 노드에 놓으면 대상이 바뀌며, Ctrl+Z로 되돌려진다.
- 일반 상담 선택지·반응 화살표에서도 포트 드래그 끊기와 화살표 직접 옮기기·떼기가 동일하게 동작한다.
- 저장 후 "게임에 반영"이 오류 없이 통과하고, Play에서 각 선택지별 분기 대사 출력과 메인 독백 합류/종료가 화살표대로 동작한다.

## 범위 밖

- Obsidian 시나리오 양방향 동기화(ScenarioSync)의 오프닝 분기 문법 추가는 이번 범위에서 다루지 않는다.
- 기존 `Facility_Call` 등 실제 스토리 대사 내용 자체는 변경하지 않는다.

## 어떻게 만드나

- `@wake` 하위 구간/분기 ID 규칙(`@wake.<이름>`)을 `DialogueSourceDocument`, `DialogueSourceEdits`, `DialogueSourcePublisher`, `EndingScript`에 공통 적용했다.
- `wake_choice`에 개별 `goto`를 연결할 때 묶여 있던 항목을 분리(`IsolateWakeChoice`)하고, 중복 `@wake` 노드에 화살표를 놓으면 고유 ID(`@wake.part_N`)를 자동 부여한다.
- `DialogueGraphView`에 `EditableEdge` 수집과 베지어 곡선 히트 판정(`HitEdge`)을 추가해 호버 강조, 화살표 직접 드래그 옮기기·떼기, 포트 빈 곳 드롭 끊기를 구현했다.
- `OpeningChoices`를 블록(`WakeBlock`) 기반 흐름으로 확장하고, `OpeningMonologue`가 이를 따라 분기 대사 재생과 메인 독백 합류를 수행하도록 했다.

## 할 일

- [x] 에디터 데이터 모델·편집·검증·인스펙터 확장 (`DialogueSourceDocument`, `DialogueSourceEdits`, `DialogueSourcePublisher`, `DialogueEntryInspector`)
- [x] 대사 편집기 그래프 화살표 자유 연결·떼기 및 오프닝 분기 UI 구현 (`DialogueGraphView`, `DialogueEditorWindow`)
- [x] 런타임 오프닝 분기·합류 실행 구현 (`EndingScript`, `OpeningChoices`, `OpeningMonologue`)
- [x] 영역 스펙 반영 및 `Tools/check-specs.ps1` 확인

## 결과

- **EDITOR-24 충족 코드**:
  - `Assets/Scripts/Editor/DialogueSource/DialogueSourceDocument.cs`: `IsWakeId`, `IsWakeBranchId`
  - `Assets/Scripts/Editor/DialogueSource/DialogueSourceEdits.cs`: `AddWakeBranch`, `LinkWakeChoice`, `LinkLine`, `EnsureUniqueWakeId`, `IsolateWakeChoice`, `ReferencesTo`/`Rename` 확장
  - `Assets/Scripts/Editor/DialogueSource/DialogueSourcePublisher.cs`: `CheckOpening` 분기·합류 대상 및 순환 검사 보강
  - `Assets/Scripts/Editor/DialogueSource/DialogueEntryInspector.cs`: 오프닝 `goto` 드롭다운, 들어오는 연결 표시, 도움말 갱신
  - `Assets/Scripts/Editor/DialogueSource/DialogueGraphView.cs`: `EditableEdge`, `CollectEdges`, `HitEdge`, 호버 강조, 포트/화살표 드래그로 연결·옮기기·떼기, 오프닝 분기 노드 추가 메뉴
  - `Assets/Scripts/Editor/DialogueSource/DialogueEditorWindow.cs`: `wantsMouseMove = true`
- **OPEN-11 충족 코드**:
  - `Assets/Scripts/Runtime/Case/EndingScript.cs`: `IsWakeId`, `IsTextId` 확장
  - `Assets/Scripts/Runtime/Flow/OpeningChoices.cs`: `WakeBlock` 기반 파싱·선택지 분기·메인 독백 합류·종료 제어
  - `Assets/Scripts/Runtime/Flow/OpeningMonologue.cs`: `UseBlockFlow` 기반 재생·진행 및 `FinishMonologue` 분리
- **확인한 것**:
  - `Tools/check-specs.ps1` 스펙·작업 문서·코드 내 ID 금지 규칙 통과 확인
- **확인하지 못한 것**:
  - Unity 에디터 내 실제 GUI 마우스 드래그 조작 및 Play 모드 시연(사용자가 Unity 에디터에서 직접 확인 필요)

# 대화 재생과 Text 편집기

접두어 `EDITOR` · 다음 번호 `EDITOR-32`

현재 타이틀, 인트로, 수사실의 문구는 [현지화](localization.md)에서 다룬다. 아래 상담용 대화 재생기는 현재 빌드 씬에 대화 문서가 연결돼 있지 않다.

## 흐름

```mermaid
flowchart TD
    G[Text 편집기 EDITOR-29] -->|전체 저장| A[기능별 번역 표]
    A --> B[LocalizedString 참조]
    B --> C[대화 재생 EDITOR-08]
    C --> D[상황글 EDITOR-26]
    D --> E[선택과 반응 EDITOR-11]
    E --> F[결말 EDITOR-10]
```

## 기능

### 화면 글 목록 (EDITOR-28)

표 전체에서 일차와 용도별로 글을 묶는다. 묶음을 접은 상태는 로컬에 저장한다. 검색할 때는 접은 묶음도 열어 제목, 키, 번역과 메모에 검색어가 모두 들어 있는 글을 표시한다. 항목 추가와 삭제는 Unity Localization Tables에서 관리한다.

### Text 편집기와 분기 도표 (EDITOR-29)

상단 `Text 편집기 > 편집기 열기`에서 사건 인계, 동료 연락, 출동 분기를 일차별로 본다. 카드 선택 시 오른쪽에 처리 메서드와 언어별 문구가 보인다. 메서드 버튼으로 코드를 열 수 있다. 도표의 연결은 게임 코드의 분기를 설명하며, 카드를 옮기면 보기 위치만 바뀐다.

- 휠은 확대와 축소, 빈 곳 드래그는 이동, 카드 두 번 클릭은 해당 위치 집중이다. 목록으로 전환해 문구를 검색할 수 있다.
- UI 문구는 씬과 UI 프리팹별로 찾고, 표 전체에서는 사건 데이터와 UI를 모두 찾는다. 새로고침으로 저장된 참조를 다시 읽는다.
- EN, JA를 선택하면 카드에서 한국어와 번역을 비교한다. 오른쪽에서 세 언어를 함께 편집하며 미번역 칸은 비워서 표시한다.
- 수정 내역에서 여러 항목의 초안을 확인한다. 각 언어별로 되돌릴 수 있다. 전체 저장(Ctrl+S)은 초안 전체를 검사하고 각 항목이 속한 언어 표을 갱신한다. 외부 변경과 서식 인자 오류가 있으면 저장 전에 해당 항목을 표시한다.

### 사건 시간과 대사 미리보기 (EDITOR-30)

`Text 편집기 > 사건 시간`과 도표의 시간 노드에서 연·월·일과 24시간제 시·분을 입력한다. 사건 시작일을 옮기면 각 노드의 날짜도 같은 일수만큼 이동한다.

- 사건을 선택하면 단계마다 언어별 날짜와 시각을 비교한다. 자정을 넘기면 다음 날짜를 입력한다. 같은 일시는 허용하고 앞 단계보다 이른 일시는 저장 전에 알려 준다.
- 사건 인계, 동료 연락, 출동 분기의 대사와 기록에서 “날짜 추가”와 “시각 추가”로 `[date]`와 `[time]`을 넣는다. 대사 카드와 입력란 아래에서 실제 표시를 확인한다.
- 대사 도표는 각 카드의 진행 일시로 미리 본다. 표 전체와 수정 내역에서는 미리보기 단계를 직접 고른다. 공용 문구는 선택한 사건을 기준으로 표시한다.
- 도표 상단에서 기본 시간 노드로 이동한다. 사건 인계, 동료 연락, 출동 분기에서 대사 카드를 선택하고 ‘+ 시간 노드 추가’를 누르면 해당 사건의 그 지점에 청록색 노드 하나를 연결한다. 추가한 노드는 ‘사건 시간’ 목록에서도 열 수 있다.
- 시간 노드에서 변경 전후 일시를 보고 오른쪽에서 수정하거나 되돌린다. 추가한 노드는 대사를 남겨 두고 삭제할 수 있다. 전체 저장(Ctrl+S)은 갈래의 이전 일시와 다음 기본 단계 사이인지, 사건 일시와 문구에 외부 변경이나 서식 오류가 있는지 확인한다.

### 눈 퍼즐 편집 창 (EDITOR-31)

`EyeMaze > 눈 퍼즐 편집기`에서 수사실의 눈 퍼즐을 그림으로 보며 만들고, 재생하지 않고 풀어 보고 검사한다.

- 사건과 판을 골라 눈의 칸을 누르면 벽, 발사점, 표적, 프리즘, 화살표, 색깔 렌즈가 놓인다. 렌즈와 표적의 색도 고르며, 렌즈와 프리즘은 한 판에 함께 놓을 수 없다. 고리 수, 칸 수(8, 12, 24), 빛이 벌어지는 폭, 꺾는 방향은 옆 칸에서 바꾼다. 빛은 게임과 같은 규칙으로 바로 다시 그려진다.
- 테스트 모드를 켜면 고리를 끌거나 휠로 돌려 풀어 보고, 그동안 편집은 막힌다. 끄면 시작 모양으로 돌아가 다시 편집한다. 테스트 모드에서 "여기를 시작으로"를 누르면 돌린 모양이 판의 시작이 되어, 풀린 모양부터 만들 수 있다.
- 최소 조작 수, 정답 수, 최소로 푸는 방법을 보여 준다. 풀 수 없는 판, 시작부터 풀린 판, 겹쳐 놓은 칸, 안내 글이 없는 판을 경고한다.
- "모든 판 검사"는 저장된 모든 사건의 판을 목록으로 보여 주고, 줄을 누르면 그 판을 연다. `EyeMaze > 빌드 점검`과 빌드도 게임에 나오는 판을 검사해, 풀 수 없는 판이 있으면 오류로 멈춘다.
- 저장을 누를 때만 그 판이 바뀐다. 새 판은 맨 뒤에 붙고, 게임에서 푸는 판 수와 사진, 안내 글은 사건 자료의 Inspector에서 맞춘다.

### 게임 연결 (EDITOR-08)

상담과 필드 대화 재생기는 연결된 자료에서 분기와 현재 언어 문구를 읽는다.

### 결말 조건 (EDITOR-10)

재생기는 선택지의 이동 대상과 결말 ID로 진행을 결정한다.

### 여러 줄 결과 (EDITOR-11)

선택지에 이어지는 여러 줄의 반응을 한 줄씩 넘긴다.

### 씬 대사를 대사 파일에서 읽기 (EDITOR-17)

기상 독백은 연결된 대화가 없으면 인스펙터의 LocalizedString 목록을 읽는다.

### 미로 조합·동요 문구를 대사 파일에서 읽기 (EDITOR-23)

조합과 동요 문구는 연결된 대화에 해당 내용이 없으면 인스펙터의 LocalizedString을 사용한다.

### 여러 줄 상황글 (EDITOR-26)

장면의 여러 줄을 순서대로 보여 주고 마지막 줄에서 선택지를 띄운다.

## 레거시

이전 대사 파일과 자체 편집기를 제거했다. 대사와 UI 원문 및 번역은 Unity Localization Tables의 기능별 번역 표에서 편집한다.

### 에디터 도구 없음 (EDITOR-15)

### 게임 순서대로 읽히는 대사 파일 (EDITOR-16)

### 기능별 번역 표의 대사 원본 (EDITOR-18)

### 대사 편집기 (EDITOR-19)

### 검사와 저장 (EDITOR-20)

### 시나리오 가져오기 (EDITOR-21)

### 시나리오에 적용 (EDITOR-22)

### 화살표 자유 연결·떼기와 오프닝 분기 편집 (EDITOR-24)

### 파편·플래그 글과 UI 문구를 대사 편집기에서 보고 반영하기 (EDITOR-25)

## 자세히

<details>
<summary>개발자용</summary>

### 주의

조건과 처리 메서드가 바뀌면 DialogueFlow의 순서와 연결도 함께 수정한다. 문구는 기능별 번역 표와 LocalizedString 참조를 다시 읽는다. UI 분류는 저장된 Unity 텍스트 직렬화 파일을 기준으로 한다.

눈 퍼즐 편집 창은 게임의 `IrisBeamStage`와 `IrisDial`로 판정한다. 새 장치를 더하면 창의 놓기 규칙(`IrisPuzzleDraft`)과 그림(`IrisPuzzleCanvas`)도 함께 고친다.

### 코드 단서

| 기능 | 찾을 곳 |
|---|---|
| EDITOR-28 | DialogueTextGroups.Of, DialogueFlowWindow.DrawList |
| EDITOR-29 | `DialogueFlowWindow`, `DialogueCanvas`, `DialogueFlow`, `DialogueChanges` |
| EDITOR-30 | `DialogueFlowWindow.DrawCueButton`, `DialogueCaseTimes.DrawTimeNode` |
| EDITOR-31 | `IrisPuzzleWindow`, `IrisPuzzleDraft`, `IrisPuzzleSolver`, `IrisPuzzleResult`, `BuildChecker.CheckPuzzles`, `IrisDial.Place` |
| EDITOR-08 | `ClientCase.DialogueCsv`, `Client.Talk` |
| EDITOR-10 | `AbyssEnding.StartEnding`, `EndingScript` |
| EDITOR-11 | `DialogueRunner.NextResponseLine` |
| EDITOR-17 | `OpeningMonologue.UseDialogueLines` |
| EDITOR-23 | `EndingScript.Parse`, `FragmentFusion.FusionDataOf`, `EyePanic.LoadWords` |
| EDITOR-26 | `DialogueScript.AddSceneLine`, `DialogueRunner.ShowSituationInDialogue`, `ClientTalk.Enter` |

</details>

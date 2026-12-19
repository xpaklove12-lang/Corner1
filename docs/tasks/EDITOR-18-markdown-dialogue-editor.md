# [개발중] Markdown 대사 원본과 대사 편집기

대상: EDITOR-18, EDITOR-19, EDITOR-20, EDITOR-15 · 영역: [대사 파일](../specs/dialogue-editor.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

대사 원본을 Markdown으로 옮기고, Obsidian과 Unity 대사 편집기에서 같은 문서를 고친다. 게임은 지금처럼 CSV를 읽고, "게임에 반영"을 눌렀을 때만 CSV가 바뀐다.

### Markdown 대사 원본 (EDITOR-18)

대사 원본은 `Assets/Data/DialogueSource/`의 Markdown이고, 이름은 대사 CSV와 같다. 이 폴더는 Obsidian 볼트로 열 수 있다.

- 제목이 줄의 종류와 ID다. `line`, `scene`, `talk`, `ending`, `wake_choice`는 `##`, `choice`는 `###`, `reply`는 `####`로 쓴다.
- 대사는 제목 아래 본문에 쓴다. `line`, `ending`, `talk`, `wake_choice`는 문단 하나가 한 줄이고, 설정은 첫 줄에만 붙는다. `scene`, `choice`, `reply`는 문단 하나만 쓴다.
- 조건, 감정, 화자, 다음 장면, 메모는 제목 바로 아래 `dialogue` 설정 블록에 `이름: 값`으로 쓴다. 쓰지 않은 값은 빈칸이다.
- 기록한 순서가 CSV 줄 순서다. 모르는 설정이나 문법 오류는 위치와 함께 알리고 반영을 막는다.
- 기존 세 대사 CSV를 Markdown으로 옮기고, 다시 CSV로 만들어도 모든 칸의 값과 순서가 같다.

### 대사 편집기 (EDITOR-19)

Unity 메뉴 `EyeMaze/대사 편집기`에서 Markdown 대사를 노드로 보고 고친다.

- 왼쪽은 문서 목록, 가운데는 노드 흐름, 오른쪽은 고른 노드의 대사, 설정, 이동 대상이다.
- 장면, 선택지, 반응, 결말, 독백, 장소 선택, 필드 대사를 추가, 수정, 삭제하고, 연결선을 끌어 이동 대상을 바꾼다.
- 장면(대사) → 선택지(주황) → 반응(대사) → 다음 장면 순서로 노드를 펼쳐 분기가 한눈에 보이게 한다. 오프닝 장소 선택지도 하나씩 노드로 뗀다. 노드 안의 줄은 표처럼 나눠 보인다.
- 오프닝 장소 선택과 `[choice]` 치환, 미로 계기 장면, 미로와 다음 씬 이동, 조건부 결말을 보여 준다.
- 장면 ID를 바꾸면 같은 문서의 이동 대상도 바뀐다. 다른 선택지가 가리키는 장면을 지울 때는 끊길 연결을 보여 주고 확인한다.
- 대사 줄을 끌어 같은 노드 안에서 순서를 바꾼다(2026-12-19 사용자 요청). 노드 밖에 놓거나 Esc를 누르면 그대로다. 대사가 두 줄 이상인 노드는 제목을 끌어 옮긴다. 여러 노드를 골랐을 때는 어디를 끌어도 함께 옮겨진다.
- 빈 곳을 끌어 여러 노드를 고르고 함께 옮긴다. 노드 모서리를 끌어 크기를 바꾼다.
- 노드 위치, 크기, 확대, 접기는 내 컴퓨터에만 저장하고 Markdown에는 쓰지 않는다.
- 저장은 Markdown만 쓴다. Obsidian에서 파일이 바뀌면, 편집기에 저장하지 않은 수정이 없을 때 다시 읽고, 있으면 다시 읽을지 내 수정을 둘지 묻는다.

### 게임에 반영 (EDITOR-20)

"게임에 반영"을 누르면 Markdown을 저장하고 검사한 뒤 대사 CSV를 만든다.

- 게임의 대화, 결말, 필드 대사 규칙과 오프닝 장소 선택 규칙으로 검사한다. 오류가 있으면 문서 위치와 노드를 알려 주고 CSV를 그대로 둔다.
- 마지막으로 반영한 뒤 CSV가 다른 곳에서 바뀌었으면, 덮어쓰기 전에 달라지는 줄을 보여 주고 확인을 받는다.
- 오프닝 독백 줄의 수나 순서가 바뀌면 줄 번호에 걸린 효과음을 확인하라고 알린다.
- CSV 파일의 내용만 바꾸므로 씬의 연결은 그대로다.

### 에디터 도구 없음 (EDITOR-15)

대사 편집기가 다시 생기므로 이 기능은 레거시로 옮긴다. 플래그, 번역, 씬 만들기 도구는 여전히 없다.

## 확인 방법

- 세 대사 CSV를 Markdown으로 옮긴 뒤 다시 CSV로 만들면 모든 줄과 칸이 같다(쉼표, 따옴표, 한글, 여러 반응 줄, 설정값 포함).
- 편집기에서 노드를 고쳐 저장하고, Obsidian에서 고친 뒤 편집기가 다시 읽는다.
- 없는 이동 대상, 겹치는 장면 ID, 장면 없는 선택지가 있으면 반영이 막히고 CSV가 그대로다.
- 반영을 누르기 전에는 CSV가 바뀌지 않는다.
- 오프닝 장소 선택, 첫 만남, 미로 추리, 상담 결말이 전처럼 진행된다.

## 범위 밖

- 런타임 대화 진행과 씬 연결은 바꾸지 않는다.
- CSV에서 고친 내용을 Markdown으로 자동으로 가져오지 않는다.
- 옛 편집기의 텍스트 뷰, 공용 문구·플래그 편집, 신뢰도·부담감 표시는 되살리지 않는다.
- 외부 대화 플러그인은 쓰지 않는다.

## 어떻게 만드나

- 에디터 전용 코드는 `Assets/Scripts/Editor/DialogueSource/`에 둔다.
  - `DialogueSourceDocument`: 순서 있는 제목 목록. 노드 화면과 CSV 생성이 같은 모델을 쓴다.
  - `DialogueMarkdown`: Markdown 읽기와 쓰기. `DialogueSourceCsv`: 모델과 CSV 행의 변환, CSV 쓰기, 칸 비교.
  - `DialogueSourceEdits`: 추가, 삭제, 순서, ID 변경과 참조 갱신, 연결 변경.
  - `DialogueSourcePublisher`: 런타임 파서(`DialogueScript`, `EndingScript`, `TalkScript`)로 검사하고, 오프닝 선택 규칙을 확인하고, CSV를 쓰고 캐시를 비운다.
  - `DialogueEditorWindow`, `DialogueGraphView`, `DialogueEntryInspector`, `DialogueCsvDiffWindow`: 창, 노드 화면, 속성 칸, 덮어쓰기 확인.
  - `DialogueEditorPrefs`: 노드 위치, 확대, 접기, 마지막으로 쓴 CSV 해시를 `UserSettings/DialogueEditor.json`에 둔다.
- 백업 편집기에서는 확대, 화면 이동, 연결선 그리기 방식만 가져온다. 옛 CSV 모델에 묶인 코드는 쓰지 않는다.
- 검사는 생성한 CSV 글로 임시 `TextAsset`을 만들어 런타임 파서에 넣고, 오류의 CSV 줄 번호를 Markdown 줄과 노드로 바꿔 보여 준다.
- 외부 수정 판단: 지금 CSV가 마지막으로 쓴 해시와 다르고, 새 CSV와 칸 값도 다르면 확인 창을 띄운다.

## 할 일

- [x] 모델, Markdown 읽기·쓰기, CSV 변환
- [x] 세 CSV를 Markdown으로 옮기고 왕복 검증
- [x] 검사와 반영
- [x] 노드 화면, 속성 칸, 창
- [x] Obsidian 수정 감지와 다시 읽기
- [x] 영역 스펙, 데이터 안내 갱신
- [x] 대사 줄을 끌어 순서 바꾸기
- [ ] 대사 줄 끌기 확인: 독백, 장면, 반응 노드에서 순서 바꾸기, Esc 취소, 되돌리기, 제목으로 노드 옮기기 (사용자)
- [ ] Unity에서 창 조작과 반영, 게임 흐름 확인 (사용자)

## 결과

사용자 확인 전이라 아직 `[개발중]`이다.

### ID별 코드

- EDITOR-18: `DialogueSourceDocument`, `DialogueMarkdown`, `DialogueSourceCsv`. 세 문서 `Assets/Data/DialogueSource/Facility_Call.md`, `Facility_End.md`, `Facility_Maze.md`.
- EDITOR-19: `DialogueEditorWindow`, `DialogueGraphView`, `DialogueEntryInspector`, `DialogueSourceEdits`, `DialogueEditorPrefs`.
- EDITOR-20: `DialogueSourcePublisher`, `DialogueCsvDiffWindow`.
- EDITOR-15: 스펙에서 레거시로 옮겼다.

### 확인한 것

Unity 밖에서 Unity에 든 C# 컴파일러로 임시 검증 프로그램을 만들어 확인했다. 검증 코드는 저장소에 넣지 않았다.

- 세 CSV → Markdown → CSV 왕복: 84, 78, 128줄 모두 게임 CSV 파서로 읽은 모든 칸 값과 순서, 머리글 순서가 같다. Markdown을 다시 쓰면 글자까지 같다.
- 쉼표, 큰따옴표, 공백 두 칸, 설정 순서, 머리말 앞 글이 보존된다.
- 생성한 세 CSV를 게임의 `DialogueScript`, `EndingScript` 파서에 넣으면 오류가 없다.
- 없는 goto 대상, 겹치는 장면 ID, 장면 밖 선택지는 게임 파서 오류로 잡힌다. 모르는 설정, 겹친 설정, 두 줄 문단, 제목 단계 오류, 선택지 밖 반응은 Markdown 줄 번호와 함께 잡힌다.
- 장면 ID 변경 시 goto 갱신, 이미 있는 ID 거부, 연결을 비운 뒤 장면 삭제, 장면 묶음과 선택지 이동, 새 장면·선택지·반응 저장 뒤 검사 통과.
- 에디터 스크립트 10개가 Unity 6000.3 엔진·에디터 DLL과 지금 `Assembly-CSharp.dll`에 대해 경고 없이 컴파일된다.
- 세 문서의 `.meta`는 열려 있던 Unity가 만들었다.

### 확인하지 못한 것

- 열린 Unity 에디터가 백그라운드에서 응답하지 않아 에디터 안에서 다시 컴파일하고 창을 띄워 보지 못했다.
- 노드 화면 조작(끌기, 범위 선택과 묶음 이동, 모서리 크기 조절, 확대, 연결, 우클릭 메뉴), 속성 칸 편집, 저장, Obsidian 수정 뒤 다시 읽기, 반영과 덮어쓰기 확인 창, 오프닝 효과음 경고.
- 반영 뒤 오프닝 장소 선택, 첫 만남, 미로 추리, 상담 결말 Play 확인.
- 처음 반영하면 CSV 글이 정리된다(불필요한 따옴표, `Facility_End.csv` 끝의 빈 줄 3개, 모자란 칸). 칸 값은 같으므로 확인 창 없이 바로 쓰인다.

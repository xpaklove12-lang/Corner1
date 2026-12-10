# [개발중] 눈 실험의 대화를 원래 대화 화면으로 보이기

대상: PEEK-12 · 영역: [눈 들여다보기 실험](../specs/eye-peek.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

사용자 요청: "조각 얻고 대화하고 선택지 고를때의 시스템이 원래 FacilityEyeMaze에 있던 방식과는 달라보이는데 설마 대화 시스템을 또 만들어버린건지 확인해봐." 확인해 보니 EyeMazeTest가 대화 칸과 선택지를 따로 만들어 쓰고 있었다. 사용자가 원래 대화 화면을 디렉터 없이도 쓰게 고쳐 하나로 합치기로 했고, 그중 화면 쪽만 합치기로 골랐다.

### 원래 대화 화면으로 보이는 조각 설명과 내담자 대화 (PEEK-12)

EyeMazeTest의 조각 설명과 내담자 대화가 FacilityEyeMaze와 같은 대화 칸, 이름 칸, 선택지 창으로 나온다.

- 조각 설명은 원래 상담의 파편 조사 글처럼 주인공 서술 모양(줄 앞 표시와 독백 색)으로 나온다. 문장마다 한 장씩 넘기는 것은 그대로다.
- 내담자 대화의 상황 글과 반응 줄은 원래 미로 안 대화처럼 대화 칸에 나온다. 나디아의 말은 이름 칸과 함께 따옴표를 떼고 나오고, 서술 줄은 서술 모양으로 나온다.
- 선택지는 원래 선택지 창으로 나온다. 나타나는 방식, 위아래 커서와 고른 줄 색, 마우스, 숫자 키, Enter, 커서와 고르기 소리가 FacilityEyeMaze와 같다.
- 보인 줄과 고른 말이 대화 기록에 남고, 대화 기록 창으로 볼 수 있다.
- 장면 진행(어느 장면으로 가는지, 실패 선택지가 같은 장면으로 돌아오는 것)은 지금과 같다.
- FacilityEyeMaze, FacilityCall, CounselorRoom 등 상담 씬의 대화 화면 동작은 바뀌지 않는다.

## 확인 방법

- EyeMazeTest에서 첫 퍼즐을 풀면 조각 설명이 FacilityEyeMaze의 파편 글과 같은 모양의 대화 칸에 나오고, 스페이스로 한 장씩 넘어간다.
- 2번째 퍼즐 뒤 나디아 대화에서 선택지가 FacilityEyeMaze와 같은 창과 커서로 나오고, 위아래·숫자 키·마우스·Enter로 고를 수 있다. 나디아의 말에는 이름 칸이 뜬다.
- 대화 기록 창을 열면 지금까지의 줄과 고른 말이 보인다.
- 마음의 목소리 글은 여전히 대화 칸을 가리지 않는다. R로 건너뛰면 대화 칸이 내려간다.
- FacilityEyeMaze를 Play하면 미로 안 대화, 파편 글, 상황 창, 선택지가 전과 같이 동작한다. 콘솔 오류가 없다.

## 범위 밖

- 장면 진행 쪽(DialogueRunner)을 디렉터 없이 도는 공통 부분으로 나누는 일. 선택지 필요 플래그, 뒤로가기, 공통 선택지, 동공 크기 변화, 실패 엔딩은 이번에도 쓰지 않는다.
- 결론 문장을 새기는 조합 장면(PEEK-08)의 모양.
- 상황 창(가운데 창)은 EyeMazeTest에서 띄우지 않는다.

## 어떻게 만드나

- 대화 화면이 디렉터 대신 보는 인터페이스 `IDialogueHost`와 매 프레임 채우는 `DialogueView`를 `Assets/Scripts/Runtime/Dialogue/`에 둔다. 화면이 묻는 것은 입력을 받는지, 상황 글과 창으로 띄울지, 대화 칸 글과 조사 글인지, 책상 화면인지, 선택지와 공통 선택지, 말하는 사람, 선택지 목록의 구분 키, Space로 고르는지다. 화면이 부르는 것은 선택지 고르기, 공통 선택지 고르기, 손님 이름 채우기, 구슬 아이콘 칠하기, 판이 다 올라왔는지와 선택지가 다 나타났는지 알리기다.
- `DialogueUI`와 `SituationPopupUI`의 디렉터 칸을 `IDialogueHost`를 구현한 컴포넌트 칸으로 바꾼다. 직렬화 이름은 `FormerlySerializedAs`로 이어 씬의 연결을 그대로 둔다. 화면 쪽 처리(판 올리기, 선택지 나타내기, 커서, 소리, 이름 칸)는 고치지 않는다.
- `DialogueUI.Update`에서 디렉터 상태로 상황 글과 대화 칸 글을 고르던 부분은 그대로 새 `EncounterDialogueHost`(`Encounter/`)로 옮기고, `EyeMazeDirector`가 `IDialogueHost`를 구현해 그 클래스에 넘긴다. 상담 씬의 동작은 같다.
- EyePeek 쪽은 `FragmentDialogue`가 자기 대화창을 움직이던 대신 `IDialogueHost`가 되어 지금 보일 글, 말하는 사람, 선택지를 대화 화면에 넘긴다. 글 넘기기(Space, Enter, 클릭, 패드 A)와 숫자 키는 원래 상담에서 GameFlow와 EncounterInput이 받던 것처럼 여기서 받는다. 보인 줄과 고른 말을 `DialogueLog`에 남긴다. `Open`, `Say`, `IsOpen`, `Close`, `HideNow`, `TryGetScreenTop`은 남기고 선택지를 함께 보이는 `Ask`를 더한다.
- `ClientTalk`은 선택지 창, 버튼, 숫자 키 처리를 지우고 `FragmentDialogue.Ask`와 `Say`만 부른다. 따옴표 떼기와 이름 칸은 대화 화면이 한다.
- 씬: EyeMazeTest의 UI 묶음에 공통 UI(`UICanvas`)와 대화 기록(`DialogueLogCanvas`) 프리팹을 놓고, `DialogueUI`와 `SituationPopupUI`의 칸에 `FragmentDialogue`를 잇는다. 지금의 `조각 설명 대화 (Fragment Dialogue)` 캔버스에 둔 대화창과 선택지 창은 지운다. 공통 UI 안의 필드 UI(`GameFlowUI`)는 게임 흐름이 없으면 건너뛴다.
- 씬 덮어쓰기: 공통 UI의 만남 UI와 필드 UI는 원래 게임 흐름(`GameFlowUI`)이 보이고 숨기는데 EyeMazeTest에는 게임 흐름이 없다. 그래서 EyeMazeTest의 공통 UI 인스턴스에서 만남 UI는 보이게(투명도 1, 누를 수 있음), 필드 UI는 숨기게(투명도 0) 덮어쓰고, FacilityEyeMaze처럼 필드 글 상자를 끈다. 화면 카메라(`PixelCamera`)는 Main Camera에 잇는다.
- 대화 칸이 떠 있으면 FacilityEyeMaze처럼 대화 판 뒤가 어두워진다(공통 대화 판의 뒤 어둡게 하기). 전에는 투명한 뒤 그림을 써서 어두워지지 않았다.
- 버린 방법: 장면 진행까지 합치기(사용자가 화면만 고름). EyeMazeTest에 원래 디렉터를 놓기(PEEK-01에서 디렉터와 떨어뜨리기로 함).

## 할 일

- [x] 작업 문서 승인 (사용자가 지금 브랜치에서 진행하기로 함)
- [x] `IDialogueHost`, `DialogueView` 만들기
- [x] `DialogueUI`, `SituationPopupUI`가 `IDialogueHost`를 보게 바꾸기
- [x] `EncounterDialogueHost`로 디렉터 쪽 글 고르기 옮기고 `EyeMazeDirector`가 구현하기
- [x] `FragmentDialogue`를 대화 화면의 `IDialogueHost`로 바꾸고 `ClientTalk` 정리
- [x] EyeMazeTest 씬에 공통 UI와 대화 기록 놓고 잇기, 옛 대화창 지우기
- [x] 컴파일 확인 (임시 csproj로 dotnet build, 오류 0)
- [ ] FacilityEyeMaze와 EyeMazeTest Play 확인 (사용자)

## 결과

완료할 때 쓴다. 확인한 것, 확인하지 못한 것, 남은 것.

# [완료] 시험 씬에서 바로 만남 화면으로 시작하기

대상: OPEN-06 · 영역: [시작 독백과 첫 손님 입장](../specs/opening.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

### 바로 만남으로 시작 (OPEN-06)

제작자가 사람을 지정하면, Play를 누르자마자 시작 독백과 필드를 건너뛰고 그 사람과의 만남 화면에서 시작한다.

- 지정하지 않으면 지금처럼 시작 독백부터 시작한다. 본 게임 씬(EyeMaze)은 지정하지 않는다.
- 시험 씬(EyeMazeTest)은 은재를 지정하고, 시작 독백 자동 재생과 첫 손님 입장 컷신을 끈다. Space를 누르면 바로 눈 미로로 들어간다.

## 확인 방법

- EyeMazeTest에서 Play를 누르면 독백 없이 은재와의 만남 화면이 나오고, 상황 창을 닫은 뒤 Space로 눈 미로에 들어간다.
- EyeMaze에서 Play를 누르면 지금처럼 시작 독백부터 나온다.

## 범위 밖

- 만남 화면에서 Q로 필드에 나간 뒤의 시험 씬 필드 진행은 다루지 않는다. 컷신이 꺼져 있어 첫 손님 입장은 일어나지 않는다.

## 어떻게 만드나

- `GameFlow`에 `_startEncounterNpc`(시작 묶음)를 두고, `Start`에서 지정되어 있으면 `_currentNpc`로 정한 뒤 `EnterEncounterNow`를 부른다. 상담 케이스는 그 사람으로 찾는다.
- EyeMazeTest 씬: `_startEncounterNpc`에 은재 `FieldNPC` 연결, `OpeningMonologue._playOnStart` 끔, `FieldCutscene` 컴포넌트 끔.
- 버린 방법: 시험 씬 전용 스크립트를 따로 만드는 것. 만남 진입 절차가 `GameFlow`에 있어 같은 코드를 두 곳에 두게 된다.

## 할 일

- [x] `GameFlow` 시작 옵션 추가
- [x] EyeMazeTest 씬 설정
- [ ] Play에서 확인 방법대로 확인
- [ ] 영역 스펙 OPEN에 기능 반영, 작업 문서 완료

## 결과

끝내지 않고 접었다. 대상 씬(EyeMaze, EyeMazeTest)과 필드 컷신을 지워 확인할 곳이 없다. 영역 스펙의 레거시 절로 옮겼다. `GameFlow._startEncounterNpc` 옵션은 코드에 남아 있지만 쓰는 씬은 없다.

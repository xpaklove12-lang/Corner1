# [완료] 자기소개 전에는 이름을 ???로

대상: DLG-44 · 영역: [대화](../../specs/dialogue.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

### 자기소개 전 이름 숨기기 (DLG-44)

처음 만난 손님이 자기 이름을 말하기 전에는 대화창 이름 칸에 이름 대신 "???"를 보인다.

- 손님이 자기 이름이 들어간 말을 하는 줄부터 이름을 보인다.
- 대화 기록에도 그 줄 전의 말은 "???"로 남는다.
- 상담마다 켜고 끈다. 기본은 꺼져 있고, 설비관리자 호출(FacilityCall)의 나디아에만 켠다.

## 확인 방법

- FacilityCall에서 나디아가 "…깨어나셨군요."라고 할 때 이름 칸이 "???"이다.
- "안녕하세요. 이 배의 설비를 맡고 있는 나디아예요."부터 이름 칸이 "나디아"다.
- 대화 기록에서도 첫 말은 "???", 자기소개부터는 "나디아"로 남는다.
- 옵션을 켜지 않은 다른 상담은 처음부터 이름이 보인다.

## 범위 밖

- 이름 칸 말고 상황 글이나 서술 속 이름. 자기소개 전에는 서술에 이름을 쓰지 않는다.
- FacilityEyeMaze, FacilityEnd. 이미 이름을 아는 뒤 장면이다.

## 어떻게 만드나

- `ClientCase`에 인스펙터 옵션 "자기소개 전 이름 숨기기"(`_hideNameUntilIntro`)를 둔다. 기본은 끈다.
- `EyeMazeDirector`가 케이스를 불러올 때 옵션대로 이름을 숨기고, 대화 칸에 손님이 자기 이름을 말하는 줄이 오면 숨김을 푼다. 이름 칸에 쓸 이름은 `SpeakerName`으로 내보낸다.
- 먼저 하는 말(@greet)을 대화 기록에 남길 때도 같은 규칙으로 줄마다 "???" 또는 이름을 쓴다.
- `EyeMazeUI`의 이름 칸은 `SpeakerName`을 쓴다. "???"는 이미 있는 이름 모르는 화자 값(`Strings.UNKNOWN_SPEAKER`)을 쓴다.
- 자기소개 줄을 CSV에 따로 표시하는 방법은 버렸다. 이름이 들어간 말을 찾으면 데이터를 고치지 않아도 된다.

## 할 일

- [x] `ClientCase` 옵션 추가
- [x] `EyeMazeDirector` 이름 숨김과 풀기, 대화 기록
- [x] `EyeMazeUI` 이름 칸
- [x] FacilityCall 씬에서 옵션 켜기
- [x] 컴파일 확인

## 결과

- DLG-44: `ClientCase.HideNameUntilIntro`, `EyeMazeDirector.SpeakerName`, `EyeMazeDirector.RevealNameIfSaid`, `EyeMazeDirector.ShowGreeting`, `EyeMazeUI.UpdateNameBox`, `FacilityCall.unity`의 나디아 케이스
- 확인한 것: `Assembly-CSharp`, `Assembly-CSharp-Editor`가 오류 없이 컴파일된다.
- 확인하지 못한 것: Play에서 FacilityCall을 돌려 이름 칸과 대화 기록을 보지 않았다.

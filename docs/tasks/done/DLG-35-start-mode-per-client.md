# [완료] 손님마다 만남 시작 방식 고르기

대상: DLG-35 · 영역: [대화](../../specs/dialogue.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

### 손님마다 만남 시작 방식 (DLG-35)

만남에 들어갔을 때 바로 눈을 들여다볼지(DLG-25), 손님의 첫마디와 시작 대화부터 할지를 손님마다 정한다.

- 손님 설정에 "바로 들여다보기" 칸을 둔다. 켜져 있으면 지금처럼 "당신은 {상대 이름}의 눈을 들여다본다." 한 줄과 함께 바로 미로를 들여다본다.
- 끄면 처음 만날 때 손님이 먼저 하는 말(대화 CSV의 `@greet`)이 한 줄씩 나오고, 다 넘기면 시작 장면의 선택지가 나온다. 시작 장면의 `@maze` 선택지로 미로에 들어간다.
- 칸의 기본값은 켜짐이다. 은재처럼 따로 정하지 않은 손님은 지금 동작(DLG-25)을 그대로 따른다.
- 설비 관리자(FacilityManagerScene)와 항로 관리자(NavigatorTest)의 상담은 끈다.

### 바뀌는 기존 기능

- `DLG-25`가 모든 손님에게 적용되던 것을 "바로 들여다보기"가 켜진 손님에게만 적용한다. DLG-25 병합 때 빠졌던 첫마디(`@greet`) 보이기를 꺼진 손님에게 되살린다.

## 확인 방법

- FacilityManagerScene Play: 설비 관리자의 첫마디 세 줄이 한 줄씩 나오고, 다 넘기면 "그날 폭발 이야기, 조금만 더 해 주실 수 있어요?"가 나온다. 미로가 바로 시작되지 않는다.
- NavigatorTest Play: 호출해 항로 관리자가 앉으면 첫마디가 나오고 시작 대화의 선택지 셋이 나온다. 거짓말 선택지 뒤 Space로 미로에 들어간다.
- EyeMazeTest Play: 지금처럼 "당신은 은재의 눈을 들여다본다."와 함께 바로 들여다본다.

## 범위 밖

- 은재의 시작 방식 변경.
- 시작 대화의 내용.

## 어떻게 만드나

- `ClientCase`에 "바로 들여다보기" 설정(`StartInGaze`, 기본 켜짐)을 둔다.
- `EyeMazeDirector.ShowEncounterGuide`가 지금 손님의 설정이 꺼져 있으면 병합 전 방식(첫마디를 보이거나 안내 문구만 띄움)으로 처리한다. 첫마디를 보이는 `ShowGreeting`을 병합 전 코드에서 되살린다.
- 두 시험 씬의 손님 설정을 끈다. 새 칸이라 씬에 없던 값을 더한다.

## 할 일

- [x] 손님 설정 칸 추가
- [x] 디렉터의 만남 시작 분기와 첫마디 보이기 되살리기
- [x] FacilityManagerScene, NavigatorTest 손님 설정 끄기
- [x] 복사본 배치 Play 확인: FacilityManagerScene은 첫마디 세 줄 뒤 시작 선택지, 미로 시작 안 함. NavigatorTest는 미로가 바로 시작되지 않음
- [x] 실제 Play로 확인 방법대로 확인 (NavigatorTest 호출부터 거짓말까지, EyeMazeTest)
- [x] 영역 스펙 기능 반영, 작업 문서 완료 처리

## 결과

- DLG-35: `ClientCase.StartInGaze`(기본 켜짐), `EyeMazeDirector.ShowEncounterGuide`가 꺼진 손님은 `ShowTalkStartGuide`와 되살린 `ShowGreeting`으로 첫마디부터 시작한다. FacilityManagerScene과 NavigatorTest의 손님을 껐다.
- 확인한 것: 복사본 배치 Play에서 FacilityManagerScene은 첫마디 세 줄 뒤 시작 선택지가 나왔고, NavigatorTest는 미로가 바로 시작되지 않았다. 사용자가 에디터 Play로 세 씬의 확인 방법을 확인했다.
- 확인하지 못한 것: 없음.

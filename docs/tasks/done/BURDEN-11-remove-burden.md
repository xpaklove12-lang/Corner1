# [완료] 부담감 시스템 들어내기

대상: BURDEN-11 · 영역: [벽 부딪힘](../../specs/burden.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

부담감 시스템을 통째로 없앤다(BURDEN-01~05, BURDEN-07~09를 없애고 그 자리를 BURDEN-11로 적는다). 들여다보는 시간에 쫓기지 않고, 상담은 신뢰와 대화로만 끝난다.

### 없애는 것

- 들여다보는 동안 부담감이 차오르는 것 (BURDEN-01)
- 말에 따라 부담감이 줄고 느는 것과 "(부담이 조금 줄었다/늘었다.)" 안내 (BURDEN-02)
- 부담감이 가득 차면 leave 엔딩으로 끝나는 것 (BURDEN-03). leave 엔딩은 신뢰가 바닥날 때만 나온다.
- 부담감 유지와 초기화 (BURDEN-04)
- 만남 화면의 "부담감" 글과 막대 (BURDEN-05)
- 잠긴 문에 여러 번 막히면 부담감이 오르는 것 (BURDEN-07). 문에서 떨어졌다 다시 막히면 문 앞 계기가 다시 나오는 것은 그대로다.
- 휴식 신호(동공 떨림, 눈물, 흐려짐, 쉬자는 대사)와 Q로 쉬어 주기 (BURDEN-08, BURDEN-09). Q는 그냥 자리를 뜨는 기능만 남는다.
- 대화 CSV의 `burden_limit`, `rest` 칸, 미로 계기 `burden:`, `gate_push:`, 필드 대사 `rest` 묶음

### 남기는 것

- 벽에 부딪혀 밀려남 (BURDEN-06). 부담감과 상관없고 지금 꺼져 있다.
- 감정에 따른 눈물과 떨림(EMO-02)은 감정 영역이라 그대로다.

## 확인 방법

- 만남 화면에 부담감 글과 막대가 없다.
- 오래 들여다봐도 상담이 끝나지 않는다.
- 안 좋은 말을 골라도 부담감 안내가 붙지 않고, 신뢰가 leave 기준 아래로 떨어질 때만 leave 엔딩이 된다.
- 잠긴 문에 여러 번 막혀도 아무 일이 없고, 떨어졌다 다시 막히면 의문 문장이 다시 나온다.
- Q를 누르면 리액션 없이 상담실로 나간다.
- 대사 편집기의 leave 판정에 부담 기준 줄이 없다. 기획 데이터 검사에 오류가 없다.

## 범위 밖

- 벽에 부딪혀 밀려남(BURDEN-06)은 부담감과 상관없어 남긴다.

## 어떻게 만드나

- 디렉터(`EyeMazeDirector`): 부담감 필드, `TickBurden`, `QueueBurdenTriggers`, `EndByBurden`, 잠긴 문 접촉 세기(`CountGatePush`, `TickGatePush`, `ResetGatePush`), 휴식 상태(`AcceptRest`, `RestRequested` 등), 눈물 신호 호출을 지운다. 문 재접근 판정에 쓰는 `_gatePushGap`과 `_gateIdleT`는 남긴다. `ChooseOption`에서 부담감 증감과 휴식 신호를 지운다.
- UI(`EyeMazeUI`): 부담감 막대와 휴식 안내를 지운다. 게임 흐름(`GameFlow`): Q의 쉬어 주기와 돌아온 리액션을 지운다.
- 데이터: `EndingScript`의 `burden_limit`, `ClientCase.BurdenLimit`, `DialogueScript.Choice.Rest`, `TalkScript.Rest`를 지운다. `ClientTearCue`를 지운다.
- 에디터: 대사 편집기 열 목록, 새 CSV 템플릿, leave 판정 그래프의 부담 기준 선과 인라인 편집, 디렉터 인스펙터 상태 줄의 부담감 %를 지운다.
- 문구: `UI.csv`의 휴식, 부담감 안내 문구와 `label.burden`, `Glossary.csv`의 부담감 줄을 지운다.
- 씬: `EyeMaze`, `EyeMazeTest`, `NavigatorTest`의 부담감 막대 칸과 글, 디렉터와 UI에 남은 옛 직렬화 값을 지운다.
- 데이터: 은재 대화 CSV의 `burden_limit`, `rest` 열을 지운다.
- 문서: `burden.md`를 벽 부딪힘만 남기고, 다른 영역 스펙과 열린 작업 문서의 부담감 줄을 정리한다.

## 할 일

- [x] 런타임 코드
- [x] 에디터 코드
- [x] 문구, 데이터 안내
- [x] 세 씬의 막대 UI와 옛 직렬화 값
- [x] 은재 CSV 열, 용어집
- [x] 영역 스펙 정리 (BURDEN-06만 남기고 README 표와 겹치는 변경 줄 고치기), 작업 문서 완료
- [ ] Unity에서 Play로 확인

## 결과

- BURDEN-11: `EyeMazeDirector`에서 부담감, 잠긴 문 접촉 세기, 휴식 상태를 지웠다. `EyeMazeUI`의 막대와 휴식 안내, `GameFlow.LeaveTalk`의 쉬어 주기, `ClientTearCue`를 지웠다. leave 판정은 `EyeMazeDirector`의 `_leaveTrust` 하나만 본다.
- 데이터와 에디터: `EndingScript`, `ClientCase`, `DialogueScript`, `TalkScript`, 대사 편집기(열 목록, 템플릿, leave 판정 그래프), 디렉터 인스펙터에서 부담 기준과 `rest`를 지웠다.
- 씬: `EyeMaze`, `EyeMazeTest`에서 `부담감 막대 칸`(12개 문서)과 `부담감 글`(5개 문서)을, `NavigatorTest`에서 같은 막대를 지웠다. 세 씬의 디렉터·UI에서 쓰지 않는 옛 값(`_burden*`, `_tearCue`, `_restReturnMessage`, `_gatePushCount`, `_gatePushWindow`, `_gatePushBurden`)을 지웠다. 끊긴 참조는 없다.
- 확인한 것: `dotnet build`로 런타임·에디터 컴파일 오류 0개, `Tools/check-specs.ps1` 통과, 세 씬과 코드·데이터에 `burden` 글이 남지 않음.
- 확인하지 못함: Unity에서 Play로 화면과 동작(막대 없음, 오래 들여다봐도 끝나지 않음, Q로 바로 나감)을 보지 못했다.

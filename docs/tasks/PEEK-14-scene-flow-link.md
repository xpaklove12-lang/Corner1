# [개발중] 씬 목록 잇기 (호출 → 눈 들여다보기 → 정리 → 상담실)

대상: PEEK-14 · 영역: [눈 들여다보기 실험](../specs/eye-peek.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

12-11 사용자 요청: "씬 목록을 연결하자. 씬 흐름을 정리해줘". 미로 씬(`FacilityEyeMaze`) 대신 눈 들여다보기 씬(`EyeMazeTest`)을 쓰고, 한 번의 Play로 끝까지 이어지게 한다.

```mermaid
flowchart TD
    A[FacilityCall 기상 독백, 미로 전 대화] -->|눈에 파고듦| B[EyeMazeTest 눈 들여다보기]
    A -->|실패 선택지| F[FacilityFail 실패 정리]
    B -->|마지막 결론 뒤 Space| C[FacilityEnd 성공 정리]
    B -->|실패 선택지| F
    C -->|기록을 다 씀| R[CounselorRoom 혼자 있는 상담실]
    F -->|게임오버 창 다시 하기| X[실패가 난 씬을 처음부터]
    F -->|게임오버 창 그대로 진행| R
```

### 눈 들여다보기를 마치면 성공 정리로 (PEEK-14)

- 마지막 기억 조각 세트의 결론 문장을 다 새기고 Space를 누르면 화면이 어두워지며 `FacilityEnd`로 넘어간다.
- 넘어가는 동안 R로 다시 하지 않는다.
- 다음 씬은 씬에서 정한다. 비워 두면 지금처럼 결론에서 멈춘다.

### 넘어온 눈 들여다보기는 어둠에서 밝아짐 (PEEK-14)

- `FacilityCall`에서 눈에 파고들어 넘어오거나 실패 씬에서 다시 하기로 돌아오면, `EyeMazeTest`가 어둠에서 밝아지며 시작한다. 혼자 Play하면 바로 보인다.

### 실패 정리 뒤 그대로 진행하면 상담실로

- `FacilityFail`의 게임오버 창에서 "그대로 진행"을 고르면 화면이 어두워지며 `CounselorRoom`으로 간다. 성공 정리(`FacilityEnd`) 뒤와 같은 방이다.
- 이후 사용자 요청으로 게임오버 창의 "그대로 진행"을 없앴다(DLG-75 작업 문서). 실패 뒤에는 다시 하기만 있어 이 길은 쓰이지 않는다.
- 이후 사용자 요청으로 `FacilityEnd`의 기록 뒤에도 `CounselorRoom`으로 가지 않고, 검은 화면에 "타이틀로 돌아가기" 버튼이 나온다(OPEN-12 작업 문서).

### 빌드 목록

- 순서: `FacilityCall`(시작), `EyeMazeTest`, `FacilityEnd`, `FacilityFail`, `CounselorRoom`. 모두 켠다.
- `FacilityEyeMaze`는 목록에 꺼진 채로 남긴다(사용자 결정).

## 확인 방법

- `FacilityCall`을 Play해 마지막 거짓말에서 눈에 파고들면 `EyeMazeTest`가 어둠에서 밝아지며 시작한다.
- `EyeMazeTest`의 마지막 결론 뒤 Space를 누르면 화면이 어두워지고 `FacilityEnd`가 어둠에서 밝아진다. 기록을 다 쓰고 닫으면 `CounselorRoom`이 밝아진다.
- `EyeMazeTest`에서 실패 선택지를 고르면 `FacilityFail`로 가고, 기록 뒤 게임오버 창에서 "다시 하기"는 `EyeMazeTest`를 어둠에서 다시 시작하고, "그대로 진행"은 `CounselorRoom`으로 간다.
- `EyeMazeTest`를 혼자 Play해도 바로 보이고 콘솔 오류가 없다.

## 범위 밖

- `FacilityEnd`의 대사가 눈 들여다보기의 내용과 맞는지.
- 씬 사이 상태(모은 조각, 대화 기록)를 넘기는 것.
- `FacilityEyeMaze` 씬 파일 정리.

## 어떻게 만드나

- 새 컴포넌트 `EyePeek/PeekSceneFlow`: 씬 전환(`SceneTransition`)과 공통 UI 화면 전환 그림을 참조한다. `Start`에서 `SceneTransition.ConsumeArrival`을 읽어 넘어왔으면 어둠(1)에서 시작해 전환 시간 동안 밝아진다. `Finish`는 다음 씬이 있으면 지금 어두운 정도에서 `SceneTransition.Begin`을 부른다. 화면 전환 그림은 불러오는 중이면 전환의 어두운 정도, 아니면 밝아지는 정도로 칠한다. `EyeMazeTest`에는 게임 흐름이 없어 이 일을 따로 맡는다.
- `RingMazePlayer`: 끝난 상태(`Cleared`)에서 목소리와 조합, 대화가 모두 끝나면 `PeekSceneFlow.Finish`를 부른다. 넘어가는 중에는 입력을 받지 않는다. 연결하지 않으면 지금처럼 멈춘다.
- `EyeMazeTest` 씬: 씬 전환의 다음 씬 `FacilityEnd`, 대화 오브젝트에 `PeekSceneFlow`를 더하고 `RingMazePlayer`에 연결.
- `FacilityCall` 씬: 다음 씬 `EyeMazeTest`(사용자가 이미 바꿈).
- `FacilityFail` 씬: 다음 씬 `CounselorRoom`. 이 동작은 DLG-76("그대로 진행")에 속하므로 그 작업 문서(DLG-75)의 해당 줄도 고친다.
- 버린 방법: `ClientTalk`에 성공 전환을 더하는 것. 대화는 세트마다 열리고 마지막 세트에는 대화가 없어 끝을 알 수 없다.

## 할 일

- [x] 작업 문서 (사용자가 성공 시점, 실패 뒤 행선지, 옛 미로 씬, 시작 씬을 골라 승인)
- [x] `PeekSceneFlow`, `RingMazePlayer` 연결
- [x] 씬 값: `EyeMazeTest`, `FacilityFail`, 빌드 목록 (씬 파일을 직접 고침. 에디터에서 컴파일은 아직 못 봄)
- [ ] 컴파일, Play로 이어서 확인 (사용자)
- [ ] 영역 스펙 PEEK에 기능 반영, 작업 문서 완료

## 결과

완료할 때 쓴다.

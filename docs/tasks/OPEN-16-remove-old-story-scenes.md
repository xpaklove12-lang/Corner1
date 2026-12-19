# [개발중] 옛 이야기 씬 들어내기

대상: OPEN-16 · 영역: [시작과 흐름](../specs/opening.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

이야기를 새로 쓰기 전에, 옛 이야기(우주선 관리자 넷, 설비관리자 나디아 상담)로 만든 씬과 데이터를 지운다. 2026-12-19 사용자가 범위를 정했다.

### 지우는 것

- 씬 다섯 개: FacilityCall, FacilityEyeMaze, FacilityEnd, FacilityFail, EyeMazeTest. 빌드 목록에서도 뺀다.
- 실험 씬 MazeDive(옛 설비관리자 미로)와 EyeMaze_AddLevel 폴더(사용자가 뒤에 더함)
- 그 씬들의 대사: `Facility_Call`, `Facility_Maze`, `Facility_End`, `Facility_Fail` (원본 Markdown과 게임용 CSV)
- 설비관리자 조각 `fac_*` 16개
- 상담 기록 모니터의 옛 관리자 넷(설비, 항해, 자원, 수면) 기록과 그 문구
- 위 씬에서만 쓰던 코드: 단서 읽기 창, 대화 초상화, 패닉 얼굴, 웃는 얼굴, 호출 홀로그램, 기록 뒤 타이틀로 돌아가기, F3 수정 디버그 창(항목이 모두 지운 씬을 가리켰다)
- 이 씬이나 코드로만 동작하던 기능은 레거시로 옮긴다: 기록 뒤 제목으로 돌아가기(OPEN-12), 패닉 동안 바뀌는 나디아의 얼굴(PEEK-32), 수정 디버그 창(DBG-06, DBG-07), 설비 관리자 상담(MEM-24)

- 옛 깊이 미로 화면(사용자가 뒤에 더함): 미로 화면 UI, 얼굴 칸, 미로 이동 표시, 시작 독백 프리팹과 그 안에만 있던 조합 화면, 문 화면, 문 여는 장면, 조합 질문 프리팹. 이 프리팹에서만 쓰던 코드(`MazeUI`, `MazeHud`, `OrbArrival`, `PenChecklistGimmick`)
- 깊이 미로 코드 본체(사용자가 뒤에 더함): 대화 디렉터에서 미로 부분을 떼어 내고 `Maze/`, `Puzzle/`, 미로 전용 `Encounter/`, `Clue/`, `Eye/` 스크립트를 지운다. `Eye` 프리팹의 `미로 (Iris Maze)` 오브젝트 묶음, `EncounterDirector` 프리팹의 깜빡임·이동·문 연출·감정·파편 반응 컴포넌트, 미로 전용 재질, 그림, 셰이더도 지운다.
- 깊이 미로로만 동작하던 기능은 레거시로 옮긴다: `blink-maze` 전체, BURDEN-06, EMO-01·02, MEM-01·02·03·06·28·30, DLG-01·02·11·12·24·56~61·63·64·68

### 남기는 것

- 새 이야기 씬: Title, Intro, PracticeEye, EyeDelivery, CounselorRoom, 실험 씬
- 상담 기록 모니터 자체(빈 목록으로)
- 대화 디렉터(`EyeMazeDirector`)의 대화 부분: EyeDelivery 나디아 대화, 선택지, 엔딩, 다음 씬, 판독기와 모니터가 쓰는 엔딩 줄
- 링 미로(PEEK)와 그 디버그 탭, 눈 그림(`EyeVisual`, `Pupil`), `KeyGraphic`, `CoreFragment`

## 확인 방법

- Unity가 오류 없이 열리고 컴파일된다.
- 빌드 목록이 Title, Intro, PracticeEye, EyeDelivery, CounselorRoom이다.
- Title → Intro → EyeDelivery가 전처럼 흐르고, EyeDelivery의 모니터를 열어도 오류가 없다.

## 범위 밖

- 새 이야기 쓰기
- 남는 코드 안의 메서드 단위 정리(예: 기록 뒤 모니터를 닫지 않는 설정)
- 옛 이야기로 쓴 다른 `[개발중]` 작업 문서 정리

## 어떻게 만드나

- 씬, 대사, 관리자 기록 에셋은 `.meta`와 함께 지운다. 씬별 조명 폴더도 지운다.
- 지운 에셋을 가리키던 곳을 비운다: `GameFlow` 프리팹의 다음 씬과 개발용 건너뛰기 씬, `ConsultMonitor` 프리팹의 손님과 관리자 목록, `OpeningMonologue` 프리팹의 대사 파일, 소리 설정의 씬별 항목.
- 지울 코드는 남는 씬, 프리팹, 에셋이 GUID로 쓰지 않고, 남는 코드도 타입 이름으로 쓰지 않는 스크립트다.
- 이미 아무도 쓰지 않던 스크립트(`ImageOutline`)는 이번 범위가 아니다.
- 대사 원본 `UI.md`와 `UI.csv` 둘 다에서 관리자 기록 문구를 지웠다. `HologramProfile`의 기본 글 key는 지운 key 대신 빈 값으로 바꿨다.
- 소리 설정의 장면별 소리(`special`, `wake`, `rule`, `@idle`, `others`)와 독백 줄 소리는 모두 지운 대사의 것이라 비웠다.

## 할 일

- [x] 씬, 조명 폴더, 대사, 관리자 기록 지우기
- [x] 빌드 목록과 프리팹, 소리 설정의 연결 비우기
- [x] `Flags.md`, `Flags.csv`에서 `fac_*` 지우기, `UI.csv`와 `Scene.csv`에서 지운 기능의 문구 지우기
- [x] 코드 지우기, 컴파일 확인
- [x] 스펙 레거시 옮기기, 이야기 지도 고치기
- [x] 옛 깊이 미로 프리팹 8개와 그것만 쓰던 스크립트 4개 지우기, 컴파일 확인
- [x] 깊이 미로 코드 본체 정리: 디렉터를 대화만 하도록 줄이고 미로 스크립트, 프리팹 속 미로 오브젝트와 컴포넌트, 씬의 지운 오브젝트 덮어쓰기, 미로 전용 그림·재질·셰이더·문구 지우기. 런타임과 에디터 어셈블리 컴파일 확인
- [x] 깊이 미로 기능을 스펙 레거시로 옮기기
- [ ] 시작 독백 기능(OPEN-01·08·10·14) 정리: 프리팹은 지웠지만 `OpeningMonologue`, `OpeningChoices`, 빨리감기(`CutsceneFastForward`, `FastForwardOverlay`, DLG-09·10)가 코드에 남아 있다. 정리할지 사용자에게 묻는다
- [ ] Unity에서 열고 Play로 확인

메모: 디렉터 모드는 대화(Talk)와 엔딩(Ending)만 남았다. 값은 씬에 저장된 값과 맞도록 0과 2를 그대로 쓴다. `GameFlow.State`의 값도 같은 이유로 번호를 고정했다(Dive를 뺐다).
메모: 거짓말 순간에 손님 눈으로 파고드는 연출(DLG-38)은 `Cuts To Next Scene`을 켠 EyeDelivery에서는 원래 돌지 않았다. 책상 화면의 거짓말 어둠(`DeskView.UpdateLieMoment`)과 눈 위치·파고들기 크기 값, 장면 전환의 미로 이어받기 값(`SceneTransition.ArrivedIntoMaze`)은 프리팹 값과 엮여 있어 남겼다.

## 결과

완료할 때 쓴다.

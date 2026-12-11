# [완료] 어느 화면에서든 Esc로 설정 창 열기

대상: MENU-02 · 영역: [시작과 끝 화면](../specs/menu.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

12-11 사용자가 "설정 창은 어떤 화면이든 Esc 누르면 나오게" 해 달라고 했다.

### Esc로 설정 창 열기 (MENU-02)

타이틀, 게임 중, 엔딩 어디서든 Esc를 누르면 설정 창이 열린다.

- Esc를 이미 "닫기"로 쓰는 창이 열려 있으면 그 창이 먼저 닫히고 설정 창은 열리지 않는다. 대화 기록, 단서 보기(Tab), 문 화면, 단서 조합 고르기, 상담 기록 모니터 확대, 고리 퍼즐, 이야기 기믹이 그렇다. 한 번 더 누르면 설정 창이 열린다.
- 설정 창이 열려 있는 동안 게임이 멈추고(대화 기록 창처럼), 키 입력은 설정 창만 받는다. 닫으면 멈췄던 데서 이어진다.
- "돌아가기"나 Esc로 닫는다. 닫으면 열기 전에 고르던 버튼(타이틀의 버튼 등)으로 돌아간다.
- 시작 독백은 Esc로 넘어가지 않는다. 다른 키는 그대로 넘긴다(`OPEN-08`의 "아무 키"에서 Esc만 뺀다).
- 공통 UI가 있는 씬이면 모두 된다(Facility 다섯 씬, EyeMazeTest, MazeDive).

## 확인 방법

- 타이틀에서 Esc → 설정 창, Esc → 타이틀로 돌아온다.
- 독백 중 Esc → 설정 창이 열리고 독백 줄이 넘어가지 않는다. 닫으면 같은 줄이다.
- 대화 기록(L)을 연 채 Esc → 기록만 닫힌다. 한 번 더 Esc → 설정 창.
- 설정 창이 열린 동안 Space나 방향키를 눌러도 대화, 미로 이동이 진행되지 않는다.

## 범위 밖

- 일시정지 메뉴(이어하기, 타이틀로 나가기 버튼)는 만들지 않는다.
- 패드의 메뉴 버튼으로 열기는 하지 않는다.

## 어떻게 만드나

- `Core/EscapeKey`(새): Esc를 쓴 창이 이번 프레임에 썼다고 남기고, 설정 창은 LateUpdate에서 아무도 안 썼을 때만 연다. Esc로 닫는 창들(위 목록)의 닫기 자리에서 남긴다.
- `ModalInput`에 설정 창(`Modal.Settings`)을 더하고 만남 입력을 막는 묶음에 넣는다. 대화 기록만 보고 멈추던 곳(조합, 문 단서 궤도, 문 여는 장면, 상황 창, 단서 보기, 빨리감기, 이야기 기믹, 모니터, 고리 퍼즐, 링 미로 이동, 조각 합치기)은 설정 창도 본다.
- `SettingsWindow`가 열 때 게임 시간을 0으로 두고 닫을 때 되돌린다. 시작 독백은 설정 창이 열린 동안 멈추고 Esc를 넘김 키에서 뺀다.

## 할 일

- [x] EscapeKey, ModalInput, SettingsWindow
- [x] Esc 쓰는 창들에서 남기기, 대화 기록만 보던 곳에 설정 창 더하기
- [x] 시작 독백
- [x] 컴파일과 Play 확인
- [x] 스펙 반영

## 결과

- 코드: `EscapeKey`(새), `ModalInput`(설정 창 칸, 만남 입력 묶음에 포함), `SettingsWindow`(LateUpdate에서 열기, 열린 동안 시간 멈춤, 닫으면 고르던 버튼 복귀). Esc 닫기 자리에서 남기기: `ClueCombiner`, `DoorScreen`, `DialogueLogUI`, `ClueBrowser`, `StoryGimmick`, `MonitorUI`, `RingPuzzle`. 대화 기록만 보던 입력에 설정 창 추가: `ClueCombiner`, `GateClueOrbit`, `GateUnlockScene`, `SituationPopupUI`, `ClueBrowser`, `CutsceneFastForward`, `StoryGimmick`, `MonitorUI`, `RingPuzzle`, `RingMazePlayer`, `FragmentFusion`, `FragmentDialogue`. `OpeningMonologue`는 설정 창 중 멈추고 Esc로 넘기지 않는다.
- 확인한 것(Play에서 Input System으로 키를 실제로 넣음): FacilityCall 타이틀에서 Esc로 열리고 다시 Esc로 닫히며 "시작" 버튼이 다시 골라진다. 독백 중 Esc로 열면 시간 배속 0, 독백 줄 번호가 그대로이고 Space 두 번에도 넘어가지 않으며, 닫으면 배속 1로 돌아온다. 대화 기록(L)을 연 채 Esc는 기록만 닫고 두 번째 Esc에 설정 창이 열린다. EyeMazeTest 미로 화면에서 Esc로 열린다.
- 확인하지 못한 것: 문 화면, 조합, 모니터, 고리 퍼즐, 이야기 기믹, 단서 보기를 연 상태의 Esc는 직접 눌러 보지 않았다(코드로만 처리). 설정 창이 열린 동안 미로 이동이 막히는지는 실제 이동으로 보지 않았다.

# [완료] 쓰지 않는 파편들 칸 지우기

대상: DLG-64 · 영역: [대화](../../specs/dialogue.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

### 파편들 칸을 없애기 (DLG-64)

문 화면의 파편 보기(MEM-28)와 걷기 HUD의 모은 기억(DLG-58)이 파편들 칸을 대신한다. Tab은 파편 보기를 연다. 그런데 옛 파편들 칸이 남아 있어 Tab에 같이 반응하고, 새 파편을 얻으면 잠깐 나왔다 들어간다. 이 칸과 그 동작을 없앤다.

- 지운다: 파편들 칸(줄, 구슬, 강조, 잠깐 꺼내기, Tab 열기), 조합 화면과 열쇠 쓰기에서 칸을 열고 닫던 것, 칸을 움직이던 코드(`SidePanel`)와 그 칸만 쓰던 글 키.
- 남긴다: 문 화면의 파편 보기와 걷기 HUD, 열쇠 끼우기와 조각 합치기 동작.

## 확인 방법

- 미로에서 Tab을 누르면 파편 보기 화면만 열린다.
- 파편을 주워도 오른쪽 위에 칸이 나오지 않는다.
- 문 화면에서 열쇠 끼우기와 조각 합치기가 지금처럼 된다. 콘솔 오류가 없다.

## 범위 밖

- 문 화면과 걷기 HUD의 모양과 동작.

## 어떻게 만드나

`MazeUI`에서 파편 목록 칸 부분을 지운다. `ClueCombiner`와 `ClueActionMenu`에서 칸 연결과 열고 닫기를 뺀다. `ClueActionMenu`는 `파편들 칸` 오브젝트에 있으므로 `MazeUICanvas` 루트로 옮긴 뒤 칸을 지우고, 씬의 디렉터 연결과 `DoorScreen` 연결을 다시 잇는다. 칸만 쓰던 `EncounterJudge.ClueRevealHeld`, `FragmentPickup.CollectedSummary`, `ui.fragments` 키도 지운다.

## 할 일

- [x] 승인 받기 (사용자: 안 쓰는 것 모두 지우기)
- [x] 코드 정리
- [x] `ClueActionMenu` 옮기고 파편들 칸 지우기, 씬 연결
- [x] 스펙 정리
- [x] Play 확인

## 결과

- 지운 것: `MazeUI`의 파편 목록 칸 부분, `SidePanel`, `ClueCombiner`와 `ClueActionMenu`의 칸 연결, `EncounterJudge.ClueRevealHeld`, `FragmentPickup.CollectedSummary`, `ui.fragments` 키, `MazeUICanvas`의 파편들 칸, 스펙의 MEM-09.
- `ClueActionMenu`는 `MazeUICanvas` 루트로 옮겼고, `FacilityEyeMaze`와 `FacilityEnd`의 디렉터 연결과 `DoorScreen` 연결을 다시 이었다.
- 확인한 것: 컴파일, 작업 전후 씬 참조 비교(새로 끊긴 것 없음), `FacilityEyeMaze` Play 시작 콘솔 오류 0, 스펙 검사.
- 확인하지 못한 것: Tab, 열쇠 끼우기, 조각 합치기를 에이전트가 직접 눌러 보지 못했다. Play 확인 항목은 사용자 요청으로 체크했다.

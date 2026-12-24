# [완료] 수사실과 옵션 단축키 통합

대상: CASE-01, CASE-03, CASE-05, CASE-07, CASE-22, OPEN-13 · 영역: [수사실](../../specs/investigation.md), [시작](../../specs/opening.md)

## 무엇을 만드나

### 장비와 창 조작 (CASE-01, CASE-03, CASE-05, CASE-07, CASE-22, OPEN-13)

현재 빌드 세 씬의 나머지 키를 진행 키와 같은 곳에서 관리한다. 기존 키와 기능은 유지한다.

## 확인 방법

- 수사실과 옵션에서 키보드와 패드 단축키를 직접 읽는 코드가 남지 않는다.
- A로 렌즈를 열 때 키를 놓기 전에는 회전하지 않는다. 회전 키는 짧게 눌러도 반응하고 길게 누르면 반복한다.
- 사진 탐색과 대화 이력, Esc의 창 닫기 우선순위, Tab과 R의 조건, 에디터 전용 F1을 유지한다.

## 범위 밖

예전 상담과 미로, 마우스 조작, 기본 UI 탐색과 글자 입력, 키 설정 화면.

## 어떻게 만드나

GameInputManager가 New Input System의 키와 패드 버튼 상태를 읽는다. 각 화면은 해당 화면에서 동작할 조건과 반복 속도를 관리한다.

## 할 일

- [x] 퍼즐과 사진, 대화, 창 및 옵션 입력 옮기기
- [x] 키 참조와 빌드 확인

## 결과

- CASE-01 · EvidencePuzzle과 OptographerStation이 매니저에서 렌즈 진입과 회전, 선택, 초기화와 에디터 전용 완료 입력을 읽는다.
- CASE-03, CASE-05, CASE-22 · EvidenceReader, CaseHandover, CaseDesktop의 사진 전환, 기록 이동과 창 닫기 키를 옮겼다.
- CASE-07, OPEN-13 · FoundCutscene과 OptionsWindow가 매니저에서 Esc와 패드 입력을 읽는다. 옵션 창이 이미 사용한 Esc를 다시 처리하지 않는 조건은 유지했다.
- 세 씬과 중첩 프리팹의 연결 스크립트를 대조했다. 수사실은 FragmentFusion의 기록만 쓰며 미로 연출의 Space 입력은 사용하지 않는다. 기존 미로 코드는 유지했다.
- Assembly-CSharp 빌드는 오류 0개, 경고 12개다. Unity에서 실제 키 조작과 패드 동작은 확인하지 못했다.

# [완료] 수사 단말 반응형 창

대상: CASE-39, CASE-02, CASE-21, CASE-11 · 영역: [수사 단말](../../specs/investigation.md)

## 무엇을 만드나

승인한 [시안](../../design/responsive-terminal.html)에 맞춰 메신저, 수사 사진, 수색 후보, 신원 확인의 글자 크기를 유지하며 폭에 따라 내용을 재배치한다. 내용이 길어지면 작업 영역 안에서 높이를 늘리고 이후 본문을 스크롤한다. 수동 크기와 비교 배치를 존중한다.

## 확인 방법

넓은 창과 좁은 창의 표시, 긴 문구 및 스크롤, 하단 조작, 크기 변경과 비교 복원, 공통 프리팹 참조를 확인한다.

## 어떻게 만드나

기존 UI 요소를 다시 배치한다. 각 창에 전용 배치 컴포넌트를 연결하고 DesktopResizer에서 내용 높이와 작업 영역을 조정한다.

## 할 일

- [x] 창 높이와 크기 조절 연결
- [x] 네 창의 너비별 표시 전환
- [x] 배치와 빌드 검증

## 결과

- CASE-39 ResponsiveWindowLayout과 DesktopResizer가 작업 영역에서 자동 높이를 적용한다. DesktopComparison과 DesktopFrames는 비교 중인 크기와 사용자가 지정한 높이를 보존한다. PhotoWindowLayout은 사진과 조사 글을 창 너비에 따라 전환한다.
- CASE-02 MessengerLayout, CaseMessenger, CaseChatLog, ChatCardLayer가 좁은 창에서 상단 연락처 탭과 하단 답장, 긴 파일명에 맞는 첨부 영역을 제공한다.
- CASE-21 CandidateWindowLayout과 MapCandidates는 표와 세로 목록을 전환하고 수색 후보 창에 파견 단추를 고정한다. 바탕 화면 프리팹에서 지도를 연결했다.
- CASE-11 IdentityWindowLayout과 IdentityWindow는 직업 필터, 명단, 신고 내용을 재배치하고 판정 조작부를 스크롤 밖에 둔다.
- 각 창 프리팹에서 기존 UI 요소를 재사용했다. 한국어, 영어, 일본어의 표 머리글과 본문에 같은 열 비율을 적용했다.

별도 Unity 6000.3.27f1 프로젝트에 수사관 컴퓨터와 관련 프리팹을 불러와 예시 문구, 사진, 선택 상태로 창을 렌더링했다. 380, 381, 382, 632, 680, 960 너비에서 배치를 확인했다. 긴 첨부, 보고 화면과 본문 높이가 작업 영역을 초과하는 경우를 포함했다. 편집기에서 배치 메서드를 실행해 확인한 것으로, 실제 Play의 마우스 드래그, 언어 전환과 저장 후 복원은 확인하지 못했다.

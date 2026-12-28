# [완료] 건너뛰기 원형 표시

대상: OPEN-17, CASE-07, CASE-09, CASE-47 · 영역: [인트로](../../specs/opening.md), [수사실](../../specs/investigation.md)

## 무엇을 만드나

인트로와 크레딧, 발견과 헛걸음, 수사 제외 장면에서 건너뛸 수 있을 때 아이콘과 조작키를 보여 준다.

## 확인 방법

- Esc 또는 패드 B를 누르면 원이 차고 도중에 놓으면 비워진다. 1초를 채우면 건너뛰고 안내가 사라진다.

## 범위 밖

독백 빨리감기와 소리 처리는 유지한다.

## 어떻게 만드나

기존 안내 배경을 공통 uGUI 그래픽으로 교체하고 기존 TMP에 키를 표시한다.

## 할 일

- [x] 다섯 화면에 원형 표시 연결
- [x] 입력과 전환 조건 확인

## 결과

- OPEN-17은 IntroSkip, IntroCutscene, CreditsRoll에서 재생 구간에 맞춰 표시한다.
- CASE-07과 CASE-09는 FoundCutscene, CASE-47은 RemovalCutscene에서 SkipIndicator.ReadHold를 사용한다.
- Unity Roslyn 컴파일과 두 씬, 세 프리팹의 연결을 확인했다. Unity Play 화면과 실제 키보드 및 패드 입력은 확인하지 못함.

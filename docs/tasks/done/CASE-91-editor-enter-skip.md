# [완료] 에디터에서 Enter로 수사 연출 넘기기

대상: CASE-91, CASE-19, CASE-70, CASE-90 · 영역: [수사실](../../specs/investigation.md)

## 무엇을 만드나

Unity 에디터에서 재생할 때만 Enter로 눈 변환, 기억, 붉은 글, 현장과 수사 제외 연출을 넘긴다. 빌드의 입력 규칙과 완료 기록은 유지한다.

## 확인 방법

- 연출 중 Enter로 다음 단계에 한 번만 진입하고 빌드는 기존 방식으로 동작하는지 본다.

## 어떻게 만드나

에디터 조건으로 기존 확인 입력을 한 번 소비하고 각 연출의 종료 처리를 사용한다.

## 할 일

- [x] 판독과 현장 연출에 에디터 단축키 연결

## 결과

- CASE-91은 OptographerStation.MoveView, CASE-19는 EvidencePuzzle.Update와 MemoryGlimpse.Update, CASE-70은 EvidencePuzzle.ShowMessage에서 Enter로 넘긴다.
- CASE-90은 FoundCutscene.Update와 RemovalCutscene.Update에서 기존 복귀 경로로 넘어간다.
- 사용자 요청에 따라 컴파일과 재생은 확인하지 못함.

# [완료] 메신저 그림 교체와 한글 표시

대상: CASE-02, CASE-11 · 영역: [수사 단말](../../specs/investigation.md)

## 무엇을 만드나

메신저의 옛 사람 그림과 프로그램, 첨부 그림을 교체한다. 명단 안내가 기본 글꼴로 표시될 때 한글이 빠지지 않게 한다.

## 확인 방법

그림 연결과 한글 대체 글꼴을 확인하고 단말에서 메신저와 명단을 연다.

## 어떻게 만드나

공유 그림의 참조를 유지하고 TMP 설정에 CaseChat을 추가한다.

## 할 일

- [x] 그림 교체와 글꼴 연결

## 결과

- CASE-02 MessengerXP, Messenger, Buddy, Officer 그림을 교체하고 메신저창의 첨부에 LensAttachment를 연결했다. 공유 화면에도 적용된다.
- CASE-11 TMP Settings의 대체 글꼴에 CaseChat을 추가했다. 원본 Galmuri11에서 다 글리프를 확인했다.
- 그림 다섯 개를 확인했다. Unity Play의 실제 출력과 경고 재발 여부는 확인하지 못했다.

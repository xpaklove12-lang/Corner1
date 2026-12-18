# [완료] 중심선에서 열리는 눈

대상: PEEK-37 · 영역: [눈 들여다보기](../../specs/eye-peek.md)

## 무엇을 만드나

첫 진입에서 중앙 흰 선이 양쪽으로 뻗고 위아래로 갈라지며 안쪽에만 미로 눈이 보인다.

## 확인 방법

직선, 열리는 도중, 열린 뒤 미로 등장 화면을 비교한다.

## 어떻게 만드나

첫 진입용 덮개에서 펜선과 노출 범위를 같은 곡선으로 그린다.

## 할 일

- [x] 중심선과 열림 연출

## 결과

PEEK-37은 NadiaMazeIdle.DrawOnCover와 EyePeekDirector.ApplyLid, EyeVisual.DrawCover, NadiaMazeIdle.shader의 DrawEntry에서 첫 진입의 중심선과 눈 열림을 연결했다. Unity에서 30fps로 직선이 자라는 단계부터 눈 열림과 미로 생성 시작까지 확인했다. 별도 빌드는 확인하지 않았다.

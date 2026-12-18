# [완료] 나디아의 첫 미로 진입

대상: PEEK-37 · 영역: [눈 들여다보기](../../specs/eye-peek.md)

## 무엇을 만드나

왼쪽 앞머리의 빈 곳을 메우고 첫 진입에서 고개를 들며 두 눈을 연 다음 미로를 만든다.

## 확인 방법

Unity에서 첫 진입부터 조작 상태까지 녹화한다.

## 어떻게 만드나

NadiaMazeIdle의 상태 전환으로 두 눈의 닫힘과 고개 각도를 제어하고 RingMazePlayer의 생성 진행을 기다리게 한다.

## 할 일

- [x] 왼쪽 앞머리 연결
- [x] 진입 연출과 녹화

## 결과

PEEK-37은 NadiaMazeIdle.AdvanceEntry, EyePeekDirector, RingMazePlayer, NadiaMazeIdle.shader 및 EyeVisual.DrawCover에서 첫 진입과 덮개를 적용했다. Unity 첫 진입을 20fps로 녹화하고 양쪽 눈과 미로 생성 순서를 확인했다. 대화 재개와 별도 빌드는 확인하지 않았다.

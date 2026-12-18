# [완료] 눈 덮개와 초상화 겹침

대상: PEEK-37 · 영역: [눈 들여다보기](../../specs/eye-peek.md)

## 무엇을 만드나

눈을 감아도 덮개에 머리와 어깨가 잘리지 않는다.

## 확인 방법

첫 진입에서 감은 눈과 열리는 도중, 열린 상태를 비교한다.

## 어떻게 만드나

닫힌 부분에만 현재 초상화의 좌표와 움직임을 적용한다.

## 할 일

- [x] 덮개와 초상화 합성

## 결과

PEEK-37의 EyeVisual.LidRenderer와 EyePeekDirector.LateUpdate로 덮개를 연결하고 NadiaMazeIdle.DrawOnCover 및 NadiaMazeIdle.shader에서 초상화와 합성했다. 첫 진입 30fps 녹화에서 감은 상태와 여는 중, 열린 상태를 확인했다. 별도 빌드는 확인하지 않았다.

# [완료] 엔딩 제목 칸 없애기

대상: DLG-43 · 영역: [대화](../../specs/dialogue.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

### 엔딩에 제목이 없다 (DLG-43)

엔딩에는 제목이 없다. DLG-34에서 화면의 제목 줄을 없앤 데 이어, 대화 CSV의 엔딩 제목 칸도 없앤다.

- 대화 CSV에 `title` 칸이 없다. 엔딩 제목을 쓰지 않아도 오류가 나지 않는다.
- 디렉터 인스펙터의 "엔딩 바로 보기" 버튼은 엔딩 id(`truth` 등)로 이름을 단다.

## 확인 방법

- 대화 CSV 일곱 개 모두 머리줄에 `title`이 없다.
- 상담을 열면 엔딩 제목이 없다는 오류가 나오지 않는다.
- 디렉터 인스펙터의 엔딩 버튼에 엔딩 id가 보인다.

## 범위 밖

- 파편 플래그(`Flags.csv`)의 `title` 칸. 파편 이름으로 화면에 나온다.
- 씬에 저장된 옛 엔딩의 제목 값. 씬을 다시 저장할 때 Unity가 지운다.

## 어떻게 만드나

- `EndingDef`에서 제목 필드, 생성자 인자, `Title`을 지운다.
- `EndingScript`에서 `title` 칸 읽기와 "엔딩에 title이 없다" 검사를 지운다.
- `EyeMazeDirectorEditor`의 엔딩 버튼 이름을 엔딩 id로 바꾼다.
- 대화 CSV 일곱 개에서 `title` 열을 지우고, 데이터 README의 열 설명을 고친다.

## 할 일

- [x] `EndingDef`, `EndingScript`, `EyeInspectors` 고치기
- [x] 대화 CSV의 `title` 열 지우기
- [x] 데이터 README 고치기
- [x] 컴파일 확인

## 결과

- DLG-43: `EndingDef`, `EndingScript.Parse`, `EyeMazeDirectorEditor`의 엔딩 버튼, `Dialogue/*.csv`
- 확인한 것: `Assembly-CSharp`, `Assembly-CSharp-Editor`가 오류 없이 컴파일된다. CSV를 열 하나만 빼고 그대로 다시 쓴다(지우기 전 같은 방식으로 다시 써서 바이트가 같음을 확인).
- 확인하지 못한 것: Play에서 상담과 엔딩을 돌려 보지 않았다.

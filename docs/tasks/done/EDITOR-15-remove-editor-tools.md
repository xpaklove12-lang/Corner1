# [완료] EyeMaze 에디터 메뉴와 도구 없애기

대상: EDITOR-15 · 영역: [대사 파일](../../specs/dialogue-editor.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

### 에디터 도구 없음 (EDITOR-15)

Unity 에디터 메뉴의 `EyeMaze` 항목 아홉 개와 그 뒤의 에디터 도구를 모두 없앤다. 게임 실행 코드는 건드리지 않는다.

| 없애는 메뉴 | 도구 |
|---|---|
| 대사 편집기 | 대사 편집기 창, 텍스트 뷰, 노드 트리 |
| 기획 데이터 검사, 새 대화 CSV 만들기 | 대사·플래그·회상·번역 검사, 새 회차 파일 템플릿 |
| 플래그 관리자 | 플래그 관리자 창 |
| 번역/언어 바꾸기, 번역/씬 문구 옮기기 | 개발용 언어 바꾸기 창, 씬 문구 일괄 옮기기 |
| 책상 1인칭 상담실 만들기 | 책상 화면 씬 구성 도구 |
| 항로 관리자 반란 미로 만들기 | 반란 미로 파편 구성 도구 |
| 층 맞추기 퍼즐 만들기 | 선택한 파편에 층 맞추기 퍼즐 붙이기 |

- 인스펙터의 씬 문구 칸(원문 보기와 고치기, LOC-07)과 디렉터·필드 인스펙터 버튼은 메뉴가 아니므로 남긴다.
- 지운 도구가 맡던 기능은 영역 스펙에서 지운다: EDITOR-01~07, 09, 12, 13, EMO-05. 지운 번호는 다시 쓰지 않는다.
- 번역 검사(LOC-09)는 끝난 작업(LOC-07)이 맡은 번호라 지우지 않고 "번역 검사 없음"으로 바꾼다.

## 확인 방법

- Unity 에디터 위쪽 메뉴에 `EyeMaze`가 없다.
- 컴파일 오류가 없다.
- 씬 문구 칸이 있는 인스펙터에서 원문을 고치면 `Loc/Scene.csv`에 저장된다.

## 범위 밖

- 게임 실행 코드와 데이터 파일.
- 이미 끝난 작업 문서 속 도구 언급.

## 어떻게 만드나

- `Assets/EyeMaze/Scripts/Editor`에서 `DialogueData`, `DialogueEditorWindow`, `DialogueEditorDocument`, `DialogueEditorFormat`, `DialogueEditorGraph`, `FlagManagerWindow`, `LocTools`, `TranslationCheck`, `DeskViewSetup`, `NavigatorMutinySetup`, `RingPuzzleTools`를 지운다.
- `SceneTexts`는 씬 문구 일괄 옮기기 메뉴와 그 보조 메서드를 지우고, 인스펙터 칸이 쓰는 읽기·쓰기만 남긴다. 저장은 지운 `DialogueEditorFormat.Save` 대신 같은 방식으로 직접 쓴다.
- 영역 스펙 `dialogue-editor.md`를 게임이 대사 파일로 하는 일(EDITOR-08, 10, 11)과 EDITOR-15만 남겨 다시 쓰고, 영역 이름을 "대사 파일"로 바꾼다. `localization.md`(LOC-09를 "번역 검사 없음"으로), `emotion-maze.md`, `memory-fragments.md`, 스펙 목록, 데이터 README에서 메뉴와 도구 언급을 지운다.

## 할 일

- [x] 도구 스크립트와 `.meta` 지우기
- [x] `SceneTexts`에서 메뉴 지우기
- [x] 복사본 배치 컴파일 확인
- [x] 영역 스펙과 데이터 README 고치기

## 결과

- EDITOR-15: `Assets/EyeMaze/Scripts/Editor`에서 도구 스크립트 11개를 지웠고, `SceneTexts`에서 메뉴를 지웠다. 남은 에디터 스크립트는 `EyeEditorOps`, `EyeInspectors`, `FieldInspectors`, `SceneTextDrawer`, `SceneTexts`다.
- 확인한 것: 프로젝트 전체에서 `MenuItem`이 하나도 없다. 프로젝트 복사본을 Unity 6000.3.27f1 배치 모드로 열어 컴파일이 성공했다(Tundra build success). 지운 스크립트를 가리키는 씬, 프리팹, 에셋은 없었다.
- 확인하지 못한 것: 열려 있는 에디터에서 메뉴가 사라진 모습, 인스펙터 씬 문구 칸에서 원문을 고쳐 저장되는지.
- 스펙: EDITOR-01~07, 09, 12, 13, EMO-05를 지웠고, LOC-09는 "번역 검사 없음"으로 바꿨다. CSV를 저장할 때 하던 자동 검사도 함께 없어졌다. 잘못된 대사 줄은 게임 실행 때 Console의 `[대화 CSV]` 오류로만 나온다.

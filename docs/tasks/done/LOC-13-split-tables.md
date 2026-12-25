# [완료] 번역 표 분리와 변경 감지

대상: LOC-13, LOC-03 · 영역: [번역](../../specs/localization.md)

## 무엇을 만드나
사건과 기능별로 표를 분리하고 바뀐 표를 다시 읽는다. 깨진 표는 커밋 전에 알린다.

## 확인 방법
기존 언어별 문구와 참조를 대조하고 옵션과 대사 편집기의 표 연결을 확인한다.

## 범위 밖
대사 내용 변경과 전체 캐시 삭제

## 어떻게 만드나
ID를 유지하고 표 GUID와 Addressables를 갱신한다. 에디터와 Git에서 검증한다.

## 할 일
- [x] 표와 참조 이전
- [x] 편집기와 자동 검증 연결

## 결과

- LOC-03. 9개 표로 나누고 기존 번호와 언어별 값, 1,028개 참조와 Addressables 등록을 대조했다. DialogueTables가 편집 대상을 찾는다.
- LOC-13. LocalizationRefresh와 Tools/check-localization.ps1을 연결했다. 한국어 621개, 영어와 일본어 각 523개가 이전과 일치한다. C# 빌드와 Unity의 표 임포트를 확인했다.
- 플레이 중 재컴파일 때 Unity Localization의 GameViewLanguageMenu에서 예외가 기록됐다. 플레이 종료 뒤 자동 재임포트와 실제 화면 전환, 편집 저장, 원격 CI는 확인하지 못했다.

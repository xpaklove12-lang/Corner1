# [완료] Unity Localization 기본 문구 참조와 미사용 문구 정리

대상: LOC-13, LOC-03, LOC-04, LOC-07, LOC-10, EDITOR-16, EDITOR-18, EDITOR-19, EDITOR-20, EDITOR-21, EDITOR-22, EDITOR-24, EDITOR-25 · 영역: [현지화](../../specs/localization.md), [대사](../../specs/dialogue-editor.md)

## 무엇을 만드나

기본 Localization Tables에서 현재 타이틀, 인트로, 수사실의 문구를 관리한다. 자체 대사 편집기와 공유 대사 메타데이터, 문자열 조회 도구를 제거한다.

## 확인 방법

- 세 씬과 연결된 프리팹, 두 일차의 조건별 대화, 사진, 명단, 출동 결과가 참조하는 키를 점검한다.
- Unity에서 컴파일하고 Game 표와 언어별 참조, 주요 화면을 확인한다.

## 어떻게 만드나

고정 글과 사건 자료는 LocalizedString으로 연결한다. 언어 선택과 대체 언어는 Unity Locale을 쓴다. 세 언어에서 미사용 키와 연결된 메타데이터를 함께 제거한다.

## 할 일

- [x] 편집기 및 자체 조회 경로 제거
- [x] 씬과 사건 자료의 문구 연결 및 표 정리
- [x] Unity 검증 및 문서 갱신

## 결과

- LOC-13, LOC-03, LOC-04, LOC-07 — Title, Intro, Investigation과 공통 프리팹의 고정 글을 Localize String Event로 연결했다. 코드가 갱신하는 글은 LocalizedString을 사용한다. CaseDay, IdentityCase와 FlagDefinitions에 날짜별 문구와 단서를 연결했다.
- LOC-10 — 현재 씬에서 읽지 않는 용어집과 예전 콘텐츠를 Game 표에서 정리했다. 기존 1,105개 중 672개를 제거하고 장비 표시와 시각 서식 등 6개를 추가했다.
- EDITOR-16, EDITOR-18, EDITOR-19, EDITOR-20, EDITOR-21, EDITOR-22, EDITOR-24, EDITOR-25 — DialogueSource 편집기, 자체 조회 및 씬 문구 편집 코드, 공유 대사 메타데이터를 제거했다. FxLineSource는 플래그 정의의 문구 참조를 읽는다. 기존 상담 재생기의 GameDataTable에는 현재 빌드 씬이 사용하는 문서가 없다.
- Unity 재컴파일과 git diff --check를 통과했다. 씬·프리팹·데이터의 문구 ID와 Game 표를 양방향 대조했다. Unity Play에서 타이틀, 첫 인트로 자막, 수사실의 언어 전환과 메신저를 확인했다. 수사실에서 비활성 오브젝트를 포함한 Localize String Event 136개의 문구와 출력 대상 연결을 확인했다.
- Game 표의 한국어 439개, 영어와 일본어 각 339개를 확인했다. 각 100개 미번역 항목은 Unity의 한국어 대체 설정을 적용했다. 세 Locale에서 각각 439개 항목이 조회되고 소지품 문구가 한국어로 대체되는 것을 확인했다.
- 양일 전체 진행과 모든 출동 성공·실패 분기, 플레이어 빌드는 확인하지 않았다.

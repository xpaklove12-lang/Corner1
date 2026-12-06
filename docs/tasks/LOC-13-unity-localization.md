# [개발중] 번역을 Unity Localization 패키지로 옮기기

대상: LOC-13, LOC-10, LOC-01, LOC-02, LOC-03, LOC-04, LOC-05, LOC-07, EDITOR-16 · 영역: [현지화](../specs/localization.md), [대사 파일](../specs/dialogue-editor.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

지금은 화면 글과 번역을 직접 만든 CSV(공용 문구, 씬 문구, 대사 파일)와 직접 만든 읽기 코드로 관리한다. 이것을 Unity가 제공하는 Localization 패키지로 바꾼다. 글과 번역은 패키지의 문구 표(String Table)에 두고, 언어 고르기와 화면 글 바꾸기도 패키지 기능을 쓴다. 플레이어가 보는 화면은 지금과 같다.

### 문구 표로 옮기기 (LOC-13)

화면에 나오는 글은 모두 Unity 문구 표에 있다. 한국어 원문, 영어, 일본어가 같은 key의 언어별 칸이다.

- 공용 문구(`Loc/UI.csv`)는 "UI" 표로, 씬 문구(`Loc/Scene.csv`)는 "Scene" 표로 옮긴다.
- 대사 파일(`Data/Dialogue/*.csv`)의 글 칸(대사, 상황 글, 선택지, 반응, 결말 뒤 글)은 파일마다 표 하나("Dialogue_Facility_Call" 등)로 옮긴다. 대사 파일에는 글 대신 그 글의 key만 남고, 순서·조건·이동 칸은 지금처럼 대사 파일에 있다.
- 파편 힌트 글(`Flags.csv`의 이름과 힌트)과 회상 대사(`Flashbacks.csv`)도 표로 옮긴다.
- 번역 용어집(`Loc/Glossary.csv`)도 "Glossary" 표로 옮긴다. 게임은 이 표를 읽지 않고, 번역할 때 같이 내려받아 참고한다.
- 옮긴 뒤 공용 문구, 씬 문구, 용어집 CSV는 파일째 지우고, 대사 파일·`Flags.csv`·`Flashbacks.csv`에서는 글 칸을 지운다. 같은 글이 두 곳에 남지 않는다.
- 대사 파일·`Flags.csv`·`Flashbacks.csv`는 글 없이 순서, 조건, 이동, 결말, 감정과 글 key만 담은 구조 파일로 남는다. Unity 문구 표는 글만 담을 수 있어서다.
- 여러 줄을 한 줄씩 넘기는 글(오프닝 독백 등)은 번호가 붙은 key 여러 개로 나눠 지금처럼 한 줄씩 나온다.

### 글 고치기와 번역 작업 (LOC-13)

글 작업은 "내려받고 올려넣기"로 한다. 프로젝트에 글을 담은 CSV는 남기지 않는다.

- 원문이나 번역을 고칠 때는 표를 패키지의 CSV 내보내기로 내려받아 구글 시트 등에서 고치고, 패키지의 CSV 가져오기로 다시 올려넣는다. 내려받은 CSV는 작업용 임시 파일이라 저장소에 넣지 않는다.
- 작은 고침은 Unity의 Localization Tables 창에서 바로 해도 된다.
- 대사 파일에서는 글이 보이지 않으므로, 대사를 쓸 때는 그 대사 표를 내려받거나 Tables 창을 같이 연다.
- 번역이 비어 있으면 한국어 원문이 나온다.

### 언어 고르기 (LOC-01, LOC-02)

- 지원 언어(한국어, 영어, 일본어)는 패키지의 언어 목록(Locale)으로 둔다.
- 시작 언어는 지금과 같은 순서다. 직접 고른 언어, 운영체제 언어, 대체 언어 순이다.
- 언어를 바꾸면 화면 글이 새 언어로 바뀌고, 대화 기록의 선택지와 장면 상황 글은 새 언어로 다시 그려진다. 반응, 대사, 필드 대화, 엔딩 줄은 기록에 남길 때의 언어 그대로다.

### 화면 글 연결 (LOC-03, LOC-04, LOC-07)

- 코드에 이름(key)으로 적혀 있던 문구는 모두 Inspector의 문구 칸(표와 key를 고르는 칸)으로 바꾼다. 제작자는 Inspector에서 표와 key를 골라 연결하고, 그 자리에서 한국어 원문을 보고 고칠 수 있다.
- 고정 라벨(재생, 닫기, 띵-동, 대화 기록 제목과 안내)은 패키지의 글 연결 컴포넌트로 바꾼다.
- 씬 인스펙터의 씬 문구 칸(회상 방 물건 글, 파편 예비 글 등)도 같은 문구 칸으로 바꾼다. key가 아닌 맨글이 남아 있는 칸은 이번에 표로 옮긴다.

### 이름과 조사 (LOC-05)

- 글 속 손님 이름과 대명사 채우기, 받침에 맞는 조사 붙이기(`{name|이/가}`)는 지금처럼 동작한다. 원문을 고치는 사람이 쓰는 표기도 그대로다.
- 인물 이름은 "UI" 표의 `name.` key로 번역한다.

## 확인 방법

- FacilityCall, FacilityEyeMaze, FacilityEnd를 처음부터 끝까지 Play해서 오프닝, 안내, 대사, 선택지, 반응, 상황 창, 파편 힌트, 대화 기록, 고정 라벨이 옮기기 전과 같은 한국어로 나온다.
- "UI" 표의 오프닝 첫 줄과 대사 표 한 줄에 시험용 영어를 넣고 언어를 영어로 바꾸면 그 줄만 영어로 나오고, 나머지는 한국어로 나온다. 확인 뒤 되돌린다.
- 저장된 언어를 지우고 시작하면 운영체제 언어(목록에 없으면 대체 언어)로 시작한다.
- "UI" 표를 CSV로 내려받아 영어 칸 하나를 고쳐 다시 올려넣으면 게임에 그 영어가 나온다. 대사 표도 같은 방법으로 한국어 한 줄을 고치면 게임에 고친 줄이 나온다.
- `Assets/Data/Loc/`에 글 CSV가 없고, 대사 파일·`Flags.csv`·`Flashbacks.csv`에 글 칸이 없다.
- 손님 이름이 들어간 문구에서 조사가 받침에 맞게 붙는다.
- Console에 없는 key 경고가 나오지 않는다.

## 범위 밖

- 번역 자체(영어, 일본어 글 채우기).
- 구글 시트와 직접 주고받는 연동. CSV 내보내기·가져오기만 쓴다.
- 언어별 폰트(LOC-06)와 기본 글꼴(LOC-12)은 지금 방식 그대로 둔다.
- 대사 진행 구조를 Unity 에셋으로 옮기는 일. 구조는 CSV로 남긴다.
- 플레이어용 언어 설정 화면.
- 대화 기록에 쌓인 반응·대사·필드 대화·엔딩 줄을 언어를 바꾼 뒤 새 언어로 다시 그리기. 이 줄들은 기록에 글자열로 남아, 바꾸려면 대화 진행 코드가 줄마다 key를 넘기게 고쳐야 한다. 지금은 게임 중 언어를 바꾸는 화면이 없어 따로 작업한다.
- 대사 순서·조건·결말 규칙(EDITOR-08, EDITOR-10, EDITOR-11)은 바꾸지 않는다.

## 함께 정리할 작업 문서

- LOC-08 대사 번역: 대사를 언어별로 보여 주는 일이 이 작업에 들어와 LOC-08 작업 문서는 지웠다.
- [LOC-11 화면 글 경로](LOC-11-keep-text-in-loc.md): 씬 문구 옮기기와 경로 검사의 바탕이 문구 표로 바뀐다. 이 작업 뒤에 표 기준으로 다시 쓴다.

## 어떻게 만드나

- 패키지: `com.unity.localization` 1.5.14 (Addressables가 함께 들어온다). 설정, 언어, 표는 `Assets/Data/Loc/`(`LocalizationSettings.asset`, `Locales/`, `Tables/`)에 둔다. Addressables 설정은 `Assets/AddressableAssetsData/`에 생긴다.
- 언어(Locale): ko, en, ja. 시작 언어는 Localization Settings의 선택기 순서로 정한다. PlayerPrefs 선택기(`EyeMaze.Language`), 운영체제 언어 선택기, 고정 언어 선택기(en) 순이다. 표는 모두 미리 읽기(preload)로 둬 글을 바로(동기) 가져온다.
- 문구 표(String Table Collection): `UI`, `Scene`, `Glossary`, `Flags`, `Flashbacks`, 대사 파일마다 `Dialogue_<파일 이름>`.
  - 여러 줄 key(`opening` 등)는 `opening.1`, `opening.2`처럼 번호를 붙이고, 줄 목록은 번호가 끊길 때까지 읽는다.
  - 대사 파일은 `text` 칸을 `key` 칸으로 바꾼다. key는 옮길 때 줄마다 만들어 적는다(`@wake.1`, `greet_check`, `greet_check.c1`, `greet_check.c1.r1`, `ending.truth.1`, `talk.<actor>.<id>.1`). 결말 첫 줄의 `situation`, `after` 글은 `<key>.situation`, `<key>.after` 항목으로 옮기고 칸을 지운다. `back` 칸은 `-`, `none` 같은 표시만 남기고 글이면 `<key>.back` 항목으로 옮긴다.
  - `Flags.csv`의 `title`, `text`는 `<id>.title`, `<id>.text` 항목으로 옮기고 칸을 지운다. `Flashbacks.csv`의 `text`도 `key` 칸으로 바꾼다.
- 코드
  - MonoBehaviour의 고정 문구는 `[SerializeField] LocalizedString` 칸으로 두고 기본값에 표와 key를 넣는다. 이미 씬에 있는 컴포넌트도 기본값으로 바로 동작하고, Inspector에서 표와 key를 고를 수 있다.
  - 일반 클래스(만남 진행 등)의 고정 문구는 코드 안의 `LocalizedString` 상수로 둔다.
  - key가 실행 중에 정해지는 글(층 이름, 인물 이름, 대사 줄, 파편 힌트)은 작은 도우미(`LocText`)가 표와 key로 가져온다. 항목이 없으면 정한 대체 글을 쓴다. 조사 붙이기(`{name|이/가}`)도 이 도우미에 둔다.
  - 대사 읽기(`DialogueScript`, `EndingScript`, `TalkScript`, `FlashbackScript`)는 글 대신 key를 보관하고 글을 읽을 때마다 현재 언어로 가져온다. 생각 줄 판정도 key로 한다.
  - 씬 문구 칸(`[SceneText]` 문자열)은 `LocalizedString` 칸으로 바꾼다. 옮기는 스크립트가 씬과 프리팹의 기존 값을 `Scene` 표 항목으로 만들어 연결한다. 그 뒤 `SceneText` 속성과 그리기 도구는 지운다.
  - `LocalizedLabel`은 패키지의 `LocalizeStringEvent`로 바꾼다. `Loc`, `Strings`와 `LocConfig`의 언어·시작 규칙은 지운다. `LocConfig`에는 언어별 폰트만 남긴다(LOC-06).
- 옮기기는 한 번 쓰는 에디터 스크립트를 `unity command script eval`로 돌리고, 스크립트는 저장소에 남기지 않는다.

## 할 일

- [x] 작업 문서 승인
- [x] 패키지 설치, Locale과 Localization Settings 만들기
- [x] UI, Scene, Glossary, Flags, Flashbacks, 대사 표 만들고 글 옮기기
- [x] 대사 파일, Flags.csv, Flashbacks.csv의 글 칸을 key로 바꾸기
- [x] 런타임 코드를 표 읽기로 바꾸기 (언어, 문구, 대사, 파편 힌트)
- [x] 씬 문구 칸과 고정 라벨을 씬·프리팹에서 옮기기
- [x] 옛 CSV, `Loc`, `Strings`, `SceneText` 지우기
- [x] 컴파일과 Console 확인, 씬 저장 diff 확인
- [x] 스펙(`localization.md`, `dialogue-editor.md`)과 `Data/README.md` 고치기
- [ ] 사용자 Play 확인 (확인 방법)

## 결과

Play 확인 뒤 `[완료]`로 바꾸고 `done/`으로 옮긴다. 지금까지 한 것:

- LOC-13: `LocText`, `Assets/Data/Loc/LocalizationSettings.asset`, `Assets/Data/Loc/Tables/`(표 8개, 글 440개와 씬 문구 18개). 옛 `Loc`, `Strings`, `SceneText`, `SceneTexts`, `SceneTextDrawer`, `LocalizedLabel`, `Loc/UI.csv`, `Loc/Scene.csv`, `Loc/Glossary.csv`를 지웠다.
- LOC-01, LOC-02: Localization Settings의 시작 언어 선택기(PlayerPrefs `EyeMaze.Language`, 운영체제 언어, en), en·ja는 ko로 대체. `GameSettings.SetLanguage`, `DialogueLogUI.OnLocaleChanged`.
- LOC-03, LOC-07: 코드에 key로 적혀 있던 문구를 MonoBehaviour는 `[SerializeField] LocalizedString` 칸으로, 일반 클래스는 `LocalizedString` 상수로 바꿨다. 씬 문구 칸(`ClientCase`, `MemoryFragment`, `Client`, `CallHologram`)은 `LocalizedString` 칸으로 바꾸고 씬 4개의 값을 `Scene` 표로 옮겼다.
- LOC-04: 프리팹 4개(`ConsultMonitor`, `DialogueLogCanvas`, `SituationWindow`, `CombineScreen`)의 고정 라벨 11개를 `LocalizeStringEvent`로 바꿨다.
- LOC-05: `LocText.Fill`, `LocText.Name`.
- LOC-10: `Glossary` 표.
- EDITOR-16: 대사 파일 `text` 칸을 `key` 칸으로 바꾸고 `situation`, `after` 칸을 지웠다. `DialogueScript`, `EndingScript`, `TalkScript`, `FlashbackScript`, `Flags`가 표에서 글을 읽는다.

확인한 것:
- 컴파일 오류 없음.
- 에디터에서 대사 파일 셋을 읽어 오류 없음, 선택지와 반응 글이 모두 표에서 나옴, 오프닝 6줄, 파편 이름, 이름·조사 채우기를 확인했다.
- 코드가 부르는 UI key 60개가 모두 표에 있다.
- 씬 4개와 프리팹 저장 diff에서 지워진 값은 옮긴 옛 문구 칸과 옛 라벨 컴포넌트뿐이다(FacilityEnd는 같은 덮어쓰기의 순서만 바뀜, CombineScreen은 코드에 없는 `_cluePanel` 칸이 빠짐).

- dev(c77b830)를 합쳤다. 씬 3개와 `ConsultMonitor` 프리팹은 텍스트 3-way 병합으로 양쪽을 합쳤고(빠진 스크립트 없음, 문구 칸 연결 확인), dev에서 바뀐 `Facility_Call.csv`, `Facility_Maze.csv`는 dev 글을 다시 표로 옮겼다.
- 에디트 모드처럼 언어를 아직 고르지 않았을 때도 문구 칸이 한국어를 쓰게 `LocText`가 원문 언어로 넘어간다.

확인하지 못한 것:
- Play 확인(확인 방법 전부).
- 빌드. Addressables 빌드가 필요하고, Addressables가 "OnlyHash" 묶음 이름 경고를 낸다.
- CSV 내려받기·올려넣기를 직접 해 보지 않았다.

남은 것:
- `ClientCase`의 Inspector 대체 글(`_introMessage`, `_idleSituation`, `_abyssMessage`, 결말 목록)과 `OpeningMonologue`의 Inspector 대사 줄, `Client`의 `_talkLines`·`_revealLine`, 디렉터의 안내 대체 글은 대사 파일이나 표가 없을 때 쓰는 대체 글이라 옮기지 않았다.

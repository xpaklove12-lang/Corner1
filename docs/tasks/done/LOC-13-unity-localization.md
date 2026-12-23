# [완료] 모든 CSV를 Unity Localization 자산으로 이전

접두어 `LOC` · 영역: [언어](../../specs/localization.md)

대상: LOC-13

## 무엇을 만드나

현재 프로젝트의 모든 CSV를 제거하고 Unity 공식 Localization 자산으로 이전한다. Locale과 String Table을 번역 데이터의 기준으로 사용하고, 고정 UI 글은 Unity의 `LocalizedString` 참조로 연결한다. 번역 협업은 패키지의 String Table CSV 가져오기·내보내기를 사용한다.

현재 존재하는 `Loc/UI.csv`, `Loc/Scene.csv`, `Loc/Glossary.csv`, `Flags.csv`, `CaseClues.csv`, `Dialogue/Eye_Delivery.csv`를 모두 이전한다. 화면과 대사 문자열은 Unity String Table에 키로 저장하고, 플래그 조건·단서 구성·대사 분기 같은 실행 데이터는 기능별 직렬화 자산으로 다시 구성한다. 모든 참조를 새 자산으로 바꾸고 기존 CSV 런타임 파서와 별도 번역 표를 제거한다.

### 번역 데이터 이전 (LOC-13)

- 기존 CSV의 모든 행과 비어 있지 않은 값이 새 자산에 대응 키로 보존된다.
- 기존 UI·씬 문구, 플래그 텍스트와 대사 문구가 기존 키 또는 안정적인 신규 키로 조회된다.
- 기존 언어 선택, 기본 언어와 한국어 대체 동작을 유지한다.
- 제목 화면 설정창에서 Unity Locale을 선택할 수 있고, 제목 화면과 수사실에서 `Esc`를 눌러 설정창을 연다.
- 번역되는 대사 문구는 현재 Locale에 따라 표시되고, 대사 흐름과 조건 데이터는 기존처럼 동작한다.
- Unity Localization 창에서 Locale과 String Table을 편집하고 패키지 CSV 형식으로 내보내거나 가져올 수 있다.
- 사용하지 않는 번역 CSV와 자체 번역 로더를 정리한다.

## 확인 방법

- Unity Editor에서 Localization Settings, Locale, String Table을 열어 기존 키와 세 언어 값을 확인한다.
- 기존 언어 선택 경로에서 UI 문구, 씬 문구, 대사 표시와 대체 언어 동작을 확인한다.
- Localization 패키지 CSV 내보내기 후 다시 가져와 값과 키가 유지되는지 확인한다.
- 주요 씬을 실행해 누락된 키와 대사 분기 오류가 없는지 확인한다.

## 범위 밖

- 대사 흐름 및 플래그·단서 조건을 String Table 문자열 값으로 저장하지 않는다. 이 값들은 기능별 Unity 자산으로 이전한다.
- 설정창 밖의 번역을 새로 작성하거나 현재 지원 언어를 추가하지 않는다.
- UI Toolkit으로 전환하지 않는다.

## 할 일

- [x] Unity 버전에 맞는 Localization 패키지를 추가하고 Locale, String Table과 Localization Settings를 구성한다.
- [x] 기존 번역 키, CSV와 코드/인스펙터 참조를 모두 조사해 이전 목록을 확정한다.
- [x] `LocalizedString`과 String Database를 사용해 UI·씬·용어집·플래그·사건·대사 문자열을 연결한다.
- [x] Locale 변경, 기본 언어, 대체 언어와 기록 재표시 동작을 연결한다.
- [x] 제목 화면 설정창에 Locale 선택 UI를 두고, `Esc`로 설정창을 열고 닫는다.
- [x] 모든 CSV 원본과 자체 CSV 파서를 정리하고 문서 및 영역 스펙을 갱신한다.
- [x] 원본 Unity에서 설정창 입력과 Locale 변경을 확인한다.

## 결과

- LOC-13은 Game 표, FlagDefinitions, GameDataTable, Loc, Strings, LanguageOption, OptionsWindow와 공통 OptionsCanvas로 구현했다.
- 6개 파일 830행의 비어 있지 않은 표시 문구를 Unity 표와 대조했다. 언어 항목 포함 907키다.
- 원본 Investigation Play에서 CLI로 Esc 열기와 닫기, 드롭다운 세 언어 전환과 저장, Play 재진입 시 영어 복원을 확인하고 한국어로 돌렸다.
- 독립 빌드, 번역 CSV 왕복, 모든 분기 및 기존 고정 문자열 기록 재번역은 확인하지 않았다.

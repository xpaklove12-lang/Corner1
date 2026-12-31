# 현지화

접두어 `LOC` · 다음 번호 `LOC-15`

플레이어가 자기 언어로 게임을 하고, 제작자는 원문을 고치듯 번역을 관리한다.

## 흐름

```mermaid
flowchart TD
    A[게임 시작] --> B{저장된 언어} -->|없음| C{운영체제 언어} -->|목록에 없음| D[대체 언어 LOC-01]
    B -->|있음| E[현재 언어]
    C -->|있음| E
    D --> E
    E --> F["UI 문구: 기능별 표의 언어 칸 LOC-03"]
    E --> G["사건 자료의 LocalizedString LOC-13"]
    E --> H[언어별 폰트 LOC-06]
    I[원문 수정] --> K[Localization Tables에서 기능별 표 편집]
```

한국어가 원문이다. 영어와 일본어 Locale에는 한국어를 대체 언어로 지정한다.

## 기능

### Unity Localization과 설정창 (LOC-13)

옵션 창 제목과 버튼, 음량 항목, 언어 선택 목록은 번역 초기화 성공 후에 현재 언어로 표시하고 언어 변경을 구독한다. 비활성화하면 대기와 구독을 해제한다.

제목 화면과 수사실에서 Esc로 공통 설정창을 열고 닫는다. 장비와 컴퓨터에서는 뒤로 가기가 우선이다. 인트로의 길게 눌러 건너뛰기는 유지한다.

- 언어 목록은 등록된 Locale을 따른다. 선택한 언어는 다음 실행에도 유지한다.
- 기능별 String Table에서 문구를 편집한다. 번역이 없으면 한국어를 사용한다.
- 표시 문구는 기능과 사건별 표에 저장한다. 사건 순서, 판정과 연출은 씬, 프리팹, 사건 자료의 설정을 따른다.

공통 문구는 Game, 타이틀과 옵션은 Title, 바탕 화면과 메일은 Desktop, 신원 조회와 판독은 Investigation, 출동은 Dispatch, 검안 정보는 Forensic에 둔다. 일차별 사건 자료와 대사는 Case01, Case02, Case03, Case04에 둔다. 여러 일차가 공유하는 기존 참조는 한 항목을 함께 사용한다.

Unity 시작과 포커스 복귀, 파일 임포트, 편집 모드 복귀 때 파일과 메타데이터의 해시를 Library 기록과 비교한다. 처음에는 전체를 읽고 이후 변경된 표만 다시 읽는다. 플레이 중이거나 저장하지 않은 표는 보류한다. 커밋 훅은 스테이징한 표를, CI는 체크아웃한 표를 검사한다. 모든 표에서 키와 번호는 고유해야 하며 한국어 원문이 필요하다. 새 표는 같은 폴더에 같은 이름 규칙으로 추가한다.

### 언어 목록과 시작 언어 (LOC-01)

한국어(원문), 영어, 일본어를 지원하고, 처음에는 알맞은 언어로 시작한다.

- 직접 고른 언어가 있으면 그 언어, 없으면 운영체제 언어, 그것도 없으면 대체 언어로 시작한다.
- 지원 언어별로 같은 구조의 표를 사용한다.

### 언어 바꾸기 (LOC-02)

언어를 바꾸면 화면 글이 새 언어로 바뀌고, 대화 기록도 새 언어로 다시 그려진다.

- 고정 글은 바로, 다른 글은 다음에 나오는 글부터 바뀐다.
- 수사 단말 메신저는 이미 받은 대화와 정해진 답장까지 현재 언어로 다시 표시한다(CASE-27).
- 대화 기록에 쌓인 선택지, 반응, 장면 설명, 회상 대사는 기록 창을 그릴 때 현재 언어 글을 쓴다. 필드 대화와 엔딩 줄은 대사 번역(LOC-08) 전까지 남길 때의 글 그대로다.
- 기록 속 손님 이름은 남길 때의 손님으로 고정된다. 나중에 다른 손님과 상담해도 바뀌지 않는다.

### 화면 문구 번역 (LOC-03)

화면에 직접 적힌 고정 문구와 코드가 바꾸는 동적 문구는 연결된 String Table의 현재 언어 값을 사용한다. 영어 또는 일본어 번역 칸이 비어 있으면 한국어 원문으로 대체된다.

- 타이틀, 설정, 인트로, 수사실과 단말(CASE-27)의 표시 문구를 같은 표에서 관리한다.
- 재단 시설 도면의 고정·해제, 일치 수, 회수물 대기 안내는 Investigation 표에서 관리한다. 사진별 설비명과 후보 기록은 렌즈 순서대로 Case01, Case02, Case04 표에 연결한다.
- 발신자 불명 대화와 검안은 사건별 표와 Forensic, Dispatch에서 편집한다. 조직도와 사인 문항, 퇴실과 사망 기록은 Game 표의 `foundation.chart`와 `foundation.exit`를 사용한다. 인사 조회에 등록된 12명은 사건별 표의 이름과 기록을 함께 쓴다. 언어를 바꾸면 현재 선택한 사람을 유지하고 명부를 다시 정렬한다.
- 단말의 비교와 복원 단추는 Desktop 표를 쓴다. “검안 정보”는 Forensic 표에서 사람마다 본문 하나를 번역한다. 언어를 바꾸면 열어 둔 기록과 신원 확인 창의 단서가 함께 바뀌고, 사건 번호와 항목 순서는 유지된다.
- 어순이 언어마다 다른 문장(선택지 번호, 상호작용 안내)은 칸이 있는 한 문장으로 쓴다.

### 고정 라벨 (LOC-04)

씬과 프리팹의 고정 라벨은 Localize String Event에서 TMP의 text에 연결한다. 언어 변경 시 또는 다시 열 때 선택한 언어로 표시한다.

### 이름과 조사 (LOC-05)

문구 속 손님 이름과 대명사를 지금 손님으로 채우고, 받침에 맞는 조사를 붙인다.

- 화면에 보이는 인물 이름도 언어에 맞게 바뀐다.

### 언어별 폰트 (LOC-06)

씬과 프리팹에 지정된 글꼴을 사용한다. 기본 글꼴에 없는 일본어 글자는 BIZ UDMincho로 표시한다.

### 씬 문구 번역 (LOC-07)

씬과 프리팹, 날짜별 사건과 신원 자료에서 LocalizedString으로 해당 표의 항목을 선택한다. 문구는 Window > Asset Management > Localization Tables의 해당 표 또는 [Text 편집기](dialogue-editor.md)에서 고친다.

- 타이틀과 인트로, 수사실에서 참조하는 문구를 관리한다. 조건에 따라 열리는 파일과 둘째 날 자료도 포함한다.
- 사건 날짜와 시각(CASE-32), 사건 번호, 인원수는 해당 언어의 서식에 넣는다. 사건 대사와 기록에서 `[date]`는 날짜, `[time]`은 해당 단계의 시각으로 바뀐다. 지도 좌표와 판정용 식별자는 번역하지 않는다.

### 번역 검사 없음 (LOC-09)

번역은 Unity Localization Tables 창에서 각 표의 CSV를 내보내고 가져온다. 번역 내용의 적절성은 직접 확인한다.

- `{…}` 칸이 원문과 다르거나 글자 수가 넘치는지는 바꿔 넣을 때 직접 확인한다.

## 레거시

### 번역 용어집 (LOC-10)

게임에서 사용하지 않는 용어집 행은 Game 표에서 제외했다.

### 기본 글꼴 KoPub바탕 (LOC-12)

KoPub바탕 글꼴 파일을 게임에서 뺐다. 게임 이름, 첫 화면 버튼, 크레딧 글은 조선굵은명조(`CaseBody`)로 나온다.

---

## 자세히

<details>
<summary>개발자용: 고칠 때 볼 것 (주의, 하지 않는 것, 구성, 코드 단서, 메모)</summary>

### 코드 단서

기능을 고칠 때 먼저 볼 곳이다.

| 기능 | 찾을 곳 |
|---|---|
| LOC-13 | LocalizationRefresh, Tools/check-localization.ps1, LanguageOption, OptionsWindow, Assets/Localization/Settings.asset |
| LOC-01 | `Loc.Init` |
| LOC-02 | `Loc.SetLanguage`, `DialogueLog.Add`, `DialogueLogUI` |
| LOC-03 | DialogueTables, CaseMessenger, DesktopComparison.RefreshLabel, CaseNotepad.Read, FoundationChart.Refresh, FoundationExit.ReconstructIncident |
| LOC-04 | LocalizeStringEvent, TMP_Text.text |
| LOC-05 | ClientSession.Fill, IdentityCase.NameOf |
| LOC-06 | 씬과 프리팹의 TMP 글꼴 |
| LOC-07 | CaseDay, IdentityCase, FlagDefinitions, CaseNumberLabel |
| LOC-09 | Localization Tables |

### 메모

- 대화 기록의 필드 대화 줄과 엔딩 줄은 `LOC-08` 전까지 글자열로 남는다. 지금은 대사에 번역이 없어 화면 차이는 없다.

</details>

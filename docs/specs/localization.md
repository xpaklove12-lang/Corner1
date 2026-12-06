# 현지화

접두어 `LOC` · 다음 번호 `LOC-14`

플레이어가 자기 언어로 게임을 하고, 제작자는 원문을 고치듯 번역을 관리한다.

## 흐름

```mermaid
flowchart TD
    A[게임 시작] --> B{저장된 언어} -->|없음| C{운영체제 언어} -->|목록에 없음| D[대체 언어 LOC-01]
    B -->|있음| E[현재 언어]
    C -->|있음| E
    D --> E
    E --> F["화면 문구: UI·Scene 문구 표 LOC-03"]
    E --> G["대사: 대사 문구 표 LOC-13"]
    E --> H[언어별 폰트 LOC-06]
    I[원문·번역 수정] --> K["문구 표를 CSV로 내려받아 고친 뒤 올려넣기 LOC-13"]
```

화면에 나오는 글은 모두 Unity 문구 표(Localization 패키지)에 있다. 원문은 한국어이고, 번역이 비어 있으면 원문을 쓴다. 대사 파일에는 글 대신 key만 있어 번역과 key로 짝을 맞춘다.

## 기능

### 언어 목록과 시작 언어 (LOC-01)

한국어(원문), 영어, 일본어를 지원하고, 처음에는 알맞은 언어로 시작한다.

- 직접 고른 언어가 있으면 그 언어, 없으면 운영체제 언어, 그것도 없으면 대체 언어(영어)로 시작한다.
- 언어를 더할 때는 Localization Settings에 언어를 더하면 문구 표마다 그 언어 칸이 생긴다.

### 언어 바꾸기 (LOC-02)

언어를 바꾸면 화면 글이 새 언어로 바뀌고, 고른 언어는 다음 실행에도 남는다.

- 고정 라벨은 바로, 다른 글은 다음에 그릴 때부터 바뀐다.
- 대화 기록에 쌓인 선택지와 장면 상황 글은 기록 창을 그릴 때 현재 언어 글을 쓴다. 반응, 대사, 필드 대화, 엔딩 줄은 남길 때의 글 그대로다.
- 기록 속 손님 이름은 남길 때의 손님으로 고정된다. 나중에 다른 손님과 상담해도 바뀌지 않는다.

### 화면 문구 번역 (LOC-03)

화면에 나오는 문구는 공용 문구 표(UI)의 현재 언어 글을 쓰고, 없으면 한국어를 쓴다.

- 코드가 쓰는 문구는 Inspector의 문구 칸이나 코드의 문구 상수로 표와 key를 가리킨다. Inspector에서 다른 key를 골라 연결할 수 있다.
- 어순이 언어마다 다른 문장(선택지 번호, 상호작용 안내)은 칸이 있는 한 문장으로 쓴다.

### 고정 라벨 (LOC-04)

코드가 글을 넣지 않는 고정 라벨(재생, 닫기, 띵-동, 대화 기록 제목과 안내, 기록 화면 안내 등)도 언어를 따라 바로 바뀐다.

### 이름과 조사 (LOC-05)

문구 속 손님 이름과 대명사를 지금 손님으로 채우고, 받침에 맞는 조사를 붙인다.

- 화면에 보이는 인물 이름도 언어에 맞게 바뀐다.

### 언어별 폰트 (LOC-06)

언어에 폰트가 정해져 있으면 화면 글이 모두 그 폰트로 그려지고, 없으면 기본 폰트(KoPub바탕, LOC-12)를 쓴다.

### 씬 문구 번역 (LOC-07)

씬 인스펙터에 연결한 화면 문구(파편 예비 글, NPC 재대화, 앉은 뒤 첫마디, 호출 단말 글)도 언어에 맞게 보여 준다.

- 씬 문구는 씬 문구 표(Scene)에 있고, 인스펙터의 문구 칸이 그 항목을 가리킨다. 같은 글은 항목 하나를 같이 쓴다.
- 인스펙터의 문구 칸에서 언어별 글을 보고 바로 고칠 수 있다.

### 번역 검사 없음 (LOC-09)

번역을 검사하는 에디터 도구는 없다(EDITOR-15).

- `{…}` 칸이 원문과 다르거나 글자 수가 넘치는지는 올려넣을 때 직접 확인한다.

### 번역 용어집 (LOC-10)

인물 이름과 고유 용어(파편, 심연, 동공 등)의 정해진 번역을 용어집 표에 둔다. 번역할 때 참고하는 표이고 게임은 읽지 않는다.

- 번역 칸은 번역하는 사람이 처음 정할 때 채운다.

### 기본 글꼴 KoPub바탕 (LOC-12)

빌드 씬과 대화 기록 창의 화면 글이 모두 KoPub바탕으로 그려진다.

- 28px 이상인 글은 Medium, 26px 이하인 작은 글은 Bold다. 바탕체 획이 가늘어 작은 글이 흐려지지 않게 한다.
- 글자 크기와 여러 줄 글의 높이는 도트 글꼴(갈무리11) 때와 같다. 폭은 대부분 더 좁고, 넓어진 글(만남 대화의 상황 글 등)도 2px 안쪽이라 글 상자 밖으로 넘치지 않는다.
- 만남 대화 칸은 질문 위·아래에 여백이 있고, 두 줄 질문과 선택지 네 개가 겹치지 않고 함께 들어간다.

### 문구 표와 내려받고 올려넣기 (LOC-13)

화면에 나오는 글은 모두 Unity 문구 표에 있고, 제작자는 표를 CSV로 내려받아 고친 뒤 다시 올려넣는다.

- 표는 공용 문구(UI), 씬 문구(Scene), 파편 이름과 힌트(Flags), 회상 대사(Flashbacks), 대사 파일마다 대사 표(Dialogue_파일 이름), 용어집(Glossary)이다. 프로젝트에 글을 담은 CSV는 없다.
- 대사, 상황 글, 선택지, 반응, 결말 글도 현재 언어로 나온다. 대사 파일에는 순서·조건·이동과 글의 key만 있다.
- 한 줄씩 넘기는 글(오프닝 독백 등)은 번호를 붙인 key로 나눠 둔다.
- 작은 고침은 Localization Tables 창에서 바로 해도 된다.

---

## 자세히

<details>
<summary>개발자용: 고칠 때 볼 것 (주의, 하지 않는 것, 구성, 코드 단서, 메모)</summary>

### 주의

- `LOC-13` 문구 표는 모두 미리 읽기(Preload)로 두고 Localization Settings의 동기 초기화를 켜 둔다. 글을 그 자리에서 바로 가져오므로 둘 중 하나를 끄면 첫 화면 글이 비거나 멈출 수 있다.
- `LOC-13` `Import > CSV...`는 파일에 없는 항목을 지운다. 표 일부만 올릴 때는 `CSV(Merge)...`를 쓴다.
- `LOC-13` 대사 파일의 key는 한 번 정하면 바꾸지 않는다. 바꾸면 그 줄의 번역이 끊긴다.
- `LOC-03` 코드가 key 이름으로 부르는 항목(`msg.`, `ui.`, `hint.`, `holo.`, `name.`, `pron.`, `layer.`, `gate.`)은 이름을 바꾸지 않는다. Inspector 문구 칸은 key가 아니라 항목 번호로 연결돼 이름을 바꿔도 따라간다.
- `LOC-07` 씬 문구 칸에 새 글을 넣을 때는 Scene 표에 항목을 더하고 칸에서 그 항목을 고른다. 인스펙터에 원문을 직접 적는 칸은 없다.

### 하지 않는 것

- 구글 시트와 직접 주고받지 않는다. CSV 내려받기·올려넣기만 쓴다.
- 플레이어용 언어 설정 화면은 아직 없다.

### 구성

- `Assets/Data/Loc/LocalizationSettings.asset`: 언어 목록, 원문 언어 ko, 시작 언어 선택기(PlayerPrefs `EyeMaze.Language` → 운영체제 언어 → en), en·ja는 ko로 대체, 문자열 표 대체 켬, 동기 초기화.
- `Assets/Data/Loc/Locales/`: ko, en, ja 언어 에셋. `Assets/Data/Loc/Tables/`: 문구 표. `Assets/AddressableAssetsData/`: 패키지가 만든 Addressables 설정.
- `Assets/Data/Loc/LocConfig.asset`: 언어별 폰트. `GameSettings` 프리팹이 연결한다.

### 코드 단서

기능을 고칠 때 먼저 볼 곳이다.

| 기능 | 찾을 곳 |
|---|---|
| LOC-01 | `LocalizationSettings.asset`, `LocText.Language` |
| LOC-02 | `GameSettings.SetLanguage`, `DialogueLog.Add`, `DialogueLogUI.OnLocaleChanged` |
| LOC-03 | `LocText.Get`, `LocText.GetOr`, UI 표 |
| LOC-04 | ConsultMonitor, DialogueLogCanvas, SituationWindow, CombineScreen 프리팹에 붙인 Localize String Event. 코드는 없다 |
| LOC-05 | `LocText.Fill`, `LocText.Name` |
| LOC-06 | `GameSettings.ApplyFonts`, `LocConfig` |
| LOC-07 | Scene 표, `MemoryFragment.Title`, `Client.LineAfterResolved`, `CallHologram` |
| LOC-09 | 없음 |
| LOC-10 | Glossary 표 |
| LOC-12 | 빌드 씬과 DialogueLogCanvas 프리팹에 저장된 글꼴 값. 코드는 없다 |
| LOC-13 | `LocText.TryGet`, `LocText.Lines`, `DialogueScript.Parse`, `EndingScript.Parse`, `Flags.TitleOf` |

### 메모

- 대화 기록의 반응·대사·필드 대화·엔딩 줄은 남길 때 글자열로 쌓여 언어를 바꿔도 다시 그려지지 않는다. 바꾸려면 대화 진행 코드가 줄마다 표와 key를 넘겨야 한다.
- 미결: 처음 내보낼 언어, 중국어(간체·번체) 여부, Steam 언어 설정 반영, 플레이어용 언어 설정 화면 시기.
- 빌드에는 Addressables 빌드가 필요하다. Addressables가 묶음 이름 방식(OnlyHash) 경고를 낸다. 빌드는 아직 확인하지 못함.
- 실행 중 프리팹으로 글 상자를 만들면 그 자리에서 `LOC-06` 폰트를 입혀야 한다.
- 새 uGUI `Text`는 KoPub바탕으로 만든다. 28px 이상은 `KoPub Batang Medium`, 26px 이하는 `KoPub Batang Bold`, 줄 간격은 도트 글꼴 때 값의 1.212배(1.15 → 1.39)다. TMP 글은 `KoPub Batang Medium SDF`를 쓴다.
- 예외로 만남 대화 칸의 `반응` 글(`만남 UI/대화 칸/속지/반응`)은 위아래 여백에 맞춰 줄 간격이 1.25다(`FacilityCall`, `FacilityEyeMaze`, `FacilityEnd`).
- 언어별 글꼴(`LocConfig`)은 모두 비어 있어 `GameSettings.ApplyFonts`가 씬에 저장된 KoPub바탕을 그대로 둔다.
- 대사 파일, 파편, 디렉터에 표가 없을 때 쓰는 Inspector 대체 글(`ClientCase`의 소개·대기·심연 글과 결말 목록, `OpeningMonologue`의 대사 줄, `Client`의 대화 줄)은 표로 옮기지 않았다.
- KoPub 글꼴 약관은 배포할 때 약관 안내를 요구한다. 출시 전에 크레딧이나 동봉 문서에 넣는다.

</details>

# [완료] 대사 파일을 게임 순서대로 읽히게 정리하기

대상: EDITOR-16, EDITOR-17 · 영역: [대사 파일](../../specs/dialogue-editor.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

12-02 사용자 요청. 대사 CSV를 열어 봐도 대사를 고치기 어렵다. 인사가 `ending` 줄로 파일 맨 아래에 있고, 선택지 하나의 반응 여러 줄이 한 칸에 `\n`으로 붙어 있으며, 칸이 18개나 된다. 기상 독백이나 호출 단말 문장은 CSV에 없고 씬에 들어 있다. CSV는 유지하되, 위에서 아래로 읽으면 게임에서 나오는 순서대로 대사가 보이게 바꾼다. 게임에서 보이는 글과 흐름은 바뀌지 않는다.

### 줄의 종류를 역할대로 나누기 (EDITOR-16)

첫 칸(`section`)이 그 줄이 무엇인지 말한다.

| 첫 칸 | 뜻 | 지금 |
|---|---|---|
| `line` | 정해진 순간에 한 번 나오는 글. 인사(`@greet`), 미로 첫 문구(`@intro`), 기다릴 때(`@idle`), 심연(`@abyss`), 미로 첫마디(`@gaze`), 기상 독백(`@wake`), 호출 서술(`@call`) | `ending` 줄 |
| `scene` | 대화 장면의 시작. 칸에 그 장면의 상황 글을 쓴다 | `dialogue` 줄의 situation 칸 |
| `choice` | 주인공이 고르는 선택지 한 줄 | `dialogue` 줄의 text 칸 |
| `reply` | 바로 위 선택지를 고른 뒤 나오는 반응 한 줄. 여러 줄이면 `reply`를 여러 줄 쓴다 | `response` 칸 안의 `\n` |
| `ending` | 상담 결말 | `ending` 줄 중 `@`가 아닌 것 |
| `talk` | 필드에서 말을 걸었을 때의 대사 | 그대로 |

- 반응 한 줄이 CSV 한 줄이다. 칸 안에 `\n`을 쓰지 않는다.
- 파일은 게임 순서로 둔다: 기상 독백 → 호출 → 인사 → 장면과 선택지 → 결말. 게임은 줄 순서가 아니라 id와 `goto`로 흐름을 정하므로, 순서는 읽기 위한 것이다. 다만 `reply`는 바로 위 `choice`에 붙는다.
- 쓰지 않는 칸은 오른쪽으로 보낸다. 대사를 고칠 때 보는 칸(`section`, `id`, `text`, `goto`)이 왼쪽 네 칸이다.
- 한 사람만 나오는 파일은 `actor` 칸을 없앤다. `actor`는 필드 대사(`talk`)에서 여러 인물을 나눌 때만 쓴다.

예시 (나디아 호출 장면 일부):

```
section,id,text,goto,need,set,...,memo
line,@greet,신호음이 멎고 얼마 지나지 않아 문이 열린다.
line,@greet,들어온 건 한 소녀다. 관리자라기엔 너무 어려 보인다.
line,@greet,"""…정말 깨어나 계시네요."""
scene,start,나디아가 내 대답을 기다린다. 무릎 위의 손가락은 아직 멈추지 않는다.
choice,start,그 관리자가 누군지 모르세요?,arm
reply,,"""네, 몰라요. 저희끼리는 통신으로만 연락하거든요."""
reply,,"""아, 저는 아니에요. 보시다시피 멀쩡하잖아요."""
reply,,그녀가 웃는다. 그을린 팔을 소매로 덮으면서.
choice,start,"회로 오류라는 게, 어떤 상태예요?",arm
reply,,...
scene,arm,나디아가 소매를 끌어내린다. 그래도 그을린 자국은 다 가려지지 않는다.
...
```

바꾸는 파일은 `Dialogue/` 폴더의 대사 CSV 일곱 개 전부다. 글자는 한 글자도 바꾸지 않고 자리만 옮긴다.

### 씬에 있던 대사를 대사 파일로 (EDITOR-17)

FacilityCall 씬의 글 두 가지를 `Facility_Call.csv`로 옮긴다. 씬의 컴포넌트는 대사 파일에서 글을 읽는다.

- 기상 독백("…차갑다." 부터 "관리자라면 무슨 일인지 알고 있을 것이다."까지) → `line,@wake` 줄
- 호출 단말을 눌렀을 때의 서술("(호출 단말을 누른다. 짧은 신호음이 복도 끝까지 퍼져 나간다.)") → `line,@call` 줄
- 홀로그램의 관리자 이름과 "호출", "(신호 없음)"은 대사가 아니라 화면 글이므로 씬에 그대로 둔다.
- 대사 파일을 연결하지 않은 씬(상담소 오프닝 등)은 지금처럼 인스펙터와 `Loc/UI.csv`의 글을 쓴다.

## 확인 방법

- 일곱 개 파일 모두 바꾸기 전과 후에 게임이 읽은 장면, 선택지, 반응 줄, 결말, 문구가 같다(변환 비교로 확인).
- FacilityCall을 Play하면 기상 독백, 호출 서술, 인사, 선택지, 미로 진입이 지금과 같은 글로 나온다.
- FacilityEyeMaze의 조합 질문, 문 대화, 빨간 문 질문, FacilityEnd의 고백과 호출 단말 고치기가 지금과 같다.
- NavigatorTest와 은재 상담(필드 대사 포함)이 지금과 같다.
- Console에 대사 파일 오류가 없다.

## 범위 밖

- 대사 내용 수정. 이번에는 자리만 옮긴다.
- 대사 번역(LOC-08). 지금 대사 CSV에는 번역 칸이 없고, 이번 정리 뒤에 따로 정한다. 다만 호출 서술은 지금 씬 문구 번역(`Loc/Scene.csv`)을 거치는데, 옮긴 뒤에는 다른 대사처럼 번역 없이 나온다. 지금 번역 칸이 비어 있어 보이는 글은 바뀌지 않는다.
- `Flags.csv` 파편 글, `Loc/UI.csv` 공용 문구, 다른 씬의 인스펙터 글.
- `Data/README.md` 밖의 기획 문서(`docs/story/DialogueInventory.md`) 갱신.

## 어떻게 만드나

승인 뒤 쓴다.

- 읽는 코드: `Csv.cs`에 새 section 이름을 두고, `DialogueScript.Parse`가 `scene`/`choice`/`reply` 줄을 읽어 지금과 같은 `Node`, `Choice`(반응은 `reply` 줄을 줄바꿈으로 이은 글)를 만든다. `EndingScript.Parse`는 `line` 줄을 문구로, `ending` 줄을 결말로 읽고 `@wake`, `@call`을 받는다. 게임 실행 쪽(디렉터, 흐름)은 바꾸지 않는다.
- `reply`가 `choice` 없이 나오거나 `scene` 없이 `choice`가 나오면 줄 번호와 함께 오류를 낸다. 옛 형식(`dialogue` 줄, `response` 칸, `@`로 시작하는 `ending` 줄)은 읽지 않고 오류로 알린다. 파일을 한 번에 다 바꾸므로 두 형식을 함께 두지 않는다.
- 변환은 일회용 스크립트로 한다(저장소에 넣지 않음). 같은 스크립트로 옛 파일과 새 파일을 각각 읽어 장면, 선택지, 반응, 결말이 같은지 비교한다.
- `OpeningMonologue`, `DeskCallTerminal`에 대사 파일 칸을 두고, 연결돼 있으면 `@wake`, `@call` 글을 쓴다. 비어 있으면 지금처럼 인스펙터 글을 쓴다. FacilityCall 씬에서 두 컴포넌트에 `Facility_Call.csv`를 연결하고, 씬에 남은 독백 줄과 호출 서술은 비운다. 글이 두 곳에 있으면 어느 쪽을 고쳐야 하는지 헷갈리기 때문이다.
- `Data/README.md`의 대사 CSV 설명을 새 형식으로 바꾼다.
- 진행 중인 DLG-45, 46, 47이 같은 CSV를 고치고 있으므로, 그 변경을 먼저 커밋한 뒤 변환한다.

## 할 일

- [x] 사용자 승인 ("EDITOR-16 승인할게, DLG 변경 먼저 커밋하고 진행해줘")
- [x] DLG-45, 46, 47 변경 커밋 (사용자가 805573f로 이미 커밋함)
- [x] `Csv`, `DialogueScript`, `EndingScript` 새 형식 읽기
- [x] 대사 CSV 일곱 개 변환과 전후 비교
- [x] `OpeningMonologue`, `DeskCallTerminal` 대사 파일 연결, FacilityCall 씬 연결
- [x] `Data/README.md` 갱신
- [x] Play 확인: FacilityCall, FacilityEyeMaze, FacilityEnd, NavigatorTest, 은재 상담 (사용자)
- [x] 영역 스펙 반영, 작업 문서 완료

## 결과

- EDITOR-16: `Csv`에 `line`, `scene`, `choice`, `reply` section을 두고, `DialogueScript.Parse`(`ReadScene`, `ReadChoice`, `AddReply`)와 `EndingScript.Parse`가 새 형식을 읽는다. 대사 CSV 일곱 개를 일회용 스크립트로 변환했다. 파일마다 쓰지 않는 칸은 뺐다(FacilityCall 18칸 → 8칸).
- EDITOR-17: `OpeningMonologue`, `DeskCallTerminal`에 `_dialogueCsv`를 두고 `@wake`, `@call` 줄을 읽는다. FacilityCall 씬에서 `Facility_Call.csv`를 연결하고 씬의 독백 줄과 호출 서술을 비웠다.
- `Data/README.md`의 대사 파일 설명을 새 형식으로 바꿨다.

확인한 것

- 일곱 개 파일 모두 변환 전후를 읽은 장면, 선택지, 반응 줄, 조건, 결말, 문구, 필드 대사가 같다(게임 읽기 규칙을 따라 만든 비교 스크립트).
- `Assembly-CSharp`를 dotnet으로 빌드해 컴파일 오류가 없다.
- 사용자가 Play로 확인했다("Play 확인했어").

확인하지 못한 것

- 다른 브랜치에서 옛 형식으로 고친 대사 CSV가 병합되면 오류가 난다. 병합할 때 새 형식으로 옮겨야 한다.
- 호출 서술은 이제 씬 문구 번역(`Loc/Scene.csv`)을 거치지 않는다. 대사 번역(LOC-08)에서 함께 정한다.

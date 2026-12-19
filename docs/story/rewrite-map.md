# 이야기 다시 쓰기 지도

이야기를 새로 쓸 때 지금 게임에 이야기가 들어 있는 곳과, 함께 바꿔야 하는 것끼리의 연결을 모았다. 2026-12-19 기준(story-new 브랜치)이다. 관련 스펙: `HOLO-20`~`HOLO-27`, `EDITOR-01`.

## 1. 지금 게임 흐름

빌드 순서: Title → Intro → PracticeEye → EyeDelivery → CounselorRoom

| 씬 | 이야기 |
|---|---|
| Intro | 낡은 TV의 연합국 승리 연설(자막 `intro.speech.1`~`9`)이 이어지는 동안 불타는 건물, 시신이 가득한 불타는 복도, 큰 집무실의 책상 앞에 앉은 사람이 권총을 머리에 겨누고 당긴다. 누구인지는 드러나지 않는다. 끝나면 EyeDelivery로 간다 |
| PracticeEye | 나디아가 임시로 만든 눈으로 하는 연습 (`practice_sample`) |
| EyeDelivery | 나디아 장면 1~3, 새 이야기의 눈 1~3(루치아, 요른, 일란)와 눈 4~7(이고르, 스벤, 비앙카, 나엘), 네 이름을 찾은 뒤의 나디아 |
| CounselorRoom | 빈 상담실(오브젝트 몇 개뿐) |
| 실험 씬 VoiceExtract, EntryLog, LastMessage | 눈 4~7 음성, 눈 8~10 출입기록, 눈 11~13 마지막 메시지. 글은 임시 |

옛 이야기(우주선 관리자 넷, 설비관리자 상담)의 Facility 씬 넷과 EyeMazeTest, MazeDive, EyeMaze_AddLevel, 그 대사와 `fac_` 조각, 모니터의 관리자 기록, 깊이 미로(눈 속 미로, 문, 파편) 코드는 OPEN-16에서 지웠다. 대화 디렉터는 대화와 엔딩만 맡는다.

## 2. 이야기가 들어 있는 곳

### 설정 문서 (`docs/story/`)
- `world.md`: 세계관(기계눈, 마음의 조각, 어비스시커), 나디아, 이번 사건, 정하지 않은 것
- `scene-01-nadia.md`, `scene-02-new-eye.md`, `scene-03-voice-module.md`: 나디아 장면 대사 원고

### 대사 (`Assets/Data/DialogueSource/*.md` → 대사 편집기 "게임에 반영" → `Assets/Data/Dialogue/*.csv`)
- `Eye_Delivery.md`: `@greet`, `practice`, 엔딩 `practiced` `arrived` `new_eye` `voice_module` `voices_found`. 장면 1~3 원고, `eyes-04-07.md`와 같은 내용
- `Flags.md`: `Flags.csv`의 원본(조각 이름과 힌트 글)
- `UI.md`: 화면 문구와 시스템 메시지. 이야기와 거의 무관(깊이 미로의 문 문구는 OPEN-16에서 지움)
- CSV를 직접 고치면 다음 반영 때 덮어써진다. Markdown을 고친다.

### 조각 (`Assets/Data/Flags.csv`, 원본 `Flags.md`)

| 묶음 | 플래그 | 쓰는 곳 |
|---|---|---|
| 교보재 | `practice_sample` | PracticeEye |
| eye01~04 | `eye01_*` 4, `eye02_*` 2, `eye03_*` 2, `eye04_*` 3 | EyeDelivery, IrisStroke |
| 눈 4~7 (명단 없음) | `voice01_`~`voice04_` 각 2 | VoiceExtract, EyeDelivery |
| 눈 8~10 | `entry01_`~`entry03_` 각 2 | EntryLog |
| 눈 11~13 | `msg01_`~`msg03_` 각 2 | LastMessage |

조각 이름은 한두 단어로 짧게 쓴다.

### 눈의 주인과 명단
- `Assets/Data/PassengerManifest.asset`: 미귀환자 명단 28명(이름, 나이, 직업, 국적, 주 사용 손, 신체 특징, 신청인, 비고). 원고는 `missing-persons.md`다. 판독기 명단 검색과 기록부가 읽는다.
- 씬의 정답 이름(`_owner`): EyeDelivery, VoiceExtract에 따로 들어 있다.
- `Assets/Data/EyeLedger.asset`: 기록부 20칸(id, 주인, 사연, 조각→항목 연결). 사연은 아직 비어 있다.
- 명단에 없는 10명(이고르, 스벤, 비앙카, 나엘과 옛 이야기의 리아~카이)은 명단 정보가 없다.

### 씬 문구 (`Assets/Data/Loc/Scene.csv`)
- `scene.eyereader.*`: 판독기 화면, 명단 항목 이름과 값(국적, 주 사용 손, 신체 특징, 신청인). 값 목록은 명단을 바꾸면 같이 본다.
- `scene.voicerecord.eye1~4.*`, `clue1~4`: 눈 4~7의 말과 단서. 원고는 `eyes-04-07.md`
- `scene.entrylog.*`: 구역, 문, 출입기록 단서 (임시)
- `scene.lastmessage.rec01~10`, `relation_*`, `clue*`: 마지막 메시지 (임시)
- `scene.eyeledger.*`, `scene.titlescreen.*`, `scene.returntotitle.*`: 화면 문구. 이야기와 무관
- 출입기록과 메시지의 시간, 보낸 사람 같은 기록 자료 일부는 씬 컴포넌트 값에 들어 있다.

### 기타
- 상담 기록 모니터(`ConsultMonitor`)는 사람 목록이 비어 있다. 모니터 상담 메뉴얼 글(`UI.csv`의 `holo.manual_body`)은 옛 설정(상담사, 관리자) 그대로다.
- `Assets/Data/Flashbacks.csv`: 머리줄만 있고 비어 있다.
- `Assets/Data/Loc/Glossary.csv`: 용어 번역
- 코드 기본값: `ClientTalk._clientName = "나디아"`.

## 3. 같이 바꿔야 하는 것

- **주인 이름:** 명단(`PassengerManifest`), 씬의 정답 `_owner`, 기록부 `_owner`, 그 눈의 대사와 단서 문구.
- **조각:** `Flags.md`(→ `Flags.csv`), 기록부 `_reveals`, 그 조각을 쓰는 대사의 `need`·`set`. 플래그 id를 바꾸면 씬 쪽도 바꿔야 한다. 이름과 글만 바꾸면 `Flags.md`만 고치면 된다.
- **나디아 장면:** `docs/story/scene-0N-*.md`와 `Eye_Delivery.md`를 같이 고친다.
- **연합국 자료:** 원고 `allied-nations.md`와 `Scene.csv`의 `scene.alliedarchive.*`.
- **명단 항목 값**(국적, 신체 특징 등): `Scene.csv`의 `scene.eyereader.*` 값 목록과 명단 데이터.
- **눈 개수와 순서:** 기록부 20칸, 씬 소켓의 `_ledgerId`, 판독기에 넣는 순서.

## 4. 새로 쓸 때 정할 것

`world.md`의 "아직 정하지 않은 것"에 더해:
- 상담 기록 모니터를 새 이야기에서 어떻게 쓸지(지금은 빈 목록)
- 실험 씬(음성, 출입기록, 마지막 메시지)의 눈 1~13 인물을 새 이야기에서도 쓸지
- 20명의 이름과 명단 포함 여부(명단에 넣으면 검색 후보가 늘어난다)
- 눈마다 판독 방식(미로, 음성, 출입기록, 메시지)과 조각

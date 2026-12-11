# 스펙 목록

작업 절차와 쓰는 법은 [`../CONTRIBUTING.md`](../CONTRIBUTING.md), 양식은 [`_TEMPLATE.md`](_TEMPLATE.md)에 있다. 영역 스펙에는 그 영역의 역할과 완료된 기능만 있다. 진행 중인 작업과 승인은 [`../tasks/`](../tasks/README.md)에 있다. 화면에 나오는 대사 원문 목록은 [`../story/DialogueInventory.md`](../story/DialogueInventory.md)에 있다.

## 영역

새 영역 파일을 만들거나 이름을 바꿀 때만 이 표를 고친다.

| 접두어 | 파일 | 다루는 것 |
|--------|------|-----------|
| `OPEN` | [`opening.md`](opening.md) | 시작 독백, 초인종, 문 앞 안내, 첫 손님 입장 |
| `FIELD` | [`field.md`](field.md) | 필드 인물 전신, 걷기·앉기·퇴장, NPC 테두리 |
| `DLG` | [`dialogue.md`](dialogue.md) | 들여다보기, 선택지 처리, 처음으로 돌아가기, 층 문, 대화 기록, 컷신 빨리감기 |
| `BLINK` | [`blink-maze.md`](blink-maze.md) | 깜빡임 주기, 깜빡임 회전, 파문 벽 변화, 파편 뒤 벽 재생성, 깊이 미로와 파고들기 |
| `BURDEN` | [`burden.md`](burden.md) | 벽·잠긴 문 부딪힘 (부담감 시스템은 없앴다) |
| `EMO` | [`emotion-maze.md`](emotion-maze.md) | 손님 감정과 눈 표현 |
| `MEM` | [`memory-fragments.md`](memory-fragments.md) | 파편 표시와 획득, 회상 방 재연, 해금 안내, 기억 다시 보기 |
| `EDITOR` | [`dialogue-editor.md`](dialogue-editor.md) | 인물·회차 대사 CSV, 엔딩 조건 (에디터 도구 없음) |
| `LOC` | [`localization.md`](localization.md) | 언어 선택과 폰트, 화면 문구와 대사 번역, 번역 도구 |
| `PULSE` | [`pulse-maze.md`](pulse-maze.md) | (없앤 영역, 기록용) 동그란 눈 미로의 자유 이동, 박동마다 미는 벽, 날아오는 벽, 단서 퍼즐과 반응, 깜빡임 회전, 인물 고유 패턴(이진 파도타기), 정점 뒤 동공 |
| `HOLO` | [`consult-record.md`](consult-record.md) | 책상 오른쪽 상담 기록 모니터의 확대 화면, 사람 고르기, 기록 쓰기, 새 단서로 바뀌는 화면 |
| `SND` | [`sound.md`](sound.md) | 깔리는 소리와 음악, 순간마다 나는 효과음, 화면 조작 소리, FMOD 프로젝트와 뱅크 |
| `FRAME` | [`screen-frame.md`](screen-frame.md) | 창 크기와 비율이 바뀌어도 16:9 칸 안에만 그리는 게임 그림과 화면 UI, 검은 띠 |
| `GUIDE` | [`wall-guide.md`](wall-guide.md) | (실험) 실을 써서 그린 길을 시선이 스스로 걷는 육각 눈 판 |
| `SENT` | [`sentence-building.md`](sentence-building.md) | 눈 속에 떠다니는 단서의 단어 둘을 맞붙여 문장을 만들고, 맞는 짝으로 만든 말은 맞는 선택지, 틀린 짝으로 만든 말은 안 좋은 말로 상담에 넣는 판 |

## 여러 스펙에 걸치는 변경

| 변경 | 함께 고칠 스펙 |
|---|---|
| 화면에 새 문구 | 그 문구의 영역 + `localization`(공용 문구 key) |
| 대사 CSV나 `Flashbacks.csv`에 새 열 | `dialogue-editor` + 그 열을 쓰는 영역 + 글 칸이면 `localization`(LOC-08) |
| 새 감정 | `emotion-maze` + 대사 CSV의 `emotion` 열 |
| 깜빡임·회상 중 멈추는 것 | `blink-maze` + `memory-fragments`(MEM-03) |
| 층 문 여는 조건 | `dialogue`(DLG-11, DLG-12) + `memory-fragments`(MEM-08) |
| 새 회상 | `memory-fragments` + 감정이 바뀌면 `emotion-maze` + 문을 열면 `dialogue` |
| 눈 위 표현(눈물, 떨림, 눈꺼풀) | `emotion-maze`(EMO-02) + `blink-maze`(BLINK-05) |
| 시간을 멈추는 새 창 | 그 영역 + `dialogue`(DLG-08) |
| 새 컷신 구간 | 그 영역 + `dialogue`(DLG-09 빨리감기) |
| 엔딩 조건 | `dialogue-editor`(EDITOR-10) |
| 상담 선택지를 여는 플래그(파편, 필드 대사, 눈 속 문장 만들기) | `dialogue` + `sentence-building`(SENT-03) |

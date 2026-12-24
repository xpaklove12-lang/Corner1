# 스펙 목록

작업 절차와 쓰는 법은 [`../CONTRIBUTING.md`](../CONTRIBUTING.md), 양식은 [`_TEMPLATE.md`](_TEMPLATE.md)에 있다. 영역 스펙에는 그 영역의 역할과 완료된 기능만 있다. 진행 중인 작업과 승인은 [`../tasks/`](../tasks/README.md)에 있다. 대사와 UI 글은 Unity Localization의 Game 표에서 편집하고 씬과 사건 자료에서 LocalizedString으로 연결한다.

## 영역

새 영역 파일을 만들거나 이름을 바꿀 때만 이 표를 고친다.

| 접두어 | 파일 | 다루는 것 |
|--------|------|-----------|
| `STEAM` | [`steam.md`](steam.md) | Steam 연결과 업적 해제 |
| `CASE` | [`investigation.md`](investigation.md) | 옵토그래퍼 수사실과 홍채 판독, 사진 지도와 내부망 통신, 시신 수색과 신원 확인 |
| `OPEN` | [`opening.md`](opening.md) | 시작 독백, 초인종, 문 앞 안내, 첫 손님 입장 |
| `FIELD` | [`field.md`](field.md) | 필드 인물 전신, 걷기·앉기·퇴장, NPC 테두리 |
| `DLG` | [`dialogue.md`](dialogue.md) | 선택지 처리, 처음으로 돌아가기, 대화 기록, 컷신 빨리감기 (들여다보기와 층 문은 없앴다) |
| `BLINK` | [`blink-maze.md`](blink-maze.md) | (없앤 영역, 기록용) 깜빡임 주기, 깜빡임 회전, 파문 벽 변화, 파편 뒤 벽 재생성, 깊이 미로와 파고들기 |
| `BURDEN` | [`burden.md`](burden.md) | 부담감 없는 상담 (부담감 시스템과 벽 부딪힘은 없앴다) |
| `EMO` | [`emotion-maze.md`](emotion-maze.md) | 그림으로 그린 눈 (손님 감정과 감정별 눈 표현은 없앴다) |
| `MEM` | [`memory-fragments.md`](memory-fragments.md) | 그림 외곽선 (미로 속 파편, 회상 방, 문 화면은 없앴다) |
| `EDITOR` | [`dialogue-editor.md`](dialogue-editor.md) | Text 편집기, 대화 재생과 엔딩 조건 |
| `LOC` | [`localization.md`](localization.md) | 언어 선택과 폰트, 화면 문구와 대사 번역, 번역 도구 |
| `PULSE` | [`pulse-maze.md`](pulse-maze.md) | (없앤 영역, 기록용) 동그란 눈 미로의 자유 이동, 박동마다 미는 벽, 날아오는 벽, 단서 퍼즐과 반응, 깜빡임 회전, 인물 고유 패턴(이진 파도타기), 정점 뒤 동공 |
| `HOLO` | [`consult-record.md`](consult-record.md) | 책상 오른쪽 상담 기록 모니터의 확대 화면, 사람 고르기, 기록 쓰기, 새 단서로 바뀌는 화면 |
| `SND` | [`sound.md`](sound.md) | 깔리는 소리와 음악, 순간마다 나는 효과음, 화면 조작 소리, FMOD 프로젝트와 뱅크 |
| `FRAME` | [`screen-frame.md`](screen-frame.md) | 창 크기와 비율이 바뀌어도 16:9 칸 안에만 그리는 게임 그림과 화면 UI, 검은 띠 |
| `PEEK` | [`eye-peek.md`](eye-peek.md) | 미로 만남과 따로 도는 눈 들여다보기 기믹과 그 매니저 (시험하던 EyeMazeTest 씬은 OPEN-16에서 지움) |
| `DBG` | [`debug-window.md`](debug-window.md) | 에디터와 개발 빌드 전용 인게임 디버그 창(씬·흐름, 플래그·단서, 미로·눈, 대화·엔딩 제어) |
| `FX` | [`fx.md`](fx.md) | 대사 줄마다 붙이는 영상 편집식 연출 효과(카메라, 페이드, 블러 등)와 연출 편집기 |

## 여러 스펙에 걸치는 변경

| 변경 | 함께 고칠 스펙 |
|---|---|
| 화면에 새 문구 | 그 문구의 영역 + `localization`(공용 문구 key) |
| 대화에 새 분기 항목 | `dialogue-editor` + 그 열을 쓰는 영역 + 글 칸이면 `localization`(LOC-03) |
| 새 감정 | `emotion-maze` + 대사 CSV의 `emotion` 열 |
| 눈 그림 | `emotion-maze`(EMO-16) |
| 시간을 멈추는 새 창 | 그 영역 + `dialogue`(DLG-08) |
| 새 컷신 구간 | 그 영역 + `dialogue`(DLG-09 빨리감기) |
| 엔딩 조건 | `dialogue-editor`(EDITOR-10) |

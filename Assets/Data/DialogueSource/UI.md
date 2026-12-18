---
columns:
  - key
  - context
  - maxlen
  - ko
  - en
  - ja
  - note
  - en_ok
  - ja_ok
  - ko_synced
---

## ui layer.0

```dialogue
note: 미로 층 이름 (바깥부터 0)
```

층 1 · 바깥 — 보여주는 얼굴

## ui layer.1

층 2 · 숨긴 것 — 깜빡일 때마다 돈다

## ui layer.2

층 3 · 아무도 모르는 곳

## ui gate.first

```dialogue
note: 첫 층 문에 막혔을 때. {client}=지금 손님 이름, {client|이/가}=이름 뒤 조사
```

단단히 닫힌 문이다. {client|이/가} 조금 더 마음을 열어야 한다.

## ui gate.deep

```dialogue
note: 그 안쪽 문에 막혔을 때
```

더 깊은 곳은 아직 잠겨 있다.

## ui gate.pupil

```dialogue
note: 빨간 문(동공 입구)에 막혔을 때. {client}=지금 상대 이름
```

{client}의 마음 깊은 곳에 닿았다. 이 문 너머는 심연이다.

## ui msg.gaze_on

```dialogue
note: {name} = 손님 이름
```

{name}의 눈을 들여다본다.

## ui msg.gaze_off

관찰을 잠시 멈추고 생각에 잠긴다.

## ui msg.no_talk_in_gaze

미로를 걷는 중에는 말할 수 없다.

## ui msg.locked_choice

```dialogue
note: ??? 선택지를 골랐을 때
```

결론을 내기에는 아직 단서가 부족한 것 같다.

## ui msg.already

이미 한 이야기다. {name|은/는} 다음 말을 기다리고 있다.

## ui msg.gate_open

```dialogue
note: 선택지로 문이 실제로 열렸을 때 선택지 반응 뒤에 붙는 안내
```

(눈 속 어딘가의 문이 열렸다.)

## ui msg.dilation_up

(동공이 조금 커졌다.)

## ui msg.dilation_down

(동공이 좁아졌다.)

## ui dialogue.back

```dialogue
note: 뒤로가기 기본 문구 (대화 CSV back 칸이 비었을 때)
```

다른 질문을 해볼까요?

## ui ui.ending_situation

```dialogue
note: 엔딩 situation이 비었을 때
```

{name}의 마음이 들린다.

## ui ui.abyss

{client_pron}의 마음 속 심연

## ui ui.reading

시선이 파편에 머문다.

## ui ui.gaze_situation

{name}의 눈 속 — {layer}

## ui ui.locked_choice

```dialogue
note: 조건이 안 맞는 선택지
```

???

## ui ui.fragments_none

· 비어 있음

## ui ui.door_keys

```dialogue
note: 문 화면 조작 안내
```

A D  고르기   ·   Space  끼우기   ·   E  합치기   ·   Esc  물러나기

## ui ui.door_keys_browse

```dialogue
note: 문 화면 조작 안내
```

A D  고르기   ·   E  합치기   ·   Tab  닫기

## ui ui.door_keys_pick

```dialogue
note: 문 화면 조작 안내
```

A D  고르기   ·   Space  이것과 합치기   ·   Esc  취소

## ui ui.door_keys_empty

```dialogue
note: 문 화면 조작 안내
```

Esc  물러나기

## ui ui.door_inspect

```dialogue
note: 잠긴 문 옆 안내
```

Space  살펴보기

## ui dialogue.resume_maze

```dialogue
note: 미로 스테이지의 대화를 끝내고 미로로 돌아가는 공통 선택지
```

(말없이 다시 눈을 들여다본다.)

## ui msg.gate_talk_ready

```dialogue
note: 파편을 읽고 문 앞 대화의 선택지를 고를 수 있게 됐을 때 한마디 아래 안내
```

(이 구슬들이면 닫혀 있던 문을 열 수 있을 것 같다.)

## ui msg.combine_hint

```dialogue
note: 조합할 수 있는 두 단서를 처음 모았을 때 파편 글 뒤에 한 번 붙는 안내
```

(Tab으로 단서 칸을 열면 지금 모은 두 단서를 조합할 수 있을 것 같다.)

## ui hint.field

```dialogue
note: 필드 조작 안내
```

A D / ← →  이동   ·   Space  말 걸기 / 살펴보기

## ui hint.desk

```dialogue
note: 책상에 앉은 1인칭 상담실의 조작 안내
```

마우스  둘러보기   ·   클릭 / Space  고르기

## ui hint.text_next

Space  다음

## ui verb.talk

```dialogue
note: 필드에서 대상 위에 뜨는 행동 이름
```

이야기하기

## ui verb.gaze

눈을 마주하기

## ui ui.choice

```dialogue
note: 선택지 번호와 글. {n}=번호, {text}=선택지 글
```

{n}. {text}

## ui ui.return_choice

```dialogue
note: 처음 이야기로 돌아가는 선택지
```

다른 이야기를 해볼까요?

## ui hint.interact

```dialogue
note: 필드에서 대상 위에 뜨는 안내. {verb}=행동 이름, {target}=대상 이름
```

Space  {verb} — {target}

## ui msg.return

```dialogue
note: 처음 이야기로 돌아갔을 때
```

화제를 돌렸다.

## ui msg.first_guide

```dialogue
note: 처음 마주 앉았을 때
```

당신은 {client}의 눈을 들여다본다.

## ui msg.again_guide

```dialogue
note: 다시 마주 앉았을 때
```

당신은 다시 {client}의 눈을 들여다본다.

## ui label.log_title

```dialogue
note: 대화 기록 창 제목
```

대화 기록

## ui label.log_hint

```dialogue
note: 대화 기록 창 아래 조작 안내
```

L / Esc  닫기   ·   W S / ↑ ↓  스크롤

## ui label.situation_close

```dialogue
note: 가운데 상황 창 아래 닫기 안내
```

Space ▶ 닫기

## ui label.gameover_title

```dialogue
note: 실패 엔딩 뒤 게임오버 창 제목 (임시 문구)
```

상담 실패

## ui label.gameover_retry

```dialogue
note: 게임오버 창 버튼. 이 상담을 처음부터 다시 한다 (임시 문구)
```

다시 하기

## ui msg.key_no_lock

```dialogue
note: 잠긴 문 옆이 아닌 곳에서 구슬을 사용했을 때
```

여기서는 쓸 곳이 없다.

## ui label.combine_pick

```dialogue
note: 조합 화면에서 두 번째 단서를 고르라는 안내
```

조합할 단서를 고르세요   (Esc 취소)

## ui msg.combine_no_match

```dialogue
note: 조합 장면이 없는 두 단서를 골랐을 때
```

이 두 단서는 이어지지 않는 것 같다.

## ui msg.combine_not_now

```dialogue
note: 미로를 움직이는 중이 아닐 때 조합하기를 눌렀을 때
```

지금은 조합할 수 없다.

## ui msg.key_not_now

```dialogue
note: 눈을 깜빡이거나 미로가 바뀌는 중에 사용하기를 눌렀을 때
```

지금은 쓸 수 없다.

## ui dialogue.cancel_combine

```dialogue
note: 조합 대화의 마지막 공통 선택지
```

(조합을 그만둔다.)

## ui holo.name.facility

```dialogue
note: 상담 기록 모니터 화면의 큰 이름과 사람 고르는 칸의 이름
```

나디아

## ui holo.info.facility

```dialogue
note: 모니터 화면 이름 아래 기본 정보. 한 줄에 하나, 화면에서는 가운데점으로 한 줄에 잇는다. 정해진 사실만 넣는다
```

직책 설비관리자

여

158cm

## ui holo.info.navigator

```dialogue
note: 모니터에서 넘겨 보는 항로관리자의 기본 정보. 만나기 전에는 이름과 사진 없이 이것만 보인다
```

직책 항로관리자

## ui holo.info.sleep

```dialogue
note: 모니터에서 넘겨 보는 수면장치관리자의 기본 정보
```

직책 수면장치관리자

## ui holo.info.resource

```dialogue
note: 모니터에서 넘겨 보는 자원관리자의 기본 정보
```

직책 자원관리자

## ui holo.record.facility

```dialogue
note: 설비관리자 첫 상담 요약. 혼자 남은 시간에 모니터에 써 넣는 글. 한 줄에 하나
```

배전실 폭발 현장에 없었던 그녀는, 상황을 막지 못한 자신을 자책하고 있다.

그녀는 죄책감을 이기지 못하고 자신의 팔에 상처를 만들었다.

## ui holo.record_fail.facility

```dialogue
note: 설비관리자 첫 상담이 실패로 끝났을 때 모니터에 써 넣는 글. 한 줄에 하나
```

사고 당시 승강기에 갇혀 배전실에 늦게 도착했다고 했다.

휴면 구역에 대해 내가 답을 재촉한 뒤 상담이 중단됐다.

## ui holo.record_title

```dialogue
note: 모니터 프로그램 맨 위 이름
```

상담 기록

## ui holo.record_empty

```dialogue
note: 모니터 기록 목록에 기록도 구슬도 없을 때
```

아직 적은 기록이 없다.

## ui holo.need_record

```dialogue
note: 혼자 남아 기록을 다 쓰기 전에 모니터 말고 다른 행동을 하려 할 때 화면 아래에 잠깐 뜨는 안내
```

아직 할 일이 남았다.

## ui holo.saved

```dialogue
note: 모니터 프로그램 맨 위 오른쪽 저장 표시
```

저장됨

## ui holo.no_signal

```dialogue
note: 고장 난 모니터를 고치는 동안 신호가 잡히기 전에 화면 가운데에 잠깐 뜨는 글
```

신호 없음

## ui holo.key_close

```dialogue
note: 모니터 화면 아래 Esc 키 옆 안내
```

닫기

## ui holo.key_pick

```dialogue
note: 모니터 화면 아래 ← → 키 옆 안내 (기록을 쓰지 않을 때)
```

사람 고르기

## ui holo.summary

```dialogue
note: 모니터 얼굴 사진 아래 요약. {consults}=상담 수 (진행 중 포함) {records}=다 쓴 기록 수
```

상담 {consults}회 · 기록 {records}건

## ui holo.records_label

```dialogue
note: 모니터 기본 정보 아래 기록 목록 머리글. 옆에 기록 수가 붙는다
```

기록

## ui holo.slot_title

```dialogue
note: 모니터 기록 목록의 상담 칸 머리말. {n}=몇 번째 상담
```

{n}회 상담

## ui holo.in_progress

```dialogue
note: 모니터 기록 목록에서 구슬만 생기고 아직 쓰지 않은 상담 칸
```

진행 중

## ui holo.writing

```dialogue
note: 모니터 쓰는 칸 머리말 오른쪽
```

작성 중

## ui holo.typed_done

```dialogue
note: 모니터 쓰는 칸 머리말 오른쪽. 끝 글자까지 쓰고 저장하기 전
```

작성 끝

## ui holo.saving

```dialogue
note: 모니터 쓰는 칸 머리말 오른쪽. 다 쓰고 저장을 누른 뒤 잠깐
```

저장 중

## ui holo.slot_done

```dialogue
note: 모니터 기록 목록에서 다 쓴 상담 칸
```

기록 완료

## ui holo.slot_failed

```dialogue
note: 모니터 기록 목록에서 실패로 끝난 상담 칸
```

상담 실패

## ui holo.char_count

```dialogue
note: 모니터 쓰는 칸 오른쪽 아래 글자 수. {written}=쓴 글자 수 {limit}=칸의 글자 수 한도
```

{written} / {limit}자

## ui holo.app_notepad

```dialogue
note: 모니터 바탕화면 아이콘과 메모장 창 제목
```

메모장

## ui holo.app_trash

```dialogue
note: 모니터 바탕화면 아이콘과 휴지통 창 제목
```

휴지통

## ui holo.trash_empty

```dialogue
note: 모니터 휴지통 창 가운데 글
```

휴지통이 비어 있습니다.

## ui holo.app_manual

```dialogue
note: 모니터 바탕화면 아이콘과 상담 메뉴얼 창 제목
```

상담 메뉴얼

## ui holo.manual_body

```dialogue
note: (임시) 모니터 상담 메뉴얼 문서 본문. 정해진 설정만 쓴 임시 글. 한 줄에 하나이고 \n은 빈 줄을 하나 더 넣는다
```

1. 상담사의 역할

상담사는 승선자의 정신 관리를 맡는다.

상담사는 평소 상담실의 개인 수면장치에서 잠들어 있다.\n

2. 상담사가 깨어나는 때

관리자 한 명에게 스스로 관리할 수 없을 만큼 심한 회로 오류가 생기면 상담사가 깨어난다.\n

3. 상담 뒤

상담이 끝나면 상담 기록 프로그램에 그 상담의 기록을 남긴다.

## ui holo.call

```dialogue
note: 모니터 상담 기록 창의 관리자 화면 버튼. 누르면 그 관리자를 상담에 부른다
```

상담 호출

## ui holo.calling

```dialogue
note: 상담 호출 버튼을 누른 뒤 잠깐
```

호출 중…

## ui holo.no_answer

```dialogue
note: 상담 호출 버튼을 누르고 호출 중이 지났는데 그 관리자의 상담 씬이 아직 없을 때
```

응답 없음

## ui holo.called

```dialogue
note: 상담 호출 버튼을 누르고 호출 중이 지난 뒤. 곧 그 관리자의 상담 씬으로 넘어간다
```

호출함

## ui ui.hud_goal

```dialogue
note: 걷기 화면 목표 제목
```

지금 알아낼 것

## ui ui.hud_bag

```dialogue
note: 걷기 화면 구슬 줄 제목
```

모은 기억 {count}

## ui ui.hud_bag_key

```dialogue
note: 걷기 화면 조작 안내
```

Tab  펼치기

## ui ui.door_broken

```dialogue
note: 문 화면 안내
```

조각이 모자라다. 다른 조각과 합쳐야 한다.

## ui ui.door_wrong

```dialogue
note: 문 화면 안내
```

이 기억은 질문과 이어지지 않는다.

## ui ui.door_keys_whole

```dialogue
note: 온전한 구슬을 고른 문 화면 조작 안내
```

A D  고르기   ·   Space  끼우기   ·   Esc  물러나기

## ui ui.door_keys_broken

```dialogue
note: 반쪽 구슬을 고른 문 화면 조작 안내
```

A D  고르기   ·   E  합치기   ·   Esc  물러나기

## ui ui.door_keys_browse_whole

```dialogue
note: 온전한 구슬을 고른 파편 보기 조작 안내
```

A D  고르기   ·   Tab  닫기

## ui hint.ring_select_outer

```dialogue
note: 링 미로 힌트. 화살표가 있는 층이 고른 층보다 바깥일 때
```

W 키로 이 층 고르기

## ui hint.ring_select_inner

```dialogue
note: 링 미로 힌트. 화살표가 있는 층이 고른 층보다 안쪽일 때
```

S 키로 이 층 고르기

## ui hint.ring_turn_cw

```dialogue
note: 링 미로 힌트. 고른 층을 시계 방향으로 돌릴 횟수. {count}=남은 횟수
```

D 키 {count}번

## ui hint.ring_turn_ccw

```dialogue
note: 링 미로 힌트. 고른 층을 반시계 방향으로 돌릴 횟수. {count}=남은 횟수
```

A 키 {count}번

## ui hint.ring_launch

```dialogue
note: 링 미로 힌트. 층이 다 맞았을 때
```

Space 키로 날리기

## ui hint.ring_stuck

```dialogue
note: 링 미로 힌트. 더 갈 길이 없을 때
```

갇혔다. R 키로 다시 시작

## ui focus.fork

왼쪽 위 나디아의 손   ·   오른쪽 아래 통신음   ·   H 길 찾기

## ui focus.hand.guide

나디아의 손으로   ·   H 통신음 길 보기

## ui focus.radio.guide

통신음으로   ·   H 길 안내 끄기

## ui focus.hand.ready

Space로 나디아의 손을 따라간다   ·   통신음은 사라진다

## ui focus.radio.ready

Space로 통신음을 따라간다   ·   손의 기억은 사라진다

## ui focus.hand.alternate

통신음으로 안내 중   ·   지금 쏘면 나디아의 손만 기억한다

## ui focus.radio.alternate

나디아의 손으로 안내 중   ·   지금 쏘면 통신음만 기억한다

## ui holo.record.hand_ask

배전실 사고로 스무 명을 잃은 뒤 자신을 탓하고 있다.

고장 난 곳이 없을 때도 누군가 이름을 불러 줬으면 한다고 했다.

개인 메모   다음에는 내가 먼저 안부를 물어보자.

## ui holo.record.hand_wait

사고 뒤 혼자 스무 명을 수습했다. 지금도 자신을 탓한다.

다들 빨리 고치고 오라고만 했다고 말했다.

개인 메모   단추를 잠글 동안 기다려 준 건 오늘이 처음일까.

## ui holo.record.radio_ask

사고 뒤 혼자 스무 명을 수습했다. 지금도 자신을 탓한다.

말을 못 할 때 한 번 두드려 응답하는 신호를 확인해 주었다.

개인 메모   내가 그 신호를 안다는 데 나디아도 놀랐다.

## ui holo.record.radio_wait

사고 뒤 혼자 스무 명을 수습했다. 지금도 자신을 탓한다.

조금 더 이야기해도 되겠느냐고 먼저 물었다.

개인 메모   깨어나자마자 나는 누구에게 답했던 걸까.

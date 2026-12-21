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

## ui holo.name.dalton

플로라 달튼

## ui holo.info.dalton

A구역 보안담당관

사이보그

## ui holo.record.dalton

동생 코나의 죽음을 자책하며 무력감을 호소했다.

조카를 위해 버텨 왔다. 주입 후 한결 편해졌다고 했다.

## ui notes.dalton.prompt

달튼의 부탁대로라면, 누가 내 산소 공급을 끊으려 했다는 얘기도 빼야 한다.

하지만 기록을 남기면 달튼이 내게 경고했다는 게 드러난다. 어디까지 적어야 할까?

## ui notes.dalton.keep

달튼의 부탁대로 상담 내용만 남긴다.

## ui notes.dalton.report

산소 공급을 끊으려 했다는 경고와 달튼의 의심도 적는다.

## ui holo.record.dalton.keep

다음 상담에서 수면과 피로 상태를 다시 확인할 필요가 있다.

## ui holo.record.dalton.report

달튼은 누군가 내 챔버의 산소 공급을 끊으려 했다고 전했다.

부하가 광장에서 함장과 한 여성을 봤다고 한다.

그 여성이 휴머노이드에게 계획을 밀고할 거라는 건 달튼의 추측이다.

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

휴머노이드

## ui holo.info.navigator

```dialogue
note: 모니터에서 넘겨 보는 항로관리자의 기본 정보. 만나기 전에는 이름과 사진 없이 이것만 보인다
```

직책 항로관리자

휴머노이드

## ui holo.info.sleep

```dialogue
note: 모니터에서 넘겨 보는 수면장치관리자의 기본 정보
```

직책 수면장치관리자

휴머노이드

## ui holo.info.resource

```dialogue
note: 모니터에서 넘겨 보는 자원관리자의 기본 정보
```

직책 자원관리자

휴머노이드

## ui holo.record.facility

```dialogue
note: 설비관리자 첫 상담 요약. 혼자 남은 시간에 모니터에 써 넣는 글. 한 줄에 하나
```

나디아는 7열에서 스무 명을 구하지 못한 일을 자책하고 있다.

내 챔버를 열고 내가 살아 있는 걸 확인했을 때 기뻤다고 했다.

## ui holo.record_fail.facility

```dialogue
note: 설비관리자 첫 상담이 실패로 끝났을 때 모니터에 써 넣는 글. 한 줄에 하나
```

나디아는 내가 깨어나기 전에 이 방에 와 있었다.

내가 질문을 거듭하자 상담을 중단했다.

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

상담 대상 선택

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

## ui holo.record.facility_rescue

나디아는 7열에서 스무 명을 잃은 뒤로 그날 일을 자책하고 있다.

인간이 자는 편이 낫다고 말한 동료와 오늘 통화했다고 했다.

## ui dream.greeting

여보.

## ui dream.wake

이제 일어나야죠.

## ui dream.pause

...

## ui dream.recognize

나 알아보겠어요?

## ui dream.yes

당연하지.

## ui dream.who

…누구세요?

## ui dream.silent

(아무 말 없이 바라본다.)

## ui dream.relief

다행이다...

## ui dream.request

그럼 부탁 하나만 들어줘요.

## ui dream.likeThat

그래요. 방금처럼요.

## ui dream.noAnswer

대답하지 않아도 돼요.

## ui dream.promise

눈을 뜨면, 나를 모른다고 해줘요.

## ui compare.keys

A D  좌우     W S  이동     Space  선택·해제     H  실마리

## ui compare.pair

양쪽에서 장면을 하나씩 고르세요.

## ui compare.evidence

내가 본 두 장면

## ui compare.inference

어디까지 알 수 있을까?

## ui compare.judgeKeys

W S  이동     Space  판단     V  장면 다시 보기     H  실마리

## ui compare.caution

두 장면을 이어 보니…

## ui compare.reviewKeys

V  판단으로 돌아가기

## ui compare.fault

“아뇨. 제가 깨운 거 아니에요.”

## ui compare.alone

“제가 처음 이 방에 왔을 땐 이미 챔버가 열려 있었어요.”

## ui lookup.title

바람호   /   내 기록

## ui lookup.prompt

내 이름이라도 남아 있을까?

## ui lookup.profile

내 정보

## ui lookup.wake

누구와 함께 탔는지 본다

## ui lookup.details

이름     —\n직책     상담가\n담당     휴머노이드 승무원 상담 및 기록\n\n승선 당시 동행인     1명

## ui lookup.source

동행인     1명\n이름     —\n\n두 사람은 함께 상담실까지 안내받았습니다.

## ui lookup.back

나디아에게 돌아간다

## ui notes.pick

기록에 남길 한 줄을 선택하세요.

## ui notes.head

상담가 소견

## ui notes.keys

↑ ↓  선택     Enter  결정     마우스 클릭

## ui notes.scar

내가 깨어난 걸 기뻐한 일마저 그분들께 미안해했다.

## ui notes.again

다음에는 그분들의 생전 이야기를 들려주기로 했다.

## ui notes.lighter

구하지 못한 사람들 몫까지 혼자 짊어지려 한다.

## ui notes.unconfirmed

왜 처음 온 것처럼 말했는지는 끝내 듣지 못했다.

## ui notes.leave

내가 대답을 재촉했다. 다음엔 기다려 보자.

## ui notes.author

내 승선 기록 다시 보기

## ui notes.saved

나와 함께 이 배에 오른 사람. 그 얼굴을 기억하는 사람이 있을까?

## ui notes.identity

내가 배에 오른 날

## ui notes.unknown

상담가     1명\n동행인     1명\n\n두 사람의 마지막 행선지     상담실

## ui notes.manual

우리를 안내한 승무원 확인

## ui notes.reason

두 분을 상담실까지 안내한 승무원은 수면장치관리자입니다.

## ui notes.type

키를 눌러 작성

## ui notes.save

Enter 저장

## ui notes.thought

그렇다면 나랑 같이 온 사람의 얼굴도 봤겠지.

## ui notes.lookup

그 승무원 찾기

## ui notes.roster

승선 당일 근무한 승무원

## ui notes.sleep

수면장치관리자

## ui notes.job

우리가 마지막으로 함께 있던 곳까지 안내한 승무원이다.\n내 옆에 누가 있었는지 직접 물어보자.

## ui notes.confirm

Enter  확인     마우스 클릭

## ui notes.outside

문밖에서 발소리가 멎었다.

## ui notes.allow

들어오세요.

## ui notes.arrived

수면장치관리자가 문 앞에 도착했다.

## ui notes.list

설비관리자     나디아\n수면장치관리자     상담가 일행 안내

## ui compare.smoke.prompt

유리가 닦인 자리와 거기에 남은 자국을 잇자.

## ui compare.smoke.left

유리 너머의 나

## ui compare.smoke.right

유리를 닦은 사람

## ui compare.smoke.hintL

덮개가 닫혀 있을 때 나는 어디 있었지?

## ui compare.smoke.hintR

유리에 그을음이 묻은 이유는?

## ui compare.smoke.ask

나디아는 언제부터 내 곁에 있었지?

## ui compare.smoke.guide

나디아가 말한 덮개 상태와 기억을 비교해 보자.

## ui compare.smoke.a

몸을 일으키려다 토한다

## ui compare.smoke.why.a

토한 건 덮개가 열린 뒤다.

## ui compare.smoke.b

닫힌 챔버 안에 잠들어 있다

## ui compare.smoke.c

책상 앞에 앉아 있다

## ui compare.smoke.why.c

의자에 앉은 건 챔버에서 나온 뒤다.

## ui compare.smoke.d

내가 안에서 유리를 닦는다

## ui compare.smoke.why.d

나는 잠들어 있었다.

## ui compare.smoke.e

나디아가 수건을 받쳐 준다

## ui compare.smoke.why.e

수건은 이미 덮개가 열린 뒤에 받쳐 줬다.

## ui compare.smoke.f

나디아가 그을린 손으로 닦는다

## ui compare.smoke.answer.0

덮개가 열린 뒤에야 처음 들어왔다

## ui compare.smoke.rebut.0

나디아가 유리를 닦을 때 나는 잠들어 있었다.

## ui compare.smoke.answer.1

나디아가 나를 깨운 게 확실하다

## ui compare.smoke.rebut.1

유리를 닦은 것만으로 누가 열었는지는 모른다.

## ui compare.smoke.answer.2

내가 잠들어 있을 때 이미 곁에 있었다

## ui compare.call.prompt

유리 너머의 모습과 통화 중 한 말을 잇자.

## ui compare.call.left

덮개 안쪽에 보인 것

## ui compare.call.right

통화 중 나디아의 대답

## ui compare.call.hintL

유리 너머로 나는 뭘 하고 있었지?

## ui compare.call.hintR

이어폰에서 질문이 들린 직후의 대답은?

## ui compare.call.ask

그 통화를 떠올리면 어느 말이 맞지?

## ui compare.call.guide

덮개 안의 나를 보며 한 대답이다.

## ui compare.call.a

책상에 앉은 나

## ui compare.call.why.a

책상에 간 건 덮개가 열린 뒤다.

## ui compare.call.b

잠든 내 얼굴

## ui compare.call.c

헛구역질하는 나

## ui compare.call.why.c

헛구역질할 때는 이미 덮개가 열려 있었다.

## ui compare.call.d

“방금 닦았어요. 아직 주무세요.”

## ui compare.call.e

“저를 아세요?”

## ui compare.call.why.e

그건 나디아가 내게 한 질문이다.

## ui compare.call.f

“…오경보가 아니었군요.”

## ui compare.call.why.f

불이 켜진 뒤에 처음 들은 말이다.

## ui compare.call.answer.0

덮개가 닫혀 있을 때 곁에서 통화했다

## ui compare.call.answer.1

나디아는 문밖에서 내게 전화를 걸었다

## ui compare.call.rebut.1

저 목소리는 나디아의 이어폰에서 들렸다.

## ui compare.call.answer.2

내가 의자에 앉은 뒤에야 통화가 시작됐다

## ui compare.call.rebut.2

닫힌 덮개 안의 나를 보며 통화했다.

## ui compare.names.prompt

기계가 멎기 전과 후를 연결해 보자.

## ui compare.names.left

기계가 멎기 직전

## ui compare.names.right

기계가 멎은 직후

## ui compare.names.hintL

덮개에 비친 나디아가 무얼 눌렀지?

## ui compare.names.hintR

찬 공기가 들어온 이유가 뭘까?

## ui compare.names.ask

챔버는 어떻게 열렸지?

## ui compare.names.guide

유리에 비친 얼굴과 버튼의 글자를 떠올려 보자.

## ui compare.names.a

맞은편에 앉는다

## ui compare.names.why.a

서로 마주 앉은 건 그 뒤다.

## ui compare.names.b

나디아가 전등을 켠다

## ui compare.names.why.b

불이 켜졌을 때는 이미 덮개가 열려 있었다.

## ui compare.names.c

나디아가 ‘열림’을 누른다

## ui compare.names.d

고개를 젓는다

## ui compare.names.why.d

아느냐는 질문에 한 대답이다.

## ui compare.names.e

덮개가 밀려 열린다

## ui compare.names.f

의자에 옮겨 앉는다

## ui compare.names.why.f

의자에 옮겨 앉은 건 한참 뒤다.

## ui compare.names.answer.0

정해진 시간이 돼 저절로 열렸다

## ui compare.names.rebut.0

기계가 멎기 직전 나디아가 ‘열림’을 눌렀다.

## ui compare.names.answer.1

나디아가 밖에서 내 챔버를 열었다

## ui compare.names.answer.2

내가 안에서 직접 열었다

## ui compare.names.rebut.2

버튼은 챔버 밖에 있었고 나는 잠들어 있었다.

## ui compare.arm.prompt

동료가 물었을 때 실제 상황과 답을 잇자.

## ui compare.arm.left

챔버의 상태

## ui compare.arm.right

“지금 챔버 열었어?”

## ui compare.arm.hintL

찬 공기가 어디로 들어왔지?

## ui compare.arm.hintR

나디아가 한 대답을 떠올려 보자.

## ui compare.arm.ask

나디아는 동료에게 무슨 말을 했지?

## ui compare.arm.guide

열린 덮개를 앞에 두고 한 말이다.

## ui compare.arm.a

덮개가 열려 있다

## ui compare.arm.b

덮개가 닫혀 있다

## ui compare.arm.why.b

찬 공기가 챔버 안으로 들어왔다.

## ui compare.arm.c

덮개가 닫히고 있다

## ui compare.arm.why.c

나디아가 물러설 때까지 열려 있었다.

## ui compare.arm.d

“아직 주무세요.”

## ui compare.arm.why.d

유리를 닦았을 때 한 말이다.

## ui compare.arm.e

“네. 제가 열었어요.”

## ui compare.arm.why.e

그렇게 대답한 건 내게 말할 때다.

## ui compare.arm.f

“아뇨. 아직 닫혀 있어요.”

## ui compare.arm.answer.0

동료와 내가 직접 통화하게 했다

## ui compare.arm.rebut.0

나디아가 직접 대답했다.

## ui compare.arm.answer.1

동료에게 열었다고 알렸다

## ui compare.arm.rebut.1

아직 닫혀 있다고 대답했다.

## ui compare.arm.answer.2

동료에게 챔버를 연 사실을 숨겼다

## ui compare.bench.prompt

동료가 건 조건과 나디아의 첫 질문을 잇자.

## ui compare.bench.left

다시 재우라는 조건

## ui compare.bench.right

내 얼굴을 보자마자

## ui compare.bench.hintL

동료가 누구의 얼굴을 보여 주라고 했지?

## ui compare.bench.hintR

나는 모른다는 뜻으로 고개를 저었다.

## ui compare.bench.ask

어떤 대답을 했다면 다시 재우려 했을까?

## ui compare.bench.guide

꿈속에서 부탁받은 말을 떠올려 보자.

## ui compare.bench.a

“네 이름을 알면”

## ui compare.bench.why.a

동료는 이름을 물어보라고 하지 않았다.

## ui compare.bench.b

“잠에서 깨면”

## ui compare.bench.why.b

깨면 먼저 얼굴을 보여 주라고 했다.

## ui compare.bench.c

“널 알아보면”

## ui compare.bench.d

“안이 보여?”

## ui compare.bench.why.d

나디아에게 동료가 한 질문이다.

## ui compare.bench.e

“저를 아세요?”

## ui compare.bench.f

“제 말 들리세요?”

## ui compare.bench.why.f

내가 고개를 저은 다음에 한 질문이다.

## ui compare.bench.answer.0

내 이름이 기억난다고 했다면

## ui compare.bench.rebut.0

나디아가 먼저 물었던 건 내 이름이 아니다.

## ui compare.bench.answer.1

나디아를 알아본다고 했다면

## ui compare.bench.answer.2

나디아가 날 깨웠다고 말했다면

## ui compare.bench.rebut.2

누가 깨웠는지는 내가 나디아에게 물었다.

## ui iris.beam

빛 연결    {current} / {total}

## ui iris.beamAim

가림막을 피해 모든 표적에 빛을 맞추세요.

## ui iris.beamBend

화살표에 빛을 쏴서 표적 쪽으로 꺾으세요.

## ui iris.tearFill

바깥 고리의 빛으로 물결이 일렁이는 원을 채우세요.

## ui iris.tearBend

반대편에서 온 빛을 눈물로 꺾어 표적에 맞추세요.

## ui iris.tearAim

눈물을 채운 채 두 표적에 빛을 맞추세요.

## ui iris.beamKeys

W S  고리 선택     A D  회전     R  초기화

## ui iris.opened

모든 빛이 연결됐습니다.

## ui iris.again

R  처음부터

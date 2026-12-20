---
columns:
  - section
  - id
  - text
  - goto
  - need
  - set
  - emotion
  - dilation
  - trigger
  - situation
  - after
  - memo
  - ending
  - question
  - conclusion
---

## line @idle

나디아가 그을린 왼손을 감싸 쥔다.

## line @intro

눈앞에 뿌옇게 김이 서린 유리가 있다.

둥글게 닦인 자리 너머로, 잠든 내 얼굴이 보인다.

## scene combine_elsewhere

```dialogue
trigger: combine:fac_bulged_bulkhead+fac_location_log
```

나디아는 처음 왔을 때 챔버가 이미 열려 있었다고 했다. 유리를 닦을 땐 어땠지?

### choice

```dialogue
set: fac_key_elsewhere
dilation: 0
```

덮개가 닫힌 채로 나는 잠들어 있었다.

#### reply

그을린 자국 너머로 잠든 내 얼굴이 보였다.

### choice

```dialogue
dilation: 0
```

덮개가 열린 뒤였다.

#### reply

그때는 덮개가 닫혀 있었다.

### choice

```dialogue
dilation: 0
```

내가 안에서 유리를 닦았다.

#### reply

유리 바깥에 그을린 왼손이 닿았다.

## scene gate1_call

이어폰에서 들린 말이 떠오른다. ‘나디아, 안이 보여?’

### choice

```dialogue
emotion: calm
need: fac_key_answered
set: fac_gate_1|fac_listened
```

챔버가 열리기 전부터 옆에 계셨죠?

#### reply

"……네. 유리에 김이 서려서, 얼굴이 잘 안 보였어요."

#### reply

"처음부터 말씀드렸어야 했는데."

#### reply

나디아는 뭔가 더 말하려다 입을 다문다.

### choice

```dialogue
emotion: anxious
need: fac_key_answered
set: fac_gate_1|fac_exposed|fac_rescue_sent
```

이어폰에서 누가 물었죠? 안이 보이냐고.

#### reply

"네. 그래서 제가 유리를 닦고…."

#### reply

"…잠깐만요. 제 이어폰에서만 들린 목소린데, 그걸 어떻게…?"

#### reply

나디아가 귀를 감싸 쥔다.

## scene gate1_talk

```dialogue
trigger: gate:fac_gate_1
```

나디아가 멋쩍게 웃는다. 그을린 왼손으로 소매 끝을 만지작거린다.

### choice

```dialogue
emotion: calm
goto: gate1_follow
need: fac_key_elsewhere
set: fac_gate_1|fac_listened
```

저 유리, 나디아 씨가 닦으셨어요?

#### reply

"…네. 얼굴이 잘 안 보여서요."

#### reply

나디아가 주먹을 쥐었다 편다.

### choice

```dialogue
emotion: anxious
need: fac_key_elsewhere
set: fac_gate_1|fac_exposed|fac_rescue_sent
```

제가 잠들어 있을 때 왼손으로 유리를 닦으셨죠?

#### reply

"네. 통화하던 동료가 안을 확인해 달라고 해서…."

#### reply

"근데 어떻게 보셨어요? 그때 분명 눈을 감고 계셨는데."

## scene gate1_follow

나디아가 챔버 쪽을 돌아본다. 한동안 그쪽을 본 채로 말이 없다.

### choice

```dialogue
emotion: guarded
goto: gate1_press
```

아직 덮개가 닫혀 있을 때였죠?

#### reply

"네. 유리 너머로 겨우 얼굴만 보였어요."

### choice

```dialogue
emotion: guarded
goto: gate1_press
```

천천히 말씀하셔도 돼요.

#### reply

"아까 처음 들어왔다고 한 거… 거짓말이에요. 그전에도 옆에 있었어요."

## scene gate1_press

나디아가 작게 숨을 들이켠다.

### choice

```dialogue
emotion: sad
```

오경보인 줄 알았다던 것도 거짓말이에요?

#### reply

"…네. 제가 먼저 와 있었다고 하면, 뭘 했는지도 물어보실 테니까요."

### choice

```dialogue
emotion: sad
```

왜 다시 돌아오셨어요?

#### reply

"눈을 뜨신 다음에도 괜찮으신지 보고 싶었어요."

## scene gate1_question

```dialogue
trigger: gate_question:fac_gate_1
```

내가 잠들어 있을 때 누가 유리를 닦았지?

## scene combine_sleepers

```dialogue
trigger: combine:fac_burnt_capsules+fac_struck_list
```

기계 소리가 멎기 직전에 무슨 일이 있었지?

### choice

```dialogue
dilation: 0
```

문밖에서 발소리가 들렸다.

#### reply

발소리는 내가 깨어나 한참 뒤에 들렸다.

### choice

```dialogue
set: fac_key_sleepers
dilation: 0
```

챔버 밖에서 ‘열림’ 버튼을 눌렀다.

#### reply

버튼에 불이 들어오고 기계 소리가 잦아들었다.

### choice

```dialogue
dilation: 0
```

몸을 일으키려다 토했다.

#### reply

속이 뒤집힌 건 덮개가 열린 뒤였다.

## scene combine_lost_people

```dialogue
trigger: combine:fac_key_sleepers+fac_accident_record
```

덮개에 비친 나디아는 뭘 하고 있었지?

### choice

```dialogue
set: fac_key_lost_people
dilation: 0
```

밖에서 ‘열림’ 버튼을 눌렀다.

#### reply

그 직후 기계가 멎고 덮개가 열렸다.

### choice

```dialogue
dilation: 0
```

방을 나갔다.

#### reply

버튼을 누를 때까지 얼굴이 유리에 비쳤다.

### choice

```dialogue
dilation: 0
```

챔버 옆에 수건을 가져왔다.

#### reply

수건을 받쳐 줄 때는 이미 덮개가 열려 있었다.

## scene gate2_talk

```dialogue
trigger: gate:fac_gate_2
```

깨어날 시간이 돼서 저절로 열린 줄 알았다. 나디아가 밖에서 열어 준 거였구나.

### choice

```dialogue
emotion: guarded
goto: gate2_follow
need: fac_key_lost_people|fac_unaware
set: fac_gate_2|fac_names_respected
```

덮개가 열렸을 때, 전 어땠어요?

#### reply

"한참을 가만히 계시다가 눈꺼풀이 조금 떨렸어요."

#### reply

"그제야 안심이 됐어요."

### choice

```dialogue
emotion: anxious
goto: gate2_echo
need: fac_key_lost_people|fac_unaware
set: fac_gate_2|fac_exposed|fac_rescue_sent
```

‘열림’을 누를 때 유리에 얼굴이 비쳤어요. 나디아 씨가 연 거죠?

#### reply

"…네. 제가 열었어요. 눈도 못 뜨셨는데 어떻게…."

#### reply

"통화도 끊은 줄 알았는데, 그쪽에서 갑자기 챔버를 열었냐고 물었어요."

#### reply

"어디까지 들었을지 무서웠어요."

### choice

```dialogue
emotion: guarded
goto: gate2_guard
need: fac_key_lost_people|fac_exposed
```

제가 먼저 아는 척해서 놀라셨죠.

#### reply

"……저한테만 보였던 걸 어떻게 알고 계세요?"

## scene gate2_guard

나디아가 의자를 뒤로 민다.

### choice

```dialogue
emotion: calm
goto: gate2_follow
need: fac_key_lost_people|fac_exposed
set: fac_gate_2|fac_names_respected
```

전 기계가 저절로 멈춘 줄 알았어요. 그때 얘기를 듣고 싶어요.

#### reply

"덮개가 열리고 눈꺼풀이 움직이셨어요. 그제야 안심했어요."

### choice

```dialogue
need: fac_key_lost_people|fac_exposed
ending: fail
```

직접 버튼을 눌러 놓고 언제까지 숨길 겁니까?

#### reply

"처음부터 제 대답은 필요 없으셨네요."

## scene gate2_follow

나디아가 열린 챔버를 바라본다.

### choice

```dialogue
emotion: sad
goto: gate2_press
```

왜 그렇게 안도하셨어요?

#### reply

"전에도 누군가 저 안에서 눈을 떠 주길 기다린 적이 있어요."

### choice

```dialogue
emotion: sad
goto: gate2_press
```

제가 눈을 뜨기 전에 왜 나가셨어요?

#### reply

"복도에서 발소리가 들렸어요. 저랑 같이 있는 걸 누가 볼까 봐…."

### choice

```dialogue
ending: fail
```

나한테 무슨 짓을 했는지부터 말해요.

#### reply

"……살아 계신 것만 확인하고 갈걸 그랬어요."

## scene gate2_press

처음으로 나디아가 내 눈을 똑바로 바라본다.

### choice

```dialogue
emotion: sad
goto: gate2_echo
```

나디아 씨가 저를 깨운 거죠?

#### reply

"네. 제가 직접 열었어요."

#### reply

"눈을 뜨기 직전에… 꿈을 꾸시는 것 같았어요."

### choice

```dialogue
emotion: sad
goto: gate2_echo
```

아까 왜 그렇게 제 얼굴을 살폈어요?

#### reply

"제가 챔버를 열었을 때도 아직 꿈을 꾸고 계신 것 같았어요."

#### reply

"누구를 보고 계셨을까요, 그때."

## scene gate2_echo

꿈속에서 아내가 물었다. ‘나 알아보겠어요?’

그때 내 얼굴을, 나디아가 보고 있었다.

### choice

```dialogue
emotion: sad
need: fac_dream_yes
goto: gate2_count
```

제가… 뭐라고 대답했어요?

#### reply

"‘당연하지.’ 작은 소리로 딱 한마디요."

#### reply

"그런데 막상 저를 보셨을 땐 모른다고 고개를 저으시더라고요."

### choice

```dialogue
emotion: sad
need: fac_dream_who
goto: gate2_count
```

잠결에 뭐라고 말했나요, 제가?

#### reply

"‘누구세요?’ 하셨어요."

#### reply

"그래서 제 소개를 하려는데, 아직 눈을 감고 계시더라고요."

### choice

```dialogue
emotion: sad
need: fac_dream_quiet
goto: gate2_count
```

그때 제가 무슨 말이라도 했어요?

#### reply

"아뇨. 입술만 달싹이시다가…."

#### reply

"눈을 감고 계신데 눈물이 한 줄 흘렀어요. 닦아 드릴까 하다가 말았어요."

## scene gate2_count

나는 꿈 얘기를 꺼내는 대신, 왜 하필 오늘 나를 깨웠느냐고 물었다.

"한 번은 그냥 기다리라는 말을 들었어요. 그래서 기다렸고요."

"제가 도착했을 땐 한 분씩 숨이 멎고 있었어요. 휴면실 7열에 계시던 스무 분을 다 잃었죠."

"그분들 깨어나시면 제가 먼저 아침 인사를 해 드릴 거라고 했더니, 동료 하나가 그러더라고요."

"‘인간들은 저렇게 자고 있을 때가 제일 나아.’"

나는 꿈에서 깬 뒤 처음으로, 문이 잠겨 있는지 확인했다.

### choice

```dialogue
emotion: sad
```

오늘은 제가 그분들처럼 될까 봐 절 깨우셨어요?

#### reply

"네. 오늘도 깨우지 말고 기다리라고 하더라고요."

#### reply

"이번엔 그 말을 듣자마자 뛰었어요. 여기까지."

### choice

```dialogue
emotion: guarded
need: fac_rescue_sent
set: fac_rescue_receipt
```

아까 통화하던 상대가 그 말을 한 동료였어요?

#### reply

"네. 그 목소리를 제가 어떻게 잊겠어요."

#### reply

"오늘은 저한테 먼저 깨우지 말라고 했어요. 그날처럼요."

## scene gate2_question

```dialogue
trigger: gate_question:fac_gate_2
```

내 챔버를 연 건 누구였지?

## scene combine_new_wound

```dialogue
trigger: combine:fac_spec_sheet+fac_soot
```

동료가 챔버를 열었냐고 묻자 나디아는 뭐라고 했지?

### choice

```dialogue
dilation: 0
```

나를 바꿔 주겠다고 했다.

#### reply

나디아는 혼자 동료에게 대답했다.

### choice

```dialogue
dilation: 0
```

자기가 열었다고 했다.

#### reply

열린 덮개를 보면서도 닫혀 있다고 말했다.

### choice

```dialogue
set: fac_key_new_wound
dilation: 0
```

아직 닫혀 있다고 했다.

## scene combine_self_wound

```dialogue
trigger: combine:fac_key_new_wound+fac_night_torch
```

그 동료가 나에 대해 확인하라고 한 건 뭐였지?

### choice

```dialogue
dilation: 0
```

내가 몇 년도인지 아는지.

#### reply

동료는 날짜를 묻지 않았다.

### choice

```dialogue
set: fac_key_self_wound
dilation: 0
```

내가 나디아를 알아보는지.

### choice

```dialogue
dilation: 0
```

내가 내 이름을 아는지.

#### reply

나디아는 내게 자기 얼굴이 낯익은지 물었다.

## scene gate3_open

```dialogue
trigger: gate:fac_gate_3
```

‘저를 아세요?’

### choice

```dialogue
need: fac_key_self_wound
set: fac_gate_3
```

나디아를 알아보면 다시 잠들게 하라는 말

## scene gate3_question

```dialogue
trigger: gate_question:fac_gate_3
```

내가 어떤 대답을 했다면 다시 잠들었을까?

## line @abyss

문 안쪽에서 누군가 힘겹게 헛구역질을 한다. 내가 낸 소리다.

닫힌 문 앞에서 나디아가 이어폰을 뺀다.

## ending truth

```dialogue
situation: 나디아가 문 앞에서 한 말을 듣는다.
```

"…저를 아세요?"

한 번. 또 한 번. 나디아가 같은 말을 연습한다.

"제발, 모른다고 해 주세요."

나디아가 문을 열고 불을 켠다.

"…오경보가 아니었군요."

꿈에서 마지막으로 들은 말이 겹친다.

‘눈을 뜨면, 나를 모른다고 해줘요.’

## ending fail

```dialogue
situation: 나디아가 시선을 돌린다.
```

"그만할게요."

푸른빛이 꺼진다. 눈앞에 있던 챔버가 사라진다.

## fusion fac_key_elsewhere

```dialogue
question: 나디아가 처음 왔을 때 챔버는 이미 열려 있었을까?
conclusion: 내가 잠든 동안 나디아가 챔버의 유리를 닦았다.
```

김이 서렸어

얼굴이 보여

그을음이 묻었네

닦아야 하는데

## fusion fac_key_answered

```dialogue
question: 나디아는 어디에서 통화하고 있었지?
conclusion: 덮개가 닫혀 있을 때 나디아는 유리 너머로 나를 보며 통화했다.
```

안 끊겼어

어디까지 들었지

제발 조용히

## fusion fac_key_lost_people

```dialogue
question: 나를 잠에서 깨운 건 누구였을까?
conclusion: 나디아가 밖에서 ‘열림’을 눌렀다. 그때 기계가 멎고 내 챔버가 열렸다.
```

아직 숨을 쉬어

열렸다

눈꺼풀이 움직여

이번엔 늦지 않았어

## fusion fac_key_self_wound

```dialogue
question: 왜 처음 보자마자 나한테 자기를 아느냐고 물었을까?
conclusion: 내가 나디아를 알아보면 다시 재우라는 말이 있었다.
```

## line @panic

어디까지 보셨지

그 말은 안 돼

다 들렸을까

아직 안 돼

눈을 마주치면

문밖에 누가 있어

제발

모른다고 해 줘요

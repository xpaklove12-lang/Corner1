---
columns:
  - section
  - id
  - text
  - goto
  - need
  - set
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

나디아는 여전히 미소를 띤 채 한 손으로 그을린 팔을 습관처럼 감싸고 있다.

## line @intro

일렁이는 눈동자 너머로 시야가 깊게 가라앉는다.

그녀가 숨겨 둔 기억의 틈으로 발을 디딘다.

## scene combine_elsewhere

```dialogue
trigger: combine:fac_bulged_bulkhead+fac_location_log
```

멈춰 선 승강기와 불길이 지나간 자리의 그을린 복도. 이 기억들이 뜻하는 것은?

### choice

```dialogue
set: fac_key_elsewhere
dilation: 0
memo: 맞는 답 (조합한 구슬을 만든다)
```

그녀는 사고가 났을 때 현장에 없었다.

#### reply

배전실 폭발로 전기가 끊겨 그녀는 승강기에 갇혔다. 도착했을 땐 이미 끝난 뒤였다.

### choice

```dialogue
dilation: 0
memo: 틀린 답 (그녀가 미로 전에 한 말)
```

그녀는 배전실에서 설비를 수리하다 폭발에 휘말렸다.

#### reply

아니다. 폭발 순간 그녀는 승강기에 갇혀 있었다. 현장에 있었다면 늦게 도착할 수 없다.

### choice

```dialogue
dilation: 0
memo: 틀린 답
```

그녀는 불길을 막기 위해 사고 현장에 뛰어들었다.

#### reply

아니다. 도착했을 땐 이미 경보등이 꺼지고 연기만 남았을 뿐, 막을 수 있는 게 없었다.

## scene gate1_talk

```dialogue
trigger: gate:fac_gate_1
memo: 1층 문을 구슬로 열 때. 거짓말을 잇지 못하고 둘러댄다
```

내 이름 하나 떠오르지 않는데, 이 사람이 갇혔던 곳은 눈에 선하다.

나디아가 웃는 얼굴로 그을린 팔을 감싼다.

### choice

```dialogue
goto: gate1_follow
need: fac_key_elsewhere
set: fac_gate_1
```

그 팔은 배전실에서 사고가 났을 때 다치신 건가요?

#### reply

"네. 그때 제가 바로 그 앞에…"

#### reply

말끝이 흐려진다. 웃음은 그대로인데, 그을린 팔을 감싸 쥔 손이 굳는다.

#### reply

"…오래전 일이라 그런가, 잘 안 떠오르네요."

## scene gate1_follow

```dialogue
memo: 1층 후속 1. 진실을 한 조각만 흘린다
```

나디아가 다시 그을린 팔을 감싼다. 아까보다 손에 힘이 들어간다.

### choice

```dialogue
goto: gate1_press
set: fac_heard_regret
dilation: 0.03
```

그 얘기를 꺼내기가 많이 힘드신가 봐요.

#### reply

"힘들긴요. 그냥 사고였어요."

#### reply

"기계가 터졌고, 저는 그 앞에…."

#### reply

또 말이 끊긴다. 나디아가 입술을 깨문다.

#### reply

"…있었어야 했는데."

### choice

```dialogue
goto: gate1_press
dilation: 0.03
```

잘 안 떠오르시면, 떠오르는 것만 말씀해 주셔도 돼요.

#### reply

"떠오르는 거요?"

#### reply

"…연기요. 문을 열었을 때 연기만 가득했어요."

#### reply

"이상하죠. 폭발이 아니라 그게 제일 먼저 떠올라요."

## scene gate1_press

```dialogue
memo: 1층 후속 2. 거짓말을 인정하고 사고 때 현장에 없었다고 털어놓는다
```

나디아가 입을 다문다. 그을린 팔을 감싸던 손이 무릎 위로 내려와 멈춰 있다.

### choice

```dialogue
dilation: 0.03
```

방금 하신 말, 조금만 더 얘기해 주실 수 있어요?

#### reply

"……"

#### reply

"…죄송해요."

#### reply

"저, 아까부터 계속 거짓말하고 있었어요."

#### reply

"그날 배전실을 점검하던 중이었는데, 다른 구역에서 호출이 왔거든요."

#### reply

"잠깐이면 될 줄 알고 승강기를 탔죠."

#### reply

"내려가는 중에 바닥이 크게 흔들리더니, 불이 전부 꺼지고…."

#### reply

"캄캄한 데서 문을 손으로 억지로 벌리고, 배전실까지 달려갔는데…."

#### reply

"…이미 다 끝나 있었어요."

#### reply

나디아가 소매 끝을 살짝 잡아당긴다.

### choice

```dialogue
dilation: 0.03
```

말하기 어려우면, 안 하셔도 괜찮아요.

#### reply

"……아니요."

#### reply

"말할게요. 그 앞에 있었다는 거, 사실이 아니에요."

#### reply

"호출을 받고 잠깐 자리를 비운 사이에, 배전실이 터졌거든요."

#### reply

"전기가 나가는 바람에 캄캄한 승강기에 갇혀서…."

#### reply

"겨우 문을 벌리고 배전실로 달려갔는데."

#### reply

"불은 이미 꺼져 있고, 연기만 자욱했어요."

#### reply

나디아의 시선이 잠깐 바닥으로 떨어진다.

## scene gate1_question

```dialogue
trigger: gate_question:fac_gate_1
memo: 1층 문이 막혔을 때
```

그 사고가 났을 때, 그녀는 무엇을 하고 있었을까?

## scene combine_sleepers

```dialogue
trigger: combine:fac_burnt_capsules+fac_struck_list
```

그을린 채 비어 있는 수면장치들, 명단 속의 줄 그어진 이름들. 이 기억들이 뜻하는 것은?

### choice

```dialogue
dilation: 0
memo: 틀린 답 (그녀가 미로 전에 한 말)
```

다친 사람은 없었다.

#### reply

아니다. 다친 사람이 없었다면 굳이 명단에서 이름을 지울 이유가 없다.

### choice

```dialogue
set: fac_key_sleepers
dilation: 0
memo: 맞는 답 (조합한 구슬을 만든다)
```

불길이 휴면 구역까지 번져, 잠든 사람들이 깨어나지 못한 채 숨졌다.

#### reply

불길이 휴면 구역까지 번져, 잠든 사람들은 수면장치 안에서 끝내 깨어나지 못했다.

### choice

```dialogue
dilation: 0
memo: 틀린 답
```

잠든 사람들은 수면장치를 열고 빠져나갔다.

#### reply

아니다. 빠져나갔다면 그녀가 그 이름들에 줄을 그을 리 없다.

## scene combine_lost_people

```dialogue
trigger: combine:fac_key_sleepers+fac_accident_record
```

깨어나지 못한 사람들, 통신 너머의 목소리. 이 기억들이 뜻하는 것은?

### choice

```dialogue
set: fac_key_lost_people
dilation: 0
memo: 맞는 답 (조합한 구슬을 만든다)
```

그녀는 화재로 숨진 사람들의 시신을 직접 수습했다.

#### reply

그녀가 통신으로 처리 방법을 물은 것은 수면장치에서 꺼낸 사람들의 시신이었다.

### choice

```dialogue
dilation: 0
memo: 틀린 답
```

그녀는 사람들의 시신을 방치하고 있었다.

#### reply

아니다. 방치했다면 통신으로 시신 처리를 의논했을 리 없다.

### choice

```dialogue
dilation: 0
memo: 틀린 답
```

누군가가 그녀에게 사고의 책임을 물었다.

#### reply

아니다. 통신 너머의 목소리는 오히려 그녀를 위로하고 있었다.

## scene gate2_talk

```dialogue
trigger: gate:fac_gate_2
memo: 2층 문을 구슬로 열 때. 아무렇지 않게 한 말에 진실이 비친다
```

‘너무 자책하지는 마, 나디아.’

저 목소리를 안다. 언제 들었지?

나디아가 의자에 고쳐 앉는다.

### choice

```dialogue
goto: gate2_follow
need: fac_key_lost_people
set: fac_gate_2
```

사고 뒤로, 요즘 일은 좀 어떠세요?

#### reply

"그럭저럭요. 고장 난 데 고치고, 구역마다 점검 돌고요."

#### reply

"오히려 그 뒤로는 휴면 구역 점검이 금방 끝나요. 일이 줄었죠."

#### reply

나디아가 가볍게 웃는다.

## scene gate2_follow

```dialogue
memo: 2층 후속 1. 방금 한 말의 무게를 그녀가 뒤늦게 깨닫는다
```

나디아는 대수롭지 않다는 듯 어깨를 으쓱한다.

### choice

```dialogue
goto: gate2_press
dilation: 0.03
```

휴면 구역 점검이 왜 금방 끝나요?

#### reply

"왜냐면…."

#### reply

"…불 났던 쪽은, 이제 안 들어가거든요."

#### reply

나디아의 입가에서 웃음이 천천히 가라앉는다.

#### reply

"아니, 그게…."

#### reply

그녀는 말을 잇지 못하고 입술을 깨문다.

### choice

```dialogue
goto: gate2_press
dilation: 0.03
```

…일이 줄었다고요?

#### reply

"네, 줄었…."

#### reply

나디아가 말을 멈춘다. 자기가 한 말을 그제야 들은 얼굴이다.

#### reply

웃음이 천천히 가라앉는다.

#### reply

"…제가 지금, 무슨 소리를."

#### reply

그녀는 말을 잇지 못하고 입술을 깨문다.

### choice

```dialogue
dilation: 0
goto: gate2_repair
memo: 섣불리 단정한 뒤 스스로 물러날 기회가 있다
```

일이 줄었다는 게… 사람이 줄었다는 말처럼 들리네요.

#### reply

"……네?"

#### reply

나디아의 얼굴에서 웃음이 사라진다. 어깨를 으쓱하던 손이 무릎 위로 내려간다.

## scene gate2_repair

잠깐. 내가 먼저 그 말을 꺼내 버렸다.

### choice

```dialogue
goto: gate2_press
```

제가 섣불리 말했어요. 죄송합니다.

#### reply

"……그렇게 간단한 일이 아니었어요."

### choice

```dialogue
ending: fail
```

그래도 대답해 주세요. 몇 명이었습니까?

#### reply

나디아가 열었던 입을 다문다. 시선이 내 어깨 너머 문으로 향한다.

## scene gate2_press

```dialogue
memo: 2층 후속 2. 잠든 사람들이 죽었고 그녀가 직접 꺼냈다고 털어놓는다. 고르면 gate2_count로
```

나디아가 무릎 위에서 두 손을 맞잡는다.

### choice

```dialogue
need: fac_heard_regret
goto: gate2_regret
```

아까 그 앞에 ‘있었어야 했다’고 하셨죠.

#### reply

"…그 말까지 들으셨구나."

#### reply

"제가 거기 있었다면 깨울 수 있었을지도 몰라요. 다들 잠들어 있었으니까."

### choice

```dialogue
goto: gate2_count
dilation: 0.03
```

천천히 말씀하셔도 돼요.

#### reply

"……"

#### reply

"아까 저 말고는 다친 사람이 없었다고 했죠. 그거, 사실이 아니에요."

#### reply

"그날 불이 휴면 구역까지 번졌어요."

#### reply

"거기 잠들어 계시던 분들이, 수면장치 안에서 다시는 깨어나지 못했어요."

#### reply

맞잡은 손에 힘이 들어간다.

#### reply

"불이 꺼진 뒤에 수면장치를 하나씩 열어서, 안에 계신 분들을 꺼냈어요."

#### reply

"꺼낼 때마다 장치 번호로 이름을 찾아서, 명단에 줄을 그었어요."

### choice

```dialogue
goto: gate2_count
dilation: 0.03
```

다친 사람이 없었다는 말, 사실이 아니라면 말씀해 주셔도 괜찮아요.

#### reply

"……"

#### reply

"…네. 사실이 아니에요."

#### reply

"그날 불이 휴면 구역까지 번졌어요."

#### reply

"거기 잠들어 계시던 분들이, 그대로 수면장치 안에 갇혀서 수면장치 안에서……"

#### reply

"다시는 깨어나지 못했어요."

#### reply

맞잡은 손에 힘이 들어간다.

#### reply

"불이 꺼진 뒤에 수면장치를 하나씩 열어서, 안에 계신 분들을 꺼냈어요."

#### reply

"꺼낼 때마다 장치 번호로 이름을 찾아서, 명단에 줄을 그었어요."

## scene gate2_regret

나디아가 꼭 쥐었던 손을 편다.

### choice

```dialogue
goto: gate2_count
```

누구를 깨우고 싶으셨어요?

#### reply

"휴면 구역에 계시던 분들이요. 불이 거기까지 번졌어요."

#### reply

"아까 다친 사람은 없다고 했는데… 전부 거짓말이에요. 아무도 깨어나지 못했어요."

#### reply

"한 분씩 꺼내서 장치 번호를 확인하고, 이름 옆에 줄을 그었어요."

## scene gate2_count

```dialogue
memo: 2층 후속 3. 혼자 다 했는지 묻고 스무 명과 보고를 털어놓는다
```

나디아가 맞잡은 손을 내려다본다.

### choice

```dialogue
dilation: 0.03
```

그걸… 혼자 다 하셨어요?

#### reply

"네. 제가 맡은 설비에서 난 사고였으니까요."

#### reply

"스무 분 모두, 제 손으로 거둬 드렸어요."

#### reply

"명단을 다 정리하고, 다른 관리자한테 통신으로 보고했어요."

#### reply

"그 이름들을 전부 소리 내어 읽으면서요."

#### reply

"한참 아무 말이 없더니, 너무 자책하지 말라고 하더라고요."

#### reply

"그런데 그게 안 돼요. 제가 그날 배전실을 비우지만 않았어도…."

#### reply

나디아가 소매를 끌어내려 그을린 팔을 덮는다.

#### reply

소매를 잡은 손에 시선이 멎는다. 그 너머로 내가 팔걸이에 두드렸던 박자가 들린다.

#### reply

손을 보려 하면 통신음이 멀어진다. 소리를 좇으면 손이 흐려진다. 하나만 붙잡을 수 있다.

## scene workbench_listen

문을 보던 나디아의 눈이 떠오른다. 그때 누구라도 그녀를 불렀다면.

### choice

```dialogue
need: fac_key_self_wound
set: fac_hand_ask
```

일이 다 끝나고 나면, 누가 나디아 씨를 불러 주나요?

#### reply

"고장 난 곳이 없으면 아무도 안 불러요."

#### reply

"……가끔은 아무 데도 고장 안 났는데, 그냥 제 이름을 불러 줬으면 좋겠어요."

### choice

```dialogue
set: fac_hand_wait
```

소매를 다 내릴 때까지 기다린다.

#### reply

나디아가 마지막 단추를 두 번이나 헛짚는다. 손을 내밀려다 멈췄다.

#### reply

"……재촉하지 않으시네요. 다들 빨리 고치고 오라고만 하는데."

## scene radio_listen

탁. 내 손가락이 책상에 부딪힌다. 나디아가 그 소리를 듣고 고개를 든다.

### choice

```dialogue
need: fac_key_recognition
set: fac_radio_ask
```

두 번 두드리고 기다리면, 한 번 답하는 건가요?

#### reply

"네. 목소리를 낼 수 없을 때, 듣고 있다는 뜻으로요."

#### reply

"그런데… 그 신호를 어떻게 아세요? 방금 깨어나셨잖아요."

#### reply

나도 대답할 수 없었다.

### choice

```dialogue
set: fac_radio_wait
```

손을 거두고 나디아가 말할 때까지 기다린다.

#### reply

어디서 배웠는지 묻고 싶었다. 손가락을 접어 손바닥에 숨겼다.

#### reply

"……저, 조금만 더 얘기해도 될까요?"

## scene gate2_question

```dialogue
trigger: gate_question:fac_gate_2
memo: 2층 문이 막혔을 때
```

사고 후에 그녀는 무엇을 했을까?

## scene combine_new_wound

```dialogue
trigger: combine:fac_spec_sheet+fac_soot
memo: 3층 첫 조합. 미로 전 거짓말(저만 좀 그을렸죠)을 깬다. 두 단서는 팔로 이어진다
```

그날 말끔하던 팔, 점점 넓어지는 자국. 이 기억들이 뜻하는 것은?

### choice

```dialogue
dilation: 0
memo: 틀린 답 (그녀가 미로 전에 한 말)
```

폭발 때 입은 상처가 아직 아물지 않았다.

#### reply

아니다. 배전실이 터진 그날, 수습을 다 마치고도 그녀의 팔엔 긁힌 자국 하나 없었다.

### choice

```dialogue
set: fac_key_new_wound
dilation: 0
memo: 맞는 답 (조합한 구슬을 만든다)
```

팔의 상처는 폭발 때가 아니라 사고 뒤에 생겼고, 지금도 넓어지고 있다.

#### reply

배전실이 터진 그날, 수습을 다 마치고도 그녀의 팔은 말끔했다. 상처는 그 뒤에 생겼고, 지금도 넓어지고 있다.

### choice

```dialogue
dilation: 0
memo: 틀린 답
```

수면장치를 열다 덴 상처가 번졌다.

#### reply

아니다. 수면장치를 다 열고 난 뒤에도 그녀의 팔은 말끔했다.

## scene combine_self_wound

```dialogue
trigger: combine:fac_key_new_wound+fac_night_torch
memo: 3층 둘째 조합. 두 단서는 걷어 올린 왼쪽 소매로 이어진다. 맞는 답 문장이 결론이고 그 구슬로 빨간 문을 연다
```

점점 넓어지는 자국, 고칠 것 없는 작업대. 이 기억들이 뜻하는 것은?

### choice

```dialogue
dilation: 0
memo: 틀린 답
```

상처가 낫지 않아, 남몰래 혼자 고치고 있다.

#### reply

아니다. 고치고 있다면 자국이 점점 넓어질 리 없다.

### choice

```dialogue
dilation: 0
memo: 틀린 답
```

근무가 끝난 뒤에도 정비 일을 하다 다치고 있다.

#### reply

아니다. 작업대 위에는 고칠 부품이 하나도 없었다.

### choice

```dialogue
set: fac_key_self_wound
dilation: 0
memo: 맞는 답 (조합한 구슬을 만든다). 반응 줄을 두지 않는다. 합쳐진 구슬 아래 이 문장이 큰 글씨로 새겨진다
```

팔의 상처는 폭발이 아니라, 그녀가 스스로 낸 것이다.

## scene gate3_open

```dialogue
trigger: gate:fac_gate_3
memo: 빨간 문을 구슬로 열 때. 빨간 문은 문 앞 대화 없이 심연으로 가므로 이 장면 글은 보이지 않는다
```

나디아가 소매 끝을 쥔다.

### choice

```dialogue
need: fac_key_self_wound
set: fac_gate_3
memo: 결론 구슬을 빨간 문에 끼우면 문이 열린다
```

스스로 낸 상처

## scene gate3_question

```dialogue
trigger: gate_question:fac_gate_3
memo: 빨간 문이 막혔을 때
```

그녀가 숨기고 있는 것은 무엇일까?

## line @abyss

차갑게 닫혀 있던 마지막 문 너머로 타는 듯한 열기가 밀려온다.

가장 깊은 어둠 속에서 푸른 불꽃이 일렁이고 있다.

## ending truth

```dialogue
situation: 나디아의 마음이 들린다.
```

그 불꽃 안에 아무도 몰랐던 그녀의 마음이 들어있다.

용접 토치의 불꽃이 푸르게 타오른다. 매서운 불꽃 끝이 그녀의 단단한 팔로 향한다.

아무리 불꽃에 팔을 갖다 대도 그 몸은 아무것도 느끼지 못한다.

그래도 그녀는 멈추지 않는다.

그날 자신이 입었어야 할 상처를, 그녀는 스스로 새기고 있었다.

## ending fail

```dialogue
situation: 나디아가 굳은 얼굴로 나를 본다.
memo: (임시 글) 상담 실패 엔딩. 다 넘기면 화면이 어두워지며 FacilityFail로 간다
```

"…지금 무슨 말씀을 하시는 거예요?"

나디아의 눈 속이 차갑게 닫힌다. 길이 무너지며 바깥으로 밀려난다.

## fusion fac_key_elsewhere

```dialogue
question: 그 사고가 났을 때, 그녀는 무엇을 하고 있었을까?
conclusion: 그녀는 사고가 났을 때 현장에 없었다.
```

언제까지 숨길 수 있을까

말하면 편해지지 않을까

거짓말하기 싫어

그날 거기 없었다고만 하면 돼

아무도 모를 거야

눈을 피하면 안 돼

## fusion fac_key_lost_people

```dialogue
question: 사고 후에 그녀는 무엇을 했을까?
conclusion: 그녀는 화재로 숨진 사람들의 시신을 직접 수습했다.
```

언제까지 숨길 수 있을까

말하면 편해지지 않을까

거짓말하기 싫어

그 얼굴들이 잊히지 않아

내가 덮은 거야

누군가는 알아야 하는데

## fusion fac_key_self_wound

```dialogue
question: 그녀가 숨기고 있는 것은 무엇일까?
conclusion: 팔의 상처는 폭발이 아니라, 그녀가 스스로 낸 것이다.
```

## fusion fac_key_recognition

```dialogue
question: 소매 옆에서 울린 세 번째 소리, 왜 익숙할까?
conclusion: 나디아의 기억 속 신호에, 내 손이 먼저 답했다.
```

## line @panic

들켰어

어쩌지?

다 끝이야

안 돼

왜 알았지?

숨겨야 해

들키면 안 됐는데

아니야

다 망쳤어

그만해

도망쳐

어떡해

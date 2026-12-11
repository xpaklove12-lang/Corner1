---
columns:
  - section
  - id
  - text
  - goto
  - dilation
  - ending
  - emotion
  - back
  - situation
  - memo
  - after
---

## line @greet

```dialogue
memo: 처음 마주 앉자마자 나오는 줄. 미로 중 두 번 털어놓은 뒤라 들여다본 줄은 몰라도 경계가 풀려 있다
```

나디아가 눈을 몇 번 깜빡이더니, 나를 마주 본다.

"…제가 왜 이런 얘기까지 했는지 모르겠네요."

"누구든 마주 앉으면 결국 속마음을 털어놓게 된다더니. 그 말, 진짜였나 봐요."

## line @idle

```dialogue
memo: 기다릴 때 상황 칸
```

나디아가 손가락으로 책상 모서리를 톡톡 두드린다.

## line @intro

```dialogue
memo: 만남 화면에 처음 들어왔을 때 첫 문구
```

나디아가 맞은편에 앉아 있다. 방금 전 그녀의 기억 속에서 본 불꽃이 아직 눈앞에 남아 있다.

## line @alone

```dialogue
memo: 나디아가 나가 혼자 남았을 때. 다 넘기면 모니터로 기록을 쓴다
```

문이 닫히고, 방 안이 조용해진다.

그녀가 앉아 있던 의자가 조금 비뚤어진 채 남아 있다.

처음 만났을 때부터 그녀는 내내 웃고 있었다.

그 웃음 뒤에서, 아프지도 않은 팔에 몇 번이고 불을 대면서.

오늘 털어놓은 만큼은, 그 무게가 조금 가벼워졌을까.

……

모든 것이 의문투성이다.

아직 도착하지도 않았는데, 나는 왜 깨어난 걸까.

그리고 그녀의 눈 속에서 보았던 것들. 그건 대체 무엇이었을까.

책상 위 컴퓨터가 켜져 있다. 그녀가 고쳐 놓은 그대로다.

방금 했던 대화의 내용을 정리해 보자.

## scene arm

```dialogue
memo: 팔. 미로 1층에서 현장에 없었다고 털어놓았으니 팔이 폭발 때 다친 게 아님을 묻는다
```

내가 시선을 거두지 않자, 나디아가 소매 끝을 끌어당긴다. 그을린 자국은 이번에도 다 가려지지 않는다.

### choice

```dialogue
goto: why
dilation: 0.03
emotion: anxious
```

그럼 그 팔은….

#### reply

"……"

#### reply

"이건 사고 때 생긴 게 아니에요. 제가 했어요. 작업할 때 쓰는 토치로."

### choice

```dialogue
goto: why
dilation: 0.03
emotion: anxious
```

(아무 말 없이 기다린다)

#### reply

한참 뒤에야 그녀가 팔을 감싼다.

#### reply

"…이 상처, 사고 때 생긴 거 아니에요."

#### reply

"제가 했어요. 작업할 때 쓰는 토치로."

## scene why

```dialogue
back: none
memo: 아프지 않다
```

나디아는 애써 괜찮은 척 미소 지으려다가 입술을 꾹 다문다.

### choice

```dialogue
goto: cause
dilation: 0.03
emotion: sad
```

왜 그러셨어요?

#### reply

"견딜 수가 없었어요. 저 때문에 그 사람들이 그렇게 됐는데."

#### reply

"그런데 하나도 아프지 않더라고요. 이 몸은 통증 같은 걸 못 느끼니까."

#### reply

"그걸 알면서도, 몇 번이고 그랬어요."

### choice

```dialogue
goto: cause
dilation: 0.03
emotion: sad
```

나디아 씨 잘못이 아니에요.

#### reply

"……"

#### reply

"그날 그 승강기만 타지 않았어도."

#### reply

"제가 그 자리에 있었으면 뭐라도 할 수 있었을 거예요."

## scene cause

```dialogue
back: none
memo: 원인. 진짜 원인은 다음 상담에서 밝힌다
```

나디아가 시선을 떨군다.

### choice

```dialogue
goto: repair
dilation: 0.03
```

그 사고, 원인이 뭐였어요?

#### reply

"기록엔 설비 노후로 돼 있어요. 그래서 계속 제 탓이라고만 생각했고요."

#### reply

"그런데 이상해요. 매일 보던 배전실인데, 그런 징후는 하나도 없었거든요."

#### reply

"내가 점검을 제대로 못했던 걸까."

#### reply

"아니면…."

#### reply

"사실은 내가 모르는 다른 일이 있었던 게 아닐까…."

#### reply

손가락이 책상 모서리 위에서 멈춘다. 그 의문이 그녀 마음속에 무겁게 가라앉아 있었던 것 같다.

## scene repair

```dialogue
back: none
memo: 고치지 않은 이유
```

나디아가 다시 웃는다. 이번에는 아무것도 가리지 못하는 웃음이다.

### choice

```dialogue
goto: rule
dilation: 0.03
emotion: relieved
```

그 상처, 왜 고치지 않고 그대로 두셨어요?

#### reply

"고치려면 얼마든지 고칠 수 있어요. 부품 하나 갈면 끝나니까요."

#### reply

"그런데 이것마저 새것으로 바꾸면, 저만 아무 일 없었던 것처럼 되잖아요."

#### reply

"말하고 나면 좀 가벼워질 줄 알았는데. 생각보다 무겁네요."

## scene rule

```dialogue
back: none
memo: 상담가로서 건네는 말
```

나디아가 의자 등받이에 몸을 기대며 숨을 길게 내쉰다.

### choice

```dialogue
goto: first
dilation: 0
emotion: relieved
```

그 무게, 이제 혼자 짊어지지 않으셔도 돼요.

#### reply

"……"

#### reply

"참 낯간지러운 말을 하시네요."

#### reply

"그래도."

#### reply

"그런 말을 들으니까, 정말 조금은 가벼워진 것 같아요."

#### reply

그녀가 웃으며 소매로 팔을 덮는다. 입꼬리가 조금 떨린다.

#### reply

"……"

#### reply

"그러고 보니…"

### choice

```dialogue
goto: first
dilation: 0
emotion: relieved
```

앞으로 그 팔에 불을 대고 싶어지면, 대신 여기로 와 주세요.

#### reply

"……"

#### reply

"…약속은 못 해요."

#### reply

"그래도, 노력은 해 볼게요."

#### reply

그녀가 웃으며 소매로 팔을 덮는다. 입꼬리가 조금 떨린다.

#### reply

"……"

#### reply

"그러고 보니…"

## scene first

```dialogue
back: none
memo: 고백 뒤 3. 먼저 왔어야 할 수면장치 관리자. 고르면 computer로
```

나디아가 갑자기 문 쪽을 돌아본다.

### choice

```dialogue
goto: computer
dilation: 0
```

갑자기 왜 그러세요?

#### reply

"…이상하네요. 상담가님이 깨어나셨으면 가장 먼저 왔어야 할 사람은 사실 제가 아니거든요."

#### reply

"잠든 사람들을 언제 깨울지 정하는 것도 다른 관리자의 일이에요."

#### reply

"아마 알림도 그쪽으로 먼저 갔을 텐데, 감감무소식이네요."

#### reply

나디아의 시선이 문에서 책상 위 컴퓨터로 옮겨 간다.

#### reply

"…상담가님, 잠시 컴퓨터 좀 봐도 될까요?"

## scene computer

```dialogue
back: none
memo: 고백 뒤 4. 나디아가 컴퓨터를 고친다. 고르면 엔딩으로 상담이 끝난다
```

나디아가 벌써 의자에서 반쯤 일어나 있다.

### choice

```dialogue
dilation: 0
ending: truth
```

컴퓨터요?

#### reply

"네, 잠깐이면 돼요."

#### reply

나디아가 책상 앞으로 와 컴퓨터 덮개를 연다.

#### reply

"역시. 이 방 회선이 끊겨 있었네요. 알림이 저한테만 온 것도 그래서였고요."

#### reply

"여기 잇고… 신호 다시 잡으면…"

#### reply

"됐다."

#### reply

"오래 방치돼서 날아간 데이터도 좀 있는 것 같지만, 이제 문제없이 작동할 거예요."

## ending truth

"그럼, 저는 다시 일하러 가볼게요. 이야기 들어주셔서 감사했습니다."

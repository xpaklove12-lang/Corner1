---
columns:
  - section
  - id
  - text
  - goto
  - dilation
  - emotion
  - back
  - speaker
  - sound
  - memo
---

## line @wake

…

...차갑다. 온 몸에서 한기가 느껴진다.

물이 빠지는 소리와 무언가의 뚜껑이 열리는 소리.

간신히 눈꺼풀을 들어올려보지만 여전한 암흑이다.

온 몸에는 아무런 힘도 들어가지 않는다.

여긴... 어디지?

### wake_choice @wake

```dialogue
goto: @wake.branch_2
```

동면 챔버

### wake_choice @wake

```dialogue
goto: @wake.branch_1
```

욕조

### wake_choice @wake

```dialogue
goto: @wake.branch_3
```

관

## line @wake.branch_2

```dialogue
goto: @wake.part_1
```

그래, 이 감각은... 분명 동면 챔버의 감각이다.

그런데 내가 왜 동면 챔버에 들어있는 거지?

## line @wake.branch_1

```dialogue
goto: @wake.part_1
```

물이 빠지는 소리...

욕조에서 깜박 잠에 들었던 건가.

그렇다면 뚜껑이 열리는 소리는 뭐였지?

## line @wake.branch_3

```dialogue
goto: @wake.part_1
```

설마.. 관 안인 건가?

죽은 줄 알고 넣었는데 살아있었다던가..

그렇다면 물 빠지는 소리는 뭐였지?

## line @wake.part_1

```dialogue
goto: @wake.part_2
```

우선은... 힘이 돌아오기를 기다리자.

얼마나 시간이 지났을까, 가까스로 몸을 일으켜 근처를 더듬어본다.

가장 먼저 손에 들어오는 건 푹신한 물체다. 더 만져보니 의자인 것 같다.

## line @wake.part_2

```dialogue
sound: DeadSwitch
```

벽을 더듬어 전등의 스위치를 찾는다. 껐다 켰다를 반복해보지만, 아무런 반응도 없다.

밀려오는 현기증에 의자로 돌아와 쓰러지듯 앉은 뒤, 그대로 눈을 감는다.

....

## line @wake.part_1

```dialogue
sound: FootstepsOutside
```

깨질 듯한 두통 사이로 문밖의 기척이 울려퍼진다.

불러 보려 해도 목이 잠겨 소리가 나오지 않는다.

<color=#FFD84D>"여긴가…?"</color>

문틈으로 여성스러우면서도 차가운 목소리가 새어들어온다.

## line @wake.part_1

```dialogue
sound: LightOn
```

얼마 지나지 않아 천장의 전등이 켜진다.

쏟아지는 빛이 눈을 찌른다. 반사적으로 눈을 감으며 고개를 돌린다.

이윽고 조심스레 눈을 뜨자, 낯선 공간의 모습이 눈 안에 들어온다.

## line @greet

```dialogue
memo: 처음 마주 앉자마자 나오는 줄. 큰따옴표 없는 줄은 주인공의 생각이고 있는 줄은 관리자의 말이다. 화면 글에 이름은 쓰지 않는다
```

상상도 못한 광경에 어리둥절해 하는 사이 문이 열리며 누군가 걸어들어온다.

차가워보이면서도 아직 얼굴 어딘가엔 앳됨을 간직한, 나이를 가늠하기 힘든 미인이다.

"…오경보가 아니었군요."

믿기 어렵다는 말투로 이야기하며, 그녀는 맞은편 의자에 앉았다.

걷어 올린 소매 아래 검게 그을린 팔뚝 사이로 금속이 언뜻 비친다.

"상담가님이 깨어나셨다는 알림을 받고 이번에도 오경보겠거니 했어요."

"백년이 넘는 기간 깨어나신 적이 없다보니, 매뉴얼 상으로만 존재하는 절차인 줄 알았거든요."

"아, 소개가 늦었네요. 이 우주선의 설비 관리를 맡고 있는 나디아라고 합니다."

그녀는 자기소개를 마치기가 무섭게 다음 말을 이어나갔다.

## scene greet_check

```dialogue
memo: 몸 상태. 고르면 이민선 설명 뒤 arm으로
```

"이제 막 깨어나셨을 텐데 몸은 좀 괜찮으세요?"

### choice

```dialogue
goto: special
dilation: 0
```

아무것도 기억이 나지 않는다.

#### reply

"그럴 수 있어요. 강제 해동 뒤 단기적인 기억상실은 세 명 중 한 명 꼴로 발생하는 흔한 증상이죠."

#### reply

"기본적인 정보부터 말씀드릴게요. 먼저 이곳은 우주개척용 이민선이에요. 공식 명칭은 'Biome Adaptation & Resource Acquisition Mission-07'이지만..."

#### reply

"보통은 앞글자를 따서 바람호라고 부른답니다."

#### reply

"필수 인력을 제외하면 보통은 도착할 때까지 동면 챔버에서 잠들어있죠."

#### reply

"특수한 상황에선 강제 해동을 하기도 하지만요. 지금처럼요."

#### reply

"상담실에는 별도의 동면 장치가 마련되어있다는 사실을 잊어서 냉동 챔버에 들르느라 늦었네요."

#### reply

```dialogue
speaker: player
```

갑작스러운 이야기가 쏟아지자 머리가 더 아파 오는 것 같다.

## scene special

```dialogue
back: -
memo: 플레이어의 특별함.
```

나디아가 내 얼굴을 살핀다. 걱정하는 눈빛인 듯도, 특유의 차가운 표정 때문인지 진찰에 가까운 눈빛인 듯도 하다.

### choice

```dialogue
goto: arm
dilation: 0
memo: ㄴ
```

"상담실이라고요...? 그럼 제가 상담가라는 건가요?"

#### reply

나디아는 고개를 끄덕였다.

#### reply

"상담가님에 관한 정보는 선내 데이터베이스에도 거의 적혀있지 않아 관리자인 저도 잘 안다고 할 수는 없지만..."

#### reply

"이런 비상 상황에 대비해 배치받으신 분이라면, 분명 뛰어난 상담가시겠죠."

#### reply

"기억 상실은 일시적인 부작용일 뿐이니, 조금 기다리시면 금방 회복될 겁니다. 너무 걱정하지 마세요."

#### reply

비상 상황이라는 건, 무언가 사고가 일어났다는 뜻인가?

## scene arm

```dialogue
back: -
memo: 그을린 팔. 어느 쪽을 골라도 폭발 이야기가 나오고 others로
```

아까부터 눈에 띄었던, 그녀의 그을린 팔뚝과도 관련이 있는 걸까.

### choice

```dialogue
goto: others
dilation: 0
```

비상 상황에 대비?

#### reply

"...자세한 내용은 기억이 돌아오시면 더 말씀드릴게요."

#### reply

```dialogue
speaker: player
```

질문과 함께 팔뚝으로 향한 시선을 느낀걸까, 그녀가 소매를 끌어내린다.

#### reply

"아, 이거요? 오래전 일인 데다, 보기엔 이래도 안쪽은 멀쩡하니 신경 쓰지 않으셔도 돼요."

### choice

```dialogue
goto: others
dilation: 0
```

팔을 심하게 다치신 것 같은데, 괜찮으신가요?

#### reply

"걱정해 주셔서 감사해요. 예전에 배전실에서 기계가 크게 터진 적이 있어서요."

#### reply

```dialogue
speaker: player
```

시선을 느낀 그녀가 소매를 끌어내린다.

#### reply

"오래전 일인 데다, 보기엔 이래도 멀쩡하니 신경 쓰지 않으셔도 돼요."

## scene others

```dialogue
back: -
```

그녀가 소매 위로 팔을 톡톡 두드린다. 옷 안에서 금속 소리가 난다.

### choice

```dialogue
goto: lie
dilation: 0
```

"혹시 지금 선내에 다른 문제는 없나요?"

#### reply

"아뇨, 딱히 상담가님이 신경 쓰실 만한 일은 없어요."

#### reply

```dialogue
speaker: player
```

대답을 마치는 찰나, 그녀의 시선이 아주 잠깐 내 눈을 피하여 공중을 향했다.

### choice

```dialogue
goto: lie
dilation: 0
```

다른 관리자분들은 어디 계신가요?

#### reply

"각자 맡은 구역이 있으니 어디선가 일하고 있겠죠. 저도 알림만 받고 바로 온 거라…."

#### reply

```dialogue
speaker: player
```

관리자끼리 서로 어디 있는지도 모른다니. 이래도 괜찮은 건가?

## scene lie

```dialogue
back: -
```

나디야가 슬슬 일어날 준비를 한다.

### choice

```dialogue
goto: @next
dilation: 0
emotion: guarded
```

그 사고 때, 다친 사람은 없었나요?

#### reply

"없었어요. 보다시피 저만 조금 다쳤죠."

#### reply

그 말을 하는 순간, 그녀의 눈 속에서 무언가가 일렁인다.

#### reply

나디아는 아무렇지 않은 듯 말을 잇는다.

#### reply

"어차피 아프지도 않은걸요. 이런 몸이라 편할 때도 있네요."

#### reply

...왜인지는 모르겠다.

#### reply

그냥 가볍게 흘려들을 수도 있는 이야기인데.

#### reply

내 안에서 무언가 외치고 있다.

#### reply

```dialogue
speaker: player
```

그녀가 진심을 얘기하고 있지 않다고.

#### reply

그녀의 눈 안을 들여다보면, 무언가 새로운 게 보일 것 같다는 직감이 든다.

#### reply

그녀가 말하고 있지 않는 무언가가.  (Space: 눈을 들여다본다)

### choice

```dialogue
goto: @next
dilation: 0
emotion: guarded
```

그 사고, 정말 단순한 기계 고장이었나요?

#### reply

"물론이죠. 다행히 저 말고는 다친 사람도 없었고요."

#### reply

그 말을 하는 순간, 그녀의 눈 속에서 무언가가 일렁인다.

#### reply

나디아는 아무렇지 않은 듯 말을 잇는다.

#### reply

"벌써 300년째 쉬지 않고 움직이고 있는 우주선이에요. 어디 한 군데쯤 크게 고장 나도 이상하지 않죠."

#### reply

...왜인지는 모르겠다.

#### reply

그냥 가볍게 흘려들을 수도 있는 이야기인데.

#### reply

내 안에서 무언가 외치고 있다.

#### reply

```dialogue
speaker: player
```

그녀가 진심을 얘기하고 있지 않다고.

#### reply

그녀의 눈 안을 들여다보면, 무언가 새로운 게 보일 것 같다는 직감이 든다.

#### reply

그녀가 말하고 있지 않는 무언가가.  (Space: 눈을 들여다본다)

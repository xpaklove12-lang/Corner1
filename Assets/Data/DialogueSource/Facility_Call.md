---
columns:
  - section
  - id
  - text
  - set
  - goto
  - dilation
  - emotion
  - back
  - speaker
  - sound
  - memo
---

## line @wake

……긴 꿈을 꾼 것 같다.

등에 닿던 진동이 서서히 잦아든다. 귓가에 차 있던 물이 빠져나간다.

기계 소리가 멎고 머리 위로 덮개가 밀려 열린다.

뺨에 찬 공기가 닿는다. 이상하다. 목 아래로는 아무 감각이 없다.

동면 챔버… 이제 깨어날 시간이 된 건가?

대체 얼마나 잠들어 있었던 거지?

### wake_choice @wake

```dialogue
goto: @wake.branch_2
```

손가락을 움직여 본다.

### wake_choice @wake

```dialogue
goto: @wake.branch_1
```

눈을 떠 본다.

### wake_choice @wake

```dialogue
goto: @wake.branch_3
```

소리를 내 본다.

## line @wake.branch_2

```dialogue
goto: @wake.part_1
```

주먹을 쥐어 본다. 손톱이 손바닥에 닿는 느낌이 없다. 쥐어지긴 한 걸까.

## line @wake.branch_1

```dialogue
goto: @wake.part_1
```

겨우 눈꺼풀을 들어 올린다. 몇 번을 깜빡여도 눈앞은 캄캄하다.

## line @wake.branch_3

```dialogue
goto: @wake.part_1
```

입을 벌려 봐도 목에서 바람 새는 소리만 난다.

## line @wake.part_1

```dialogue
goto: @wake.part_2
```

한참 만에 손끝이 저려 온다. 조금씩 팔꿈치에 힘을 줘 본다.

뒤통수가 바닥에서 겨우 떨어졌을 때, 세상이 빙빙 돈다. 그대로 다시 쓰러진다.

입 안에 침이 고인다. 겨우 고개를 옆으로 돌려 물을 토해 낸다.

## line @wake.part_2

더 나올 것도 없는데 헛구역질이 멎질 않는다.

얼마나 이러고 있었을까. 뺨 밑이 차갑게 젖어 있다.

## line @wake.part_3

```dialogue
sound: FootstepsOutside
```

## line @wake.part_4

```dialogue
sound: LightOn
```

## line @greet

"…오경보가 아니었군요."

"일어나지 마세요. 잠깐만요."

누군가 내 뺨 밑에 마른 수건을 받쳐 준다.

눈을 가늘게 뜬다. 흘러내린 검은 머리카락 사이로 여자의 얼굴이 보인다.

꿈속에서 본 그녀다.

"…저, 혹시 저를 아세요?"

아주 조금 고개를 젓는다. 여자가 길게 숨을 내쉰다.

"전 이 배의 설비를 맡고 있는 나디아예요."

나디아. 얼굴은 이렇게 선명한데 이름은 낯설다.

## scene greet_check

"제 말 들리세요?"

### choice

```dialogue
goto: passengers
dilation: 0
emotion: calm
```

"제가… 얼마나 잤어요?"

#### reply

"…300년이요."

#### reply

```dialogue
speaker: player
```

잘못 들은 줄 알았다. 다시 물으려는데 속이 울렁거려 입을 틀어막는다.

#### reply

"천천히 숨 쉬세요. 말씀은 나중에 하셔도 돼요."

#### reply

```dialogue
speaker: player
```

몇 번이나 정신을 잃었다 깬 것 같다. 눈을 뜰 때마다 나디아가 그 자리에 있다.

#### reply

```dialogue
speaker: player
```

"아까… 300년이라고 했어요?"

#### reply

"네. 지구를 떠난 날 잠드셨어요. 그게 300년 전이에요."

#### reply

"여긴 바람호예요. 우리가 살 만한 행성을 찾으러 떠난 우주선이에요."

#### reply

```dialogue
speaker: player
```

300년. 그럼 내가 알던 사람들은 다…….

#### reply

```dialogue
speaker: player
```

"왜… 저만 여기 있는 거죠?"

#### reply

"다른 분들은 휴면실에 계세요. 이 방은 상담가님 혼자 쓰세요."

## scene passengers

```dialogue
back: -
```

그 여자도 이 배에 탔을까?

### choice

```dialogue
goto: special
dilation: 0
```

"저 말고도 이 배에 다른 사람들이 있다는 거예요?"

#### reply

"네. 출발할 때 상담가님을 제외하고 승객 3,050명이 탑승하셨어요."

## scene special

```dialogue
back: -
```

나디아가 수건을 갈아 준다. 걷어 올린 왼쪽 소매부터 손등까지 검게 그을려 있다.

잠깐. 방금 나를 뭐라고 불렀지?

### choice

```dialogue
goto: terminal
dilation: 0
emotion: calm
```

"네? 상담가요? 제가요?"

#### reply

```dialogue
speaker: player
```

나디아는 고개를 끄덕인다.

#### reply

"네. 저희 승무원들 상담을 맡으셨어요."

#### reply

```dialogue
speaker: player
```

소매 사이로 금속 관절이 보인다. 내 시선을 따라 나디아가 제 손목을 내려다본다.

#### reply

"아, 이 배의 승무원은 전부 저 같은 휴머노이드예요."

#### reply

```dialogue
speaker: player
```

로봇한테도 감정이 있나?

#### reply

"…로봇이 무슨 상담을 받나 싶으시죠?"

#### reply

"저희도 인간의 감정을 배웠어요. 저도 아까 저 문을 열 때… 좀 무서웠거든요."

#### reply

"혼자 감당하기 힘든 일이 생기면 상담가님을 깨워도 된대요."

#### reply

```dialogue
speaker: player
```

나를 깨워서라도 하고 싶은 얘기가 있었던 걸까?

#### reply

```dialogue
speaker: player
```

아무것도 기억나지 않는다. 내 이름조차.

## scene terminal

```dialogue
back: -
```

얼마쯤 지났을까. 발가락 끝까지 저릿한 감각이 돌아올 때쯤에야 몸을 세우고 앉을 수 있었다.

챔버 옆에 책상이 보인다. 저 컴퓨터라면 내 이름 정도는 남아 있지 않을까.

내 시선을 따라가던 나디아가 바퀴 달린 의자를 챔버 옆에 붙여 준다. 옮겨 앉는 것만으로도 식은땀이 난다.

나디아가 의자를 천천히 밀어 준다. 책상에 팔꿈치를 괴고 어지럼이 가라앉기를 기다린다.

### choice

```dialogue
goto: profile
dilation: 0
emotion: calm
set: fac_terminal_signal
```

(컴퓨터를 켠다)

#### reply

```dialogue
speaker: player
```

화면에 ‘신호 없음’이라는 글자만 떠오른다.

#### reply

"…상담가님, 잠시 컴퓨터 좀 봐도 될까요?"

#### reply

```dialogue
speaker: player
```

나디아가 키보드를 몇 번 두드리더니 화면 뒤로 손을 뻗는다.

#### reply

"아, 여기 선이 빠져 있네요."

## scene profile

```dialogue
back: -
```

화면이 밝아진다.

"이제 돼요. 여기, 직접 보세요."

나디아가 내 쪽으로 키보드를 밀어 준다.

### choice

```dialogue
goto: identify
dilation: 0
set: fac_lookup
```

(컴퓨터에서 내 기록을 찾아본다)

## scene identify

```dialogue
back: -
```

이름은 없고, 직책은 상담가. 그리고… 동행인 한 명.

꿈속에서 본 그 여자와 함께 탄 걸까?

키 하나를 누르는데 옆의 키까지 눌린다. 손가락을 내려다보다 약지에 낀 은반지를 발견한다.

### choice

```dialogue
goto: arm
dilation: 0
emotion: calm
```

"혹시 제 이름을 아세요?"

#### reply

"근무표에도 늘 상담가라고만 적혀 있었어요."

#### reply

```dialogue
speaker: player
```

내 이름이 기억 안 나는 것보다, 저 여자가 모른다는 게 더 서운하다.

### choice

```dialogue
goto: arm
dilation: 0
emotion: relieved
```

"우리, 정말 처음 만나는 거예요?"

#### reply

"이렇게 마주 앉은 건 처음이에요."

#### reply

"…누구랑 닮았나 봐요, 제가."

#### reply

```dialogue
speaker: player
```

나는 대답 대신 반지를 매만진다.

## scene arm

```dialogue
back: -
```

나디아가 책상에서 손을 떼자 검은 자국이 남는다.

시선이 그 너머로 간다. 챔버 덮개에도 검은 자국이 있다. 꼭 내 얼굴이 있던 자리다.

### choice

```dialogue
goto: lie
dilation: 0
emotion: guarded
```

"혹시 제가 자는 동안에도 이 방에 오신 적 있어요?"

#### reply

"…왜요?"

#### reply

```dialogue
speaker: player
```

"챔버에도 그을음이 묻어 있길래요. 전 시간이 돼서 저절로 열린 줄 알았거든요."

#### reply

```dialogue
speaker: player
```

“혹시 나디아 씨가 저를 깨우셨어요?”

### choice

```dialogue
goto: lie
dilation: 0
emotion: anxious
set: fac_asked_fault
```

"저기 덮개에 묻은 거, 나디아 씨 손자국이에요?"

#### reply

나디아가 챔버를 돌아본다. 그을린 왼손을 소매 안으로 감춘다.

#### reply

```dialogue
speaker: player
```

"저 챔버, 나디아 씨가 열어 주신 거예요?"

## scene lie

```dialogue
back: -
```

"아뇨. 제가 깨운 거 아니에요."

"제가 처음 이 방에 왔을 땐 이미 챔버가 열려 있었어요."

나디아와 눈이 마주친다. 그 눈동자에 내 얼굴이 비친다.

…눈을 감고 있다. 나는 지금 분명히 눈을 뜨고 있는데.

### choice

```dialogue
goto: @next
dilation: 0
emotion: guarded
```

"그럼 저 챔버는 원래 저절로 열리나요?"

#### reply

"…네. 정해진 시간이 되면요."

#### reply

```dialogue
speaker: player
```

그런데 왜 저 눈에 챔버 안에 누운 내가 보이지?

#### reply

```dialogue
speaker: player
```

(나디아의 눈에 비친 나를 자세히 들여다본다.)

### choice

```dialogue
goto: @next
dilation: 0
emotion: anxious
```

"처음 들어오셨을 때 왜 저한테 아는 사이냐고 물었어요?"

#### reply

"제 얼굴을 보시더니 한참을 아무 말씀도 안 하셔서요."

#### reply

```dialogue
speaker: player
```

그런데 왜 내가 모른다고 하자 안도한 걸까.

#### reply

```dialogue
speaker: player
```

(나디아의 눈에 비친 나를 자세히 들여다본다.)

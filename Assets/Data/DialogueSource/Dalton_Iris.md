---
columns:
  - section
  - id
  - text
  - trigger
  - speaker
  - goto
  - pose
---

## scene anger

```dialogue
trigger: iris:1
pose: Rage
```

이 바보 새끼...

그냥 죽도록 패 주고 싶다!

화풀이라도 할까?

### choice

```dialogue
goto: hurry
```

자, 잠깐만요…!! 저 이제 이 능력 쓸 줄 알아요!

#### reply

```dialogue
speaker: player
```

"지금 저 죽도록 패고 싶죠!"

#### reply

"아니!? 그냥 죽여 버리고 싶은데?!"

### choice

```dialogue
goto: hurry
```

제가 잘못했어요! 지금 능력 쓰고 있어요!

#### reply

"쓰고 있다고? 그럼 내가 지금 뭘 참고 있는지도 보이겠네, 어?!"

## scene hurry

```dialogue
trigger: iris:hurry
```

아…! 안 돼! 빨리 다음, 다음 내면을 봐야 돼! 또 뭐가 있지?

## scene prism

```dialogue
trigger: iris:prism
```

어? 저 일렁이는 거는 대체 뭐지..?

구슬 안에 물살이 잔잔하게 움직인다.

## scene kona

```dialogue
trigger: iris:2
pose: Hesitant
```

코나... 오빠가 미안해.\n네가 뛰어내리는 걸 막지 못했어.

이 무력감에서 벗어날 수가 없구나.

그래도 네 아이는 신인류로\n새로운 삶을 시작할 수 있을 거야.

### choice

```dialogue
goto: confession
```

저, 달튼! 혹시 동생분이 있나요?

### choice

```dialogue
goto: confession
```

동생분은 어떻게 되신 거예요?

## scene confession

```dialogue
trigger: iris:confession
speaker: 달튼
pose: Shock
```

"뭐...? 네가 어떻게 그걸..."

## scene confession

```dialogue
pose: Tired
```

"...아, 내 동생은 얼마 전에 우주선에서 투신했어."

"누군지도 모르는 사이보그 놈이랑 낳은 딸 하나만 우리한테 남겨 두고."

"작고... 하얗고, 진짜 여리더라. 그 쪼그만 게."

"코나가 그러더라. 오빠, 나 상담 한 번만 받아 보면 안 되냐고."

"내가 좀만 더 버텨 보랬어. 네가 마지막 상담사니까."

"진작에 널 깨웠으면 살았을지도 몰라. 다 나 때문이야..."

## scene confession

```dialogue
pose: Scowl
```

"아니! 그 휴머노이드 녀석들이 우리 칩을 업데이트만 안 했어도! 젠장!"

"내가 진짜 열받는 게 뭔 줄 알아...?"

"그 자식들, 인간 감정을 학습했다며. 그럼 사람이 언제 제일 무력해지는지도 알 거 아냐."

"내 동생이 살려 달라는데, 오빠란 새끼가 해 줄 수 있는 말이 좀만 더 버티라는 거였어!"

"그게 얼마나 절망적인지 그놈들은 안다고. 지금도 우릴 보면서 낄낄거리고 있겠지!"

어어...? 잠깐만. 이거 위험한데...? 달튼이 점점 흥분하고 있다.

## scene bend

```dialogue
trigger: iris:bend
```

달튼의 눈 속에 아까는 없던 게 생겼다. 저기서 빛이 꺾이는데... 저건 뭐지?

## scene exhaustion

```dialogue
trigger: iris:3
pose: Tired
```

저항하고 싶어도... 저항할 힘도 없어.\n매일같이 일만 하다 보니 나도 지칠 대로 지쳤다고...

코나가 남긴 딸은 내가 책임져야지. 그 애가\n신인류에 들어갈 때까진 어떻게든 버텨야 돼.

매일 새벽 세 시에 광장 쪽 로인 거리\n게이트가 열린댔지. ...나도 포기할까?

### choice

```dialogue
goto: stay
```

저기, 달튼... 어, 저... 많이 힘들었겠어요.

#### reply

"...내가 얼마나 무력한지도 보여? 나 이제 진짜 무리야. 숨 쉬는 것 자체가 고통이야."

#### reply

"매일 칩이 날 괴롭혀. 이젠 나도 날 못 말리겠어."

#### reply

"그냥 죽으면 어떨까...? 어쩌면 그게 유일한 해방일지도 모른다는 생각이 자꾸 들어."

### choice

```dialogue
goto: stay
```

로인 거리에 가서 뭘 하려고요?

#### reply

"...거기까지 봤냐?"

#### reply

"순찰이라고 둘러대면 믿을래? ...하긴, 내 속을 다 들여다봤는데."

#### reply

"나도 코나처럼 뛰어내릴까 봐 겁나. 오늘은 진짜로."

## scene stay

```dialogue
trigger: iris:stay
speaker: 달튼
pose: Hollow
```

"...있잖아. 어제 그 애가 내 새끼손가락을 꽉 잡더라."

"이 손으로 철문도 뜯어내는데... 그 조그만 손에서 손가락 하나를 못 빼겠더라고."

"야, 상담사. 아까 내가 너한테 나부터 진단해 보랬지."

"...사실 나, 오늘 새벽에 혼자 있기가 무서워."

"나 여기 좀 더 있어도 되냐? 네가 내 얘기 좀 더 들어 줬으면 좋겠어."

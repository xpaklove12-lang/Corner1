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
  - pose
  - memo
  - trigger
---

## line @wake

???　“어이……”

???　“어이!!!”

누구지? 나를 부르는 건가?

눈을 천천히 떠 본다. 눈부신 조명에 순간 앞이 아득해진다.

## line @wake.part_1

```dialogue
sound: LightOn
```

## line @greet

```dialogue
pose: Grin
```

"이봐, 뭘 그렇게 헤죽헤죽 웃고 있어? 정신이 좀 들어?"

## line @greet

```dialogue
pose: Scowl
```

"300년을 날로 드시고 깨어나니, 지금 기분이 좀 어때?"

## scene years

```dialogue
speaker: player
```

300년…? 이게 지금 무슨 소리지…?

### choice

```dialogue
goto: introduce
```

"300년이라뇨? 제가 그동안 여기서 잠들어 있었단 겁니까?"

#### reply

```dialogue
speaker: player
```

"당신은 누구시죠?"

#### reply

```dialogue
pose: Grin
```

"나는 플로라 달튼. A구역 보안담당관이시다."

#### reply

"네가 300년을 처자면서 날로 먹는 동안, 좆빠지게 뺑이치면서 이 우주선을 지켰지."

#### reply

```dialogue
pose: Smile
```

"아, 반말해도 되지? 난 동면으로 꽉꽉 채운 햇수는 나이로 안 치거든."

#### reply

```dialogue
speaker: player
```

우주선…? 그럼 지금 여기가 지구가 아니란 말인가?

#### reply

```dialogue
pose: Default
```

갑자기 눈앞이 아득해지고 가슴이 답답하다.

## scene introduce

```dialogue
speaker: player
```

내가 잠든 동안 대체 무슨 일이 있었던 거지?

### choice

```dialogue
goto: why
```

"아… 달튼 씨, 안녕하세요. 저는……."

#### reply

```dialogue
speaker: player
```

어라? 내 이름이…… 내 이름이 뭐였더라?

#### reply

```dialogue
pose: Default
```

"이름이 기억 안 나지? 정상이야. 300년을 자다 이제 막 깼잖아."

#### reply

"기억이 돌아오려면 시간이 좀 걸려. 기다려 봐."

#### reply

```dialogue
pose: Grin
```

"기다려도 똑같으면? 뭐, 아예 잃어버린 거지."

#### reply

```dialogue
pose: Smile
```

"제2의 인생을 시작한다 생각하고, 가슴 펴고 그냥 받아들여!"

#### reply

```dialogue
pose: Hesitant
```

"……아무튼 깨워서 미안하다."

#### reply

"나도 너만큼은 푹 자게 두고 싶었는데, 이젠 도저히 안 되겠더라."

#### reply

```dialogue
pose: Default
```

"비상시엔 상담사를 한 명 더 깨울 수 있어. 매뉴얼에 그렇게 돼 있거든."

#### reply

```dialogue
pose: Tired
```

"근데 네가 우리한테 남은 마지막 상담사야. 그래서 우리도 50년 넘게 참고 견디다 깨운 거야."

#### reply

```dialogue
speaker: player
```

상담사? 내가 상담사라고?

#### reply

```dialogue
pose: Default
```

"지금 배에 큰 문제가 생겼어. 휴머노이드들이 우리 머릿속에 심은 칩을 강제로 업데이트했거든."

#### reply

"그 뒤로 매일같이 사람들이 이상한 짓을 해."

#### reply

```dialogue
pose: Hesitant
```

"집단 성교를 한다니까. 그러고는 애들이 계속 태어나고 있어."

#### reply

"근데 이상한 건, 애들이 태어나는 만큼 우주선 밖으로 뛰어내리는 사람도 늘고 있다는 거야."

#### reply

```dialogue
pose: Default
```

"요 근래 태어난 애가 백 명이야."

#### reply

```dialogue
pose: Tired
```

"그리고 어제 하루에만 백스무 명이 한꺼번에 뛰어내렸어."

#### reply

"다들 불안해서 일이 손에 안 잡힌대. 암흑에너지 정제소는 늘 일손이 모자라고."

#### reply

```dialogue
pose: Scowl
```

"거기가 멈추면 이 배도 멈춰. 그렇다고 교대하고 나면 좀 잘 수 있느냐?"

#### reply

```dialogue
pose: Closed
```

"눈을 감아도 잠이 안 와. 이 빌어먹을 칩이 잠까지 통제하는 건지……."

#### reply

```dialogue
pose: Scowl
```

"휴머노이드들은 칩이랑 아무 상관 없다는 말만 해. 전부 업데이트하고 나서 생긴 일인데도!"

## scene why

"제길! 망할 휴머노이드들. 편하자고 만들었는데 이젠 우리가 저것들까지 견제해야 하잖아."

### choice

```dialogue
goto: job
```

"휴머노이드들이 왜 그런 짓을 저지를까요?"

#### reply

```dialogue
pose: Hesitant
```

"왜일까? ……나도 전해 들은 얘긴데."

#### reply

```dialogue
pose: Default
```

"아무래도 휴머노이드들이 ‘신인류 개발 프로젝트’를 시작한 것 같아."

#### reply

"우린 여기서 다 죽고, 새로 태어난 애들만 새로운 행성에 발을 딛는 거지."

#### reply

```dialogue
pose: Hesitant
```

"가장 순수하고, 가장 고결한 모습으로 말이야. 지구에서 그랬듯이 거기서 새 문명을 일구고."

#### reply

```dialogue
pose: Grin
```

"생각해 봐. 내가 어떻게 300년 넘게 이렇게 살아남았겠어?"

#### reply

```dialogue
pose: Hesitant
```

"나는 고결하지 못해."

#### reply

"이 자리를 지켜야 하니까 몸이 낡을 때마다 기계로 갈아 끼웠어."

#### reply

```dialogue
pose: Sheepish
```

"생식 기관은 남겨 뒀는데, 이젠 몸의 80퍼센트가 기계 부품이야. 끔찍하지?"

#### reply

"……그래도 여기서 참 좋았던 순간들이 있었어."

#### reply

```dialogue
pose: Default
```

"창밖은 저렇게 텅 비었어도, 우린 이 안에 터전을 잡고 살았거든."

#### reply

```dialogue
pose: Sheepish
```

"여기서 보내는 별것 아닌 하루하루가 지구에서랑은 또 다르게 아름다웠어."

## scene job

```dialogue
pose: Tired
```

"마지막 업데이트 전까진 말이야."

### choice

```dialogue
goto: ability
```

"그렇군요. 그럼 제가 상담사로서 해야 할 일은 뭔가요?"

#### reply

```dialogue
pose: Default
```

"우리 증상을 보고 약을 처방해 줘야 돼."

#### reply

```dialogue
pose: Grin
```

"근데 넌 사이보그로 개조하지도 않았는데 초능력이 있다며? 맞아?"

#### reply

```dialogue
pose: Default
```

"상담사마다 유형이 다르다는데…… 음, 여기 네 기록엔 그렇게 적혀 있네."

## scene ability

"그럼 일단 그 초능력으로 나부터 한번 진단해 봐."

### choice

```dialogue
goto: how
```

"네…? 초능력이요? 저한테 그런 능력이 있다고요?"

#### reply

```dialogue
pose: Shock
```

"뭐야? 그 능력 쓰는 법까지 까먹은 거야?"

#### reply

```dialogue
speaker: player
```

"까먹었다는 건 원래 알고 있었다는 거잖아요. 전 지금 아무런 감각도 안 느껴지는데요."

#### reply

```dialogue
speaker: player
```

"……어떻게 쓰는 거죠?"

## scene how

```dialogue
pose: Scowl
```

"야…… 적당히 해……."

### choice

```dialogue
goto: @next
```

"아니, 그러니까 쓰는 법만 좀 알려 주시면……."

#### reply

```dialogue
speaker: player
```

"제가 어떻게든 힘내 볼게요."

#### reply

```dialogue
pose: Rage
```

"아니, 이 바보 새끼가! 그건 네가 알지, 내가 어떻게 알아!!!"

#### reply

"네 능력이잖아! 내 능력이냐!?"

#### reply

달튼이 버럭 화를 냈다.

#### reply

```dialogue
pose: Rage
```

그때, 달튼의 눈 속에서 무언가 어긋나 있는 게 보였다.

#### reply

```dialogue
speaker: player
```

……저걸 맞춰 보면 될 것 같다.

## scene after_iris

```dialogue
trigger: iris:desk
speaker: 달튼
pose: Hollow
```

"나는 가족이라고는 코나 하나뿐이었어. 지구에서 이 이민선에 탔을 때도."

"지구가 그립지 않았던 것도, 여기서 힘들게 관리자까지 올라올 수 있었던 것도 다 동생 때문이었지."

"동생을 위해서라면 뭐든 할 수 있었어."

"지구에서도 변변찮게 살았는데, 새로운 행성에 도착하면 거기서 새로 시작할 수 있을 테니까."

## scene after_iris

```dialogue
pose: Hesitant
```

"애초에 코나는 이 이민선에 타고 싶어 하지도 않았어."

"근데 내가 하도 호들갑을 떠니까 그 애도 희망을 품더라고."

"……그 희망 끝에 내 동생은 짓밟혔지."

## scene after_iris

```dialogue
pose: Closed
```

"어깨가 무거울 때마다 코나가 늘 토닥여 줬어. 응원도 해 주고, 위로도 해 주고."

"고된 일과가 끝나면 지칠 대로 지쳤지만, 그래도 그때부턴 코나랑 함께 있을 수 있으니까 견딜 수 있었어."

## scene after_iris

```dialogue
pose: Hollow
```

"처음부터 이 이민선에 타지 않았더라면 어땠을까……."

"우린 구차하게 사이보그로 목숨을 연명할 이유도 없었을 거고."

"그냥 적당히 살다가 아름답게 생을 마감하는…… 그런 인생을 살 수도 있지 않았을까?"

"나는 그저 코나가 행복해하는 모습을 보고 싶었는데."

"희망을 품는 게 헛된 짓이라는 걸 알고도……."

"다 내 탓이야."

## scene after_iris

```dialogue
pose: Hesitant
```

"……어이, 상담사 선생. 얼른 주사 좀 놔 줄 수 있겠어?"

"50년 치나 쌓인 이 케케묵은 감정의 묵은 때를 좀 벗겨 내고 싶거든."

## scene after_iris

```dialogue
speaker: player
```

"저…… 근데 제가 이게 처음이라. 좀 알려 주실 수 있으신가요?"

## scene after_iris

```dialogue
pose: Sheepish
```

"이거 진짜 바보가 돼서 일어났네. 자, 여기 봐봐."

## scene after_iris

```dialogue
pose: Shock
```

"잠깐만, 상담사 양반. 머리 옆에 그거 뭐야……?"

## scene after_iris

```dialogue
pose: Default
```

"엥, 이거 칩이네. 당신도 칩 이식을 했구만? 근데 우리 거랑은 좀 다르잖아."

"혹시 우리가 상담했을 때의 기억을 그대로 떠올릴 수 있나?"

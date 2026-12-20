---
columns:
  - section
  - id
  - text
  - set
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

마지막으로 보인 건 이 방의 문이었다. 이번엔 복도 쪽에서.

나디아가 문 앞에서 몇 번이나 되풀이한 말이 떠오른다.

‘제발, 모른다고 해 주세요.’

눈을 깜빡이자 맞은편에 앉은 나디아가 보인다.

나는 약지에 낀 반지를 빼서 살펴본다. 안쪽에 작은 글씨가 새겨져 있다.

‘우리, 같은 날에 눈뜨자.’

## line @idle

나디아가 반지를 내려다본다.

## line @intro

나디아가 그을린 왼손을 편다.

## line @alone

문이 닫힌다. 반지를 다시 왼손 약지에 끼운다.

‘인간들은 저렇게 자고 있을 때가 제일 나아.’

그 말을 한 승무원은 벌써 내가 깬 걸 알까?

컴퓨터 화면에 아까 본 한 줄이 남아 있다. 동행인 한 명.

내가 누구랑 이 배에 올랐는지 본 사람이 있을 거다.

그 전에, 나디아가 내게 직접 해 준 말부터 적어 두자.

## scene arm

```dialogue
back: none
```

다시 재우라던 목소리가 아직 귀에 남아 있다.

### choice

```dialogue
goto: why
dilation: 0.03
emotion: guarded
```

"다시 재우고 싶지 않았다면, 왜 굳이 저한테 물어봤어요?"

#### reply

"…그 말까지 들으셨어요?"

#### reply

"모른다고 해 주시면, 그 사람한테도 딱 한 가지는 사실대로 말할 수 있잖아요."

### choice

```dialogue
goto: why
dilation: 0.03
emotion: sad
```

"아까 제가 모른다고 했을 때, 왜 그렇게 안도했어요?"

#### reply

"절 알아보시면 다시 재우라고 했거든요."

#### reply

"한 번 깨워 놓고, 제 손으로 어떻게 또 그래요."

## scene why

```dialogue
back: none
```

내가 눈을 뜨기도 전에 나디아는 자리를 피했다.

### choice

```dialogue
goto: cause
dilation: 0.03
emotion: guarded
```

"그 사람한테는 그렇다 쳐도, 저한테까지 왜 숨겼어요?"

#### reply

"누가 상담가님한테 물어보면요? 누가 깨웠느냐고."

#### reply

나디아 씨가 깨워 줬다고. 아마 망설이지 않고 그렇게 답했을 거다.

#### reply

"그래서요. 처음 보는 저를 위해 거짓말해 달라고 할 순 없잖아요."

### choice

```dialogue
goto: cause
dilation: 0.03
emotion: sad
```

"안 깨웠다고 하실 만큼 위험했다면, 왜 굳이 절 깨웠어요?"

#### reply

"기다리라는 말에 또 가만히 있다가, 이번엔 상담가님까지 잃을까 봐요."

#### reply

"제가 깨웠다는 걸 모르시면 누가 물어도 사실대로 말씀하실 수 있잖아요. 모른다고."

## scene cause

```dialogue
back: none
```

반지 안쪽의 글자를 손끝으로 짚는다. 꿈속의 여자도, 문밖의 나디아도 내가 모른다고 말하길 바랐다.

### choice

```dialogue
goto: repair
dilation: 0.03
emotion: anxious
```

"사실은 꿈에서 당신을 봤어요. 저를 여보라고 불렀어요."

#### reply

"…제가요?"

#### reply

나디아의 눈이 커진다.

#### reply

"…그분도 이 옷을 입고 있었어요?"

#### reply

고개를 젓자 나디아가 한참 말이 없다.

#### reply

"이 옷 말고는 입어 본 적이 없어요, 전."

### choice

```dialogue
goto: repair
dilation: 0.03
emotion: calm
```

(꿈 이야기는 하지 않는다.)

#### reply

나는 반지를 쥔 채 입을 다문다.

#### reply

"…저도 처음부터 여쭤보고 싶었어요. 절 보고 누구를 떠올리셨는지."

#### reply

나디아가 내 주먹 위에 가만히 손을 얹었다 뗀다.

#### reply

"아직은 안 물어볼게요."

## scene repair

```dialogue
back: none
```

나디아의 그을린 손등이 눈에 들어온다. 내 챔버를 열었던 손이다.

### choice

```dialogue
goto: rule
dilation: 0.03
emotion: sad
```

"그 손은 7열에서 다치신 거예요?"

#### reply

"네. 제일 가까이 계시던 분이 유리에 손을 대셨어요. 그분부터 꺼내려고 했는데…."

#### reply

"아까는 덮개가 열리고 상담가님 눈꺼풀이 움직이는데… 너무 기뻤어요."

#### reply

"그분들한테 너무 미안한데."

## scene rule

```dialogue
back: none
```

나디아가 손바닥을 내려다본다. 손끝이 가늘게 떨린다.

### choice

```dialogue
ending: truth
dilation: 0
emotion: relieved
```

"전 나디아 씨가 깨워 줘서 다행이에요. 이 일은 우리만 알아요."

#### reply

"…저도 기뻐해도 되는 거죠?"

#### reply

나는 고개를 끄덕인다.

#### reply

"한 분은 제가 깨웠네요."

### choice

```dialogue
ending: truth
dilation: 0
emotion: relieved
set: fac_invited_back
```

"다음에 또 와 주세요. 그때는 그분들 얘기도 들려주세요."

#### reply

"…사고가 나기 전 얘기도 해도 돼요?"

#### reply

나는 고개를 끄덕인다.

#### reply

"항상 손을 똑같이 포개고 주무시는 분이 있었어요. 그분 얘기부터 할게요."

## ending truth

"오늘 제 얘기 들어 주셔서 감사해요."

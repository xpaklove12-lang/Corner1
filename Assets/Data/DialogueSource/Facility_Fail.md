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
memo: (임시 글) 눈 미로에서 튕겨 나온 직후. 상담이 실패로 끝나 경계가 다시 올라와 있다
```

나디아는 나의 눈빛을 피하고, 두 손을 바들바들 떨고 있다.

"…방금 그 눈빛, 뭐였어요?"

## line @idle

```dialogue
memo: (임시 글) 기다릴 때 상황 칸
```

나디아가 소매 끝을 꽉 쥐고 있다.

## line @alone

```dialogue
memo: (임시 글) 나디아가 나가 혼자 남았을 때. 다 넘기면 기록을 쓴다
```

문이 닫히고, 방 안이 조용해진다.

그녀는 끝내 아무것도 털어놓지 않았다.

방금 했던 대화의 내용을 정리해 보자.

## scene leave

```dialogue
back: none
memo: (임시 글) 짧은 대화. 고르면 나디아가 나간다
```

나디아가 의자에서 일어난다.

### choice

```dialogue
dilation: 0
ending: leave
```

잠깐만요. 이야기를 조금만 더…

### choice

```dialogue
dilation: 0
ending: leave
```

(아무 말 없이 보낸다)

## ending leave

```dialogue
memo: (임시 글) 실패 정리 엔딩. 다 넘기면 나디아가 문으로 나간다
```

"오늘은 이만 가볼게요. 일이 밀려 있어서요."

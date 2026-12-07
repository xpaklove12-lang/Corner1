# 필드 인물 표시

접두어 `FIELD` · 다음 번호 `FIELD-13`

상담실 필드의 인물이 흑백 전신 모습으로 보이고, 걷고 앉고 나가는 모습이 자연스럽게 이어진다. 말을 걸 수 있는 손님은 테두리로 알아본다.

## 흐름

```mermaid
flowchart TD
    A[필드 인물 서 있음] -->|이동| B[걷기 프레임 반복 FIELD-02]
    B -->|멈춤| A
    A -->|컷신 착석| C[앉은 자세, 소파 앞부분이 가림 FIELD-03]
    A -->|컷신 퇴장| D[걸어 나가고 사라짐 FIELD-03]
    A -->|상호작용 대상이 됨| E[실루엣 테두리 FIELD-04]
    E -->|대상 아님, 대화·컷신| A
```

인물마다 초상화 특징을 살린 전신 그림을 쓰고, 이동 방향에 맞게 좌우를 뒤집는다. 걸음은 시간이 아니라 이동한 거리만큼 넘어간다. 테두리는 인물 실루엣을 따라 그린다.

## 기능

### 나디아 상담실 캐릭터와 모니터 사진 (FIELD-12)

손님 모습의 나디아는 `FemaleWorkSuit_Cutout_2048_BW_WhiteOutline` 전신 스프라이트로 고정하며 투명 배경과 흰 외곽선을 사용한다. 머리와 어깨를 따로 앞면 렌더링해 천장 조명에 가리지 않게 한다. 모니터 사진은 같은 그림의 머리와 어깨 부분만 사용한다. 모니터 사진과 인물 선택 아바타는 어깨 초상화를 사용한다. 책상 손님 모습은 지정 전신 스프라이트를 쓰고, 상담 호출·대화 및 미로 UI에는 허리 초상화를 사용한다.

- 손님 모습 스프라이트: `Assets/Arts/FemaleWorkSuit_Cutout_2048_BW_WhiteOutline.png` (높이 2048px)
- 어깨 사진 스프라이트: `Assets/Arts/FemaleWorkSuit_NadiaPortrait_2048.png` (높이 2048px)
- 카메라 구도는 유지한다. 손님 SpriteRenderer의 Transform 크기는 지정 스프라이트에 맞춘다.
- `FacilityManager`의 사진·아바타, 상담 모니터의 기본 사진, `DeskView` 손님 스프라이트는 전신 흰 외곽선 이미지, `MazeUICanvas`와 상담·미로·종료 씬의 초상화는 허리 크롭 이미지를 가리킨다.


### 상담을 마친 상대가 나감 (FIELD-08)

책상 화면에서 엔딩이 끝나면 상대가 들어올 때와 반대로 밀려나며 사라지고, 방이 비면 혼자 남은 시간이 시작된다.

- 엔딩 뒤 상대가 나가는지는 씬마다 정한다. 정하지 않은 씬은 앉아 있는 화면으로 돌아온다.
- 상담을 마치고 나간 사람은 다시 들어오지 않는다.

---

## 자세히

<details>
<summary>개발자용: 고칠 때 볼 것 (주의, 하지 않는 것, 구성, 코드 단서, 메모)</summary>

### 주의

- `FIELD-01` 인물이 보이지 않는 동안에는 스프라이트도 보이지 않는다. 스프라이트를 연결하지 않은 인물은 기존 표시를 유지한다.
- `FIELD-02` 걷기가 멈추면 서기 이미지로 돌아간다.
- `FIELD-03` 앉을 때 기존 좌석 위치와 방향을 유지한다. 앉은 높이는 씬의 `_seatPoint`와 앉은 키로 정해진다.
- `FIELD-04` 테두리 갱신은 대상 판정 뒤(`LateUpdate`)에 한다. 화면에 없거나 꺼진 NPC와 문에는 테두리를 그리지 않는다.

### 하지 않는 것

- 기존 캡슐 크기만 바꿔 동작을 표현하지 않는다.
- 걷기 두 장과 서기 한 장만 반복하지 않는다.
- 상호작용 대상을 캐릭터 전체 색이나 별도 사각형으로 표시하지 않는다.

### 구성

- 기존 인물 오브젝트에 `SpriteRenderer`를 연결하고 프레임과 표시 설정을 Inspector에서 지정한다. 주인공도 씬에서 지정한다.
- NPC의 `SpriteRenderer`에 테두리 머티리얼(`NpcInteractionOutline.mat`)을 연결한다. 소파 앞부분 가림은 `SofaForeground`가 맡는다.
- 걷기 애셋은 GIF에서 프레임을 뽑고 OpenCV 광학 흐름으로 중간 동작을 보간해 발 기준점을 맞춘 스프라이트다.

### 코드 단서

기능을 고칠 때 먼저 볼 곳이다.

| 기능 | 찾을 곳 |
|---|---|
| FIELD-08 | `GameFlow.FinishEnding`, `DeskView.TakeLeftGuest` |
| FIELD-12 | `FacilityCall`의 `머리 전면 렌더`, `Assets/Arts/Shaders/SpriteHeadOverlay.shader`, `GuestHeadOverlaySync`, `FacilityManager` 사진·아바타, `ConsultMonitor`, `DeskView`의 손님 모습 스프라이트와 크기, `MazeUICanvas`의 `FemaleWorkSuit_NadiaWaist_2048`, 상담·미로·종료 씬 |

</details>

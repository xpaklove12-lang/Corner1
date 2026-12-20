# 소리

접두어 `SND` · 다음 번호 `SND-32`

세 씬(호출, 눈 미로, 대화 끝)에서 장면에 맞춰 깔리는 소리와 순간마다 나는 효과음, 화면 조작 소리를 낸다. 소리는 FMOD Studio 프로젝트에서 만들어 뱅크로 넣는다. 아내의 꿈 두 트랙은 시작 독백 프리팹에서 직접 재생한다.

## 흐름

```mermaid
flowchart TD
    A[게임 코드에서 순간이 일어남] -->|소리 신호| B[소리 설정 애셋에서 이벤트 찾기]
    B -->|한 번 나는 소리| C[효과음 재생]
    B -->|깔리는 소리 시작| D[환경음과 음악 반복]
    D -->|끝내기 신호나 씬 전환| E[정한 시간 동안 잦아듦]
```

게임 코드는 FMOD를 모르고 소리 신호만 보낸다. 어느 신호에 어느 이벤트를 쓸지, 깔리는 소리가 몇 초에 걸쳐 잦아드는지는 소리 설정 애셋에서 정한다. 설정에 이벤트가 비어 있으면 그 신호는 아무 소리도 내지 않는다.

## 기능

진행 중인 작업은 `docs/tasks/`의 `SND-` 작업 문서에 있다.

### 소리 크기 조절 (SND-31)

전체, 음악, 효과음, 환경음 네 가지 소리 크기를 0에서 100까지 정한다. 제목 화면의 옵션 창([시작 독백](opening.md) OPEN-13)에서 바꾼다.

- 전체는 모든 소리, 음악은 배경 음악, 효과음은 순간마다 나는 소리와 화면 조작 소리, 환경음은 장면에 깔리는 소리다.
- 아내의 꿈(OPEN-15)에서는 바람과 잎사귀, 먼 새소리 두 트랙이 전체 및 환경음 설정을 따른다. 대답을 기다리며 반복하고 아내가 다가오면 새소리부터 줄인다.
- 바꾸는 동안 바로 크기가 바뀐다. 정한 값은 저장되어 게임을 껐다 켜도, 어느 씬에서 시작해도 그대로다. 처음 값은 모두 100이다.

---

## 자세히

<details>
<summary>개발자용: 고칠 때 볼 것 (주의, 하지 않는 것, 구성, 코드 단서, 메모)</summary>

### 구성

- FMOD Studio 프로젝트는 `FMOD/Epic3Audio/`(FMOD Studio 2.04.00), 뱅크 빌드는 `FMOD/Epic3Audio/Build/`이고, Unity 설정은 `Assets/Resources/FMOD/FMODStudioSettings.asset`이 이 프로젝트를 가리킨다.
- 이벤트는 `event:/AMB/…`(깔리는 소리), `event:/BGM/…`(음악), `event:/SFX/…`(효과음), `event:/UI/…`(화면 조작 소리)로 나누고, 같은 이름의 버스로 나간다. 음악은 Music 뱅크, 나머지는 SFX 뱅크에 넣는다.
- 소리 크기는 FMOD VCA(`vca:/Master`, `vca:/BGM`, `vca:/SFX`, `vca:/UI`, `vca:/AMB`)로 조절한다. 각 버스는 같은 이름의 VCA와 Master VCA에 걸려 있다. 효과음 값은 SFX와 UI VCA에 함께 넣는다.
- Splice와 Suno에서 받은 원본과 편집본은 저장소에 올리지 않는다(`FMOD/Epic3Audio/Assets/Licensed/`는 `.gitignore`). 출처는 `FMOD/Epic3Audio/SOURCES.md`에 적는다.

### 코드 단서

기능을 고칠 때 먼저 볼 곳이다.

| 기능 | 찾을 곳 |
|---|---|
| SND-31 | `SoundVolume.Set`, `SoundVolume.ApplyAll`, `DreamSound.Mix` |

### 메모

- FMOD Studio 2.04.00은 이벤트를 뱅크에 지정할 때(창, 명령줄 모두) 죽는다. 새 이벤트는 이벤트 XML에 뱅크 관계를 직접 넣고 `fmodstudiocl -diagnostic`, `-build`로 확인한다.
- `SND-01`~`SND-18`은 쓰지 않게 된 인트로 컷툰 작업(`feature/cutscene`)에서 썼다. 다시 쓰지 않는다.

</details>

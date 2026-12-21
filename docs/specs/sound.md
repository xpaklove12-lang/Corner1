# 소리

접두어 `SND` · 다음 번호 `SND-34`

호출과 대화 끝에서는 장면에 맞춰 배경음과 효과음, 화면 조작 소리를 낸다. EyeMazeTest에서는 소리를 끈다. FMOD Studio 뱅크를 사용하며 아내의 꿈 두 트랙과 달튼의 상담 음악은 Unity에서 직접 재생한다.

## 흐름

```mermaid
flowchart TD
    A[씬 시작] --> M{무음 씬인가? SND-32}
    M -->|예| N[이전 소리를 즉시 끄고 재생 건너뛰기]
    M -->|아니요| B[소리 신호에 맞는 이벤트 찾기]
    B -->|한 번 나는 소리| C[효과음 재생]
    B -->|깔리는 소리 시작| D[환경음과 음악 반복]
    D -->|끝내기 신호나 씬 전환| E[정한 시간 동안 잦아듦]
    B -->|달튼 첫 인사| G[DriveNight SND-33]
    G -->|칩 업데이트 언급| I[첫 곡을 줄이고 이상행동 발화 직전에 중지]
    I -->|첫 기억의 대화가 끝나면| H[Prisoner of Darkness 시작]
```

게임 코드는 FMOD를 모르고 소리 신호만 보낸다. 어느 신호에 어느 이벤트를 쓸지, 깔리는 소리가 몇 초에 걸쳐 잦아드는지는 소리 설정 애셋에서 정한다. 설정에 이벤트가 비어 있으면 그 신호는 아무 소리도 내지 않는다.

## 기능

진행 중인 작업은 `docs/tasks/`의 `SND-` 작업 문서에 있다.

### 소리 크기 조절 (SND-31)

전체, 음악, 효과음, 환경음 네 가지 소리 크기를 0에서 100까지 정한다. 제목 화면의 옵션 창([시작 독백](opening.md) OPEN-13)에서 바꾼다.

- 전체는 모든 소리, 음악은 배경 음악, 효과음은 순간마다 나는 소리와 화면 조작 소리, 환경음은 장면에 깔리는 소리다.
- 아내의 꿈(OPEN-15)에서는 바람과 잎사귀, 먼 새소리 두 트랙이 전체 및 환경음 설정을 따른다. 대답을 기다리며 반복하고 아내가 다가오면 새소리부터 줄인다.
- 바꾸는 동안 바로 크기가 바뀐다. 정한 값은 저장되어 게임을 껐다 켜도, 어느 씬에서 시작해도 그대로다. 처음 값은 모두 100이다.

### 눈 미로 무음과 빛 실험의 효과음 (SND-32)

눈 미로에 들어오면 앞 장면에서 울리던 소리까지 끈다.

- 미로 안에서는 음악, 환경음, 조작음과 대화 효과음을 재생하지 않는다.
- 미로를 나가면 다음 장면의 소리가 저장된 음량으로 재생된다.
- 독립 빛 연결 실험에서는 배경음 없이 고리 선택과 회전, 굴절, 표적 연결, 동공 개방에 효과음이 난다. 같은 연결을 유지하면 반복하지 않는다.

### 달튼 상담 음악 (SND-33)

첫 인사에 DriveNight가 4초 동안 서서히 커진다. 달튼이 칩을 강제로 업데이트했다고 말할 때부터 2.4초 동안 음악이 잦아든다. 빨리 넘겨도 “그 뒤로 매일같이 사람들이 이상한 짓을 해.”가 표시되기 전에 곡을 끈다. 효과음은 유지한다. 첫 퍼즐과 질문까지 음악을 쉬고 두 번째 판을 열기 직전부터 6초 동안 Prisoner of Darkness가 커진다.

두 곡은 반복 재생한다. 상담실 복귀와 추가 씬으로 여는 약품 제조에서도 두 번째 곡이 이어진다. 곡과 크기, 시간은 소리 설정에서 조정하고 전체와 음악 음량을 함께 적용한다.

---

## 자세히

<details>
<summary>개발자용: 고칠 때 볼 것 (주의, 하지 않는 것, 구성, 코드 단서, 메모)</summary>

### 구성

- `Assets/Resources/Sound/SoundSettings.asset`의 Silent Scenes 목록에는 `EyeMazeTest`만 둔다. 씬 시작 음악과 환경음 연결은 보존한다.

- FMOD Studio 프로젝트는 `FMOD/Epic3Audio/`(FMOD Studio 2.04.00), 뱅크 빌드는 `FMOD/Epic3Audio/Build/`이고, Unity 설정은 `Assets/Resources/FMOD/FMODStudioSettings.asset`이 이 프로젝트를 가리킨다.
- 이벤트는 `event:/AMB/…`(깔리는 소리), `event:/BGM/…`(음악), `event:/SFX/…`(효과음), `event:/UI/…`(화면 조작 소리)로 나누고, 같은 이름의 버스로 나간다. 음악은 Music 뱅크, 나머지는 SFX 뱅크에 넣는다.
- 소리 크기는 FMOD VCA(`vca:/Master`, `vca:/BGM`, `vca:/SFX`, `vca:/UI`, `vca:/AMB`)로 조절한다. 각 버스는 같은 이름의 VCA와 Master VCA에 걸려 있다. 효과음 값은 SFX와 UI VCA에 함께 넣는다.
- Splice와 Suno에서 받은 원본과 편집본은 저장소에 올리지 않는다(`FMOD/Epic3Audio/Assets/Licensed/`는 `.gitignore`). 출처는 `FMOD/Epic3Audio/SOURCES.md`에 적는다.

### 코드 단서

기능을 고칠 때 먼저 볼 곳이다.

| 기능 | 찾을 곳 |
|---|---|
| SND-31 | `SoundVolume.Set`, `SoundVolume.ApplyAll`, `DreamSound.Mix` |
| SND-32 | `SoundSettings.IsSilentScene`, `SoundPlayer.StartSceneLoops`, `IrisBeams.Connect` |
| SND-33 | `EncounterGuide.ShowTalkStartGuide`, `DialogueScript.ReplyTriggerFor`, `DialogueRunner.SetReplyLine`, `SoundPlayer.NoteSceneLine`, `SoundPlayer.StartGreetingMusic`, `IrisBeams.PassStage`, `GameSound.EnterDaltonMemory`, `SoundPlayer.Update`, `SoundPlayer.StartSceneLoops`, `SoundSettings` |

### 메모

- FMOD Studio 2.04.00은 이벤트를 뱅크에 지정할 때(창, 명령줄 모두) 죽는다. 새 이벤트는 이벤트 XML에 뱅크 관계를 직접 넣고 `fmodstudiocl -diagnostic`, `-build`로 확인한다.
- `SND-01`~`SND-18`은 쓰지 않게 된 인트로 컷툰 작업(`feature/cutscene`)에서 썼다. 다시 쓰지 않는다.

</details>

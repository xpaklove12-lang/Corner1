# AGENTS.md

## 0. Git
- `dev`와 `master`에는 직접 푸시하지 않는다. 작업 브랜치에 커밋하고 PR로만 올린다.
- 커밋 메세지에 Co-Authored-By 등 AI 공동 작성자 줄을 넣지 않는다

## 1. Comment

- Unity `MonoBehaviour`의 Lifecycle 및 Callback 메서드를 제외한 모든 메서드의 상단에 XML `summary` 주석을 작성한다.
- `summary`에는 다음 내용을 포함한다.
  - 메서드가 수행하는 동작
  - 메서드가 사용하는 주요 입력값
  - 메서드가 반환하는 값 또는 변경하는 주요 상태
- 내부 주석은 짧은 평문 문장으로 작성하며, 2~3문장을 초과하지 않는다.
- 내부 주석에는 이모지와 Markdown 문법을 사용하지 않는다.

```csharp
/// <summary>
/// 이동 입력을 받아 현재 속도를 목표 속도로 변경한다.
/// moveInput을 사용하며, 변경된 속도를 _velocity에 저장한다.
/// </summary>
private void ProcessMovement(Vector2 moveInput)
{
    Vector3 direction = new Vector3(moveInput.x, 0f, moveInput.y);

    // 지면 이동에서는 입력 방향을 즉시 속도에 반영하지 않고 가속도로 처리한다.
    _velocity = Vector3.MoveTowards(
        _velocity,
        direction * _moveSpeed,
        _moveAcceleration * Time.fixedDeltaTime);
}
```

---

## 2. Field

### Inspector 설정값

- Inspector에 노출해야 하는 값만 `[SerializeField]`를 사용한다.
- `[SerializeField] public`은 사용하지 않는다.
- `[SerializeField]`가 필요하지 않은 필드는 `private`으로 선언한다.
### UI 생성 규칙
- 수사 단말과 설정 창을 만들거나 수정할 때 [UI 창 디자인 가이드](docs/art/ui-windows.md)의 역할별 색상, 부품, 글자와 배치 기준을 따른다. 세로 스크롤바는 [공용 프리팹](Assets/Prefabs/UI/Scrollbar.prefab)을 연결한다.
- UI는 uGUI(com.unity.ugui)와 TextMeshPro로 구성한다. UI Toolkit은 사용하지 않는다.
- UI GameObject는 코드(new GameObject, AddComponent, Instantiate 등)로 생성하지 않는다.
- UI GameObject는 Unity 에디터의 GameObject 생성 메뉴(Hierarchy 우클릭 > UI)로 생성하고, 씬 또는 프리팹에 저장한다.
  - 예: GameObject > UI > Canvas, GameObject > UI > Image, GameObject > UI > Text - TextMeshPro
- 스크립트는 생성된 UI 요소를 [SerializeField]로 참조만 한다.


### 외부 공개 상태

- 클래스 외부에서 값을 참조해야할 경우에만 `public` 프로퍼티를 사용한다.

---

## 3. Field 순서

### 역할 별 1차 분류

필드는 역할에 따라 [Header("")] attribute를 사용하여 그룹화한다.

그룹은 다음 순서로 배치한다.

1. `const`
2. `static`
3. `[Header("")]`
4. ...

### 접근 제한자 별 2차 분류

각 [Header("")] 그룹 내부의 필드는 다음 순서로 배치한다.

1. `[SerializeField] private`
2. `private/protected`
3. `public`

---

## 4. Access Modifier

### Field

- 모든 필드는 접근 제한자를 명시한다.

### Method

- 모든 메서드는 접근 제한자를 명시한다.
- 단, Unity Lifecycle, Callback 메서드는 접근 제한자를 생략한다.
- 단, Unity Lifecycle, Callback 메서드에 virtual, override, abstract 등 Method Modifier을 사용하는 경우에는 접근 제한자를 명시한다.

---

## 5. Using

`using`은 다음 순서로 작성한다.

1. `System`
2. `UnityEngine`
3. Unity 패키지
4. 외부 패키지
5. 프로젝트 namespace

각 그룹 사이에는 한 줄을 넣는다.

```csharp
using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

using Cinemachine;

using Game.Player;
using Game.System;
```

- 사용하지 않는 `using`은 제거한다.
- 같은 그룹 안에서는 알파벳 순서로 정렬한다.

---

## 6. Naming

- private 필드: `_camelCase`
- public 프로퍼티: `PascalCase`
- 메서드: `PascalCase`
- 지역 변수: `camelCase`
- 상수: `SCREAMING_SNAKE_CASE`
- enum 타입: `PascalCase`
- enum 값: `PascalCase`

---

## 7. Scope

- 요청받은 기능과 직접 관련된 코드만 수정한다.
- 요청받지 않은 클래스, 메서드, 변수의 이름을 변경하지 않는다.
- 요청받지 않은 리팩터링을 하지 않는다.
- 기존 동작을 변경하는 코드는 요청된 경우에만 수정한다.
- 테스트 코드 작성 금지

## 8. Code Structure

- 클래스를 나눌지는 줄 수가 아니라 역할로 판단한다. 한 클래스가 여러 역할을 맡으면 역할별 컴포넌트나 클래스로 나누고, partial 파일로 쪼개지 않는다.
- `Assets/Scripts/Runtime/`은 역할(UI, Data, Manager)이 아니라 기능별 폴더로 나눈다. 새 파일은 맞는 기능 폴더에 둔다. 한 기능만 쓰는 UI 코드도 그 기능 폴더에 둔다.
- 두 기능 이상이 쓰고 게임 내용을 모르는 코드만 `Core`나 `UI`에 둔다. 애매하면 그 기능을 지울 때 같이 지워지는지로 판단한다.
- Unity Lifecycle 순서와 Inspector 설정을 고려하여 불필요한 `null` check를 추가하지 않는다.
- 단, 씬에 따라 없을 수 있는 것(눈, 미로, 시선, 디렉터의 깜빡임·이동·문 연출·감정 컴포넌트)은 없을 때도 오류 없이 그 기능을 건너뛰게 짠다.

## 9. 애셋 생성 및 Inspector 설정

- 위치, 회전, 크기, 카메라 구도, 연출 시간 등 제작자가 조절할 값은 Inspector에 노출한다.
- 씬과 프리팹에 저장된 설정값을 기준으로 동작한다.
- Awake, OnEnable, Start 등에서 제작자가 설정한 Transform이나 카메라 값을 하드코딩된 값으로 덮어쓰지 않는다.
- OnValidate는 해당 컴포넌트의 입력값 검증에 사용하며, 다른 오브젝트의 Transform이나 카메라 설정을 자동 변경하지 않는다.
- 초기 배치는 애셋 생성 시 한 번 설정하고, 이후 수동 편집한 값을 보존한다.
- 자동 배치나 자동 크기 조절이 필요하면 명시적인 옵션으로 제공하고 기본값은 비활성화한다.
- 자동 배치는 별도 실행 기능으로 제공하여 제작자가 요청할 때만 적용한다.
- 기능상 반드시 필요한 이동과 초기화는 Inspector에 지정된 기준점과 설정값을 사용한다.
- 서로 독립적으로 편집해야 하는 기계, 종이, 카메라의 설정을 분리한다.

## 10. 씬과 프리팹

- 여러 씬이 같이 쓰는 오브젝트는 프리팹에서만 고친다.
  - UI: 공통 UI `Assets/Prefabs/UI/UICanvas.prefab`(대화 칸, 선택지, 상황 창, 필드 UI, 화면 전환), 미로 화면 UI `Assets/Prefabs/UI/MazeUICanvas.prefab`(파편 칸, 조합, 문 질문, 얼굴 칸, 기억 요약, 미로 게임, 문 여는 장면). 대화 창은 `Assets/Prefabs/UI/Dialogue/`. 미로가 있는 씬만 미로 화면 UI를 놓는다.
  - 핵심 오브젝트: `Assets/Prefabs/Core/` (디렉터, 게임 흐름, 게임 설정, EventSystem, 두 카메라, 눈, 책상 화면)
- 씬의 프리팹 인스턴스에는 씬 오브젝트 연결과 그 씬에만 있는 내용(손님 NPC, 파편, 층 맞추기 퍼즐, 씬 전용 UI)만 덮어쓰기나 덧붙인 오브젝트로 남긴다.
- 씬에서 고친 값을 프리팹에 올릴 때는 Overrides에서 바꾼 항목만 골라 Apply한다. 씬의 덮어쓰기까지 함께 올라가므로 Apply All을 쓰지 않는다.
- 지금 일부러 둔 씬별 값: FacilityCall의 필드 안내 글 위치.
- 새 씬은 기존 씬을 복사하지 않고 공통 프리팹을 놓아 만든다.
- 씬 루트는 네 묶음(원점의 빈 오브젝트)만 둔다. 시스템(게임 설정, 게임 흐름, 게임 디렉터, 상담 케이스, EventSystem), 카메라(Main Camera, Screen Camera), 월드(책상 화면, 눈, 인물, 필드), UI(UI 캔버스, 대화 기록). 새 오브젝트는 맞는 묶음 안에 넣는다.
- 화면은 배경, 캐릭터, UI 순으로 쌓는다. 순서는 Z가 아니라 다음으로 정한다.
  - 책상 화면(월드): Sprite Renderer의 Sorting Order. 배경 그림 -60, 손님 모습 -40, 거짓말 순간 어둠 -5.
  - UI: 층마다 캔버스 Sort Order(다른 캔버스 안이면 Override Sorting을 켠다). 아래에서 위로 도트 화면과 필드 UI 0, 들여다보기 버튼 10, 눈 가림 15, 미로 UI(얼굴 칸, 조합 화면, 마지막 문 단서, 미로 게임) 20, 만남 UI(대화 칸, 선택지) 30, 파편들 칸·문 질문·깜빡임 40, 상황 창 45, 기억 요약 48, 상담 기록 홀로그램 50, 게임오버 창 55, 화면 전환 60, 시작 독백 62, 빨리감기 65, 문 여는 장면 70, 시신을 찾은 장면과 헛걸음 장면 75, 홀로그램 큰 창 90, 기록 뒤 검은 화면과 타이틀로 돌아가기 버튼 95, 대화 기록 100. 새 UI는 맞는 층의 값을 쓴다.
- `[ExecuteAlways]` 스크립트는 에디트 모드에서 씬에 저장되는 값을 바꾸지 않는다. 에디트 모드 미리보기가 필요하면 미리보기 옵션(기본 끔)으로 둔다.
- UI 창 하나를 볼 때는 그 프리팹을 프리팹 모드로 연다. 씬 안에서는 Hierarchy의 눈 아이콘과 격리(Shift+H)를 쓴다. 이 보기 설정은 씬 파일에 저장되지 않는다.
- 프리팹 인스턴스가 덮어쓴 값은 Inspector의 Overrides에서 본다.
## 11. Spec-Driven Development (SDD)

- 작업 전에 `docs/README.md`에서 해당 문서 폴더를 찾는다. 기능 구현은 `docs/CONTRIBUTING.md`를 먼저 읽고 그 규칙과 절차를 따른다. `docs/design`, `docs/story`, `docs/art`, `docs/tech`는 자유 형식 자료이고 스펙 규칙을 따르지 않는다.
- 작업 문서 없이 기능 구현을 시작하지 않는다. 작업 문서는 `docs/tasks/<첫 ID>-<이름>.md`이고 진행 상태와 승인(`[제안]` → `[개발중]` → `[완료]`)을 여기서만 관리한다. 영역 스펙 `docs/specs/영역-이름.md`는 그 영역의 역할과 완료된 기능만 적고, 목록과 걸치는 변경은 `docs/specs/README.md`, 양식은 각 폴더의 `_TEMPLATE.md`를 따른다.
- 같은 기능에 새 영역 스펙을 만들지 않는다. 새 기능의 ID는 영역 스펙의 다음 번호를 쓰고, 요구사항 ID(`BLINK-03` 등)는 다시 쓰지 않는다.
- 구현은 `[개발중]` 작업 문서 단위로 하고 할 일을 체크한다. 끝나면 기능을 영역 스펙의 "기능"에 반영하고, 작업 문서를 `[완료]`로 바꿔 결과(ID별 충족 코드, 확인한 것, 확인하지 못한 것)를 쓴 뒤 `docs/tasks/done/`으로 옮긴다.
- 코드에는 요구사항 ID나 스펙 번호를 쓰지 않는다. 기능의 코드는 스펙의 "코드 단서" 표와 커밋 제목의 ID(`git log --grep=<ID>`)로 찾는다.
- 진행 상황을 물으면 `docs/tasks/`에서 `[제안]`, `[개발중]` 작업 문서를 모아 답한다. 영역 스펙에는 진행 상태를 쓰지 않는다.
- 작업을 시작할 때 `git config core.hooksPath`가 `.githooks`가 아니거나 `merge.unityyamlmerge.driver`가 없으면 `Tools/setup-git.ps1`을 실행한다(커밋 훅, 씬·프리팹 병합 도구 등록). 스펙 검사(`Tools/check-specs.ps1`)는 훅과 CI가 돌린다.
- 커밋 메세지 제안 시 스펙 작업은 요구사항 ID를 범위로 쓰고(예: `feat(BLINK-03,MEM-12): 깜빡임 뒤 파편 강조 추가`), 스펙 없는 정리 작업은 범위 없이 쓴다(예: `chore: 사용하지 않는 에셋 정리`).

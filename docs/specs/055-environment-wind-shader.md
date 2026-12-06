# 환경 바람 셰이더

## 1. 개요

- 목적: 커튼과 식생처럼 바람에 흔들려야 하는 환경 오브젝트를 위해, 기존 환경 표면 계산(스펙 056 Sub Graph)에 꼭짓점 흔들림을 더한 컬러, 흑백 바람 셰이더를 추가한다. 바람 방향과 세기는 씬의 컴포넌트 하나에서 조절한다.
- 대상: 환경 오브젝트를 배치하고 머티리얼을 설정하는 제작자

## 2. 범위

- 포함:
  - `EnvironmentWind.hlsl`: 꼭짓점 흔들림 함수
  - `SubG_EnvironmentWind.shadersubgraph`: 바람 함수를 감싸 오브젝트 공간 위치를 출력하는 Sub Graph
  - `SG_EnvironmentWind.shadergraph`: `SG_EnvironmentParts`와 같은 표면에 바람을 더한 컬러 셰이더
  - `SG_EnvironmentWind_Noir.shadergraph`: `SG_EnvironmentParts_Noir`와 같은 흑백 판정에 바람을 더한 흑백 셰이더
  - `EnvironmentWindSettings` 컴포넌트: 씬 전체 바람 방향, 세기, 돌풍, 거리 감쇠를 셰이더 전역 값으로 넘긴다
  - 부모 머티리얼 `M_EnvironmentWind`와 프리셋 Variant `M_Wind_Curtain`, `M_Wind_Plant`
- 제외:
  - 기존 `SG_EnvironmentParts`, `SG_EnvironmentParts_Noir`, 두 표면 Sub Graph 변경
  - 흔들림에 따른 노멀 재계산 (흔들려도 빛 판정은 원래 노멀 기준)
  - 마스크 확인용 디버그 표시
  - 플레이어 상호작용(밀려 눕기), 게임 연출 연동
  - 씬 배치와 메시 꼭짓점 색 칠하기

## 3. 기술 방향

- 사용 기술/API: Shader Graph 17.3 Custom Function(파일 방식), Sub Graph, `Shader.SetGlobalVector`
- 핵심 방식:
  - 흔들림은 꼭짓점 단계에서만 계산하고 Vertex Position 블록에 연결한다. 셰이더 그래프가 모든 패스(그림자, 깊이, DepthNormals)에 같은 위치를 쓰므로 그림자와 053 외곽선도 함께 흔들린다.
  - 흔들림 = 큰 흔들림(Sway) + 잔떨림(Flutter).
    - Sway: 바람 방향으로 `0~1` 사이를 오가며 기운다. 돌풍 값이 바람 방향을 따라 지나가며 세기를 키운다.
    - Flutter: 꼭짓점 노멀 방향으로 빠르게 떨린다. 월드 위치로 위상을 달리해 잎마다 다르게 떨린다.
    - 오브젝트 월드 원점으로 위상을 달리해 같은 메시를 여러 개 놓아도 같이 움직이지 않게 한다.
  - 흔들림 가중치 = 꼭짓점 색 마스크 × 높이 마스크.
    - 꼭짓점 색 채널: R = Sway 가중치, G = Flutter 가중치, B = 위상 오프셋, A = 예비.
    - `Vertex Color Mask`가 0이면 꼭짓점 색을 무시하고 가중치 1로 계산한다.
    - 높이 마스크 = `saturate(오브젝트 공간 y / Wind Height)`. `Wind Height`가 0이면 1이다. 아래가 고정된 식물은 양수(식물 높이), 위가 고정된 커튼은 피벗을 위에 두고 음수(커튼 길이)로 넣는다.
  - 바람 방향과 세기, 돌풍, 거리 감쇠는 전역 값 `_EnvironmentWindDirection`(xyz 방향, w 세기), `_EnvironmentWindGust`(x 세기, y 빈도), `_EnvironmentWindFade`(x 시작 거리, y 끝 거리)로 받는다. 머티리얼별 값은 흔들림 정도와 속도만 둔다.
  - 카메라와 오브젝트 원점 거리가 감쇠 시작 거리에서 끝 거리로 갈수록 흔들림을 0으로 줄인다.
  - `EnvironmentWindSettings`는 `[ExecuteAlways]`로 에디터에서도 매 프레임 전역 값을 넣어 Scene 뷰에서 미리 볼 수 있다. 바람 방향은 오브젝트의 앞(z) 방향이며 Gizmo 화살표로 표시한다. 비활성화되면 세기를 0으로 넣는다.
  - 바람 셰이더 두 개는 같은 속성 이름을 쓰므로, 스펙 052처럼 부모 `M_EnvironmentWind`의 셰이더만 바꿔 Variant 전체를 컬러와 흑백으로 전환한다.
- 선택하지 않은 방식:
  - 기존 `SG_EnvironmentParts`에 바람 옵션을 넣는 방식은 흔들리지 않는 대부분의 환경 오브젝트에도 꼭짓점 계산과 키워드 변형이 생기므로 쓰지 않는다.
  - 바람 켜기/끄기 키워드는 셰이더 변형 수가 늘어나므로 쓰지 않는다.
  - Unity 기본 WindZone은 셰이더 그래프에 값이 전달되지 않으므로 쓰지 않는다.
- 외부 의존성: com.unity.shadergraph 17.3.0, 스펙 056 Sub Graph, `EnvironmentParts.hlsl`, `EnvironmentPartsNoir.hlsl`

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| 클래스 | `EnvironmentWindSettings` (`Assets/EyeMaze/Scripts/Runtime/EnvironmentWindSettings.cs`) | 씬 바람 값을 셰이더 전역 값으로 전달 |
| HLSL | `Assets/EyeMaze/Arts/SG/EnvironmentWind.hlsl` | 꼭짓점 흔들림 계산 |
| Sub Graph | `Assets/EyeMaze/Arts/SG/SubG_EnvironmentWind.shadersubgraph` | 바람 함수, 오브젝트 위치, 노멀, 꼭짓점 색 입력 → 흔들린 위치 출력 |
| 셰이더 | `Assets/EyeMaze/Arts/SG/SG_EnvironmentWind.shadergraph` | 컬러 바람 셰이더 |
| 셰이더 | `Assets/EyeMaze/Arts/SG/SG_EnvironmentWind_Noir.shadergraph` | 흑백 바람 셰이더 |
| 머티리얼 | `M_EnvironmentWind`, `M_Wind_Curtain`, `M_Wind_Plant` | 부모와 프리셋 Variant |
| 프리팹 | 해당 없음 | 해당 없음 |
| 씬 | 해당 없음 (제작자가 씬에 `EnvironmentWindSettings`를 붙인 오브젝트를 하나 둔다) | 해당 없음 |
| ScriptableObject | 해당 없음 | 해당 없음 |

- 오브젝트 구성: 씬에 빈 GameObject 하나를 두고 `EnvironmentWindSettings`를 붙인다. 바람을 받는 오브젝트는 바람 머티리얼 Variant를 쓴다.
- 클래스 간 관계: `EnvironmentWindSettings` → 셰이더 전역 값 → `EnvironmentWind.hlsl`. 셰이더 그래프: 바람 속성 노드 → `SubG_EnvironmentWind` → Vertex Position 블록, 표면 속성 노드 → `SubG_EnvironmentSurface` 또는 `SubG_EnvironmentSurfaceNoir` → 출력 블록.
- 실행 순서 의존성: 해당 없음 (매 프레임 갱신)
- 기존 코드와의 접점: 스펙 056 Sub Graph를 그대로 사용한다. 기존 파일은 수정하지 않는다.

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[EnvironmentWindSettings 매 프레임 - FR-005] --> B{컴포넌트 활성?}
    B -- 예 --> C[방향, 세기, 돌풍, 감쇠 전역 값 설정]
    B -- 아니오 --> D[세기 0 설정 - FR-006]
    C --> E[꼭짓점 단계 SubG_EnvironmentWind - FR-001]
    D --> E
    E --> F[꼭짓점 색 마스크 x 높이 마스크 - FR-002]
    F --> G[카메라 거리 감쇠 - FR-003]
    G --> H[Sway + Flutter 오프셋 더한 오브젝트 위치]
    H --> I{셰이더 종류}
    I -- 컬러 --> J[SG_EnvironmentWind: SubG_EnvironmentSurface 표면 - FR-004]
    I -- 흑백 --> K[SG_EnvironmentWind_Noir: SubG_EnvironmentSurfaceNoir 판정 - FR-004]
```

## 6. 요구사항

- FR-001: 바람 셰이더의 꼭짓점은 바람 방향으로 기울며 흔들리는 Sway와 노멀 방향으로 떨리는 Flutter를 더한 위치로 이동한다.
- FR-002: 흔들림 가중치는 꼭짓점 색(R Sway, G Flutter, B 위상)과 높이 마스크를 곱해 정한다. `Vertex Color Mask`가 0이면 꼭짓점 색을 무시하고, `Wind Height`가 0이면 높이 마스크를 쓰지 않는다.
- FR-003: 카메라와 오브젝트 거리가 감쇠 시작 거리를 넘으면 흔들림이 줄어 끝 거리에서 0이 된다.
- FR-004: 컬러, 흑백 바람 셰이더의 표면 결과는 같은 값의 `SG_EnvironmentParts`, `SG_EnvironmentParts_Noir`와 같고, 두 셰이더는 같은 속성 이름을 써서 부모 셰이더 교체로 전환된다.
- FR-005: `EnvironmentWindSettings`가 활성화되어 있으면 에디터와 플레이 중 매 프레임 바람 전역 값을 갱신한다.
- FR-006: `EnvironmentWindSettings`가 비활성화되거나 없으면 바람 세기는 0이 되어 흔들리지 않는다.
- FR-007: 프리셋 Variant `M_Wind_Curtain`, `M_Wind_Plant`는 부모 `M_EnvironmentWind`에서 흔들림 값만 바꾼 머티리얼이다.

### 상태와 데이터

| 이름 | 타입 | 설명 | 초기값 |
|------|------|------|--------|
| `_EnvironmentWindDirection` | 전역 Vector4 | xyz 바람 방향(정규화), w 세기 | 없으면 0 |
| `_EnvironmentWindGust` | 전역 Vector4 | x 돌풍 세기, y 돌풍 빈도(초당 횟수) | 없으면 0 |
| `_EnvironmentWindFade` | 전역 Vector4 | x 감쇠 시작 거리, y 감쇠 끝 거리 | 없으면 0 |

머티리얼 속성 (Wind 분류, 컬러와 흑백 셰이더 공통):

| 이름 | 참조 이름 | 범위 | 기본값 | 설명 |
|------|-----------|------|--------|------|
| Sway Strength | `_WindSwayStrength` | 0~1 | 0.1 | 큰 흔들림 거리(m) |
| Sway Speed | `_WindSwaySpeed` | 0~10 | 1.5 | 큰 흔들림 속도 |
| Flutter Strength | `_WindFlutterStrength` | 0~0.2 | 0.02 | 잔떨림 거리(m) |
| Flutter Speed | `_WindFlutterSpeed` | 0~30 | 8 | 잔떨림 속도 |
| Wind Height | `_WindHeight` | 제한 없음 | 0 | 높이 마스크 길이(오브젝트 공간). 0이면 끔, 음수면 아래로 갈수록 흔들림 |
| Vertex Color Mask | `_WindVertexColorMask` | 0~1 | 1 | 꼭짓점 색 마스크 사용 정도 |

프리셋 값:

| 머티리얼 | Sway Strength | Sway Speed | Flutter Strength | Flutter Speed |
|----------|---------------|------------|------------------|---------------|
| `M_Wind_Curtain` | 0.15 | 1 | 0 | 8 |
| `M_Wind_Plant` | 0.08 | 1.5 | 0.03 | 10 |

### 예외 및 경계 조건

- 꼭짓점 색이 없는 메시는 흰색으로 읽혀 전체가 흔들린다. 꼭짓점 색이 검은 메시는 `Vertex Color Mask`를 0으로 두고 `Wind Height`로 고정부를 정한다.
- Static Batching은 메시를 월드 좌표로 합쳐 높이 마스크와 원점 위상이 깨진다. 바람 오브젝트는 Batching Static을 끈다.
- 흔들림이 메시 경계를 크게 넘으면 화면 가장자리에서 컬링될 수 있다. 흔들림 거리는 메시 크기 안에서 잡는다.
- 노멀은 재계산하지 않으므로 흔들려도 빛 판정과 흑백 경계는 원래 노멀 기준이다.
- Shader Graph 미리보기에는 전역 값이 없으므로 흔들리지 않는다.
- Scene 뷰에서 계속 흔들리는 모습을 보려면 Scene 뷰의 Always Refresh를 켠다.
- 감쇠 끝 거리가 시작 거리보다 작거나 같으면 시작 거리에서 바로 0이 된다.

## 7. Inspector 노출값

| 필드 | 타입 | 기본값 | 설명 |
|------|------|--------|------|
| `_strength` | float (0~2) | 1 | 전체 바람 세기 배율 |
| `_gustStrength` | float (0~1) | 0.3 | 돌풍이 더하는 세기 비율 |
| `_gustFrequency` | float (0~2) | 0.2 | 초당 돌풍 횟수 |
| `_fadeStartDistance` | float | 20 | 흔들림 감쇠가 시작되는 카메라 거리(m) |
| `_fadeEndDistance` | float | 40 | 흔들림이 0이 되는 카메라 거리(m) |

- 바람 방향은 컴포넌트가 붙은 오브젝트의 회전(앞 방향)으로 정한다.

## 8. 인수 조건

- FR-001: 씬에 `EnvironmentWindSettings`를 두고 `M_Wind_Plant`를 쓴 오브젝트를 보면 바람 방향으로 기울며 흔들리고 잎이 잘게 떨린다.
- FR-002: `Wind Height`를 식물 높이로 넣으면 바닥은 고정되고 위로 갈수록 크게 흔들린다. `Vertex Color Mask`를 0과 1로 바꾸면 꼭짓점 색 반영 여부가 바뀐다.
- FR-003: 카메라를 감쇠 끝 거리 밖으로 멀리하면 흔들림이 멈춘다.
- FR-004: 바람 세기를 0으로 두면 같은 값의 `SG_EnvironmentParts` 머티리얼과 화면이 같다. `M_EnvironmentWind`의 셰이더를 `SG_EnvironmentWind_Noir`로 바꾸면 Variant 값이 유지된 채 흑백으로 바뀐다.
- FR-005: 플레이하지 않고 Scene 뷰(Always Refresh)에서 흔들림이 보이고, 컴포넌트 오브젝트를 돌리면 바람 방향이 바뀐다.
- FR-006: 컴포넌트를 끄면 흔들림이 멈춘다.
- FR-007: 프리셋 Variant의 Inspector에서 Wind 분류 값만 부모와 다르게 표시된다.

## 9. 미결 사항

- 없음

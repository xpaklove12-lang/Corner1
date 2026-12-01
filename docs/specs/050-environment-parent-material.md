# 환경 부모 머티리얼과 셰이더 그래프

## 1. 개요

- 목적: 환경 머티리얼이 하나의 부모 머티리얼을 상속받아, 도트 표현과 전체 색감을 부모에서 한 번에 조절하고 자식은 텍스처만 바꿔 쓰게 한다.
- 대상: 3ds Max에서 내보낸 환경 모델의 머티리얼을 관리하는 아트 제작자

## 2. 범위

- 포함:
  - URP Lit 셰이더 그래프 `SG_EnvironmentParts` 작성 (기존 `M_EnvironmentParts.shadergraph`를 이름 변경 후 내용 교체)
  - 부모 머티리얼 `M_EnvironmentParts.mat` (기존 `MI_EnvironmentParts.mat`을 이름 변경)
  - 기존 머티리얼 5개를 부모의 Material Variant로 전환
  - Point 샘플링 토글, 전체 색 보정, 런타임 도트화, Emission
  - Roughness 맵을 Smoothness 값으로 조절
- 제외:
  - 투명, 알파 클립 표현
  - AO 맵, Metallic 맵 샘플링
  - 3ds Max 쪽 작업, FBX 임포트 설정 변경
  - 화면 Render Texture 연결 (모니터 화면은 별도 스펙)

## 3. 기술 방향

- 사용 기술/API: URP 17.3 Shader Graph (Universal Lit, Opaque, Metallic), Custom Function 노드 (HLSL 파일), Boolean Keyword, Material Variant
- 핵심 방식:
  - 샘플링, 도트화, 색 보정, 노멀 언팩, 발광을 Custom Function `EnvironmentParts.hlsl` 한 곳에서 처리하고, 그래프는 프로퍼티를 연결하고 결과를 마스터 스택에 넣는다.
  - Point 샘플링과 런타임 도트화는 Local Shader Feature Boolean Keyword로 켜고 끈다. 꺼진 기능은 셰이더 변형에서 빠진다.
  - 런타임 도트화는 `uv' = (floor(uv * PixelCount) + 0.5) / PixelCount`로 UV를 도트 칸 중심에 고정한다.
  - 색 보정은 `color = lerp(luma, base * BaseColor * GlobalTint, Saturation) * Brightness`로 계산한다.
  - Smoothness는 `(1 - RoughnessMap.r) * Smoothness`로 계산한다. Roughness Map 기본값은 검정이라 맵이 없으면 Smoothness 값이 그대로 나온다.
  - Roughness Map도 Base Map과 같은 샘플러와 도트화 UV로 읽는다.
  - 자식 Variant는 텍스처와 자기 고유 값만 덮어쓰고, 나머지는 부모 값을 그대로 상속한다.
- 선택하지 않은 방식: 노드만으로 같은 계산을 구성하는 방식은 노드 수가 30개를 넘어 관리가 어려우므로 쓰지 않는다. 기존 FBX 추출 셰이더(3ds Max Physical)는 쓰지 않는다.
- 외부 의존성: com.unity.render-pipelines.universal 17.3.0, com.unity.shadergraph 17.3.0

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| 셰이더 그래프 | `Assets/EyeMaze/Arts/FBX/Level/SG_EnvironmentParts.shadergraph` | 환경 공용 Lit 셰이더 |
| HLSL | `Assets/EyeMaze/Arts/FBX/Level/EnvironmentParts.hlsl` | Custom Function 본문 |
| 머티리얼 | `M_EnvironmentParts.mat` | 부모. 전체 공통 값 보관 |
| 머티리얼 Variant | `M_desk`, `M_Cavinet`, `M_Corridor`, `M_LevelTile_01`, `T_wide_monitor` | 자식. 텍스처와 고유 값만 덮어씀 |
| 프리팹 | 해당 없음 | 해당 없음 |
| 씬 | 해당 없음 | 해당 없음 |
| ScriptableObject | 해당 없음 | 해당 없음 |

- 오브젝트 구성: 해당 없음
- 클래스 간 관계: 자식 Variant → 부모 `M_EnvironmentParts.mat` → `SG_EnvironmentParts` → `EnvironmentParts.hlsl`
- 실행 순서 의존성: 해당 없음
- 기존 코드와의 접점:
  - 이름 변경은 `.meta`를 함께 옮겨 GUID를 유지한다. FBX의 Remapped Materials 연결은 GUID 기준이라 유지된다.
  - 기존 자식 머티리얼 5개의 이름은 3ds Max 머티리얼 이름과 맞춰야 하므로 바꾸지 않는다. 새로 만드는 자식은 3ds Max 머티리얼 이름을 그대로 쓴다.

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[메시 UV] --> B{런타임 도트화 켜짐?}
    B -- 예 --> C[UV를 도트 칸 중심으로 고정 - FR-004]
    B -- 아니오 --> D[원래 UV]
    C --> E{Point 샘플링 켜짐?}
    D --> E
    E -- 예 --> F[Point 샘플러로 읽기 - FR-003]
    E -- 아니오 --> G[텍스처 기본 샘플러로 읽기 - FR-003]
    F --> H[Base, Normal, Smoothness, Emission 계산 - FR-001, FR-006, FR-010]
    G --> H
    H --> I[틴트, 채도, 밝기 보정 - FR-005]
    I --> J[Lit 마스터 스택 출력 - FR-001]
```

```mermaid
flowchart TD
    A[부모 값 변경] --> B{자식이 그 값을 덮어씀?}
    B -- 예 --> C[자식 값 유지 - FR-008]
    B -- 아니오 --> D[자식에 부모 값 반영 - FR-008]
```

## 6. 요구사항

- FR-001: 머티리얼이 렌더링될 때 셰이더는 Base Map과 Base Color를 곱한 색, Normal Map, Metallic, Smoothness, Emission을 URP Lit으로 출력한다.
- FR-002: Normal Strength를 바꿀 때 셰이더는 노멀 강도를 그 값으로 조절한다.
- FR-003: Point Sampling이 켜져 있을 때 셰이더는 모든 텍스처를 Point 필터와 Repeat 랩으로 읽는다.
- FR-004: Pixelate가 켜져 있을 때 셰이더는 모든 텍스처를 Pixel Count 칸의 중심 UV로 읽는다.
- FR-005: 색을 출력할 때 셰이더는 Global Tint, Saturation, Brightness로 Base 색을 보정한다.
- FR-006: Emission Map과 Emission Color가 있을 때 셰이더는 둘을 곱한 값을 발광으로 출력한다.
- FR-007: 이름 변경 후에도 기존 FBX와 씬은 같은 머티리얼을 계속 참조한다.
- FR-008: 부모 값을 바꿀 때 그 값을 덮어쓰지 않은 자식 Variant는 바뀐 값을 따른다.
- FR-009: 기존 머티리얼 5개를 전환할 때 Base Map, Normal Map, Normal Strength, Base Color만 자식에 옮기고, 나머지 값은 부모에서 상속한다.
- FR-010: Roughness Map이 있을 때 셰이더는 `(1 - Roughness Map의 R) * Smoothness`를 Smoothness로 출력하고, 없을 때는 Smoothness 값을 그대로 출력한다.

### 상태와 데이터

| 이름 | 타입 | 설명 | 초기값 |
|------|------|------|--------|
| `_BaseMap` | Texture2D | 기본 색 텍스처 | white |
| `_BaseColor` | Color | 기본 색 곱 | (1,1,1,1) |
| `_NormalMap` | Texture2D (Normal) | 노멀 맵 | bump |
| `_NormalStrength` | Float [0,2] | 노멀 강도 | 1 |
| `_Metallic` | Float [0,1] | 금속성 | 0 |
| `_Smoothness` | Float [0,1] | 매끄러움 최대값 | 0.2 |
| `_RoughnessMap` | Texture2D (Linear) | 거칠기 맵, 흰색일수록 거침 | black |
| `_EmissionMap` | Texture2D | 발광 마스크 | white |
| `_EmissionColor` | Color (HDR) | 발광 색과 세기 | (0,0,0,1) |
| `_GlobalTint` | Color | 전체 틴트 | (1,1,1,1) |
| `_Saturation` | Float [0,2] | 채도 | 1 |
| `_Brightness` | Float [0,2] | 밝기 | 1 |
| `_POINT_SAMPLING` | Boolean Keyword | Point 샘플링 | 켜짐 |
| `_PIXELATE` | Boolean Keyword | 런타임 도트화 | 꺼짐 |
| `_PixelCount` | Vector2 | UV 0~1당 도트 칸 수 | (128,128) |

### 예외 및 경계 조건

- `_PixelCount`가 1보다 작음: 1로 고정하여 0 나누기를 막는다.
- UV가 0~1 밖으로 반복됨: 도트화와 Point 샘플링은 반복 영역에서도 같은 칸 크기로 동작한다.
- Roughness Map 텍스처가 sRGB로 임포트됨: 값이 어둡게 왜곡되므로 Inspector 안내대로 sRGB를 끈다. 현재 프로젝트에는 Roughness 텍스처가 없어 자동 변경은 하지 않는다.
- `M_LevelTile_01`의 Normal, Metallic, Roughness 텍스처는 프로젝트에 파일이 없음: Base Map만 옮기고 나머지는 비운다.
- 기존 3ds Max Physical 셰이더의 Roughness, Metallic, Emission 값: 옮기지 않고 부모 값을 상속한다.

## 7. Inspector 노출값

| 필드 | 타입 | 기본값 | 설명 |
|------|------|--------|------|
| Base Map | Texture2D | 없음 | 자식에서 지정 |
| Base Color | Color | 흰색 | 자식별 색 곱 |
| Normal Map | Texture2D | 없음 | 자식에서 지정 |
| Normal Strength | Float | 1 | 노멀 강도 |
| Metallic | Float | 0 | 부모 공통값 |
| Smoothness | Float | 0.2 | 부모 공통값. Roughness Map이 있으면 최대값 |
| Roughness Map | Texture2D | 없음 | 자식에서 지정. sRGB 끔 |
| Emission Map | Texture2D | 없음 | 발광 마스크 |
| Emission Color | HDR Color | 검정 | 발광 색 |
| Global Tint | Color | 흰색 | 부모에서 전체 틴트 |
| Saturation | Float | 1 | 부모에서 전체 채도 |
| Brightness | Float | 1 | 부모에서 전체 밝기 |
| Point Sampling | Toggle | 켜짐 | 도트 경계 선명 |
| Pixelate | Toggle | 꺼짐 | 런타임 도트화 |
| Pixel Count | Vector2 | (128,128) | 도트 칸 수 |

## 8. 인수 조건

- FR-001: `M_desk`를 쓰는 책상이 Base Map 색과 노멀 요철로 보이고 조명에 반응한다.
- FR-002: `M_desk`의 Normal Strength를 0으로 바꾸면 요철이 사라진다.
- FR-003: 부모의 Point Sampling을 끄고 켜면 가까이서 본 도트 경계가 흐려졌다가 선명해진다.
- FR-004: 부모의 Pixelate를 켜고 Pixel Count를 32로 바꾸면 모든 환경 텍스처의 도트가 굵어진다.
- FR-005: 부모의 Saturation을 0으로 바꾸면 모든 환경 머티리얼이 흑백이 된다.
- FR-006: `T_wide_monitor`의 Emission Color를 밝게 하면 해당 면이 빛난다.
- FR-007: `level_test 1.fbx`, `SM_Desk_Monitor.fbx`의 Materials 탭과 씬 오브젝트가 이름 변경 후에도 같은 머티리얼을 가리킨다.
- FR-008: 부모의 Smoothness를 바꾸면 덮어쓰지 않은 자식 전부가 함께 바뀐다.
- FR-009: 전환 후 각 자식 Inspector에서 덮어쓴 항목이 Base Map, Normal Map, Normal Strength, Base Color뿐이다.
- FR-010: Roughness Map을 넣은 자식은 맵의 검은 부분만 반짝이고, 부모 Smoothness를 0으로 내리면 전체 반짝임이 사라진다. 맵이 없는 자식은 기존과 같게 보인다.

## 9. 미결 사항

- 없음

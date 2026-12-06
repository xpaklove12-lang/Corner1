# 화면 외곽선 풀스크린 패스

## 1. 개요

- 목적: 흑백 누아르 화면에서 물체의 실루엣과 면이 꺾이는 경계를 펜 선처럼 검은 외곽선으로 그려, 형태를 선으로 읽히게 한다.
- 대상: 화면 연출을 조절하는 아트 제작자

## 2. 범위

- 포함:
  - 깊이와 노멀 차이로 경계를 찾는 풀스크린 셰이더 `NoirOutline.shader`
  - 외곽선 값을 담는 머티리얼 `M_NoirOutline.mat`
  - `PC_Renderer`에 Full Screen Pass Renderer Feature `NoirOutline` 추가
- 제외:
  - `Mobile_Renderer` 적용
  - 오브젝트별 외곽선 켜기와 끄기 (화면 전체에 적용)
  - 플레이 중 켜기와 끄기 (에디터에서 Renderer Feature 체크로 전환)
  - 스펙 052 셰이더 변경

## 3. 기술 방향

- 사용 기술/API: URP 17.3 `FullScreenPassRendererFeature`, `Blit.hlsl`의 `Vert`와 `_BlitTexture`, `DeclareDepthTexture.hlsl`의 `SampleSceneDepth`, `DeclareNormalsTexture.hlsl`의 `SampleSceneNormals`
- 핵심 방식:
  - Renderer Feature의 Requirements를 Depth와 Normal로 두어 URP가 깊이와 노멀 텍스처를 만들게 하고, Fetch Color Buffer로 현재 화면 색을 `_BlitTexture`로 받는다.
  - 픽셀마다 상하좌우 4개 이웃을 Thickness 픽셀 간격으로 읽는다.
  - 깊이 경계: 선형 깊이 차이의 최댓값이 `DepthThreshold × 중심 깊이`보다 크면 경계다. 멀리 있을수록 기준이 커져 먼 면이 선으로 뭉개지지 않는다.
  - 노멀 경계: `1 - dot(중심 노멀, 이웃 노멀)`의 최댓값이 NormalThreshold보다 크면 경계다.
  - 중심 깊이가 Max Distance보다 멀면 외곽선을 그리지 않는다. 하늘이 선으로 덮이는 것을 막는다.
  - 결과는 `lerp(화면 색, Outline Color, 경계 × Outline Color.a)`다.
  - 주입 시점은 Before Rendering Transparents다. 불투명 화면에만 외곽선을 그리고 유리 같은 투명 오브젝트는 그 위에 그린다(스펙 060). 외곽선 뒤에 Volume 색 보정이 적용된다.
- 선택하지 않은 방식: 메시를 뒤집어 키우는 Inverted Hull은 메시마다 패스와 머티리얼이 필요하고 면 내부 경계를 그리지 못하므로 쓰지 않는다. Shader Graph Fullscreen은 이웃 샘플 반복이 노드로 길어지므로 HLSL 셰이더로 작성한다.
- 외부 의존성: com.unity.render-pipelines.universal 17.3.0, `Assets/Settings/PC_Renderer.asset`

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| 셰이더 | `Assets/EyeMaze/Arts/NoirOutline/NoirOutline.shader` | 깊이, 노멀 경계 검출과 합성 |
| 머티리얼 | `Assets/EyeMaze/Arts/NoirOutline/M_NoirOutline.mat` | 외곽선 값 보관 |
| Renderer Feature | `PC_Renderer`의 `NoirOutline` (Full Screen Pass) | 화면에 머티리얼 적용 |
| 프리팹 | 해당 없음 | 해당 없음 |
| 씬 | 해당 없음 | 해당 없음 |
| ScriptableObject | 해당 없음 | 해당 없음 |

- 오브젝트 구성: 해당 없음
- 클래스 간 관계: `PC_Renderer` → `NoirOutline` Feature → `M_NoirOutline` → `NoirOutline.shader`
- 실행 순서 의존성: 노멀 텍스처는 각 셰이더의 DepthNormals 패스로 그려진다. 스펙 050, 052 셰이더 모두 이 패스를 가진다.
- 기존 코드와의 접점: `PC_Renderer.asset`에 Feature 하나를 추가한다. 기존 Decal, SSAO Feature는 바꾸지 않는다.

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[화면 픽셀] --> B{Feature 켜짐?}
    B -- 아니오 --> Z[원래 화면 - FR-006]
    B -- 예 --> C{중심 깊이가 Max Distance 이하?}
    C -- 아니오 --> Z2[원래 색 유지 - FR-005]
    C -- 예 --> D[Thickness 간격 이웃 4개 읽기 - FR-003]
    D --> E{깊이 차이가 기준 초과? - FR-001}
    E -- 예 --> G[Outline Color로 칠하기 - FR-004]
    E -- 아니오 --> F{노멀 차이가 기준 초과? - FR-002}
    F -- 예 --> G
    F -- 아니오 --> Z2
```

## 6. 요구사항

- FR-001: 이웃과의 선형 깊이 차이가 Depth Threshold × 중심 깊이보다 클 때 셰이더는 그 픽셀을 외곽선으로 칠한다.
- FR-002: 이웃과의 노멀 차이 `1 - dot`이 Normal Threshold보다 클 때 셰이더는 그 픽셀을 외곽선으로 칠한다.
- FR-003: Thickness를 바꿀 때 셰이더는 이웃을 읽는 간격을 그 픽셀 수로 바꿔 선 굵기를 조절한다.
- FR-004: 외곽선 픽셀에 셰이더는 Outline Color를 그 알파만큼 섞어 출력한다.
- FR-005: 중심 깊이가 Max Distance보다 멀 때 셰이더는 외곽선을 그리지 않는다.
- FR-006: `PC_Renderer`의 `NoirOutline` Feature 체크를 끌 때 화면에는 외곽선이 그려지지 않는다.

### 상태와 데이터

| 이름 | 타입 | 설명 | 초기값 |
|------|------|------|--------|
| `_OutlineColor` | Color | 선 색과 섞는 정도 | (0,0,0,1) |
| `_Thickness` | Float [0.5,4] | 이웃을 읽는 픽셀 간격 | 1 |
| `_DepthThreshold` | Float [0,0.5] | 깊이 경계 기준 비율 | 0.05 |
| `_NormalThreshold` | Float [0,1] | 노멀 경계 기준 | 0.4 |
| `_MaxDistance` | Float | 외곽선을 그리는 최대 거리 | 100 |

### 예외 및 경계 조건

- 하늘 배경: 깊이가 Max Distance보다 멀어 하늘 쪽에는 선을 그리지 않고, 물체 쪽 가장자리에만 선이 남는다.
- DepthNormals 패스가 없는 셰이더 (예: 일부 파티클, 투명 셰이더): 노멀 경계가 나오지 않고 깊이 경계만 그려진다.
- 투명 오브젝트: 깊이를 쓰지 않으므로 외곽선이 생기지 않는다.
- Scene 뷰: 같은 Renderer를 쓰므로 Scene 뷰에도 외곽선이 보인다.
- 품질이 Mobile: `Mobile_Renderer`에는 Feature가 없어 외곽선이 없다.

## 7. Inspector 노출값

| 필드 | 타입 | 기본값 | 설명 |
|------|------|--------|------|
| Outline Color | Color | 검정, 알파 1 | 알파를 낮추면 선이 옅어진다 |
| Thickness | Float | 1 | 선 굵기 (픽셀) |
| Depth Threshold | Float | 0.05 | 낮을수록 작은 높이 차이에도 선이 생긴다 |
| Normal Threshold | Float | 0.4 | 낮을수록 완만하게 꺾인 면에도 선이 생긴다 |
| Max Distance | Float | 100 | 이보다 먼 곳은 선을 그리지 않는다 |

## 8. 인수 조건

- FR-001: 책상을 바닥 위에서 보면 책상과 바닥, 하늘의 경계에 검은 선이 생긴다.
- FR-002: 책상 상판 모서리처럼 면이 꺾이는 곳에 검은 선이 생기고, Normal Threshold를 1로 올리면 그 선만 사라진다.
- FR-003: Thickness를 3으로 올리면 선이 굵어진다.
- FR-004: Outline Color를 빨강으로 바꾸면 선이 빨갛게 되고, 알파를 0으로 내리면 선이 사라진다.
- FR-005: Max Distance를 5로 내리면 카메라에서 5m보다 먼 물체의 선이 사라진다.
- FR-006: `PC_Renderer` Inspector에서 `NoirOutline` 체크를 끄면 외곽선이 사라지고, 켜면 다시 생긴다.

## 9. 미결 사항

- 없음

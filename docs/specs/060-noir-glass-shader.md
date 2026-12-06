# 흑백 유리 셰이더

## 1. 개요

- 목적: 흑백 화면에서 창문 유리(`SM_Glass`)가 창밖을 가리지 않고 투명하게 보이면서, 반사가 강한 곳과 비스듬한 가장자리만 흰 하이라이트로 그려져 유리로 읽히게 한다.
- 대상: 환경 머티리얼을 설정하는 제작자

## 2. 범위

- 포함:
  - 흑백 유리 셰이더 `EnvironmentGlassNoir.shader` (셰이더 이름 `EmotionTree/Environment/GlassNoir`)
  - 유리 머티리얼 `M_Glass_Noir`
  - `SM_Glass`의 머티리얼을 `M_Glass_Noir`로 교체
  - `FloorReflectionProbe` 범위를 유리까지 늘리고 다시 굽기
  - `PC_Renderer`의 `NoirOutline` 주입 시점을 Before Rendering Transparents로 변경 (스펙 053 설정 변경)
- 제외:
  - 굴절, 두께, 색유리 표현
  - 컬러 셰이더용 유리
  - 다른 오브젝트 머티리얼 변경

## 3. 기술 방향

- 사용 기술/API: URP 17.3 직접 작성 셰이더(UniversalForward 패스), `GlossyEnvironmentReflection`, `GetNormalizedScreenSpaceUV`
- 핵심 방식:
  - 표면 입력(텍스처, 노멀 맵)이 필요 없으므로 셰이더 그래프 대신 `NoirOutline.shader`처럼 HLSL 셰이더 파일로 작성한다.
  - 투명 큐(Transparent), `Blend One OneMinusSrcAlpha`(프리멀티플라이), `ZWrite Off`로 그린다. 그림자 패스와 깊이, 노멀 패스가 없어 그림자를 드리우지 않고 053 외곽선이 유리 면을 덮지 않는다.
  - 빛 값 = `휘도(반사 색) × Reflection Strength + Fresnel × Fresnel Strength`. `Fresnel = (1 - saturate(N·V))^Fresnel Power`.
  - 흑백 판정 `lit = smoothstep(Threshold - Softness, Threshold + Softness, 빛 값)` (Softness 0이면 step).
  - 색 = `lerp(흰색, 반사 색의 색상, Light Color Influence)` (059와 같은 정규화).
  - 출력: `rgb = 색 × lit`, `alpha = lit + (1 - lit) × Glass Opacity`. 흰 하이라이트는 불투명, 나머지는 Glass Opacity만큼 검게 덮이고 0이면 완전 투명이다.
  - 반사 흐림은 `perceptualRoughness = 1 - Smoothness`.
  - Forward+ 프로브 아틀라스와 블렌딩, 박스 투영 키워드는 URP Lit과 같이 선언한다.
  - 053 외곽선 패스는 노멀이 없는 하늘 영역을 검게 칠하는데, 투명 오브젝트 뒤에 그려지면 유리도 함께 덮는다. 외곽선 패스를 투명 오브젝트 전(Before Rendering Transparents)으로 옮겨 불투명 화면에만 외곽선을 그리고, 유리 같은 투명 오브젝트는 그 위에 그린다. 불투명 화면 결과는 변경 전과 같다.
- 선택하지 않은 방식: URP Lit 투명 머티리얼은 회색과 컬러 반사를 그려 흑백 화면에서 회색 필름처럼 보이므로 쓰지 않는다. 기존 흑백 셰이더 그래프는 투명도 출력이 없어 쓰지 않는다.
- 외부 의존성: Universal RP 17.3, 스펙 057 Reflection Probe, 스펙 059 색 정규화 방식

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| 셰이더 | `Assets/EyeMaze/Arts/SG/EnvironmentGlassNoir.shader` | 흑백 유리 |
| 머티리얼 | `Assets/EyeMaze/Arts/FBX/Level/M_Glass_Noir.mat` | 유리 값 |
| 씬 | `EyeMaze_AddLevel`의 `SM_Glass`, `FloorReflectionProbe` | 머티리얼 교체, 프로브 범위 확장 |
| 렌더러 | `Assets/Settings/PC_Renderer.asset`의 `NoirOutline` | 주입 시점 변경 |
| 프리팹 | 해당 없음 | 해당 없음 |
| ScriptableObject | 해당 없음 | 해당 없음 |

- 오브젝트 구성: `SM_Glass` MeshRenderer의 머티리얼 슬롯 1개를 `M_Glass_Noir`로 교체하고 Cast Shadows를 끈다.
- 클래스 간 관계: `M_Glass_Noir` → `EnvironmentGlassNoir.shader` → URP Reflection Probe
- 실행 순서 의존성: 해당 없음
- 기존 코드와의 접점: 없음 (새 파일)

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[유리 픽셀] --> B[Reflection Probe 반사 색 - FR-001]
    A --> C[Fresnel 가장자리 값 - FR-002]
    B --> D[빛 값 = 반사 휘도 x 세기 + Fresnel x 세기]
    C --> D
    D --> E{빛 값 >= Threshold?}
    E -- 예 --> F[흰 하이라이트, 조명 색 반영 - FR-003, FR-004]
    E -- 아니오 --> G[Glass Opacity만큼 검게, 0이면 투명 - FR-005]
```

## 6. 요구사항

- FR-001: 유리는 Reflection Probe에 비친 주변 밝기에 Reflection Strength를 곱해 빛 값에 더한다.
- FR-002: 유리는 시선과 면이 비스듬할수록 커지는 Fresnel 값에 Fresnel Strength를 곱해 빛 값에 더한다.
- FR-003: 빛 값이 Threshold 이상인 픽셀은 불투명한 흰 하이라이트로 그려진다.
- FR-004: 흰 하이라이트는 반사 색을 Light Color Influence만큼 띤다.
- FR-005: 빛 값이 Threshold 미만인 픽셀은 Glass Opacity만큼 검게 덮이고, 0이면 뒤가 그대로 보인다.
- FR-006: 유리는 그림자를 드리우지 않고 깊이와 노멀 텍스처에 기록하지 않는다.
- FR-007: 외곽선 패스는 투명 오브젝트보다 먼저 그려져 유리를 덮지 않는다.

### 상태와 데이터

| 이름 | 참조 이름 | 범위 | 기본값 |
|------|-----------|------|--------|
| Reflection Strength | `_ReflectionStrength` | 0~4 | 2 |
| Smoothness | `_Smoothness` | 0~1 | 0.95 |
| Fresnel Power | `_FresnelPower` | 0.5~10 | 5 |
| Fresnel Strength | `_FresnelStrength` | 0~2 | 0.5 |
| Threshold | `_Threshold` | 0~2 | 0.3 |
| Softness | `_Softness` | 0~0.5 | 0 |
| Glass Opacity | `_GlassOpacity` | 0~1 | 0 |
| Light Color Influence | `_LightColorInfluence` | 0~1 | 0 |

### 예외 및 경계 조건

- Reflection Probe가 없거나 유리가 범위 밖이면 스카이박스가 반사된다.
- 프로브는 구운 시점의 화면을 담으므로, 방 배치나 셰이더를 바꾸면 다시 굽는다.
- 유리 면 하나짜리 메시라 뒷면은 그리지 않는다 (Cull Back). 반대쪽에서 보면 보이지 않는다.
- 투명 오브젝트끼리 겹치면 정렬 순서에 따라 그려진다.
- 외곽선 주입 시점 변경으로 다른 투명 오브젝트(스프라이트 등)도 외곽선 위에 그려진다. 투명 오브젝트에는 외곽선이 생기지 않는다.

## 7. Inspector 노출값

- 위 상태와 데이터 표의 속성 (`M_Glass_Noir` Inspector)

## 8. 인수 조건

- FR-001: Reflection Strength를 올리면 유리에 방 안의 밝은 물체가 흰색으로 비친다.
- FR-002: 유리를 비스듬히 보면 가장자리 쪽이 하얗게 된다.
- FR-003, FR-005: Glass Opacity 0에서 하이라이트가 아닌 부분은 창밖이 그대로 보이고, 0.5로 올리면 어둡게 덮인다.
- FR-004: Light Color Influence 1에서 하이라이트가 비친 물체의 조명 색을 띤다.
- FR-006: 유리가 바닥에 그림자를 드리우지 않고, 외곽선이 유리 면 위에 생기지 않는다.
- FR-007: 창밖 하늘 영역이 검은색으로 유지된 채 유리 하이라이트가 그 위에 보인다.

## 9. 미결 사항

- 없음

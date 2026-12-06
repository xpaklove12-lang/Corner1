# 환경 흑백 누아르 셰이더

## 1. 개요

- 목적: 환경 머티리얼을 컬러 없이 빛이 닿는 곳은 흰색, 닿지 않는 곳은 검은색으로 표현하고, 노멀과 디테일은 검은 선으로 남기는 흑백 셰이더를 추가한다. 기존 부모 `M_EnvironmentParts`와 자식 Variant 계층은 그대로 두고, 부모의 셰이더만 바꿔 에디터에서 전체를 전환한다.
- 대상: 환경 머티리얼을 관리하는 아트 제작자

## 2. 범위

- 포함:
  - URP Unlit 셰이더 그래프 `SG_EnvironmentParts_Noir` 작성
  - 빛 계산과 흑백 판정을 담은 HLSL `EnvironmentPartsNoir.hlsl` 작성
  - 메인 라이트, 추가 라이트(포인트, 스포트)와 그림자를 반영한 흑백 판정
  - 라이트맵에 구운 빛(Area 라이트 포함)을 반영한 흑백 판정
  - 노멀 맵, Ink Map, 발광을 검은 선 또는 흰 영역으로 표현 (Base Map 무늬는 스펙 058 Albedo Influence)
  - 스펙 050과 같은 프로퍼티 이름 유지로 부모 셰이더 교체 시 자식 값 보존
- 제외:
  - 플레이 중 컬러와 흑백 전환
  - 화면 외곽선 풀스크린 패스 (별도 스펙)
  - 씬 Lighting, Volume, 렌더러 설정 변경
  - 오브젝트 Static 설정, FBX Generate Lightmap UVs 설정 변경
  - 라이트맵이 없는 오브젝트의 Light Probe 반영
  - `M_EnvironmentParts`의 셰이더 교체 작업 자체 (제작자가 Inspector에서 수행)
  - 기존 `SG_EnvironmentParts`, `EnvironmentParts.hlsl` 동작 변경

## 3. 기술 방향

- 사용 기술/API: URP 17.3 Shader Graph Universal Unlit (Keep Lighting Variants 켜짐), Custom Function 노드 (HLSL 파일), URP `Lighting.hlsl`의 `GetMainLight`, `GetAdditionalLight`, `LIGHT_LOOP_BEGIN`, `TransformWorldToShadowCoord`, `SampleLightmap`
- 핵심 방식:
  - Unlit의 Keep Lighting Variants를 켜서 메인 라이트 그림자, 추가 라이트, 소프트 섀도, Forward+ 클러스터 키워드를 URP가 넣게 한다. 그래프에 조명 키워드를 직접 만들지 않는다.
  - 빛 값은 `light = Σ saturate(dot(N, L)) × 감쇠 × 그림자 × 휘도(라이트 색)`로 메인 라이트와 추가 라이트를 더한다. Forward+에서는 `LIGHT_LOOP_BEGIN`과 방향광 루프로 추가 라이트를 순회한다.
  - 라이트맵이 있는 오브젝트(`LIGHTMAP_ON`)는 UV1에 `unity_LightmapST`를 적용한 UV로 `SampleLightmap`을 읽고, 그 휘도에 Baked Light Strength를 곱해 빛 값에 더한다. 라이트맵에는 Baked 라이트만 들어가므로 실시간 라이트와 중복되지 않는다.
  - 흑백 판정은 `lit = smoothstep(Threshold - Softness, Threshold + Softness, light)`로 한다.
  - N은 노멀 맵을 Normal Strength로 조절한 뒤 탄젠트 공간에서 월드로 바꾼 값이라, 빛을 등진 홈과 모서리가 검게 남는다.
  - 잉크는 `ink = step(0.5, InkMap.r)`로 구하고, `result = lit × (1 - ink)`로 빛 받은 곳에만 검은 선을 찍는다. Base Map 무늬는 스펙 058의 Albedo Influence가 빛 값에 곱해 표현하므로 별도의 무늬 기준값은 두지 않는다.
  - 발광은 `휘도(EmissionMap × EmissionColor) ≥ Threshold`이면 빛과 상관없이 흰색으로 둔다.
  - 텍스처 샘플링, Point 샘플링, 도트화는 `EnvironmentParts.hlsl`의 `EP_Sample`, `EP_PixelateUV`를 include해서 그대로 쓴다.
  - 스펙 050 그래프의 프로퍼티와 키워드를 같은 이름으로 모두 선언한다. 흑백에서 쓰지 않는 Metallic, Smoothness, Roughness Map, Global Tint, Saturation, Brightness도 선언해서 부모 셰이더를 되돌릴 때 값이 남게 한다.
- 선택하지 않은 방식: Lit 타깃에서 Base Color만 흑백으로 넣는 방식은 URP의 스펙큘러와 환경 반사가 회색을 남기므로 쓰지 않는다. 그래프에 조명 키워드를 직접 선언하는 방식은 URP 버전마다 키워드가 바뀌므로 쓰지 않는다. 포스트프로세스 흑백화는 텍스처 색이 판정에 섞이므로 쓰지 않는다.
- 외부 의존성: com.unity.render-pipelines.universal 17.3.0, com.unity.shadergraph 17.3.0, 스펙 050의 `EnvironmentParts.hlsl`

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| 셰이더 그래프 | `Assets/EyeMaze/Arts/SG/SG_EnvironmentParts_Noir.shadergraph` | 환경 흑백 Unlit 셰이더 |
| HLSL | `Assets/EyeMaze/Arts/SG/EnvironmentPartsNoir.hlsl` | 빛 계산, 흑백 판정, 잉크, 발광 |
| 프리팹 | 해당 없음 | 해당 없음 |
| 씬 | 해당 없음 | 해당 없음 |
| ScriptableObject | 해당 없음 | 해당 없음 |

- 오브젝트 구성: 해당 없음
- 클래스 간 관계: `SG_EnvironmentParts_Noir` → `EnvironmentPartsNoir.hlsl` → `EnvironmentParts.hlsl`. 전환 시 자식 Variant → 부모 `M_EnvironmentParts.mat` → `SG_EnvironmentParts_Noir`.
- 실행 순서 의존성: 해당 없음
- 기존 코드와의 접점: `EnvironmentParts.hlsl`을 include만 하고 수정하지 않는다.

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[UV] --> B[도트화와 Point 샘플링 - FR-007]
    B --> C[노멀 맵을 월드 노멀로 - FR-003]
    C --> D[메인 라이트와 추가 라이트의 빛 합산 - FR-001]
    D --> D2{라이트맵 있음?}
    D2 -- 예 --> D3[구운 빛 더하기 - FR-010]
    D2 -- 아니오 --> E
    D3 --> E{빛 값이 Threshold 이상?}
    E -- 예 --> F[흰색 - FR-001, FR-002]
    E -- 아니오 --> G[검은색 - FR-001]
    F --> H{Ink Map 잉크?}
    H -- 예 --> G2[검은 선 - FR-005]
    H -- 아니오 --> I[흰색 유지]
    G --> J{발광이 Threshold 이상?}
    G2 --> J
    I --> J
    J -- 예 --> K[흰색 - FR-006]
    J -- 아니오 --> L[판정 결과 출력]
```

```mermaid
flowchart TD
    A[부모 M_EnvironmentParts의 Shader 변경] --> B{같은 이름 프로퍼티?}
    B -- 예 --> C[자식 오버라이드 유지 - FR-008]
    B -- 아니오 --> D[흑백 전용 값은 부모 기본값 사용 - FR-008]
```

## 6. 요구사항

- FR-001: 머티리얼이 렌더링될 때 셰이더는 메인 라이트와 추가 라이트의 빛 값이 Light Threshold 이상인 픽셀을 흰색, 미만인 픽셀을 검은색으로 출력한다.
- FR-002: Light Softness를 바꿀 때 셰이더는 흰색과 검은색 경계의 폭을 그 값으로 조절한다.
- FR-003: Normal Map이 있을 때 셰이더는 Normal Strength로 조절한 노멀로 빛 값을 계산한다.
- FR-004: 삭제됨. Base Map 무늬 표현은 스펙 058 FR-003(Albedo Influence)이 맡는다.
- FR-005: Ink Map의 R이 0.5 이상일 때 셰이더는 빛 받은 영역의 그 픽셀을 검은색으로 출력한다.
- FR-006: Emission Map과 Emission Color를 곱한 휘도가 Light Threshold 이상일 때 셰이더는 빛과 상관없이 그 픽셀을 흰색으로 출력한다.
- FR-007: Point Sampling과 Pixelate 키워드가 켜져 있을 때 셰이더는 스펙 050과 같은 방식으로 모든 텍스처를 읽는다.
- FR-008: 부모 머티리얼의 셰이더를 `SG_EnvironmentParts`와 `SG_EnvironmentParts_Noir` 사이에서 바꿀 때 자식 Variant의 같은 이름 오버라이드 값은 유지된다.
- FR-009: 흑백 셰이더를 쓰는 오브젝트는 그림자를 드리운다.
- FR-010: 오브젝트에 라이트맵이 있을 때 셰이더는 라이트맵 휘도에 Baked Light Strength를 곱한 값을 빛 값에 더해 흑백을 판정한다.

### 상태와 데이터

| 이름 | 타입 | 설명 | 초기값 |
|------|------|------|--------|
| `_BaseMap` | Texture2D | Albedo Influence(스펙 058)용 텍스처 | white |
| `_BaseColor` | Color | Base Map 곱 | (1,1,1,1) |
| `_NormalMap` | Texture2D (Normal) | 노멀 맵 | bump |
| `_NormalStrength` | Float [0,2] | 노멀 강도 | 1 |
| `_EmissionMap` | Texture2D | 발광 마스크 | white |
| `_EmissionColor` | Color (HDR) | 발광 색과 세기 | (0,0,0,1) |
| `_PixelCount` | Vector2 | UV 0~1당 도트 칸 수 | (128,128) |
| `_POINT_SAMPLING` | Boolean Keyword | Point 샘플링 | 켜짐 |
| `_PIXELATE` | Boolean Keyword | 런타임 도트화 | 꺼짐 |
| `_LightThreshold` | Float [0,2] | 흰색이 되는 빛 값 | 0.5 |
| `_LightSoftness` | Float [0,0.5] | 경계 폭 | 0.01 |
| `_InkMap` | Texture2D (Linear) | R 0.5 이상이 검은 선 | black |
| `_BakedLightStrength` | Float [0,4] | 라이트맵 빛에 곱하는 값 | 1 |
| `_Metallic`, `_Smoothness`, `_Roughness_Map`, `_GlobalTint`, `_Saturation`, `_Brightness` | 스펙 050과 같음 | 흑백에서 쓰지 않음. 셰이더를 되돌릴 때 값 보존용 | 스펙 050과 같음 |

### 예외 및 경계 조건

- 씬에 라이트가 없음: 빛 값이 0이라 발광 외 전체가 검은색이다.
- Static이 아니거나 라이트맵에 포함되지 않은 오브젝트: 구운 빛이 더해지지 않고 실시간 라이트로만 판정한다.
- 라이트맵에 하늘 앰비언트가 함께 구워짐: 어두운 곳의 빛 값이 올라가므로, Environment Lighting 세기를 낮추거나 Baked Light Strength, Light Threshold로 조절한다.
- Lightmap UV(UV2)가 없는 메시: Unity가 UV1로 굽기 때문에 타일링 UV에서는 라이트맵이 겹친다. FBX의 Generate Lightmap UVs를 켜야 한다.
- 라이트 색이 어두움: 빛 값에 라이트 색의 휘도를 곱하므로 Intensity를 올려야 흰색이 된다.
- Shader Graph 미리보기: 라이트 정보가 없으므로 고정된 방향광 하나로 계산한다.
- Light Softness가 0: 경계는 `step`과 같이 두 값으로만 나뉜다.
- 부모를 흑백으로 바꾼 뒤 자식에 흑백 전용 값(`_InkMap` 등)을 덮어씀: 되돌린 뒤에도 자식에 값이 남지만 컬러 셰이더에서는 쓰이지 않는다.

## 7. Inspector 노출값

| 필드 | 타입 | 기본값 | 설명 |
|------|------|--------|------|
| Light Threshold | Float | 0.5 | 높을수록 흰 영역이 줄어든다 |
| Light Softness | Float | 0.01 | 0에 가까울수록 경계가 날카롭다 |
| Ink Map | Texture2D | 없음 | 손으로 그리거나 Painter에서 Cavity로 구운 선. sRGB 끔 |
| Baked Light Strength | Float | 1 | 라이트맵 빛의 세기. 0이면 구운 빛을 무시한다 |
| 나머지 | 스펙 050과 같음 | 스펙 050과 같음 | 컬러 셰이더와 공유 |

## 8. 인수 조건

- FR-001: 부모 셰이더를 흑백으로 바꾸면 방향광을 받는 면은 흰색, 등진 면과 그림자는 검은색이고 회색이 없다.
- FR-002: Light Softness를 0.2로 올리면 경계가 회색 그라데이션으로 넓어지고, 0.01로 내리면 다시 날카로워진다.
- FR-003: `M_Desk`의 Normal Strength를 2로 올리면 책상 위 검은 디테일 선이 늘고, 0으로 내리면 사라진다.
- FR-004: 삭제됨 (스펙 058 FR-003 참고).
- FR-005: Ink Map에 흰 선을 그린 텍스처를 넣으면 빛 받은 곳에서 그 선이 검게 보인다.
- FR-006: `M_wide_monitor`의 Emission Color를 밝게 하면 그림자 속에서도 화면이 흰색이다.
- FR-007: 부모의 Pixelate를 켜고 Pixel Count를 32로 바꾸면 노멀 디테일과 Ink Map 선이 굵은 도트 단위로 끊긴다.
- FR-008: 부모 셰이더를 흑백으로 바꿨다가 `SG_EnvironmentParts`로 되돌리면 각 자식의 Base Map, Normal Map, Smoothness 등 값이 바꾸기 전과 같다.
- FR-009: 흑백 상태에서 책상이 바닥에 검은 그림자를 드리운다.
- FR-010: Static과 Lightmap UV를 갖춘 바닥에 Area 라이트를 굽고 흑백으로 보면, Area 라이트가 비추는 영역이 흰색이 된다. Baked Light Strength를 0으로 내리면 그 영역이 실시간 라이트 기준으로 돌아간다.

## 9. 미결 사항

- 없음

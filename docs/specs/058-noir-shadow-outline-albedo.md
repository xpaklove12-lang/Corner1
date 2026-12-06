# 어두운 곳 흰 외곽선과 흑백 텍스처 밝기 반영

## 1. 개요

- 목적: 검은 그림자 영역에서도 외곽선이 보이도록 바탕이 어두우면 선을 흰색으로 바꾸고, 흑백 셰이더가 컬러 텍스처의 밝기를 빛에 곱해 빛 받은 곳에서 벽지 같은 무늬가 드러나게 한다.
- 대상: 흑백 화면의 외곽선과 환경 머티리얼을 조절하는 제작자

## 2. 범위

- 포함:
  - `NoirOutline.shader`에 어두운 바탕 선 색 전환 속성 추가 (스펙 053 확장)
  - `EnvironmentPartsNoir.hlsl`, `SubG_EnvironmentSurfaceNoir`, `SG_EnvironmentParts_Noir`, `SG_EnvironmentWind_Noir`에 `Albedo Influence` 속성 추가
  - 같은 파일에서 역할이 겹치는 `Pattern Threshold` 속성 삭제
- 제외:
  - `M_NoirOutline`, 환경 머티리얼 값 변경 (기본값은 지금 화면과 같다)
  - 컬러 셰이더 변경
  - 외곽선 검출 방식 변경

## 3. 기술 방향

- 사용 기술/API: URP Full Screen Pass 셰이더, Shader Graph Sub Graph, 커스텀 함수
- 핵심 방식:
  - 외곽선: 경계 픽셀에서 화면 색(포스트 프로세싱 전 선형 색)의 휘도를 구한다. `Invert In Shadow`가 켜져 있고 휘도가 `Shadow Luminance`보다 낮으며, 자신과 이웃 4픽셀 모두 노멀 텍스처 값이 있으면 `Shadow Outline Color`(기본 흰색)로, 아니면 기존 `Outline Color`로 칠한다.
  - 경계 검출 자체는 바꾸지 않는다. 노멀을 쓰지 않는 하늘 같은 영역은 노멀 텍스처가 0이라 전체가 경계로 잡혀 지금도 검은색으로 덮이는데, 이 영역의 선은 기존 색으로 남겨 흰색으로 덮이지 않게 한다.
  - 흑백 판정: 베이스 텍스처 × Base Color의 휘도를 sRGB 밝기(중간 회색 약 0.5)로 바꾼 값 `albedo`를 구하고, 빛 값에 `lerp(1, albedo, Albedo Influence)`를 곱한 뒤 기준값과 비교한다. AO, 반사를 더한 뒤, 기준값 비교 전에 곱한다.
  - 빛이 강한 곳은 어두운 무늬도 기준값을 넘어 흰색으로 날아가고, 빛이 약해질수록 어두운 무늬부터 검게 남는다. 그림자 안은 빛 값이 0이라 무늬가 보이지 않는다.
  - 기존 `Pattern Threshold`(텍스처 절대 밝기로 검게 칠하기)는 Albedo Influence와 역할이 겹치므로 흑백 셰이더, `SubG_EnvironmentSurfaceNoir`, `EnvironmentPartsNoir.hlsl`에서 삭제한다. 머티리얼 파일에 남은 값은 쓰이지 않는다.
- 선택하지 않은 방식: 외곽선 색을 바탕의 정반대 색(1 - 색)으로 바꾸는 방식은 회색 바탕에서 회색 선이 생겨 보이지 않으므로, 기준값으로 두 색 중 하나를 고른다.
- 외부 의존성: 스펙 052, 053, 056, 057

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| 셰이더 | `Assets/EyeMaze/Arts/NoirOutline/NoirOutline.shader` | 어두운 바탕 선 색 전환 |
| HLSL | `EnvironmentPartsNoir.hlsl` | Albedo Influence 계산 |
| Sub Graph | `SubG_EnvironmentSurfaceNoir.shadersubgraph` | Albedo Influence 입력 추가 |
| 셰이더 | `SG_EnvironmentParts_Noir`, `SG_EnvironmentWind_Noir` | Albedo Influence 속성 추가 |
| 프리팹 | 해당 없음 | 해당 없음 |
| 씬 | 해당 없음 | 해당 없음 |
| ScriptableObject | 해당 없음 | 해당 없음 |

- 오브젝트 구성: 해당 없음
- 클래스 간 관계: `PC_Renderer` → `NoirOutline` Feature → `M_NoirOutline` → `NoirOutline.shader`. 흑백 셰이더 속성 → `SubG_EnvironmentSurfaceNoir` → `EnvironmentPartsNoir.hlsl`
- 실행 순서 의존성: 해당 없음
- 기존 코드와의 접점: 스펙 053의 `Frag` 합성, 스펙 052의 흑백 판정

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[경계 픽셀] --> B{Invert In Shadow 켜짐, 바탕 휘도 < Shadow Luminance, 노멀 있음?}
    B -- 예 --> C[Shadow Outline Color로 칠하기 - FR-001]
    B -- 아니오 --> D[Outline Color로 칠하기 - FR-002]
    E[빛 값 + 반사, AO 적용] --> F[x lerp 1, 텍스처 밝기, Albedo Influence - FR-003]
    F --> G[기준값 비교로 흑백 판정]
```

## 6. 요구사항

- FR-001: `Invert In Shadow`가 켜져 있고 경계 픽셀의 바탕 휘도가 `Shadow Luminance`보다 낮으며 주변 노멀이 모두 있을 때 외곽선은 `Shadow Outline Color`로 그려진다.
- FR-002: `Invert In Shadow`가 꺼져 있거나, 바탕이 기준보다 밝거나, 노멀이 없는 픽셀이 섞인 경계의 외곽선은 기존 `Outline Color`로 그려진다.
- FR-003: 흑백 셰이더는 `Albedo Influence`만큼 텍스처 밝기를 빛 값에 곱해 판정한다.
- FR-004: 기본값(`Invert In Shadow` 꺼짐, `Albedo Influence` 0)에서 화면은 변경 전과 같다. 단 Pattern Threshold를 쓰던 머티리얼은 그 무늬 선이 사라진다.
- FR-005: 흑백 셰이더에는 `Pattern Threshold` 속성이 없다.

### 상태와 데이터

| 이름 | 참조 이름 | 타입 | 범위 | 기본값 |
|------|-----------|------|------|--------|
| Invert In Shadow | `_InvertInShadow` | Toggle | 0/1 | 0 |
| Shadow Outline Color | `_ShadowOutlineColor` | Color | | 흰색 (1,1,1,1) |
| Shadow Luminance | `_ShadowLuminance` | Float | 0~1 | 0.2 |
| Albedo Influence | `_AlbedoInfluence` | Float (흑백 셰이더, Noir 분류) | 0~1 | 0 |

### 예외 및 경계 조건

- 외곽선 패스는 포스트 프로세싱 전에 그려지므로 바탕 휘도는 Bloom, 톤매핑 전 값이다.
- 물체 경계 픽셀이 밝은 면과 어두운 면 중 어느 쪽에 속하느냐에 따라 같은 윤곽선이 구간별로 검은 선, 흰 선으로 나뉠 수 있다.
- `Albedo Influence`를 올리면 빛 값이 줄어드므로 화면이 어두워진다. 필요하면 `Light Threshold`를 낮춘다.
- 발광은 기존처럼 `Albedo Influence`와 상관없이 흰색으로 남는다.

## 7. Inspector 노출값

- 위 상태와 데이터 표의 속성 (`M_NoirOutline`, 흑백 환경 머티리얼 Inspector)

## 8. 인수 조건

- FR-001: `M_NoirOutline`의 `Invert In Shadow`를 켜면 검은 그림자 영역의 윤곽선이 흰 선으로 보인다.
- FR-002: 밝은 면 위 윤곽선과 하늘 영역은 계속 검은색이고, `Invert In Shadow`를 끄면 모든 선이 검은색이 된다.
- FR-003: 무늬 텍스처를 쓴 흑백 머티리얼의 `Albedo Influence`를 1로 올리면 빛 받은 곳에서 무늬가 흑백으로 드러나고, 그림자 안에서는 보이지 않는다.
- FR-004: 기본값에서 변경 전후 화면 캡처가 같다 (Pattern Threshold를 쓰던 머티리얼 제외).
- FR-005: 흑백 머티리얼 Inspector에 Pattern Threshold가 보이지 않는다.

## 9. 미결 사항

- 없음

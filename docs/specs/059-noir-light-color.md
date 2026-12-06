# 흑백 셰이더 조명 색 반영

## 1. 개요

- 목적: 흑백 셰이더의 흰 영역이 순백 대신 받은 조명의 색을 띠게 해, 따뜻한 조명 아래에서는 미색, 차가운 조명 아래에서는 푸른 흰색으로 보이게 한다. 밝기 판정과 2단 톤은 유지한다.
- 대상: 흑백 환경 머티리얼과 씬 조명을 조절하는 제작자

## 2. 범위

- 포함:
  - `EnvironmentPartsNoir.hlsl`에서 라이트, 라이트맵, 반사의 색 합산과 흰 영역 색 적용
  - `SubG_EnvironmentSurfaceNoir`, `SG_EnvironmentParts_Noir`, `SG_EnvironmentWind_Noir`에 `Light Color Influence` 속성 추가
- 제외:
  - 흑백 판정(빛 값, 기준값) 변경
  - 검은 영역 색 변경
  - 컬러 셰이더 변경
  - 씬 라이트 색 변경

## 3. 기술 방향

- 사용 기술/API: URP `Light.color`, `SampleLightmap`, `GlossyEnvironmentReflection`, 커스텀 함수
- 핵심 방식:
  - 빛 값을 더할 때 라이트마다 `가중치 = saturate(N·L) × 감쇠 × 그림자`를 구해 빛 값에는 `가중치 × 휘도(라이트 색)`, 색 합에는 `가중치 × 라이트 색`을 더한다. 라이트맵은 `라이트맵 색 × Baked Light Strength`, 반사는 `반사 색 × Reflection Strength × AO`를 색 합에 더한다.
  - 조명 색 = 색 합 ÷ 색 합의 가장 큰 채널. 가장 밝은 채널이 1이 되어 색만 남고 밝기는 버린다. 색 합이 0이면 흰색이다.
  - 출력 = 흑백 판정 결과 × `lerp(흰색, 조명 색, Light Color Influence)`. 검은 영역은 0이라 검은색으로 남는다.
  - 발광으로 흰색이 된 픽셀은 발광 색(Emission Map × Emission Color)을 같은 방식으로 정규화해 쓴다.
  - Shader Graph 미리보기는 조명 색을 흰색으로 둔다.
- 선택하지 않은 방식: Lit처럼 조명 밝기까지 곱하는 방식은 흰 면이 거리와 각도에 따라 회색 그라데이션이 되어 2단 톤이 사라지므로 쓰지 않는다.
- 외부 의존성: 스펙 052, 057, 058

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| HLSL | `EnvironmentPartsNoir.hlsl` | 색 합산, 조명 색 적용 |
| Sub Graph | `SubG_EnvironmentSurfaceNoir.shadersubgraph` | Light Color Influence 입력 추가 |
| 셰이더 | `SG_EnvironmentParts_Noir`, `SG_EnvironmentWind_Noir` | Light Color Influence 속성 추가 |
| 프리팹 | 해당 없음 | 해당 없음 |
| 씬 | 해당 없음 | 해당 없음 |
| ScriptableObject | 해당 없음 | 해당 없음 |

- 오브젝트 구성: 해당 없음
- 클래스 간 관계: 흑백 셰이더 속성 → `SubG_EnvironmentSurfaceNoir` → `EnvironmentPartsNoir.hlsl`
- 실행 순서 의존성: 해당 없음
- 기존 코드와의 접점: `EPN_LightAmount`, `EPN_ReflectionAmount`, `EnvironmentPartsNoir_float`

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[라이트, 라이트맵, 반사] --> B[빛 값 합산과 색 합산 - FR-001]
    B --> C[흑백 판정]
    C --> D{흰색?}
    D -- 아니오 --> E[검은색]
    D -- 예 --> F{발광으로 흰색?}
    F -- 예 --> G[발광 색 정규화 - FR-003]
    F -- 아니오 --> H[색 합 정규화 - FR-002]
    G --> I[lerp 흰색, 색, Light Color Influence - FR-004]
    H --> I
```

## 6. 요구사항

- FR-001: 흑백 셰이더는 빛 값을 합산할 때 라이트, 라이트맵, 반사의 색을 같은 가중치로 합산한다.
- FR-002: 흰 영역은 색 합을 가장 큰 채널로 나눈 조명 색을 `Light Color Influence`만큼 띤다.
- FR-003: 발광으로 흰색이 된 픽셀은 발광 색을 `Light Color Influence`만큼 띤다.
- FR-004: `Light Color Influence`가 0이면 화면은 변경 전과 같다.

### 상태와 데이터

| 이름 | 참조 이름 | 타입 | 범위 | 기본값 | 분류 |
|------|-----------|------|------|--------|------|
| Light Color Influence | `_LightColorInfluence` | Float | 0~1 | 0 | Noir |

### 예외 및 경계 조건

- 라이트 색이 흰색이면 1로 올려도 흰색이다.
- 색이 다른 라이트 두 개가 겹치는 곳은 두 색이 가중치대로 섞인다.
- 포스트 프로세싱(Bloom 색, 톤매핑)은 그 뒤에 따로 적용된다.

## 7. Inspector 노출값

- 위 상태와 데이터 표의 속성 (흑백 환경 머티리얼 Inspector, Noir 분류)

## 8. 인수 조건

- FR-001, FR-002: 스포트라이트 색을 주황으로 바꾸고 `Light Color Influence`를 1로 올리면 그 라이트를 받는 흰 면이 주황빛을 띤다.
- FR-003: 발광 색이 파란 머티리얼은 1에서 파란빛 흰색이 된다.
- FR-004: 0에서 변경 전후 캡처가 같다.

## 9. 미결 사항

- 없음

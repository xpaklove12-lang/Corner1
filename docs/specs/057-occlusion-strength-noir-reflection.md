# AO 세기 조절과 흑백 셰이더 반사

## 1. 개요

- 목적: AO 맵의 효과 정도를 머티리얼에서 조절하고, 흑백 셰이더를 쓰는 바닥 같은 재질이 주변을 비추는 반사를 표현하게 한다.
- 대상: 환경 머티리얼을 설정하는 제작자

## 2. 범위

- 포함:
  - 컬러, 흑백 셰이더(바람 셰이더 포함 4개)에 `Occlusion Strength` 속성 추가
  - 흑백 셰이더(바람 흑백 포함 2개)에 `Reflection Strength` 속성 추가와 반사 계산
  - 흑백 셰이더의 반사 흐림에 기존 `Smoothness`, `Roughness Map` 사용
  - `SubG_EnvironmentSurface`, `SubG_EnvironmentSurfaceNoir`, `EnvironmentPartsNoir.hlsl` 수정
- 제외:
  - 컬러 셰이더의 반사 계산 변경 (URP Lit의 Smoothness, Metallic 반사를 그대로 쓴다)
  - 씬 Reflection Probe 배치와 굽기 (제작자가 수행)
  - 스크린 공간 반사, 평면 반사
  - 머티리얼 값 변경

## 3. 기술 방향

- 사용 기술/API: Shader Graph Sub Graph, URP `GlossyEnvironmentReflection`(Reflection Probe, Forward+ 프로브 아틀라스 포함)
- 핵심 방식:
  - AO = `saturate(1 - (1 - AO 맵 R) * Occlusion Strength)`. 0이면 AO 없음, 1이면 기존과 같음, 1보다 크면 더 진하게.
  - 컬러 셰이더: `SubG_EnvironmentSurface`의 AO 샘플 뒤에 위 계산을 넣어 Occlusion 출력으로 보낸다.
  - 흑백 셰이더: `EnvironmentPartsNoir.hlsl`에서 빛 값에 곱하는 AO에 위 계산을 적용한다.
  - 흑백 반사: 노멀 맵을 반영한 월드 노멀로 시선 반사 방향을 구하고 `GlossyEnvironmentReflection`으로 Reflection Probe를 샘플한다. 그 휘도 × `Reflection Strength` × AO를 빛 값에 더한 뒤 흑백 판정한다. 반사된 밝은 물체가 바닥에 흰색으로 비친다.
  - 반사 흐림: 스무스니스 = `(1 - Roughness Map R) × Smoothness` (컬러 셰이더와 같은 식), 거칠기 = `1 - 스무스니스`.
  - `Reflection Strength` 기본값 0, `Occlusion Strength` 기본값 1이라 기존 머티리얼 화면은 바뀌지 않는다.
  - 흑백 셰이더의 `Smoothness`, `Roughness Map`은 Color Shader Only 분류에서 Noir 분류로 옮긴다. 참조 이름은 그대로다.
- 선택하지 않은 방식: 평면 반사 카메라는 바닥마다 장면을 한 번 더 그려야 해 비용이 커서 쓰지 않는다.
- 외부 의존성: 스펙 054, 055, 056, Universal RP 17.3

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| HLSL | `EnvironmentPartsNoir.hlsl` | AO 세기, 반사 계산 추가 |
| Sub Graph | `SubG_EnvironmentSurface.shadersubgraph` | Occlusion Strength 입력과 AO 계산 추가 |
| Sub Graph | `SubG_EnvironmentSurfaceNoir.shadersubgraph` | Roughness Map, Smoothness, Occlusion Strength, Reflection Strength 입력 추가 |
| 셰이더 | `SG_EnvironmentParts`, `SG_EnvironmentWind` | Occlusion Strength 속성 추가 |
| 셰이더 | `SG_EnvironmentParts_Noir`, `SG_EnvironmentWind_Noir` | Occlusion Strength, Reflection Strength 속성 추가, Smoothness와 Roughness Map 연결 |
| 프리팹 | 해당 없음 | 해당 없음 |
| 씬 | 해당 없음 | 해당 없음 |
| ScriptableObject | 해당 없음 | 해당 없음 |

- 오브젝트 구성: 해당 없음
- 클래스 간 관계: 셰이더 그래프 속성 노드 → 표면 Sub Graph 입력 → 커스텀 함수 또는 노드
- 실행 순서 의존성: 해당 없음
- 기존 코드와의 접점: 스펙 054의 AO 계산, 스펙 056의 Sub Graph 입력

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[AO 맵 R] --> B[Occlusion Strength로 AO 세기 조절 - FR-001]
    B --> C{셰이더 종류}
    C -- 컬러 --> D[Occlusion 출력]
    C -- 흑백 --> E[빛 값 x AO]
    F[Reflection Probe 샘플 - FR-002] --> G[Smoothness, Roughness Map으로 흐림 - FR-003]
    G --> H[휘도 x Reflection Strength x AO]
    E --> I[빛 값 + 반사 값]
    H --> I
    I --> J[흑백 판정]
```

## 6. 요구사항

- FR-001: 네 셰이더의 AO는 `Occlusion Strength`에 따라 0이면 효과 없음, 1이면 기존과 같음, 1보다 크면 더 진하게 적용된다.
- FR-002: 흑백 셰이더는 `Reflection Strength`가 0보다 크면 Reflection Probe에 비친 주변 밝기를 빛 값에 더해 흑백 판정한다.
- FR-003: 흑백 셰이더의 반사는 `Smoothness`가 낮거나 `Roughness Map`이 밝을수록 흐리게 샘플된다.
- FR-004: 기본값(`Occlusion Strength` 1, `Reflection Strength` 0)에서 네 셰이더의 화면은 변경 전과 같다.

### 상태와 데이터

| 이름 | 참조 이름 | 범위 | 기본값 | 분류 | 셰이더 |
|------|-----------|------|--------|------|--------|
| Occlusion Strength | `_OcclusionStrength` | 0~2 | 1 | 컬러: Surface, 흑백: Noir | 4개 모두 |
| Reflection Strength | `_ReflectionStrength` | 0~2 | 0 | Noir | 흑백 2개 |

### 예외 및 경계 조건

- 씬에 Reflection Probe가 없으면 스카이박스가 반사된다. 방 안 물체를 비추려면 방을 덮는 Reflection Probe를 두고 굽는다.
- Baked Reflection Probe는 Reflection Probe Static 오브젝트만 담는다. 정적이 아닌 오브젝트를 담으려면 Custom 타입에서 Dynamic Objects를 켜거나 Realtime 타입을 쓴다.
- 반사 프로브는 구운 시점의 셰이더로 찍힌다. 컬러와 흑백을 전환하면 다시 굽는다.
- 반사는 노멀 맵을 반영하므로 노멀이 강한 바닥은 반사가 흐트러진다.
- Shader Graph 미리보기에는 프로브가 없어 반사가 보이지 않는다.

## 7. Inspector 노출값

- 위 상태와 데이터 표의 두 속성 (머티리얼 Inspector)

## 8. 인수 조건

- FR-001: AO 맵이 있는 머티리얼에서 `Occlusion Strength`를 0, 1, 2로 바꾸면 홈의 어두움이 사라짐, 기존, 더 진함으로 바뀐다.
- FR-002: Reflection Probe를 둔 방에서 바닥 머티리얼의 `Reflection Strength`를 올리면 천장 조명 같은 밝은 물체가 바닥에 흰색으로 비친다.
- FR-003: `Smoothness`를 낮추면 바닥에 비친 모양이 흐려진다.
- FR-004: 기본값에서 변경 전후 화면 캡처가 같다.

## 9. 미결 사항

- 없음

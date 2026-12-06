# 환경 셰이더 표면 계산 Sub Graph 분리

## 1. 개요

- 목적: 환경 컬러 셰이더와 흑백 셰이더의 표면 계산을 Sub Graph로 분리해, 이후 바람 셰이더(스펙 055) 같은 파생 셰이더가 같은 표면 계산을 공유하고 수정은 한 곳에서만 하게 한다.
- 대상: 환경 셰이더를 관리하는 제작자

## 2. 범위

- 포함:
  - `SubG_EnvironmentSurface.shadersubgraph`: `SG_EnvironmentParts`의 표면 계산 노드(커스텀 함수, 러프니스, AO)를 옮긴 Sub Graph
  - `SubG_EnvironmentSurfaceNoir.shadersubgraph`: `SG_EnvironmentParts_Noir`의 흑백 판정 노드(커스텀 함수, UV, 위치, 노멀, 화면 위치)를 옮긴 Sub Graph
  - 두 셰이더 그래프를 속성 노드 → Sub Graph 노드 → 출력 블록 구조로 교체
- 제외:
  - 셰이더 결과 변경 (리팩터링 전후 화면이 같아야 한다)
  - 속성 이름, 참조 이름, 기본값, 분류, 키워드 변경
  - `EnvironmentParts.hlsl`, `EnvironmentPartsNoir.hlsl` 변경
  - 머티리얼 변경
  - 바람 셰이더 (스펙 055)

## 3. 기술 방향

- 사용 기술/API: Shader Graph 17.3 Sub Graph (`.shadersubgraph`), Sub Graph 노드
- 핵심 방식:
  - 셰이더 그래프의 속성(Blackboard), 키워드, Graph Settings는 그대로 둔다. 머티리얼은 셰이더 그래프의 속성 참조 이름으로 값을 저장하므로 값이 그대로 유지된다.
  - 속성 노드가 연결되던 내부 노드를 Sub Graph로 옮기고, 그 속성은 Sub Graph의 입력으로 만든다. 셰이더 그래프의 속성 노드는 Sub Graph 노드의 입력에 연결한다.
  - 출력 블록에 연결되던 값은 Sub Graph의 출력으로 내보낸다.
  - UV0, UV1, 위치, 노멀, 탄젠트, 바이탄젠트, 화면 위치 같은 입력 노드는 Sub Graph 안에 둔다.
  - `_POINT_SAMPLING`, `_PIXELATE` 키워드는 셰이더 그래프에 남긴다. 커스텀 함수의 `#if`는 최종 셰이더에 포함될 때 셰이더 그래프의 키워드로 판정된다.
  - Metallic처럼 속성이 출력 블록에 바로 연결된 값은 셰이더 그래프에 그대로 둔다.
- 선택하지 않은 방식: 표면 계산 전체를 HLSL 커스텀 함수 하나로 합치는 방식은 러프니스와 AO 노드까지 코드로 옮겨야 해 변경 범위가 커지므로, 기존 노드를 그대로 Sub Graph로 옮긴다.
- 외부 의존성: com.unity.shadergraph 17.3.0

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| Sub Graph | `Assets/EyeMaze/Arts/SG/SubG_EnvironmentSurface.shadersubgraph` | 컬러 표면 계산 (Base Color, Normal, Emission, Smoothness, Occlusion 출력) |
| Sub Graph | `Assets/EyeMaze/Arts/SG/SubG_EnvironmentSurfaceNoir.shadersubgraph` | 흑백 판정 (Out 출력) |
| 셰이더 | `SG_EnvironmentParts.shadergraph` | 속성, 설정, Sub Graph 노드, 출력 블록 |
| 셰이더 | `SG_EnvironmentParts_Noir.shadergraph` | 속성, 설정, Sub Graph 노드, 출력 블록 |
| 프리팹 | 해당 없음 | 해당 없음 |
| 씬 | 해당 없음 | 해당 없음 |
| ScriptableObject | 해당 없음 | 해당 없음 |

- 오브젝트 구성: 해당 없음
- 클래스 간 관계: 셰이더 그래프 속성 노드 → Sub Graph 노드 → 출력 블록. Sub Graph 안: 입력 → 커스텀 함수(`EnvironmentParts.hlsl` 또는 `EnvironmentPartsNoir.hlsl`)와 텍스처 노드 → 출력
- 실행 순서 의존성: 해당 없음
- 기존 코드와의 접점: 스펙 050, 052, 054의 셰이더 동작을 그대로 옮긴다. 이후 스펙 055 바람 셰이더는 두 Sub Graph를 사용한다.

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[머티리얼 속성 값] --> B[셰이더 그래프 속성 노드 - FR-003]
    B --> C{셰이더 종류}
    C -- 컬러 --> D[SubG_EnvironmentSurface - FR-001]
    C -- 흑백 --> E[SubG_EnvironmentSurfaceNoir - FR-002]
    D --> F[Base Color, Normal, Emission, Smoothness, Occlusion 블록]
    E --> G[Base Color 블록]
    F --> H[리팩터링 전과 같은 화면 - FR-004]
    G --> H
```

## 6. 요구사항

- FR-001: `SubG_EnvironmentSurface`는 기존 `SG_EnvironmentParts`의 커스텀 함수, Roughness Map 샘플과 Smoothness 곱, Occlusion Map 샘플을 담고 Base Color, Normal, Emission, Smoothness, Occlusion을 출력한다.
- FR-002: `SubG_EnvironmentSurfaceNoir`는 기존 `SG_EnvironmentParts_Noir`의 커스텀 함수와 입력 노드를 담고 흑백 색을 출력한다.
- FR-003: 두 셰이더 그래프는 기존 속성, 참조 이름, 기본값, 분류, 키워드, Graph Settings를 유지하고, 속성 노드를 Sub Graph 노드 입력에 연결한다.
- FR-004: 리팩터링 후 같은 머티리얼과 같은 시점의 화면은 리팩터링 전과 같다.

### 상태와 데이터

| 이름 | 타입 | 설명 | 초기값 |
|------|------|------|--------|
| Sub Graph 입력 | 셰이더 그래프 속성과 같은 타입 | 셰이더 그래프 속성 값을 받는다 | 셰이더 그래프 속성 기본값과 같음 |

### 예외 및 경계 조건

- Sub Graph를 단독으로 열면 `_PIXELATE` 같은 키워드가 없어 미리보기는 키워드가 꺼진 상태로 보인다.
- Sub Graph 입력 이름을 바꾸면 셰이더 그래프의 연결이 끊긴다. 입력 이름은 바꾸지 않는다.
- 흑백 Sub Graph의 커스텀 함수는 라이트 함수를 쓰므로 Fragment 단계에서만 쓸 수 있다.

## 7. Inspector 노출값

- 해당 없음 (머티리얼 Inspector는 리팩터링 전과 같다)

## 8. 인수 조건

- FR-001: `SG_EnvironmentParts`를 열면 Sub Graph 노드 하나에서 Base Color, Normal, Emission, Smoothness, Occlusion 블록으로 연결된다.
- FR-002: `SG_EnvironmentParts_Noir`를 열면 Sub Graph 노드 하나에서 Base Color 블록으로 연결된다.
- FR-003: 머티리얼 Inspector의 속성 목록과 값이 리팩터링 전과 같다.
- FR-004: 리팩터링 전후 같은 시점의 화면 캡처가 같다.

## 9. 미결 사항

- 없음

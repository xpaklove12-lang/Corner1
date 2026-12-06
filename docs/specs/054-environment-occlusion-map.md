# 환경 셰이더 AO 맵 입력

## 1. 개요

- 목적: 환경 공용 셰이더 `SG_EnvironmentParts`에 AO(Ambient Occlusion) 맵 칸을 추가해, 구운 AO로 홈과 틈의 간접광을 어둡게 만든다.
- 대상: 환경 머티리얼을 만드는 아트 제작자

## 2. 범위

- 포함:
  - `SG_EnvironmentParts.shadergraph`에 `Occlusion Map` 속성 추가
  - Occlusion Map의 R 채널을 Ambient Occlusion 출력 블록에 연결
  - 두 셰이더 그래프의 Allow Material Override를 켜 머티리얼별 Render Face 선택 노출
  - `SG_EnvironmentParts_Noir.shadergraph`와 `EnvironmentPartsNoir.hlsl`에 같은 이름의 `Occlusion Map` 입력을 추가해, 흑백 셰이더의 빛 값에 AO를 곱한다
- 제외:
  - 기존 머티리얼에 AO 텍스처 지정 (제작자가 직접 지정)
  - AO 텍스처 제작과 임포트 설정
  - SSAO Renderer Feature 설정 변경

## 3. 기술 방향

- 사용 기술/API: Shader Graph 17.3 Sample Texture 2D 노드, URP Lit의 Occlusion 출력
- 핵심 방식:
  - `Occlusion Map`을 UV0으로 샘플링하고 R 채널을 AO 값으로 쓴다.
  - `Occlusion Map` 기본 텍스처는 흰색이다. AO 맵이 없는 머티리얼은 AO가 1이 되어 지금과 똑같이 보인다.
  - 기존 `Roughness Map`과 같이 커스텀 함수 밖에서 샘플링한다. 커스텀 함수 `EnvironmentParts.hlsl`은 바꾸지 않는다.
- 선택하지 않은 방식: 커스텀 함수에 AO 입력을 추가하는 방식은 함수 시그니처와 노드 슬롯을 함께 바꿔야 하므로, 기존 Roughness Map 연결 방식을 따른다.
- 외부 의존성: com.unity.shadergraph 17.3.0

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| 셰이더 | `Assets/EyeMaze/Arts/SG/SG_EnvironmentParts.shadergraph` | AO 속성과 노드 추가 |
| 머티리얼 | `M_EnvironmentParts.mat`과 Variant 자식 | 새 속성을 부모 셰이더에서 상속 |
| 프리팹 | 해당 없음 | 해당 없음 |
| 씬 | 해당 없음 | 해당 없음 |
| ScriptableObject | 해당 없음 | 해당 없음 |

- 오브젝트 구성: 해당 없음
- 클래스 간 관계: `Occlusion Map` → Sample Texture 2D(R) → Ambient Occlusion 블록
- 실행 순서 의존성: 해당 없음
- 기존 코드와의 접점: 기존 노드와 연결은 바꾸지 않고, 비어 있던 Ambient Occlusion 블록에만 연결을 추가한다.

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[픽셀] --> B[Occlusion Map R 샘플링 - FR-001]
    B --> D
    D[Ambient Occlusion 출력 - FR-002] --> E[URP가 간접광에 AO를 곱함]
```

## 6. 요구사항

- FR-001: 머티리얼에 Occlusion Map을 지정하면 셰이더는 UV0 위치의 R 채널을 AO 값으로 읽는다.
- FR-002: 셰이더는 FR-001 값을 Ambient Occlusion 출력에 넣는다.
- FR-003: Occlusion Map을 지정하지 않은 머티리얼은 흰색 기본 텍스처로 AO 1이 되어 기존과 같은 결과를 낸다.
- FR-004: 흑백 셰이더는 빛 값(실시간과 라이트맵 합)에 Occlusion Map R을 곱한 뒤 Light Threshold로 흑백을 판정해, AO가 어두운 홈과 틈을 검은 윤곽선으로 그린다. Occlusion Map은 Inspector의 Noir 분류에 보인다.
- FR-005: 두 셰이더 그래프의 Allow Material Override를 켜서, 머티리얼 Inspector의 Render Face에서 Front, Back, Both를 고를 수 있게 한다. 기본값은 기존과 같은 Front다.

### 상태와 데이터

| 이름 | 타입 | 설명 | 초기값 |
|------|------|------|--------|
| `_OcclusionMap` | Texture2D | AO 맵, R 채널 사용 | 흰색 |

### 예외 및 경계 조건

- URP Lit의 AO는 간접광(앰비언트, 라이트맵, 반사)에만 곱해지고, 실시간 직접광은 어두워지지 않는다.
- AO 텍스처를 sRGB로 임포트하면 값이 감마 보정되어 더 어둡게 나온다. AO 텍스처는 sRGB를 끄고 임포트한다.
- 트림시트처럼 UV가 겹치는 머티리얼은 같은 AO가 반복된다.
- 흑백 셰이더에서 AO는 직접광에도 곱해진다. AO 값이 Light Threshold 아래로 떨어질 만큼 어두운 곳만 검게 된다.
- Render Face를 Both로 두면 URP는 뒷면의 노말을 뒤집지 않으므로, 뒷면은 앞면 기준으로 빛을 받는다.

## 7. Inspector 노출값

| 필드 | 타입 | 기본값 | 설명 |
|------|------|--------|------|
| Occlusion Map | Texture2D | 흰색 | AO 맵 (Surface 분류) |

## 8. 인수 조건

- FR-001: AO 맵을 지정하고 Scene을 Lighting 모드에서 보면 홈과 틈의 간접광이 어두워진다.
- FR-002: Ambient Occlusion 블록에 Occlusion Map R 출력이 연결되어 있다.
- FR-003: AO 맵을 지정하지 않은 기존 머티리얼의 화면이 추가 전과 같다.
- FR-004: 흑백 셰이더 머티리얼에 AO 맵을 넣으면 AO가 어두운 홈과 틈이 검은 선으로 바뀌고, 맵을 빼면 사라진다.
- FR-005: 머티리얼 Inspector에서 Render Face를 Both로 바꾸면 면의 뒤쪽에서도 메시가 보이고, Front로 두면 기존과 같다.

## 9. 미결 사항

- 없음

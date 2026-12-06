# 3D 환경 아트 패키지

## 1. 개요

- 목적: 3D 환경을 구성하는 아트(카메라, 후처리, 모델, 라이팅, 머티리얼, 텍스처, 셰이더)를 폴더 구조 그대로 `.unitypackage` 하나로 내보내, 다른 프로젝트에서 Import만으로 같은 화면을 재현한다.
- 대상: 환경 아트를 다른 프로젝트로 옮기는 제작자

## 2. 범위

- 포함:
  - 아트 폴더: `Assets/EyeMaze/Arts/FBX`, `GalaxyBox2`, `NoirOutline`, `SG`, `Arts` 루트의 데칼 텍스처와 `M_Decal`
  - 카메라, 후처리, 라이팅, 반사 프로브, 모델 배치가 담긴 씬 `Assets/Scenes/EyeMaze_AddLevel.unity`와 `EyeMaze_AddLevel` 폴더
  - 렌더 설정: `PC_RPAsset`, `PC_Renderer`(053 외곽선 Renderer Feature 포함), `DefaultVolumeProfile`, `SampleSceneProfile`
  - 스크립트: `EnvironmentWindSettings.cs`(055), `Scripts/Editor/FbxMaterialRemap/` 3개 파일(`FbxMaterialRemapSettings.asset` 사용)
  - 다른 포함 에셋이 참조하는 `Legacy/레트로 픽셀풍 타일 텍스처 시트_invert 1.png`
- 제외:
  - `Arts/Legacy`의 나머지 파일(2D 초상, 이전 모델)
  - `Assets/EyeMaze/Shaders/FastForwardLines.shader` 등 게임플레이 연출
  - 모바일 렌더 설정, `UniversalRenderPipelineGlobalSettings`, ProjectSettings
  - 받는 프로젝트의 Graphics 설정 변경

## 3. 기술 방향

- 사용 기술/API: `AssetDatabase.ExportPackage`, `AssetDatabase.GetDependencies`
- 핵심 방식:
  - 범위의 폴더를 안의 모든 에셋으로 펼쳐 목록을 만들고, `GetDependencies`로 목록 밖 참조가 없는지 확인한 뒤 `ExportPackageOptions.Default`로 내보낸다.
  - 파일 경로와 GUID를 그대로 유지하므로 Import하면 같은 폴더 구조가 생기고 참조가 이어진다.
  - 내보내기 스크립트는 일회성 작업이라 프로젝트에 넣지 않는다.
- 선택하지 않은 방식: UPM 패키지는 asmdef 추가와 폴더 이동이 필요하고 설치 후 파일이 읽기 전용이 되어 쓰지 않는다.
- 외부 의존성: Universal RP 17.3, Shader Graph. 받는 프로젝트에 같은 패키지가 있어야 한다.

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| 패키지 | `Export/EyeMaze_Environment.unitypackage` | 내보낸 결과 |
| 씬 | `EyeMaze_AddLevel` | 카메라, Global Volume, 라이트, 반사 프로브, 모델 배치 |
| 렌더 설정 | `PC_RPAsset`, `PC_Renderer` | 외곽선 패스와 렌더 품질 |
| 클래스 | 해당 없음 | 해당 없음 |
| 프리팹 | 해당 없음 | 해당 없음 |
| ScriptableObject | `FbxMaterialRemapSettings.asset` | FBX 머티리얼 자동 연결 설정 |

- 오브젝트 구성: 해당 없음 (기존 에셋을 그대로 담는다)
- 클래스 간 관계: 해당 없음
- 실행 순서 의존성: 해당 없음
- 기존 코드와의 접점: 없음

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[범위 폴더와 파일 목록 - FR-001] --> B[의존성 검사 - FR-002]
    B --> C{목록 밖 참조?}
    C -- 예 --> D[범위에 추가하고 스펙 갱신]
    D --> A
    C -- 아니오 --> E[unitypackage 내보내기 - FR-003]
    E --> F[받는 프로젝트 Import, 설정 연결 - FR-004]
```

## 6. 요구사항

- FR-001: 패키지는 범위의 에셋을 원래 경로와 GUID로 담는다.
- FR-002: 패키지 안 에셋이 참조하는 `Assets/` 에셋은 모두 패키지에 들어 있다.
- FR-003: 내보낸 결과는 프로젝트 루트의 `Export/EyeMaze_Environment.unitypackage` 하나다.
- FR-004: 받는 프로젝트에서 Import 후 `PC_RPAsset`을 Graphics와 Quality의 Render Pipeline Asset으로 지정하고 `EyeMaze_AddLevel` 씬을 열면 원래와 같은 화면이 나온다.

### 상태와 데이터

| 이름 | 타입 | 설명 | 초기값 |
|------|------|------|--------|
| 해당 없음 | 해당 없음 | 해당 없음 | 해당 없음 |

### 예외 및 경계 조건

- 받는 프로젝트에 같은 경로의 파일이 있으면 Import 창에서 덮어쓸지 고른다. 같은 GUID면 덮어쓴다.
- 스카이박스와 환경광은 씬 Lighting 설정이라 씬을 열어야 적용된다. 다른 씬에서는 Lighting 창에서 직접 지정한다.
- 반사 프로브는 구운 텍스처가 함께 들어가지만, 배치를 바꾸면 다시 굽는다.
- `.unitypackage`는 용량이 커서 저장소에 커밋하지 않는다.

## 7. Inspector 노출값

- 해당 없음

## 8. 인수 조건

- FR-001, FR-003: `Export/EyeMaze_Environment.unitypackage`가 생기고, Import 창에 원래 폴더 구조가 보인다.
- FR-002: 내보내기 전 의존성 검사에서 목록 밖 `Assets/` 참조가 0개다.
- FR-004: 빈 URP 프로젝트에 Import하고 Render Pipeline Asset을 지정한 뒤 씬을 열면 흑백 화면, 외곽선, 후처리가 원래와 같다.

## 9. 미결 사항

- 없음

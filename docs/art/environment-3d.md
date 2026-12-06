# 3D 환경 아트

흑백 3D 환경(`EyeMaze_AddLevel`)의 애셋 위치와 렌더 설정을 다른 씬과 나눠 두는 기준을 적는다.

## 애셋 위치

| 무엇 | 위치 |
|---|---|
| 셰이더 그래프, Sub Graph, HLSL, 유리 셰이더 | `Assets/EyeMaze/Arts/SG/` |
| 외곽선 셰이더와 머티리얼 | `Assets/EyeMaze/Arts/NoirOutline/` |
| 모델, 머티리얼, 텍스처, 반사 프로브 텍스처 | `Assets/EyeMaze/Arts/FBX/` |
| 스카이박스 | `Assets/EyeMaze/Arts/GalaxyBox2/` |
| 씬(카메라, 라이트, 반사 프로브, 볼륨, 배치) | `Assets/Scenes/EyeMaze_AddLevel/EyeMaze_AddLevel.unity` |
| 바람 전역 값 컴포넌트 | `Assets/EyeMaze/Scripts/Runtime/EnvironmentWindSettings.cs` |
| FBX 머티리얼 자동 연결 | `Assets/EyeMaze/Scripts/Editor/FbxMaterialRemap/`, 설정 `Arts/FBX/FbxMaterialRemapSettings.asset` (`Arts/FBX/Level` 안의 FBX만 대상) |

## 렌더 설정은 환경 씬 안에서만 쓴다

공용 설정(`PC_RPAsset`, `PC_Renderer`, `DefaultVolumeProfile`)은 모든 씬에 걸리므로 환경 전용 값을 넣지 않는다. 환경 씬은 아래 두 에셋을 따로 쓴다.

- `Assets/Settings/PC_Renderer_Environment.asset`: 외곽선 풀스크린 패스(`NoirOutline`, Before Rendering Transparents), 데칼, SSAO가 들어 있는 환경 전용 렌더러. `PC_RPAsset`의 렌더러 목록 두 번째(인덱스 1)에 있고, 환경 씬 Main Camera의 Renderer가 이것을 고른다.
- `Assets/Settings/EnvironmentVolumeProfile.asset`: 환경 씬 `Global Volume`의 후처리 프로필.
- 환경 씬의 `Global Volume (RP Default)`(우선순위 -1)는 `SampleSceneProfile`을 바닥 층으로 깐다. 원래 프로젝트에서 RP 에셋 기본 볼륨이던 값을 씬 안으로 옮긴 것이다.

새 환경 씬을 만들면 카메라 Renderer를 `PC_Renderer_Environment`로 고르고, 두 볼륨을 같이 놓고, Lighting 창에서 스카이박스(`Skybox2_9`)를 지정한다.

## 주의

- 외곽선 패스는 노멀이 없는 하늘을 검게 칠한다. 다른 씬의 카메라에 이 렌더러를 고르면 하늘이 검게 된다.
- 셰이더 HLSL의 include는 같은 폴더 기준 상대 경로다. `SG` 폴더 안 파일은 함께 옮긴다.
- 셰이더 파일을 옮기거나 브랜치를 바꾸기 전에 열린 Shader Graph 창을 닫는다. 옛 내용을 들고 있는 창을 저장하면 파일을 덮어쓴다.
- 반사 프로브는 구운 텍스처를 쓰므로 배치를 바꾸면 다시 굽는다.

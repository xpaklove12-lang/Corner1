# FBX 머티리얼 자동 연결

## 1. 개요

- 목적: 3ds Max에서 내보낸 FBX를 임포트하거나 리임포트할 때 Max 머티리얼을 새로 만들지 않고, Unity에서 만든 같은 이름의 자식 머티리얼을 자동으로 연결한다. 같은 이름이 없으면 부모 `M_EnvironmentParts`를 연결한다.
- 대상: 환경 모델을 Max에서 Unity로 가져오는 아트 제작자

## 2. 범위

- 포함:
  - 지정 폴더 안의 FBX가 임포트될 때 Remapped Materials 자동 지정
  - 처음 임포트하는 FBX의 머티리얼 파일 생성 방지
  - 선택한 FBX를 다시 연결하는 메뉴
  - 폴더와 대체 머티리얼을 담는 설정 애셋
- 제외:
  - 머티리얼 새로 만들기, 텍스처 자동 연결
  - 이미 임포트된 FBX의 임포트 설정 변경 (스케일, 애니메이션, Material Location 등)
  - 지정 폴더 밖 FBX

## 3. 기술 방향

- 사용 기술/API: `AssetPostprocessor.OnPreprocessModel`, `AssetPostprocessor.OnPostprocessAllAssets`, `AssetDatabase.LoadAllAssetRepresentationsAtPath`, `AssetImporter.GetExternalObjectMap`, `AssetImporter.AddRemap`, `ScriptableObject`, `MenuItem`
- 핵심 방식:
  - FBX 임포트가 끝나면 FBX에 내장된 머티리얼 이름과 이미 Remap된 항목의 원래 이름을 합쳐 Max 머티리얼 이름 목록을 만든다.
  - 이름마다 검색 폴더에서 같은 이름의 머티리얼을 찾아 `AddRemap`으로 지정하고, 바뀐 것이 있을 때만 한 번 다시 임포트한다. 이름 비교는 대소문자를 무시한다.
  - 지정 결과는 FBX Inspector의 Remapped Materials에 보이므로 제작자가 확인하고 손으로 바꿀 수 있다.
  - Material Location을 `InPrefab`으로 두면 Max 머티리얼은 FBX 안에만 들어가고 `.mat` 파일로 생성되지 않는다. Remap된 항목은 내장 머티리얼도 만들어지지 않는다.
- 선택하지 않은 방식: `Use External Materials (Legacy)` 검색은 같은 이름이 없을 때 Max 머티리얼 파일을 새로 만들어서 쓰지 않는다. `OnAssignMaterialModel`은 Inspector에 연결 결과가 남지 않아 쓰지 않는다. 비공개 API `ModelImporter.sourceMaterials`는 쓰지 않는다.
- 외부 의존성: 스펙 050의 부모 머티리얼 `M_EnvironmentParts`

## 4. 구조

| 구분 | 이름 | 역할 |
|------|------|------|
| 클래스 | `FbxMaterialRemapSettings` | 설정 ScriptableObject |
| 클래스 | `FbxMaterialRemapper` | 이름으로 머티리얼을 찾아 Remap을 지정하는 공용 로직과 메뉴 |
| 클래스 | `FbxMaterialRemapProcessor` | FBX 임포트 전후에 `FbxMaterialRemapper`를 호출 |
| 프리팹 | 해당 없음 | 해당 없음 |
| 씬 | 해당 없음 | 해당 없음 |
| ScriptableObject | `Assets/EyeMaze/Arts/FBX/FbxMaterialRemapSettings.asset` | 대상 폴더, 검색 폴더, 대체 머티리얼 값 |

- 스크립트 위치: `Assets/EyeMaze/Scripts/Editor/FbxMaterialRemap/` (에디터 전용)
- 오브젝트 구성: 해당 없음
- 클래스 간 관계: `FbxMaterialRemapProcessor` → `FbxMaterialRemapper` → `FbxMaterialRemapSettings`. 메뉴도 `FbxMaterialRemapper`를 호출한다.
- 실행 순서 의존성: 설정 애셋이 없으면 아무것도 하지 않는다.
- 기존 코드와의 접점: 없음

## 5. 동작 플로우차트

```mermaid
flowchart TD
    A[FBX 임포트 시작] --> B{설정 애셋이 있고 대상 폴더 안의 FBX?}
    B -- 아니오 --> Z[아무것도 안 함]
    B -- 예 --> C{처음 임포트?}
    C -- 예 --> D[머티리얼을 FBX 안에만 두도록 설정 - FR-003]
    C -- 아니오 --> E[임포트 완료]
    D --> E
    E --> F[Max 머티리얼 이름 목록 만들기]
    F --> G{유효한 Remap이 있고 대체 머티리얼이 아님?}
    G -- 예, 자동 실행 --> H[기존 연결 유지 - FR-004]
    G -- 아니오 또는 메뉴 실행 --> I{같은 이름 머티리얼 있음?}
    I -- 예 --> J[같은 이름 연결 - FR-001]
    I -- 아니오 --> K[M_EnvironmentParts 연결과 경고 - FR-002]
    H --> L{바뀐 연결 있음?}
    J --> L
    K --> L
    L -- 예 --> M[한 번 다시 임포트 - FR-006]
    L -- 아니오 --> N[끝]
```

## 6. 요구사항

- FR-001: 대상 폴더의 FBX가 임포트될 때 검색 폴더에 Max 머티리얼과 같은 이름의 머티리얼이 있으면, 처리기는 그 머티리얼을 Remap으로 지정한다.
- FR-002: 같은 이름이 없으면 처리기는 대체 머티리얼을 지정하고, FBX 경로와 Max 머티리얼 이름을 Console 경고로 출력한다.
- FR-003: 대상 폴더에 FBX를 처음 임포트할 때 처리기는 Material Creation Mode를 `Import via MaterialDescription`, Material Location을 `InPrefab`으로 설정하여 `.mat` 파일이 생기지 않게 한다.
- FR-004: 자동 실행 시 Remap이 이미 존재하는 머티리얼을 가리키고 그 대상이 대체 머티리얼이 아니면, 처리기는 그 연결을 바꾸지 않는다.
- FR-005: 메뉴 `Assets/EmotionTree/Remap FBX Materials`를 FBX에 실행하면, 처리기는 기존 Remap을 무시하고 FR-001, FR-002 규칙으로 다시 지정한다.
- FR-006: 지정이 바뀐 경우에만 FBX를 한 번 다시 임포트하고, 바뀐 것이 없으면 다시 임포트하지 않는다.

### 상태와 데이터

| 이름 | 타입 | 설명 | 초기값 |
|------|------|------|--------|
| `_targetFolders` | string[] | 자동 처리할 FBX 폴더 | `Assets/EyeMaze/Arts/FBX/Level` |
| `_materialSearchFolders` | string[] | 머티리얼을 찾을 폴더 | `Assets/EyeMaze/Arts/FBX/Level` |
| `_fallbackMaterial` | Material | 같은 이름이 없을 때 쓸 머티리얼 | `M_EnvironmentParts` |

### 예외 및 경계 조건

- Remap 대상 머티리얼이 삭제됨: Remap이 없는 것으로 보고 FR-001, FR-002 규칙으로 다시 지정한다.
- 같은 이름 머티리얼이 여러 개: 경로 순서상 첫 번째를 쓰고 Console 경고로 모든 경로를 출력한다.
- 대체 머티리얼이 비어 있음: 같은 이름을 못 찾은 항목은 Remap을 지정하지 않고 경고만 출력한다.
- FBX의 Material Creation Mode가 None: Max 머티리얼 목록이 없으므로 아무것도 하지 않는다.
- 설정 애셋이 여러 개: 첫 번째만 쓰고 경고를 출력한다.
- 대상 폴더 밖의 `Office.fbx`, `Office 1.fbx`: 처리하지 않는다.

## 7. Inspector 노출값

| 필드 | 타입 | 기본값 | 설명 |
|------|------|--------|------|
| Target Folders | string[] | `Assets/EyeMaze/Arts/FBX/Level` | 하위 폴더 포함 |
| Material Search Folders | string[] | `Assets/EyeMaze/Arts/FBX/Level` | 하위 폴더 포함 |
| Fallback Material | Material | `M_EnvironmentParts` | 같은 이름이 없을 때 |

## 8. 인수 조건

- FR-001: `level_test 1.fbx`를 Reimport하면 `M_Cavinet`, `M_Corridor`, `M_LevelTile_01`이 같은 이름 머티리얼에 연결된다. Max에서 책상 머티리얼 이름을 `M_Desk`로 바꿔 `SM_Desk_Monitor.fbx`를 다시 내보내면 `M_Desk.mat`에 연결된다.
- FR-002: Max 이름이 `T_desk`인 현재 `SM_Desk_Monitor.fbx`를 Reimport하면, 지워진 `M_desk` 대신 `M_EnvironmentParts`가 연결되고 Console에 경고가 뜬다.
- FR-003: 대상 폴더에 새 FBX를 넣으면 폴더에 `.mat` 파일이 새로 생기지 않는다.
- FR-004: Remap을 손으로 다른 머티리얼로 바꾼 뒤 FBX를 Reimport해도 손으로 바꾼 연결이 유지된다.
- FR-005: 그 상태에서 메뉴를 실행하면 규칙대로 다시 연결된다.
- FR-006: 바뀐 것이 없는 FBX를 Reimport하면 Console에 경고나 추가 임포트가 생기지 않는다.

## 9. 미결 사항

- 없음

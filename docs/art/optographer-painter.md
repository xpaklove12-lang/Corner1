# 옵토그래퍼 텍스처 작업

수사실 장비의 페인터 텍스처 세트와 유니티 재질을 연결하는 방법을 정리한다.

## 현재 수사실 장비를 다시 적용할 때

모델의 기준 파일은 바탕 화면의 `Epic_Resources\2thproject_resources\Optographer\Opto.fbx`다. Painter에서는 텍스처만 내보낸다. 같은 폴더의 다른 FBX, Painter에서 다시 내보낸 FBX, 이전 Unity 메시로 원본 파일을 덮어쓰지 않는다.

1. Painter에서 수정 중인 프로젝트와 위 FBX의 UV가 같은지 확인한다. 저장하지 않은 페인팅은 유지한다. 이전 출력이 필요하면 먼저 `Texture` 폴더를 백업한다. 특히 Normal은 파일명이 같다.
2. 파일 메뉴에서 텍스처 내보내기(Ctrl+Shift+E)를 연다. 두 세트를 선택하고 **Unity Universal Render Pipeline (Metallic Standard)**, PNG 16비트, 2048×2048, FBX 옆의 `Texture` 폴더를 지정한다. 완료 표시와 아래 7장의 수정 시각을 확인한다. 내보낸 뒤 원본 프로젝트를 닫을 필요는 없다.
3. Unity에서 `Assets/Scenes/CoreLoop/Investigation.unity`를 연다. 플레이를 종료하고 작업자가 수정 중인 내용이 있는지 먼저 확인한다. 프로젝트 루트의 PowerShell에서 아래 두 명령 중 하나를 실행한다.

```powershell
# 텍스처만 다시 칠했을 때
./Tools/Optographer/Refresh.ps1

# FBX, UV 또는 팬 분리가 달라졌을 때
./Tools/Optographer/Refresh.ps1 -UpdateModel
```

`-Folder`로 원본 폴더, `-UnityCli`로 script eval을 지원하는 Unity CLI, `-Blender`로 Blender 5.2 실행 파일을 지정할 수 있다. 이 컴퓨터의 기본 CLI는 1.3.0이다. 이번에 연결을 확인한 1.4.0 실행 파일이 남아 있으면 다음 명령을 쓴다. 텍스처만 바꾸려면 마지막 옵션을 뺀다.

```powershell
./Tools/Optographer/Refresh.ps1 -UnityCli "$PWD/Temp/CaseDesktopCLI/unity.exe" -UpdateModel
```

### 텍스처 연결

접두어는 본체가 `Opto_M_OptoBody_`, 기판과 두 팬이 `Opto_MI_ComputerCards_A01_`이다. 도구는 아래 파일만 복사한다. Unity의 가져오기 최대 크기는 1024이며 원본 PNG 해상도는 유지한다.

| 파일 끝 | 적용 대상 | 읽는 방식 |
|---|---|---|
| AlbedoTransparency.png | 두 세트 | sRGB, Base Map |
| Normal.png | 두 세트 | Normal map, OpenGL, 녹색 반전 끔 |
| MetallicSmoothness.png | 두 세트 | 선형, R 금속도, A 평활도, 입력 알파 유지 |
| Emission.png | 본체 | sRGB, 상태등 발광 |

장비 재질은 `Assets/Arts/Investigation/Opto`의 `Investigation/Optographer URP`를 쓴다. 수사실의 `RoomLighting.hlsl`과 URP PBR 조명을 공유한다. 이 씬의 기본 Lit는 전역 안개가 가까운 물체까지 가려 장비가 회색으로 보인다. 방의 안개와 조명을 바꾸지 않는다. 이번 출력에 별도 AO가 없어 차폐값은 1이다. 이전 AORM과 DirectX 노멀 설정을 섞지 않는다.

### 모델 처리와 확인

- `PrepareModel.py`는 Blender 백그라운드에서 원본을 읽고 임시 변환본만 만든다. `Observation Lens`에서 본체, 광학부, 검은 눈금 120개, 다이얼을 분리한다. 독립된 버튼 면이 없으면 기존 씬의 `Key0`를 유지한다. 기판 `Object020`은 게임용 약 30만 삼각형으로 줄인다. UV0과 분리된 노멀 경계를 기준으로 처리한다.
- 두 팬의 FBX 피벗이 같아도 `Wing_1`, `Wing_2`의 허브 원에서 중심을 각각 계산한다. `ApplyModel.cs`는 기존 메시 GUID, 씬의 카메라, 렌즈 정렬과 수동 배치를 유지한다. 팬은 `Readout` 아래에 한 번만 생성한다. 원본의 축, 허브 위치나 크기가 바뀌면 적용 전 기준 좌표와 씬의 피벗을 다시 대조한다.
- `Builds/OptoSwap/Prepared`에 FBX와 변환 도구의 해시별 결과를 보관한다. 변경이 없으면 Blender를 건너뛴다. `Builds/OptoSwap/Backup-*`에는 적용 직전의 씬과 장비 폴더가 있다. 실패하면 변경된 파일만 비교해 복원하고 사용자의 다른 수정은 유지한다.
- 플레이 모드에서 수사실 전경 → 메신저 파일 수신 → 조리개 열림 → 첫 퍼즐 → 사진 수신을 확인한다. 두 팬은 기판에 고정된 중심을 유지하며 돌아가고 컴퓨터 복귀 후 감속한다. Inspector의 Optographer Station → Fans에서 각 RPM과 가감속 시간을 조절한다. 음수는 역회전이다. 오른쪽 눈금, 노멀 방향, 발광, 콘솔 오류, 씬의 불필요한 차이도 확인한다.

## 이전 장비의 부품과 재질

| 페인터 텍스처 세트 | FBX 메시 | 유니티 오브젝트 |
|---|---|---|
| OP01_Housing | Body | OP-7 chassis |
| OP02_Optics | Lens | Observation Lens |
| OP03_Controls | Front_Panel, Dial, Button | Readout, FocusDial, Key0 |

세트마다 0~1 영역을 따로 쓴다. 조작부 세 부품은 하나의 텍스처에 함께 배치되어 있다. 각 세트의 작업 레이어는 독립적이다. 폴리곤 채우기의 메시 단위 선택으로 버튼과 다이얼을 나눠 칠할 수 있다. ID 맵을 구울 때 색상 소스로 정점 색을 선택하면 FBX에 담긴 색을 마스크에 쓸 수 있다.

## 이전 장비의 유니티 연결

`Assets/Arts/Investigation/OptographerPaint`의 같은 이름을 가진 재질에 맵을 연결한다. UV0은 페인터에 넘긴 UV이고, UV 채널 인덱스 2에는 기존 장비 색과 발광 값이 들어 있다. `Textured prop`을 끄면 기존 장비 색을 다시 표시한다. 장비는 씬에 연결된 피벗을 유지하므로 메시를 교체할 필요가 없다.

| 재질 항목 | 맵 설정 |
|---|---|
| Albedo | Base Color를 sRGB로 읽는다. |
| Normal | OpenGL 노멀을 Normal map으로 읽는다. DirectX 방식으로 출력했다면 Flip Green Channel을 켠다. |
| AO (R) Roughness (G) Metallic (B) | R에 AO, G에 거칠기, B에 금속성을 넣는다. sRGB를 끄고 Roughness amount를 1로 설정한 뒤 Use packed metal을 켠다. |
| Emissive | 발광 마스크나 발광 색을 연결한 부품만 Use emission을 켠다. |

맵을 연결한 후 `Textured prop`을 켠다. 수사실의 기본 게임용 맵은 1024픽셀로 설정한다. 장비용 페인터 원본의 해상도는 별도로 바꿀 수 있다.

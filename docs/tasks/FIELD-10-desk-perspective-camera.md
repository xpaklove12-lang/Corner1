# [개발중] 책상 화면만 원근 카메라로 보기

대상: FIELD-10 · 영역: [필드 인물 표시](../specs/field.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

### 책상 화면은 원근 카메라, 나머지는 원래 카메라 (FIELD-10)

`FacilityCall`의 책상 화면을 사용자가 맞춘 원근 카메라(3D 레벨, 외곽선, 후처리)로 보여 준다. 사용자가 "미로랑 독백할때는 일반카메라로맞추고"라고 했다(12-06).

- 책상 화면이 보이는 동안(필드, 책상 앞 대화)은 씬에 지정한 책상 화면 카메라의 위치, 시야각, 렌더러, 후처리로 그린다.
- 거짓말 순간에 손님 눈 속으로 빨려 들어갈 때도 원근 카메라로 눈을 향해 돌며 시야를 좁혀 다가가고, 화면이 다 어두워져 미로로 넘어갈 때 원래 카메라로 돌아간다. 사용자가 "미로로 빨려들어갈때도 화면이 좀 이상하거든 갑자기 튀는데"라고 했다(12-06).
- 시작 독백, 눈 화면, 미로, 줌 연출에서는 원래 카메라(원근 없는 카메라, 기본 렌더러, 후처리 없음)로 돌아간다. 독백 검은 화면 밖으로 3D 화면이 삐져나오지 않는다.
- 세 씬(`FacilityCall`, `FacilityEnd`, `FacilityEyeMaze`)이 같은 3D 방, 책상 화면 카메라, 그림 깊이, 스카이박스와 환경광을 쓴다. 상담을 마치고 다음 씬으로 넘어가도 배경이 옛 2D 그림으로 바뀌지 않는다. 사용자가 "상담을 다마치고 나왔을때 또 왜 배경이 옛날 2d배경으로 바뀌지 ? 일관되게 다 바꿔놔야지"라고 했다(12-06).
- 원근 카메라에서도 마우스로 손님과 물건을 가리키고 고를 수 있다.
- 에디트 모드에서도 Game 뷰와 Scene 뷰가 Play의 책상 화면과 같은 카메라, 외곽선, 후처리로 보인다. 사용자가 "에디터상태에서랑 플레이상태에서 아트가 보여지는게 다른거지? 똑같아야되는데"라고 했다(12-06). 문과 나디아의 등장 연출처럼 Play에서만 일어나는 것은 에디트 모드에서 저장된 상태로 보인다.
- 원근 카메라에서는 마우스로 둘러볼 때 책상, 손님, 벽 그림이 움직이지 않고 카메라가 마우스 쪽으로 조금 옮겨 간다. 사용자가 "오브젝트를 가만히 있게하고 카메라를 움직이게해줄래"라고 했다(12-06).

## 확인 방법

- `FacilityCall` Play: 독백 중에는 검은 화면만 보이고, 독백이 끝나면 사용자가 맞춘 구도로 책상 화면이 보인다.
- 책상 화면에서 마우스로 손님과 모니터를 가리키면 안내가 뜨고 고를 수 있다.
- 미로로 들어가면 눈과 미로가 원래 크기로 보인다.
- `FacilityEnd`, `FacilityEyeMaze`는 지금과 같다. 콘솔 오류가 없다.

## 범위 밖

- 원근 카메라에서의 줌 연출, 대화 중 카메라 따라가기 크기 변화(원근 카메라에서는 위치만 템플릿을 따른다)
- 다른 두 씬의 책상 화면 3D 배치

## 어떻게 만드나

- `DeskView`에 책상 화면 카메라 템플릿(`_viewCamera`, Camera 컴포넌트는 꺼 둔다)과 렌더러 번호(`_viewRendererIndex`)를 둔다. 비우면 쓰지 않는다.
- `GameFlow.LateUpdate`에서 책상 화면이 보이는지(필드 또는 책상 앞 대화, 독백 아님) 판단해 `FlowCamera.SetDeskView`를 부른다. 켜질 때 메인 카메라의 원래 설정(투영, 크기, 시야각, 클리핑, 배경, Z, 후처리, 안티에일리어싱)을 기억하고, 템플릿의 위치, 회전, 설정을 매 프레임 적용한다. 꺼질 때 기억한 설정으로 되돌리고 렌더러는 기본(-1)으로 돌린다.
- 빨려 들어가는 동안(`State.Dive`)에도 원근 카메라를 유지하고, `FlowCamera.DiveDeskView`가 눈 쪽으로 회전하며 원래 카메라의 크기 비율(`DiveSize / _fieldCamSize`)만큼 시야각을 좁힌다.
- 원근 카메라를 지정하면 `DeskView`의 패럴랙스 레이어는 놓인 자리에 두고, 같은 시선 값에 `_viewCameraShift`를 곱한 거리(`ViewCameraOffset`)만큼 카메라를 템플릿 기준으로 옮긴다. 검은 화면이 걷히기 시작하면(`OpeningMonologue.IsFinishing`) 원근 카메라로 바꾼다.
- `DeskView.Pick`의 마우스 판정을 카메라 광선과 각 대상 그림 면의 교점으로 바꾼다. 원근 없는 카메라에서는 지금과 같은 결과다.
- 3D 방(레벨, 책, 우주선, 천, 라이트, 반사 프로브, 두 Global Volume)은 `DeskView.prefab`의 `책상 방 3D (Desk Room 3D)`, 책상 화면 카메라는 `DeskView.prefab`의 `책상 화면 카메라 (Desk View Camera)`(`NoirOutlineScene` 포함)에 둔다. 손님 그림 깊이와 크기, 시안 끄기, 등장 값, 거짓말 순간 어둠 색은 `DeskView.prefab`에, 책상, 모니터, 키보드, 마우스 깊이와 크기는 `ConsultMonitor.prefab`에 올렸다. 손님 지정, 대상, 메인 카메라 연결, 문 연결은 씬에 둔다. 세 씬의 Lighting 설정(스카이박스 `Skybox2_9`, 환경광)을 같게 했다.
- 처음에는 `FacilityCall`의 사용자 카메라(루트 `Main Camera`)를 `책상 화면 카메라 (Desk View Camera)`로 바꿔 Camera와 AudioListener를 끄고 태그를 지운 뒤 `DeskView`에 연결한다.
- `MainCamera.prefab`과 `FacilityEnd`, `FacilityEyeMaze`는 원래 카메라 설정으로 되돌린다.
- 에디트 모드 Game 뷰: 에디터 스크립트 `DeskViewPreview`가 필드 상태의 `GameFlow` 카메라에 `FlowCamera.SetDeskView`를 적용한다. 씬 저장 직전, Play 시작 직전, 스크립트 다시 불러오기 직전에는 원래 설정으로 되돌려 미리보기 값이 씬에 저장되지 않게 한다. 메뉴 `EyeMaze/책상 화면 카메라 미리보기`로 끌 수 있다.
- `NoirOutline.shader`는 아무것도 그려지지 않은 하늘(깊이가 먼 끝)을 선 색으로 채운다. 전에는 `_MaxDistance`(100)보다 먼 픽셀을 건너뛰어, 먼 끝이 100인 게임 카메라에서만 하늘이 검게 칠해지고 먼 끝이 20000인 Scene 뷰에서는 하늘이 보였다.
- Scene 뷰: `NoirOutlineFeature`(`FullScreenPassRendererFeature`를 이어받음)를 기본 렌더러 `PC_Renderer`에 넣는다. Scene 뷰 카메라이고 씬에 `NoirOutlineScene` 표시가 켜져 있을 때만 그린다. `FacilityCall`과 `EyeMaze_AddLevel`에 표시를 둔다. 게임 카메라는 지금처럼 `PC_Renderer_Environment`의 외곽선을 쓴다.

## 할 일

- [x] `MainCamera.prefab`, 두 씬 원래대로 되돌리기, `FacilityCall` 메인 카메라 Z 되돌리기
- [x] `DeskView` 템플릿 필드와 광선 판정
- [x] `FlowCamera.SetDeskView`, `GameFlow.LateUpdate`
- [x] `FacilityCall` 사용자 카메라를 템플릿으로 연결
- [x] Play 확인: 독백 중 원래 카메라, 독백 뒤 책상 화면 원근 카메라, 콘솔 오류 없음
- [x] 에디트 모드 Game 뷰 미리보기와 자동 되돌리기 (저장 직전 되돌림 확인)
- [x] Scene 뷰 외곽선 (`NoirOutlineFeature`, `NoirOutlineScene`), 하늘은 클리핑 거리와 상관없이 선 색으로 채우도록 `NoirOutline.shader` 수정
- [ ] 미로 진입 뒤 원래 카메라로 돌아오는지, 마우스로 고르기 확인 (사용자)

## 결과

완료할 때 쓴다.

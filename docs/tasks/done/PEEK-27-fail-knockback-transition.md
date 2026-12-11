# [완료] 실패 씬으로 튕겨 나가듯 넘어가기

대상: PEEK-27 · 영역: [눈 들여다보기 실험](../specs/eye-peek.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

사용자 요청: "지금 배드엔딩으로 가는 선택지를 누르고 FacilityFail로 이어질때 끊기는데 페이드인아웃을 안하고 자연스럽게 상담도중에 팅겨져나가듯이 전환되는 방법 없을까"

지금은 실패 엔딩 줄을 다 넘기면 화면이 검게 어두워지고, 씬을 불러오는 동안 잠깐 멈춘 뒤, FacilityFail이 어둠에서 다시 밝아진다. 검은 화면이 두 번 끼고 멈춤이 있어 끊겨 보인다.

### 상담 중에 튕겨 나감 (PEEK-27)

EyeMazeTest(FacilityCall 다음의 눈 미로 씬)에서 나디아와 대화하다 실패 엔딩 줄을 다 넘기면, 검은 화면 없이 나디아에게 밀려나듯 FacilityFail로 이어진다.

- 마지막 엔딩 줄을 넘기면 대화 칸이 바로 닫히고, 나디아 그림이 움찔하며 흔들리고, 화면이 뒤로 확 밀려나듯 빠르게 멀어진다.
- 밀려나는 동안 FacilityFail을 미리 불러 두어, 넘어가는 순간 멈추지 않는다.
- FacilityFail은 어둠에서 밝아지지 않고, 첫 화면이 짧게 흔들리며 원래 구도로 자리 잡는다. 나디아는 지금과 같은 자세로 서 있다.
- 넘어가는 순간은 짧은 흰 번쩍임이 덮는다. 밀려나는 끝 무렵 화면이 하얗게 차오르고, 다 덮은 순간 씬이 바뀌고, FacilityFail 첫 화면에서 하얀색이 빠르게 걷힌다. 사용자: "씬 변경때 뚝 끊기는게 너무 잘 보이는데" (처음에는 덮는 효과 없이 바로 바꿨다. 마지막 화면을 캡처해 들고 넘어가는 방법과 순간을 덮는 방법 중 덮는 방법을 골랐다.)
- 번쩍임의 색과 시간도 Inspector에서 조절한다.
- 밀려난 끝의 나디아 크기와 얼굴 높이는 FacilityFail 첫 화면의 나디아와 맞춘다. 사용자: "딱 FacilityFail화면의 상대방 이미지 크기 정도로만 멀어지고 전환되면 좀 괜찮지 않을까" (처음에는 1.6배까지 멀어져 FacilityFail 첫 화면보다 작았다.)
- 흔들림 세기, 밀려나는 양과 시간, 첫 화면의 흔들림 시간은 제작자가 Inspector에서 조절한다.

## 확인 방법

- EyeMazeTest에서 실패 선택지를 고르고 엔딩 줄을 다 넘기면, 검은 화면 없이 나디아가 흔들리며 화면이 밀려나고 곧바로 FacilityFail의 책상 화면이 흔들리며 자리 잡는다.
- 넘어가는 순간 화면이 멈추거나 검은 화면이 끼지 않는다.
- FacilityFail에서 그 뒤의 대화, 퇴장, 독백, 모니터 기록, 게임오버 창, 다시 하기는 지금과 같다.
- 진실 엔딩으로 FacilityEnd에 가는 전환과 다시 하기의 전환은 지금처럼 어두워진다.

## 범위 밖

- 실패 엔딩 대사와 FacilityFail의 대사, 손님 자세는 바꾸지 않는다.

## 어떻게 만드나

- 씬 전환(`SceneTransition`): 씬을 미리 불러 두는 `Preload`(활성화는 멈춰 둠)와, 어둠 없이 바로 바꾸는 `ActivatePreload`를 더한다. 바꿀 때 "밀려나며 넘어옴" 표시를 켜고, 불러온 씬의 `ConsumeArrival`이 그 표시를 `ArrivedKnockedBack`으로 옮긴 뒤 지운다. 어둠에서 밝아지는 표시는 켜지 않는다.
- 떠나는 쪽: 새 직렬화 클래스 `TalkKnockback`을 `ClientTalk`가 갖는다. 실패 엔딩 줄 뒤 `ClientTalk.ProceedAfterFail`이 어둡게 하는 대신 실패 씬을 미리 불러 두고 `TalkKnockback.Begin`을 부른다. 매 프레임 눈 화면 카메라(직교)의 크기를 키워 멀어지게 하고 카메라 자리를 흔든다. 흔들림은 처음이 가장 세고 점점 줄어든다. 시간이 다 되고 미리 불러 두기가 끝나면 씬을 바꾼다. 카메라를 흔들어 나디아 그림과 눈이 함께 움찔한다. 끝 무렵 공통 UI의 화면 전환 그림을 번쩍임 색으로 차오르게 칠해, 씬이 바뀌는 프레임에는 다 덮여 있게 한다. 눈 들여다보기 씬 흐름(`PeekSceneFlow`)도 같은 그림을 Update에서 칠하므로 `ClientTalk.LateUpdate`에서 칠한다.
- 도착하는 쪽: 새 직렬화 클래스 `ArrivalKnockback`을 `GameFlow`가 갖는다. `GameFlow.Start`에서 밀려나며 넘어왔으면 시작하고, `GameFlow.LateUpdate`가 책상 화면 카메라를 템플릿에 맞춘 뒤 시야각을 조금 좁혔다가 원래대로 풀고 카메라를 살짝 돌려 흔든다. 책상 화면 카메라는 매 프레임 템플릿 값으로 다시 맞춰지므로 따로 되돌리지 않는다. 첫 화면의 번쩍임은 `ArrivalKnockback.Cover`가 처음에 다 덮었다가 걷히는 색을 주고, `GameFlowUI`가 화면 전환 그림의 어둠 위에 섞어 칠한다.
- 씬: EyeMazeTest의 `ClientTalk`에 눈 화면 카메라(Main Camera)를 연결한다. 나머지 값은 코드의 기본값을 쓴다.
- 크기 맞춤 계산: EyeMazeTest의 나디아 그림(`FemaleWorkSuit_NadiaWaist_2048`)은 FacilityFail 손님 그림(`FemaleWorkSuit_Cutout_2048_BW_WhiteOutline`)과 같은 그림을 위쪽을 맞춰 1.33배로 키운 것이다(두 그림의 줄별 선 분포를 비교해 찾았다). 그림 배율(0.7693, 210 PPU 대 0.7156, 100 PPU), 직교 카메라 크기 4, 책상 화면 카메라(시야각 50.5, 손님까지 거리 약 20.2)로 계산하면 FacilityFail 기본 구도와 같은 크기는 1.62배이고, 첫 화면 반동(0.88배로 당겨진 채 시작)과 맞추면 1.43배다. 같은 계산으로 눈 높이가 화면 높이의 약 4% 낮아 끝에서 카메라를 0.43 내린다. 눈 높이는 그림을 보고 어림한 값이다.
- 버린 방법: 도착 반동을 별도 컴포넌트로 두는 것. 게임 흐름 프리팹의 카메라 연결은 씬마다 다르고, 실행 순서도 게임 흐름의 카메라 맞춤 뒤여야 해 게임 흐름 안에 두었다.

## 할 일

- [x] 씬 전환에 미리 불러 두기와 밀려나며 넘어옴 표시
- [x] `TalkKnockback`과 `ClientTalk` 연결
- [x] `ArrivalKnockback`과 `GameFlow` 연결
- [x] EyeMazeTest의 `ClientTalk`에 카메라 연결
- [x] Play에서 확인 방법대로 확인
- [x] 영역 스펙 반영

## 결과

- PEEK-27: `SceneTransition.Preload`, `SceneTransition.ActivatePreload`, `SceneTransition.ArrivedKnockedBack`, 새 `TalkKnockback`(밀려남, 흔들림, 번쩍임)과 `ClientTalk.ProceedAfterFail`, `ClientTalk.LateUpdate`, 새 `ArrivalKnockback`(첫 화면 반동과 번쩍임 걷힘)과 `GameFlow.Start`, `GameFlow.LateUpdate`, `GameFlowUI`의 화면 전환 그림 칠하기. EyeMazeTest의 `ClientTalk`에 카메라와 밀려남 값을 넣었다.
- 확인한 것: 사용자가 Play에서 EyeMazeTest의 실패 엔딩 뒤 FacilityFail로 넘어가는 것을 확인했다("확인했어"). Unity 로그에 컴파일 오류가 없었다.
- 확인하지 못한 것: 밀려난 끝의 얼굴 높이(카메라를 0.43 내림)는 그림의 눈 위치를 어림해 계산한 값이라 정확히 재지 않았다. 다시 하기로 EyeMazeTest에 돌아왔을 때의 전환은 이 작업에서 바꾸지 않았다.

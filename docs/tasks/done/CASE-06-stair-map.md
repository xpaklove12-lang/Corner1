# [완료] 계단 위치 대조와 수동 판독

대상: CASE-06, CASE-07, CASE-66, LOC-03 · 영역: [수사](../../specs/investigation.md), [현지화](../../specs/localization.md)

## 무엇을 만드나

네 렌즈의 열두 판을 직접 푼다. F-04는 한 도면의 여러 계단을 기억 사진과 대조하고 문제의 계단을 골라 수색한다.

## 확인 방법

퍼즐 조건과 에디터 단축키, 계단별 단서와 수색 판정, 세 언어의 안내 및 컴파일을 확인한다. 마지막 날은 플레이하지 않는다.

## 어떻게 만드나

자동 정렬을 없애고 기존 수동 조작을 유지한다. 지도에서 도면 전환을 없애고 각 계단을 독립된 파견 위치로 둔다.

## 할 일

- [x] 12판 수동 판독
- [x] 계단 배치, 파견, 문구 반영과 확인

## 결과

- CASE-66 · EvidencePuzzle과 IrisDial의 자동 정렬을 없앴다. 12판의 초기 배치와 수동 해답을 데이터로 대조했다. 에디터 전용 F1은 유지했다.
- CASE-06, CASE-07 · FoundationIdentity04, FacilityOverlay, FacilityAtlas, MapCandidates, PhotoInvestigation, IdentityCase에서 계단을 고정하고 도면 전환을 없앴다. 세 사진의 표시 대상은 각각 4곳, 2곳, 2곳이며 모두 겹치는 B2가 발견 위치와 일치한다. FoundCutscene과 RecoveryFeed에서 계단별 배관과 자물쇠를 구분한다. 기존 사진에서 단서가 보여 원본은 유지했다.
- LOC-03 · 세 언어의 번역 키와 퍼즐 안내 연결을 확인했다. 변경 형식과 에디터·플레이어 대상 C# 컴파일을 통과했다. 기존 Flags._built 미사용 경고가 있다. Unity 플레이와 셰이더의 실제 출력은 확인하지 않았다.

# [완료] 게임 시작 업적

대상: STEAM-02 · 영역: [Steam 업적](../../specs/steam.md)

## 무엇을 만드나

### 타이틀에서 게임 시작 (STEAM-02)

본편 타이틀에서 “게임 시작”을 누르면 업적을 요청한다. 타이틀에 진입하거나 옵션을 열 때는 요청하지 않는다.

## 확인 방법

- 타이틀에서 옵션을 열고 닫을 때 변화가 없고 시작 버튼으로 인트로에 진입할 때만 업적이 지급되는지 확인한다.
- Steam에 연결되지 않아도 인트로로 이동하고 이미 달성했다면 다시 지급하지 않는지 확인한다.

## 어떻게 만드나

OPEN-11의 TitleScreen.StartGame에서 중복 입력을 거른 뒤 본편 앱 5894260의 CSV에 있는 gamestart를 직접 요청한다. 플래그 복원에는 반응하지 않는다.

## 할 일

- [x] 타이틀 시작 버튼과 업적 연결
- [x] 호출 경로와 컴파일 확인 후 스펙 반영

## 결과

- STEAM-02는 TitleScreen.StartGame에서 SteamAchievementManager.Unlock을 호출한다. Title 씬의 시작 버튼과 Intro 연결, CSV의 API 이름 및 단일 호출 위치를 확인했다.
- Unity Roslyn으로 에디터 참조를 사용해 에디터와 Windows 플레이어 정의에서 C# 컴파일에 성공했다. 기존 Flags._built 경고가 있다.
- Unity Play와 Windows 빌드 실행, 실제 계정의 지급 및 중복 방지, Steam 미연결 동작은 확인하지 못함.

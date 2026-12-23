# [완료] Steam 업적 연동

대상: STEAM-01 · 영역: [Steam 업적](../../specs/steam.md)

## 무엇을 만드나

### 게임에서 업적 달성 (STEAM-01)

Windows 64비트에서 제작자가 지정한 플래그가 켜지거나 게임이 직접 요청하면 Steam 업적을 해제한다. Steam을 쓸 수 없어도 플레이는 계속된다.

## 확인 방법

- Steam 없이 게임을 시작하고 플래그를 변경한다.
- 테스트 계정으로 업적을 달성하고 중복 호출과 재시작 뒤 상태를 확인한다.

## 범위 밖

Steamworks 파트너 사이트의 업적 등록과 배포, 기존 세이브에 대한 소급 지급.

## 어떻게 만드나

SDK 1.65의 Windows x64 재배포 DLL을 직접 호출한다. 설정 자산으로 App ID와 플래그 연결을 받고 사용자가 제공한 앱 번호 5894260을 지정하되 연결 목록은 비워 둔다. 기존 Flags.Changed를 구독하고 직접 호출도 지원한다.

## 할 일

- [x] SDK와 업적 매니저 연결
- [x] 설정 자산 및 테스트 안내
- [x] 컴파일과 정적 확인

## 결과

- STEAM-01 구현은 SteamApi, SteamAchievementManager, SteamAchievementSettings 및 설정 자산에 있다. [테스트 안내](../../tech/steam-achievements.md)를 추가했다.
- SDK 원본과 DLL의 SHA-256 일치 및 내보낸 함수 13개를 확인했다. Unity Roslyn으로 에디터 조건과 Windows 플레이어 조건의 C# 컴파일을 확인했다. 예전 플레이어 빌드 캐시에 삭제된 파일과 누락된 참조가 있어 현재 에디터 소스와 참조에 플레이어 정의를 적용했다. 기존 Flags._built 경고가 있다.
- Unity Play, Windows 실행 파일 빌드, Steam 미실행 시 동작 및 계정 지급은 확인하지 못함. 실제 업적과 조건은 아직 등록하지 않았다.

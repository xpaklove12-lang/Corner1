# Steam 업적 연결과 테스트

STEAM-01과 STEAM-02의 Windows x64 설정 및 수동 확인 절차다. Inside the Eyes의 App ID는 5894260이다.

## 본편 게임 시작 업적 확인

Steamworks에서 `gamestart` 설정을 게시한 뒤 아직 달성하지 않은 계정으로 아래 최초 설정의 2~3단계를 진행한다. 이 업적은 버튼에서 직접 요청하므로 Bindings는 비워 둔다.

1. Title 씬에서 Play를 시작하고 Console의 `[Steam] 연결됨 5894260`을 확인한다. 옵션을 열고 닫아도 업적이 지급되지 않아야 한다.
2. “게임 시작”을 누르고 인트로 진입과 `[Steam] 저장 완료 gamestart` 로그를 확인한다. Steam 계정에도 실제로 기록되므로 주의한다.
3. 다시 시작했을 때 이미 달성한 업적에 대해 추가 저장 로그가 없어야 한다.

## 최초 설정

1. Steamworks에서 해당 앱의 도전 과제를 만들고 클라이언트가 설정할 수 있도록 지정한다. API Name을 기록하고 변경 내용을 게시한다. 아래 `ACH_FIRST_CASE`는 예시다.
2. 앱 사용 권한이 있는 테스트 계정으로 Steam 클라이언트에 로그인한다. Unity와 Steam을 같은 Windows 사용자 및 권한으로 실행한다.
3. Unity 프로젝트 루트에 숫자 `5894260`만 적은 `steam_appid.txt`를 둔다. 현재 PC에는 준비되어 있다. 다른 PC에서는 직접 만들어야 한다. 로컬 실행 파일로 확인할 때는 실행 파일 옆에 두고 그 폴더에서 실행한다. Steam 배포본에서는 이 파일을 제외한다.
4. Unity의 `Assets/Resources/SteamAchievements.asset`에서 App Id를 확인한다. 0으로 두면 연결을 끈다. Bindings에 항목을 추가해 Flag에 `first_case`, Api Name에 실제 등록한 API 이름을 넣는다.

## 코드 수정 없이 확인

1. Unity에서 Play를 시작하고 Console에 `[Steam] 연결됨 5894260`이 찍히는지 본다. 초기화 실패 시 앱 접근 권한과 파일 위치를 확인한다.
2. Game 뷰에서 F1 → 플래그 & 단서 → 플래그 직접 제어에 `first_case`를 입력하고 ON을 누른다. 연결한 업적이 실제 계정에 지급되므로 테스트 계정을 사용한다.
3. `[Steam] 저장 완료`와 업적 이름을 확인하고 Steam 라이브러리에서 달성 상태를 확인한다. 조회 실패 시 API 이름의 대소문자와 게시 여부를 확인한다. 이미 달성했다면 다시 저장하지 않는다.
4. OFF 뒤 ON으로 바꾸고 재실행 후 다시 켜도 중복 지급되지 않아야 한다. 같은 업적을 처음부터 다시 확인하려면 미달성 계정을 사용한다. 테스트용 연결은 확인 후 제거한다.
5. Steam을 종료한 상태에서도 플레이가 가능한지 별도로 확인한다. 배포 전에는 Steam에서 실행한 Windows 빌드에서도 확인한다.

## 게임 로직에서 사용

`EyeMaze` 네임스페이스 안에서 조건이 달성되는 시점에 두 방법 중 하나를 사용한다.

- 설정에 연결한 플래그를 켜려면 `Flags.Set("first_case");`를 호출한다. 기존 대화 선택지 등에서 이미 켜는 플래그는 설정만 연결한다.
- 플래그가 필요 없으면 `SteamAchievementManager.Unlock("ACH_FIRST_CASE");`를 직접 호출한다. 반환값 true는 이미 달성했거나 요청을 접수했다는 뜻이다. 저장 성공은 비동기 콜백으로 확인한다.

플래그 복원이나 디버그 조작도 업적을 지급할 수 있다. 수치만 달라지는 계산 플래그는 변경 알림이 없을 수 있어 조건 달성 시 직접 호출하는 편이 안전하다. Steam 연결에 실패하면 다음 실행까지 요청을 보관하지 않는다.

SDK 1.65의 `redistributable_bin/win64/steam_api64.dll`과 같은 버전의 Flat API를 사용한다. SDK 갱신 시 인터페이스 버전과 콜백 형식을 같이 확인한다. 현재 매니저가 Steam 콜백을 직접 소비하므로 다른 Steam 기능도 같은 곳에서 분배한다.

[Valve 초기화 안내](https://partner.steamgames.com/doc/sdk/api) · [업적 설정과 저장](https://partner.steamgames.com/doc/api/ISteamUserStats)

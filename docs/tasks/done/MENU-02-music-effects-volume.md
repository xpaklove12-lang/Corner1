# [완료] 배경음과 효과음 크기 따로 조절

대상: MENU-02 · 영역: [시작과 끝 화면](../specs/menu.md)

> 작업 문서다. 진행 상태와 승인은 여기서 관리하고, 완료된 기능은 영역 스펙에 옮긴다. 지금 게임이 어떻게 동작하는지는 영역 스펙이 기준이다.

## 무엇을 만드나

12-11 사용자가 "소리도 효과음이랑 배경음악 따로 조절 가능하게" 해 달라고 했다.

### 소리 크기 세 막대 (MENU-02)

설정 창의 소리 크기를 "전체", "배경음", "효과음" 세 막대로 나눈다.

- 전체: 지금 막대 그대로, 모든 소리를 줄이고 키운다.
- 배경음: 미로 음악과 깔리는 소리(방 엔진, 공기, 수면실 기계음, 미로 심장 박동)를 줄이고 키운다.
- 효과음: 순간마다 나는 소리(문, 캡슐, 글자, 대사 장면 소리)와 화면 조작 소리(커서, 넘김)를 줄이고 키운다.
- 셋 다 0~100%이고 저장되어 다음에 켤 때도 그대로다. 실제 크기는 전체 × 배경음(또는 효과음)이다.

## 확인 방법

- 배경음을 0으로 하면 방 엔진 소리는 안 들리고 커서·넘김 소리는 들린다.
- 효과음을 0으로 하면 반대다.
- Play를 껐다 켜도 막대 값이 그대로다.

## 범위 밖

- 대사 음성 칸은 없다(음성이 없다).
- FMOD 프로젝트의 묶음 구성은 바꾸지 않는다. 이미 있는 VCA(BGM, AMB, SFX, UI)를 쓴다.

## 어떻게 만드나

- 소리 설정 애셋에 "배경음 VCA"(vca:/BGM, vca:/AMB)와 "효과음 VCA"(vca:/SFX, vca:/UI) 칸을 두고, `GameSound`가 배경음·효과음 크기를 받아 `SoundPlayer`가 그 VCA 음량을 바꾼다.
- `PlayerOptions`가 세 값을 저장하고 켤 때 적용한다.
- `SettingsWindow` 프리팹에 막대 둘과 이름 글 둘을 더하고(에디터 UI 메뉴), 아래 줄을 내린다. 글은 `UI.csv`의 `label.menu_music`, `label.menu_effects`, 전체 막대 이름은 "전체 소리"로 바꾼다.

## 할 일

- [x] 코드: SoundSettings, GameSound, SoundPlayer, PlayerOptions, SettingsWindow
- [x] 문구와 프리팹
- [x] 컴파일과 Play 확인
- [x] 스펙 반영

## 결과

- 코드: `SoundSettings`(음량 묶음 칸, 기본값 vca:/BGM·vca:/AMB와 vca:/SFX·vca:/UI), `GameSound.SetMusicVolume`/`SetEffectsVolume`, `SoundPlayer.SetVcaVolume`, `PlayerOptions`(두 값 저장과 켤 때 적용), `SettingsWindow`(막대 둘). `SettingsWindow` 프리팹에 막대와 이름 글 둘(에디터 UI 메뉴로 생성), 줄 위치 조정. `UI.csv`에 `label.menu_music`, `label.menu_effects`, 전체 막대 이름을 "전체 소리"로.
- 확인한 것: FMOD 뱅크에 다섯 VCA가 있고 그룹에 연결돼 있다. 저장값을 배경음 0.3, 효과음 0.6으로 두고 Play하자 시작 직후 BGM·AMB VCA 0.3, SFX·UI VCA 0.6이었고 막대도 그 값으로 찼다. 배경음 막대를 0으로, 효과음을 1로 바꾸자 VCA가 그대로 따랐다. 확인 뒤 세 저장값을 1로 되돌렸다.
- 확인하지 못한 것: 실제로 귀로 들어 비교하지 않았다. 미로 음악(BGM) 이벤트가 깔리는 장면은 Play로 듣지 않았다.

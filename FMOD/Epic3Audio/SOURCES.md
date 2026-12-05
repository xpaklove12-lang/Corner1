# 음원 기록

Splice와 Suno에서 받은 원본 음원은 저장소에 올리지 않는다(`Assets/Licensed/` 폴더는 제외돼 있다). 이 표가 같은 음원을 다시 구하는 유일한 단서이므로, 음원을 받을 때마다 한 줄씩 적는다.

무료 사이트에서 받은 음원도 여기에 적는다. 출처 표기가 필요한 라이선스(CC-BY)는 라이선스 칸에 적어 두고, 같은 때에 `CREDITS.md`에도 표기 문구와 함께 적는다.

`Assets/Licensed/`로 옮기기 전의 음원은 파일 이름 칸에 받은 원본 이름을 적고, 옮길 때 새 경로로 고친다.

CoreLoop 소리의 원본은 사용자 PC의 `Downloads\에픽프로젝트 사운드\버티컬슬라이스\CoreLoop\`에 있고, 편집본(`Assets/Licensed/CoreLoop/`)은 `PersonalWork/records/sound/coreloop/final/make_final.py`로 다시 만든다. 라이선스는 2026-12-03에 모두 확인했다. 인트로 소리는 쓰지 않기로 해(2026-12-04) 줄을 뺐다.

| 파일 이름 | 출처(Splice, Suno, Freesound, 직접 제작) | 샘플 이름과 팩, 원본 주소 | 라이선스 | 받은 사람 | 쓰인 이벤트 |
| --- | --- | --- | --- | --- | --- |
| `Assets/SFX/test_beep.wav` | 직접 제작 | 880Hz 사인파 0.3초 | 제한 없음 | 기록 담당 | `event:/Test/Beep` |
| `ComputerRoomBeeps_SFXB.3634.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | `event:/AMB/CryoBed` |
| `347576__djt4nn3r__thrusters_loop.wav` | Freesound | djt4nn3r, thrusters_loop, https://freesound.org/s/347576/ | CC0 | 사용자 | `event:/AMB/RoomEngine`, `event:/SFX/Dive` |
| `776264__soundandmelodies__sfx-acair-conditioner-hum.m4a` | Freesound | soundandmelodies, SFX AC/Air Conditioner Hum, https://freesound.org/s/776264/ | CC0 | 사용자 | `event:/AMB/RoomAir`, `event:/SFX/Dive` |
| `798674__richerlandtv__human-heartbeat.flac` | Freesound | RICHERlandTV, Human Heartbeat, https://freesound.org/s/798674/ | CC0 | 사용자 | `event:/AMB/MazeHeartbeat`, `event:/AMB/MazeHeartbeatClear`, `event:/SFX/Dive` |
| `suno_3108301d_CoreLoop maze theme - facility manager.wav` | Suno | https://suno.com/song/3108301d-7cce-4b0d-9874-d08e355c725f | Suno 유료 구독 중 생성 | Claude(사용자 지시) | `event:/BGM/Maze` |
| `MECHHydr_Pneumatic cylinder small 1 (ID 1491)_BigSoundBank.com.wav` | BigSoundBank | Pneumatic cylinder small 1, ID 1491 | CC0 | 사용자 | `event:/SFX/CapsuleOpen`의 앞 철컥(인트로 잠김 편집본)이었으나 2026-12-04 울림 때문에 뺌, 지금은 게임에서 안 냄 |
| `95738__makemebad__open-freezer.wav` | Freesound | makemebad, open freezer, https://freesound.org/s/95738/ | CC0 | 사용자 | `event:/SFX/CapsuleOpen` |
| `131934__mcpable__slips-air-release-v1.wav` | Freesound | mcpable, slips air release v1, https://freesound.org/s/131934/ | CC0 | 사용자 | `event:/SFX/CapsuleOpen` |
| `suno_cde335f6_capsule_vapor_r7_valve.wav` | Suno | https://suno.com/song/cde335f6 | Suno 유료 구독 중 생성 | 사용자 | `event:/SFX/WakeInhale`(2026-12-04부터 게임에서 안 냄) |
| `ESM_Battle_Game_Foley_Cloth_Player_Movement_2_Accent_Whip_Action_Rustle_Deep_One_Shot.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | `event:/SFX/ChairSit` |
| `151892__carroll27__sitting-down-in-chair.aiff` | Freesound | carroll27, Sitting down in chair, https://freesound.org/s/151892/ | CC0 | 사용자 | `event:/SFX/ChairSit` |
| `204605__pikachu09__finger-tap.wav` | Freesound | pikachu09, Finger Tap, https://freesound.org/s/204605/ | CC0 | 사용자 | `event:/SFX/FingerTap` |
| `suno_13f2fb14_CL3 sigh B.wav` | Suno | https://suno.com/song/13f2fb14-7eaf-428a-ad30-7e65eb80deb7 | Suno 유료 구독 중 생성 | Claude(사용자 지시) | `event:/SFX/Sigh` |
| `391723__jpolito__jp_lockedknob09.flac` | Freesound | JPolito, JP_LockedKnob09, https://freesound.org/s/391723/ | CC0 | 사용자 | `event:/SFX/GateTouch` |
| `suno_d939a871_CL3 red gate A.wav` | Suno | https://suno.com/song/d939a871-60ac-4ef9-93f3-cd4efbb3854b | Suno 유료 구독 중 생성 | Claude(사용자 지시) | `event:/SFX/RedGateTouch` |
| `859912__digpro120__shifting-sand.m4a` | Freesound | digpro120, shifting sand, https://freesound.org/s/859912/ | CC0 | 사용자 | `event:/SFX/GateDust` |
| `22438__lunardrive__drip.wav` | Freesound | Lunardrive, Drip.wav, https://freesound.org/s/22438/ | CC0 | 사용자 | `event:/SFX/FragmentPick` |
| `325585__cbenci__sliding-noise-v2.wav` | Freesound | cbenci, sliding noise v2, https://freesound.org/s/325585/ | CC0 | 사용자 | `event:/SFX/RingTurn` (2026-12-05 유리잔 소리에서 바꿈) |
| `125404__jasonlon__metallic-clang.aiff` | Freesound | jasonLON, Metallic Clang.aif, https://freesound.org/s/125404/ | CC0 | 사용자 | `event:/SFX/OrbWrong` |
| `suno_8b7c24ca_CL3b orb bounce D.wav` | Suno | https://suno.com/song/8b7c24ca-d381-48a2-a6fa-562704ac999c | Suno 유료 구독 중 생성 | Claude(사용자 지시) | `event:/SFX/OrbBounce` |
| `368775__tkimura9__wglass2.wav` | Freesound | tkimura9, wglass2, https://freesound.org/s/368775/ | CC0 | 사용자 | `event:/SFX/OrbRiseShort`, `event:/SFX/OrbRiseLong` |
| `842180__aardsreal__glass-clink-free.wav` | Freesound | aardsreal, glass clink free, https://freesound.org/s/842180/ | CC0 | 사용자 | 없음(2026-12-05 23차에 `event:/SFX/OrbMerge`에서 뺌) |
| `637129__the_isot_is_back__glass.wav` | Freesound | the_isot_is_back, glass, https://freesound.org/s/637129/ | CC0 | 사용자 | 없음(2026-12-05 23차에 `event:/SFX/OrbMerge`에서 뺌) |
| `718293__pazdalma__1-gong-tibetan-bowl.m4a` | Freesound | pazdalma, 1 gong Tibetan bowl, https://freesound.org/s/718293/ | CC0 | 사용자 | `event:/SFX/OrbMerge` (2026-12-05 23차, 16차 편집본에서 바꿈) |
| `346702__deleted_user_2104797__fist-shoulder_02.wav` | Freesound | deleted_user_2104797, fist-shoulder_02, https://freesound.org/s/346702/ | CC0 | 사용자 | `event:/SFX/EyeTwitch` (2026-12-05 22차) |
| `542643__warrick_lendon__pillow-fluff-up.wav` | Freesound | Warrick_Lendon, pillow fluff up, https://freesound.org/s/542643/ | CC0 | 사용자 | `event:/SFX/EyeSqueeze` (2026-12-05 22차), `event:/SFX/EyeBlink` (2026-12-05 25차, 같은 파일) |
| `836841__bassimat__blip-water-drop-one-shot-with-reverb.wav` | Freesound | bassimat, Blip Water Drop One Shot with Reverb, https://freesound.org/s/836841/ | CC0 | 사용자 | `event:/SFX/MazeRipple` (2026-12-05 26차, 앞 2.4초) |
| `519263__seanporio__face-touching.wav` | Freesound | SeanPorio, Face Touching, https://freesound.org/s/519263/ | CC0 | 사용자 | 없음(2026-12-05 24차에 골랐다가 25차에 안 넣기로 함) |
| `235498__ekfink__glass-jar_set-on-table_2.wav` | Freesound | ekfink, glass jar_set on table_2.wav, https://freesound.org/s/235498/ | CC0 | 사용자 | `event:/SFX/OrbSeat` |
| `suno_22bbed10_r4 light A heartbeat then branching crackle.wav` | Suno | https://suno.com/song/22bbed10-13c2-4903-98ab-b8c34c971a3c | Suno 유료 구독 중 생성 | Claude(사용자 지시) | `event:/SFX/LightBeam` |
| `suno_335e493e_CL3 abyss A.wav` | Suno | https://suno.com/song/335e493e-8b2d-4fea-a65b-d8d15371670f | Suno 유료 구독 중 생성 | Claude(사용자 지시) | `event:/SFX/AbyssPull` |
| `256116__kwahmah_02__click.wav` | Freesound | kwahmah_02, Click.wav, https://freesound.org/s/256116/ | CC0 | 사용자 | `event:/UI/TextBlip` |
| `54407__korgms2000b__metronome-tap.wav` | Freesound | korgms2000b, Metronome Tap.wav, https://freesound.org/s/54407/ | CC0 | 사용자 | `event:/UI/Advance` |
| `757328__steaq__ui-hover-item.wav` | Freesound | steaq, UI hover item, https://freesound.org/s/757328/ | CC0 | 사용자 | `event:/UI/CursorMove`(`event:/UI/Select`는 2026-12-04부터 Thermostat #2) |
| `878253__qvantor__ui-pop-up-open.wav` | Freesound | qvantor, UI Pop-up Open, https://freesound.org/s/878253/ | CC0 | 사용자 | `event:/UI/Panel`(2026-12-04부터 게임에서 안 냄) |
| `572977__bonesawmgraw__typing-slow_a01.wav` | Freesound | bonesawmgraw, Typing Slow_A01, https://freesound.org/s/572977/ | CC0 | 사용자 | `event:/UI/RecordType`(첫 타건 0.63~0.93초, `PersonalWork/records/sound/coreloop/final/make_record_key.py`) |
| `MECHClik_Thermostat 2 (ID 2192)_BigSoundBank.com.wav` | BigSoundBank | Joseph SARDIN, Thermostat #2, https://bigsoundbank.com/thermostat-2-s2192.html | CC0 | 사용자 | `event:/UI/Select`(아래 여섯 줄은 2026-12-04 12차, 편집은 `PersonalWork/records/sound/coreloop/r12/make_r12_final.py`) |
| `MECHClik_Electric switch 2 (ID 0052)_BigSoundBank.com.wav` | BigSoundBank | Joseph SARDIN, Electric switch #2, https://bigsoundbank.com/electric-switch-2-s0052.html | CC0 | 사용자 | `event:/SFX/DeadSwitch` |
| `480641__craigsmith__r10-56-footsteps-on-metal-staircase.wav` | Freesound | craigsmith, R10-56-Footsteps on Metal Staircase.wav, https://freesound.org/s/480641/ | CC0 | 사용자 | `event:/SFX/FootstepsOutside`(700Hz 위 깎음) |
| `595787__clagnar__light-switch-and-startup.wav` | Freesound | Clagnar, Light switch and startup, https://freesound.org/s/595787/ | CC0 | 사용자 | `event:/SFX/LightOn`(스위치 딸깍 뺌) |
| `425090__neospica__pressurized-door-opening.wav` | Freesound | NeoSpica, Pressurized Door Opening, https://freesound.org/s/425090/ | CC0 | 사용자 | `event:/SFX/DoorOpen` |
| `739934__sadiquecat__wd-40-quarter-full-finger-tapping-9-stereo-multitake.wav` | Freesound | Sadiquecat, WD-40 quarter Full - Finger tapping 9, https://freesound.org/s/739934/ | CC0 | 사용자 | `event:/SFX/MetalTap`(표기 부탁은 의무 아님) |

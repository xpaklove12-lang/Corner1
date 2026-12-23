# 음원 기록

Splice와 Suno에서 받은 원본 음원은 저장소에 올리지 않는다(`Assets/Licensed/` 폴더는 제외돼 있다). 이 표가 같은 음원을 다시 구하는 유일한 단서이므로, 음원을 받을 때마다 한 줄씩 적는다.

무료 사이트에서 받은 음원도 여기에 적는다. 출처 표기가 필요한 라이선스(CC-BY)는 라이선스 칸에 적어 두고, 같은 때에 `CREDITS.md`에도 표기 문구와 함께 적는다.

`Assets/Licensed/`로 옮기기 전의 음원은 파일 이름 칸에 받은 원본 이름을 적고, 옮길 때 새 경로로 고친다.

CoreLoop 소리의 원본은 사용자 PC의 `Downloads\에픽프로젝트 사운드\버티컬슬라이스\CoreLoop\`에 있고, 편집본(`Assets/Licensed/CoreLoop/`)은 `PersonalWork/records/sound/coreloop/final/make_final.py`로 다시 만든다. 라이선스는 2026-12-03에 모두 확인했다. 인트로 소리는 쓰지 않기로 해(2026-12-04) 줄을 뺐다.

2026-12-23에 수사실 씬이 쓰지 않는 이벤트 50개와 그 음원 54개를 FMOD 프로젝트에서 지웠다. 지금 프로젝트에 있는 이벤트는 `event:/SFX/Scope`로 시작하는 여덟 개와 `event:/SFX/EvidenceArrive`, `event:/SFX/FragmentPick`이다. 아래 표에서 그 밖의 이벤트를 적은 줄은 같은 음원을 다시 구할 때 쓰는 기록으로만 남긴다.

| 파일 이름 | 출처(Splice, Suno, Freesound, 직접 제작) | 샘플 이름과 팩, 원본 주소 | 라이선스 | 받은 사람 | 쓰인 이벤트 |
| --- | --- | --- | --- | --- | --- |
| `Assets/SFX/test_beep.wav` | 직접 제작 | 880Hz 사인파 0.3초 | 제한 없음 | 기록 담당 | `event:/Test/Beep` |
| `ComputerRoomBeeps_SFXB.3634.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | `event:/AMB/CryoBed` |
| `347576__djt4nn3r__thrusters_loop.wav` | Freesound | djt4nn3r, thrusters_loop, https://freesound.org/s/347576/ | CC0 | 사용자 | `event:/AMB/RoomEngine`, `event:/SFX/Dive` |
| `776264__soundandmelodies__sfx-acair-conditioner-hum.m4a` | Freesound | soundandmelodies, SFX AC/Air Conditioner Hum, https://freesound.org/s/776264/ | CC0 | 사용자 | `event:/AMB/RoomAir`, `event:/SFX/Dive` |
| `798674__richerlandtv__human-heartbeat.flac` | Freesound | RICHERlandTV, Human Heartbeat, https://freesound.org/s/798674/ | CC0 | 사용자 | `event:/AMB/MazeHeartbeat`, `event:/AMB/MazeHeartbeatClear`, `event:/SFX/Dive` |
| `suno_3108301d_CoreLoop maze theme - facility manager.wav` | Suno | https://suno.com/song/3108301d-7cce-4b0d-9874-d08e355c725f | Suno 유료 구독 중 생성 | Claude(사용자 지시) | `event:/BGM/Maze` |
| `suno_186f785f_maze theme E-2.wav` | Suno | https://suno.com/song/186f785f-4b1b-4c25-900d-9ec85372225b | Suno 유료 구독 중 생성 | Claude(사용자 지시) | 없음(2026-12-11 `event:/BGM/Maze`에 넣었다가 같은 날 팀 피드백으로 옛 곡으로 되돌림, 반복본 편집은 `PersonalWork/records/sound/bgm_lyric/final/make_loop.py`) |
| `MECHHydr_Pneumatic cylinder small 1 (ID 1491)_BigSoundBank.com.wav` | BigSoundBank | Pneumatic cylinder small 1, ID 1491 | CC0 | 사용자 | `event:/SFX/CapsuleOpen`의 앞 철컥(인트로 잠김 편집본)이었으나 2026-12-04 울림 때문에 뺌, 지금은 게임에서 안 냄 |
| `95738__makemebad__open-freezer.wav` | Freesound | makemebad, open freezer, https://freesound.org/s/95738/ | CC0 | 사용자 | `event:/SFX/CapsuleOpen` |
| `131934__mcpable__slips-air-release-v1.wav` | Freesound | mcpable, slips air release v1, https://freesound.org/s/131934/ | CC0 | 사용자 | `event:/SFX/CapsuleOpen` |
| `suno_cde335f6_capsule_vapor_r7_valve.wav` | Suno | https://suno.com/song/cde335f6 | Suno 유료 구독 중 생성 | 사용자 | `event:/SFX/WakeInhale`(2026-12-04부터 게임에서 안 냄) |
| `ESM_Battle_Game_Foley_Cloth_Player_Movement_2_Accent_Whip_Action_Rustle_Deep_One_Shot.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | `event:/SFX/ChairSit` |
| `151892__carroll27__sitting-down-in-chair.aiff` | Freesound | carroll27, Sitting down in chair, https://freesound.org/s/151892/ | CC0 | 사용자 | `event:/SFX/ChairSit` |
| `204605__pikachu09__finger-tap.wav` | Freesound | pikachu09, Finger Tap, https://freesound.org/s/204605/ | CC0 | 사용자 | `event:/SFX/FingerTap` |
| `suno_13f2fb14_CL3 sigh B.wav` | Suno | https://suno.com/song/13f2fb14-7eaf-428a-ad30-7e65eb80deb7 | Suno 유료 구독 중 생성 | Claude(사용자 지시) | `event:/SFX/Sigh` |
| `391723__jpolito__jp_lockedknob09.flac` | Freesound | JPolito, JP_LockedKnob09, https://freesound.org/s/391723/ | CC0 | 사용자 | `event:/SFX/GateTouch` |
| `suno_d939a871_CL3 red gate A.wav` | Suno | https://suno.com/song/d939a871-60ac-4ef9-93f3-cd4efbb3854b | Suno 유료 구독 중 생성 | Claude(사용자 지시) | `event:/SFX/RedGateTouch`, `event:/SFX/PupilBeat`(2026-12-11 링 미로, 두 박 간격만 늘림) |
| `859912__digpro120__shifting-sand.m4a` | Freesound | digpro120, shifting sand, https://freesound.org/s/859912/ | CC0 | 사용자 | `event:/SFX/GateDust` |
| `22438__lunardrive__drip.wav` | Freesound | Lunardrive, Drip.wav, https://freesound.org/s/22438/ | CC0 | 사용자 | `event:/SFX/FragmentPick` |
| `325585__cbenci__sliding-noise-v2.wav` | Freesound | cbenci, sliding noise v2, https://freesound.org/s/325585/ | CC0 | 사용자 | `event:/SFX/RingTurn` (2026-12-05 유리잔 소리에서 바꿈) |
| `125404__jasonlon__metallic-clang.aiff` | Freesound | jasonLON, Metallic Clang.aif, https://freesound.org/s/125404/ | CC0 | 사용자 | `event:/SFX/OrbWrong` |
| `suno_8b7c24ca_CL3b orb bounce D.wav` | Suno | https://suno.com/song/8b7c24ca-d381-48a2-a6fa-562704ac999c | Suno 유료 구독 중 생성 | Claude(사용자 지시) | `event:/SFX/OrbBounce` |
| `368775__tkimura9__wglass2.wav` | Freesound | tkimura9, wglass2, https://freesound.org/s/368775/ | CC0 | 사용자 | `event:/SFX/OrbRiseShort`, `event:/SFX/OrbRiseLong`, `event:/SFX/OrbSpiral`(2026-12-11 링 미로, `OrbRiseLong`과 같은 음원에 끝만 잦아들게) |
| `842180__aardsreal__glass-clink-free.wav` | Freesound | aardsreal, glass clink free, https://freesound.org/s/842180/ | CC0 | 사용자 | 없음(2026-12-05 23차에 `event:/SFX/OrbMerge`에서 뺌) |
| `637129__the_isot_is_back__glass.wav` | Freesound | the_isot_is_back, glass, https://freesound.org/s/637129/ | CC0 | 사용자 | 없음(2026-12-05 23차에 `event:/SFX/OrbMerge`에서 뺌) |
| `718293__pazdalma__1-gong-tibetan-bowl.m4a` | Freesound | pazdalma, 1 gong Tibetan bowl, https://freesound.org/s/718293/ | CC0 | 사용자 | `event:/SFX/OrbMerge` (2026-12-05 23차, 16차 편집본에서 바꿈) |
| `346702__deleted_user_2104797__fist-shoulder_02.wav` | Freesound | deleted_user_2104797, fist-shoulder_02, https://freesound.org/s/346702/ | CC0 | 사용자 | `event:/SFX/EyeTwitch` (2026-12-05 22차) |
| `542643__warrick_lendon__pillow-fluff-up.wav` | Freesound | Warrick_Lendon, pillow fluff up, https://freesound.org/s/542643/ | CC0 | 사용자 | `event:/SFX/EyeSqueeze` (2026-12-05 22차), `event:/SFX/EyeBlink` (2026-12-05 25차, 같은 파일) |
| `836841__bassimat__blip-water-drop-one-shot-with-reverb.wav` | Freesound | bassimat, Blip Water Drop One Shot with Reverb, https://freesound.org/s/836841/ | CC0 | 사용자 | `event:/SFX/MazeRipple` (2026-12-05 26차, 앞 2.4초) |
| `519263__seanporio__face-touching.wav` | Freesound | SeanPorio, Face Touching, https://freesound.org/s/519263/ | CC0 | 사용자 | 없음(2026-12-05 24차에 골랐다가 25차에 안 넣기로 함) |
| `235498__ekfink__glass-jar_set-on-table_2.wav` | Freesound | ekfink, glass jar_set on table_2.wav, https://freesound.org/s/235498/ | CC0 | 사용자 | `event:/SFX/OrbSeat`, `event:/SFX/SoulLand`(2026-12-11 링 미로, 앞 0.45초) |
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
| `DS_BPG_drum_rim_glass.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | 없음(2026-12-11 저녁 7차에 `event:/SFX/RingLayerTurn`, `event:/SFX/RingSelect`에서 뺌. 그 전에는 3차, 여섯 음 높여 앞 0.11초, 층 돌리기보다 4dB 작게)(아래 줄들은 2026-12-11 링 미로, 원본은 `Downloads\에픽프로젝트 사운드\버티컬슬라이스\RingMaze\` 칸별 폴더, 편집은 `PersonalWork/records/sound/ringmaze/final/make_final.py`와 `make_final2.py`) 2026-12-11 층 돌리기는 네 반음 낮추고 3dB 줄임(길이는 그대로 0.188초, 편집은 `PersonalWork/records/sound/ringmaze/final4/apply_turn_launch.py`) |
| `Water_Glass_Tap_Ring_G1_01_01_02.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | 없음(2026-12-11 3차에 `event:/SFX/RingSelect`에서 뺌) |
| `DS_BPG_synth_pluck_glass_C.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | 없음(2026-12-11 5차에 `event:/SFX/SoulLaunch`에서 뺌) |
| `ESM_Bottle_Cork_Pop_8_Organic_Element_Sound_Source_Wine_Champagne_Celebration.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | 없음(2026-12-11 5차에 `event:/SFX/SoulLaunch`에 넣었다가 다른 소리보다 가볍다는 판정으로 뺌, 편집본은 `PersonalWork/records/sound/ringmaze/final3/alt/`) |
| `ESM_One_Shot_FX_Interface_Click_Grandpas_Cough_Syrup_2_Bottle_Glass_Cork_Pop_Em.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | `event:/SFX/SoulLaunch`(2026-12-11 5차, 앞 0.139초, 뒤에 붙은 둘째 덩이는 잘라 냄, 편집은 `PersonalWork/records/sound/ringmaze/final3/apply_launch.py` 다음에 `final4/apply_turn_launch.py`) |
| `RU_TM_chime_ambient_kling_reverse_Cmaj.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | `event:/SFX/PupilReseal`(음높이 그대로 2.24초로 늘림) |
| `EX_CT_perc_flowchime_reverse.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | `event:/SFX/PupilBeat`(둘째 트랙, 앞 3.3초) |
| `ESM_Glass_Particle_Shimmer_Rub_Movement_1_Window_Car_Windshield_Organic_Raw_Source_Shatter_Drop.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | `event:/SFX/LayerForm`(낱소리 여섯 개) 2026-12-11 저녁 팀 피드백(연달아 나서 피로함)으로 여섯 낱소리를 같은 크기로 맞추고 6dB 줄이고 네 반음 낮춤, 같은 날 사용자 지시로 9dB 줄이고 일곱 반음 낮추되 길이와 소리 모양(크기 곡선)의 자리는 처음 편집본 그대로(rubberband, 편집은 `PersonalWork/records/sound/ringmaze/final4/apply_layer_form.py deep`) |
| `ESM_PG_cinematic_fx_magic_notification_bell_ding_hit_shimmer_glass_tap.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | `event:/SFX/SoulAppear`(0.84~2.99초) |
| `DS_UST_percussion_rim_one_shot_glass.wav`, `ESM_HSBK_synth_plucks_one_shot_muscstngr_note_accents__cheers_glass_drink_tink_clink.wav`, `TSP_AEONMODE_synth_glass_pluck_F.wav`, `DS_VPDH_120_synth_loop_pluck_glass_A#m.wav`, `ESM_PG_fx_ui_magic_button_thump_tap_chime_metal_clank_reversed_bells.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | 없음(2026-12-11 링 미로 2차 페이지의 대안 후보) |
| `388717__sami_kullstrom__knocking-on-a-pickled-cucumber-jar-cover.wav` | Freesound | Sami_Kullström, Knocking on a pickled cucumber jar cover.wav, https://freesound.org/s/388717/ | CC0 | 사용자 | 없음(2026-12-11 4차에 `event:/SFX/SoulBlocked`에서 뺌) |
| `767083__yourdarlingfluff__glass-jars.wav` | Freesound | YourDarlingFluff, Glass Jars, https://freesound.org/s/767083/ | CC0 | 사용자 | `event:/SFX/SoulBlocked`(2026-12-11 4차, 3.454~3.777초, 귀 기준 크기를 붙는 소리보다 0.5 작게, 편집은 `PersonalWork/records/sound/ringmaze/final3/apply_blocked.py`) |
| `701071__8bitmyketison__water-drop-with-large-bouncy-reverb-tail.wav` | Freesound | 8bitmyketison, Water Drop With Large Bouncy Reverb Tail, https://freesound.org/s/701071/ | CC0 | 사용자 | 없음(2026-12-11 6차에 `event:/SFX/SoulWarp`에서 뺌) |
| `BubbleSurface_BW.62816.wav` | 확인 필요(사용자가 받음) | 확인 필요 | 확인 필요 | 사용자 | 없음(2026-12-11 저녁 7차에 `event:/SFX/SoulWarp`에서 뺌. 그 전에는 6차, 첫 덩이 0.34초만, 끝 0.16초 줄임, 귀 기준 크기를 붙는 소리보다 1 작게, 편집은 `PersonalWork/records/sound/ringmaze/final4/apply_warp.py`) |
| `SHADOW_UKD_bass_oneshot_Deep_FM_Pluck_D.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | `event:/SFX/SoulWarp`(2026-12-12 입소리 뽁으로 바꿨다가 같은 날 "이전이 더 낫다"는 평가로 되돌림. 2026-12-11 저녁 9차 사용자 지시 "또옹 소리가 분위기를 망친다, 다른 후보를 집어넣자", 6차 편집본 그대로 0.663초, 귀 기준 크기를 붙는 소리보다 1 작게, 편집은 `PersonalWork/records/sound/ringmaze/final4/apply_warp.py`의 b, 넣기는 `page8/apply9.py`) |
| `EX_BR_Perc_Mouth_Pop_Perc.wav` | Splice | 팩 이름 확인 필요 | Splice 라이선스 | 사용자 | 없음(2026-12-11 저녁 워프 7차 무렵 사용자가 받음, 쓰지 않음. 2026-12-12 워프홀 후보 정리에서 `event:/SFX/SoulWarp`에 넣었다가 같은 날 "이전이 더 낫다"는 평가로 뺌, 편집본은 `PersonalWork/records/sound/ringmaze/page9/alt/`) |
| `HumanMouthPop_S08HU.392.wav` | 확인 필요(사용자가 받음) | 확인 필요 | 확인 필요 | 사용자 | 없음(2026-12-11 저녁 워프 7차 무렵 사용자가 받음, 쓰지 않음) |
| `164434__martinimeniscus__cap-turn-on-bottle-ff276.aiff` | Freesound | martinimeniscus, Cap Turn On Bottle FF276.aif, https://freesound.org/s/164434/ | CC0 | 사용자 | `event:/SFX/RingLayerTurn`(2026-12-11 저녁 7차 팀 피드백 "찰진 느낌이 아니다", 첫 딸깍 0.131초, 귀 기준 크기를 앞 층 돌리기와 같게), `event:/SFX/RingSelect`(같은 소리를 아홉 반음 높여 앞 0.078초, 4dB 작게). 편집은 `PersonalWork/records/sound/ringmaze/page7/build10.py`, 넣기는 `page7/apply7.py`(원본에서 0.11초부터 같은 길이) |
| `178907__paronamixxe__droplets.wav` | Freesound | paronamixxe, Droplets, https://freesound.org/s/178907/ | CC0 | 사용자 | 없음(`event:/SFX/SoulWarp`에 2026-12-11 저녁 7차 팀 피드백 "더 찰진 소리", 원본 첫 덩이 0~0.341초, 귀 기준 크기를 앞 워프와 같게, 같은 날 9차에 뺌). 편집·넣기는 위와 같음 |
| `838106__wigglesworth__ice-crackles-under-pressure.mp3` | Freesound | Wigglesworth, Ice crackles under pressure, https://freesound.org/s/838106/ | CC0 | 사용자 | 없음(같은 날 10차에 뺌. 그 전에는 `event:/SFX/PupilCrack`의 앞부분, 9차 사용자 지시로 다시 씀: 예전 편집본(0.5~1.9초, 끝으로 갈수록 커지게)의 0.45~1.30초를 0~0.85초에 깔고 0.82~0.85초에 줄여 탁(0.832초부터)과 살짝 겹침, 탁보다 귀 기준 6 작게. 편집은 `PersonalWork/records/sound/ringmaze/page8/apply9.py`) |
| `800113__cvltiv8r__quartz-crystal-tapping-ceramic-plate-002.wav` | Freesound | CVLTIV8R, quartz crystal tapping ceramic plate-002, https://freesound.org/s/800113/ | CC0 | 사용자 | 없음(같은 날 10차에 뺌. 그 전에는 `event:/SFX/PupilCrack`의 뒷부분, 2026-12-11 저녁 8차 팀 피드백 "더 바삭하고 경쾌, 걸레 비트는 소리"로 1.05~2.45초를 넣었다가, 9차 사용자 지시 "앞 부분이 접시에 뭘 내려놓는 소리 같다"로 0.835초부터의 마지막 탁만 남김, 전체 귀 기준 크기는 앞 금 소리와 같게. 편집은 `PersonalWork/records/sound/ringmaze/page8/build11.py`, 넣기는 `page8/apply8.py`, 정리 폴더의 원본에서 자름) |
| `566453__johnny97__break04.wav` | Freesound | Johnny97, break04.wav, https://freesound.org/s/566453/ | CC0 | 사용자 | `event:/SFX/PupilCrack`(2026-12-11 저녁 10차 사용자 지시 "클리어했을 때 나오는 소리를 그냥 이거로", 원본 그대로 갈라짐 시작 5ms 앞인 0.087초부터 1.4초, 끝 0.25초는 천천히 줄임, 같은 날 사용자 지시 "데시벨 조금만 낮추고(-5~-7)"로 귀 기준 크기를 앞 금 소리보다 6 작게. 넣기는 `PersonalWork/records/sound/ringmaze/page8/apply10.py`) |
| `GLASBrk_Broken christmas ball 2 (ID 1122)_BigSoundBank.com.wav` | BigSoundBank | Joseph SARDIN, Broken christmas ball #2, https://bigsoundbank.com/broken-christmas-ball-2-s1122.html | CC0 | 사용자 | `event:/SFX/PupilBreak`(0.12~1.02초) |
| `Assets/Licensed/Imported/SFX/SFX_ScopeOpen.wav` | Splice | Big Room Sound, BRS Camera and Film, BRS_Camera_Canon_T2i_Servo_Manual_Focus_Far_Slow_3.wav (0~1.85초, 낮추고 여운을 붙임) | Splice 라이선스 | 사용자 | `event:/SFX/ScopeOpen` |
| `Assets/Licensed/Imported/SFX/SFX_ScopeRingPick.wav` | Splice | Big Room Sound, BRS Camera and Film, BRS_Camera_Canon_T2i_Switch_Shutter_Wheel_1.wav (0.018~0.268초, 낮추고 여운을 붙임) | Splice 라이선스 | 사용자 | `event:/SFX/ScopeRingPick` |
| `Assets/Licensed/Imported/SFX/SFX_ScopeRingStep.wav` | Splice | Blastwave FX, BW Foley Vol 2, CombinationLock_S08FO.777.wav (2.302~2.432초, 낮추고 여운을 붙임) | Splice 라이선스 | 사용자 | `event:/SFX/ScopeRingStep`(2026-12-23에 아래 FF_CS_car_ac_switch_clicks로 바꿔 지금은 쓰지 않음) |
| `Assets/Licensed/Imported/SFX/SFX_ScopeSolved.wav` | Splice | Epic Stock Media, Cyberpunk Game Sound Effects Kit, ESM_CBSEK_Cinematic_FX_weapon_handling_port_plugs_charge_insert_crisp_01.wav (전체 0.57초, 낮추고 여운 1.2초를 붙임) | Splice 라이선스 | 사용자 | `event:/SFX/ScopeSolved` |
| `Assets/Licensed/Imported/SFX/SFX_ScopeRingStep.wav` | Splice | FF_CS_car_ac_switch_clicks.wav, 팩 이름은 확인하지 못함 (0.053~0.183초, 낮추고 여운을 붙임) | Splice 라이선스 | 사용자 | `event:/SFX/ScopeRingStep` |
| `Assets/Licensed/Imported/SFX/SFX_EvidenceArrive.wav` | Freesound | monosfera, woooshhh_16, https://freesound.org/s/792269/ (0~1.45초, 다듬지 않음) | CC0 | 사용자 | `event:/SFX/EvidenceArrive` |
| `Assets/Licensed/Imported/SFX/SFX_ScopeDeflect.wav` | Freesound | AnthonyChan0, Civilian Stun Gun 1/10s zap, https://freesound.org/s/264779/ (0.131~0.371초, 여운을 붙임) | CC0 | 사용자 | `event:/SFX/ScopeDeflect` |
| `Assets/Licensed/Imported/SFX/SFX_ScopePrismSplit.wav` | Freesound | Blackie666, resonance.wav, https://freesound.org/s/135375/ (0~0.9초, 여운을 붙임) | CC0 | 사용자 | `event:/SFX/ScopePrismSplit` |
| `Assets/Licensed/Imported/SFX/SFX_ScopeReset.wav` | Freesound | xkeril, Mechanical switch (latch) 02, https://freesound.org/s/815493/ (0.06~0.30초, 낮추고 여운을 붙임) | CC0 | 사용자 | `event:/SFX/ScopeReset` |
| `Assets/Licensed/Imported/SFX/SFX_ScopeTargetLit.wav` | Freesound | .mpthree, Degausser, https://freesound.org/s/869111/ (0.07~0.87초, 여운을 붙임) | CC0 | 사용자 | `event:/SFX/ScopeTargetLit` |
| `Assets/Licensed/Imported/AMB/AMB_OfficeComputer.wav` | Freesound | qubodup, computer-hum-noise(받은 파일 이름), https://freesound.org/s/211994/ (3.5~59.5초를 끊김 없이 돌게 이음) | CC0 | 사용자 | `event:/AMB/OfficeComputer` |
| `Assets/Licensed/Imported/AMB/AMB_OfficeGust.wav` | Splice | BRS_Wind_Attic_Space_Gusts_Med_2.wav, 팩 이름은 확인하지 못함 (바람이 세지는 네 대목 8.5~35.5초, 49~56.5초, 60.5~80초, 100.5~109.5초를 6분 37초 안에 띄워 놓음) | Splice 라이선스 | 사용자 | `event:/AMB/OfficeGust` |
| `Assets/Licensed/Imported/AMB/AMB_OfficeLight.wav` | Splice | BRS_Hum_Fluorescent_Light.wav, 팩 이름은 확인하지 못함 (2~49초, 90Hz 아래와 6kHz 위를 깎고 끊김 없이 돌게 이음) | Splice 라이선스 | 사용자 | `event:/AMB/OfficeLight` |
| `Assets/Licensed/Imported/AMB/AMB_OfficeWindA.wav` | Splice | BRS_Wind_Attic_Space_Gusts_Lite_1.wav, 팩 이름은 확인하지 못함 (7~165초를 끊김 없이 돌게 이음) | Splice 라이선스 | 사용자 | `event:/AMB/OfficeWindA` |
| `Assets/Licensed/Imported/AMB/AMB_OfficeWindB.wav` | Splice | BRS_Wind_Attic_Space_Gusts_Lite_3.wav, 팩 이름은 확인하지 못함 (6~89.5초를 끊김 없이 돌게 이음) | Splice 라이선스 | 사용자 | `event:/AMB/OfficeWindB` |
| `Assets/Licensed/Imported/AMB/AMB_ScopeGlass.wav` | Freesound | amrita6, wine_glass_slowed_down(받은 파일 이름), https://freesound.org/s/217529/ (61센트 낮춰 음악의 으뜸음에 맞추고 끊김 없이 돌게 이음) | CC0 | 사용자 | `event:/AMB/ScopeGlass` |
| `Assets/Licensed/Imported/AMB/AMB_ScopeMachineHigh.wav` | Splice | BRS_Hum_Machines_Lab.wav, 팩 이름은 확인하지 못함 (1~119초를 끊김 없이 돌게 이음) | Splice 라이선스 | 사용자 | `event:/AMB/ScopeMachineHigh` |
| `Assets/Licensed/Imported/AMB/AMB_ScopeMachineLow.wav` | Splice | FF_WA_ambiance_geofon_machine_hum_long_ominous.wav, 팩 이름은 확인하지 못함 (5~28.5초를 끊김 없이 돌게 이음) | Splice 라이선스 | 사용자 | `event:/AMB/ScopeMachineLow` |
| `Assets/Licensed/Imported/BGM/BGM_Investigation.wav` | Suno | Investigation BGM J - two voices, different each pass, https://suno.com/song/9cf9d8ca-bd37-43c1-8586-b6f2a23eb05f (174.33초에서 9.5초로 넘어가게 이음, 반복 구간은 10.5초부터 끝까지) | Suno 유료 구독 중 생성 | 사용자 | `event:/BGM/Investigation` |
| `Assets/Licensed/Imported/UI/UI_ChatSend.wav` | Freesound | NotSpideeyDev, Spacebar SFX 2, https://freesound.org/s/734201/ (미리 듣기 파일의 0.06~0.22초, 반음 2개쯤 낮추고 5600Hz 위를 깎고 여운 0.57초를 붙임) | CC0 | 사용자 | `event:/UI/ChatSend` |
| `Assets/Licensed/Imported/AMB/AMB_ScopeData.wav` | Splice | ESM_Explainer_Video_Loop_Typing_Technology_Digital_Data_Stream_Computing_1.wav, Epic Stock Media, ESM Explainer Video Sound Kit (48kHz로 낮추고 크기만 맞춤) | Splice 라이선스 | 사용자 | `event:/AMB/ScopeData` |
| `Assets/Licensed/Imported/UI/UI_DeskClick.wav` | Freesound | Qvantor, UI Click Crisp, https://freesound.org/s/878236/ (미리 듣기 파일의 앞 0.03초, 다듬지 않고 크기만 맞춤) | CC0 | 사용자 | `event:/UI/DeskClick` |
| `Assets/Licensed/Imported/UI/UI_DeskMouse.wav` | Freesound | Six Ways, mouse_click.wav, https://freesound.org/s/223445/ (미리 듣기 파일의 앞 0.13초, 반음 2개쯤 낮추고 5600Hz 위를 깎고 여운 0.57초를 붙임) | CC0 | 사용자 | `event:/UI/DeskMouse` |
| `Assets/Licensed/Imported/BGM/BGM_Office.wav` | Suno | Office BGM Ba - mid register arpeggio, no drums, same tape world, https://suno.com/song/925d17e3-92fc-43a7-8c05-a44dec44c7e3 (113.81초에서 31.70초로 넘어가게 이음, 반복 구간은 32.7초부터 끝까지) | Suno 유료 구독 중 생성 | 사용자 | `event:/BGM/Office` |
| `Assets/Licensed/Imported/UI/UI_DeskBinOpen.wav` | Splice | ESM_Explainer_Video_One_Shot_UI_Digital_Mechanical_2_Page_Turn.wav, Epic Stock Media, ESM Explainer Video Sound Kit (48kHz 한 채널로 낮추고 크기만 맞춤) | Splice 라이선스 | 사용자 | `event:/UI/DeskBinOpen` |
| `Assets/Licensed/Imported/UI/UI_DeskDocOpen.wav` | Splice | MNT_YTK_ui_back.wav, Montage, Echo's Story Y2K Video Game 팩(splice.com/sounds/packs/montage/echos-story-y2k-video-game) (한 채널로 합치고 크기만 맞춤) | Splice 라이선스 | 사용자 | `event:/UI/DeskDocOpen` |
| `Assets/Licensed/Imported/UI/UI_DeskWindowOpen.wav` | Splice | ESM_Retro_Game_Window_Open_Arcade_80s_Simple_Alert_Notification_Classic.wav, Epic Stock Media, Retro Game 팩(splice.com/sounds/packs/epic-stock-media/esm-retro-game) (48kHz 한 채널로 낮추고 크기만 맞춤) | Splice 라이선스 | 사용자 | `event:/UI/DeskWindowOpen` |
| `Assets/Licensed/Imported/SFX/SFX_ScopeRingStepSoft.wav` | Splice | FF_CS_car_ac_switch_clicks.wav, 팩 이름은 확인하지 못함 (SFX_ScopeRingStep.wav에서 2kHz 위와 200Hz 아래를 깎고 첫 0.008초를 서서히 올린 뒤 0.13초로 줄임) | Splice 라이선스 | 사용자 | `event:/SFX/ScopeRingStepSoft` |
| `Assets/Licensed/Imported/UI/UI_DeskWindowClose.wav` | 그 밖 | Kenney, Interface Sounds, minimize_006.ogg, https://opengameart.org/content/interface-sounds (크기를 맞춘 뒤 다른 창 소리와 맞게 6dB 더 키움) | CC0 | 사용자 | `event:/UI/DeskWindowClose` |

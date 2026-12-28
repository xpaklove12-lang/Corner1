using System.Collections.Generic;

using UnityEngine;
using UnityEngine.SceneManagement;

using FMODUnity;

namespace EyeMaze
{
    /// <summary>
    /// 게임 코드가 소리를 낼 때 부르는 유일한 입구. 한 번 나는 소리, 깔리는 소리 켜고 끄기, 대사 장면 표시를 신호로 받는다.
    /// 처음 신호가 오면 Resources의 소리 설정 애셋(Sound/SoundSettings)을 읽어 씬이 바뀌어도 남는 재생 오브젝트를 만든다.
    /// 씬 시작 소리가 정해진 씬이 열리면 신호가 오기 전이라도 재생 오브젝트를 만들어 그 소리를 깐다.
    /// 설정 애셋이 없거나 Play 중이 아니면 아무것도 하지 않는다.
    /// </summary>
    public static class GameSound
    {
        private const string SETTINGS_PATH = "Sound/SoundSettings";

        private static SoundSettings _settings;
        private static bool _settingsLoaded;
        private static SoundPlayer _player;
        // Play를 끝내는 중이면 재생 오브젝트를 새로 만들지 않는다.
        private static bool _quitting;

        /// <summary>소리를 낼 수 있는 때인지. Play 중이고 끝내는 중이 아닐 때만 true다.</summary>
        private static bool CanPlay => Application.isPlaying && !_quitting;

        /// <summary>소리 설정 애셋. 처음 물을 때 한 번만 불러오고, 없으면 null이다.</summary>
        private static SoundSettings Settings
        {
            get
            {
                if (_settingsLoaded) return _settings;
                _settingsLoaded = true;
                _settings = Resources.Load<SoundSettings>(SETTINGS_PATH);
                return _settings;
            }
        }

        /// <summary>재생 오브젝트. 없으면 지금 씬 기준으로 만들고, 설정 애셋이 없으면 null이다.</summary>
        private static SoundPlayer Player
        {
            get
            {
                if (_player == null && Settings != null) _player = SoundPlayer.Create(Settings, SceneManager.GetActiveScene());
                return _player;
            }
        }

        /// <summary>
        /// Play를 새로 시작할 때 지난 Play의 상태를 지운다.
        /// 입력값은 없으며, 설정 애셋, 재생 오브젝트, 끝내는 중 표시를 처음 상태로 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _settings = null;
            _settingsLoaded = false;
            _player = null;
            _quitting = false;
        }

        /// <summary>
        /// 첫 씬이 불러와진 뒤 씬 바뀜과 Play 끝을 지켜보기 시작하고, 첫 씬에 시작 소리가 있으면 재생 오브젝트를 만든다.
        /// 지금 씬을 사용하며, 씬과 종료 알림 구독과 재생 오브젝트를 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void WatchScenes()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
            CreateForSceneLoops(SceneManager.GetActiveScene());
        }

        /// <summary>
        /// 한 번 나는 소리를 낸다. ignoreMinInterval이 참이면 정한 최소 간격 안이어도 낸다.
        /// cue와 ignoreMinInterval을 사용하며, 재생 오브젝트의 재생 상태를 바꾼다.
        /// </summary>
        public static void Play(SoundCue cue, bool ignoreMinInterval = false)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.Play(cue, ignoreMinInterval);
        }

        // 배속별 글자 소리 입구 추가
        /// <summary>
        /// 배속 단계의 간격이 됐으면 글자 소리를 낸다.
        /// level을 사용하며, 냈거나 낼 수 없는 때면 true를 반환한다.
        /// </summary>
        public static bool TryPlayTextBlip(int level)
        {
            if (!CanPlay) return true;
            SoundPlayer player = Player;
            return player == null || player.TryPlayTextBlip(level);
        }

        // 같은 소리를 움직임 크기에 따라 다른 세기로 내는 입구 추가
        /// <summary>
        /// 한 번 나는 소리를 volume 배율(0~1, 1이면 이벤트 그대로)로 낸다. ignoreMinInterval이 참이면 최소 간격 안에도 낸다.
        /// cue, volume, ignoreMinInterval을 사용하며, 재생 오브젝트의 재생 상태를 바꾼다.
        /// </summary>
        public static void Play(SoundCue cue, float volume, bool ignoreMinInterval = false)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.Play(cue, ignoreMinInterval, volume);
        }

        /// <summary>
        /// 재생 중인 그 신호의 소리를 모두 설정의 끊기 시간 동안 줄여 멈춘다.
        /// cue를 사용하며, 재생 오브젝트의 재생 상태를 바꾼다.
        /// </summary>
        public static void Stop(SoundCue cue)
        {
            if (CanPlay && _player != null) _player.Stop(cue);
        }

        // 잦아듦 없이 바로 끊는 입구 추가
        /// <summary>
        /// 재생 중인 그 신호의 소리를 잦아듦 없이 바로 멈춘다.
        /// cue를 사용하며, 재생 오브젝트의 재생 상태를 바꾼다.
        /// </summary>
        public static void Cut(SoundCue cue)
        {
            if (CanPlay && _player != null) _player.StopNow(cue);
        }

        /// <summary>
        /// 재생 중인 그 신호의 소리를 그 자리에서 멈추거나 이어서 낸다. 화면과 맞춘 긴 소리가 화면이 멈춘 동안 앞서가지 않게 한다.
        /// cue와 held(멈출지)를 사용하며, 재생 오브젝트의 재생 상태를 바꾼다.
        /// </summary>
        public static void Hold(SoundCue cue, bool held)
        {
            if (CanPlay && _player != null) _player.Hold(cue, held);
        }

        /// <summary>
        /// 깔리는 소리를 켠다. 이미 깔려 있고 잦아드는 중이 아니면 아무것도 하지 않는다.
        /// loop를 사용하며, 재생 오브젝트의 깔리는 소리를 바꾼다.
        /// </summary>
        public static void StartLoop(SoundLoop loop)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.StartLoop(loop);
        }

        /// <summary>
        /// 깔리는 소리를 그 소리에 정한 잦아드는 시간 동안 줄여 끈다.
        /// loop를 사용하며, 재생 오브젝트의 깔리는 소리를 바꾼다.
        /// </summary>
        public static void StopLoop(SoundLoop loop)
        {
            if (CanPlay && _player != null) _player.StopLoop(loop);
        }

        /// <summary>
        /// 깔리는 소리를 fadeSeconds 동안 줄여 끈다. 이미 잦아드는 중이면 그대로 둔다.
        /// loop와 fadeSeconds를 사용하며, 재생 오브젝트의 깔리는 소리를 바꾼다.
        /// </summary>
        public static void StopLoop(SoundLoop loop, float fadeSeconds)
        {
            if (CanPlay && _player != null) _player.StopLoop(loop, fadeSeconds);
        }

        /// <summary>
        /// 돌아가는 기계처럼 빠르기가 변하는 깔리는 소리를 지금 빠르기에 맞춘다. 꺼져 있으면 켜고, level이 0이면 줄여 끈다.
        /// loop, level(음량 배율 0~1), pitch(높낮이 배율)를 사용하며, 재생 오브젝트의 깔리는 소리를 바꾼다.
        /// </summary>
        public static void DriveLoop(SoundLoop loop, float level, float pitch)
        {
            if (CanPlay && _player != null) _player.DriveLoop(loop, level, pitch);
        }

        /// <summary>
        /// 깔려 있는 소리를 소리 설정에 정한 단계별 배율로 줄여 두거나 원래 음량으로 되돌린다. 음량은 소리 설정에 정한 시간 동안 바뀐다.
        /// dim(줄여 두는 단계)을 사용하며, 재생 오브젝트의 깔리는 소리 음량을 바꾼다.
        /// </summary>
        public static void SetLoopDim(LoopDim dim)
        {
            if (CanPlay && _player != null) _player.SetLoopDim(dim);
        }

        /// <summary>
        /// 화면이 어두워지는 장면에서 깔려 있는 소리 전체를 가라앉히거나 되돌린다. 줄여 두는 단계와 따로 곱해진다. 씬이 바뀌면 저절로 되돌아온다.
        /// level(전체에 곱할 배율, 1이면 그대로이고 0이면 들리지 않음)과 seconds(바뀌는 시간)를 사용하며, 재생 오브젝트의 깔리는 소리 음량을 바꾼다.
        /// </summary>
        public static void HushLoops(float level, float seconds)
        {
            if (CanPlay && _player != null) _player.HushLoops(level, seconds);
        }

        /// <summary>
        /// 연출 효과음 상자의 소리를 신호 없이 FMOD 이벤트로 바로 한 번 낸다.
        /// eventRef, volume, pitch, preview(편집기 미리보기인지)를 사용하며, 재생 오브젝트의 상자 소리를 바꾼다.
        /// </summary>
        public static void PlayBoxSound(EventReference eventRef, float volume, float pitch, bool preview)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.PlayBoxSound(eventRef, volume, pitch, preview);
        }

        // 건 상자를 기억하고 소리 설정 규칙을 따르는 상자 효과음 입구 추가
        /// <summary>
        /// 연출 효과음 상자의 소리를 FMOD 이벤트로 한 번 낸다. 게임 쪽이고 ruled가 참이면 rule 신호의 소리 설정 규칙과 대사 장면·시작 독백의 줄 소리 자리를 따른다.
        /// eventRef, volume, pitch, preview, owner(건 상자), ruled, rule을 사용하며, 재생 오브젝트의 상자 소리를 바꾼다.
        /// </summary>
        public static void PlayBoxSound(EventReference eventRef, float volume, float pitch, bool preview, object owner, bool ruled, SoundCue rule)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.PlayBoxSound(eventRef, volume, pitch, preview, owner, ruled, rule);
        }

        // 상자 하나가 낸 소리만 끄는 입구 추가
        /// <summary>
        /// owner 상자가 낸 소리를 각자의 잦아드는 시간으로 끈다. 게임 순간을 중간에 멈출 때 쓴다.
        /// owner와 preview를 사용하며, 재생 오브젝트의 상자 소리를 바꾼다.
        /// </summary>
        public static void StopBoxSoundsOf(object owner, bool preview)
        {
            if (CanPlay && _player != null) _player.StopBoxSoundsOf(owner, preview);
        }

        // 상자 소리를 씬 기본 소리로 까는 입구 추가
        /// <summary>
        /// 상자의 음악·환경음을 코드가 깐 소리와 같은 쪽의 씬 기본 소리로 깐다.
        /// eventRef, fadeSeconds, volume, music을 사용하며, 재생 오브젝트의 깔리는 소리를 바꾼다.
        /// </summary>
        public static void StartBaseLoop(EventReference eventRef, float fadeSeconds, float volume, bool music)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.StartBaseLoop(eventRef, fadeSeconds, volume, music);
        }

        // 씬 기본 소리를 아주 끄는 입구 추가
        /// <summary>
        /// 코드 쪽에 깔린 같은 이벤트의 소리를 fadeSeconds 동안 줄여 아주 끈다. 장면 가기와 효과 없애기가 되살리지 않는다.
        /// eventRef와 fadeSeconds를 사용하며, 재생 오브젝트의 깔리는 소리를 바꾼다.
        /// </summary>
        public static void StopBaseLoop(EventReference eventRef, float fadeSeconds)
        {
            if (CanPlay && _player != null) _player.StopBaseLoop(eventRef, fadeSeconds);
        }

        /// <summary>
        /// 음악을 FMOD 이벤트로 fadeSeconds에 걸쳐 바꾼다. 게임 쪽이면 코드가 깐 음악보다 나중에 건 이 음악이 이긴다.
        /// eventRef, fadeSeconds, volume, owner(건 상자, 없으면 null), preview, elapsedSeconds(바뀌기 시작한 뒤 이미 지난 초)를 사용하며, 재생 오브젝트의 음악을 바꾼다.
        /// </summary>
        public static void SetBoxMusic(EventReference eventRef, float fadeSeconds, float volume, object owner, bool preview, float elapsedSeconds)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.SetBoxMusic(eventRef, fadeSeconds, volume, owner, preview, elapsedSeconds);
        }

        /// <summary>
        /// 깔린 음악을 fadeSeconds 동안 줄여 끈다. boxOnly가 참이면 상자가 건 음악만 끈다.
        /// fadeSeconds, preview, boxOnly, elapsedSeconds(줄이기 시작한 뒤 이미 지난 초)를 사용하며, 재생 오브젝트의 음악을 바꾼다.
        /// </summary>
        public static void StopMusic(float fadeSeconds, bool preview, bool boxOnly, float elapsedSeconds)
        {
            if (CanPlay && _player != null) _player.StopMusic(fadeSeconds, preview, boxOnly, elapsedSeconds);
        }

        /// <summary>
        /// 환경음을 FMOD 이벤트로 fadeSeconds 동안 키우며 깐다.
        /// eventRef, fadeSeconds, volume, owner(건 상자, 없으면 null), preview, elapsedSeconds(키우기 시작한 뒤 이미 지난 초)를 사용하며, 재생 오브젝트의 환경음을 바꾼다.
        /// </summary>
        public static void StartBoxAmbience(EventReference eventRef, float fadeSeconds, float volume, object owner, bool preview, float elapsedSeconds)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.StartBoxAmbience(eventRef, fadeSeconds, volume, owner, preview, elapsedSeconds);
        }

        /// <summary>
        /// 환경음을 fadeSeconds 동안 줄여 끈다. eventRef가 비어 있으면 상자가 깐 환경음을 모두 끈다.
        /// eventRef, fadeSeconds, preview, elapsedSeconds(줄이기 시작한 뒤 이미 지난 초)를 사용하며, 재생 오브젝트의 환경음을 바꾼다.
        /// </summary>
        public static void StopAmbience(EventReference eventRef, float fadeSeconds, bool preview, float elapsedSeconds)
        {
            if (CanPlay && _player != null) _player.StopAmbience(eventRef, fadeSeconds, preview, elapsedSeconds);
        }

        /// <summary>
        /// 상자가 깐 게임 쪽 환경음 중 keep에 없는 것을 바로 끈다.
        /// keep을 사용하며, 재생 오브젝트의 환경음을 바꾼다.
        /// </summary>
        public static void StopBoxAmbienceExcept(List<FMOD.GUID> keep)
        {
            if (CanPlay && _player != null) _player.StopBoxAmbienceExcept(keep);
        }

        /// <summary>
        /// 깔린 음악·환경음 중 owner 상자가 지금 음량을 정한 소리의 음량을 바로 바꾼다.
        /// owner, volume, preview를 사용하며, 재생 오브젝트의 그 소리 음량을 바꾼다.
        /// </summary>
        public static void SetBoxVolume(object owner, float volume, bool preview)
        {
            if (CanPlay && _player != null) _player.SetBoxVolume(owner, volume, preview);
        }

        /// <summary>
        /// 상자가 낸 소리를 모두 끈다. fadeSeconds가 음수면 소리마다 정한 시간으로 줄인다.
        /// fadeSeconds, preview, elapsedSeconds(줄이기 시작한 뒤 이미 지난 초)를 사용하며, 재생 오브젝트의 상자 소리를 바꾼다.
        /// </summary>
        public static void StopBoxSounds(float fadeSeconds, bool preview, float elapsedSeconds)
        {
            if (CanPlay && _player != null) _player.StopBoxSounds(fadeSeconds, preview, elapsedSeconds);
        }

        /// <summary>
        /// 대사 동안 음악 줄이기 배율을 넣는다. 재생 오브젝트가 아직 없으면 줄일 음악도 없으므로 만들지 않는다.
        /// game과 preview(0~1 배율)를 사용하며, 재생 오브젝트의 음악 음량을 바꾼다.
        /// </summary>
        public static void SetMusicDuck(float game, float preview)
        {
            if (CanPlay && _player != null) _player.SetMusicDuck(game, preview);
        }

        /// <summary>
        /// 편집기 미리보기 소리를 시작한다. copyLoops가 참이면 지금 깔린 음악과 환경음을 미리보기 쪽으로 이어 튼다.
        /// copyLoops와 skipSeconds(뒤 시점부터 미리 볼 때 건너뛴 초)를 사용하며, 재생 오브젝트의 미리보기 소리를 바꾼다.
        /// </summary>
        public static void BeginPreviewSounds(bool copyLoops, float skipSeconds)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.BeginPreviewSounds(copyLoops, skipSeconds);
        }

        /// <summary>미리보기가 깔리는 소리를 이어 틀어 게임 쪽 소리를 가리는 중인지. 소리가 없는 미리보기는 게임 소리를 가리지 않는다</summary>
        public static bool GameSoundsHidden => CanPlay && _player != null && _player.GameSoundsHidden;

        /// <summary>
        /// 상자의 끄기로 소리만 꺼 둔 게임 쪽 코드 소리를 바로 다시 들리게 한다. 장면 가기가 닿은 줄의 소리를 되살리기 전에 쓴다.
        /// 입력값은 없으며, 재생 오브젝트의 코드 소리 가림을 바꾼다.
        /// </summary>
        public static void ReviveCodeLoops()
        {
            if (CanPlay && _player != null) _player.ReviveCodeLoops();
        }

        /// <summary>
        /// 편집기 미리보기 소리를 끄고 게임 쪽 소리를 다시 들리게 한다.
        /// 입력값은 없으며, 재생 오브젝트의 미리보기 소리를 바꾼다.
        /// </summary>
        public static void EndPreviewSounds()
        {
            if (CanPlay && _player != null) _player.EndPreviewSounds();
        }

        /// <summary>
        /// 대사 장면 글이 화면에 뜬 것을 알린다. 그 장면에 정한 소리가 있으면 낸다.
        /// sceneId(대사 CSV의 scene id, 기다릴 때 상황 글은 @idle)를 사용하며, 재생 오브젝트의 재생 상태를 바꾼다.
        /// </summary>
        public static void NoteSceneLine(string sceneId)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.NoteSceneLine(sceneId);
        }

        // 시작 독백 줄이 뜬 것을 알리는 입구 추가
        /// <summary>
        /// 시작 독백의 한 줄이 화면에 뜬 것을 알린다. 그 줄에 정한 소리가 있으면 낸다.
        /// lineIndex(첫 줄이 0)를 사용하며, 재생 오브젝트의 재생 상태를 바꾼다.
        /// </summary>
        public static void NoteMonologueLine(int lineIndex)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.NoteMonologueLine(lineIndex);
        }

        /// <summary>
        /// 대사 CSV에 직접 지정된 시작 독백 효과음을 낸다.
        /// cue를 사용하며, 재생 오브젝트의 재생 상태를 바꾼다.
        /// </summary>
        public static void NoteMonologueCue(SoundCue cue)
        {
            if (!CanPlay) return;
            SoundPlayer player = Player;
            if (player != null) player.NoteMonologueCue(cue);
        }

        // 시작 독백 줄 소리가 나는 중인지 묻는 입구 추가
        public static bool MonologueLineSoundPlaying => CanPlay && _player != null && _player.MonologueLineSoundPlaying;

        // 대화 칸 글이 바뀐 것을 알리는 입구 추가
        /// <summary>
        /// 대화 칸이나 상황 창의 글이 바뀐 것을 알린다. 앞 대화 줄에서 낸 소리가 아직 나면 줄여 끊는다.
        /// 입력값은 없으며, 재생 오브젝트가 있으면 그 대화 줄 소리 상태를 바꾼다.
        /// </summary>
        public static void NoteDialogueTextChanged()
        {
            if (CanPlay && _player != null) _player.NoteDialogueTextChanged();
        }

        /// <summary>
        /// 새 씬이 불러와졌는데 재생 오브젝트가 아직 없으면, 그 씬에 시작 소리가 있을 때 만든다. 재생 오브젝트가 있으면 그 오브젝트가 씬 바뀜을 맡는다.
        /// scene과 mode를 사용하며, 재생 오브젝트를 바꾼다.
        /// </summary>
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && _player == null) CreateForSceneLoops(scene);
        }

        /// <summary>
        /// 씬에 시작 소리가 정해져 있으면 재생 오브젝트를 만들어 그 소리를 깐다.
        /// scene과 소리 설정을 사용하며, 재생 오브젝트를 바꾼다.
        /// </summary>
        private static void CreateForSceneLoops(Scene scene)
        {
            if (!CanPlay || _player != null || Settings == null || !Settings.HasSceneLoops(scene.name)) return;
            _player = SoundPlayer.Create(Settings, scene);
        }

        /// <summary>
        /// Play가 끝날 때 재생 오브젝트를 새로 만들지 않게 표시한다.
        /// 입력값은 없으며, _quitting을 바꾼다.
        /// </summary>
        private static void OnQuitting() => _quitting = true;
    }
}

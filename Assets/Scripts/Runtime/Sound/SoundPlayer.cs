using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.SceneManagement;

using FMOD.Studio;
using FMODUnity;

namespace EyeMaze
{
    /// <summary>
    /// 소리를 실제로 재생하는 오브젝트. GameSound가 처음 쓰일 때 만들어 씬이 바뀌어도 남긴다.
    /// 한 번 나는 소리는 기다림과 최소 간격에 맞춰 만들고 시작한 뒤 놓아주고, 깔리는 소리는 음량을 서서히 올리고 내린다.
    /// 창이 게임 시간을 멈춰도 소리가 이어지도록 모든 시간은 실제 시간으로 센다.
    /// 씬이 바뀌면 앞 씬에서 깔던 소리를 각자의 잦아드는 시간으로 줄이고 새 씬의 시작 소리를 깐다.
    /// </summary>
    public class SoundPlayer : MonoBehaviour
    {
        /// <summary>재생 중인 소리 하나와 그 음량 변화</summary>
        private class Voice
        {
            public EventInstance Instance;
            public SoundCue Cue;
            public SoundLoop Loop;
            public float Volume = 1f;
            public float Target = 1f;
            /// <summary>초당 음량 변화. 0이면 음량을 바꾸지 않는다.</summary>
            public float Speed;
            /// <summary>잦아드는 중이면 음량이 0이 될 때 멈추고 목록에서 뺀다.</summary>
            public bool Stopping;
        }

        /// <summary>기다렸다가 낼 한 번 나는 소리</summary>
        private struct PendingCue
        {
            public SoundCue Cue;
            public EventReference Event;
            public float PlayAt;
            // 소리마다 다른 세기로 내도록 음량 배율 추가
            public float Volume;
        }

        private SoundSettings _settings;
        // 시작 소리를 깐 씬. 같은 씬의 불러오기 알림은 다시 처리하지 않는다.
        private int _sceneHandle;
        private bool _sceneMuted;
        private readonly List<Voice> _cueVoices = new List<Voice>();
        private readonly List<Voice> _loopVoices = new List<Voice>();
        // 한 누름에 함께 난 것으로 보는 시간 추가
        private const float SAME_MOMENT_SECONDS = 0.1f;

        // 여백 그림 연출이 소리와 같은 순간에 시작하도록 소리 요청 알림 추가
        public static event Action<SoundCue> CueRequested;

        private readonly List<PendingCue> _pending = new List<PendingCue>();
        private readonly Dictionary<SoundCue, float> _lastPlayAt = new Dictionary<SoundCue, float>();
        // 같은 순간에 이 소리를 끊는 신호를 담아 둘 목록 추가
        private readonly List<SoundCue> _cutters = new List<SoundCue>();
        // 시작 독백 줄 소리가 끝나는 실제 시각 추가
        private float _monologueSoundUntil;
        // 대화 줄 소리를 글이 뜰 때와 다음 줄로 넘어갈 때 끊도록 그 줄 소리, 낸 프레임, 끊을 시각 추가
        private SoundCue _lineCue;
        private bool _lineSounding;
        private int _lineFrame = -10;
        private float _lineCutAt;
        // 줄이 뜬 직후의 글 바뀜 중 첫 번째만 그 줄이 뜬 것으로 보려고 이미 봤는지 추가
        private bool _lineShownSeen;
        // 배속 칸의 다음 글자 소리 시각 추가
        private float _nextTextBlipAt;
        // 끊은 줄 소리가 다 잦아드는 시각 추가
        private float _lineFadingUntil;
        // 찾지 못했다고 이미 알린 이벤트
        private readonly HashSet<string> _warned = new HashSet<string>();
        // FMOD를 시작하지 못했으면 더는 부르지 않는다.
        private bool _disabled;

        private AudioSource _greetingMusic;
        private AudioSource _memoryMusic;
        private float _memoryStartedAt;
        private float _musicStartedAt;
        private float _greetingFadeAt = float.PositiveInfinity;

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void Update()
        {
            float now = Time.unscaledTime;
            bool memory = _memoryMusic != null && _memoryMusic.isPlaying;
            if (memory || (_greetingMusic != null && _greetingMusic.isPlaying))
            {
                float gain = SoundVolume.Get(SoundChannel.Master) * SoundVolume.Get(SoundChannel.Music);
                float mix = memory ? Mathf.SmoothStep(0f, 1f, (now - _memoryStartedAt) / _settings.CrossfadeSeconds) : 0f;
                // 두 곡의 전력이 중간에서 꺼지지 않도록 같은 각도의 사인과 코사인으로 겹친다.
                float angle = mix * (Mathf.PI * 0.5f);
                if (memory) _memoryMusic.volume = gain * Mathf.Sin(angle) * _settings.MemoryLevel;
                if (_greetingMusic != null && _greetingMusic.isPlaying)
                {
                    float fade = Mathf.SmoothStep(0f, 1f, (now - _musicStartedAt) / _settings.MusicFadeSeconds);
                    fade *= 1f - Mathf.SmoothStep(0f, 1f, (now - _greetingFadeAt) / _settings.GreetingFadeOutSeconds);
                    _greetingMusic.volume = fade * gain * _settings.MusicLevel * Mathf.Max(0f, Mathf.Cos(angle));
                    if (mix >= 1f || now >= _greetingFadeAt + _settings.GreetingFadeOutSeconds) _greetingMusic.Stop();
                }
            }
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                PendingCue p = _pending[i];
                if (now < p.PlayAt) continue;
                _pending.RemoveAt(i);
                PlayNow(p.Cue, p.Event, p.Volume);
            }
            // 소리 먼저나 글 중간 멈춤인 대화 줄은 글이 뜨는 순간 남은 줄 소리를 줄여 끊도록 추가
            if (_lineCutAt > 0f && now >= _lineCutAt) CutSceneLineSound(false);
            float dt = Time.unscaledDeltaTime;
            TickVoices(_cueVoices, dt);
            TickVoices(_loopVoices, dt);
        }

        /// <summary>
        /// 씬이 바뀌어도 남는 재생 오브젝트를 만들고 scene의 시작 소리를 깐다.
        /// settings와 scene을 사용하며, 만든 재생 오브젝트를 반환한다.
        /// </summary>
        public static SoundPlayer Create(SoundSettings settings, Scene scene)
        {
            GameObject go = new GameObject(nameof(SoundPlayer));
            DontDestroyOnLoad(go);
            SoundPlayer player = go.AddComponent<SoundPlayer>();
            player._settings = settings;
            player._sceneHandle = scene.handle;
            player.StartSceneLoops(scene.name);
            return player;
        }

        /// <summary>
        /// 한 번 나는 소리를 낸다. 정한 최소 간격보다 가깝게 다시 오면 내지 않고(ignoreMinInterval이 참이면 낸다), 기다림이 있으면 그만큼 뒤에 낸다.
        /// 소리를 내라고 한 순간을 CueRequested로 알리고, 글 기다림이 있으면 찍히는 글을 그만큼 기다리게 한다.
        /// volume은 이번 소리의 음량 배율(1이면 이벤트 그대로)이다.
        /// cue, ignoreMinInterval, volume과 그 설정 칸을 사용하며, _lastPlayAt, 기다리는 소리 목록, 재생 중인 소리 목록 또는 글 찍기 기다림을 바꾼다.
        /// </summary>
        public void Play(SoundCue cue, bool ignoreMinInterval = false, float volume = 1f)
        {
            SoundSettings.CueEntry entry = _settings.FindCue(cue);
            if (_disabled || entry == null || entry.Event.IsNull) return;
            // 글자 소리 전체 크기 적용
            if (cue == SoundCue.TextBlip) volume *= _settings.TextBlipBaseVolume;
            float now = Time.unscaledTime;
            // 독백을 한 번에 넘길 때의 글자 소리가 직전 글자 소리 간격에 막히지 않게 간격 무시 옵션 추가
            if (!ignoreMinInterval && entry.MinIntervalSeconds > 0f && _lastPlayAt.TryGetValue(cue, out float last) && now - last < entry.MinIntervalSeconds) return;
            // 같은 순간에 이 소리를 끊는 소리가 이미 났으면 내지 않도록 추가
            if (CutByRecent(cue, now)) return;
            _lastPlayAt[cue] = now;
            // 같은 순간에 먼저 난, 이 소리가 끊는 소리를 바로 멈추도록 추가
            foreach (SoundCue cut in entry.Cuts)
                if (_lastPlayAt.TryGetValue(cut, out float at) && now - at < SAME_MOMENT_SECONDS) StopNow(cut);
            CueRequested?.Invoke(cue);
            // 이 소리 뒤에 찍히는 글이 소리와 겹치지 않게 기다리도록 추가
            if (entry.TextHoldSeconds > 0f) Typewriter.HoldAll(entry.TextHoldSeconds);
            if (entry.DelaySeconds > 0f) _pending.Add(new PendingCue { Cue = cue, Event = entry.Event, PlayAt = now + entry.DelaySeconds, Volume = volume });
            else PlayNow(cue, entry.Event, volume);
        }

        // 배속별 간격으로 글자 소리를 내는 메서드 추가
        /// <summary>
        /// 배속 단계의 간격이 됐으면 글자 소리를 그 단계의 크기로 낸다.
        /// level, _lineSounding, _lineFadingUntil, 소리 설정의 간격과 크기를 사용하며, 냈거나 줄 소리 때문에 건너뛰면 true를 반환하고 _nextTextBlipAt을 바꾼다.
        /// </summary>
        public bool TryPlayTextBlip(int level)
        {
            // 대화 줄 소리가 나는 동안에는 그 소리가 묻히지 않게 글자 소리를 내지 않는다.
            float now = Time.unscaledTime;
            if (_lineSounding || now < _lineFadingUntil) return true;
            if (now < _nextTextBlipAt) return false;
            float interval = _settings.TextBlipInterval(level);
            // 프레임 오차가 쌓이지 않게 앞 시각에 간격을 더하되, 늦게 난 뒤에 두 소리가 붙지 않게 한다.
            _nextTextBlipAt = Mathf.Max(_nextTextBlipAt + interval, now + interval * 0.8f);
            Play(SoundCue.TextBlip, true, _settings.TextBlipVolume(level));
            return true;
        }

        /// <summary>
        /// 재생 중인 그 신호의 소리를 모두 끊을 때 잦아드는 시간 동안 줄여 멈추고, 아직 기다리는 그 신호도 지운다.
        /// cue와 _settings.StopFadeSeconds를 사용하며, 기다리는 소리 목록과 재생 중인 소리의 음량 변화를 바꾼다.
        /// </summary>
        public void Stop(SoundCue cue)
        {
            _pending.RemoveAll(p => p.Cue == cue);
            foreach (Voice v in _cueVoices)
                if (v.Cue == cue) FadeOut(v, _settings.StopFadeSeconds);
        }

        // 같은 순간에 끊긴 소리인지 보는 메서드 추가
        /// <summary>
        /// cue를 끊는 소리가 같은 순간(SAME_MOMENT_SECONDS 안)에 이미 났는지 본다.
        /// cue, now, 소리 설정의 끊는 칸과 _lastPlayAt을 사용하며, 이미 났으면 true를 반환한다.
        /// </summary>
        private bool CutByRecent(SoundCue cue, float now)
        {
            _settings.CollectCutters(cue, _cutters);
            foreach (SoundCue c in _cutters)
                if (_lastPlayAt.TryGetValue(c, out float at) && now - at < SAME_MOMENT_SECONDS) return true;
            return false;
        }

        // 소리를 잦아듦 없이 바로 멈추는 메서드 추가
        /// <summary>
        /// 그 신호의 기다리는 소리를 지우고 재생 중인 소리를 바로 멈춘다.
        /// cue를 사용하며, 기다리는 소리 목록과 재생 중인 소리의 음량을 바꾼다.
        /// </summary>
        public void StopNow(SoundCue cue)
        {
            _pending.RemoveAll(p => p.Cue == cue);
            foreach (Voice v in _cueVoices)
                if (v.Cue == cue) FadeOut(v, 0f);
        }

        /// <summary>
        /// 깔리는 소리를 켠다. 이미 깔려 있고 잦아드는 중이 아니면 아무것도 하지 않는다.
        /// loop와 그 설정 칸의 이벤트, 켤 때 음량이 올라오는 시간을 사용하며, 재생 중인 깔리는 소리 목록을 바꾼다.
        /// </summary>
        public void StartLoop(SoundLoop loop)
        {
            foreach (Voice v in _loopVoices)
                if (v.Loop == loop && !v.Stopping && v.Instance.isValid()) return;
            SoundSettings.LoopEntry entry = _settings.FindLoop(loop);
            if (entry == null || entry.Event.IsNull || !TryCreate(entry.Event, out EventInstance instance)) return;
            bool fade = entry.FadeInSeconds > 0f;
            Voice voice = new Voice
            {
                Instance = instance,
                Loop = loop,
                Volume = fade ? 0f : 1f,
                Target = 1f,
                Speed = fade ? 1f / entry.FadeInSeconds : 0f,
            };
            instance.setVolume(voice.Volume);
            instance.start();
            instance.release();
            _loopVoices.Add(voice);
        }

        /// <summary>
        /// 깔리는 소리를 그 소리에 정한 잦아드는 시간 동안 줄여 끈다.
        /// loop와 그 설정 칸의 잦아드는 시간을 사용하며, 그 소리의 음량 변화를 바꾼다.
        /// </summary>
        public void StopLoop(SoundLoop loop)
        {
            SoundSettings.LoopEntry entry = _settings.FindLoop(loop);
            StopLoop(loop, entry != null ? entry.FadeOutSeconds : 0f);
        }

        /// <summary>
        /// 깔리는 소리를 fadeSeconds 동안 줄여 끈다. 이미 잦아드는 중인 소리는 그대로 둔다.
        /// loop와 fadeSeconds를 사용하며, 그 소리의 음량 변화를 바꾼다.
        /// </summary>
        public void StopLoop(SoundLoop loop, float fadeSeconds)
        {
            foreach (Voice v in _loopVoices)
                if (v.Loop == loop) FadeOut(v, fadeSeconds);
        }

        /// <summary>
        /// 대사 장면 글이 화면에 뜰 때 그 장면에 정한 소리를 그 장면의 글 순서대로 낸다. 정한 소리가 없으면 아무것도 하지 않는다.
        /// 앞 대화 줄 소리가 남아 있으면 먼저 줄여 끊는다.
        /// sceneId, 지금 활성 씬 이름, 대사 장면 설정을 사용하며, Play가 바꾸는 상태와 글 찍기 기다림, 대화 줄 소리 상태(_lineCue, _lineSounding, _lineFrame, _lineShownSeen, _lineCutAt)를 바꾼다.
        /// </summary>
        public void NoteSceneLine(string sceneId)
        {
            string scene = SceneManager.GetActiveScene().name;
            if (scene == _settings.GreetingScene)
            {
                if (sceneId == EndingScript.Greet) StartGreetingMusic();
                if (sceneId == "music:fade") _greetingFadeAt = Time.unscaledTime;
                if (sceneId == "music:stop" && _greetingMusic != null) _greetingMusic.Stop();
            }
            if (!_settings.TryGetSceneLineCue(sceneId, scene, out SoundCue cue, out SoundSettings.LineTextTiming timing)) return;
            // 새 줄 소리를 내기 전에 앞 줄 소리와 그 줄의 글 기다림을 풀고, 이 줄이 뜬 프레임을 적도록 추가
            CutSceneLineSound(true);
            _lineFrame = Time.frameCount;
            _lineShownSeen = false;
            PlayWithText(cue, timing, false);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>이전 상담의 곡을 멈추고 바로 가기의 memory 여부에 맞는 곡을 처음부터 시작한다.</summary>
        internal void JumpToDaltonTrack(bool memory)
        {
            if (_memoryMusic != null) _memoryMusic.Stop();
            if (_greetingMusic != null) _greetingMusic.Stop();
            if (memory) EnterDaltonMemory();
        }
#endif

        /// <summary>설정한 첫 인사 곡을 재생기에 한 번만 연결하고 무음에서 반복 재생을 시작해 페이드 시작 시각을 기록한다.</summary>
        private void StartGreetingMusic()
        {
            if (_sceneMuted || _settings.GreetingMusic == null || (_memoryMusic != null && _memoryMusic.isPlaying)) return;
            if (_greetingMusic == null) _greetingMusic = MusicSource(_settings.GreetingMusic);
            if (_greetingMusic.isPlaying) return;
            _greetingMusic.volume = 0f;
            _musicStartedAt = Time.unscaledTime;
            _greetingFadeAt = float.PositiveInfinity;
            _greetingMusic.Play();
        }

        /// <summary>두 번째 판이 열리기 직전 설정된 기억 곡을 한 번만 시작해 교차 재생 시각을 기록한다.</summary>
        internal void EnterDaltonMemory()
        {
            if (_sceneMuted || _settings.MemoryMusic == null) return;
            if (_memoryMusic == null) _memoryMusic = MusicSource(_settings.MemoryMusic);
            if (_memoryMusic.isPlaying) return;
            _memoryMusic.volume = 0f;
            _memoryStartedAt = Time.unscaledTime;
            _memoryMusic.Play();
        }

        /// <summary>clip을 공간 효과 없이 반복할 상담 음악 재생기를 만들어 반환한다.</summary>
        private AudioSource MusicSource(AudioClip clip)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.clip = clip;
            return source;
        }

        // 대화 칸 글이 바뀌면 앞 줄 소리를 끊는 메서드 추가
        /// <summary>
        /// 대화 칸이나 상황 창의 글이 바뀐 것을 받아, 앞 대화 줄에서 낸 소리가 아직 나면 줄여 끊고 그 줄에 건 글 기다림을 푼다.
        /// 줄 소리를 낸 프레임과 그다음 프레임 안의 첫 바뀜은 그 줄이 뜬 것이라 끊지 않는다.
        /// Time.frameCount, _lineFrame, _lineShownSeen을 사용하며, 대화 줄 소리 상태, 재생 중인 소리의 음량 변화, 글 찍기 기다림을 바꾼다.
        /// </summary>
        public void NoteDialogueTextChanged()
        {
            if (Time.frameCount <= _lineFrame + 1 && !_lineShownSeen)
            {
                _lineShownSeen = true;
                return;
            }
            CutSceneLineSound(true);
        }

        // 대화 줄 소리를 줄여 끊는 메서드 추가
        /// <summary>
        /// 대화 줄에서 낸 소리가 아직 나면 소리 설정의 끊는 시간 동안 줄여 멈추고, 끊을 시각을 지운다.
        /// releaseHold가 참이면 그 줄의 소리 먼저 기다림도 풀어, 다음 글이 남은 기다림 때문에 늦게 뜨지 않게 한다.
        /// _lineSounding, _lineCue, releaseHold를 사용하며, _lineSounding, _lineCutAt, _lineFadingUntil, 재생 중인 소리의 음량 변화, 글 찍기 기다림을 바꾼다.
        /// </summary>
        private void CutSceneLineSound(bool releaseHold)
        {
            _lineCutAt = 0f;
            if (!_lineSounding) return;
            _lineSounding = false;
            // 잦아드는 동안에도 글자 소리가 겹치지 않게 한다.
            _lineFadingUntil = Time.unscaledTime + _settings.StopFadeSeconds;
            Stop(_lineCue);
            if (releaseHold) Typewriter.ReleaseHold();
        }

        // 시작 독백 줄 소리를 내는 메서드 추가
        /// <summary>
        /// 시작 독백의 한 줄이 뜰 때 그 줄에 정한 소리를 그 줄의 글 순서대로 낸다. 정한 소리가 없으면 아무것도 하지 않는다.
        /// lineIndex, 지금 활성 씬 이름, 시작 독백 설정을 사용하며, Play가 바꾸는 상태와 글 찍기 기다림을 바꾼다.
        /// </summary>
        public void NoteMonologueLine(int lineIndex)
        {
            if (_settings.TryGetMonologueLineCue(lineIndex, SceneManager.GetActiveScene().name, out SoundCue cue, out SoundSettings.LineTextTiming timing)) PlayWithText(cue, timing, true);
        }

        /// <summary>
        /// 대사 CSV에 직접 지정된 시작 독백 효과음을 낸다. SoundSettings에 같은 신호의 글 순서 설정이 있으면 그대로 따른다.
        /// cue와 지금 활성 씬 이름을 사용하며, Play가 바꾸는 상태와 글 찍기 기다림을 바꾼다.
        /// </summary>
        public void NoteMonologueCue(SoundCue cue)
        {
            if (_settings.TryGetMonologueCueTiming(cue, SceneManager.GetActiveScene().name, out SoundSettings.LineTextTiming timing))
                PlayWithText(cue, timing, true);
            else
                PlayLineSound(cue, true, 0f);
        }

        // 독백 줄 소리가 나는 동안 넘김을 막도록 묻는 프로퍼티 추가
        public bool MonologueLineSoundPlaying => Time.unscaledTime < _monologueSoundUntil;

        // 장면 소리를 글 순서에 맞춰 내는 메서드 추가
        /// <summary>
        /// 장면 소리를 글 순서 설정대로 낸다. 소리 먼저면 소리를 내고 글을 기다리게 하고, 글 중간이면 글이 정한 조각까지 찍힌 순간 소리를 내고 글을 기다리게 한다.
        /// cue, timing, monologue(시작 독백 줄인지)를 사용하며, Play가 바꾸는 상태와 글 찍기 기다림, 독백이면 _monologueSoundUntil을 바꾼다.
        /// </summary>
        private void PlayWithText(SoundCue cue, SoundSettings.LineTextTiming timing, bool monologue)
        {
            // 대화 줄은 글이 (다시) 뜨는 순간 남은 소리를 끊도록 그 시간을 넘긴다. 독백은 소리를 끝까지 둔다.
            float cutAfter = monologue ? 0f : timing.SoundCutSeconds;
            switch (timing.Order)
            {
                case SoundSettings.LineTextOrder.SoundFirst:
                    PlayLineSound(cue, monologue, cutAfter);
                    Typewriter.HoldAll(timing.TextWaitSeconds);
                    break;
                case SoundSettings.LineTextOrder.PauseInText:
                    Typewriter.PauseAfter(timing.PauseAfter, timing.TextWaitSeconds, () => PlayLineSound(cue, monologue, cutAfter));
                    break;
                default:
                    PlayLineSound(cue, monologue, 0f);
                    break;
            }
        }

        // 독백 줄 소리가 끝나는 시각을 적는 메서드 추가
        /// <summary>
        /// 줄에 붙은 소리를 내고, 시작 독백 줄이면 그 소리가 끝나는 실제 시각을 적는다. 대화 줄이면 그 소리를 다음 줄에서 끊을 소리로 적고, cutAfter가 있으면 그 시간 뒤에 끊는다.
        /// cue, monologue, cutAfter(소리를 낸 순간부터 끊기까지 초, 0이면 시간으로 끊지 않음)를 사용하며, Play가 바꾸는 상태와 독백이면 _monologueSoundUntil, 대화 줄이면 _lineCue, _lineSounding, _lineCutAt을 바꾼다.
        /// </summary>
        private void PlayLineSound(SoundCue cue, bool monologue, float cutAfter)
        {
            Play(cue);
            if (monologue)
            {
                _monologueSoundUntil = Mathf.Max(_monologueSoundUntil, Time.unscaledTime + CueSeconds(cue));
                return;
            }
            // 대화 줄 소리를 다음 줄로 넘어갈 때와 글이 뜰 때 끊을 수 있게 적도록 추가
            _lineCue = cue;
            // 낼 소리가 없으면 글자 소리를 막지 않음
            SoundSettings.CueEntry entry = _settings.FindCue(cue);
            _lineSounding = !_disabled && entry != null && !entry.Event.IsNull;
            _lineCutAt = cutAfter > 0f ? Time.unscaledTime + cutAfter : 0f;
        }

        // 소리 길이를 FMOD 이벤트에서 읽는 메서드 추가
        /// <summary>
        /// 소리를 내라고 한 순간부터 그 소리가 끝날 때까지의 시간을 구한다. 기다림과 FMOD 이벤트 길이를 더한다.
        /// cue와 그 설정 칸을 사용하며, 초를 반환한다. 이벤트를 찾지 못하면 0을 반환한다.
        /// </summary>
        private float CueSeconds(SoundCue cue)
        {
            SoundSettings.CueEntry entry = _settings.FindCue(cue);
            if (_disabled || entry == null || entry.Event.IsNull) return 0f;
            try
            {
                RuntimeManager.GetEventDescription(entry.Event).getLength(out int lengthMs);
                return entry.DelaySeconds + Mathf.Max(0, lengthMs) / 1000f;
            }
            catch (EventNotFoundException)
            {
                return 0f;
            }
            catch (SystemNotInitializedException)
            {
                return 0f;
            }
        }

        /// <summary>
        /// 새 씬이 불러와지면 기다리던 소리를 지우고 새 씬의 소리 설정을 적용한다. 덧붙여 불러온 씬은 무시한다.
        /// scene과 mode, 깔리는 소리 설정을 사용하며, _sceneHandle, 기다리는 소리 목록, 재생 중인 깔리는 소리를 바꾼다.
        /// </summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || scene.handle == _sceneHandle) return;
            _sceneHandle = scene.handle;
            // 앞 씬에서 기다리던 한 번 나는 소리는 새 씬에서 나지 않게 지운다.
            _pending.Clear();
            StartSceneLoops(scene.name);
        }

        /// <summary>
        /// sceneName으로 무음 여부를 갱신한다. 무음이면 이전 소리를 모두 끄고, 그 외에는 이전 배경음을 줄이며 새 소리를 깐다.
        /// </summary>
        private void StartSceneLoops(string sceneName)
        {
            _sceneMuted = _settings.IsSilentScene(sceneName);
            bool sameConsultation = (sceneName == _settings.ConsultationEyeScene && SceneTransition.ArrivedIntoMaze)
                || (sceneName == _settings.GreetingScene && SceneTransition.ReturningToDesk);
            if (_greetingMusic != null && (_sceneMuted || !sameConsultation)) _greetingMusic.Stop();
            if (_memoryMusic != null && (_sceneMuted || !sameConsultation)) _memoryMusic.Stop();
            if (_sceneMuted)
            {
                StopImmediately(_cueVoices);
                StopImmediately(_loopVoices);
                return;
            }

            foreach (Voice v in _loopVoices)
            {
                SoundSettings.LoopEntry entry = _settings.FindLoop(v.Loop);
                FadeOut(v, entry != null ? entry.FadeOutSeconds : 0f);
            }
            foreach (SoundLoop loop in _settings.SceneLoopsOf(sceneName)) StartLoop(loop);
        }

        /// <summary>
        /// voices에 남은 재생 인스턴스를 즉시 멈추고 목록을 비운다.
        /// </summary>
        private static void StopImmediately(List<Voice> voices)
        {
            foreach (Voice voice in voices)
                if (voice.Instance.isValid()) voice.Instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            voices.Clear();
        }

        /// <summary>
        /// 한 번 나는 소리를 volume 배율로 바로 만들어 시작하고 놓아준다. 끝나면 FMOD가 지운다.
        /// cue, eventRef, volume을 사용하며, 재생 중인 소리 목록을 바꾼다.
        /// </summary>
        private void PlayNow(SoundCue cue, EventReference eventRef, float volume)
        {
            if (!TryCreate(eventRef, out EventInstance instance)) return;
            // 음량 배율을 시작 전에 걸고, 끊을 때 잦아드는 시작 음량도 같은 값으로 둔다.
            instance.setVolume(volume);
            instance.start();
            instance.release();
            _cueVoices.Add(new Voice { Instance = instance, Cue = cue, Volume = volume, Target = volume });
        }

        /// <summary>
        /// FMOD 이벤트의 재생 인스턴스를 만든다. 이벤트를 찾지 못하면 이벤트마다 한 번 알리고, FMOD가 시작되지 않았으면 한 번 알린 뒤 소리를 끈다.
        /// eventRef를 사용하며, 만들었으면 true와 인스턴스를 반환하고, 실패하면 _warned나 _disabled를 바꾼다.
        /// </summary>
        private bool TryCreate(EventReference eventRef, out EventInstance instance)
        {
            instance = default;
            if (_disabled || _sceneMuted) return false;
            try
            {
                instance = RuntimeManager.CreateInstance(eventRef);
                return instance.isValid();
            }
            catch (EventNotFoundException)
            {
                if (_warned.Add(eventRef.ToString())) Debug.LogWarning($"[소리] FMOD 이벤트를 찾지 못해 소리를 내지 않는다: {eventRef}", _settings);
                return false;
            }
            catch (SystemNotInitializedException e)
            {
                _disabled = true;
                Debug.LogWarning($"[소리] FMOD를 시작하지 못해 소리를 내지 않는다: {e.Message}", _settings);
                return false;
            }
        }

        /// <summary>
        /// 소리를 seconds 동안 음량 0까지 줄이도록 정한다. 0초면 다음 프레임에 바로 멈춘다. 이미 잦아드는 중이면 그대로 둔다.
        /// v와 seconds를 사용하며, v의 잦아듦 표시, 목표 음량, 음량 변화 빠르기를 바꾼다.
        /// </summary>
        private static void FadeOut(Voice v, float seconds)
        {
            if (v.Stopping) return;
            v.Stopping = true;
            v.Target = 0f;
            if (seconds > 0f) v.Speed = Mathf.Max(v.Volume, 0.001f) / seconds;
            else v.Volume = 0f;
        }

        /// <summary>
        /// 소리들의 음량을 목표 쪽으로 한 프레임 옮긴다. 끝난 소리와 다 잦아든 소리는 멈추고 목록에서 뺀다.
        /// voices와 dt(실제 시간)를 사용하며, 각 소리의 음량과 목록을 바꾼다.
        /// </summary>
        private static void TickVoices(List<Voice> voices, float dt)
        {
            for (int i = voices.Count - 1; i >= 0; i--)
            {
                Voice v = voices[i];
                if (!v.Instance.isValid())
                {
                    voices.RemoveAt(i);
                    continue;
                }
                if (v.Speed > 0f && v.Volume != v.Target)
                {
                    v.Volume = Mathf.MoveTowards(v.Volume, v.Target, v.Speed * dt);
                    v.Instance.setVolume(v.Volume);
                }
                if (!v.Stopping || v.Volume > 0f) continue;
                v.Instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
                voices.RemoveAt(i);
            }
        }
    }
}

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
            /// <summary>연출 소리 상자가 건 소리인지</summary>
            public bool Box;
            /// <summary>편집기 미리보기 소리인지. 미리보기 소리는 편집기 멈춤에도 멈추지 않는다</summary>
            public bool Preview;
            /// <summary>계속 깔리는 소리인지(코드가 깐 소리, 상자가 건 음악과 환경음)</summary>
            public bool Looping;
            /// <summary>음악(BGM)인지. 대사 동안 줄이기와 나중에 건 음악이 이기는 데 쓴다</summary>
            public bool Music;
            public FMOD.GUID Event;
            /// <summary>상자가 정한 음량 배율</summary>
            public float Base = 1f;
            /// <summary>씬이 바뀌거나 Reset이 자기 시간으로 끌 때 잦아드는 시간</summary>
            public float StopFade;
            /// <summary>마지막으로 FMOD에 넣은 음량. 바뀔 때만 다시 넣는다</summary>
            public float Applied = -1f;
            /// <summary>상자 음악이 이기는 동안 코드가 깐 음악을 가리는 배율과 그 목표, 초당 변화. 상자 음악이 꺼지면 다시 1로 돌아온다</summary>
            public float Hide = 1f;
            public float HideTarget = 1f;
            public float HideSpeed;
            /// <summary>게임이 깔리는 소리를 줄여 두는 동안 곱하는 배율과 그 목표, 초당 변화. 되돌리면 다시 1로 간다</summary>
            public float Dim = 1f;
            public float DimTarget = 1f;
            public float DimSpeed;
            /// <summary>돌아가는 기계의 지금 빠르기에 맞춘 음량 배율</summary>
            public float Drive = 1f;
            /// <summary>마지막으로 이 소리를 바꾼 상자 일이 이미 지난 초. 다음 프레임에 그만큼 음량 변화를 앞당기고, 같은 틀의 뒤 일은 그 시각까지만 따라잡는다</summary>
            public float CatchUp;
            /// <summary>다음 한 번의 진행에서 CatchUp을 앞당기지 않고 남겨 둘지. 미리보기를 뒤 시점부터 시작할 때 다음 틀에 칠 상자 일이 그 시각의 상태부터 시작하게 한다</summary>
            public bool HoldCatchUp;
            /// <summary>지금 음량을 정한 상자. 미리보기 중 음량 칸을 바꾸면 그 상자가 건 소리만 바꾼다</summary>
            public object Owner;
            /// <summary>상자의 끄기로 소리만 꺼 둔 코드 소리인지. 효과 없애기로는 돌아오지 않고, 그 상자보다 앞 줄로 장면 가기를 하거나 코드가 다시 켜면 돌아온다</summary>
            public bool Silenced;
            // 상자 소리가 따르는 소리 설정 신호와, 깔리는 소리 번호가 정해졌는지 표시 추가
            /// <summary>상자 효과음이 Cue 신호의 소리 설정 규칙을 따르는지. 그 신호를 끊는 일이 이 소리도 끊는다</summary>
            public bool Ruled;
            /// <summary>Loop가 정해진 깔리는 소리인지. 상자가 씬 기본 소리로 깐 소리는 같은 이벤트의 깔리는 소리 칸이 있을 때만 정해진다</summary>
            public bool HasLoop;
        }

        // 줄 소리 자리에 붙잡아 둔 상자 소리 추가
        /// <summary>내기 전에 붙잡아 둔 상자 효과음 하나</summary>
        private struct HeldSound
        {
            public EventReference Event;
            public float Volume;
            public float Pitch;
            public object Owner;
            public bool Ruled;
            public SoundCue Cue;
        }

        /// <summary>기다렸다가 낼 한 번 나는 소리</summary>
        /// <summary>같은 신호가 연달아 나기 시작한 시각과 마지막으로 난 시각.</summary>
        private struct RepeatRun
        {
            public float StartedAt;
            public float LastAt;
        }

        private struct PendingCue
        {
            public SoundCue Cue;
            public EventReference Event;
            public float PlayAt;
            // 소리마다 다른 세기로 내도록 음량 배율 추가
            public float Volume;
            // 기다렸다 나는 소리도 정해 둔 음높이로 내도록 음높이 추가
            public float Pitch;
        }

        private SoundSettings _settings;
        // 시작 소리를 깐 씬. 같은 씬의 불러오기 알림은 다시 처리하지 않는다.
        private int _sceneHandle;
        private readonly List<Voice> _cueVoices = new List<Voice>();
        private readonly List<Voice> _loopVoices = new List<Voice>();
        // 연출 소리 상자가 건 소리와 미리보기 소리. 미리보기 때 이어 들려주는 깔리는 소리의 복사본도 여기 둔다.
        private readonly List<Voice> _boxVoices = new List<Voice>();
        private readonly List<Voice> _side = new List<Voice>();
        private const float PREVIEW_STOP_FADE_SECONDS = 0.1f;
        private const float BOX_SFX_STOP_FADE_SECONDS = 0.1f;
        private const float MUTE_SECONDS = 0.15f;
        // 대사 동안 음악 줄이기의 음악 음량 배율. 게임 쪽과 미리보기 쪽을 따로 둔다.
        private float _duckGame = 1f;
        private float _duckPreview = 1f;
        // 미리보기가 깔리는 소리를 이어 들려주는 동안 게임 쪽 깔리는 소리를 가리는 배율과 그 목표
        private float _mute = 1f;
        private float _muteTarget = 1f;
        // 게임이 깔리는 소리를 줄여 둔 단계. 그동안 새로 까는 소리도 그 단계의 음량으로 시작한다.
        private LoopDim _dim;
        // 어두워지는 장면에서 깔리는 소리 전체에 곱하는 배율과 그 목표, 초당 변화
        private float _hush = 1f;
        private float _hushTarget = 1f;
        private float _hushSpeed;
        // 이벤트가 음악인지 경로로 판정한 기록
        private readonly Dictionary<string, bool> _musicEvents = new Dictionary<string, bool>();
        // 한 누름에 함께 난 것으로 보는 시간 추가
        private const float SAME_MOMENT_SECONDS = 0.1f;

        // 여백 그림 연출이 소리와 같은 순간에 시작하도록 소리 요청 알림 추가
        public static event Action<SoundCue> CueRequested;

        private readonly List<PendingCue> _pending = new List<PendingCue>();
        private readonly Dictionary<SoundCue, float> _lastPlayAt = new Dictionary<SoundCue, float>();
        // 연달아 나는 신호를 점점 작게 내려고 신호마다 이어진 구간을 적어 둔다.
        private readonly Dictionary<SoundCue, RepeatRun> _repeats = new Dictionary<SoundCue, RepeatRun>();
        // 여러 벌을 이어 붙인 소리가 다음에 시작할 자리의 순서
        private readonly Dictionary<SoundCue, int> _nextStart = new Dictionary<SoundCue, int>();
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
        // 상자가 낸 대화 줄 소리. 같은 신호를 쓰는 다음 줄 소리를 끊지 않도록 신호 대신 이 소리를 끊는다.
        private Voice _lineVoice;
        // 줄 소리 자리: 대사 장면이나 시작 독백 줄이 뜨면 열고, 같은 신호 규칙을 따르는 상자 소리가 오면 그 줄 소리로 다룬다.
        private bool _slotOpen;
        private int _slotSerial;
        private SoundCue _slotCue;
        private SoundSettings.LineTextTiming _slotTiming;
        private bool _slotMonologue;
        private bool _slotTaken;
        private bool _slotPauseReached;
        private bool _slotHasHeld;
        private HeldSound _slotHeld;
        // 찾지 못했다고 이미 알린 이벤트
        private readonly HashSet<string> _warned = new HashSet<string>();
        // FMOD를 시작하지 못했으면 더는 부르지 않는다.
        private bool _disabled;

        void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            PauseClock.Changed += OnPauseChanged;
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            PauseClock.Changed -= OnPauseChanged;
        }

        void Update()
        {
            // 기다림과 끊을 시각은 편집기 멈춤 동안 서는 시계로 센다.
            float now = PauseClock.Now;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                PendingCue p = _pending[i];
                if (now < p.PlayAt) continue;
                _pending.RemoveAt(i);
                PlayNow(p.Cue, p.Event, p.Volume, p.Pitch);
            }
            // 소리 먼저나 글 중간 멈춤인 대화 줄은 글이 뜨는 순간 남은 줄 소리를 줄여 끊도록 추가
            if (_lineCutAt > 0f && now >= _lineCutAt) CutSceneLineSound(false);
            float realDt = Time.unscaledDeltaTime;
            _mute = Mathf.MoveTowards(_mute, _muteTarget, realDt / MUTE_SECONDS);
            _hush = Mathf.MoveTowards(_hush, _hushTarget, _hushSpeed * PauseClock.DeltaTime);
            TickVoices(_cueVoices, PauseClock.DeltaTime, realDt);
            TickVoices(_loopVoices, PauseClock.DeltaTime, realDt);
            TickVoices(_boxVoices, PauseClock.DeltaTime, realDt);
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
        /// 설정 칸에 연달아 나는 소리 값이 있으면 이어지는 동안 점점 작게, 빠르게 이어지면 부드러운 이벤트로 내고 음높이를 조금씩 바꾼다.
        /// cue, ignoreMinInterval, volume과 그 설정 칸을 사용하며, _lastPlayAt, _repeats, 기다리는 소리 목록, 재생 중인 소리 목록 또는 글 찍기 기다림을 바꾼다.
        /// </summary>
        public void Play(SoundCue cue, bool ignoreMinInterval = false, float volume = 1f)
        {
            SoundSettings.CueEntry entry = _settings.FindCue(cue);
            if (_disabled || entry == null || entry.Event.IsNull) return;
            // 글자 소리 전체 크기 적용
            if (cue == SoundCue.TextBlip) volume *= _settings.TextBlipBaseVolume;
            // 소리끼리 크기를 맞춘 설정 칸의 음량 배율을 곱한다.
            volume *= entry.Volume;
            // 규칙 판정을 상자 효과음과 같은 곳에서 하도록 PassCueRules로 옮김
            if (!PassCueRules(cue, entry, ignoreMinInterval)) return;
            // 편집기 멈춤 동안에는 한 번 나는 소리를 내지 않는다. 멈춘 채 만들어 두면 풀 때 한꺼번에 난다.
            if (PauseClock.Paused) return;
            // 멈춤과 최소 간격을 통과한 소리만 연달아 난 것으로 센다.
            EventReference eventRef = RepeatEvent(cue, entry, ref volume);
            float pitch = entry.PitchSpread > 0f ? 1f + UnityEngine.Random.Range(-entry.PitchSpread, entry.PitchSpread) : 1f;
            if (entry.DelaySeconds > 0f) _pending.Add(new PendingCue { Cue = cue, Event = eventRef, PlayAt = PauseClock.Now + entry.DelaySeconds, Volume = volume, Pitch = pitch });
            else PlayNow(cue, eventRef, volume, pitch);
        }

        /// <summary>
        /// 같은 신호가 연달아 날 때 낼 이벤트와 음량을 정한다. 설정 칸의 연달아 본 시간 안에 다시 나면 이어진 것으로 보고,
        /// 이어지기 시작한 뒤 흐른 시간만큼 음량을 가장 작은 배율까지 줄이며, 앞 소리와의 간격이 부드러운 소리 간격보다 짧으면 부드러운 이벤트를 고른다.
        /// cue, entry(그 신호의 설정 칸), volume을 사용하며, 낼 이벤트를 반환하고 volume과 _repeats를 바꾼다.
        /// </summary>
        private EventReference RepeatEvent(SoundCue cue, SoundSettings.CueEntry entry, ref float volume)
        {
            if (entry.RepeatWindowSeconds <= 0f) return entry.Event;
            float now = PauseClock.Now;
            bool running = _repeats.TryGetValue(cue, out RepeatRun run) && now - run.LastAt < entry.RepeatWindowSeconds;
            float gap = running ? now - run.LastAt : float.MaxValue;
            // 쉬었다 다시 나면 처음 크기에서 새로 시작한다.
            if (!running) run.StartedAt = now;
            run.LastAt = now;
            _repeats[cue] = run;
            float faded = entry.RepeatFadeSeconds > 0f ? Mathf.Clamp01((now - run.StartedAt) / entry.RepeatFadeSeconds) : (running ? 1f : 0f);
            volume *= Mathf.Lerp(1f, entry.RepeatFloor, faded);
            return gap < entry.SoftGapSeconds && !entry.SoftEvent.IsNull ? entry.SoftEvent : entry.Event;
        }

        // 신호 규칙을 소리 설정 소리와 상자 효과음이 함께 쓰도록 메서드 추가
        /// <summary>
        /// 신호의 소리 설정 규칙을 거친다. 최소 간격 안에 다시 왔거나 같은 순간에 이 소리를 끊는 소리가 났으면 막는다.
        /// 통과하면 이 신호를 낸 시각을 적고, 같은 순간에 먼저 난 이 소리가 끊는 소리를 멈추고, 소리 요청을 알리고, 뒤 글 기다림을 건다.
        /// cue, entry(그 신호의 설정 칸), ignoreMinInterval을 사용하며, 통과하면 true를 반환하고 _lastPlayAt, 재생 중인 소리, 글 찍기 기다림을 바꾼다.
        /// </summary>
        private bool PassCueRules(SoundCue cue, SoundSettings.CueEntry entry, bool ignoreMinInterval)
        {
            float now = PauseClock.Now;
            // 독백을 한 번에 넘길 때의 글자 소리가 직전 글자 소리 간격에 막히지 않게 간격 무시 옵션 추가
            if (!ignoreMinInterval && entry.MinIntervalSeconds > 0f && _lastPlayAt.TryGetValue(cue, out float last) && now - last < entry.MinIntervalSeconds) return false;
            // 같은 순간에 이 소리를 끊는 소리가 이미 났으면 내지 않도록 추가
            if (CutByRecent(cue, now)) return false;
            _lastPlayAt[cue] = now;
            // 같은 순간에 먼저 난, 이 소리가 끊는 소리를 바로 멈추도록 추가
            foreach (SoundCue cut in entry.Cuts)
                if (_lastPlayAt.TryGetValue(cut, out float at) && now - at < SAME_MOMENT_SECONDS) StopNow(cut);
            CueRequested?.Invoke(cue);
            // 이 소리 뒤에 찍히는 글이 소리와 겹치지 않게 기다리도록 추가
            if (entry.TextHoldSeconds > 0f) Typewriter.HoldAll(entry.TextHoldSeconds);
            return true;
        }

        // 배속별 간격으로 글자 소리를 내는 메서드 추가
        /// <summary>
        /// 배속 단계의 간격이 됐으면 글자 소리를 그 단계의 크기로 낸다.
        /// level, _lineSounding, _lineFadingUntil, 소리 설정의 간격과 크기를 사용하며, 냈거나 줄 소리 때문에 건너뛰면 true를 반환하고 _nextTextBlipAt을 바꾼다.
        /// </summary>
        public bool TryPlayTextBlip(int level)
        {
            // 대화 줄 소리가 나는 동안에는 그 소리가 묻히지 않게 글자 소리를 내지 않는다.
            float now = PauseClock.Now;
            if (_lineSounding || now < _lineFadingUntil) return true;
            if (now < _nextTextBlipAt) return false;
            float interval = _settings.TextBlipInterval(level);
            // 프레임 오차가 쌓이지 않게 앞 시각에 간격을 더하되, 늦게 난 뒤에 두 소리가 붙지 않게 한다.
            _nextTextBlipAt = Mathf.Max(_nextTextBlipAt + interval, now + interval * 0.8f);
            Play(SoundCue.TextBlip, true, _settings.TextBlipVolume(level));
            return true;
        }

        /// <summary>
        /// 재생 중인 그 신호의 소리를 모두 끊을 때 잦아드는 시간 동안 줄여 멈추고, 아직 기다리는 그 신호도 지운다. 그 신호 규칙을 따르는 게임 쪽 상자 효과음도 끊는다.
        /// cue와 _settings.StopFadeSeconds를 사용하며, 기다리는 소리 목록과 재생 중인 소리의 음량 변화를 바꾼다.
        /// </summary>
        public void Stop(SoundCue cue)
        {
            _pending.RemoveAll(p => p.Cue == cue);
            foreach (Voice v in _cueVoices)
                if (v.Cue == cue) FadeOut(v, _settings.StopFadeSeconds);
            // 신호 규칙을 따르는 상자 효과음도 같은 신호로 끊도록 추가
            foreach (Voice v in _boxVoices)
                if (v.Ruled && !v.Preview && v.Cue == cue) FadeOut(v, _settings.StopFadeSeconds);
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
        /// 그 신호의 기다리는 소리를 지우고 재생 중인 소리를 바로 멈춘다. 그 신호 규칙을 따르는 게임 쪽 상자 효과음도 멈춘다.
        /// cue를 사용하며, 기다리는 소리 목록과 재생 중인 소리의 음량을 바꾼다.
        /// </summary>
        public void StopNow(SoundCue cue)
        {
            _pending.RemoveAll(p => p.Cue == cue);
            foreach (Voice v in _cueVoices)
                if (v.Cue == cue) FadeOut(v, 0f);
            // 신호 규칙을 따르는 상자 효과음도 같은 신호로 멈추도록 추가
            foreach (Voice v in _boxVoices)
                if (v.Ruled && !v.Preview && v.Cue == cue) FadeOut(v, 0f);
        }

        /// <summary>
        /// 깔리는 소리를 켠다. 이미 깔려 있고 잦아드는 중이 아니면 아무것도 하지 않는다. 음량을 0으로 둔 소리는 켜지 않는다.
        /// loop와 그 설정 칸의 이벤트, 켤 때 음량이 올라오는 시간을 사용하며, 재생 중인 깔리는 소리 목록을 바꾼다.
        /// </summary>
        public void StartLoop(SoundLoop loop)
        {
            foreach (Voice v in _loopVoices)
            {
                // 상자가 씬 기본 소리로 깐 소리 중 깔리는 소리 번호가 없는 것은 건너뛰도록 HasLoop 확인 추가
                if (!v.HasLoop || v.Loop != loop || v.Stopping || !v.Instance.isValid()) continue;
                if (!v.Silenced) return;
                // 상자가 소리만 꺼 둔 소리를 코드가 다시 켜면, 꺼 두기 전처럼 새로 깔아 처음부터 들리게 한다.
                FadeOut(v, 0f);
            }
            SoundSettings.LoopEntry entry = _settings.FindLoop(loop);
            // 음량을 0으로 둔 깔리는 소리는 꺼 둔 것으로 보고 만들지 않는다.
            if (entry == null || entry.Event.IsNull || entry.Volume <= 0f || !TryCreate(entry.Event, out EventInstance instance)) return;
            bool fade = entry.FadeInSeconds > 0f;
            float dim = entry.LevelAt(_dim);
            Voice voice = new Voice
            {
                Instance = instance,
                Loop = loop,
                HasLoop = true,
                Base = entry.Volume,
                Dim = dim,
                DimTarget = dim,
                Volume = fade ? 0f : 1f,
                Target = 1f,
                Speed = fade ? 1f / entry.FadeInSeconds : 0f,
                Looping = true,
                Music = IsMusic(entry.Event),
                Event = entry.Event.Guid,
                StopFade = entry.FadeOutSeconds,
            };
            // 설정 칸의 음량 배율과 줄임 배율을 첫 소리부터 건다.
            voice.Applied = voice.Volume * voice.Base * GainFactor(voice);
            instance.setVolume(voice.Applied);
            instance.start();
            instance.release();
            if (PauseClock.Paused) instance.setPaused(true);
            _loopVoices.Add(voice);
            // 코드가 음악을 깔면 나중에 건 쪽이 이기도록 상자가 건 음악을 자기 시간으로 줄여 끄고, 가려 둔 코드 음악도 다시 들리게 한다.
            if (!voice.Music) return;
            foreach (Voice v in _boxVoices)
                if (!v.Preview && v.Music) FadeOut(v, v.StopFade);
            foreach (Voice v in _loopVoices)
                if (v.Music) ReleaseCodeVoice(v, entry.FadeInSeconds);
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
                if (v.HasLoop && v.Loop == loop) FadeOut(v, fadeSeconds);
        }

        /// <summary>
        /// 깔리는 소리의 크기와 높낮이를 기계의 지금 빠르기에 맞춘다. 꺼져 있으면 켜고, level이 0이면 그 소리에 정한 시간 동안 줄여 끈다.
        /// loop, level(음량 배율 0~1), pitch(높낮이 배율)를 사용하며, 깔리는 소리 목록과 그 소리의 음량 배율, 높낮이를 바꾼다.
        /// </summary>
        public void DriveLoop(SoundLoop loop, float level, float pitch)
        {
            if (level <= 0f)
            {
                StopLoop(loop);
                return;
            }
            StartLoop(loop);
            foreach (Voice v in _loopVoices)
            {
                if (!v.HasLoop || v.Loop != loop || v.Stopping) continue;
                v.Drive = level;
                // 막 켠 소리가 제 크기로 튀지 않도록 음량을 바로 넣는다.
                v.Applied = v.Volume * v.Base * GainFactor(v);
                v.Instance.setVolume(v.Applied);
                v.Instance.setPitch(pitch);
            }
        }

        /// <summary>
        /// 코드가 깐 깔리는 소리를 줄여 두는 단계에 맞는 각자의 배율로 줄이거나 원래 음량으로 되돌린다. 단계가 그대로면 아무것도 하지 않고, 잦아드는 중인 소리는 그대로 둔다.
        /// dim과 소리 설정의 단계별 배율, 바뀌는 시간을 사용하며, _dim과 각 소리의 줄임 배율 목표, 초당 변화를 바꾼다.
        /// </summary>
        public void SetLoopDim(LoopDim dim)
        {
            if (_dim == dim) return;
            _dim = dim;
            float seconds = _settings.DimFadeSeconds;
            foreach (Voice v in _loopVoices)
            {
                if (!v.HasLoop || v.Stopping) continue;
                SoundSettings.LoopEntry entry = _settings.FindLoop(v.Loop);
                v.DimTarget = entry != null ? entry.LevelAt(dim) : 1f;
                if (seconds > 0f) v.DimSpeed = Mathf.Abs(v.DimTarget - v.Dim) / seconds;
                else v.Dim = v.DimTarget;
            }
        }

        /// <summary>
        /// 코드가 깐 깔리는 소리 전체를 level 배율까지 seconds초 동안 가라앉히거나 되돌린다. 이미 그 배율로 가는 중이면 아무것도 하지 않는다.
        /// level과 seconds를 사용하며, _hush와 그 목표, 초당 변화를 바꾼다.
        /// </summary>
        public void HushLoops(float level, float seconds)
        {
            level = Mathf.Clamp01(level);
            if (_hushTarget == level) return;
            _hushTarget = level;
            if (seconds > 0f) _hushSpeed = Mathf.Abs(level - _hush) / seconds;
            else _hush = level;
        }

        /// <summary>
        /// 대사 장면 글이 화면에 뜰 때 그 장면에 정한 소리를 그 장면의 글 순서대로 낸다. 정한 소리가 없으면 아무것도 하지 않는다.
        /// 앞 대화 줄 소리가 남아 있으면 먼저 줄여 끊는다.
        /// 소리를 연출 상자가 내게 정한 장면이면 소리는 내지 않고 줄 소리 자리를 연다.
        /// sceneId, 지금 활성 씬 이름, 대사 장면 설정을 사용하며, Play가 바꾸는 상태와 글 찍기 기다림, 대화 줄 소리 상태(_lineCue, _lineSounding, _lineFrame, _lineShownSeen, _lineCutAt)와 줄 소리 자리를 바꾼다.
        /// </summary>
        public void NoteSceneLine(string sceneId)
        {
            if (!_settings.TryGetSceneLineCue(sceneId, SceneManager.GetActiveScene().name, out SoundCue cue, out SoundSettings.LineTextTiming timing)) return;
            // 새 줄 소리를 내기 전에 앞 줄 소리와 그 줄의 글 기다림을 풀고, 이 줄이 뜬 프레임을 적도록 추가
            CutSceneLineSound(true);
            _lineFrame = Time.frameCount;
            _lineShownSeen = false;
            // 소리를 상자가 내는 장면은 줄 소리 자리만 열도록 추가
            if (timing.SoundFromBox) OpenLineSlot(cue, timing, false);
            else PlayWithText(cue, timing, false);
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
        /// 대화 줄에서 낸 소리가 아직 나면 소리 설정의 끊는 시간 동안 줄여 멈추고, 끊을 시각을 지운다. 열린 줄 소리 자리도 닫는다.
        /// releaseHold가 참이면 그 줄의 소리 먼저 기다림도 풀어, 다음 글이 남은 기다림 때문에 늦게 뜨지 않게 한다.
        /// _lineSounding, _lineCue, _lineVoice, releaseHold를 사용하며, _lineSounding, _lineCutAt, _lineFadingUntil, _lineVoice, 줄 소리 자리, 재생 중인 소리의 음량 변화, 글 찍기 기다림을 바꾼다.
        /// </summary>
        private void CutSceneLineSound(bool releaseHold)
        {
            _lineCutAt = 0f;
            // 다음 글이 뜨거나 끊는 시각이 지나면 그 줄의 소리 자리도 닫도록 추가
            CloseLineSlot();
            if (!_lineSounding) return;
            _lineSounding = false;
            // 잦아드는 동안에도 글자 소리가 겹치지 않게 한다.
            _lineFadingUntil = PauseClock.Now + _settings.StopFadeSeconds;
            // 상자가 낸 줄 소리는 그 소리만 끊도록 추가
            if (_lineVoice != null) FadeOut(_lineVoice, _settings.StopFadeSeconds);
            else Stop(_lineCue);
            _lineVoice = null;
            if (releaseHold) Typewriter.ReleaseHold();
        }

        // 줄 소리 자리를 여는 메서드 추가
        /// <summary>
        /// 대사 장면이나 시작 독백 줄이 뜰 때 소리는 내지 않고 그 줄의 소리 자리를 연다. 소리 먼저면 글을 지금처럼 기다리게 하고, 글 중간 멈춤이면 글이 정한 조각에서 멈추게 한다.
        /// 같은 신호 규칙을 따르는 상자 효과음이 오면 PlayBoxSound가 이 자리의 줄 소리로 낸다. 독백이면 소리 설정의 그 신호 길이만큼 넘김을 먼저 막는다.
        /// cue, timing, monologue를 사용하며, 줄 소리 자리, 글 찍기 기다림, _monologueSoundUntil을 바꾼다.
        /// </summary>
        private void OpenLineSlot(SoundCue cue, SoundSettings.LineTextTiming timing, bool monologue)
        {
            CloseLineSlot();
            _slotOpen = true;
            int serial = ++_slotSerial;
            _slotCue = cue;
            _slotTiming = timing;
            _slotMonologue = monologue;
            _slotTaken = false;
            _slotPauseReached = false;
            if (timing.Order == SoundSettings.LineTextOrder.PauseInText)
            {
                Typewriter.PauseAfter(timing.PauseAfter, timing.TextWaitSeconds, () => OnSlotPauseReached(serial));
                return;
            }
            if (timing.Order == SoundSettings.LineTextOrder.SoundFirst) Typewriter.HoldAll(timing.TextWaitSeconds);
            // 상자 소리가 오기 전에 넘어가지 않게 소리 설정의 그 신호 길이로 먼저 막는다.
            if (monologue) _monologueSoundUntil = Mathf.Max(_monologueSoundUntil, PauseClock.Now + CueSeconds(cue));
        }

        // 줄 소리 자리를 닫는 메서드 추가
        /// <summary>
        /// 줄 소리 자리를 닫고, 글이 멈추기를 기다리며 붙잡아 둔 상자 소리를 버린다.
        /// 입력값은 없으며, _slotOpen과 _slotHasHeld를 바꾼다.
        /// </summary>
        private void CloseLineSlot()
        {
            _slotOpen = false;
            _slotHasHeld = false;
        }

        // 글 중간 멈춤에 닿으면 붙잡아 둔 줄 소리를 내는 메서드 추가
        /// <summary>
        /// 글이 정한 조각에서 멈추면 그 자리의 줄 소리를 낸다. 상자 소리가 아직 안 왔으면 오는 즉시 내도록 표시한다. 닫히거나 바뀐 자리의 알림은 무시한다.
        /// serial(그 자리를 연 번호), 줄 소리 자리를 사용하며, _slotPauseReached, _slotHasHeld, _monologueSoundUntil, 재생 중인 소리를 바꾼다.
        /// </summary>
        private void OnSlotPauseReached(int serial)
        {
            if (serial != _slotSerial || !_slotOpen) return;
            _slotPauseReached = true;
            if (_slotMonologue) _monologueSoundUntil = Mathf.Max(_monologueSoundUntil, PauseClock.Now + CueSeconds(_slotCue));
            if (!_slotHasHeld) return;
            _slotHasHeld = false;
            StartLineSound(_slotHeld);
        }

        // 상자 소리를 줄 소리로 내는 메서드 추가
        /// <summary>
        /// 줄 소리 자리에 온 상자 효과음을 신호 규칙을 거쳐 낸다. 대화 줄이면 끊는 시각과 다음 글 끊기, 글자 소리 막기를 걸고, 독백이면 그 소리 길이만큼 넘김을 막는다.
        /// sound와 줄 소리 자리의 글 순서를 사용하며, 재생 중인 소리, _lineVoice, _lineSounding, _lineCutAt, _monologueSoundUntil을 바꾼다.
        /// </summary>
        private void StartLineSound(HeldSound sound)
        {
            SoundSettings.CueEntry entry = _settings.FindCue(sound.Cue);
            if (entry != null && !PassCueRules(sound.Cue, entry, false)) return;
            Voice voice = StartBoxSfx(sound, false);
            if (voice == null) return;
            float now = PauseClock.Now;
            if (_slotMonologue)
            {
                _monologueSoundUntil = Mathf.Max(_monologueSoundUntil, now + EventSeconds(sound.Event));
                return;
            }
            // 대화 줄은 글이 (다시) 뜨는 순간 남은 소리를 끊도록 그 시간을 건다. 함께 나오는 줄은 시간으로 끊지 않는다.
            float cutAfter = _slotTiming.Order == SoundSettings.LineTextOrder.Together ? 0f : _slotTiming.SoundCutSeconds;
            _lineVoice = voice;
            _lineSounding = true;
            _lineCutAt = cutAfter > 0f ? now + cutAfter : 0f;
        }

        // 시작 독백 줄 소리를 내는 메서드 추가
        /// <summary>
        /// 시작 독백의 한 줄이 뜰 때 그 줄에 정한 소리를 그 줄의 글 순서대로 낸다. 정한 소리가 없으면 아무것도 하지 않는다.
        /// lineIndex, 지금 활성 씬 이름, 시작 독백 설정을 사용하며, Play가 바꾸는 상태와 글 찍기 기다림을 바꾼다.
        /// </summary>
        public void NoteMonologueLine(int lineIndex)
        {
            if (!_settings.TryGetMonologueLineCue(lineIndex, SceneManager.GetActiveScene().name, out SoundCue cue, out SoundSettings.LineTextTiming timing)) return;
            // 소리를 상자가 내는 줄은 줄 소리 자리만 열도록 추가
            if (timing.SoundFromBox) OpenLineSlot(cue, timing, true);
            else PlayWithText(cue, timing, true);
        }

        /// <summary>
        /// 대사 CSV에 직접 지정된 시작 독백 효과음을 낸다. SoundSettings에 같은 신호의 글 순서 설정이 있으면 그대로 따른다.
        /// cue와 지금 활성 씬 이름을 사용하며, Play가 바꾸는 상태와 글 찍기 기다림을 바꾼다.
        /// </summary>
        public void NoteMonologueCue(SoundCue cue)
        {
            // 소리를 상자가 내는 줄은 줄 소리 자리만 열도록 추가
            if (!_settings.TryGetMonologueCueTiming(cue, SceneManager.GetActiveScene().name, out SoundSettings.LineTextTiming timing))
                PlayLineSound(cue, true, 0f);
            else if (timing.SoundFromBox)
                OpenLineSlot(cue, timing, true);
            else
                PlayWithText(cue, timing, true);
        }

        // 독백 줄 소리가 나는 동안 넘김을 막도록 묻는 프로퍼티 추가
        public bool MonologueLineSoundPlaying => PauseClock.Now < _monologueSoundUntil;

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
                _monologueSoundUntil = Mathf.Max(_monologueSoundUntil, PauseClock.Now + CueSeconds(cue));
                return;
            }
            // 대화 줄 소리를 다음 줄로 넘어갈 때와 글이 뜰 때 끊을 수 있게 적도록 추가
            _lineCue = cue;
            // 낼 소리가 없으면 글자 소리를 막지 않음
            SoundSettings.CueEntry entry = _settings.FindCue(cue);
            _lineSounding = !_disabled && entry != null && !entry.Event.IsNull;
            _lineCutAt = cutAfter > 0f ? PauseClock.Now + cutAfter : 0f;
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
            // 이벤트 길이 읽기를 상자 소리와 함께 쓰도록 EventSeconds로 옮김
            return entry.DelaySeconds + EventSeconds(entry.Event);
        }

        // 이벤트 길이를 읽는 메서드 추가
        /// <summary>
        /// FMOD 이벤트의 길이를 초로 읽는다.
        /// eventRef를 사용하며, 초를 반환한다. 이벤트를 찾지 못하거나 FMOD가 시작되지 않았으면 0을 반환한다.
        /// </summary>
        private float EventSeconds(EventReference eventRef)
        {
            if (_disabled || eventRef.IsNull) return 0f;
            try
            {
                RuntimeManager.GetEventDescription(eventRef).getLength(out int lengthMs);
                return Mathf.Max(0, lengthMs) / 1000f;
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
        /// 새 씬이 불러와지면 기다리던 한 번 나는 소리를 지우고, 앞 씬에서 깔던 소리를 각자의 잦아드는 시간으로 줄인 뒤 새 씬의 시작 소리를 깐다. 덧붙여 불러온 씬은 무시한다.
        /// scene과 mode, 깔리는 소리 설정을 사용하며, _sceneHandle, 기다리는 소리 목록, 재생 중인 깔리는 소리를 바꾼다.
        /// </summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || scene.handle == _sceneHandle) return;
            _sceneHandle = scene.handle;
            // 앞 씬에서 기다리던 한 번 나는 소리는 새 씬에서 나지 않게 지운다.
            _pending.Clear();
            // 앞 씬 줄의 소리 자리가 새 씬의 상자 소리를 줄 소리로 받지 않게 닫도록 추가
            CloseLineSlot();
            // 상자가 씬 기본 소리로 깐 소리도 각자 정한 잦아드는 시간으로 줄이도록 StopFade를 씀
            foreach (Voice v in _loopVoices)
            {
                // 가라앉혀 둔 배율을 앞 씬 소리에 넣어 두어, 배율을 되돌려도 그 소리가 다시 커지지 않게 한다.
                if (v.HasLoop) v.Base *= _hush;
                FadeOut(v, v.StopFade);
            }
            _hush = _hushTarget = 1f;
            // 상자가 건 소리도 앞 씬의 소리라 각자의 시간으로 잦아들게 하고, 미리보기 소리는 바로 줄여 끈다.
            foreach (Voice v in _boxVoices) FadeOut(v, v.Preview ? PREVIEW_STOP_FADE_SECONDS : v.StopFade);
            _muteTarget = 1f;
            _duckGame = 1f;
            _duckPreview = 1f;
            // 새 씬의 깔리는 소리는 줄여 두지 않은 음량으로 시작한다.
            _dim = LoopDim.None;
            StartSceneLoops(scene.name);
        }

        /// <summary>
        /// 씬에 정한 시작 소리를 모두 깐다.
        /// sceneName과 씬 시작 설정을 사용하며, 재생 중인 깔리는 소리 목록을 바꾼다.
        /// </summary>
        private void StartSceneLoops(string sceneName)
        {
            foreach (SoundLoop loop in _settings.SceneLoopsOf(sceneName)) StartLoop(loop);
        }

        /// <summary>
        /// 한 번 나는 소리를 volume 배율과 pitch 음높이(1이면 그대로)로 바로 만들어 시작하고 놓아준다. 끝나면 FMOD가 지운다.
        /// cue, eventRef, volume, pitch를 사용하며, 재생 중인 소리 목록을 바꾼다.
        /// </summary>
        private void PlayNow(SoundCue cue, EventReference eventRef, float volume, float pitch = 1f)
        {
            if (!TryCreate(eventRef, out EventInstance instance)) return;
            // 음량 배율을 시작 전에 걸고, 끊을 때 잦아드는 시작 음량도 같은 값으로 둔다.
            instance.setVolume(volume);
            if (pitch != 1f) instance.setPitch(pitch);
            // 설정 칸에 시작 자리가 있으면 그 자리부터 낸다.
            int startAt = NextStart(cue);
            if (startAt > 0) instance.setTimelinePosition(startAt);
            instance.start();
            instance.release();
            _cueVoices.Add(new Voice { Instance = instance, Cue = cue, Volume = volume, Target = volume });
        }

        /// <summary>
        /// 설정 칸에 적힌 시작 자리들을 낼 때마다 차례로 돌려 고른다.
        /// cue와 그 신호의 설정 칸을 사용하며, 시작할 자리(밀리초)를 반환하고 _nextStart를 다음 순서로 바꾼다. 적힌 자리가 없으면 0을 반환한다.
        /// </summary>
        private int NextStart(SoundCue cue)
        {
            float[] starts = _settings.FindCue(cue)?.StartSeconds;
            if (starts == null || starts.Length == 0) return 0;
            _nextStart.TryGetValue(cue, out int next);
            _nextStart[cue] = (next + 1) % starts.Length;
            return Mathf.RoundToInt(starts[next % starts.Length] * 1000f);
        }

        /// <summary>
        /// FMOD 이벤트의 재생 인스턴스를 만든다. 이벤트를 찾지 못하면 이벤트마다 한 번 알리고, FMOD가 시작되지 않았으면 한 번 알린 뒤 소리를 끈다.
        /// eventRef를 사용하며, 만들었으면 true와 인스턴스를 반환하고, 실패하면 _warned나 _disabled를 바꾼다.
        /// </summary>
        private bool TryCreate(EventReference eventRef, out EventInstance instance)
        {
            instance = default;
            if (_disabled) return false;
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
        /// elapsed(줄이기 시작한 뒤 이미 지난 초)가 있으면 그 시각의 음량에서 줄이기 시작한 것으로 센다.
        /// v, seconds, elapsed를 사용하며, v의 잦아듦 표시, 목표 음량, 음량 변화 빠르기를 바꾼다.
        /// </summary>
        private static void FadeOut(Voice v, float seconds, float elapsed = 0f)
        {
            if (v.Stopping) return;
            CatchUpTo(v, elapsed);
            v.Stopping = true;
            v.Target = 0f;
            if (seconds > 0f) v.Speed = Mathf.Max(v.Volume, 0.001f) / seconds;
            else v.Volume = 0f;
        }

        /// <summary>
        /// 소리의 음량과 가림, 줄임을 각자의 목표 쪽으로 seconds만큼 옮긴다.
        /// v와 seconds를 사용하며, 소리의 음량과 가림 배율, 줄임 배율을 바꾼다.
        /// </summary>
        private static void Advance(Voice v, float seconds)
        {
            if (seconds <= 0f) return;
            if (v.Speed > 0f && v.Volume != v.Target) v.Volume = Mathf.MoveTowards(v.Volume, v.Target, v.Speed * seconds);
            if (v.HideSpeed > 0f && v.Hide != v.HideTarget) v.Hide = Mathf.MoveTowards(v.Hide, v.HideTarget, v.HideSpeed * seconds);
            if (v.DimSpeed > 0f && v.Dim != v.DimTarget) v.Dim = Mathf.MoveTowards(v.Dim, v.DimTarget, v.DimSpeed * seconds);
        }

        /// <summary>
        /// 상자 일 하나가 소리를 바꾸기 전에, 같은 틀에서 앞서 친 일이 남긴 변화를 이 일의 시각까지 진행시킨다. 이 일이 지난 초는 다음 프레임에 앞당긴다.
        /// 한 틀에 몰아 친 일들이 각자 예정 시각의 상태에서 시작하게 한다. v와 elapsed(이 일이 예정 시각보다 늦은 초)를 사용하며, 소리의 음량·가림과 따라잡을 초를 바꾼다.
        /// </summary>
        private static void CatchUpTo(Voice v, float elapsed)
        {
            elapsed = Mathf.Max(elapsed, 0f);
            if (v.CatchUp > elapsed) Advance(v, v.CatchUp - elapsed);
            v.CatchUp = elapsed;
        }

        /// <summary>
        /// 소리들의 음량을 목표 쪽으로 한 프레임 옮기고, 상자 음량·음악 줄이기·미리보기 가림을 곱해 FMOD에 넣는다. 끝난 소리와 다 잦아든 소리는 멈추고 목록에서 뺀다.
        /// voices, gameDt(편집기 멈춤 동안 0인 시간), realDt(실제 시간)를 사용하며, 미리보기 소리는 실제 시간으로 옮긴다. 각 소리의 음량과 목록을 바꾼다.
        /// </summary>
        private void TickVoices(List<Voice> voices, float gameDt, float realDt)
        {
            for (int i = voices.Count - 1; i >= 0; i--)
            {
                Voice v = voices[i];
                if (!v.Instance.isValid())
                {
                    voices.RemoveAt(i);
                    continue;
                }
                float dt = v.Preview ? realDt : gameDt;
                // 상자 일은 소리 진행 뒤에 치므로, 미리보기 시작 직후 한 번은 건너뛴 시간을 남겨 그 일이 따라잡게 둔다.
                if (v.HoldCatchUp) v.HoldCatchUp = false;
                else
                {
                    dt += v.CatchUp;
                    v.CatchUp = 0f;
                }
                Advance(v, dt);
                float gain = v.Volume * v.Base * GainFactor(v);
                if (gain != v.Applied)
                {
                    v.Instance.setVolume(gain);
                    v.Applied = gain;
                }
                if (!v.Stopping || v.Volume > 0f) continue;
                v.Instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
                voices.RemoveAt(i);
            }
        }

        /// <summary>
        /// 소리 하나에 곱할 배율을 구한다. 음악은 대사 동안 줄이기 배율을, 게임 쪽 깔리는 소리와 상자 소리는 미리보기 가림 배율을, 코드가 깐 소리는 어두워지는 장면의 배율을 곱한다.
        /// v, _duckGame, _duckPreview, _mute, _hush를 사용하며, 배율을 반환한다.
        /// </summary>
        private float GainFactor(Voice v)
        {
            float factor = v.Hide * v.Dim * v.Drive;
            if (v.Music) factor *= v.Preview ? _duckPreview : _duckGame;
            if (!v.Preview && (v.Looping || v.Box)) factor *= _mute;
            if (v.HasLoop) factor *= _hush;
            return factor;
        }

        /// <summary>
        /// 편집기 멈춤이 켜지거나 풀리면 게임 쪽 소리를 그 자리에서 멈추거나 잇는다. 미리보기 소리는 그대로 둔다.
        /// paused와 재생 중인 소리 목록을 사용하며, FMOD 재생 인스턴스의 멈춤을 바꾼다.
        /// </summary>
        private void OnPauseChanged(bool paused)
        {
            SetPaused(_cueVoices, paused);
            SetPaused(_loopVoices, paused);
            SetPaused(_boxVoices, paused);
        }

        /// <summary>
        /// 재생 중인 cue의 소리를 그 자리에서 멈추거나 잇는다. 편집기가 멈춰 둔 동안에는 이어지지 않는다.
        /// cue, held, 재생 중인 소리 목록을 사용하며, FMOD 재생 인스턴스의 멈춤을 바꾼다.
        /// </summary>
        public void Hold(SoundCue cue, bool held)
        {
            foreach (Voice v in _cueVoices)
                if (v.Cue == cue && v.Instance.isValid()) v.Instance.setPaused(held || PauseClock.Paused);
        }

        /// <summary>
        /// voices 중 미리보기가 아닌 소리를 paused대로 멈추거나 잇는다.
        /// voices와 paused를 사용하며, FMOD 재생 인스턴스의 멈춤을 바꾼다.
        /// </summary>
        private static void SetPaused(List<Voice> voices, bool paused)
        {
            foreach (Voice v in voices)
                if (!v.Preview && v.Instance.isValid()) v.Instance.setPaused(paused);
        }

        /// <summary>
        /// 연출 효과음 상자의 소리를 한 번 낸다. 게임 쪽 소리는 편집기 멈춤 동안 내지 않는다.
        /// eventRef, volume(음량 배율), pitch(높낮이 배율), preview를 사용하며, 상자 소리 목록에 더한다.
        /// </summary>
        public void PlayBoxSound(EventReference eventRef, float volume, float pitch, bool preview)
        {
            PlayBoxSound(eventRef, volume, pitch, preview, null, false, default);
        }

        // 건 상자를 기억하고 소리 설정 규칙을 따르는 상자 효과음 입구 추가
        /// <summary>
        /// 연출 효과음 상자의 소리를 한 번 낸다. 게임 쪽 소리는 편집기 멈춤 동안 내지 않는다.
        /// 게임 쪽이고 ruled가 참이면 rule 신호의 소리 설정 규칙(최소 간격, 끊기, 뒤 글 기다림, 소리 요청 알림)을 거친다.
        /// 열린 줄 소리 자리의 신호와 같으면 그 줄 소리로 내고, 글 중간 멈춤이면 글이 멈출 때까지 붙잡는다.
        /// eventRef, volume, pitch, preview, owner(건 상자, 그 상자 소리만 끌 때 씀), ruled, rule을 사용하며, 상자 소리 목록과 줄 소리 자리를 바꾼다.
        /// </summary>
        public void PlayBoxSound(EventReference eventRef, float volume, float pitch, bool preview, object owner, bool ruled, SoundCue rule)
        {
            if (eventRef.IsNull || (!preview && PauseClock.Paused) || _disabled) return;
            HeldSound sound = new HeldSound { Event = eventRef, Volume = volume, Pitch = pitch, Owner = owner, Ruled = ruled && !preview, Cue = rule };
            if (sound.Ruled && _slotOpen && !_slotTaken && _slotCue == rule)
            {
                _slotTaken = true;
                if (_slotTiming.Order == SoundSettings.LineTextOrder.PauseInText && !_slotPauseReached)
                {
                    _slotHeld = sound;
                    _slotHasHeld = true;
                    return;
                }
                // 소리 먼저인 줄은 상자 소리가 늦게 와도 소리와 글 사이가 전과 같게 다시 건다. 글 기다림은 소리 설정의 기다림을 포함한 값이라 그만큼 뺀다.
                if (_slotTiming.Order == SoundSettings.LineTextOrder.SoundFirst)
                {
                    SoundSettings.CueEntry slotEntry = _settings.FindCue(rule);
                    Typewriter.HoldAll(_slotTiming.TextWaitSeconds - (slotEntry != null ? slotEntry.DelaySeconds : 0f));
                }
                StartLineSound(sound);
                return;
            }
            if (sound.Ruled)
            {
                SoundSettings.CueEntry entry = _settings.FindCue(rule);
                if (entry != null && !PassCueRules(rule, entry, false)) return;
            }
            StartBoxSfx(sound, preview);
        }

        // 상자 효과음 소리를 만들어 시작하는 메서드 추가
        /// <summary>
        /// 상자 효과음 하나를 만들어 시작하고 상자 소리 목록에 넣는다. 신호 규칙을 따르는 소리는 소리 설정의 끊는 시간으로 잦아든다.
        /// sound와 preview를 사용하며, 만든 소리(만들지 못하면 null)를 반환하고 상자 소리 목록을 바꾼다.
        /// </summary>
        private Voice StartBoxSfx(HeldSound sound, bool preview)
        {
            if (!TryCreate(sound.Event, out EventInstance instance)) return null;
            Voice voice = new Voice
            {
                Instance = instance, Box = true, Preview = preview, Event = sound.Event.Guid, Base = sound.Volume, Owner = sound.Owner,
                Ruled = sound.Ruled, Cue = sound.Cue, StopFade = sound.Ruled ? _settings.StopFadeSeconds : BOX_SFX_STOP_FADE_SECONDS,
            };
            StartVoice(voice, sound.Pitch);
            return voice;
        }

        // 상자 하나가 낸 소리만 끄는 입구 추가
        /// <summary>
        /// owner 상자가 낸 소리를 각자의 잦아드는 시간으로 끈다. 게임 순간을 중간에 멈출 때 쓴다. 줄 소리 자리에 붙잡아 둔 그 상자 소리도 버린다.
        /// 그 상자가 음량을 정한 코드 소리는 원래 음량으로 돌리고, 끈 상자 음악에 가려 있던 코드 음악은 다른 상자 음악이 남지 않았으면 다시 들리게 한다.
        /// owner와 preview를 사용하며, 상자 소리의 잦아듦, 코드 소리의 음량과 가림, 줄 소리 자리를 바꾼다.
        /// </summary>
        public void StopBoxSoundsOf(object owner, bool preview)
        {
            if (owner == null) return;
            if (!preview && _slotHasHeld && _slotHeld.Owner == owner) _slotHasHeld = false;
            CollectSide(preview);
            bool musicStopped = false;
            float back = 0f;
            foreach (Voice v in _side)
            {
                if (v.Owner != owner) continue;
                if (!v.Box)
                {
                    ReleaseCodeVoice(v, v.StopFade);
                    continue;
                }
                if (v.Music && !v.Stopping)
                {
                    musicStopped = true;
                    back = Mathf.Max(back, v.StopFade);
                }
                FadeOut(v, v.StopFade);
            }
            if (!musicStopped) return;
            foreach (Voice v in _side)
                if (v.Box && v.Music && !v.Stopping) return;
            foreach (Voice v in _side)
                if (!v.Box && v.Music && !v.Silenced) SetHidden(v, false, back);
        }

        // 상자 소리를 씬 기본 소리로 까는 입구 추가
        /// <summary>
        /// 상자의 음악·환경음을 코드가 깐 소리와 같은 쪽의 씬 기본 소리로 깐다. 다른 상자 음악에 가려졌다가 돌아오고, 효과 없애기와 장면 가기 되살리기에서 씬 시작 소리처럼 다룬다.
        /// 같은 소리가 이미 깔려 있으면 음량만 맞추고, 상자의 끄기로 소리만 꺼 둔 소리면 새로 깐다. 음악이면 코드가 음악을 깔 때처럼 게임 쪽 상자 음악을 줄여 끈다.
        /// 씬이 바뀔 때 잦아드는 시간은 같은 이벤트의 깔리는 소리 칸이 있으면 그 값, 없으면 fadeSeconds다.
        /// eventRef, fadeSeconds(키우는 시간), volume, music을 사용하며, 코드 쪽 깔리는 소리 목록과 상자 음악의 잦아듦을 바꾼다.
        /// </summary>
        public void StartBaseLoop(EventReference eventRef, float fadeSeconds, float volume, bool music)
        {
            if (eventRef.IsNull) return;
            foreach (Voice v in _loopVoices)
            {
                if (v.Stopping || !v.Instance.isValid() || !SameEvent(v.Event, eventRef.Guid)) continue;
                if (!v.Silenced)
                {
                    v.Base = volume;
                    return;
                }
                FadeOut(v, 0f);
            }
            if (!TryCreate(eventRef, out EventInstance instance)) return;
            SoundSettings.LoopEntry entry = _settings.FindLoopByEvent(eventRef.Guid);
            bool fade = fadeSeconds > 0f;
            Voice voice = new Voice
            {
                Instance = instance, HasLoop = entry != null, Loop = entry != null ? entry.Loop : default,
                Volume = fade ? 0f : 1f, Target = 1f, Speed = fade ? 1f / fadeSeconds : 0f,
                Looping = true, Music = music, Event = eventRef.Guid, Base = volume,
                StopFade = entry != null ? entry.FadeOutSeconds : fadeSeconds,
            };
            voice.Applied = voice.Volume * voice.Base * GainFactor(voice);
            instance.setVolume(voice.Applied);
            instance.start();
            instance.release();
            if (PauseClock.Paused) instance.setPaused(true);
            _loopVoices.Add(voice);
            if (!music) return;
            foreach (Voice v in _boxVoices)
                if (!v.Preview && v.Music) FadeOut(v, v.StopFade);
            foreach (Voice v in _loopVoices)
                if (v.Music && v != voice) ReleaseCodeVoice(v, fadeSeconds);
        }

        // 씬 기본 소리를 아주 끄는 입구 추가
        /// <summary>
        /// 코드 쪽에 깔린 같은 이벤트의 소리를 fadeSeconds 동안 줄여 아주 끈다. 상자의 보통 끄기와 달리 장면 가기와 효과 없애기가 되살리지 않는다.
        /// eventRef와 fadeSeconds를 사용하며, 코드 쪽 깔리는 소리의 잦아듦을 바꾼다.
        /// </summary>
        public void StopBaseLoop(EventReference eventRef, float fadeSeconds)
        {
            if (eventRef.IsNull) return;
            foreach (Voice v in _loopVoices)
                if (!v.Stopping && SameEvent(v.Event, eventRef.Guid)) FadeOut(v, fadeSeconds);
        }

        /// <summary>
        /// 음악을 eventRef로 fadeSeconds에 걸쳐 바꾼다. 같은 음악이 이미 깔려 있으면 처음부터 다시 틀지 않고 음량만 맞춘다.
        /// 앞서 상자가 건 음악은 줄여 끄고, 코드가 깐 음악은 끄지 않고 가린다(나중에 건 쪽이 이김). 상자 음악이 꺼지면 코드 음악이 다시 들린다.
        /// 미리보기 쪽이면 미리보기 소리만 바꾼다. elapsedSeconds(바뀌기 시작한 뒤 이미 지난 초)만큼 바뀐 자리부터 잇는다.
        /// 새 곡을 만들지 못하면(게임이 읽은 소리 묶음에 그 이벤트가 없을 때 등) 지금 음악을 줄이지 않고 그대로 둔다.
        /// eventRef, fadeSeconds, volume, owner(건 상자), preview, elapsedSeconds를 사용하며, 상자 소리 목록과 소리의 음량 목표를 바꾼다.
        /// </summary>
        public void SetBoxMusic(EventReference eventRef, float fadeSeconds, float volume, object owner, bool preview, float elapsedSeconds)
        {
            if (eventRef.IsNull) return;
            CollectSide(preview);
            Voice kept = null;
            foreach (Voice v in _side)
            {
                if (!v.Music || v.Stopping || !SameEvent(v.Event, eventRef.Guid)) continue;
                kept = v;
                break;
            }
            EventInstance instance = default;
            // 지금 음악을 줄인 뒤에 새 곡을 만들지 못하면 무음이 되므로, 새 곡부터 만들어 본다.
            if (kept == null && !TryCreate(eventRef, out instance)) return;
            foreach (Voice v in _side)
            {
                if (!v.Music || v.Stopping) continue;
                if (v == kept)
                {
                    KeepVoice(v, fadeSeconds, volume, owner, elapsedSeconds);
                    // 상자가 끈 코드 음악도 같은 곡을 다시 걸면 다시 들린다.
                    v.Silenced = false;
                    SetHidden(v, false, fadeSeconds, elapsedSeconds);
                    continue;
                }
                if (v.Box) FadeOut(v, fadeSeconds, elapsedSeconds);
                else SetHidden(v, true, fadeSeconds, elapsedSeconds);
            }
            if (kept == null) StartVoice(NewLoopVoice(instance, eventRef, fadeSeconds, elapsedSeconds, volume, owner, preview, true), 1f);
        }

        /// <summary>
        /// 음악을 fadeSeconds 동안 줄여 끈다. boxOnly가 참이면 상자가 건 음악만 끄고, 가려 둔 코드 음악을 그 시간 동안 다시 키우며 상자가 바꾼 음량을 되돌린다.
        /// boxOnly가 거짓이면 코드 음악은 소리만 꺼 두어, 그 상자보다 앞 줄로 장면 가기를 하면 되살린다.
        /// fadeSeconds, preview, boxOnly, elapsedSeconds(줄이기 시작한 뒤 이미 지난 초)를 사용하며, 음악 소리의 잦아듦과 가림을 바꾼다.
        /// </summary>
        public void StopMusic(float fadeSeconds, bool preview, bool boxOnly, float elapsedSeconds)
        {
            CollectSide(preview);
            foreach (Voice v in _side)
            {
                if (!v.Music) continue;
                if (v.Box) FadeOut(v, fadeSeconds, elapsedSeconds);
                else if (!boxOnly) Silence(v, fadeSeconds, elapsedSeconds);
                else ReleaseCodeVoice(v, fadeSeconds, elapsedSeconds);
            }
        }

        /// <summary>
        /// 환경음을 fadeSeconds 동안 키우며 깐다. 같은 소리가 이미 깔려 있으면 음량만 맞춘다.
        /// eventRef, fadeSeconds, volume, owner(건 상자), preview, elapsedSeconds(키우기 시작한 뒤 이미 지난 초)를 사용하며, 상자 소리 목록을 바꾼다.
        /// </summary>
        public void StartBoxAmbience(EventReference eventRef, float fadeSeconds, float volume, object owner, bool preview, float elapsedSeconds)
        {
            if (eventRef.IsNull) return;
            CollectSide(preview);
            foreach (Voice v in _side)
            {
                if (!v.Looping || v.Music || v.Stopping || !SameEvent(v.Event, eventRef.Guid)) continue;
                KeepVoice(v, fadeSeconds, volume, owner, elapsedSeconds);
                // 상자가 끈 코드 환경음을 다시 걸면 바뀌는 시간 동안 다시 들리게 한다.
                if (v.Silenced)
                {
                    v.Silenced = false;
                    SetHidden(v, false, fadeSeconds, elapsedSeconds);
                }
                return;
            }
            if (!TryCreate(eventRef, out EventInstance instance)) return;
            StartVoice(NewLoopVoice(instance, eventRef, fadeSeconds, elapsedSeconds, volume, owner, preview, false), 1f);
        }

        /// <summary>
        /// 환경음을 fadeSeconds 동안 줄여 끈다. eventRef가 비어 있으면 상자가 깐 환경음을 모두 끄고 상자가 바꾼 코드 환경음 음량을 되돌리며, 있으면 그 소리를 코드가 깐 것까지 끈다.
        /// 코드가 깐 환경음은 소리만 꺼 두어, 그 상자보다 앞 줄로 장면 가기를 하면 되살린다.
        /// eventRef, fadeSeconds, preview, elapsedSeconds(줄이기 시작한 뒤 이미 지난 초)를 사용하며, 환경음 소리의 잦아듦과 음량 배율을 바꾼다.
        /// </summary>
        public void StopAmbience(EventReference eventRef, float fadeSeconds, bool preview, float elapsedSeconds)
        {
            CollectSide(preview);
            foreach (Voice v in _side)
            {
                if (!v.Looping || v.Music) continue;
                if (eventRef.IsNull ? v.Box : SameEvent(v.Event, eventRef.Guid))
                {
                    if (v.Box) FadeOut(v, fadeSeconds, elapsedSeconds);
                    else Silence(v, fadeSeconds, elapsedSeconds);
                }
                else if (eventRef.IsNull) ReleaseCodeVoice(v, fadeSeconds, elapsedSeconds);
            }
        }

        /// <summary>
        /// 상자가 깐 게임 쪽 환경음 중 keep에 없는 소리를 바로 끈다. 코드가 깐 환경음은 끄지 않고, keep에 없으면 상자가 바꾼 음량을 원래대로 돌린다.
        /// "그 장면으로"가 그 줄에 맞는 환경음만 남길 때 쓴다. keep(남길 이벤트들)을 사용하며, 상자 환경음의 잦아듦과 코드 환경음의 음량 배율을 바꾼다.
        /// </summary>
        public void StopBoxAmbienceExcept(List<FMOD.GUID> keep)
        {
            foreach (Voice v in _boxVoices)
            {
                if (v.Preview || !v.Box || !v.Looping || v.Music) continue;
                bool kept = false;
                foreach (FMOD.GUID guid in keep) kept |= SameEvent(v.Event, guid);
                if (!kept) FadeOut(v, 0f);
            }
            foreach (Voice v in _loopVoices)
            {
                if (v.Music) continue;
                bool kept = false;
                foreach (FMOD.GUID guid in keep) kept |= SameEvent(v.Event, guid);
                if (!kept) ReleaseCodeVoice(v, 0f);
            }
        }

        /// <summary>
        /// 상자가 낸 소리(효과음, 음악, 환경음)를 끈다. Reset이 쓴다. fadeSeconds가 음수면 소리마다 정한 시간으로 줄인다.
        /// 상자 음악에 가려 있던 코드 음악은 상자 음악이 잦아드는 시간 동안 다시 키우고, 상자가 음량을 바꾼 코드 소리는 원래 음량으로 돌린다.
        /// fadeSeconds, preview, elapsedSeconds(줄이기 시작한 뒤 이미 지난 초)를 사용하며, 상자 소리의 잦아듦과 코드 음악의 가림을 바꾼다.
        /// </summary>
        public void StopBoxSounds(float fadeSeconds, bool preview, float elapsedSeconds)
        {
            float back = Mathf.Max(fadeSeconds, 0f);
            CollectSide(preview);
            foreach (Voice v in _side)
            {
                if (!v.Box) continue;
                float seconds = fadeSeconds < 0f ? v.StopFade : fadeSeconds;
                if (v.Music && !v.Stopping) back = Mathf.Max(back, seconds);
                FadeOut(v, seconds, elapsedSeconds);
            }
            foreach (Voice v in _side)
                if (!v.Box && v.Looping) ReleaseCodeVoice(v, back, elapsedSeconds);
        }

        /// <summary>
        /// 깔린 음악·환경음 중 owner 상자가 지금 음량을 정한 소리의 음량을 바로 바꾼다. 편집기 미리보기 중 음량 칸을 움직일 때 처음부터 다시 틀지 않고 들리게 한다.
        /// 같은 소리를 뒤 상자가 다시 걸었으면 그 소리는 뒤 상자 것이라 바꾸지 않는다. owner, volume, preview를 사용하며, 그 소리의 음량 배율을 바꾼다.
        /// </summary>
        public void SetBoxVolume(object owner, float volume, bool preview)
        {
            if (owner == null) return;
            CollectSide(preview);
            foreach (Voice v in _side)
                if (v.Looping && !v.Stopping && v.Owner == owner) v.Base = volume;
        }

        /// <summary>
        /// 대사 동안 음악 줄이기 배율을 정한다. 연출 재생기가 매 프레임 넣는다.
        /// game(게임 쪽 배율)과 preview(미리보기 쪽 배율)를 사용하며, _duckGame과 _duckPreview를 바꾼다.
        /// </summary>
        public void SetMusicDuck(float game, float preview)
        {
            _duckGame = Mathf.Clamp01(game);
            _duckPreview = Mathf.Clamp01(preview);
        }

        /// <summary>
        /// 편집기 미리보기를 시작한다. 앞 미리보기 소리를 끄고, copyLoops가 참이면 지금 깔린 게임 쪽 음악과 환경음을 같은 자리부터 미리보기 소리로 이어 틀고
        /// 게임 쪽은 가린다. 미리보기 상자가 그 복사본을 바꾸므로 지금 음악에서 어떻게 바뀌는지 들린다.
        /// 복사본은 줄이 뜬 때의 상태로 보고, skipSeconds(뒤 시점부터 미리 볼 때 건너뛴 초)만큼 바뀌던 음량을 앞당겨 그 사이 상자 일이 각자 시각의 상태부터 시작하게 한다.
        /// copyLoops와 skipSeconds를 사용하며, 상자 소리 목록과 가림 목표를 바꾼다.
        /// </summary>
        public void BeginPreviewSounds(bool copyLoops, float skipSeconds)
        {
            EndPreviewSounds();
            if (!copyLoops) return;
            _muteTarget = 0f;
            CollectSide(false);
            foreach (Voice v in _side)
            {
                if (!v.Looping || v.Stopping || !v.Instance.isValid()) continue;
                if (!TryCreate(new EventReference { Guid = v.Event }, out EventInstance copy)) continue;
                v.Instance.getTimelinePosition(out int position);
                copy.setTimelinePosition(position);
                Voice voice = new Voice
                {
                    Instance = copy, Box = v.Box, Preview = true, Looping = true, Music = v.Music, Event = v.Event,
                    Base = v.Base, Volume = v.Volume, Target = v.Target, Speed = v.Speed, StopFade = v.StopFade,
                    Hide = v.Hide, HideTarget = v.HideTarget, HideSpeed = v.HideSpeed, Silenced = v.Silenced,
                    Dim = v.Dim, DimTarget = v.DimTarget, DimSpeed = v.DimSpeed,
                    CatchUp = Mathf.Max(skipSeconds, 0f) + v.CatchUp, HoldCatchUp = true,
                };
                StartVoice(voice, 1f);
            }
        }

        /// <summary>미리보기가 깔리는 소리를 이어 틀어 게임 쪽 소리를 가리는 중인지. 소리 상자나 소리를 끄는 Reset이 있는 미리보기만 가린다</summary>
        public bool GameSoundsHidden => _muteTarget < 1f;

        /// <summary>
        /// 상자의 끄기로 소리만 꺼 둔 게임 쪽 코드 소리를 바로 다시 들리게 한다. 장면 가기가 닿은 줄의 소리를 되살리기 전에 써서, 그 줄에서도 꺼져 있을 소리만 다시 꺼지게 한다.
        /// 입력값은 없으며, 코드 소리의 꺼 둔 표시와 가림을 바꾼다.
        /// </summary>
        public void ReviveCodeLoops()
        {
            foreach (Voice v in _loopVoices)
            {
                if (!v.Silenced || v.Stopping) continue;
                v.Silenced = false;
                SetHidden(v, false, 0f);
            }
        }

        /// <summary>
        /// 편집기 미리보기 소리를 모두 짧게 줄여 끄고 게임 쪽 가림과 미리보기 음악 줄이기를 푼다.
        /// 입력값은 없으며, 미리보기 소리의 잦아듦, _muteTarget, _duckPreview를 바꾼다.
        /// </summary>
        public void EndPreviewSounds()
        {
            _muteTarget = 1f;
            _duckPreview = 1f;
            foreach (Voice v in _boxVoices)
                if (v.Preview) FadeOut(v, PREVIEW_STOP_FADE_SECONDS);
        }

        /// <summary>
        /// 상자가 차지했던 코드 소리를 놓아준다. 가려 둔 음악은 seconds 동안 다시 키우고, 상자가 바꾼 음량은 원래대로 돌린다.
        /// 상자의 끄기로 소리만 꺼 둔 코드 소리는 가린 채로 둔다. v, seconds, elapsed(다시 키우기 시작한 뒤 이미 지난 초)를 사용하며, 소리의 가림과 음량 배율을 바꾼다.
        /// </summary>
        private static void ReleaseCodeVoice(Voice v, float seconds, float elapsed = 0f)
        {
            v.Base = 1f;
            v.Owner = null;
            if (!v.Silenced) SetHidden(v, false, seconds, elapsed);
        }

        /// <summary>
        /// 상자의 끄기로 코드가 깐 소리를 seconds 동안 줄여 소리만 꺼 둔다. 소리는 남겨 두어 앞 줄로 장면 가기를 하면 되살릴 수 있다.
        /// v, seconds, elapsed(줄이기 시작한 뒤 이미 지난 초)를 사용하며, 소리의 가림과 꺼 둔 표시를 바꾼다.
        /// </summary>
        private static void Silence(Voice v, float seconds, float elapsed)
        {
            v.Silenced = true;
            SetHidden(v, true, seconds, elapsed);
        }

        /// <summary>
        /// 코드가 깐 음악을 seconds 동안 가리거나 다시 들리게 한다. seconds가 0이면 바로 바꾼다.
        /// v, hidden, seconds, elapsed(바꾸기 시작한 뒤 이미 지난 초)를 사용하며, 소리의 가림 배율과 목표를 바꾼다.
        /// </summary>
        private static void SetHidden(Voice v, bool hidden, float seconds, float elapsed = 0f)
        {
            CatchUpTo(v, elapsed);
            v.HideTarget = hidden ? 0f : 1f;
            if (seconds > 0f)
            {
                v.HideSpeed = 1f / seconds;
                return;
            }
            v.Hide = v.HideTarget;
            v.HideSpeed = 0f;
        }

        /// <summary>
        /// 이미 깔린 같은 소리를 다시 걸 때 처음부터 틀지 않고 음량과 잦아드는 시간만 맞춘다. 코드가 깐 소리도 상자 음량을 따르고, 상자 소리가 꺼지면 원래 음량으로 돌아간다.
        /// fadeSeconds가 0이면 키우던 중이어도 바로 다 키운다. elapsed(바뀌기 시작한 뒤 이미 지난 초)는 다음 프레임에 앞당긴다.
        /// v, fadeSeconds, volume, owner(음량을 정한 상자), elapsed를 사용하며, 소리의 음량 값과 그 상자를 바꾼다.
        /// </summary>
        private static void KeepVoice(Voice v, float fadeSeconds, float volume, object owner, float elapsed)
        {
            CatchUpTo(v, elapsed);
            v.Base = volume;
            v.Owner = owner;
            if (v.Box) v.StopFade = fadeSeconds;
            if (fadeSeconds > 0f) return;
            v.Volume = 1f;
            v.Target = 1f;
            v.Speed = 0f;
        }

        /// <summary>
        /// 상자가 거는 깔리는 소리를 만든다. fadeSeconds가 있으면 음량 0에서 올라오고, elapsed(키우기 시작한 뒤 이미 지난 초)는 다음 프레임에 앞당긴다.
        /// 끌 때 쓰는 잦아드는 시간은 원래 fadeSeconds로 둔다. instance, eventRef, fadeSeconds, elapsed, volume, owner(건 상자), preview, music을 사용하며, 만든 소리를 반환한다.
        /// </summary>
        private static Voice NewLoopVoice(EventInstance instance, EventReference eventRef, float fadeSeconds, float elapsed, float volume, object owner, bool preview, bool music)
        {
            bool fade = fadeSeconds > 0f;
            return new Voice
            {
                Instance = instance, Box = true, Preview = preview, Looping = true, Music = music, Event = eventRef.Guid, Base = volume, Owner = owner,
                Volume = fade ? 0f : 1f, Target = 1f, Speed = fade ? 1f / fadeSeconds : 0f, StopFade = fadeSeconds, CatchUp = Mathf.Max(elapsed, 0f),
            };
        }

        /// <summary>
        /// 소리를 첫 음량과 높낮이로 시작하고 놓아준 뒤 상자 소리 목록에 넣는다. 게임 쪽 소리를 편집기 멈춤 동안 만들면 멈춘 채로 둔다.
        /// voice와 pitch를 사용하며, 상자 소리 목록을 바꾼다.
        /// </summary>
        private void StartVoice(Voice voice, float pitch)
        {
            voice.Applied = voice.Volume * voice.Base * GainFactor(voice);
            voice.Instance.setVolume(voice.Applied);
            voice.Instance.setPitch(pitch);
            voice.Instance.start();
            voice.Instance.release();
            if (!voice.Preview && PauseClock.Paused) voice.Instance.setPaused(true);
            _boxVoices.Add(voice);
        }

        /// <summary>
        /// 게임 쪽(코드가 깐 소리와 게임 쪽 상자 소리) 또는 미리보기 쪽 소리를 _side에 모은다.
        /// preview를 사용하며, _side를 바꾼다.
        /// </summary>
        private void CollectSide(bool preview)
        {
            _side.Clear();
            if (!preview) _side.AddRange(_loopVoices);
            foreach (Voice v in _boxVoices)
                if (v.Preview == preview) _side.Add(v);
        }

        /// <summary>
        /// 이벤트가 음악(경로가 event:/BGM/으로 시작)인지 본다. 경로를 읽지 못하면 음악이 아닌 것으로 본다.
        /// eventRef와 판정 기록을 사용하며, 음악이면 true를 반환하고 판정 기록을 바꾼다.
        /// </summary>
        private bool IsMusic(EventReference eventRef)
        {
            string key = eventRef.Guid.ToString();
            if (_musicEvents.TryGetValue(key, out bool music)) return music;
            music = false;
            try
            {
                if (RuntimeManager.GetEventDescription(eventRef).getPath(out string path) == FMOD.RESULT.OK)
                    music = path.StartsWith("event:/BGM/", StringComparison.Ordinal);
            }
            catch (EventNotFoundException)
            {
            }
            catch (SystemNotInitializedException)
            {
            }
            _musicEvents[key] = music;
            return music;
        }

        /// <summary>
        /// 두 FMOD 이벤트 GUID가 같은지 본다.
        /// a와 b를 사용하며, 같으면 true를 반환한다.
        /// </summary>
        private static bool SameEvent(FMOD.GUID a, FMOD.GUID b)
        {
            return a.Data1 == b.Data1 && a.Data2 == b.Data2 && a.Data3 == b.Data3 && a.Data4 == b.Data4;
        }
    }
}

using System;
using System.Collections.Generic;

using UnityEngine;

using FMODUnity;

namespace EyeMaze
{
    /// <summary>
    /// 소리 신호와 FMOD 이벤트를 잇는 설정. Resources/Sound/SoundSettings 애셋 하나를 GameSound가 불러 쓴다.
    /// 한 번 나는 소리, 깔리는 소리, 씬이 시작될 때 까는 소리, 대사 장면별 소리, 끊을 때 잦아드는 시간을 Inspector에서 정한다.
    /// 이벤트를 비운 칸은 소리를 내지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundSettings", menuName = "EyeMaze/Sound Settings")]
    public class SoundSettings : ScriptableObject
    {
        /// <summary>한 번 나는 소리 하나의 설정</summary>
        [Serializable]
        public class CueEntry
        {
            [Tooltip("게임 코드가 내는 신호")]
            [SerializeField] private SoundCue _cue;
            [Tooltip("낼 FMOD 이벤트. 비우면 이 신호는 소리를 내지 않는다")]
            [SerializeField] private EventReference _event;
            [Tooltip("이 소리의 음량 배율. 1이면 이벤트 그대로다. 소리끼리 크기를 맞출 때 쓴다")]
            [SerializeField, Range(0f, 2f)] private float _volume = 1f;
            [Tooltip("신호가 온 뒤 소리를 내기까지 기다리는 시간(초). 실제 시간으로 센다")]
            [SerializeField, Min(0f)] private float _delaySeconds;
            [Tooltip("같은 신호가 이 시간(초)보다 가깝게 다시 오면 소리를 내지 않는다. 0이면 거르지 않는다. 글자 소리를 솎을 때 쓴다")]
            [SerializeField, Min(0f)] private float _minIntervalSeconds;
            // 고르는 소리와 뒤따르는 글자 소리가 겹치지 않게 글 기다림 칸 추가
            [Tooltip("이 소리를 내라고 한 뒤 찍히는 글이 기다리는 시간(초). 소리 칸의 기다림과 따로 센다. 0이면 기다리지 않는다")]
            [SerializeField, Min(0f)] private float _textHoldSeconds;
            // 한 누름에 함께 나는 소리를 끊는 칸 추가
            [Tooltip("이 소리와 같은 순간(0.1초 안)에 나는 이 소리들은 내지 않는다. 먼저 났으면 바로 끊는다. 고르는 소리와 넘기기 소리가 한 누름에 겹칠 때 쓴다")]
            [SerializeField] private List<SoundCue> _cuts = new List<SoundCue>();
            // 같은 신호가 연달아 날 때 점점 작게, 빠르게 이어지면 부드러운 이벤트로 낸다.
            [Tooltip("같은 신호가 이 시간(초) 안에 다시 오면 연달아 난 것으로 본다. 0이면 아래 네 칸을 쓰지 않는다")]
            [SerializeField, Min(0f)] private float _repeatWindowSeconds;
            [Tooltip("연달아 나기 시작한 뒤 이 시간(초)에 걸쳐 음량이 아래 배율까지 작아진다. 쉬었다 다시 나면 처음 크기로 돌아온다")]
            [SerializeField, Min(0f)] private float _repeatFadeSeconds = 1.5f;
            [Tooltip("연달아 나는 동안 가장 작아졌을 때의 음량 배율. 소리가 아예 사라지지 않게 0보다 크게 둔다")]
            [SerializeField, Range(0.05f, 1f)] private float _repeatFloor = 0.5f;
            [Tooltip("앞 소리와 이 시간(초)보다 가깝게 나면 아래 부드러운 이벤트로 낸다. 0이면 쓰지 않는다")]
            [SerializeField, Min(0f)] private float _softGapSeconds;
            [Tooltip("빠르게 연달아 날 때 대신 낼 이벤트. 비우면 원래 이벤트로 낸다")]
            [SerializeField] private EventReference _softEvent;
            [Tooltip("낼 때마다 음높이를 이 비율 안에서 조금씩 바꾼다. 같은 소리가 연달아 날 때 기계음처럼 들리지 않게 한다. 0이면 바꾸지 않는다")]
            [SerializeField, Range(0f, 0.1f)] private float _pitchSpread;
            // 한 이벤트에 이어 붙인 여러 벌을 번갈아 낸다.
            [Tooltip("소리를 내기 시작할 자리(초). 여러 개면 낼 때마다 다음 자리에서 시작한다. 비우면 늘 처음부터 낸다")]
            [SerializeField] private float[] _startSeconds = new float[0];

            public SoundCue Cue => _cue;
            public EventReference Event => _event;
            public float Volume => _volume;
            public float DelaySeconds => _delaySeconds;
            public float MinIntervalSeconds => _minIntervalSeconds;
            public float TextHoldSeconds => _textHoldSeconds;
            public List<SoundCue> Cuts => _cuts;
            public float RepeatWindowSeconds => _repeatWindowSeconds;
            public float RepeatFadeSeconds => _repeatFadeSeconds;
            public float RepeatFloor => _repeatFloor;
            public float SoftGapSeconds => _softGapSeconds;
            public EventReference SoftEvent => _softEvent;
            public float PitchSpread => _pitchSpread;
            public float[] StartSeconds => _startSeconds;

            /// <summary>
            /// 신호만 정하고 이벤트는 비운 칸을 만든다.
            /// cue를 사용하며, 새 칸을 반환한다.
            /// </summary>
            public static CueEntry Blank(SoundCue cue) => new CueEntry { _cue = cue };
        }

        /// <summary>깔리는 소리 하나의 설정</summary>
        [Serializable]
        public class LoopEntry
        {
            [Tooltip("게임 코드가 켜고 끄는 깔리는 소리")]
            [SerializeField] private SoundLoop _loop;
            [Tooltip("낼 FMOD 이벤트. 이벤트 안에서 반복되게 만든다. 비우면 이 소리는 깔리지 않는다")]
            [SerializeField] private EventReference _event;
            [Tooltip("이 소리의 음량 배율. 1이면 이벤트 그대로다. 소리끼리 크기를 맞출 때 쓴다. 0이면 이 소리를 깔지 않는다")]
            [SerializeField, Range(0f, 2f)] private float _volume = 1f;
            [Tooltip("켤 때 음량이 0에서 다 올라오는 시간(초). 0이면 바로 다 올라온다")]
            [SerializeField, Min(0f)] private float _fadeInSeconds = 1f;
            [Tooltip("끄는 시간을 따로 주지 않았을 때와 씬이 바뀔 때 잦아드는 시간(초). 0이면 바로 끊는다")]
            [SerializeField, Min(0f)] private float _fadeOutSeconds = 1f;
            [Tooltip("아무것도 들여다보지 않는 동안(수사실의 자리) 이 소리의 음량 배율. 1이면 줄지 않는다")]
            [SerializeField, Range(0f, 1f)] private float _idleLevel = 1f;
            [Tooltip("가까이 들여다보는 동안(수사실의 장비 앞) 이 소리의 음량 배율. 1이면 줄지 않는다")]
            [SerializeField, Range(0f, 1f)] private float _dimLevel = 1f;
            [Tooltip("화면에 집중하는 동안(수사실의 컴퓨터 화면) 이 소리의 음량 배율. 1이면 줄지 않는다")]
            [SerializeField, Range(0f, 1f)] private float _screenLevel = 1f;
            [Tooltip("판독 화면 안에 있는 동안 이 소리의 음량 배율. 1이면 줄지 않는다")]
            [SerializeField, Range(0f, 1f)] private float _scopeLevel = 1f;

            public SoundLoop Loop => _loop;
            public EventReference Event => _event;
            public float FadeInSeconds => _fadeInSeconds;
            public float FadeOutSeconds => _fadeOutSeconds;
            public float Volume => _volume;

            /// <summary>
            /// 줄여 두는 단계에 맞는 이 소리의 음량 배율을 고른다.
            /// dim을 사용하며, 배율(0~1)을 반환한다.
            /// </summary>
            public float LevelAt(LoopDim dim) => dim == LoopDim.Near ? _dimLevel : dim == LoopDim.Screen ? _screenLevel : dim == LoopDim.Scope ? _scopeLevel : _idleLevel;

            /// <summary>
            /// 깔리는 소리만 정하고 이벤트는 비운 칸을 만든다.
            /// loop를 사용하며, 새 칸을 반환한다.
            /// </summary>
            public static LoopEntry Blank(SoundLoop loop) => new LoopEntry { _loop = loop };
        }

        /// <summary>씬이 불러와질 때 바로 깔 소리 하나</summary>
        [Serializable]
        public class SceneLoopEntry
        {
            [Tooltip("씬 파일 이름 (예: FacilityEnd)")]
            [SerializeField] private string _sceneName;
            [Tooltip("그 씬이 시작될 때 깔 소리")]
            [SerializeField] private SoundLoop _loop;

            public string SceneName => _sceneName;
            public SoundLoop Loop => _loop;
        }

        // 장면 소리와 글의 순서를 고르는 값 추가
        /// <summary>장면 소리와 그 장면 글의 순서</summary>
        public enum LineTextOrder
        {
            Together,
            SoundFirst,
            PauseInText,
        }

        // 장면 소리와 글의 순서 설정 칸 추가
        /// <summary>장면 소리를 낼 때 글을 언제 찍을지 정하는 설정</summary>
        [Serializable]
        public class LineTextTiming
        {
            [Tooltip("Together: 글과 소리가 함께 나온다. SoundFirst: 소리를 내고 글은 기다린 뒤 찍힌다. PauseInText: 글이 정한 조각까지 찍히고 멈춘 자리에서 소리를 낸 뒤 기다렸다가 이어 찍힌다")]
            [SerializeField] private LineTextOrder _order;
            [Tooltip("PauseInText일 때 이 조각까지 찍고 멈춘다. 그 줄 글에 있는 그대로 적는다. 글에서 못 찾으면 1초 뒤 소리만 낸다")]
            [SerializeField] private string _pauseAfter;
            [Tooltip("소리를 내라고 한 순간부터 글이 (다시) 찍히기까지 기다리는 시간(초). 소리 칸의 기다림을 포함해 적는다")]
            [SerializeField, Min(0f)] private float _textWaitSeconds;
            // 줄 소리를 끊는 시각 칸 추가
            [Tooltip("대화 줄 소리를 낸 순간부터 끊기까지 초. 0이면 글 기다림과 같다. 독백 줄에는 쓰지 않는다")]
            [SerializeField, Min(0f)] private float _soundCutSeconds;
            // 줄 소리를 연출 편집기의 효과음 상자가 내게 하는 칸 추가
            [Tooltip("켜면 이 줄의 소리는 연출 편집기에서 그 줄에 둔 효과음 상자(이 신호의 소리 설정 규칙을 따르는 상자)가 내고, 여기서는 글 순서와 줄 소리 끊기만 정한다")]
            [SerializeField] private bool _soundFromBox;

            public LineTextOrder Order => _order;
            public bool SoundFromBox => _soundFromBox;
            public string PauseAfter => _pauseAfter;
            public float TextWaitSeconds => _textWaitSeconds;
            public float SoundCutSeconds => _soundCutSeconds > 0f ? _soundCutSeconds : _textWaitSeconds;
        }

        /// <summary>대사 장면 하나가 화면에 뜰 때 낼 소리</summary>
        [Serializable]
        public class SceneLineEntry
        {
            [Tooltip("대사 CSV의 scene 줄 id (예: special). 기다릴 때 상황 글은 @idle")]
            [SerializeField] private string _sceneId;
            [Tooltip("이 씬에서만 낸다. 비우면 모든 씬에서 낸다. 씬마다 같은 id의 글이 다를 때 쓴다")]
            [SerializeField] private string _sceneName;
            [Tooltip("그 장면 글이 뜰 때 낼 소리")]
            [SerializeField] private SoundCue _cue;
            // 소리와 글의 순서 칸 추가
            [Tooltip("소리와 그 장면 글의 순서")]
            [SerializeField] private LineTextTiming _textTiming = new LineTextTiming();

            public string SceneId => _sceneId;
            public string SceneName => _sceneName;
            public SoundCue Cue => _cue;
            public LineTextTiming TextTiming => _textTiming;
        }

        // 시작 독백 줄마다 소리를 거는 칸 추가
        /// <summary>시작 독백의 한 줄이 뜰 때 낼 소리</summary>
        [Serializable]
        public class MonologueLineEntry
        {
            [Tooltip("이 씬에서만 낸다. 비우면 모든 씬에서 낸다 (예: FacilityCall)")]
            [SerializeField] private string _sceneName;
            [Tooltip("몇 번째 독백 줄이 뜰 때 낼지. 첫 줄이 0이다 (대사 CSV의 @wake 줄 순서)")]
            [SerializeField, Min(0)] private int _lineIndex;
            [Tooltip("그 줄이 뜰 때 낼 소리. 줄이 뜬 뒤 기다릴 시간은 한 번 나는 소리 칸의 기다림으로 정한다")]
            [SerializeField] private SoundCue _cue;
            // 소리와 글의 순서 칸 추가
            [Tooltip("소리와 그 독백 줄 글의 순서")]
            [SerializeField] private LineTextTiming _textTiming = new LineTextTiming();

            public string SceneName => _sceneName;
            public int LineIndex => _lineIndex;
            public SoundCue Cue => _cue;
            public LineTextTiming TextTiming => _textTiming;
        }

        // 대화 배속별 글자 소리 간격과 크기 추가
        [Header("대화 글자 소리")]
        [Tooltip("배속 단계(1.0, 1.5, 2.0)마다 글자 소리 사이 간격(초)")]
        [SerializeField] private float[] _textBlipIntervals = { 0.09f, 0.075f, 0.065f };
        [Tooltip("독백과 대화의 모든 글자 소리에 곱하는 음량 배율. 0.251은 약 -12dB다")]
        [SerializeField, Range(0f, 1f)] private float _textBlipBaseVolume = 0.251f;
        [Tooltip("배속 단계마다 글자 소리 음량 배율")]
        [SerializeField] private float[] _textBlipVolumes = { 1f, 0.84f, 0.71f };

        public float TextBlipBaseVolume => _textBlipBaseVolume;

        /// <summary>
        /// 배속 단계의 글자 소리 간격을 찾는다.
        /// level과 _textBlipIntervals를 사용하며, 초를 반환한다. 목록이 비면 0.09초를 반환한다.
        /// </summary>
        public float TextBlipInterval(int level) => _textBlipIntervals.Length > 0 ? _textBlipIntervals[Mathf.Clamp(level, 0, _textBlipIntervals.Length - 1)] : 0.09f;

        /// <summary>
        /// 배속 단계의 글자 소리 음량 배율을 찾는다.
        /// level과 _textBlipVolumes를 사용하며, 배율을 반환한다. 목록이 비면 1을 반환한다.
        /// </summary>
        public float TextBlipVolume(int level) => _textBlipVolumes.Length > 0 ? _textBlipVolumes[Mathf.Clamp(level, 0, _textBlipVolumes.Length - 1)] : 1f;

        [Header("한 번 나는 소리")]
        [Tooltip("신호마다 낼 FMOD 이벤트, 기다림, 최소 간격. 같은 신호가 여럿이면 앞의 칸을 쓴다")]
        [SerializeField] private List<CueEntry> _cues = DefaultCues();

        [Header("깔리는 소리")]
        [Tooltip("깔리는 소리마다 낼 FMOD 이벤트와 켜고 끌 때 음량이 바뀌는 시간. 같은 소리가 여럿이면 앞의 칸을 쓴다")]
        [SerializeField] private List<LoopEntry> _loops = DefaultLoops();
        [Tooltip("깔리는 소리를 줄여 두거나 되돌릴 때 음량이 바뀌는 시간(초). 0이면 바로 바뀐다")]
        [SerializeField, Min(0f)] private float _dimFadeSeconds = 1.5f;

        [Header("씬 시작")]
        [Tooltip("씬이 불러와질 때 바로 깔 소리. 앞 씬에서 깔던 소리는 각자의 잦아드는 시간으로 줄어든다")]
        [SerializeField] private List<SceneLoopEntry> _sceneLoops = new List<SceneLoopEntry>();

        [Header("대사 장면")]
        [Tooltip("대사 장면 글이 화면에 뜰 때 낼 소리")]
        [SerializeField] private List<SceneLineEntry> _sceneLines = new List<SceneLineEntry>();

        // 시작 독백 줄 소리 목록 추가
        [Header("시작 독백")]
        [Tooltip("시작 독백의 줄이 뜰 때 낼 소리")]
        [SerializeField] private List<MonologueLineEntry> _monologueLines = new List<MonologueLineEntry>();

        [Header("끊기")]
        [Tooltip("한 번 나는 소리를 중간에 끊을 때 잦아드는 시간(초). 0이면 바로 끊는다")]
        [SerializeField, Min(0f)] private float _stopFadeSeconds = 0.15f;

        /// <summary>한 번 나는 소리를 중간에 끊을 때 잦아드는 시간(초)</summary>
        public float StopFadeSeconds => _stopFadeSeconds;

        /// <summary>깔리는 소리를 줄여 두거나 되돌릴 때 음량이 바뀌는 시간(초)</summary>
        public float DimFadeSeconds => _dimFadeSeconds;

        /// <summary>
        /// 신호의 설정 칸을 찾는다.
        /// cue와 _cues를 사용하며, 찾은 칸(없으면 null)을 반환한다.
        /// </summary>
        public CueEntry FindCue(SoundCue cue)
        {
            foreach (CueEntry e in _cues)
                if (e.Cue == cue) return e;
            return null;
        }

        /// <summary>
        /// 깔리는 소리의 설정 칸을 찾는다.
        /// loop와 _loops를 사용하며, 찾은 칸(없으면 null)을 반환한다.
        /// </summary>
        public LoopEntry FindLoop(SoundLoop loop)
        {
            foreach (LoopEntry e in _loops)
                if (e.Loop == loop) return e;
            return null;
        }

        // 상자가 씬 기본 소리로 깐 이벤트의 깔리는 소리 칸을 찾는 메서드 추가
        /// <summary>
        /// 이벤트가 같은 깔리는 소리 칸을 찾는다. 같은 이벤트가 여럿이면 앞의 칸을 쓴다.
        /// guid(FMOD 이벤트 GUID)와 _loops를 사용하며, 찾은 칸(없으면 null)을 반환한다.
        /// </summary>
        public LoopEntry FindLoopByEvent(FMOD.GUID guid)
        {
            foreach (LoopEntry e in _loops)
            {
                FMOD.GUID g = e.Event.Guid;
                if (g.Data1 == guid.Data1 && g.Data2 == guid.Data2 && g.Data3 == guid.Data3 && g.Data4 == guid.Data4) return e;
            }
            return null;
        }

        /// <summary>
        /// 씬이 시작될 때 깔 소리가 하나라도 있는지 확인한다.
        /// sceneName과 _sceneLoops를 사용하며, 있으면 true를 반환한다.
        /// </summary>
        public bool HasSceneLoops(string sceneName)
        {
            foreach (SceneLoopEntry e in _sceneLoops)
                if (e.SceneName == sceneName) return true;
            return false;
        }

        /// <summary>
        /// 씬이 시작될 때 깔 소리를 차례로 돌려준다.
        /// sceneName과 _sceneLoops를 사용하며, 그 씬의 깔리는 소리들을 반환한다.
        /// </summary>
        public IEnumerable<SoundLoop> SceneLoopsOf(string sceneName)
        {
            foreach (SceneLoopEntry e in _sceneLoops)
                if (e.SceneName == sceneName) yield return e.Loop;
        }

        /// <summary>
        /// 대사 장면 id에 정해 둔 소리를 찾는다. 씬 이름을 정해 둔 칸은 그 씬에서만 맞는다.
        /// sceneId, sceneName, _sceneLines를 사용하며, 찾았으면 true와 그 신호를 cue로, 글 순서 설정을 timing으로 반환한다.
        /// </summary>
        public bool TryGetSceneLineCue(string sceneId, string sceneName, out SoundCue cue, out LineTextTiming timing)
        {
            cue = default;
            timing = null;
            if (string.IsNullOrEmpty(sceneId)) return false;
            foreach (SceneLineEntry e in _sceneLines)
            {
                if (e.SceneId != sceneId) continue;
                if (!string.IsNullOrEmpty(e.SceneName) && e.SceneName != sceneName) continue;
                cue = e.Cue;
                timing = e.TextTiming;
                return true;
            }
            return false;
        }

        // 같은 순간에 이 소리를 끊는 신호 찾기 추가
        /// <summary>
        /// cue를 끊는 칸이 있는 신호들을 cutters에 담는다.
        /// cue와 _cues를 사용하며, cutters를 비운 뒤 채운다.
        /// </summary>
        public void CollectCutters(SoundCue cue, List<SoundCue> cutters)
        {
            cutters.Clear();
            foreach (CueEntry e in _cues)
                if (e.Cuts.Contains(cue)) cutters.Add(e.Cue);
        }

        // 시작 독백 줄 번호로 소리를 찾는 메서드 추가
        /// <summary>
        /// 시작 독백 줄 번호에 정해 둔 소리를 찾는다. 씬 이름을 정해 둔 칸은 그 씬에서만 맞는다.
        /// lineIndex, sceneName, _monologueLines를 사용하며, 찾았으면 true와 그 신호를 cue로, 글 순서 설정을 timing으로 반환한다.
        /// </summary>
        public bool TryGetMonologueLineCue(int lineIndex, string sceneName, out SoundCue cue, out LineTextTiming timing)
        {
            cue = default;
            timing = null;
            foreach (MonologueLineEntry e in _monologueLines)
            {
                if (e.LineIndex != lineIndex) continue;
                if (!string.IsNullOrEmpty(e.SceneName) && e.SceneName != sceneName) continue;
                cue = e.Cue;
                timing = e.TextTiming;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 시작 독백에서 지정한 SoundCue에 맞춰 둔 글 순서 설정(TextTiming)을 찾는다.
        /// cue, sceneName, _monologueLines를 사용하며, 찾았으면 true와 timing을 반환한다.
        /// </summary>
        public bool TryGetMonologueCueTiming(SoundCue cue, string sceneName, out LineTextTiming timing)
        {
            timing = null;
            foreach (MonologueLineEntry e in _monologueLines)
            {
                if (e.Cue != cue) continue;
                if (!string.IsNullOrEmpty(e.SceneName) && e.SceneName != sceneName) continue;
                timing = e.TextTiming;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 애셋을 처음 만들 때 모든 신호의 빈 칸을 채운다.
        /// SoundCue의 값들을 사용하며, 신호마다 이벤트가 빈 칸 목록을 반환한다.
        /// </summary>
        private static List<CueEntry> DefaultCues()
        {
            List<CueEntry> list = new List<CueEntry>();
            foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue))) list.Add(CueEntry.Blank(cue));
            return list;
        }

        /// <summary>
        /// 애셋을 처음 만들 때 모든 깔리는 소리의 빈 칸을 채운다.
        /// SoundLoop의 값들을 사용하며, 소리마다 이벤트가 빈 칸 목록을 반환한다.
        /// </summary>
        private static List<LoopEntry> DefaultLoops()
        {
            List<LoopEntry> list = new List<LoopEntry>();
            foreach (SoundLoop loop in Enum.GetValues(typeof(SoundLoop))) list.Add(LoopEntry.Blank(loop));
            return list;
        }
    }
}

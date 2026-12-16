using System;
using System.Collections.Generic;

using UnityEngine;

using FMODUnity;

namespace EyeMaze
{
    /// <summary>음악 상자가 하는 일</summary>
    public enum FxMusicMode
    {
        [InspectorName("이 음악으로 바꾸기")] Change,
        [InspectorName("음악 끄기")] Stop,
        [InspectorName("대사 동안 음악 줄이기")] Duck,
    }

    /// <summary>환경음 상자가 하는 일</summary>
    public enum FxAmbienceMode
    {
        [InspectorName("깔기")] Start,
        [InspectorName("끄기")] Stop,
    }

    /// <summary>
    /// 대사 줄에 붙이는 소리 상자. 연출 효과와 같은 표에 저장되고, 시작 시각이 되면 소리 재생기에 소리를 내거나 바꾸라고 한다.
    /// 그림을 그리지 않으므로 대상은 늘 화면 전체이고, 미리보기 소리는 게임 소리와 따로 낸다.
    /// </summary>
    [Serializable]
    public abstract class FxSoundEffect : FxEffect
    {
        // 공통 길이 값이 받는 가장 짧은 길이와, 길이가 맞다고 볼 차이.
        private const float MIN_LENGTH_SECONDS = 0.01f;
        private const float LENGTH_TOLERANCE_SECONDS = 0.001f;

        private static readonly string[] _baseFields = { "_start" };

        public override FxCategory Category => FxCategory.Sound;
        public override bool SupportsElement => false;
        public override bool HasReturnOption => false;
        /// <summary>세기 곡선으로 동작하는지. 대사 동안 음악 줄이기만 곡선을 쓰고, 나머지는 시작 시각에 한 번 일한다</summary>
        public virtual bool UsesEnvelope => false;
        /// <summary>한 번 나고 끝나는 소리인지. 미리보기 중에는 게임 쪽의 한 번 나는 소리를 내지 않는다</summary>
        public virtual bool IsOneShot => false;

        /// <summary>
        /// index번째로 소리를 낼 때를 구한다. 기본은 시작 시각에 한 번이다.
        /// index, matched(맞출 효과, 없으면 null)를 사용하며, 낼 소리가 있으면 true와 효과 시작 기준 시각, 음량 배율을 반환한다.
        /// </summary>
        public virtual bool TryGetShot(int index, FxEffect matched, out float at, out float volumeScale)
        {
            at = Start;
            volumeScale = 1f;
            return index == 0;
        }

        /// <summary>
        /// 소리 재생기에 이 상자의 일을 시킨다.
        /// preview(편집기 미리보기인지), volumeScale(음량 배율), lateSeconds(예정 시각보다 늦은 초)를 사용하며, 소리 재생기의 소리를 바꾼다.
        /// </summary>
        public abstract void Fire(bool preview, float volumeScale, float lateSeconds);

        /// <summary>
        /// 편집기 상자에서 지금 하는 일에 쓰지 않는 값 칸인지 본다. 공통 칸은 시작만 보이고, 상속한 클래스가 자기 칸을 고른다.
        /// name(값 칸의 필드 이름)을 사용하며, 숨길 칸이면 true를 반환한다.
        /// </summary>
        public virtual bool HidesField(string name)
        {
            return Array.IndexOf(_baseFields, name) < 0;
        }

        /// <summary>
        /// 시간 줄에 보일 길이를 소리 길이에 맞춘다. 세기 곡선을 쓰는 상자는 자기 시간 칸을 쓰므로 바꾸지 않는다.
        /// eventSeconds(고른 소리의 길이, 모르면 0)를 사용하며, 공통 길이 값을 바꾼다.
        /// </summary>
        public void FitLength(float eventSeconds)
        {
            if (UsesEnvelope) return;
            SetDuration(LengthFor(eventSeconds));
        }

        /// <summary>
        /// 시간 줄 길이가 고른 소리의 길이에 맞는지 본다. 같은 이름으로 덮어써 소리 길이만 바뀐 상자를 찾을 때 쓴다.
        /// eventSeconds(고른 소리의 길이)를 사용하며, 맞거나 세기 곡선을 쓰는 상자면 true를 반환한다.
        /// </summary>
        public bool FitsLength(float eventSeconds)
        {
            return UsesEnvelope || Mathf.Abs(Duration - Mathf.Max(MIN_LENGTH_SECONDS, LengthFor(eventSeconds))) < LENGTH_TOLERANCE_SECONDS;
        }

        /// <summary>
        /// 시간 줄에 보일 길이를 구한다. 기본은 소리 길이이고, 모르면 1초다.
        /// eventSeconds를 사용하며, 초를 반환한다.
        /// </summary>
        protected virtual float LengthFor(float eventSeconds)
        {
            return eventSeconds > 0f ? eventSeconds : 1f;
        }
    }

    /// <summary>
    /// 효과음: 줄이 뜨고 시작 시각에 소리를 한 번 낸다. 높낮이를 조금씩 흔들 수 있고,
    /// "효과에 맞추기"를 켜면 같은 줄의 고른 효과가 시작하고 되풀이될 때마다 그 효과의 세기만큼 낸다.
    /// </summary>
    [Serializable]
    public class FxSfx : FxSoundEffect
    {
        private const float SEMITONES_PER_OCTAVE = 12f;

        [Header("소리")]
        [SerializeField] private EventReference _event;
        [FxLabel("음량", 0f, 1f)]
        [SerializeField] private float _volume = 1f;
        [FxLabel("높낮이 흔들기(반음)", 0f, 3f)]
        [SerializeField] private float _pitchJitter;
        [FxLabel("효과에 맞추기")]
        [SerializeField] private bool _matchEffect;
        [SerializeField, HideInInspector] private string _matchKey = "";
        [FxLabel("소리 설정 규칙 따르기")]
        [Tooltip("켜면 게임에서 낼 때 고른 신호의 소리 설정 규칙(같은 소리 최소 간격, 함께 나면 끊는 소리, 뒤 글 기다림)을 따르고, 대사 장면·시작 독백 줄의 줄 소리가 된다. 미리보기는 규칙 없이 바로 낸다")]
        [SerializeField] private bool _useCueRule;
        [FxLabel("따를 신호")]
        [SerializeField] private SoundCue _ruleCue;

        public override string DisplayName => "효과음";
        public override bool IsOneShot => true;
        public EventReference Event => _event;
        public float Volume => _volume;
        public bool MatchEffect => _matchEffect;
        public bool UseCueRule => _useCueRule;
        public SoundCue RuleCue => _ruleCue;
        /// <summary>맞출 효과의 이름표</summary>
        public string MatchKey { get => _matchKey; set => _matchKey = value ?? ""; }

        /// <summary>
        /// 처음 길이를 넣는다. 소리를 고르면 편집기가 소리 길이로 바꾼다.
        /// 입력값은 없으며, 공통 시간 값을 바꾼다.
        /// </summary>
        public FxSfx()
        {
            SetFixedLength(1f, 0f, 0f);
        }

        /// <summary>
        /// 맞추던 효과가 지워졌을 때 맞추기를 끈다. 그 뒤로는 이 상자의 시작 시각에 한 번 낸다.
        /// 입력값은 없으며, _matchEffect와 _matchKey를 바꾼다.
        /// </summary>
        public void ClearMatch()
        {
            _matchEffect = false;
            _matchKey = "";
        }

        /// <summary>
        /// 약·중·강에 맞춰 음량을 넣는다.
        /// level을 사용하며, _volume을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _volume = 0.5f; break;
                case FxLevel.Mid: _volume = 0.8f; break;
                default: _volume = 1f; break;
            }
        }

        /// <summary>
        /// 소리를 낼 때를 구한다. 맞추기를 켰고 맞출 효과가 있으면 그 효과의 시작과 되풀이마다, 아니면 이 상자의 시작에 한 번이다.
        /// 맞출 효과를 눈 아이콘으로 꺼 두면 그 효과가 보이지 않으므로 소리도 내지 않는다.
        /// index, matched를 사용하며, 낼 소리가 있으면 true와 시각, 맞출 효과의 세기로 정한 음량 배율을 반환한다.
        /// </summary>
        public override bool TryGetShot(int index, FxEffect matched, out float at, out float volumeScale)
        {
            if (!_matchEffect || matched == null) return base.TryGetShot(index, matched, out at, out volumeScale);
            at = matched.Start + index * matched.RepeatInterval;
            volumeScale = Mathf.Clamp01(matched.Intensity);
            return matched.Enabled && index < matched.RepeatCount;
        }

        /// <summary>
        /// 같은 줄의 효과 중 맞출 효과를 찾는다. 연출 재생기와 편집기 시간 줄이 같은 규칙으로 찾는다.
        /// effects(같은 줄의 효과 목록)를 사용하며, 맞추기가 켜져 있고 이름표가 같은 효과가 있으면 그 효과를, 아니면 null을 반환한다.
        /// </summary>
        public FxEffect FindMatched(IReadOnlyList<FxEffect> effects)
        {
            if (!_matchEffect || string.IsNullOrEmpty(_matchKey) || effects == null) return null;
            foreach (FxEffect other in effects)
            {
                if (other != null && other != this && other.Key == _matchKey) return other;
            }
            return null;
        }

        /// <summary>
        /// 시간 줄에 보일 시작 시각을 구한다. 맞출 효과가 있으면 소리가 나는 그 효과의 시작이고, 아니면 이 상자의 시작이다.
        /// matched(FindMatched로 찾은 효과, 없으면 null)를 사용하며, 줄 기준 초를 반환한다.
        /// </summary>
        public float ShownStart(FxEffect matched)
        {
            return _matchEffect && matched != null ? matched.Start : Start;
        }

        /// <summary>
        /// 시간 줄에 보일 길이를 구한다. 맞출 효과가 있으면 그 효과의 마지막 되풀이에서 낸 소리가 끝날 때까지이고, 아니면 이 상자의 길이다.
        /// matched(FindMatched로 찾은 효과, 없으면 null)를 사용하며, 초를 반환한다.
        /// </summary>
        public float ShownLength(FxEffect matched)
        {
            if (!_matchEffect || matched == null) return Duration;
            return Mathf.Max(matched.RepeatCount - 1, 0) * matched.RepeatInterval + Duration;
        }

        /// <summary>
        /// 소리를 한 번 낸다. 높낮이 흔들기만큼 위아래로 무작위로 바꾼다. 규칙 따르기를 켰으면 게임에서는 고른 신호의 소리 설정 규칙을 따른다.
        /// preview, volumeScale, 음량, 높낮이 흔들기, 규칙 따르기와 따를 신호를 사용하며, 소리 재생기에 이 상자의 소리를 더한다. 늦은 초는 쓰지 않는다.
        /// </summary>
        public override void Fire(bool preview, float volumeScale, float lateSeconds)
        {
            float semitones = _pitchJitter > 0f ? UnityEngine.Random.Range(-_pitchJitter, _pitchJitter) : 0f;
            // 중간에 멈춘 게임 순간이 이 상자 소리만 끌 수 있게 상자를 넘긴다.
            GameSound.PlayBoxSound(_event, _volume * volumeScale, Mathf.Pow(2f, semitones / SEMITONES_PER_OCTAVE), preview, this, _useCueRule, _ruleCue);
        }

        /// <summary>
        /// 효과음 상자에 보일 칸을 고른다. 맞추기를 켜면 시작 시각은 맞출 효과가 정하므로 숨긴다.
        /// name을 사용하며, 숨길 칸이면 true를 반환한다.
        /// </summary>
        public override bool HidesField(string name)
        {
            switch (name)
            {
                case "_start": return _matchEffect;
                case "_event":
                case "_volume":
                case "_pitchJitter":
                case "_matchEffect":
                case "_useCueRule":
                    return false;
                case "_ruleCue":
                    return !_useCueRule;
                default:
                    return true;
            }
        }
    }

    /// <summary>
    /// 음악: 이 줄부터 음악을 바꾸거나 끄고, 또는 이 줄이 떠 있는 동안 음악을 줄인다.
    /// 바꾼 음악은 다음 줄로 넘어가도 계속 깔리고, 나중에 건 음악(코드가 건 음악 포함)이 이긴다.
    /// </summary>
    [Serializable]
    public class FxMusic : FxSoundEffect
    {
        private const float HOLD_AFTER_FADE_SECONDS = 1f;

        [Header("소리")]
        [FxLabel("하는 일")]
        [SerializeField] private FxMusicMode _mode = FxMusicMode.Change;
        [SerializeField] private EventReference _event;
        [FxLabel("음량", 0f, 1f)]
        [SerializeField] private float _volume = 1f;
        [FxLabel("바뀌는 시간(초)", 0f, 10f)]
        [SerializeField] private float _fadeSeconds = 2f;
        [FxLabel("줄인 음량", 0f, 1f)]
        [SerializeField] private float _duckLevel = 0.4f;
        [FxLabel("씬 기본 소리로 깔기")]
        [Tooltip("켜면 게임에서 이 음악을 코드가 깐 음악처럼 그 씬의 기본 소리로 깐다. 효과 없애기와 장면 가기가 되살리고, 씬이 바뀔 때 줄어든다. 미리보기는 보통 상자처럼 낸다")]
        [SerializeField] private bool _sceneBase;

        public override string DisplayName => "음악";
        /// <summary>줄이기는 다음 줄에서 되돌아가므로 Return을 고를 수 있다. 끄면 Reset이 풀 때까지 줄인 채로 둔다</summary>
        public override bool HasReturnOption => _mode == FxMusicMode.Duck;
        public override bool UsesEnvelope => _mode == FxMusicMode.Duck;
        public FxMusicMode Mode => _mode;
        public EventReference Event => _event;
        public float Volume => _volume;

        /// <summary>
        /// 줄이기를 고르면 쓸 처음 시간을 넣는다. 0.3초 동안 줄이고 다음 줄이 뜨면 0.6초 동안 되돌린다.
        /// 입력값은 없으며, 공통 시간 값과 Return을 바꾼다.
        /// </summary>
        public FxMusic()
        {
            Return = true;
            SetHoldUntilNextLine(0.3f, 0.6f);
            SetDuration(_fadeSeconds + HOLD_AFTER_FADE_SECONDS);
        }

        /// <summary>
        /// 약·중·강에 맞춰 바뀌는 시간이나 줄인 음량을 넣는다. 바꾸기와 끄기는 약이 빠르고, 줄이기는 강이 더 많이 줄인다.
        /// level을 사용하며, _fadeSeconds와 _duckLevel을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _fadeSeconds = 1f; _duckLevel = 0.7f; break;
                case FxLevel.Mid: _fadeSeconds = 2f; _duckLevel = 0.45f; break;
                default: _fadeSeconds = 4f; _duckLevel = 0.2f; break;
            }
            FitLength(0f);
        }

        /// <summary>
        /// 줄이기의 세기 곡선 값을 음악 음량 배율로 바꾼다. 곡선이 끝까지 올라가면 줄인 음량이 된다.
        /// envelope(0~1)과 _duckLevel을 사용하며, 0~1 배율을 반환한다.
        /// </summary>
        public float DuckMultiplier(float envelope)
        {
            return 1f - Mathf.Clamp01(envelope) * (1f - _duckLevel);
        }

        /// <summary>
        /// 바꾸기면 음악을 바뀌는 시간에 걸쳐 바꾸고, 끄기면 그 시간 동안 줄여 끈다. 줄이기는 세기 곡선으로 하므로 여기서는 하지 않는다.
        /// 씬 기본 소리로 깔기를 켠 바꾸기는 게임에서 그 음악을 씬 기본 소리로 깐다.
        /// preview와 하는 일, 소리, 음량, 바뀌는 시간, 씬 기본 소리 칸, lateSeconds를 사용하며, 소리 재생기의 음악을 바꾼다. 늦은 만큼 바뀐 자리부터 잇는다(씬 기본 소리는 처음부터 키운다).
        /// </summary>
        public override void Fire(bool preview, float volumeScale, float lateSeconds)
        {
            // 씬 기본 소리로 까는 음악은 코드가 깐 음악과 같은 쪽에 깐다.
            if (_mode == FxMusicMode.Change && _sceneBase && !preview) GameSound.StartBaseLoop(_event, _fadeSeconds, _volume * volumeScale, true);
            else if (_mode == FxMusicMode.Change) GameSound.SetBoxMusic(_event, _fadeSeconds, _volume * volumeScale, this, preview, lateSeconds);
            else if (_mode == FxMusicMode.Stop) GameSound.StopMusic(_fadeSeconds, preview, false, lateSeconds);
        }

        /// <summary>
        /// 하는 일에 따라 보일 칸을 고른다. 줄이기는 공통 시간 칸(들어가는·나가는 시간, 다음 줄까지, 길이)을 쓴다.
        /// name과 _mode를 사용하며, 숨길 칸이면 true를 반환한다.
        /// </summary>
        public override bool HidesField(string name)
        {
            switch (name)
            {
                case "_start":
                case "_mode":
                    return false;
                case "_event":
                case "_volume":
                case "_sceneBase":
                    return _mode != FxMusicMode.Change;
                case "_fadeSeconds":
                    return _mode == FxMusicMode.Duck;
                case "_duckLevel":
                case "_easeIn":
                case "_easeOut":
                case "_untilNextLine":
                case "_duration":
                    return _mode != FxMusicMode.Duck;
                default:
                    return true;
            }
        }

        /// <summary>
        /// 시간 줄 길이를 바뀌는 시간과 그 뒤 1초로 한다. 미리보기가 바뀐 음악을 잠깐 들려준 뒤 다시 돈다.
        /// eventSeconds는 쓰지 않으며, 초를 반환한다.
        /// </summary>
        protected override float LengthFor(float eventSeconds)
        {
            return _fadeSeconds + HOLD_AFTER_FADE_SECONDS;
        }
    }

    /// <summary>
    /// 환경음: 빗소리 같은 깔리는 소리를 이 줄부터 깔거나 끈다. 깐 소리는 다음 줄로 넘어가도 계속 깔린다.
    /// 끄기에서 소리를 비워 두면 상자가 깐 환경음을 모두 끈다.
    /// </summary>
    [Serializable]
    public class FxAmbience : FxSoundEffect
    {
        private const float HOLD_AFTER_FADE_SECONDS = 1f;

        [Header("소리")]
        [FxLabel("하는 일")]
        [SerializeField] private FxAmbienceMode _mode = FxAmbienceMode.Start;
        [SerializeField] private EventReference _event;
        [FxLabel("음량", 0f, 1f)]
        [SerializeField] private float _volume = 1f;
        [FxLabel("바뀌는 시간(초)", 0f, 10f)]
        [SerializeField] private float _fadeSeconds = 1.5f;
        [FxLabel("씬 기본 소리로 깔기")]
        [Tooltip("깔기에서 켜면 게임에서 이 소리를 코드가 깐 소리처럼 그 씬의 기본 소리로 깐다. 효과 없애기와 장면 가기가 되살리고, 씬이 바뀔 때 줄어든다. 끄기에서 켜면 그렇게 깐 소리를 되살리지 않게 아주 끈다. 미리보기는 보통 상자처럼 낸다")]
        [SerializeField] private bool _sceneBase;

        public override string DisplayName => "환경음";
        public FxAmbienceMode Mode => _mode;
        public EventReference Event => _event;
        public float Volume => _volume;

        /// <summary>
        /// 처음 길이를 바뀌는 시간과 그 뒤 1초로 넣는다.
        /// 입력값은 없으며, 공통 길이 값을 바꾼다.
        /// </summary>
        public FxAmbience()
        {
            SetFixedLength(_fadeSeconds + HOLD_AFTER_FADE_SECONDS, 0f, 0f);
        }

        /// <summary>
        /// 약·중·강에 맞춰 바뀌는 시간을 넣는다. 약이 빠르다.
        /// level을 사용하며, _fadeSeconds와 공통 길이 값을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _fadeSeconds = 0.5f; break;
                case FxLevel.Mid: _fadeSeconds = 1.5f; break;
                default: _fadeSeconds = 4f; break;
            }
            FitLength(0f);
        }

        /// <summary>
        /// 깔기면 소리를 바뀌는 시간 동안 키우며 깔고, 끄기면 그 시간 동안 줄여 끈다.
        /// 씬 기본 소리 칸을 켰으면 게임에서 깔기는 씬 기본 소리로 깔고, 끄기는 그 소리를 되살리지 않게 아주 끈다(소리를 비운 끄기는 보통 끄기와 같다).
        /// preview와 하는 일, 소리, 음량, 바뀌는 시간, 씬 기본 소리 칸, lateSeconds를 사용하며, 소리 재생기의 환경음을 바꾼다. 늦은 만큼 바뀐 자리부터 잇는다(씬 기본 소리는 처음부터 바꾼다).
        /// </summary>
        public override void Fire(bool preview, float volumeScale, float lateSeconds)
        {
            // 씬 기본 소리는 코드가 깐 소리와 같은 쪽에서 깔고 끈다.
            bool sceneBase = _sceneBase && !preview && !_event.IsNull;
            if (_mode == FxAmbienceMode.Start && sceneBase) GameSound.StartBaseLoop(_event, _fadeSeconds, _volume * volumeScale, false);
            else if (_mode == FxAmbienceMode.Start) GameSound.StartBoxAmbience(_event, _fadeSeconds, _volume * volumeScale, this, preview, lateSeconds);
            else if (sceneBase) GameSound.StopBaseLoop(_event, _fadeSeconds);
            else GameSound.StopAmbience(_event, _fadeSeconds, preview, lateSeconds);
        }

        /// <summary>
        /// 하는 일에 따라 보일 칸을 고른다. 끄기는 음량을 쓰지 않는다.
        /// name과 _mode를 사용하며, 숨길 칸이면 true를 반환한다.
        /// </summary>
        public override bool HidesField(string name)
        {
            switch (name)
            {
                case "_start":
                case "_mode":
                case "_event":
                case "_fadeSeconds":
                case "_sceneBase":
                    return false;
                case "_volume":
                    return _mode != FxAmbienceMode.Start;
                default:
                    return true;
            }
        }

        /// <summary>
        /// 시간 줄 길이를 바뀌는 시간과 그 뒤 1초로 한다.
        /// eventSeconds는 쓰지 않으며, 초를 반환한다.
        /// </summary>
        protected override float LengthFor(float eventSeconds)
        {
            return _fadeSeconds + HOLD_AFTER_FADE_SECONDS;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 한 글자씩 찍히는 글 연출. 글이 바뀌면 빠르게 한 글자씩 보여준다.
    /// 마침표·쉼표 뒤에서 살짝 멈추고, 아직 안 나온 글자는 투명하게 깔아 둬서 줄바꿈이 도중에 튀지 않는다.
    /// 에디트 모드에서는 바로 전부 보여준다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class Typewriter : MonoBehaviour
    {
        // 글 중간 멈춤 요청 묶음 추가
        /// <summary>글이 어느 조각까지 찍히면 멈추고 소리를 낼지 담은 요청</summary>
        private class PauseRequest
        {
            public string After;
            public float WaitSeconds;
            public Action OnReach;
            public float ExpireAt;
        }

        // 아직 안 찍힌 글을 투명하게 까는 색 태그 추가
        private const string HIDDEN_COLOR_TAG = "<color=#00000000>";

        private static readonly List<Typewriter> _active = new List<Typewriter>();
        // 소리를 먼저 낼 때 모든 글 찍기를 기다리게 하는 시각 추가
        private static float _heldUntil;
        // 한 번에 보여 준 프레임 추가
        private static int _skippedFrame = -1;
        // 아직 글이 오지 않은 글 중간 멈춤 요청 추가
        private static PauseRequest _pendingPause;

        [Header("속도")]
        [Tooltip("초당 찍히는 글자 수")]
        [SerializeField, FormerlySerializedAs("charsPerSecond")] private float _charsPerSecond = 40f;
        [Tooltip("마침표·쉼표·물음표 뒤에서 멈추는 시간(초)")]
        [SerializeField, FormerlySerializedAs("punctuationPause")] private float _punctuationPause = 0.12f;
        // 대화 배속을 따르는 칸 표시 추가
        [Tooltip("켜면 대화 배속을 따르고 글자 소리를 배속별 간격과 크기로 낸다. 독백은 끈다")]
        [SerializeField] private bool _useSpeedSetting;

        [NonSerialized] private Text _text;
        [NonSerialized] private string _target = "";
        [NonSerialized] private int _shown;
        [NonSerialized] private float _timer;
        // 배속 칸에서 아직 소리를 내지 않은 글자가 있는지 추가
        [NonSerialized] private bool _blipPending;
        // 글 중간에서 멈추고 소리를 내는 상태 추가
        [NonSerialized] private PauseRequest _pause;
        [NonSerialized] private int _pauseIndex = -1;
        [NonSerialized] private float _pausedUntil;
        // 글자 찍기가 꺼진 칸을 기다림 동안만 잠시 켜 둔 상태 추가
        [NonSerialized] private bool _instant;
        // 지금 나온 줄의 시작 시각, 다 찍힌 시각, 건너뜀 여부 (줄이 없으면 시작 시각이 음수)
        [NonSerialized] private float _lineStart = -1f;
        [NonSerialized] private float _lineTyped = -1f;
        [NonSerialized] private bool _lineSkipped;
        // 글자 수가 그대로인 프레임에 중간까지 보인 글을 다시 만들지 않도록 마지막으로 만든 글 추가
        [NonSerialized] private string _partial;
        [NonSerialized] private string _partialTarget;
        [NonSerialized] private int _partialShown = -1;

        public bool IsTyping => Application.isPlaying && isActiveAndEnabled && _shown < _target.Length;

        // 이번 프레임에 한 번에 보여 줬는지 묻는 프로퍼티 추가
        public static bool SkippedThisFrame => _skippedFrame == Time.frameCount;

        public static bool AnyTyping
        {
            get
            {
                foreach (Typewriter t in _active) if (t != null && t.IsTyping) return true;
                return false;
            }
        }

        void OnEnable()
        {
            if (!_active.Contains(this)) _active.Add(this);
            _text = GetComponent<Text>();
        }

        void OnDisable()
        {
            _active.Remove(this);
            EndLineMetric();
            Complete();
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            // 글이 오지 않은 멈춤 요청이 오래되면 소리만 내도록 추가
            ExpirePendingPause();
            if (_shown >= _target.Length)
            {
                MarkLineTyped(false);
                EndInstant();
                return;
            }
            // 상담 기록 홀로그램 큰 창이 열린 동안 글자 찍기를 멈추도록 조건 추가
            if (ModalInput.IsOpen(Modal.Hologram)) return;
            // 소리를 먼저 내는 동안과 글 중간에서 소리를 기다리는 동안 찍기를 멈추도록 추가
            // 글 기다림은 편집기 멈춤 동안 서는 시계로 세어, 멈춘 동안 소리는 멈췄는데 기다림만 지나가 버리지 않게 한다.
            float now = PauseClock.Now;
            if (now < _heldUntil || now < _pausedUntil) return;
            // 글자 찍기가 꺼진 칸은 기다림이 끝나면 멈출 자리나 끝까지 한 번에 보이도록 추가
            if (_instant)
            {
                _shown = _pauseIndex >= 0 ? _pauseIndex : _target.Length;
                if (_shown == _pauseIndex) ReachPause(now);
                Apply();
                if (_shown >= _target.Length) EndInstant();
                return;
            }
            _timer += Time.unscaledDeltaTime;
            // 배속 칸은 글자 간격과 문장부호 쉼을 배속만큼 줄인다.
            float speed = _useSpeedSetting ? TextSpeed.Multiplier : 1f;
            float interval = 1f / (Mathf.Max(1f, _charsPerSecond) * speed);
            while (_timer >= interval && _shown < _target.Length)
            {
                // 서식 태그는 시간을 쓰지 않고 건너뜀
                SkipTags();
                if (_shown >= _target.Length) break;
                _timer -= interval;
                _shown++;
                char c = _target[_shown - 1];
                if (".,!?…".IndexOf(c) >= 0) _timer -= _punctuationPause / speed;
                // 보이는 글자가 찍힐 때만 글자 소리를 낸다. 빈칸과 서식 태그의 글자에는 내지 않는다.
                if (!char.IsWhiteSpace(c) && !InTag(_shown - 1))
                {
                    if (_useSpeedSetting) _blipPending = true;
                    else GameSound.Play(SoundCue.TextBlip);
                }
                // 멈출 조각의 끝 글자가 찍히면 소리를 내고 기다리도록 추가
                if (_shown == _pauseIndex) { ReachPause(now); break; }
            }
            SkipTags();
            // 배속 칸의 글자 소리는 글자 수가 아니라 정한 시간 간격으로 낸다.
            if (_blipPending && GameSound.TryPlayTextBlip(TextSpeed.Level)) _blipPending = false;
            Apply();
        }

        /// <summary>
        /// 새 줄이 나온 시각을 기록한다.
        /// 현재 시각을 _lineStart에 두고 다 찍힘과 건너뜀 상태를 비운다.
        /// </summary>
        private void BeginLineMetric()
        {
            _lineStart = Time.realtimeSinceStartup;
            _lineTyped = -1f;
            _lineSkipped = false;
        }

        /// <summary>
        /// 줄이 다 찍힌 시각을 처음 한 번만 기록한다.
        /// skipped(찍는 도중 건너뛰었는지)를 사용하며, 줄이 없거나 이미 기록했으면 아무것도 하지 않는다.
        /// </summary>
        private void MarkLineTyped(bool skipped)
        {
            if (_lineStart < 0f || _lineTyped >= 0f) return;
            _lineTyped = Time.realtimeSinceStartup;
            _lineSkipped = skipped;
        }

        /// <summary>
        /// 지금 나온 줄이 있으면 나온 뒤 지난 시간과 찍는 데 걸린 시간을 로그로 남기고 줄을 비운다.
        /// 줄이 없으면 아무것도 하지 않는다.
        /// </summary>
        private void EndLineMetric()
        {
            if (_lineStart < 0f) return;
            float now = Time.realtimeSinceStartup;
            float typed = _lineTyped >= 0f ? _lineTyped : now;
            PlayMetrics.Line(name, now - _lineStart, typed - _lineStart, _lineSkipped);
            _lineStart = -1f;
        }

        /// <summary>
        /// 찍히고 있는 모든 글을 한 번에 끝까지 보여준다.
        /// 입력값은 없으며, 활성화된 모든 Typewriter를 완료 상태로 바꾼다.
        /// </summary>
        public static void SkipAll()
        {
            foreach (Typewriter t in _active) if (t != null) t.Complete();
            _skippedFrame = Time.frameCount;
        }

        /// <summary>
        /// Text에 Typewriter가 있으면 한 글자씩, 없으면 바로 글을 쓴다.
        /// t, s를 사용하며, Text의 글 또는 Typewriter의 목표 글을 바꾼다.
        /// </summary>
        public static void SetText(Text t, string s)
        {
            if (t == null) return;
            s = s ?? "";
            Typewriter tw = t.GetComponent<Typewriter>();
            if (tw != null && tw.enabled) tw.SetTarget(s);
            // 글자 찍기가 꺼진 칸도 소리를 먼저 내는 동안이나 글 중간 멈춤에서는 글을 늦춰 보이도록 추가
            else if (tw != null && t.text != s && tw.ShouldWaitFor(s)) tw.BeginInstant(s);
            else if (t.text != s) t.text = s;
        }

        /// <summary>
        /// 새로 찍을 글을 정하고 처음부터 찍기 시작한다. 같은 글이면 무시한다.
        /// s를 사용하며, _target과 진행 상태를 바꾼다.
        /// </summary>
        public void SetTarget(string s)
        {
            s = s ?? "";
            if (s == _target) return;
            EndLineMetric();
            _target = s;
            if (Application.isPlaying && s.Length > 0) BeginLineMetric();
            _timer = 0f;
            _blipPending = false;
            _shown = Application.isPlaying && isActiveAndEnabled ? 0 : s.Length;
            // 앞 글의 멈춤을 지우고, 기다리던 멈춤 요청이 이 글에 맞으면 붙이도록 추가
            _pause = null;
            _pauseIndex = -1;
            _pausedUntil = 0f;
            if (_pendingPause != null && TryAttach(_pendingPause)) _pendingPause = null;
            Apply();
        }

        /// <summary>
        /// 지금 글을 끝까지 바로 보여준다. 글자를 찍는 칸에서 아직 멈출 자리 전이면 그 자리까지만 보여 주고 그 자리의 소리를 낸다.
        /// _pause와 _pauseIndex를 사용하며, _shown을 글 길이나 멈출 자리로 바꾼다.
        /// </summary>
        public void Complete()
        {
            _blipPending = false;
            MarkLineTyped(_shown < _target.Length);
            // 멈출 자리 전에 누르면 그 자리까지만 보이고 거기서 소리를 내도록 추가
            // 대화 배속 칸은 중간 멈춤이 있어도 한 번에 다 보인다.
            if (_pause != null && !_instant && !_useSpeedSetting && _pauseIndex > _shown)
            {
                _shown = _pauseIndex;
                ReachPause(PauseClock.Now);
                Apply();
                return;
            }
            _shown = _target.Length;
            // 멈출 자리 전에 한 번에 보이면 그 자리의 소리를 바로 내도록 추가
            _pausedUntil = 0f;
            if (_pause != null) ReachPause(PauseClock.Now);
            Apply();
        }

        // 소리를 먼저 낼 때 글을 기다리게 하는 메서드 추가
        /// <summary>
        /// 모든 글 찍기를 지금부터 seconds 동안 멈춘다. 이미 더 길게 멈춰 있으면 그대로 둔다.
        /// seconds를 사용하며, _heldUntil을 바꾼다.
        /// </summary>
        public static void HoldAll(float seconds)
        {
            if (seconds <= 0f) return;
            _heldUntil = Mathf.Max(_heldUntil, PauseClock.Now + seconds);
        }

        // 대화가 다음 줄로 넘어가면 앞 줄 소리에 건 글 기다림을 푸는 메서드 추가
        /// <summary>
        /// HoldAll로 건 글 찍기 기다림을 지금 푼다.
        /// 입력값은 없으며, _heldUntil을 지운다.
        /// </summary>
        public static void ReleaseHold()
        {
            _heldUntil = 0f;
        }

        // 글 중간에서 멈추고 소리를 내는 메서드 추가
        /// <summary>
        /// 찍히는 글이 after 조각까지 찍힌 순간 onReach를 부르고 그때부터 seconds 동안 멈춘다.
        /// 지금 찍히는 글에 조각이 없으면 다음에 오는 글에 붙이고, 1초 안에 맞는 글이 오지 않으면 onReach만 부른다.
        /// after, seconds, onReach를 사용하며, 맞는 Typewriter의 멈춤 상태 또는 _pendingPause를 바꾼다.
        /// </summary>
        public static void PauseAfter(string after, float seconds, Action onReach)
        {
            PauseRequest req = new PauseRequest { After = after, WaitSeconds = seconds, OnReach = onReach, ExpireAt = PauseClock.Now + 1f };
            foreach (Typewriter t in _active)
                if (t != null && t.TryAttach(req)) return;
            FirePendingPause();
            _pendingPause = req;
        }

        // 멈춤 요청을 이 글에 붙이는 메서드 추가
        /// <summary>
        /// 찍는 중인 이 글에 요청의 조각이 아직 찍히지 않은 채로 있으면 그 끝 자리에 멈춤을 붙인다. 이미 붙은 멈춤이 있으면 그 소리를 먼저 낸다.
        /// req, _target, _shown을 사용하며, 붙였으면 true를 반환하고 _pause와 _pauseIndex를 바꾼다.
        /// </summary>
        private bool TryAttach(PauseRequest req)
        {
            if (!IsTyping || string.IsNullOrEmpty(req.After)) return false;
            int at = _target.IndexOf(req.After, StringComparison.Ordinal);
            if (at < 0 || at + req.After.Length <= _shown) return false;
            if (_pause != null) ReachPause(PauseClock.Now);
            _pause = req;
            _pauseIndex = at + req.After.Length;
            return true;
        }

        // 멈출 자리에 닿았을 때의 처리 추가
        /// <summary>
        /// 붙은 멈춤의 소리를 내고 now부터 그 기다림만큼 찍기를 멈춘다.
        /// now와 _pause를 사용하며, _pause, _pauseIndex, _pausedUntil, _timer를 바꾼다.
        /// </summary>
        private void ReachPause(float now)
        {
            PauseRequest req = _pause;
            _pause = null;
            _pauseIndex = -1;
            _timer = 0f;
            if (_shown < _target.Length) _pausedUntil = now + req.WaitSeconds;
            req.OnReach?.Invoke();
        }

        // 글자 찍기가 꺼진 칸의 기다림 판단 추가
        /// <summary>
        /// 글자 찍기가 꺼진 이 칸에 s를 바로 쓰지 말고 기다려야 하는지 본다. 모든 글을 기다리게 한 동안이거나 기다리던 멈춤 조각이 s에 있으면 기다린다.
        /// s, _heldUntil, _pendingPause를 사용하며, 기다려야 하면 true를 반환한다.
        /// </summary>
        private bool ShouldWaitFor(string s)
        {
            if (!Application.isPlaying || !gameObject.activeInHierarchy || s.Length == 0) return false;
            if (PauseClock.Now < _heldUntil) return true;
            return _pendingPause != null && !string.IsNullOrEmpty(_pendingPause.After) && s.Contains(_pendingPause.After);
        }

        // 글자 찍기가 꺼진 칸을 잠시 켜는 메서드 추가
        /// <summary>
        /// 글자 찍기가 꺼진 칸을 잠시 켜, s를 기다림이 끝난 뒤 한 번에(멈출 자리가 있으면 그 자리까지 먼저) 보이게 한다. 다 보이면 다시 끈다.
        /// s를 사용하며, _instant, enabled, 목표 글을 바꾼다.
        /// </summary>
        private void BeginInstant(string s)
        {
            _instant = true;
            _target = "";
            enabled = true;
            SetTarget(s);
        }

        /// <summary>
        /// 잠시 켜 둔 칸이면 다시 끈다.
        /// _instant를 사용하며, _instant와 enabled를 바꾼다.
        /// </summary>
        private void EndInstant()
        {
            if (!_instant) return;
            _instant = false;
            enabled = false;
        }

        // 맞는 글이 오지 않은 멈춤 요청 처리 추가
        /// <summary>
        /// 기다리던 멈춤 요청이 있으면 지우고 그 소리만 낸다.
        /// _pendingPause를 사용하며, _pendingPause를 비운다.
        /// </summary>
        private static void FirePendingPause()
        {
            PauseRequest req = _pendingPause;
            _pendingPause = null;
            req?.OnReach?.Invoke();
        }

        /// <summary>
        /// 기다리던 멈춤 요청이 정한 시각을 넘겼으면 소리만 낸다.
        /// _pendingPause와 지금 실제 시간을 사용하며, 넘겼으면 _pendingPause를 비운다.
        /// </summary>
        private static void ExpirePendingPause()
        {
            if (_pendingPause != null && PauseClock.Now >= _pendingPause.ExpireAt) FirePendingPause();
        }

        // 한 번에 넘길 때 남은 글자 수를 볼 수 있게 추가
        /// <summary>
        /// 아직 찍히지 않은 보이는 글자 수를 센다. 빈칸과 서식 태그의 글자는 세지 않는다.
        /// _target과 _shown을 사용하며, 남은 글자 수를 반환한다.
        /// </summary>
        public int RemainingVisibleChars()
        {
            int count = 0;
            for (int i = _shown; i < _target.Length; i++)
                if (!char.IsWhiteSpace(_target[i]) && !InTag(i)) count++;
            return count;
        }

        // 서식 태그를 건너뛰는 메서드 추가
        /// <summary>
        /// 찍을 자리가 서식 태그의 시작이면 태그 끝까지 한 번에 넘긴다.
        /// _target과 _shown을 사용하며, _shown을 바꾼다.
        /// </summary>
        private void SkipTags()
        {
            while (_shown < _target.Length && _target[_shown] == '<')
            {
                int close = _target.IndexOf('>', _shown);
                if (close < 0) return;
                _shown = close + 1;
            }
        }

        /// <summary>
        /// 목표 글의 index번째 글자가 서식 태그(예: color, b) 안의 글자인지 확인한다. 닫는 꺾쇠가 없는 꺾쇠는 보이는 글자로 본다.
        /// index와 _target을 사용하며, 태그 안이면 true를 반환한다.
        /// </summary>
        private bool InTag(int index)
        {
            int open = _target.LastIndexOf('<', index);
            if (open < 0) return false;
            int close = _target.IndexOf('>', open);
            return close >= index;
        }

        /// <summary>
        /// 지금까지 찍힌 글자를 Text에 반영한다. 남은 글자는 투명하게 붙인다.
        /// _target, _shown을 사용하며, Text의 글을 바꾼다.
        /// </summary>
        private void Apply()
        {
            if (_text == null) _text = GetComponent<Text>();
            if (_text == null) return;
            string s;
            if (_shown >= _target.Length) s = _target;
            else
            {
                // 남은 글자를 투명하게 깔아 줄바꿈 위치를 미리 고정한다.
                _text.supportRichText = true;
                // 서식 태그가 있는 글을 중간에서 잘라도 태그가 글자로 보이지 않게 잇도록 바꿈
                // 찍힌 글자 수나 목표 글이 바뀐 때만 다시 만든다.
                if (_partialShown != _shown || !ReferenceEquals(_partialTarget, _target))
                {
                    _partial = PartialText();
                    _partialShown = _shown;
                    _partialTarget = _target;
                }
                s = _partial;
            }
            if (_text.text != s) _text.text = s;
        }

        // 중간까지 보인 글의 서식 태그를 짝 맞춰 잇는 메서드 추가
        /// <summary>
        /// 찍힌 데까지 보이고 남은 글은 투명하게 깐 글을 만든다. 보인 부분에서 열린 서식 태그는 그 자리에서 닫고, 남은 글 앞에서 같은 태그를 다시 열어 짝이 어긋나지 않게 한다.
        /// 찍는 자리가 태그 한가운데면 그 태그 앞에서 자른다. 남은 글의 색 태그는 모두 투명으로 바꾼다.
        /// _target과 _shown을 사용하며, Text에 넣을 글을 반환한다.
        /// </summary>
        private string PartialText()
        {
            int cut = _shown;
            if (cut > 0 && _target[cut - 1] != '>' && InTag(cut - 1)) cut = _target.LastIndexOf('<', cut - 1);
            List<string> open = OpenTags(cut);
            StringBuilder sb = new StringBuilder(_target.Length + 64);
            sb.Append(_target, 0, cut);
            for (int i = open.Count - 1; i >= 0; i--) sb.Append("</").Append(TagName(open[i])).Append('>');
            sb.Append(HIDDEN_COLOR_TAG);
            // 기울임과 크기 태그는 다시 열어 줄바꿈 자리를 그대로 두고, 색 태그는 투명으로 연다.
            foreach (string tag in open) sb.Append(TagName(tag) == "color" ? HIDDEN_COLOR_TAG : tag);
            sb.Append(Regex.Replace(_target.Substring(cut), "<color=[^>]*>", HIDDEN_COLOR_TAG));
            sb.Append("</color>");
            return sb.ToString();
        }

        // 보인 부분에서 닫히지 않은 서식 태그를 찾는 메서드 추가
        /// <summary>
        /// 목표 글의 처음부터 end 앞까지에서 열리고 아직 닫히지 않은 서식 태그를 연 순서대로 모은다.
        /// end와 _target을 사용하며, 여는 태그 글(예: i, color 태그) 목록을 반환한다.
        /// </summary>
        private List<string> OpenTags(int end)
        {
            List<string> open = new List<string>();
            int i = 0;
            while (i < end)
            {
                int start = _target.IndexOf('<', i);
                if (start < 0 || start >= end) break;
                int close = _target.IndexOf('>', start);
                if (close < 0 || close >= end) break;
                string tag = _target.Substring(start, close - start + 1);
                if (!tag.StartsWith("</", StringComparison.Ordinal)) open.Add(tag);
                else if (open.Count > 0) open.RemoveAt(open.Count - 1);
                i = close + 1;
            }
            return open;
        }

        // 서식 태그 이름을 꺼내는 메서드 추가
        /// <summary>
        /// 여는 태그 글에서 태그 이름만 꺼낸다(예: color=#fff 태그에서 color).
        /// tag를 사용하며, 태그 이름을 반환한다.
        /// </summary>
        private static string TagName(string tag)
        {
            int end = 1;
            while (end < tag.Length && tag[end] != '=' && tag[end] != '>' && tag[end] != ' ') end++;
            return tag.Substring(1, end - 1);
        }
    }
}

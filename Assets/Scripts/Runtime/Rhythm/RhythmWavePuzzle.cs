using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 소리 파형이 오른쪽에서 왼쪽으로 쉬지 않고 흐르는 박자 화면이다. 대사에 맞춰 잔잔한 봉우리가 지나가고,
    /// 손님이 거짓말을 하면 붉은 큰 봉우리가 같은 흐름으로 다가온다. 붉은 봉우리가 기준선에 닿을 때 Space로 잡는다.
    /// 정해진 수를 잡으면 반격이 풀리고, 못 잡으면 같은 붉은 봉우리가 다시 온다.
    /// </summary>
    public class RhythmWavePuzzle : MonoBehaviour
    {
        private enum PeakState { Waiting, Hit, Missed }

        /// <summary>봉우리 종류. 잔잔한 봉우리, 거짓말 부분의 경고 봉우리(붉고 누르지 않음), 판정하는 붉은 봉우리</summary>
        public enum PeakKind { Calm, Warn, Judge }

        private class Peak
        {
            public float Time;
            public float Height;
            public PeakKind Kind;
            public PeakState State;
            public bool Judged => Kind == PeakKind.Judge;
        }

        [Header("화면")]
        [Tooltip("파형 막대들. 가로로 늘어놓고 기준선을 지나 왼쪽으로 흐른다. 기준점은 가운데")]
        [SerializeField] private List<Image> _bars = new List<Image>();
        [Tooltip("기준선. 붉은 봉우리가 이 가로 위치에 닿는 순간 누른다")]
        [SerializeField] private RectTransform _judgeLine;
        [Tooltip("퍼즐 전체 칸. 열 때 켜고 닫을 때 끈다")]
        [SerializeField] private GameObject _root;

        [Header("파형")]
        [Tooltip("막대가 흐르는 빠르기(px/초)")]
        [SerializeField, Min(1f)] private float _scrollSpeed = 360f;
        [Tooltip("봉우리가 없을 때 막대 높이(px)")]
        [SerializeField, Min(0f)] private float _idleHeight = 6f;
        [Tooltip("가장 큰 봉우리 막대 높이(px)")]
        [SerializeField, Min(1f)] private float _peakHeight = 260f;
        [Tooltip("막대마다 높이를 다르게 하는 정도. 0이면 매끈한 봉우리")]
        [SerializeField, Range(0f, 1f)] private float _jitter = 0.35f;
        [Tooltip("봉우리 폭(초). 이 시간 안에 막대가 솟았다 가라앉는다")]
        [SerializeField, Min(0.05f)] private float _peakHalfWidth = 0.3f;
        [Tooltip("잔잔한 파형 색")]
        [SerializeField] private Color _barColor = new Color(0.55f, 0.75f, 0.95f, 0.9f);
        [Tooltip("손님이 거짓말을 하는 봉우리 색")]
        [SerializeField] private Color _lieColor = new Color(0.95f, 0.25f, 0.28f, 0.95f);
        [Tooltip("잡은 거짓말 봉우리 색")]
        [SerializeField] private Color _hitColor = new Color(1f, 0.9f, 0.9f, 1f);
        [Tooltip("놓친 봉우리 색")]
        [SerializeField] private Color _missColor = new Color(0.3f, 0.35f, 0.45f, 0.5f);

        [Header("박자")]
        [Tooltip("봉우리 시각 앞뒤로 눌러도 잡은 것으로 치는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _hitWindow = 0.18f;
        [Tooltip("못 잡았을 때 같은 붉은 봉우리가 다시 오기까지 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float _retryGap = 1.2f;

        [Header("패널티")]
        [Tooltip("진실 줄에서 Space를 누르거나, 거짓 줄에서 봉우리가 없는 때 눌렀을 때 파형이 이 색으로 변한다")]
        [SerializeField] private Color _penaltyColor = new Color(0.35f, 0.15f, 0.2f, 0.9f);
        [Tooltip("패널티를 받은 뒤 입력이 막히고 파형이 변해 있는 시간(초)")]
        [SerializeField, Min(0f)] private float _penaltySeconds = 1f;

        [Header("이벤트")]
        [Tooltip("잘못 눌러 패널티를 받았을 때 부른다")]
        [SerializeField] private UnityEvent _penalty = new UnityEvent();
        [Tooltip("거짓말에 반격했을 때(정해진 수를 잡았을 때) 부른다")]
        [SerializeField] private UnityEvent _roundSolved = new UnityEvent();

        private readonly List<Peak> _peaks = new List<Peak>();
        private float[] _noise = new float[0];
        private float _time;
        // 이 시각까지는 패널티로 입력이 막힌다
        private float _penaltyUntil = -1f;
        private bool _running;
        // 봉우리가 맨 오른쪽 막대에서 기준선까지 흐르는 데 걸리는 시간(초)
        private float _travelSeconds;
        // 지금 풀어야 하는 거짓말 한 줄의 봉우리와 잡아야 하는 수
        private bool _lieActive;
        private int _required;
        private int _hits;
        private readonly List<float> _lieOffsets = new List<float>();
        private readonly List<float> _lieHeights = new List<float>();

        /// <summary>반격에 성공했을 때 부르는 이벤트. 코드에서 받을 때 쓴다</summary>
        public UnityEvent RoundSolved => _roundSolved;

        /// <summary>파형이 흐르는 중인지</summary>
        public bool Running => _running;

        /// <summary>거짓말에 반격하는 중인지. 이 동안 대화는 넘어가지 않는다</summary>
        public bool LieRunning => _running && _lieActive;

        private void Awake()
        {
            _noise = new float[_bars.Count];
            System.Random rng = new System.Random(1234);
            for (int i = 0; i < _noise.Length; i++) _noise[i] = (float)rng.NextDouble();
            float rightX = float.MinValue;
            foreach (Image bar in _bars) rightX = Mathf.Max(rightX, bar.rectTransform.anchoredPosition.x);
            _travelSeconds = Mathf.Max(0f, (rightX - _judgeLine.anchoredPosition.x) / _scrollSpeed);
        }

        /// <summary>
        /// 파형을 열고 쉬지 않고 흐르게 한다. 이미 열려 있으면 아무것도 하지 않는다.
        /// 입력값은 없으며, 퍼즐 칸 표시와 흐름 상태를 바꾼다.
        /// </summary>
        public void Open()
        {
            if (_running) return;
            if (_root != null) _root.SetActive(true);
            _running = true;
        }

        /// <summary>
        /// 파형을 닫고 남은 봉우리와 반격 상태를 지운다.
        /// 입력값은 없으며, 퍼즐 칸 표시와 봉우리 목록, 대화 입력 막기를 바꾼다.
        /// </summary>
        public void Close()
        {
            EndLie();
            _peaks.Clear();
            _running = false;
            if (_root != null) _root.SetActive(false);
        }

        private void OnDisable()
        {
            EndLie();
        }

        /// <summary>
        /// 한 줄의 봉우리를 놓는다. 봉우리는 맨 오른쪽 막대에서 나타나 기준선까지 흘러온다.
        /// 판정하는 봉우리(Judge)가 있으면 그것을 잡을 때까지 대화 입력을 막고, 못 잡으면 그 봉우리만 다시 보낸다.
        /// times(대사가 나온 때부터 봉우리가 맨 오른쪽에서 나타나기까지의 초), heights(봉우리 높이 0~1), kinds(봉우리 종류)를 사용하며, 봉우리 목록과 반격 상태를 바꾼다.
        /// </summary>
        public void Schedule(IList<float> times, IList<float> heights, IList<PeakKind> kinds)
        {
            Open();
            bool hasJudge = false;
            for (int i = 0; i < times.Count; i++) if (kinds[i] == PeakKind.Judge) hasJudge = true;
            if (hasJudge) EndLie();
            if (hasJudge) { _lieOffsets.Clear(); _lieHeights.Clear(); }
            for (int i = 0; i < times.Count; i++)
            {
                _peaks.Add(new Peak { Time = _time + SpawnDelay + times[i], Height = heights[i], Kind = kinds[i] });
                if (kinds[i] != PeakKind.Judge) continue;
                _lieOffsets.Add(times[i]);
                _lieHeights.Add(heights[i]);
            }
            if (!hasJudge) return;
            _hits = 0;
            _required = 1;
            _lieActive = true;
            ModalInput.Open(Modal.Rhythm);
        }

        /// <summary>
        /// 못 잡은 판정 봉우리를 지금부터 delay초 뒤에 다시 보낸다.
        /// delay를 사용하며, 봉우리 목록과 잡은 수를 바꾼다.
        /// </summary>
        private void ResendJudgePeaks(float delay)
        {
            _hits = 0;
            for (int i = 0; i < _lieOffsets.Count; i++) _peaks.Add(new Peak { Time = _time + SpawnDelay + delay, Height = _lieHeights[i], Kind = PeakKind.Judge });
        }

        /// <summary>
        /// 반격 상태를 끝내고 대화 입력 막기를 푼다.
        /// 입력값은 없으며, 반격 상태와 대화 입력 막기를 바꾼다.
        /// </summary>
        private void EndLie()
        {
            if (!_lieActive) return;
            _lieActive = false;
            ModalInput.Close(Modal.Rhythm);
        }

        // 봉우리가 맨 오른쪽 막대에 막 나타나게 하는 기다림(초). 봉우리 폭의 절반까지 더해 갑자기 솟지 않게 한다
        private float SpawnDelay => _travelSeconds + _peakHalfWidth;

        private void Update()
        {
            if (!_running) return;
            _time += Time.deltaTime;
            HandlePress();
            if (_lieActive) JudgeLie();
            Prune();
            DrawBars();
        }

        /// <summary>
        /// Space 누름을 처리한다. 거짓말 줄에서 봉우리를 맞추면 잡고, 맞추지 못했거나 진실 줄이면 패널티를 준다.
        /// 입력과 패널티 시간, 봉우리 목록을 사용하며, 봉우리 상태, 잡은 수, 패널티 시각을 바꾸고 패널티 이벤트를 부른다.
        /// </summary>
        private void HandlePress()
        {
            if (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame) return;
            if (ModalInput.IsOpen(Modal.DialogueLog | Modal.Situation | Modal.Hologram)) return;
            if (_time < _penaltyUntil) return;
            if (_lieActive && TryHit()) return;
            _penaltyUntil = _time + _penaltySeconds;
            _penalty.Invoke();
        }

        /// <summary>
        /// 누름을 판정하고, 거짓말 봉우리가 모두 지나가면 반격 성공이나 다시 오기를 정한다.
        /// 입력과 봉우리 목록을 사용하며, 봉우리 상태, 잡은 수, 반격 상태를 바꾸고 성공하면 이벤트를 부른다.
        /// </summary>
        private void JudgeLie()
        {
            bool waiting = false;
            foreach (Peak p in _peaks)
            {
                if (!p.Judged || p.State != PeakState.Waiting) continue;
                if (_time > p.Time + _hitWindow) p.State = PeakState.Missed;
                else waiting = true;
            }
            if (_hits >= _required)
            {
                EndLie();
                _roundSolved.Invoke();
                return;
            }
            if (waiting) return;
            // 못 잡고 다 지나갔으면 같은 봉우리를 처음부터 다시 보낸다.
            ResendJudgePeaks(_retryGap);
        }

        /// <summary>
        /// 누른 시각에 가장 가까운 기다리는 거짓말 봉우리를 허용 폭 안이면 잡는다.
        /// 봉우리 목록을 사용하며, 봉우리 상태와 잡은 수를 바꾸고 잡았으면 true를 반환한다.
        /// </summary>
        private bool TryHit()
        {
            Peak best = null;
            float bestGap = _hitWindow;
            foreach (Peak p in _peaks)
            {
                if (!p.Judged || p.State != PeakState.Waiting) continue;
                float gap = Mathf.Abs(p.Time - _time);
                if (gap > bestGap) continue;
                bestGap = gap;
                best = p;
            }
            if (best == null) return false;
            best.State = PeakState.Hit;
            _hits++;
            return true;
        }

        /// <summary>
        /// 이미 화면 왼쪽으로 다 지나간 봉우리를 목록에서 지운다.
        /// 입력값은 없으며, 봉우리 목록을 바꾼다.
        /// </summary>
        private void Prune()
        {
            if (_judgeLine == null || _bars.Count == 0) return;
            float leftEdge = (_bars[0].rectTransform.anchoredPosition.x - _judgeLine.anchoredPosition.x) / _scrollSpeed;
            _peaks.RemoveAll(p => p.Time + _peakHalfWidth < _time + leftEdge - 0.5f);
        }

        /// <summary>
        /// 막대마다 그 자리가 가리키는 시각의 봉우리 모양을 따라 높이와 색을 정한다.
        /// 기준선 위치, 흐르는 빠르기, 봉우리 목록을 사용하며, 막대의 크기와 색을 바꾼다.
        /// </summary>
        private void DrawBars()
        {
            if (_judgeLine == null) return;
            float judgeX = _judgeLine.anchoredPosition.x;
            for (int i = 0; i < _bars.Count; i++)
            {
                RectTransform rect = _bars[i].rectTransform;
                float barTime = _time + (rect.anchoredPosition.x - judgeX) / _scrollSpeed;
                float height = 0f;
                Color color = _barColor;
                float wobble = 1f - _jitter + _jitter * _noise[i];
                foreach (Peak p in _peaks)
                {
                    float shape = Mathf.Max(0f, 1f - Mathf.Abs(barTime - p.Time) / _peakHalfWidth);
                    float h = p.Height * shape * wobble;
                    if (h <= height) continue;
                    height = h;
                    color = p.State == PeakState.Hit ? _hitColor : p.State == PeakState.Missed ? _missColor : p.Kind != PeakKind.Calm ? _lieColor : _barColor;
                }
                if (_time < _penaltyUntil) color = _penaltyColor;
                Vector2 size = rect.sizeDelta;
                size.y = _idleHeight + height * (_peakHeight - _idleHeight);
                rect.sizeDelta = size;
                _bars[i].color = color;
            }
        }
    }
}

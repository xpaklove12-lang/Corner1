using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 소리 파형이 오른쪽에서 왼쪽으로 흘러오는 박자 퍼즐이다. 큰 봉우리가 기준선에 닿을 때 Space를 누르면 그 봉우리를 잡는다.
    /// 한 판(라운드)에서 정해진 수를 잡으면 라운드가 풀리고, 모든 라운드가 풀리면 퍼즐이 끝난다.
    /// </summary>
    public class RhythmWavePuzzle : MonoBehaviour
    {
        [Serializable]
        private class Peak
        {
            [Tooltip("봉우리가 기준선에 닿는 시각(초). 라운드 시작부터 잰다")]
            public float Time = 2f;
            [Tooltip("봉우리 높이 (0~1)")]
            [Range(0f, 1f)] public float Height = 1f;
            [Tooltip("봉우리 폭(초). 이 시간 안에 막대가 솟았다 가라앉는다")]
            [Min(0.05f)] public float HalfWidth = 0.35f;
        }

        [Serializable]
        private class Round
        {
            [Tooltip("이 라운드의 봉우리. 시각 순서로 적는다")]
            public List<Peak> Peaks = new List<Peak>();
            [Tooltip("이 라운드를 풀려고 잡아야 하는 봉우리 수")]
            [Min(1)] public int RequiredHits = 3;
        }

        private enum PeakState { Waiting, Hit, Missed }

        [Header("화면")]
        [Tooltip("파형 막대들. 가로로 늘어놓고 기준선을 지나 왼쪽으로 흐른다. 기준점은 가운데")]
        [SerializeField] private List<Image> _bars = new List<Image>();
        [Tooltip("기준선. 봉우리가 이 가로 위치에 닿는 순간 누른다")]
        [SerializeField] private RectTransform _judgeLine;
        [Tooltip("퍼즐 전체 칸. 열 때 켜고 끝나면 끈다")]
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
        [SerializeField] private Color _barColor = new Color(0.55f, 0.75f, 0.95f, 0.9f);
        [SerializeField] private Color _hitColor = Color.white;
        [Tooltip("손님이 거짓말을 하는 줄의 파형 색")]
        [SerializeField] private Color _lieColor = new Color(0.95f, 0.25f, 0.28f, 0.95f);
        [Tooltip("거짓말 줄에서 잡은 봉우리 색")]
        [SerializeField] private Color _lieHitColor = new Color(1f, 0.85f, 0.85f, 1f);
        [SerializeField] private Color _missColor = new Color(0.3f, 0.35f, 0.45f, 0.5f);

        [Header("박자")]
        [Tooltip("봉우리 시각 앞뒤로 눌러도 잡은 것으로 치는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _hitWindow = 0.18f;
        [Tooltip("라운드를 시작하기 전 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float _roundGap = 0.8f;
        [Tooltip("라운드. 하나 풀 때마다 눈의 선이 늘어난다")]
        [SerializeField] private List<Round> _rounds = new List<Round>();

        [Header("시작")]
        [Tooltip("켜면 씬이 시작될 때 바로 퍼즐을 연다. 시험용이다")]
        [SerializeField] private bool _openOnStart;

        [Header("이벤트")]
        [Tooltip("라운드 하나를 풀 때마다 부른다")]
        [SerializeField] private UnityEvent _roundSolved = new UnityEvent();
        [Tooltip("모든 라운드를 풀면 부른다")]
        [SerializeField] private UnityEvent _allSolved = new UnityEvent();

        private bool _running;
        // 대사 한 줄짜리 판으로 돌리는 중인지와 그 판
        private bool _lineMode;
        private bool _lie;
        private Round _lineRound;
        private int _roundIndex;
        private float _time;
        private int _hits;
        private PeakState[] _states = new PeakState[0];
        private float[] _noise = new float[0];

        private Round CurrentRound => _lineMode ? _lineRound : _rounds[_roundIndex];

        /// <summary>거짓말 줄의 반격 판이 돌아가는 중인지. 이 동안 대화는 넘어가지 않는다</summary>
        public bool LieRunning => _running && _lineMode && _lie;

        /// <summary>퍼즐이 열려 돌아가는 중인지</summary>
        public bool Running => _running;

        private void Awake()
        {
            _noise = new float[_bars.Count];
            System.Random rng = new System.Random(1234);
            for (int i = 0; i < _noise.Length; i++) _noise[i] = (float)rng.NextDouble();
        }

        /// <summary>
        /// 퍼즐을 열고 첫 라운드부터 시작한다.
        /// 입력값은 없으며, 퍼즐 칸 표시, 라운드 번호, 시간, 잡은 수를 바꾼다.
        /// </summary>
        public void Open()
        {
            if (_rounds.Count == 0) return;
            if (_root != null) _root.SetActive(true);
            _roundIndex = 0;
            _running = true;
            BeginRound();
        }

        /// <summary>
        /// 대사 한 줄에 맞춘 한 판을 시작한다. 이 판을 풀면 라운드 해결 이벤트를 한 번 부르고 닫는다. 거짓말 판은 못 풀면 처음부터 다시 돈다.
        /// lie가 거짓이면 잔잔한 파형만 흐르고 누를 수 없으며, 참이면 붉은 파형에 맞춰 Space로 잡고 그동안 대화 입력을 막는다.
        /// times(봉우리 시각, 초), heights(봉우리 높이 0~1), required(잡아야 하는 수)를 사용하며, 퍼즐 칸 표시와 판 상태를 바꾼다.
        /// </summary>
        public void StartLine(IList<float> times, IList<float> heights, int required, bool lie)
        {
            if (times.Count == 0) return;
            Close();
            _lie = lie;
            if (lie) ModalInput.Open(Modal.Rhythm);
            Round round = new Round { RequiredHits = Mathf.Clamp(required, 1, times.Count) };
            for (int i = 0; i < times.Count; i++) round.Peaks.Add(new Peak { Time = times[i], Height = heights[i], HalfWidth = 0.3f });
            _lineRound = round;
            _lineMode = true;
            if (_root != null) _root.SetActive(true);
            _running = true;
            BeginRound();
        }

        /// <summary>
        /// 퍼즐을 닫는다.
        /// 입력값은 없으며, 퍼즐 칸 표시와 진행 상태를 바꾼다.
        /// </summary>
        public void Close()
        {
            if (_lie) { ModalInput.Close(Modal.Rhythm); _lie = false; }
            _running = false;
            _lineMode = false;
            if (_root != null) _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (_lie) Close();
        }

        private void Start()
        {
            if (_openOnStart) Open();
        }

        private void Update()
        {
            if (!_running) return;
            _time += Time.deltaTime;
            Round round = CurrentRound;
            if (_time >= 0f && (!_lineMode || _lie))
            {
                if (PressedThisFrame()) TryHit(round);
                MarkMissed(round);
                if (_hits >= round.RequiredHits) { SolveRound(); return; }
                if (AllResolved()) { BeginRound(); return; }
            }
            DrawBars(round);
        }

        /// <summary>
        /// 현재 라운드를 처음 상태로 시작한다.
        /// 입력값은 없으며, 시간을 라운드 사이 기다림만큼 뒤로 두고 봉우리 상태와 잡은 수를 지운다.
        /// </summary>
        private void BeginRound()
        {
            Round round = CurrentRound;
            _time = -_roundGap;
            _hits = 0;
            _states = new PeakState[round.Peaks.Count];
        }

        /// <summary>
        /// 라운드를 풀었다고 알리고 다음 라운드를 시작하거나 퍼즐을 끝낸다.
        /// 입력값은 없으며, 라운드 번호와 진행 상태를 바꾸고 이벤트를 부른다.
        /// </summary>
        private void SolveRound()
        {
            _roundSolved.Invoke();
            if (_lineMode) { Close(); return; }
            _roundIndex++;
            if (_roundIndex >= _rounds.Count)
            {
                Close();
                _allSolved.Invoke();
                return;
            }
            BeginRound();
        }

        /// <summary>
        /// 이번 프레임에 박자 키를 눌렀는지 알려 준다.
        /// Space를 사용하며, 눌렀으면 true를 반환한다.
        /// </summary>
        private static bool PressedThisFrame()
        {
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        }

        /// <summary>
        /// 누른 시각에 가장 가까운 기다리는 봉우리를 허용 폭 안이면 잡는다.
        /// round를 사용하며, 봉우리 상태와 잡은 수를 바꾼다.
        /// </summary>
        private void TryHit(Round round)
        {
            int best = -1;
            float bestGap = _hitWindow;
            for (int i = 0; i < round.Peaks.Count; i++)
            {
                if (_states[i] != PeakState.Waiting) continue;
                float gap = Mathf.Abs(round.Peaks[i].Time - _time);
                if (gap > bestGap) continue;
                bestGap = gap;
                best = i;
            }
            if (best < 0) return;
            _states[best] = PeakState.Hit;
            _hits++;
        }

        /// <summary>
        /// 허용 폭을 지나간 기다리는 봉우리를 놓친 것으로 바꾼다.
        /// round를 사용하며, 봉우리 상태를 바꾼다.
        /// </summary>
        private void MarkMissed(Round round)
        {
            for (int i = 0; i < round.Peaks.Count; i++)
            {
                if (_states[i] == PeakState.Waiting && _time > round.Peaks[i].Time + _hitWindow) _states[i] = PeakState.Missed;
            }
        }

        /// <summary>
        /// 봉우리가 모두 잡히거나 놓쳐졌는지 알려 준다.
        /// 봉우리 상태를 사용하며, 하나라도 기다리는 중이면 false를 반환한다.
        /// </summary>
        private bool AllResolved()
        {
            for (int i = 0; i < _states.Length; i++) if (_states[i] == PeakState.Waiting) return false;
            return true;
        }

        /// <summary>
        /// 막대마다 그 자리가 가리키는 시각의 봉우리 모양을 따라 높이와 색을 정한다.
        /// round와 기준선 위치, 흐르는 빠르기를 사용하며, 막대의 크기와 색을 바꾼다.
        /// </summary>
        private void DrawBars(Round round)
        {
            if (_judgeLine == null) return;
            float judgeX = _judgeLine.anchoredPosition.x;
            for (int i = 0; i < _bars.Count; i++)
            {
                RectTransform rect = _bars[i].rectTransform;
                float barTime = _time + (rect.anchoredPosition.x - judgeX) / _scrollSpeed;
                float height = 0f;
                Color color = _lineMode && _lie ? _lieColor : _barColor;
                float wobble = 1f - _jitter + _jitter * _noise[i];
                for (int p = 0; p < round.Peaks.Count; p++)
                {
                    Peak peak = round.Peaks[p];
                    float shape = Mathf.Max(0f, 1f - Mathf.Abs(barTime - peak.Time) / peak.HalfWidth);
                    float h = peak.Height * shape * wobble;
                    if (h <= height) continue;
                    height = h;
                    Color baseColor = _lineMode && _lie ? _lieColor : _barColor;
                    color = _states[p] == PeakState.Hit ? (_lie ? _lieHitColor : _hitColor) : _states[p] == PeakState.Missed ? _missColor : baseColor;
                }
                Vector2 size = rect.sizeDelta;
                size.y = _idleHeight + height * (_peakHeight - _idleHeight);
                rect.sizeDelta = size;
                _bars[i].color = color;
            }
        }
    }
}

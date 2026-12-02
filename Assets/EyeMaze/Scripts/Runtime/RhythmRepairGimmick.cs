using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 멈춘 수리 목록 게임이다. 사고 다음 날부터 날마다 부서진 판에 못을 박아 고친다. 박자가 오면 못에 고리가 줄어들며 닿고,
    /// 그때 확인 키를 누르면 망치가 내리쳐 못이 박힌다. 날이 갈수록 박을 못이 늘고 박자가 빨라지며, 하루치를 다 박으면 수리 목록에 그날 줄이 적힌다.
    /// 마지막 날에는 고칠 것이 없는 빈 땅만 남는다. 거기를 세게 내리치면 망치가 부르르 떨다가 바닥에 내던져지며 끝난다.
    /// </summary>
    public class RhythmRepairGimmick : StoryGimmick
    {
        private enum Stage { Beats, Pause, Final, Slam, Throw }

        [Header("박자")]
        [Tooltip("날마다 박는 못 수. 일하는 날 수만큼 적는다. 날이 갈수록 늘린다")]
        [SerializeField] private List<int> _beatCounts = new List<int> { 3, 4, 6, 8 };
        [Tooltip("날마다 박자 사이 시간(초). 날 순서와 같다")]
        [SerializeField] private List<float> _beatIntervals = new List<float> { 0.8f, 0.7f, 0.6f, 0.52f };
        [Tooltip("고리가 나타나 못에 닿기까지 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _approachSeconds = 1.1f;
        [Tooltip("박자 앞뒤로 눌러도 맞은 것으로 치는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _hitWindow = 0.15f;
        [Tooltip("이만큼 놓칠 때마다 한 단계씩 쉬워진다. 쉬워진 단계는 날이 바뀌어도 이어진다")]
        [SerializeField, Min(1)] private int _assistFails = 3;
        [Tooltip("쉬워지는 단계의 끝")]
        [SerializeField, Min(0)] private int _assistMaxLevel = 4;
        [Tooltip("한 단계마다 박자 사이 시간에 더하는 비율. 0.1이면 단계마다 처음 간격의 10%씩 느려진다")]
        [SerializeField, Min(0f)] private float _assistSlowPerLevel = 0.1f;
        [Tooltip("한 단계마다 맞은 것으로 치는 시간에 더하는 초. 박자 사이 시간의 절반은 넘지 않는다")]
        [SerializeField, Min(0f)] private float _assistWindowPerLevel = 0.03f;

        [Header("못과 고리")]
        [Tooltip("못. 기준점(pivot)이 판 표면에 닿는 못 끝이어야 한다. 하루에 앞에서부터 박는 수만큼 쓴다")]
        [SerializeField] private List<RectTransform> _nails = new List<RectTransform>();
        [Tooltip("못마다 박자를 알리는 고리. 못 순서와 같다")]
        [SerializeField] private List<RectTransform> _cues = new List<RectTransform>();
        [Tooltip("고리가 나타날 때의 크기 배율")]
        [SerializeField, Min(1f)] private float _cueStartScale = 3.2f;
        [Tooltip("못이 판에 박히며 내려가는 양(px)")]
        [SerializeField, Min(0f)] private float _nailSink = 34f;
        [Tooltip("박자를 어긋나게 쳤을 때 못이 휘는 각도")]
        [SerializeField] private float _nailBentAngle = -38f;
        [SerializeField] private Color _nailColor = new Color(0.85f, 0.85f, 0.85f);
        [SerializeField] private Color _nailBentColor = new Color(0.45f, 0.45f, 0.45f);
        [Tooltip("부서진 판. 마지막 날에는 사라져 빈 땅만 남는다")]
        [SerializeField] private GameObject _plate;
        [Tooltip("부서진 자국. 하루치를 다 박으면 사라진다")]
        [SerializeField] private GameObject _crack;

        [Header("망치")]
        [Tooltip("망치. 기준점(pivot)이 손잡이 끝이고, 0도일 때 머리가 위를 향해야 한다")]
        [SerializeField] private RectTransform _hammer;
        [Tooltip("내리칠 때 망치 머리 면이 못 머리에 닿도록, 못 머리 위 가운데에서 손잡이 끝까지의 거리(px)")]
        [SerializeField] private Vector2 _gripOffset = new Vector2(150f, 35f);
        [Tooltip("들고 있을 때의 각도")]
        [SerializeField] private float _raisedAngle = 35f;
        [Tooltip("내리쳤을 때의 각도")]
        [SerializeField] private float _strikeAngle = 90f;
        [Tooltip("내리치는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _swingDownSeconds = 0.05f;
        [Tooltip("내리친 채 멈추는 시간(초)")]
        [SerializeField, Min(0f)] private float _swingHoldSeconds = 0.05f;
        [Tooltip("다시 드는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _swingUpSeconds = 0.18f;
        [Tooltip("다음 못으로 옮겨 가는 빠르기. 클수록 빨리 따라간다")]
        [SerializeField, Min(0.1f)] private float _hammerFollow = 18f;

        [Header("사람")]
        [Tooltip("망치질하는 사람의 몸. 기준점은 앞 무릎이 땅에 닿는 자리이고, 높이는 씬에 둔 자리를 쓴다")]
        [SerializeField] private RectTransform _worker;
        [Tooltip("망치 손잡이 끝에서 몸 기준점까지의 가로 거리(px)")]
        [SerializeField] private float _workerGapX = 70f;
        [Tooltip("몸이 망치를 따라 옮겨 가는 빠르기")]
        [SerializeField, Min(0.1f)] private float _workerFollow = 8f;
        [Tooltip("몸 기준점에서 어깨까지(px)")]
        [SerializeField] private Vector2 _shoulder = new Vector2(120f, 280f);
        [Tooltip("위팔. 기준점은 어깨 관절이고 팔꿈치 쪽이 오른쪽(+x)이다")]
        [SerializeField] private RectTransform _upperArm;
        [Tooltip("아래팔과 주먹. 기준점은 팔꿈치 관절이고 주먹 쪽이 오른쪽(+x)이다")]
        [SerializeField] private RectTransform _foreArm;
        [Tooltip("어깨 관절에서 팔꿈치 관절까지의 길이(px)")]
        [SerializeField, Min(1f)] private float _upperArmLength = 136f;
        [Tooltip("팔꿈치 관절에서 주먹이 손잡이를 쥐는 점까지의 길이(px)")]
        [SerializeField, Min(1f)] private float _foreArmLength = 140f;
        [Tooltip("켜면 팔꿈치가 시계 방향(어깨에서 손을 볼 때 오른쪽)으로 굽는다")]
        [SerializeField] private bool _elbowClockwise;
        [Tooltip("머리. 기준점은 목이다")]
        [SerializeField] private RectTransform _head;
        [Tooltip("망치를 던진 뒤 고개를 떨구는 각도")]
        [SerializeField] private float _headDropAngle = 18f;
        [Tooltip("망치를 던진 뒤 손이 내려가 머무는 자리(어깨 기준, px)")]
        [SerializeField] private Vector2 _restHand = new Vector2(-70f, -230f);

        [Header("마지막 날")]
        [Tooltip("빈 땅에서 내리칠 자리(땅 표면)")]
        [SerializeField] private RectTransform _finalSpot;
        [Tooltip("빈 땅에서 내리칠 때를 알리는 고리")]
        [SerializeField] private RectTransform _finalCue;
        [Tooltip("빈 땅을 내리칠 때의 흔들림 세기(px)")]
        [SerializeField, Min(0f)] private float _slamShake = 18f;
        [Tooltip("내리친 뒤 망치가 떠는 시간(초)")]
        [SerializeField, Min(0f)] private float _trembleSeconds = 1.2f;
        [Tooltip("망치가 떠는 각도")]
        [SerializeField, Min(0f)] private float _trembleAngle = 2.5f;
        [Tooltip("망치를 내던질 때 옮겨 가는 양(px)")]
        [SerializeField] private Vector2 _throwOffset = new Vector2(-360f, -260f);
        [Tooltip("내던질 때 위로 솟는 높이(px)")]
        [SerializeField, Min(0f)] private float _throwArc = 120f;
        [Tooltip("내던질 때 도는 각도")]
        [SerializeField] private float _throwSpin = 470f;
        [Tooltip("내던져 바닥에 닿기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _throwSeconds = 0.5f;

        [Header("수리 목록")]
        [Tooltip("사고 다음 날부터의 날짜 줄. 일하는 날, 마지막 날 순서")]
        [SerializeField] private List<RectTransform> _dayRows = new List<RectTransform>();
        [Tooltip("일하는 날마다 적히는 줄. 날 순서와 같다. 날이 갈수록 길다")]
        [SerializeField] private List<GameObject> _dayWritings = new List<GameObject>();
        [Tooltip("오늘 날짜 줄을 가리키는 표시")]
        [SerializeField] private RectTransform _todayMarker;
        [Tooltip("하루를 마치고 다음 날로 넘어가기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _dayPause = 0.7f;
        [Tooltip("놓친 뒤 그날을 다시 하기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _failPause = 0.7f;

        private readonly List<Image[]> _nailImages = new List<Image[]>();
        private readonly List<Vector2> _nailBase = new List<Vector2>();
        private int[] _nailState;
        private float[] _nailT;
        private Stage _stage;
        private int _day;
        private float _dayT;
        private int _hits;
        private int _failsSinceAssist;
        private int _assistLevel;
        private float _pauseT;
        private bool _pauseThenNextDay;
        private float _swingT = 99f;
        private int _hammerIndex;
        private float _stageT;
        private Vector2 _throwFrom;
        private float _throwFromAngle;

        private int WorkDays => _beatCounts.Count;
        private int BeatsToday => _beatCounts[Mathf.Min(_day, WorkDays - 1)];
        private float IntervalToday => _beatIntervals[Mathf.Min(_day, _beatIntervals.Count - 1)] * (1f + _assistSlowPerLevel * _assistLevel);
        private float HitWindow => Mathf.Min(_hitWindow + _assistWindowPerLevel * _assistLevel, IntervalToday * 0.5f);
        private float SwingHoldEnd => _swingDownSeconds + _swingHoldSeconds;

        protected override void Awake()
        {
            base.Awake();
            foreach (RectTransform n in _nails)
            {
                _nailImages.Add(n.GetComponentsInChildren<Image>(true));
                _nailBase.Add(n.anchoredPosition);
            }
            _nailState = new int[_nails.Count];
            _nailT = new float[_nails.Count];
        }

        /// <summary>
        /// 단계에 맞춰 박자, 쉬기, 마지막 날, 내리친 뒤 떨기, 내던지기를 진행한다. 못은 매 프레임 그린다.
        /// dt와 확인 키 입력을 사용하며, 단계, 날, 못, 고리, 망치, 수리 목록, 흔들림을 바꾼다.
        /// </summary>
        protected override void TickGame(float dt)
        {
            _swingT += dt;
            _stageT += dt;
            switch (_stage)
            {
                case Stage.Beats: TickBeats(dt); UpdateHammer(dt); break;
                case Stage.Pause: TickPause(dt); UpdateHammer(dt); break;
                case Stage.Final: TickFinal(dt); break;
                case Stage.Slam: TickSlam(); break;
                case Stage.Throw: TickThrow(); break;
            }
            UpdateNails(dt);
            UpdateWorker(dt, false);
        }

        /// <summary>
        /// 창을 열 때 마친 날과 적힌 줄은 두고, 지금 날을 처음부터 시작한다. 마지막 날이면 빈 땅부터 한다.
        /// _day를 사용하며, 단계, 못, 판, 망치 자리, 수리 목록을 바꾼다.
        /// </summary>
        protected override void OnOpenGame()
        {
            _swingT = 99f;
            for (int i = 0; i < _dayWritings.Count; i++) _dayWritings[i].SetActive(i < _day);
            if (_day >= WorkDays)
            {
                BeginFinal();
                _hammer.anchoredPosition = FinalGrip();
            }
            else
            {
                StartDay();
                _hammerIndex = 0;
                _hammer.anchoredPosition = GripFor(0);
            }
            _hammer.localEulerAngles = new Vector3(0f, 0f, _raisedAngle);
            _head.localEulerAngles = Vector3.zero;
            UpdateWorker(0f, true);
        }

        /// <summary>
        /// 수리를 첫날부터 다시 하게 되돌린다.
        /// 입력값은 없으며, 날, 놓친 횟수, 쉬워진 단계와 OnOpenGame이 바꾸는 상태를 바꾼다.
        /// </summary>
        protected override void ResetGame()
        {
            _day = 0;
            _failsSinceAssist = 0;
            _assistLevel = 0;
            if (_nailState == null) return;
            OnOpenGame();
        }

        /// <summary>
        /// 고리를 박자 시간에 맞춰 못으로 줄이고, 누르면 망치를 내리친다. 다음 박자 가까이면 못이 박히고, 너무 이르거나 늦으면 못이 휜다.
        /// 아무것도 누르지 않고 박자가 지나가도 놓친 것이다. dt, 오늘 박자 수와 간격, 맞은 것으로 치는 시간을 사용하며, _dayT, 고리, 못 상태, 망치 휘두름을 바꾼다.
        /// </summary>
        private void TickBeats(float dt)
        {
            _dayT += dt;
            for (int i = 0; i < _cues.Count; i++)
            {
                float until = BeatTime(i) - _dayT;
                bool visible = i < BeatsToday && i >= _hits && until <= _approachSeconds && until >= -HitWindow;
                if (_cues[i].gameObject.activeSelf != visible) _cues[i].gameObject.SetActive(visible);
                if (visible) _cues[i].localScale = Vector3.one * Mathf.Lerp(1f, _cueStartScale, Mathf.Clamp01(until / _approachSeconds));
            }
            float next = BeatTime(_hits);
            if (ConfirmPressed())
            {
                _swingT = 0f;
                _hammerIndex = _hits;
                if (Mathf.Abs(_dayT - next) <= HitWindow) Hit();
                else Fail(true);
                return;
            }
            if (_dayT > next + HitWindow) Fail(false);
        }

        /// <summary>
        /// 쉬는 시간이 지나면 다음 날로 넘어가거나 같은 날을 다시 한다. 일하는 날을 다 마쳤으면 마지막 날로 간다.
        /// dt, _pauseT, _pauseThenNextDay를 사용하며, 날과 단계를 바꾼다.
        /// </summary>
        private void TickPause(float dt)
        {
            _pauseT -= dt;
            if (_pauseT > 0f) return;
            if (!_pauseThenNextDay)
            {
                StartDay();
                return;
            }
            if (_day < WorkDays) StartDay();
            else BeginFinal();
        }

        /// <summary>
        /// 마지막 날 빈 땅 위에서 고리가 거듭 줄어들고, 확인 키를 누르면 빈 땅을 세게 내리친다. 이 내리침은 박자와 상관없이 받는다.
        /// dt와 확인 키 입력을 사용하며, 고리 크기, 망치 위치, 단계, 흔들림을 바꾼다.
        /// </summary>
        private void TickFinal(float dt)
        {
            float k = Mathf.Repeat(_stageT, _approachSeconds) / _approachSeconds;
            _finalCue.localScale = Vector3.one * Mathf.Lerp(_cueStartScale, 1f, k);
            _hammer.anchoredPosition = Vector2.Lerp(_hammer.anchoredPosition, FinalGrip(), 1f - Mathf.Exp(-_hammerFollow * dt));
            _hammer.localEulerAngles = new Vector3(0f, 0f, _raisedAngle);
            if (!ConfirmPressed()) return;
            _finalCue.gameObject.SetActive(false);
            _hammer.anchoredPosition = FinalGrip();
            _swingT = 0f;
            _stageT = 0f;
            _stage = Stage.Slam;
            Shake(_slamShake);
        }

        /// <summary>
        /// 빈 땅을 내리친 망치가 땅에 댄 채 부르르 떨다가, 떠는 시간이 지나면 내던지기를 시작한다.
        /// _swingT, _stageT, 떨림 설정을 사용하며, 망치 각도·위치와 단계를 바꾼다.
        /// </summary>
        private void TickSlam()
        {
            float down = Mathf.Clamp01(_swingT / _swingDownSeconds);
            float angle = Mathf.Lerp(_raisedAngle, _strikeAngle, down * down);
            Vector2 grip = FinalGrip();
            if (_stageT > _swingDownSeconds + 0.15f)
            {
                // 꽉 쥔 손이 떨리듯 각도와 자리가 잘게 흔들린다. 매 프레임 튀지 않게 이어지는 잡음을 쓴다.
                float n = _stageT * 30f;
                angle += (Mathf.PerlinNoise(n, 0.2f) - 0.5f) * 2f * _trembleAngle;
                grip += new Vector2(Mathf.PerlinNoise(0.6f, n) - 0.5f, Mathf.PerlinNoise(n, 0.9f) - 0.5f) * 3f;
            }
            _hammer.localEulerAngles = new Vector3(0f, 0f, angle);
            _hammer.anchoredPosition = grip;
            if (_stageT < _swingDownSeconds + 0.15f + _trembleSeconds) return;
            _throwFrom = FinalGrip();
            _throwFromAngle = _strikeAngle;
            _stageT = 0f;
            _stage = Stage.Throw;
        }

        /// <summary>
        /// 망치를 바닥으로 내던진다. 솟았다가 돌며 떨어지고, 바닥에 닿으면 게임을 끝낸다.
        /// _stageT와 내던지기 설정을 사용하며, 망치 위치·각도, 흔들림, 단계를 바꾼다.
        /// </summary>
        private void TickThrow()
        {
            float t = Mathf.Clamp01(_stageT / _throwSeconds);
            Vector2 p = _throwFrom + _throwOffset * t + new Vector2(0f, _throwArc * 4f * t * (1f - t));
            _hammer.anchoredPosition = p;
            _hammer.localEulerAngles = new Vector3(0f, 0f, _throwFromAngle + _throwSpin * t);
            if (t < 1f) return;
            Shake(6f);
            Finish();
        }

        /// <summary>
        /// 못 하나를 박는다. 하루치를 다 박으면 부서진 자국을 지우고 수리 목록에 그날 줄을 적은 뒤, 쉬었다가 다음 날로 넘어간다.
        /// _hits, 오늘 박자 수, _day를 사용하며, 못 상태, _hits, 고리, 부서진 자국, 적힌 줄, 흔들림, 단계를 바꾼다.
        /// </summary>
        private void Hit()
        {
            SetNailState(_hits, 1);
            _hits++;
            Shake(4f);
            if (_hits < BeatsToday) return;
            HideCues();
            _crack.SetActive(false);
            if (_day < _dayWritings.Count) _dayWritings[_day].SetActive(true);
            // 마친 날은 바로 넘겨 둔다. 쉬는 동안 Esc로 나갔다 돌아와도 그날을 다시 하지 않는다.
            _day++;
            BeginPause(_dayPause, true);
        }

        /// <summary>
        /// 박자를 놓쳤다. 망치를 휘둘렀으면 지금 못이 휜다. 쉰 뒤 같은 날을 처음부터 다시 한다.
        /// _assistFails번 놓칠 때마다 박자가 느려지고 맞은 것으로 치는 시간이 늘어나는 단계가 하나씩 오른다.
        /// swung(망치를 휘둘렀는지)과 _hits를 사용하며, 못 상태, 놓친 횟수, 쉬워진 단계, 고리, 흔들림, 단계를 바꾼다.
        /// </summary>
        private void Fail(bool swung)
        {
            if (swung) SetNailState(_hits, 2);
            // 놓친 횟수가 차면 한 단계 쉬워지고 다시 센다.
            _failsSinceAssist++;
            if (_failsSinceAssist >= _assistFails && _assistLevel < _assistMaxLevel)
            {
                _assistLevel++;
                _failsSinceAssist = 0;
            }
            HideCues();
            Shake(swung ? 7f : 3f);
            BeginPause(_failPause, false);
        }

        /// <summary>
        /// 그날을 처음부터 시작한다. 판과 부서진 자국을 보이고, 오늘 박을 못을 세우며, 오늘 날짜 줄을 가리킨다.
        /// _day와 오늘 박자 수를 사용하며, 단계, _dayT, _hits, 판, 못 상태와 표시, 고리, 부서진 자국, 오늘 표시를 바꾼다.
        /// </summary>
        private void StartDay()
        {
            _stage = Stage.Beats;
            _dayT = 0f;
            _hits = 0;
            _plate.SetActive(true);
            for (int i = 0; i < _nails.Count; i++)
            {
                _nails[i].gameObject.SetActive(i < BeatsToday);
                SetNailState(i, 0);
                _nailT[i] = 99f;
            }
            HideCues();
            _finalCue.gameObject.SetActive(false);
            _crack.SetActive(true);
            PlaceMarker(_day);
        }

        /// <summary>
        /// 마지막 날을 시작한다. 판과 못을 치워 빈 땅만 남기고, 빈 땅 위에 고리를 띄운다.
        /// 입력값은 없으며, 단계, _stageT, 판, 못, 고리, 오늘 표시를 바꾼다.
        /// </summary>
        private void BeginFinal()
        {
            _stage = Stage.Final;
            _stageT = 0f;
            _plate.SetActive(false);
            _crack.SetActive(false);
            foreach (RectTransform n in _nails) n.gameObject.SetActive(false);
            HideCues();
            _finalCue.gameObject.SetActive(true);
            PlaceMarker(WorkDays);
        }

        /// <summary>
        /// 쉬는 단계를 시작한다.
        /// seconds와 nextDay(쉰 뒤 다음 날로 갈지)를 사용하며, 단계, _pauseT, _pauseThenNextDay를 바꾼다.
        /// </summary>
        private void BeginPause(float seconds, bool nextDay)
        {
            _stage = Stage.Pause;
            _pauseT = seconds;
            _pauseThenNextDay = nextDay;
        }

        /// <summary>
        /// 못의 상태를 바꾸고 움직임을 처음부터 한다. 0은 서 있음, 1은 박힘, 2는 휨이다.
        /// index와 state를 사용하며, _nailState, _nailT, 못 색을 바꾼다.
        /// </summary>
        private void SetNailState(int index, int state)
        {
            if (index < 0 || index >= _nails.Count) return;
            _nailState[index] = state;
            _nailT[index] = 0f;
            foreach (Image im in _nailImages[index]) im.color = state == 2 ? _nailBentColor : _nailColor;
        }

        /// <summary>
        /// 못을 상태에 맞춰 그린다. 망치가 닿는 순간부터 박힌 못은 판 속으로 내려가고, 휜 못은 기운다.
        /// dt, 못 상태, _swingDownSeconds, _nailSink, _nailBentAngle을 사용하며, _nailT와 못 위치·각도를 바꾼다.
        /// </summary>
        private void UpdateNails(float dt)
        {
            for (int i = 0; i < _nails.Count; i++)
            {
                _nailT[i] += dt;
                float k = Mathf.Clamp01((_nailT[i] - _swingDownSeconds) / 0.06f);
                if (_nailState[i] == 0) k = 0f;
                float sink = _nailState[i] == 1 ? _nailSink * k : _nailState[i] == 2 ? _nailSink * 0.25f * k : 0f;
                _nails[i].anchoredPosition = _nailBase[i] - new Vector2(0f, sink);
                _nails[i].localEulerAngles = new Vector3(0f, 0f, _nailState[i] == 2 ? _nailBentAngle * k : 0f);
            }
        }

        /// <summary>
        /// 일하는 날의 망치를 그린다. 누르면 내리쳤다가 다시 들고, 다 든 뒤 다음 못 위로 옮겨 간다.
        /// dt, _swingT, 망치 각도와 시간 설정, 지금 못을 사용하며, _hammerIndex와 망치 위치·각도를 바꾼다.
        /// </summary>
        private void UpdateHammer(float dt)
        {
            float down = _swingDownSeconds;
            float hold = SwingHoldEnd;
            float up = hold + _swingUpSeconds;
            float angle;
            if (_swingT < down) angle = Mathf.Lerp(_raisedAngle, _strikeAngle, (_swingT / down) * (_swingT / down));
            else if (_swingT < hold) angle = _strikeAngle;
            else if (_swingT < up) angle = Mathf.Lerp(_strikeAngle, _raisedAngle, 1f - Mathf.Pow(1f - (_swingT - hold) / _swingUpSeconds, 2f));
            else angle = _raisedAngle;
            _hammer.localEulerAngles = new Vector3(0f, 0f, angle);
            // 내리친 못 위에 머물다가, 다시 든 뒤 다음에 박을 못으로 옮겨 간다. 쉬는 동안에는 마지막으로 친 못 위에 둔다.
            if (_swingT >= hold && _stage == Stage.Beats) _hammerIndex = Mathf.Min(_hits, BeatsToday - 1);
            float follow = 1f - Mathf.Exp(-_hammerFollow * dt);
            _hammer.anchoredPosition = Vector2.Lerp(_hammer.anchoredPosition, GripFor(_hammerIndex), _swingT < hold ? 1f : follow);
        }

        /// <summary>
        /// 망치질하는 사람을 망치에 맞춘다. 몸은 망치를 따라 옆으로 옮겨 가고, 손은 망치 손잡이 끝을 쥔다.
        /// 망치를 던진 뒤에는 손이 내려가고 고개를 떨군다. dt와 snap(바로 맞출지), 망치 자리, 단계를 사용하며, 몸 자리, 팔, 머리 각도를 바꾼다.
        /// </summary>
        private void UpdateWorker(float dt, bool snap)
        {
            Vector2 body = _worker.anchoredPosition;
            if (_stage != Stage.Throw)
            {
                float target = _hammer.anchoredPosition.x + _workerGapX;
                body.x = snap ? target : Mathf.Lerp(body.x, target, 1f - Mathf.Exp(-_workerFollow * dt));
                // 망치가 갑자기 멀리 옮겨 가도 손이 손잡이에서 떨어지지 않게, 팔이 닿는 거리 안으로 몸을 당긴다.
                Vector2 grip = _hammer.anchoredPosition;
                float reach = _upperArmLength + _foreArmLength - 1f;
                float dy = grip.y - (body.y + _shoulder.y);
                float dxMax = Mathf.Sqrt(Mathf.Max(0f, reach * reach - dy * dy));
                body.x = Mathf.Clamp(body.x, grip.x - dxMax - _shoulder.x, grip.x + dxMax - _shoulder.x);
                _worker.anchoredPosition = body;
            }
            Vector2 shoulder = body + _shoulder;
            Vector2 hand = _hammer.anchoredPosition;
            if (_stage == Stage.Throw)
            {
                // 던진 손이 천천히 내려가고 고개가 떨어진다.
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_stageT / _throwSeconds));
                hand = Vector2.Lerp(_throwFrom, shoulder + _restHand, t);
                _head.localEulerAngles = new Vector3(0f, 0f, _headDropAngle * t);
            }
            PlaceArm(shoulder, hand);
        }

        /// <summary>
        /// 어깨에서 손까지 위팔과 아래팔 두 마디로 잇는다. 닿지 않으면 손 쪽으로 쭉 뻗는다.
        /// shoulder, hand, 두 팔의 관절 사이 길이, _elbowClockwise를 사용하며, 위팔과 아래팔의 자리와 각도를 바꾼다.
        /// </summary>
        private void PlaceArm(Vector2 shoulder, Vector2 hand)
        {
            float a = _upperArmLength;
            float b = _foreArmLength;
            Vector2 d = hand - shoulder;
            float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.01f);
            float baseAngle = Mathf.Atan2(d.y, d.x);
            float bend = Mathf.Acos(Mathf.Clamp((a * a + dist * dist - b * b) / (2f * a * dist), -1f, 1f)) * (_elbowClockwise ? -1f : 1f);
            float upper = baseAngle + bend;
            Vector2 elbow = shoulder + new Vector2(Mathf.Cos(upper), Mathf.Sin(upper)) * a;
            Vector2 fore = hand - elbow;
            _upperArm.anchoredPosition = shoulder;
            _upperArm.localEulerAngles = new Vector3(0f, 0f, upper * Mathf.Rad2Deg);
            _foreArm.anchoredPosition = elbow;
            _foreArm.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(fore.y, fore.x) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// index번째 못을 내리칠 때의 손잡이 끝 자리를 계산한다. 못 머리 위 가운데에 _gripOffset을 더한다.
        /// index, 못 기준 위치와 높이, _gripOffset을 사용하며, 손잡이 끝 자리를 반환한다.
        /// </summary>
        private Vector2 GripFor(int index)
        {
            index = Mathf.Clamp(index, 0, _nails.Count - 1);
            return _nailBase[index] + new Vector2(0f, _nails[index].rect.height) + _gripOffset;
        }

        /// <summary>
        /// 빈 땅을 내리칠 때의 손잡이 끝 자리를 계산한다. 망치 머리 면이 땅 표면에 닿게 한다.
        /// _finalSpot과 _gripOffset을 사용하며, 손잡이 끝 자리를 반환한다.
        /// </summary>
        private Vector2 FinalGrip() => _finalSpot.anchoredPosition + _gripOffset;

        /// <summary>
        /// 오늘 표시를 row번째 날짜 줄 옆에 둔다.
        /// row와 날짜 줄 위치를 사용하며, 오늘 표시 위치를 바꾼다.
        /// </summary>
        private void PlaceMarker(int row)
        {
            row = Mathf.Clamp(row, 0, _dayRows.Count - 1);
            _todayMarker.anchoredPosition = new Vector2(_todayMarker.anchoredPosition.x, _dayRows[row].anchoredPosition.y);
        }

        /// <summary>
        /// 못마다의 고리를 모두 감춘다.
        /// 고리 목록을 사용하며, 그 표시를 바꾼다.
        /// </summary>
        private void HideCues()
        {
            foreach (RectTransform c in _cues) c.gameObject.SetActive(false);
        }

        /// <summary>
        /// 오늘 index번째 박자가 못에 닿는 시간을 계산한다. 첫 박자 전에는 고리가 줄어들 시간을 둔다.
        /// index, _approachSeconds, 오늘 간격을 사용하며, 하루가 시작된 뒤의 시간(초)을 반환한다.
        /// </summary>
        private float BeatTime(int index) => _approachSeconds + index * IntervalToday;
    }
}

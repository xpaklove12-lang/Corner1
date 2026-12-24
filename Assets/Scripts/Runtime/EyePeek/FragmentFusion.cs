using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 모은 조각을 합쳐 결론을 만드는 장면. 합칠 조각들이 파편 칸(앞 결론은 동공)에서 나와 눈 테두리에 같은 간격으로 놓이고,
    /// 조각마다 가운데까지 날아갈 소용돌이 궤적이 그려진다. 스페이스를 누르면 조각들이 궤적을 따라 같은 방향으로 돌며 가운데로 모여 합쳐진다.
    /// 조각과 결론 구슬은 MemoryOrbGraphic(작은 홍채)으로 그리며, 모여들수록 고리의 틈이 맞물리고 합쳐진 뒤 다시 풀려 돈다.
    /// 합쳐지면 결론 구슬이 번쩍이며 부풀고 충격파가 퍼진 뒤, 원 중앙의 어두운 배경 위에 결론 문장이 한 줄로 한 글자씩 새겨진다.
    /// 조합 화면에서는 합칠 조각들의 마음의 목소리가 모두 눈 둘레를 떠다니다 조각과 함께 가운데로 빨려 든다.
    /// 기억 조각 세트마다 한 차례씩 Play(차례)로 시작한다. 결론을 다 새긴 뒤 스페이스로 넘기면 끝나고, Release로 결론이 옅어지며 사라진다. Stop으로 멈춘다.
    /// </summary>
    public class FragmentFusion : MonoBehaviour
    {
        private enum Phase { Idle, Gathering, Waiting, Spiraling, Merging, Stamping, Done, Releasing }

        // 궤적 한 줄을 그리는 점 수
        private const int PATH_POINTS = 96;
        private const int RING_POINTS = 64;

        [Header("연결")]
        [Tooltip("조합 의문·결론·대화 심정 문구를 읽는 Game 공통 표와 문서 이름. 비우면 각 단계 인스펙터의 글을 쓴다")]
        [SerializeField, InspectorName("대사 문서")] private GameDataTable _dialogueCsv;
        [Tooltip("동공 자리와 크기를 알려 주는 링 미로")]
        [SerializeField] private RingMaze _maze;
        [Tooltip("눈을 비추는 카메라")]
        [SerializeField] private Camera _worldCamera;
        [Tooltip("조각이 들어 있는 파편 칸을 알려 주는 마음의 목소리")]
        [SerializeField] private PupilVoice _voice;
        [Tooltip("테두리에 놓였다 발사되는 조각 그림들. 한 조합의 재료 수보다 많아야 한다")]
        [SerializeField] private MemoryOrbGraphic[] _pieces;
        [Tooltip("조각 곁에 보이는 조각 이름 글들. 조각 그림과 같은 순서다")]
        [SerializeField] private TMP_Text[] _names;
        [Tooltip("합쳐져 동공에 맺히는 결론 구슬 그림. 이 그림의 색이 결론의 색이다")]
        [SerializeField] private MemoryOrbGraphic _result;
        [Tooltip("원 중앙에 한 줄로 새기는 결론 문장 글")]
        [SerializeField] private TMP_Text _conclusionLabel;
        [Tooltip("결론 문장 뒤에 놓는 어두운 배경. 씬에서 질문과 같은 그림과 색으로 설정한다")]
        [SerializeField] private RawImage _conclusionBackdrop;
        [Tooltip("합치는 동안 화면 위쪽에 의문 문장을 띄우는 자막. 비우면 의문을 띄우지 않는다")]
        [SerializeField] private CenterCaption _question;
        [Tooltip("의문 문장 글. 떠 있는 동안 제자리에서 살짝씩 움직인다")]
        [SerializeField] private RectTransform _questionText;
        [Tooltip("의문 문장이 움직이는 폭(캔버스 단위)")]
        [SerializeField] private Vector2 _questionDrift = new Vector2(6f, 4f);
        [Tooltip("의문 문장이 움직이는 빠르기")]
        [SerializeField, Min(0f)] private float _questionDriftSpeed = 0.6f;

        [Header("조합 차례")]
        [Tooltip("차례대로 하는 조합들")]
        [SerializeField] private FragmentFusionStep[] _steps;

        [Header("테두리")]
        [Tooltip("조각이 놓이는 눈 테두리 반지름 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _rimRadius = 1f;
        [Tooltip("첫 조각이 놓이는 각도(도). 0이 오른쪽, 90이 위다. 다른 조각은 원을 같은 각도로 나눠 그 뒤에 선다")]
        [SerializeField] private float _firstAngle = 90f;
        [Tooltip("조각이 칸이나 동공에서 테두리까지 오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _gatherSeconds = 1f;
        [Tooltip("테두리에 놓인 조각 크기 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0.01f)] private float _pieceSize = 0.14f;
        [Tooltip("켜면 테두리에 놓인 조각 곁에 조각 이름을 띄운다")]
        [SerializeField] private bool _showNames = true;
        [Tooltip("조각 이름이 조각에서 바깥쪽으로 떨어진 거리 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField] private float _nameOffset = 0.18f;
        [Tooltip("조각 이름 글 크기 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0.01f)] private float _nameSize = 0.07f;
        [Tooltip("조각 이름이 나타나고 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _textFadeSeconds = 0.4f;

        [Header("일렁임")]
        [Tooltip("조각과 결론이 일렁이며 커졌다 작아지는 폭 (크기에 대한 비율)")]
        [SerializeField, Range(0f, 0.5f)] private float _wobbleScale = 0.1f;
        [Tooltip("조각과 결론이 일렁이며 기우는 각도(도)")]
        [SerializeField, Range(0f, 45f)] private float _wobbleAngle = 8f;
        [Tooltip("일렁이는 빠르기")]
        [SerializeField, Min(0f)] private float _wobbleSpeed = 2.5f;

        [Header("소용돌이")]
        [Tooltip("발사한 조각이 가운데에서 합쳐지기까지의 시간(초)")]
        [SerializeField, Min(0.1f)] private float _spiralSeconds = 2f;
        [Tooltip("합쳐지기까지 도는 바퀴 수. 음수면 반대로 돈다. 갈수록 빨라진다")]
        [SerializeField] private float _spiralTurns = 1.5f;
        [Tooltip("가운데에 닿을 때의 조각 크기 (테두리 크기에 대한 비율)")]
        [SerializeField, Range(0.1f, 1f)] private float _spiralEndScale = 0.6f;
        [Tooltip("가운데에 가까울수록 조각이 번쩍임 색 쪽으로 빛나는 정도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _spiralGlow = 0.8f;

        [Header("궤적")]
        [Tooltip("궤적 선을 그리는 재질")]
        [SerializeField] private Material _lineMaterial;
        [Tooltip("궤적 선과 충격파를 담을 부모")]
        [SerializeField] private Transform _lineParent;
        [Tooltip("궤적 선과 충격파의 Sorting Order. 조각(캔버스)보다 아래에 그린다")]
        [SerializeField] private int _sortingOrder = 12;
        [Tooltip("테두리에서 기다릴 때 보이는 날아갈 궤적의 색")]
        [SerializeField] private Color _pathColor = new Color(0.5f, 0.75f, 1f, 0.35f);
        [Tooltip("날아갈 궤적 선 두께 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0.001f)] private float _pathWidth = 0.012f;
        [Tooltip("날아갈 궤적이 가운데에 닿는 끝의 색. 조각 쪽 색에서 이 색으로 바뀐다")]
        [SerializeField] private Color _pathEndColor = new Color(1f, 0.95f, 0.85f, 0.55f);
        [Tooltip("날아갈 궤적의 양 끝이 옅어지는 길이 (궤적 길이에 대한 비율)")]
        [SerializeField, Range(0f, 0.5f)] private float _pathFadeLength = 0.12f;
        [Tooltip("날아가는 조각 뒤에 남는 꼬리의 색. 꼬리 끝으로 갈수록 투명해진다")]
        [SerializeField] private Color _trailColor = new Color(0.7f, 0.85f, 1f, 0.9f);
        [Tooltip("꼬리 머리 쪽 두께 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0.001f)] private float _trailWidth = 0.05f;
        [Tooltip("꼬리 길이 (소용돌이 전체 길이에 대한 비율)")]
        [SerializeField, Range(0.01f, 1f)] private float _trailLength = 0.18f;

        [Header("합쳐짐")]
        [Tooltip("합쳐질 때 번쩍이며 결론 구슬이 맺히는 시간(초). 끝나면 결론 문장을 새긴다")]
        [SerializeField, Min(0.01f)] private float _mergeSeconds = 0.9f;
        [Tooltip("결론 구슬이 한 번 크게 부풀었다 돌아오는 폭 (크기에 대한 비율)")]
        [SerializeField, Min(0f)] private float _swell = 0.6f;
        [Tooltip("합쳐지는 순간의 번쩍임 색. 맺히며 결론 색으로 돌아온다")]
        [SerializeField] private Color _flashColor = Color.white;
        [Tooltip("동공에 맺힌 결론 구슬 크기 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0.01f)] private float _resultSize = 0.2f;
        [Tooltip("합쳐질 때 퍼지는 충격파가 닿는 반지름 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _shockRadius = 1.4f;
        [Tooltip("충격파가 퍼지며 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _shockSeconds = 0.7f;
        [Tooltip("충격파 처음 두께 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0.001f)] private float _shockWidth = 0.06f;

        [Header("결론 문장")]
        [Tooltip("결론 문장을 한 글자 새기는 시간(초)")]
        [SerializeField, Min(0f)] private float _secondsPerChar = 0.08f;
        [Tooltip("결론 문장이 동공 아래로 떨어진 거리 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField] private float _conclusionOffset = 0f;
        [Tooltip("결론 문장 글 크기 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0.01f)] private float _conclusionSize = 0.13f;
        [Tooltip("결론 문장 한 줄의 최대 너비 (미로 바깥 반지름에 대한 비율). 긴 문장은 글 크기를 줄여 이 너비에 맞춘다")]
        [SerializeField, Min(0.1f)] private float _conclusionWidth = 1.9f;
        [Tooltip("결론 배경이 글 양옆으로 더 나가는 여백 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _conclusionBackdropPadding = 0.03f;
        [Tooltip("새로 새겨진 글자가 처음 나타나는 크기 배율. 옅게 나타나 제 크기로 내려앉으며 진해진다")]
        [SerializeField, Min(1f)] private float _glyphStartScale = 1.4f;
        [Tooltip("새로 새겨진 글자가 제 크기로 내려앉는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _glyphSettleSeconds = 0.15f;
        [Tooltip("다음으로 넘어갈 때 결론 구슬과 결론 문장이 옅어지며 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _releaseSeconds = 0.5f;

        private RectTransform _root;
        private Canvas _canvas;
        private Phase _phase = Phase.Idle;
        private int _step;
        // 의문 문장 글의 처음 자리
        private Vector2 _questionHome;
        // 결론 문장을 넘겨 얻은 결론 구슬 플래그들
        private readonly List<string> _made = new List<string>();
        // 단계 안에서 지난 시간과 장면 전체에서 지난 시간(일렁임에 쓴다), 충격파가 퍼진 시간(음수면 없음)
        private float _t;
        private float _clock;
        private float _shockT = -1f;
        // 이번 조합의 조각마다 나온 자리, 처음 크기, 색
        private readonly List<Vector2> _from = new List<Vector2>();
        private readonly List<float> _fromSize = new List<float>();
        private readonly List<Color> _pieceColors = new List<Color>();
        private Color _pieceColor;
        private Color _resultColor;
        private Color _nameColor;
        private Color _conclusionColor;
        private Color _conclusionBackdropColor;
        private float _fittedConclusionSize;
        // 동공에 맺힌 결론 구슬이 있는지, 새긴 결론 문장 글자 수
        private bool _resultShown;
        private int _stamped;
        private string _conclusionText = "";
        // 결론 문장 글자마다 새겨진 때(_clock 기준). 스페이스로 건너뛴 글자는 이미 내려앉은 것으로 둔다.
        private readonly List<float> _glyphTimes = new List<float>();
        // 지난 프레임에 글자 꼭짓점을 바꿨는지
        private bool _glyphsMoving;
        // 조각마다의 궤적 선과 꼬리 선, 충격파 선
        private readonly List<LineRenderer> _paths = new List<LineRenderer>();
        private readonly List<LineRenderer> _trails = new List<LineRenderer>();
        private LineRenderer _shock;
        private readonly Vector3[] _pathPoints = new Vector3[PATH_POINTS];
        private readonly Vector3[] _ringPoints = new Vector3[RING_POINTS];
        private Gradient _trailGradient = new Gradient();
        private Gradient _pathGradient = new Gradient();
        private readonly GradientColorKey[] _pathColorKeys = new GradientColorKey[2];
        private readonly GradientAlphaKey[] _pathAlphaKeys = new GradientAlphaKey[4];

        /// <summary>조합이 아직 진행 중인지. 결론 문장을 다 새기고 넘긴 뒤에는 false다</summary>
        public bool IsPlaying => _phase != Phase.Idle && _phase != Phase.Done && _phase != Phase.Releasing;
        /// <summary>지금 조합 차례 번호</summary>
        public int Step => _step;
        // 연출 편집기의 장면 바로 가기가 대화가 있는 차례를 찾도록 차례 수 프로퍼티 추가
        /// <summary>조합 차례 수</summary>
        public int StepCount => _steps.Length;

        /// <summary>결론 문장을 넘겨 얻은 결론 구슬 플래그들 (얻은 순서)</summary>
        public IReadOnlyList<string> Made => _made;

        // 이번 조합의 조각 수
        private int PieceCount => Mathf.Min(_steps[_step].Inputs.Count, _pieces.Length);

        /// <summary>조합 차례 step에 해당하는 결론 파일의 식별자를 반환한다.</summary>
        internal string ResultOf(int step) => _steps[step].Result;

        void Awake()
        {
            if (_voice != null && _voice.RecordsOnly) return;
            if (_questionText != null) _questionHome = _questionText.anchoredPosition;
            _root = (RectTransform)transform;
            _canvas = GetComponent<Canvas>();
            _pieceColor = _pieces[0].color;
            _resultColor = _result.color;
            _nameColor = _names[0].color;
            _conclusionColor = _conclusionLabel.color;
            _conclusionBackdropColor = _conclusionBackdrop.color;
            CreateLines();
            HideAll();
        }

        void LateUpdate()
        {
            if (_phase != Phase.Idle) Advance(Time.deltaTime);
            ShowQuestion();
        }

        /// <summary>
        /// 조각이 모여 날아가는 동안 이번 조합의 의문 문장을 띄워 제자리에서 살짝씩 움직이게 하고, 조각이 동공에 들어가 합쳐지기 시작하면 내린다. 의문 자막이 없는 씬에서는 건너뛴다.
        /// _phase, 이번 차례의 의문, 움직임 설정을 사용하며, 자막의 보이는지와 글, 글의 자리를 바꾼다.
        /// </summary>
        private void ShowQuestion()
        {
            if (_question == null) return;
            bool gathering = _phase == Phase.Gathering || _phase == Phase.Waiting || _phase == Phase.Spiraling;
            string text = gathering ? QuestionOf(_step) : "";
            bool show = text.Length > 0;
            _question.SetShown(show, show ? Strings.Scene(text) : null);
            float time = Time.time * _questionDriftSpeed;
            Vector2 drift = new Vector2(Mathf.PerlinNoise(time, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, time) - 0.5f) * 2f;
            _questionText.anchoredPosition = _questionHome + Vector2.Scale(drift, _questionDrift);
        }

        /// <summary>
        /// 조합 하나를 처음부터 시작한다. 없는 차례면 아무것도 하지 않는다.
        /// step 번호와 _steps를 사용하며, _step, _phase, _t, _clock, 결론 구슬이 있는지를 바꾼다.
        /// </summary>
        public void Play(int step)
        {
            if (step < 0 || step >= _steps.Length) return;
            Stop();
            _step = step;
            _clock = 0f;
            _resultShown = false;
            _phase = Phase.Gathering;
            _t = -1f;
            // 조합 시작 순간과 의문 글을 알려 연출 편집기에서 붙인 연출이 함께 나오게 한다.
            GameFx.NoteMoment(FxMoments.RING_FUSION_START);
            if (_question != null) GameFx.NoteText(Strings.Scene(QuestionOf(step)));
        }

        /// <summary>
        /// 장면을 멈추고 모두 숨기며, 나고 있던 모여들기 소리를 멈춘다. 결론을 넘기기 전이면 조합이 꺼내 간 조각의 파편 칸은 다시 채운다. 시작하지 않았으면 아무것도 하지 않는다.
        /// _steps의 재료와 _phase를 사용하며, _phase, 조각과 글, 결론 구슬, 선, 파편 칸, 소리 재생 상태를 바꾼다.
        /// </summary>
        public void Stop()
        {
            if (_phase == Phase.Idle) return;
            // 합치기 전에 멈추면 꺼내 간 조각을 칸에 돌려놓는다. 이미 합친 뒤면 칸은 빈 채로 둔다.
            if (IsPlaying) foreach (string input in _steps[_step].Inputs) _voice.SetSlotFilled(input, true);
            _phase = Phase.Idle;
            _voice.EndChorus(true);
            // 소용돌이 도중에 멈추면 그 순간에 붙인 모여들기 소리와 연출을 함께 지운다.
            GameFx.StopMoment(FxMoments.RING_FUSION_SPIRAL);
            HideAll();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 지정한 조합의 결론을 모두 새긴 상태로 보여 주고 넘기기 입력을 기다린다.
        /// step 번호와 조합 설정을 사용하며, 조합 차례, 표시 요소와 결론 글자 상태를 바꾼다.
        /// </summary>
        public void ShowConclusion(int step)
        {
            if (step < 0 || step >= _steps.Length) return;
            Play(step);
            Advance(0f);
            _voice.EndChorus(false);
            _resultShown = true;
            _shockT = -1f;
            _conclusionText = Strings.Scene(ConclusionOf(step));
            _stamped = _conclusionText.Length;
            _glyphTimes.Clear();
            for (int i = 0; i < _stamped; i++) _glyphTimes.Add(float.NegativeInfinity);
            SetPhase(Phase.Stamping);
        }
#endif

        /// <summary>
        /// 조합 하나를 장면 없이 바로 마친 것으로 친다. 재료 조각의 파편 칸을 비우고 결론 구슬을 얻는다. 없는 차례면 아무것도 하지 않는다.
        /// step 번호와 _steps의 재료와 결론을 사용하며, _step, _phase, _made, 파편 칸을 바꾼다.
        /// </summary>
        public void Skip(int step)
        {
            if (step < 0 || step >= _steps.Length) return;
            Stop();
            _step = step;
            foreach (string input in _steps[step].Inputs) _voice.SetSlotFilled(input, false);
            if (!_made.Contains(_steps[step].Result)) _made.Add(_steps[step].Result);
        }

        /// <summary>
        /// 다 새긴 결론 구슬과 결론 문장을 옅어지며 사라지게 한다. 다 사라지면 장면이 끝난다. 끝난 상태가 아니면 아무것도 하지 않는다.
        /// 입력값은 없으며, _phase와 _t를 바꾼다.
        /// </summary>
        public void Release()
        {
            if (_phase != Phase.Done) return;
            SetPhase(Phase.Releasing);
        }

        /// <summary>
        /// 스테이지 번호에서 끝나는 조합 차례를 찾는다. 재료 조각 중 가장 늦게 얻는 조각의 스테이지가 그 번호인 차례다.
        /// stage와 _steps의 재료, 마음의 목소리의 스테이지 순서를 사용하며, 차례 번호를 반환한다. 없으면 -1이다.
        /// </summary>
        public int StepEndingAt(int stage)
        {
            for (int i = 0; i < _steps.Length; i++)
            {
                int last = -1;
                foreach (string input in _steps[i].Inputs) last = Mathf.Max(last, _voice.StageOf(input));
                if (last == stage) return i;
            }
            return -1;
        }

        /// <summary>
        /// 조합 차례의 재료 중 가장 늦게 얻는 조각의 스테이지를 찾는다. 그 스테이지를 풀면 이 차례를 합친다.
        /// step 번호, 재료, 마음의 목소리의 스테이지 순서를 사용하며, 스테이지 번호를 반환한다. 없는 차례면 -1이다.
        /// </summary>
        public int LastStageOf(int step)
        {
            if (step < 0 || step >= _steps.Length) return -1;
            int last = -1;
            foreach (string input in _steps[step].Inputs) last = Mathf.Max(last, _voice.StageOf(input));
            return last;
        }

        /// <summary>
        /// 장면 없이 조합 차례를 이미 합친 것으로 친다. 재료 조각의 파편 칸을 비우고 결론을 얻은 결론에 더한다. 다시 하기로 세트 뒤부터 이어 할 때 쓴다.
        /// step 번호와 재료, 결론을 사용하며, 파편 칸과 _made를 바꾼다.
        /// </summary>
        public void MarkMade(int step)
        {
            if (step < 0 || step >= _steps.Length) return;
            foreach (string input in _steps[step].Inputs) _voice.SetSlotFilled(input, false);
            if (!_made.Contains(_steps[step].Result)) _made.Add(_steps[step].Result);
        }

        /// <summary>얻은 결론을 비우고 앞에서부터 steps개 차례만 합친 것으로 바꾼다.</summary>
        internal void RestoreMade(int steps)
        {
            _made.Clear();
            for (int i = 0; i < steps; i++) MarkMade(i);
        }

        /// <summary>
        /// 조합 차례의 재료 조각 플래그들을 돌려준다.
        /// step 번호를 사용하며, 재료 목록을 반환한다.
        /// </summary>
        public IReadOnlyList<string> InputsOf(int step) => _steps[step].Inputs;

        /// <summary>
        /// 조합 차례 뒤에 이어지는 대화의 첫 장면 id를 돌려준다.
        /// step 번호를 사용하며, 장면 id를 반환한다. 대화가 없으면 빈 문자열이다.
        /// </summary>
        public string TalkSceneOf(int step) => _steps[step].TalkScene ?? "";

        /// <summary>
        /// 조합 차례 뒤 대화 동안 떠다니는 지금 내담자의 심정을 돌려준다. 대사 CSV에 해당 조합의 심정이 있으면 CSV를 우선 쓴다.
        /// step 번호와 _dialogueCsv를 사용하며, 심정 문구들을 반환한다. 없으면 빈 목록이다.
        /// </summary>
        public IReadOnlyList<string> TalkThoughtsOf(int step)
        {
            EndingScript.FusionDef fusion = FusionDataOf(step);
            return fusion != null && fusion.Thoughts.Count > 0 ? fusion.Thoughts : _steps[step].TalkThoughts;
        }

        /// <summary>
        /// 조합 차례 뒤 대화의 한 장면 동안 떠다닐 심정을 돌려준다. 장면에 따로 정한 심정이 없으면 대사 CSV 또는 대화 동안의 심정이다.
        /// step 번호와 scene(대화 장면 id)을 사용하며, 심정 목록(비어 있을 수 있다)을 반환한다.
        /// </summary>
        public IReadOnlyList<string> SceneThoughtsOf(int step, string scene)
        {
            IReadOnlyList<string> sceneThoughts = _steps[step].ThoughtsFor(scene);
            return sceneThoughts != null && sceneThoughts.Count > 0 ? sceneThoughts : TalkThoughtsOf(step);
        }

        /// <summary>
        /// 조합 차례의 의문 문장을 돌려준다. 대사 CSV에 있으면 CSV를 우선 쓴다.
        /// step 번호와 _dialogueCsv를 사용하며, 의문 문장(없으면 빈 문자열)을 반환한다.
        /// </summary>
        private string QuestionOf(int step)
        {
            EndingScript.FusionDef fusion = FusionDataOf(step);
            return fusion != null && fusion.Question.Length > 0 ? fusion.Question : _steps[step].Question;
        }

        /// <summary>
        /// 조합 차례의 결론 문장을 돌려준다. 대사 CSV에 있으면 CSV를 우선 쓴다.
        /// step 번호와 _dialogueCsv를 사용하며, 결론 문장(없으면 빈 문자열)을 반환한다.
        /// </summary>
        private string ConclusionOf(int step)
        {
            EndingScript.FusionDef fusion = FusionDataOf(step);
            return fusion != null && fusion.Conclusion.Length > 0 ? fusion.Conclusion : _steps[step].Conclusion ?? "";
        }

        /// <summary>
        /// 대사 CSV에서 조합 차례의 결과 플래그에 맞는 fusion 문구를 찾는다.
        /// step 번호와 _dialogueCsv를 사용하며, 찾은 조합 문구 또는 null을 반환한다.
        /// </summary>
        private EndingScript.FusionDef FusionDataOf(int step) => _dialogueCsv?.IsAssigned == true ? EndingScript.Get(_dialogueCsv)?.Fusion(_steps[step].Result) : null;

        /// <summary>
        /// 단서가 마지막에 합쳐지는 구슬 하나의 몇 분의 몇 조각인지 계산한다. 조합 차례들을 따라 더는 재료가 아닌 구슬까지 올라가, 그 구슬과 이 단서에 든 바닥 조각 수의 비로 정한다.
        /// flag와 _steps의 재료와 결론을 사용하며, 조각 크기(0~1, 1이면 온전한 구슬)를 반환한다.
        /// </summary>
        public float PortionOf(string flag)
        {
            string root = flag;
            // 데이터가 돌고 돌아도 멈추게 거슬러 오르는 횟수를 막는다.
            for (int depth = 0; depth < 64; depth++)
            {
                FragmentFusionStep next = null;
                foreach (FragmentFusionStep step in _steps)
                    if (step.Inputs != null && IndexOf(step.Inputs, root) >= 0) next = step;
                if (next == null) break;
                root = next.Result;
            }
            return root == flag ? 1f : Mathf.Clamp01((float)LeafCount(flag, 0) / LeafCount(root, 0));
        }

        /// <summary>
        /// 목록에서 플래그의 자리를 찾는다.
        /// list와 flag를 사용하며, 자리 또는 (없으면) -1을 반환한다.
        /// </summary>
        private static int IndexOf(IReadOnlyList<string> list, string flag)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == flag) return i;
            return -1;
        }

        /// <summary>
        /// 조합으로 만드는 구슬에 든 바닥 조각 수를 센다. 조합으로 만들지 않는 조각은 1이다.
        /// flag, depth(거슬러 내려간 횟수)와 _steps를 사용하며, 바닥 조각 수를 반환한다.
        /// </summary>
        private int LeafCount(string flag, int depth)
        {
            FragmentFusionStep made = null;
            if (depth < 64) foreach (FragmentFusionStep step in _steps) if (step.Result == flag) made = step;
            if (made == null || made.Inputs == null || made.Inputs.Count == 0) return 1;
            int count = 0;
            foreach (string input in made.Inputs) count += LeafCount(input, depth + 1);
            return count;
        }

        /// <summary>
        /// 조각, 이름, 결론 구슬, 결론 문장, 궤적과 충격파 선을 모두 숨긴다.
        /// 입력값은 없으며, 그 UI와 선들의 보이는지, _shockT를 바꾼다.
        /// </summary>
        private void HideAll()
        {
            foreach (MemoryOrbGraphic piece in _pieces) piece.enabled = false;
            foreach (TMP_Text label in _names) label.enabled = false;
            foreach (LineRenderer line in _paths) line.enabled = false;
            foreach (LineRenderer line in _trails) line.enabled = false;
            _result.enabled = false;
            _conclusionLabel.enabled = false;
            _conclusionBackdrop.enabled = false;
            _shock.enabled = false;
            _shockT = -1f;
        }

        /// <summary>
        /// 조각마다의 궤적 선과 꼬리 선, 합쳐질 때의 충격파 선을 만든다. 선은 월드 좌표로 그린다.
        /// _lineParent, _lineMaterial, _sortingOrder를 사용하며, _paths, _trails, _shock를 만든다.
        /// </summary>
        private void CreateLines()
        {
            Transform parent = _lineParent;
            for (int i = 0; i < _pieces.Length; i++)
            {
                _paths.Add(CreateLine(parent, $"조합 궤적 {i}"));
                LineRenderer trail = CreateLine(parent, $"조합 꼬리 {i}");
                trail.widthCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
                _trails.Add(trail);
            }
            _shock = CreateLine(parent, "조합 충격파");
            _trailGradient.SetKeys(
                new[] { new GradientColorKey(_trailColor, 0f), new GradientColorKey(_trailColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(_trailColor.a, 1f) });
        }

        /// <summary>
        /// 월드 좌표로 그리는 선 하나를 parent 아래에 만든다.
        /// parent, name, _lineMaterial, _sortingOrder를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer CreateLine(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer line = Shapes.Ensure(go, _lineMaterial, 4);
            line.useWorldSpace = true;
            line.sortingOrder = _sortingOrder;
            line.enabled = false;
            return line;
        }

        /// <summary>
        /// 장면을 한 프레임 진행한다. 단계 시간이 차면 다음 단계로 넘기고, 조각, 이름, 궤적, 결론 구슬, 충격파, 결론 문장을 그 단계에 맞게 둔다.
        /// 조각이 돌기 시작하면 모여들기 소리를, 합쳐지는 순간에는 합쳐짐 소리를 낸다.
        /// dt, 미로의 자리와 바깥 반지름, 스페이스 입력을 사용하며, _phase, _t, _clock, _step과 그 UI와 선들을 바꾼다.
        /// </summary>
        private void Advance(float dt)
        {
            Transform maze = _maze.transform;
            Vector2 pupil = ToCanvas(maze.position);
            float unit = Vector2.Distance(pupil, ToCanvas(maze.position + maze.TransformVector(Vector3.right * _maze.MazeOuterRadius)));
            // 시작한 첫 프레임에는 조각이 나올 자리를 잡는다.
            if (_t < 0f) BeginStep(pupil, unit);
            _t += dt;
            _clock += dt;
            bool space = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame && !ModalInput.Blocks(Modal.Clues);

            switch (_phase)
            {
                case Phase.Gathering:
                    if (_t >= _gatherSeconds) SetPhase(Phase.Waiting);
                    break;
                case Phase.Waiting:
                    if (!space) break;
                    SetPhase(Phase.Spiraling);
                    // 소용돌이 순간을 알려, 조각이 도는 동안 합쳐지는 순간까지 커지는 모여들기 소리와 붙인 연출이 나오게 한다.
                    GameFx.NoteMoment(FxMoments.RING_FUSION_SPIRAL);
                    break;
                case Phase.Spiraling:
                    if (_t < _spiralSeconds) break;
                    _resultShown = true;
                    _shockT = 0f;
                    _voice.EndChorus(false);
                    SetPhase(Phase.Merging);
                    // 합쳐짐 순간을 알려 연출 편집기에서 붙인 합쳐짐 소리와 연출이 나오게 한다.
                    GameFx.NoteMoment(FxMoments.RING_FUSION_MERGE);
                    break;
                case Phase.Merging:
                    // 합쳐짐 순간에 게임 이어가기를 두면 그 시각까지 결론을 새기지 않고 기다린다.
                    if (_t < _mergeSeconds || GameFx.Holding(FxMoments.RING_FUSION_MERGE)) break;
                    _conclusionText = FitConclusion(Strings.Scene(ConclusionOf(_step)), unit);
                    _stamped = 0;
                    _glyphTimes.Clear();
                    _glyphsMoving = false;
                    SetPhase(Phase.Stamping);
                    // 결론 새김 순간과 결론 글을 알려 연출 편집기에서 붙인 연출이 함께 나오게 한다.
                    GameFx.NoteMoment(FxMoments.RING_FUSION_STAMP);
                    GameFx.NoteText(Strings.Scene(ConclusionOf(_step)));
                    break;
                case Phase.Stamping:
                    AdvanceStamp(space);
                    break;
                case Phase.Releasing:
                    if (_t < _releaseSeconds) break;
                    _phase = Phase.Idle;
                    HideAll();
                    return;
            }

            if (_shockT >= 0f) _shockT += dt;
            // 발사한 조각을 따라 마음의 목소리도 가운데로 빨려 든다.
            if (_phase == Phase.Spiraling) _voice.ChorusPull = Mathf.Clamp01(_t / _spiralSeconds);
            PlacePieces(pupil, unit);
            PlaceNames(unit);
            PlaceLines();
            PlaceResult(pupil, unit);
            PlaceConclusion(pupil, unit);
        }

        /// <summary>
        /// 결론 문장을 한 글자씩 새긴다. 새기는 중 스페이스를 누르면 다 새기고, 다 새긴 뒤 스페이스를 누르면 끝난 상태로 둔다.
        /// 이번 프레임에 스페이스를 눌렀는지 space, _t, _clock, _secondsPerChar, 결론 문장을 사용하며, _stamped, 글자마다 새겨진 때, _phase를 바꾼다.
        /// </summary>
        private void AdvanceStamp(bool space)
        {
            int length = _conclusionText.Length;
            if (_stamped < length)
            {
                int shown = _secondsPerChar > 0f ? Mathf.FloorToInt(_t / _secondsPerChar) : length;
                _stamped = space ? length : Mathf.Min(length, shown);
                // 스페이스로 건너뛴 글자는 등장 연출 없이 바로 보인다.
                while (_glyphTimes.Count < _stamped) _glyphTimes.Add(space ? float.NegativeInfinity : _clock);
                return;
            }
            // 다 새긴 문장은 스페이스로 넘긴다.
            if (space)
            {
                SetPhase(Phase.Done);
                if (!_made.Contains(_steps[_step].Result)) _made.Add(_steps[_step].Result);
            }
        }

        /// <summary>
        /// 단계를 바꾸고 단계 시간을 처음으로 돌린다.
        /// phase를 사용하며, _phase와 _t를 바꾼다.
        /// </summary>
        private void SetPhase(Phase phase)
        {
            _phase = phase;
            _t = 0f;
        }

        /// <summary>
        /// 이번 조합을 시작한다. 재료마다 나올 자리와 크기, 색을 잡는다. 앞 결론이면 동공의 결론 구슬에서 나오고 구슬을 숨기며, 아니면 파편 칸에서 나오고 그 칸을 비운다.
        /// 동공의 캔버스 자리 pupil, 바깥 반지름의 캔버스 길이 unit, 이번 조합의 재료와 앞 조합의 결론을 사용하며, _from, _fromSize, _pieceColors, 조각 이름, 파편 칸, 결론 구슬이 있는지, 결론 문장, _phase를 바꾼다.
        /// </summary>
        private void BeginStep(Vector2 pupil, float unit)
        {
            _from.Clear();
            _fromSize.Clear();
            _pieceColors.Clear();
            _conclusionText = "";
            string previous = _step > 0 ? _steps[_step - 1].Result : null;
            IReadOnlyList<string> inputs = _steps[_step].Inputs;
            for (int i = 0; i < PieceCount; i++)
            {
                string input = inputs[i];
                RectTransform slot = _voice.SlotOf(input);
                if (input == previous || slot == null)
                {
                    _from.Add(pupil);
                    _fromSize.Add(_resultSize * unit);
                    _pieceColors.Add(input == previous ? _resultColor : _pieceColor);
                    if (input == previous) _resultShown = false;
                }
                else
                {
                    _from.Add((Vector2)_root.InverseTransformPoint(slot.position) - _root.rect.center);
                    _fromSize.Add(slot.rect.width);
                    _pieceColors.Add(_pieceColor);
                    _voice.SetSlotFilled(input, false);
                }
                _names[i].text = Flags.TitleOf(input) ?? input;
            }
            _voice.BeginChorus(inputs);
            SetPhase(Phase.Gathering);
        }

        /// <summary>
        /// 조각 하나가 소용돌이에서 u(0 테두리 ~ 1 가운데)만큼 갔을 때의 월드 자리를 구한다. 갈수록 빨리 돌며 가운데로 빨려 든다.
        /// 조각 번호 i, 조각 수 count, u, 미로의 자리와 바깥 반지름, 테두리와 소용돌이 설정을 사용하며, 월드 좌표를 반환한다.
        /// </summary>
        private Vector3 SpiralPoint(int i, int count, float u)
        {
            Transform maze = _maze.transform;
            float angle = _firstAngle + i * 360f / count + _spiralTurns * 360f * u * u;
            float radius = _rimRadius * _maze.MazeOuterRadius * (1f - u * u);
            return maze.position + maze.TransformVector(Shapes.Polar(radius, angle));
        }

        /// <summary>
        /// 조각들을 단계에 맞게 둔다. 모일 때는 나온 자리에서 테두리로 오고, 기다릴 때는 테두리에서 일렁이며, 발사한 뒤에는 소용돌이 궤적을 따라 가운데로 모이며 빛난다. 합쳐진 뒤에는 숨긴다.
        /// 동공의 캔버스 자리 pupil, 바깥 반지름의 캔버스 길이 unit, _phase, _t, 조각과 소용돌이 설정을 사용하며, 조각 그림의 자리, 크기, 기울기, 색, 보이는지를 바꾼다.
        /// </summary>
        private void PlacePieces(Vector2 pupil, float unit)
        {
            bool show = _phase == Phase.Gathering || _phase == Phase.Waiting || _phase == Phase.Spiraling;
            int count = show ? PieceCount : 0;
            for (int i = 0; i < _pieces.Length; i++)
            {
                MemoryOrbGraphic piece = _pieces[i];
                if (i >= count)
                {
                    piece.enabled = false;
                    continue;
                }
                float size = _pieceSize * unit;
                float wobble = _clock * _wobbleSpeed + i * 1.9f;
                float tilt = _wobbleAngle * Mathf.Sin(wobble * 1.7f);
                Vector2 rim = ToCanvas(SpiralPoint(i, count, 0f));
                Vector2 position;
                Color color = _pieceColors[i];
                if (_phase == Phase.Gathering)
                {
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / _gatherSeconds));
                    position = Vector2.Lerp(_from[i], rim, u);
                    size = Mathf.Lerp(_fromSize[i], size, u);
                }
                else if (_phase == Phase.Waiting)
                {
                    position = rim;
                    size *= 1f + _wobbleScale * Mathf.Sin(wobble * 2.3f);
                }
                else
                {
                    float u = Mathf.Clamp01(_t / _spiralSeconds);
                    position = ToCanvas(SpiralPoint(i, count, u));
                    size *= Mathf.Lerp(1f, _spiralEndScale, u);
                    tilt = _spiralTurns * 360f * u * u;
                    color = Color.Lerp(color, _flashColor, _spiralGlow * u * u);
                    // 가운데에 가까울수록 고리의 틈이 한 줄로 맞물려 간다.
                    piece.Lock = u * u;
                }
                if (_phase != Phase.Spiraling) piece.Lock = 0f;
                piece.enabled = true;
                RectTransform rect = piece.rectTransform;
                rect.anchoredPosition = position;
                rect.sizeDelta = new Vector2(size, size);
                rect.localRotation = Quaternion.Euler(0f, 0f, 45f + tilt);
                piece.color = color;
            }
        }

        /// <summary>
        /// 조각 이름을 조각에서 동공 반대쪽 바깥으로 둔다. 조각이 테두리에 닿을 무렵 나타나 발사하면 사라진다. 이름을 띄우지 않게 했으면 숨긴다.
        /// 바깥 반지름의 캔버스 길이 unit, _phase, _t, 조각 자리, _showNames와 글 설정을 사용하며, 이름 글의 자리, 크기, 진하기, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceNames(float unit)
        {
            float alpha = 0f;
            if (_phase == Phase.Gathering) alpha = Mathf.Clamp01((_t - (_gatherSeconds - _textFadeSeconds)) / _textFadeSeconds);
            else if (_phase == Phase.Waiting) alpha = 1f;
            else if (_phase == Phase.Spiraling) alpha = 1f - Mathf.Clamp01(_t / _textFadeSeconds);
            int count = alpha > 0f && _showNames ? PieceCount : 0;
            for (int i = 0; i < _names.Length; i++)
            {
                TMP_Text label = _names[i];
                label.enabled = i < count && i < _pieces.Length;
                if (!label.enabled) continue;
                float angle = _firstAngle + i * 360f / count;
                label.fontSize = _nameSize * unit;
                label.rectTransform.anchoredPosition = _pieces[i].rectTransform.anchoredPosition + (Vector2)Shapes.Polar(_nameOffset * unit, angle);
                Color color = _nameColor;
                color.a *= alpha;
                label.color = color;
            }
        }

        /// <summary>
        /// 궤적 선과 충격파를 그린다. 기다릴 때는 조각마다 가운데까지 날아갈 궤적이 나타나고, 날아가는 동안에는 남은 궤적이 옅어지며 조각 뒤에 꼬리가 남는다.
        /// 합쳐진 뒤에는 충격파가 동공에서 퍼지며 사라진다.
        /// _phase, _t, _shockT, 궤적과 충격파 설정, 미로의 크기를 사용하며, _paths, _trails, _shock의 점, 색, 두께, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceLines()
        {
            Transform maze = _maze.transform;
            float world = maze.TransformVector(Vector3.right * _maze.MazeOuterRadius).magnitude;
            int count = _phase == Phase.Waiting || _phase == Phase.Spiraling ? PieceCount : 0;
            float u = _phase == Phase.Spiraling ? Mathf.Clamp01(_t / _spiralSeconds) : 0f;
            float pathAlpha = _phase == Phase.Waiting ? Mathf.Clamp01(_t / _textFadeSeconds) : 1f - Mathf.Clamp01(u * 3f);
            for (int i = 0; i < _paths.Count; i++)
            {
                LineRenderer path = _paths[i];
                path.enabled = i < count && pathAlpha > 0f;
                if (path.enabled)
                {
                    FillSpiral(i, count, u, 1f);
                    Shapes.SetPoints(path, _pathPoints, false);
                    path.widthMultiplier = _pathWidth * world;
                    path.colorGradient = PathGradient(pathAlpha);
                }

                LineRenderer trail = _trails[i];
                trail.enabled = i < count && _phase == Phase.Spiraling && u > 0f;
                if (!trail.enabled) continue;
                float from = Mathf.Max(0f, u - _trailLength);
                FillSpiral(i, count, from, u);
                Shapes.SetPoints(trail, _pathPoints, false);
                trail.widthMultiplier = _trailWidth * world * Mathf.Lerp(1f, _spiralEndScale, u);
                trail.colorGradient = _trailGradient;
            }

            _shock.enabled = _shockT >= 0f && _shockT < _shockSeconds;
            if (!_shock.enabled) return;
            float k = _shockT / _shockSeconds;
            float ease = 1f - (1f - k) * (1f - k);
            float radius = _shockRadius * _maze.MazeOuterRadius * ease;
            for (int p = 0; p < RING_POINTS; p++) _ringPoints[p] = maze.position + maze.TransformVector(Shapes.Polar(radius, 360f * p / RING_POINTS));
            Shapes.SetPoints(_shock, _ringPoints, true);
            _shock.widthMultiplier = _shockWidth * world * (1f - k);
            Color shock = Color.Lerp(_flashColor, _resultColor, k);
            shock.a *= 1f - k;
            Shapes.SetColor(_shock, shock);
        }

        /// <summary>
        /// 조각 하나의 소용돌이에서 from부터 to까지를 _pathPoints에 채운다. 바퀴 각도가 고르게 나뉘도록 u² 기준으로 같은 간격으로 찍는다.
        /// 조각 번호 i, 조각 수 count, from, to(0 테두리 ~ 1 가운데)를 사용하며, _pathPoints를 바꾼다.
        /// </summary>
        private void FillSpiral(int i, int count, float from, float to)
        {
            float a = from * from, b = to * to;
            for (int p = 0; p < PATH_POINTS; p++)
                _pathPoints[p] = SpiralPoint(i, count, Mathf.Sqrt(Mathf.Lerp(a, b, p / (float)(PATH_POINTS - 1))));
        }

        /// <summary>
        /// 날아갈 궤적의 색을 정한다. 조각 쪽 색에서 가운데 끝 색으로 바뀌고, 양 끝은 옅어진다.
        /// alpha(궤적 전체 진하기)와 _pathColor, _pathEndColor, _pathFadeLength를 사용하며, 고친 _pathGradient를 반환한다.
        /// </summary>
        private Gradient PathGradient(float alpha)
        {
            float fade = Mathf.Clamp(_pathFadeLength, 0.001f, 0.499f);
            _pathColorKeys[0] = new GradientColorKey(_pathColor, 0f);
            _pathColorKeys[1] = new GradientColorKey(_pathEndColor, 1f);
            _pathAlphaKeys[0] = new GradientAlphaKey(0f, 0f);
            _pathAlphaKeys[1] = new GradientAlphaKey(Mathf.Lerp(_pathColor.a, _pathEndColor.a, fade) * alpha, fade);
            _pathAlphaKeys[2] = new GradientAlphaKey(Mathf.Lerp(_pathColor.a, _pathEndColor.a, 1f - fade) * alpha, 1f - fade);
            _pathAlphaKeys[3] = new GradientAlphaKey(0f, 1f);
            _pathGradient.SetKeys(_pathColorKeys, _pathAlphaKeys);
            return _pathGradient;
        }

        /// <summary>
        /// 동공의 결론 구슬을 둔다. 합쳐지는 순간 흰 빛으로 작게 나타나 한 번 크게 부풀었다가 제 크기와 색으로 맺히고, 그 뒤로는 일렁인다.
        /// 동공의 캔버스 자리 pupil, 바깥 반지름의 캔버스 길이 unit, _phase, _t, 결론 구슬이 있는지, 합쳐짐과 일렁임 설정을 사용하며, 결론 구슬의 자리, 크기, 기울기, 색, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceResult(Vector2 pupil, float unit)
        {
            _result.enabled = _resultShown;
            if (!_resultShown) return;
            float wobble = _clock * _wobbleSpeed;
            float size = _resultSize * unit * (1f + _wobbleScale * Mathf.Sin(wobble * 2.3f));
            Color color = _resultColor;
            _result.Lock = 0f;
            if (_phase == Phase.Releasing) color.a *= 1f - Mathf.Clamp01(_t / _releaseSeconds);
            if (_phase == Phase.Merging)
            {
                // 합쳐진 순간 고리들이 맞물려 멈췄다가 천천히 풀려 다시 돈다.
                _result.Lock = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / _mergeSeconds));
                float k = Mathf.Clamp01(_t / _mergeSeconds);
                float settle = Mathf.Clamp01(k * 2f);
                size *= Mathf.Lerp(0.7f, 1f, settle) + _swell * Mathf.Sin(settle * Mathf.PI);
                color = Color.Lerp(_flashColor, _resultColor, settle);
            }
            RectTransform rect = _result.rectTransform;
            rect.anchoredPosition = pupil;
            rect.sizeDelta = new Vector2(size, size);
            rect.localRotation = Quaternion.Euler(0f, 0f, 45f + _wobbleAngle * Mathf.Sin(wobble * 1.7f));
            _result.color = color;
        }

        /// <summary>
        /// 결론의 줄바꿈을 공백으로 바꾸고 한 줄 최대 너비 안에 들어갈 글 크기를 정한다.
        /// text, 바깥 반지름의 캔버스 길이 unit과 결론 크기·너비 설정을 사용하며, _fittedConclusionSize에 반지름 대비 글 크기를 저장하고 한 줄 문장을 반환한다.
        /// </summary>
        private string FitConclusion(string text, float unit)
        {
            string singleLine = text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
            _conclusionLabel.fontSize = _conclusionSize * unit;
            float width = WidthOf(singleLine);
            _fittedConclusionSize = _conclusionSize * Mathf.Min(1f, _conclusionWidth * unit / Mathf.Max(1f, width));
            return singleLine;
        }

        /// <summary>
        /// 결론 문장 글의 지금 글자 크기로 한 줄 글의 너비를 잰다.
        /// text와 _conclusionLabel의 글꼴과 크기를 사용하며, 캔버스 단위 너비를 반환한다.
        /// </summary>
        private float WidthOf(string text) => _conclusionLabel.GetPreferredValues(text).x;

        /// <summary>
        /// 결론 문장과 어두운 배경을 원 중앙에 놓고 새긴 글자만큼 보인다. 남은 글자는 투명하게 두어 한 줄의 자리와 배경 너비가 흔들리지 않게 한다.
        /// 동공의 캔버스 자리 pupil, 바깥 반지름의 캔버스 길이 unit, _stamped와 결론 설정을 사용하며, 글과 배경의 자리·크기·색·보이는지 및 글자 꼭짓점을 바꾼다.
        /// </summary>
        private void PlaceConclusion(Vector2 pupil, float unit)
        {
            bool show = (_phase == Phase.Stamping || _phase == Phase.Done || _phase == Phase.Releasing) && _conclusionText.Length > 0;
            _conclusionLabel.enabled = show;
            _conclusionBackdrop.enabled = show;
            if (!show) return;
            string text = _stamped >= _conclusionText.Length
                ? _conclusionText
                : _conclusionText.Substring(0, _stamped) + "<color=#00000000>" + _conclusionText.Substring(_stamped) + "</color>";
            if (_conclusionLabel.text != text) _conclusionLabel.text = text;
            _conclusionLabel.fontSize = _fittedConclusionSize * unit;
            Color conclusion = _conclusionColor;
            if (_phase == Phase.Releasing) conclusion.a *= 1f - Mathf.Clamp01(_t / _releaseSeconds);
            _conclusionLabel.color = conclusion;
            RectTransform rect = _conclusionLabel.rectTransform;
            rect.anchoredPosition = pupil + Vector2.down * (_conclusionOffset * unit);
            RectTransform backdrop = _conclusionBackdrop.rectTransform;
            backdrop.anchoredPosition = rect.anchoredPosition;
            backdrop.sizeDelta = new Vector2(WidthOf(_conclusionText) + _conclusionBackdropPadding * unit * 2f, backdrop.sizeDelta.y);
            Color backdropColor = _conclusionBackdropColor;
            if (_phase == Phase.Releasing) backdropColor.a *= 1f - Mathf.Clamp01(_t / _releaseSeconds);
            _conclusionBackdrop.color = backdropColor;
            StampGlyphs();
        }

        /// <summary>
        /// 새로 새겨진 글자만 크고 옅게 나타났다가 제 크기로 내려앉으며 진해지게 한다. 이미 내려앉은 글자와 문장의 자리는 움직이지 않는다.
        /// 글자마다 새겨진 때, _clock, 새 글자 처음 크기와 내려앉는 시간을 사용하며, 결론 문장 글의 글자 꼭짓점과 색을 바꾼다.
        /// </summary>
        private void StampGlyphs()
        {
            bool moving = false;
            foreach (float time in _glyphTimes)
                if (_clock - time < _glyphSettleSeconds) moving = true;
            // 움직이는 글자가 없으면 TMP가 만든 메시를 그대로 둔다. 방금 멈췄으면 한 번 다시 만들어 바꾼 꼭짓점을 지운다.
            if (!moving && !_glyphsMoving) return;
            _glyphsMoving = moving;
            _conclusionLabel.ForceMeshUpdate();
            if (!moving) return;
            TMP_TextInfo info = _conclusionLabel.textInfo;
            int count = Mathf.Min(_glyphTimes.Count, info.characterCount);
            for (int i = 0; i < count; i++)
            {
                float k = Mathf.Clamp01((_clock - _glyphTimes[i]) / _glyphSettleSeconds);
                TMP_CharacterInfo ch = info.characterInfo[i];
                if (k >= 1f || !ch.isVisible) continue;
                float ease = 1f - (1f - k) * (1f - k);
                float size = Mathf.Lerp(_glyphStartScale, 1f, ease);
                Vector3[] vertices = info.meshInfo[ch.materialReferenceIndex].vertices;
                Color32[] colors = info.meshInfo[ch.materialReferenceIndex].colors32;
                Vector3 center = (vertices[ch.vertexIndex] + vertices[ch.vertexIndex + 2]) * 0.5f;
                for (int v = 0; v < 4; v++)
                {
                    int index = ch.vertexIndex + v;
                    vertices[index] = center + (vertices[index] - center) * size;
                    colors[index].a = (byte)(colors[index].a * ease);
                }
            }
            _conclusionLabel.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        /// <summary>
        /// 월드 좌표를 이 캔버스의 가운데 기준 자리로 바꾼다. 캔버스 가운데에 앵커를 둔 칸의 anchoredPosition으로 쓴다.
        /// world, _worldCamera, 캔버스 카메라를 사용하며, 캔버스 좌표를 반환한다.
        /// </summary>
        private Vector2 ToCanvas(Vector3 world)
        {
            Vector2 screen = _worldCamera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, _canvas.worldCamera, out Vector2 local);
            return local - _root.rect.center;
        }
    }
}

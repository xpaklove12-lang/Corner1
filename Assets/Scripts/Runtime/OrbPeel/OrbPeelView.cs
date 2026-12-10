using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 겹 벗기기 화면. 구슬 칸, 목표와 이번 시도 점수 글, 점수 패널, 제출 버튼, 시도 점, 겹 원 선, 보상 창, 눈꺼풀, 시너지 글을 그리고 겹 벗기기와 깜빡임 연출을 진행한다.
    /// 규칙은 모르고, 게임이 넘긴 값을 보이기만 한다.
    /// </summary>
    public class OrbPeelView : MonoBehaviour
    {
        // 부서질 때 원 선이 옅어지는 데 쓰는 연출 시간의 몫
        private const float RING_FADE_SHARE = 0.5f;
        // 알갱이가 머무는 시간의 가장 짧은 배율과 가장 긴 배율
        private const float DUST_LIFE_MIN = 0.6f;
        private const float DUST_LIFE_MAX = 1.3f;
        // 알갱이가 이 진행도까지는 그대로 보이다가 옅어진다
        private const float DUST_HOLD = 0.3f;
        // 알갱이가 사라질 때 줄어드는 크기 배율
        private const float DUST_END_SCALE = 0.2f;
        // 쌓이는 구슬 높이를 어림할 때 옆 구슬과 떨어지는 간격 배율(구슬 지름에 대한 비율)
        private const float PILE_STEP = 1.1f;
        // 구슬이 많아 한계를 넘을 때 한 번에 줄이는 크기 배율
        private const float PILE_SHRINK = 0.92f;

        [Header("구슬 칸")]
        [Tooltip("손에 든 구슬 칸. 가로로 가운데 정렬하며, 세로 자리는 씬에서 정한다. 핸드가 늘어날 수 있는 만큼 둔다")]
        [SerializeField] private OrbView[] _handSlots = new OrbView[0];
        [Tooltip("선택한 구슬 칸. 자리는 지금 겹의 원 안에서 중력으로 쌓이도록 코드가 옮긴다. 선택이 늘어날 수 있는 만큼 둔다")]
        [SerializeField] private OrbView[] _boardSlots = new OrbView[0];
        [Tooltip("감정 순서(오만, 탐욕, 질투, 분노)대로 구슬 색")]
        [SerializeField] private Color[] _emotionColors = new Color[0];

        [Header("겹")]
        [Tooltip("바깥 원부터 원 선 그림. 안쪽 원부터 깨진다")]
        [SerializeField] private Image[] _layerRings = new Image[0];
        [Tooltip("가운데 동공. 이번 겹 점수가 목표에 가까울수록 조금씩 커진다")]
        [SerializeField] private Image _pupil;
        [Tooltip("홍채 그림. 눈 속 구슬 감정 색으로 서서히 물든다")]
        [SerializeField] private Image _iris;

        [Header("눈의 반응")]
        [Tooltip("홍채가 감정 색으로 물드는 가장 큰 세기(0이면 물들지 않음)")]
        [SerializeField, Range(0f, 1f)] private float _irisTintStrength = 0.85f;
        [Tooltip("이 개수만큼 구슬이 쌓이면 홍채가 가장 진하게 물든다")]
        [SerializeField, Min(1)] private int _irisTintFullCount = 6;
        [Tooltip("홍채 색이 바뀌는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _irisTintSeconds = 0.8f;
        [Tooltip("목표를 채웠을 때 동공 크기 배율. 1이면 바뀌지 않는다")]
        [SerializeField, Range(1f, 1.6f)] private float _pupilMaxScale = 1.3f;
        [Tooltip("동공 크기가 바뀌는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _pupilSeconds = 0.9f;
        [Tooltip("겹마다 원 선의 반지름(캔버스 단위). 바깥 겹부터. 원 선 그림의 반지름과 맞춘다")]
        [SerializeField] private float[] _layerRadii = new float[0];
        [Tooltip("지금 벗기는 겹의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _currentAlpha = 1f;
        [Tooltip("아직 벗기지 않을 안쪽 겹의 원 선 진하기")]
        [SerializeField, Range(0f, 1f)] private float _waitingAlpha = 0.45f;
        [Tooltip("부서진 겹의 원 선 진하기. 0이면 원 선이 남지 않는다")]
        [SerializeField, Range(0f, 1f)] private float _peeledAlpha = 0f;

        [Header("구슬 쌓기")]
        [Tooltip("눈 속 구슬의 중력과 충돌을 계산하는 물리. 구슬 칸의 자리는 여기서 받는다")]
        [SerializeField] private OrbPile _pile;
        [Tooltip("겹마다 쌓이는 구슬 크기 배율(바깥 겹부터). 안쪽 겹은 원이 작아 줄인다")]
        [SerializeField] private float[] _boardOrbScales = { 1f, 0.85f, 0.6f };
        [Tooltip("쌓이는 구슬이 원 선과 떨어지는 간격(캔버스 단위)")]
        [SerializeField, Min(0f)] private float _pileMargin = 14f;
        [Tooltip("구슬이 쌓이는 높이를 어림할 때 쓰는 첫 줄의 높이. 구슬이 놓일 수 있는 맨 아래(-1)에서 맨 위(1) 사이 비율")]
        [SerializeField, Range(-1f, 1f)] private float _pileFloor = -0.85f;
        [Tooltip("구슬이 쌓이는 높이를 어림할 때 쓰는 줄과 줄 사이 간격. 구슬 지름에 대한 비율")]
        [SerializeField, Range(0.5f, 1.2f)] private float _pileRowSpacing = 0.87f;
        [Tooltip("쌓인 구슬이 올라올 수 있는 가장 높은 곳. 원 반지름에 대한 비율이고, 구슬이 많아 이보다 높아지면 구슬을 작게 줄인다")]
        [SerializeField, Range(-1f, 1f)] private float _pileCeiling = 0.1f;
        [Tooltip("구슬이 많아도 이 배율보다 작아지지 않는다")]
        [SerializeField, Range(0.1f, 1f)] private float _minPileScale = 0.25f;
        [Tooltip("손의 구슬 칸 사이 간격(캔버스 단위)")]
        [SerializeField, Min(0f)] private float _handSpacing = 120f;
        [Tooltip("손의 구슬이 많을 때 가장 왼쪽과 가장 오른쪽 구슬 사이의 최대 거리(캔버스 단위). 넘으면 간격을 좁힌다")]
        [SerializeField, Min(0f)] private float _handMaxWidth = 960f;

        [Header("글")]
        [Tooltip("바깥 겹부터 목표 점수 글. 각 겹 원 선의 12시 자리에 놓고, 지금 겹의 것만 보인다")]
        [SerializeField] private TMP_Text[] _targetLabels = new TMP_Text[0];
        [Tooltip("바깥 겹부터 남은 점수 글 뒤의 둥근 판(테두리). 지금 겹의 것만 켠다")]
        [SerializeField] private Image[] _targetPlates = new Image[0];
        [SerializeField] private TMP_Text _layerLabel;
        [SerializeField] private TMP_Text _hintLabel;
        [SerializeField] private TMP_Text _messageLabel;
        [SerializeField] private TMP_Text _synergyLabel;
        [Tooltip("계산 판 제목")]
        [SerializeField] private TMP_Text _calcTitle;
        [Tooltip("손의 구슬에 마우스를 올렸을 때 넣으면 몇 점이 늘어나는지 보이는 글")]
        [SerializeField] private TMP_Text _previewLabel;
        [SerializeField] private TMP_Text _restartLabel;
        [Tooltip("지금 핸드와 선택 수")]
        [SerializeField] private TMP_Text _capacityLabel;
        [Tooltip("시도별 점수, 스테이지 점수와 목표, 총 점수를 보이는 글")]
        [SerializeField] private TMP_Text _scoreLabel;

        [Tooltip("스테이지 점수가 목표에 얼마나 찼는지 보이는 진행 막대. 바탕 안에 꽉 차게 놓고, 오른쪽 앵커를 옮겨 채운다")]
        [SerializeField] private Image _scoreBar;
        [Tooltip("스테이지 점수가 목표에 못 미칠 때 진행 막대의 색")]
        [SerializeField] private Color _barColor = new Color(1f, 0.82f, 0.42f, 1f);
        [Tooltip("스테이지 점수가 목표를 넘겼을 때 진행 막대의 색")]
        [SerializeField] private Color _barReachedColor = new Color(0.55f, 0.88f, 0.55f, 1f);
        [Tooltip("남은 시도 점 앞의 이름 글")]
        [SerializeField] private TMP_Text _attemptsLabel;
        [Tooltip("알림 글 뒤의 판. 글이 있을 때만 켠다")]
        [SerializeField] private GameObject _messagePlate;

        [Header("제출과 리롤")]
        [SerializeField] private Button _submitButton;
        [SerializeField] private TMP_Text _submitLabel;
        [Tooltip("손의 구슬을 새로 뽑는 리롤 버튼")]
        [SerializeField] private Button _rerollButton;
        [SerializeField] private TMP_Text _rerollLabel;

        [Header("턴")]
        [Tooltip("남은 턴 점. 앞에서부터 켠다")]
        [SerializeField] private Image[] _turnPips = new Image[0];
        [SerializeField] private Color _pipOn = Color.white;
        [SerializeField] private Color _pipOff = new Color(1f, 1f, 1f, 0.2f);

        [Header("눈꺼풀")]
        [Tooltip("위 눈꺼풀. 위쪽 끝에 붙어 높이가 늘어난다")]
        [SerializeField] private RectTransform _upperLid;
        [Tooltip("아래 눈꺼풀. 아래쪽 끝에 붙어 높이가 늘어난다")]
        [SerializeField] private RectTransform _lowerLid;
        [Tooltip("눈이 감겼을 때 눈꺼풀 하나의 높이(캔버스 단위)")]
        [SerializeField] private float _lidClosedHeight = 560f;
        [SerializeField, Min(0.01f)] private float _blinkCloseSeconds = 0.25f;
        [SerializeField, Min(0f)] private float _blinkHoldSeconds = 0.2f;
        [SerializeField, Min(0.01f)] private float _blinkOpenSeconds = 0.35f;

        [Header("시너지표")]
        [SerializeField] private Button _tableButton;
        [SerializeField] private TMP_Text _tableButtonLabel;
        [Tooltip("시너지표 판. 처음에는 꺼 둔다")]
        [SerializeField] private GameObject _tablePanel;
        [SerializeField] private TMP_Text _tableTitle;
        [SerializeField] private TMP_Text _tableBody;

        [Header("나올 확률")]
        [SerializeField] private TMP_Text _oddsTitle;
        [Tooltip("확률 패널 본문. 지금은 가진 보물 글만 보인다")]
        [SerializeField] private TMP_Text _oddsBody;
        [SerializeField] private TMP_Text _oddsEmotionHead;
        [SerializeField] private TMP_Text _oddsNumberHead;
        [Tooltip("감정 게이지 줄들 (감정 순서대로)")]
        [SerializeField] private OrbGaugeRow[] _emotionGauges;
        [Tooltip("숫자 게이지 줄들 (가장 작은 숫자부터)")]
        [SerializeField] private OrbGaugeRow[] _numberGauges;
        [Tooltip("숫자 게이지 바의 색")]
        [SerializeField] private Color _numberBarColor = new Color(1f, 0.85f, 0.45f, 0.9f);

        [Header("라이프와 게임 오버")]
        [Tooltip("라이프 하트들. 남은 라이프만큼 진하게, 잃은 것은 흐리게 보인다")]
        [SerializeField] private Image[] _lifeIcons = new Image[0];
        [SerializeField] private Color _lifeOn = new Color(0.93f, 0.33f, 0.38f, 1f);
        [SerializeField] private Color _lifeOff = new Color(1f, 1f, 1f, 0.15f);
        [Tooltip("라이프를 모두 잃었을 때 여는 창과 그 제목, 본문")]
        [SerializeField] private GameObject _gameOverPanel;
        [SerializeField] private TMP_Text _gameOverTitle;
        [SerializeField] private TMP_Text _gameOverBody;

        [Header("보상")]
        [Tooltip("겹을 깬 뒤 핸드와 선택 중 하나를 고르는 창. 처음에는 꺼 둔다")]
        [SerializeField] private GameObject _rewardPanel;
        [SerializeField] private TMP_Text _rewardTitle;
        [SerializeField] private Button _rewardHandButton;
        [SerializeField] private TMP_Text _rewardHandLabel;
        [SerializeField] private Button _rewardSelectButton;
        [SerializeField] private TMP_Text _rewardSelectLabel;
        [Tooltip("한 라운드를 마친 뒤 유물을 고르는 창, 그 제목, 유물 버튼들과 그 글 (같은 순서)")]
        [SerializeField] private GameObject _treasurePanel;
        [SerializeField] private TMP_Text _treasureTitle;
        [SerializeField] private Button[] _treasureButtons;
        [SerializeField] private TMP_Text[] _treasureLabels;

        [Header("연출 다듬기")]
        [Tooltip("떠오르는 점수, 목표 판 튀기, 흔들기를 맡는 연출 묶음")]
        [SerializeField] private OrbPeelFx _fx;
        [Tooltip("점수 숫자가 새 값까지 올라가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _countSeconds = 0.4f;
        [Tooltip("제출하면 점수를 한 단계(구슬 하나, 보너스 하나, 배수 하나)씩 더할 때의 간격(초)")]
        [SerializeField, Min(0.02f)] private float _scoreStepSeconds = 0.55f;
        [Tooltip("구슬이 많을 때 점수를 더하는 연출 전체의 최대 시간(초). 넘으면 구슬 하나의 간격을 줄인다")]
        [SerializeField, Min(0.2f)] private float _scoreMaxSeconds = 6f;
        [Tooltip("마지막 구슬을 더한 뒤 점수를 확정하기 전에 잠시 멈추는 시간(초)")]
        [SerializeField, Min(0f)] private float _scoreEndPause = 0.35f;

        [Header("부서지는 연출")]
        [Tooltip("겹이 부서질 때 흩어지는 알갱이 칸(작은 원 그림). 처음에는 모두 꺼 둔다. 연속으로 부서질 때 모자라지 않게 알갱이 수의 두 배 넘게 둔다")]
        [SerializeField] private Image[] _dustPieces = new Image[0];
        [SerializeField] private Color _dustColor = new Color(0.9f, 0.8f, 0.82f, 1f);
        [Tooltip("부서져 흩어지는 시간(초). 원 선은 앞쪽 절반 동안 옅어지며 사라진다")]
        [SerializeField, Min(0.05f)] private float _dustSeconds = 1.4f;
        [Tooltip("겹 하나가 부서질 때 흩어지는 알갱이 수")]
        [SerializeField, Range(4, 200)] private int _dustCount = 90;
        [Tooltip("알갱이 크기의 가장 작은 값과 가장 큰 값(캔버스 단위)")]
        [SerializeField] private Vector2 _dustSize = new Vector2(5f, 12f);
        [Tooltip("알갱이가 제멋대로 흩어지는 속도(캔버스 단위/초)")]
        [SerializeField, Min(0f)] private float _dustSpeed = 50f;
        [Tooltip("알갱이가 원 바깥쪽으로 번지는 속도(캔버스 단위/초)")]
        [SerializeField, Min(0f)] private float _dustOutward = 25f;
        [Tooltip("알갱이가 아래로 가라앉는 정도(캔버스 단위/초 제곱)")]
        [SerializeField, Min(0f)] private float _dustFall = 90f;

        // 확률 패널 보물 글을 만들 때 쓰는 줄 목록
        private readonly List<string> _oddsLines = new List<string>();
        // 지금 보이는 눈 속 구슬 수
        private int _boardCount;
        // 홍채가 물들 목표 색과, 동공이 바뀌는 지금 크기
        private Color _irisGoal = Color.white;
        private float _pupilScale = 1f;
        // 다음에 쓸 알갱이 칸 번호
        private int _dustNext;
        // 올라가는 숫자: 보이는 값(소수)과 실제 값, 그리고 지금 글에 쓴 정수
        private float _shownStage;
        private float _shownTotal;
        private float _shownBar;
        private int _targetStage;
        private int _targetTotal;
        private float _targetBar;
        private int _drawnStage = -1;
        private int _drawnTotal = -1;
        // 점수 패널을 다시 쓰는 데 필요한 값과, 지난번 스테이지 점수(목표를 처음 넘는 순간을 알아채는 데 씀)
        private int[] _scoreAttempts = new int[0];
        private int _scoreDone;
        private int _scoreTarget;
        private int _prevStageScore;
        private int _currentRing;
        // 손의 구슬 칸이 놓이는 세로 자리
        private float _handY;

        /// <summary>손의 구슬 칸 수. 핸드가 이 수보다 커질 수 없다.</summary>
        public int HandSlotCount => _handSlots.Length;
        /// <summary>선택한 구슬 칸 수. 선택이 이 수보다 커질 수 없다.</summary>
        public int BoardSlotCount => _boardSlots.Length;
        /// <summary>겹 원 선 수. 스테이지 수가 이 수보다 클 수 없다.</summary>
        public int RingCount => _layerRings.Length;

        /// <summary>손의 구슬을 눌렀을 때 알린다. 손에서의 번호를 넘긴다.</summary>
        public event Action<int> HandPicked;
        /// <summary>손의 구슬 위로 마우스가 올라오면 그 번호를, 벗어나면 -1을 알린다.</summary>
        public event Action<int> HandHovered;
        /// <summary>선택한 구슬을 눌렀을 때 알린다. 선택한 구슬에서의 번호를 넘긴다.</summary>
        public event Action<int> BoardPicked;
        /// <summary>제출 버튼을 눌렀을 때 알린다.</summary>
        public event Action Submitted;
        /// <summary>리롤 버튼을 눌렀을 때 알린다.</summary>
        public event Action Rerolled;
        /// <summary>보상 창에서 핸드 늘리기를 골랐을 때 알린다.</summary>
        public event Action RewardHandPicked;
        /// <summary>보상 창에서 선택 늘리기를 골랐을 때 알린다.</summary>
        public event Action RewardSelectPicked;
        /// <summary>유물 창에서 유물을 골랐을 때 (내놓은 유물에서의 번호)</summary>
        public event Action<int> RewardTreasurePicked;

        void Update()
        {
            // 점수 숫자와 진행 막대는 실제 값 쪽으로 빠르게 다가간다.
            float follow = 1f - Mathf.Exp(-5f / _countSeconds * Time.unscaledDeltaTime);
            _shownStage = Follow(_shownStage, _targetStage, follow);
            _shownTotal = Follow(_shownTotal, _targetTotal, follow);
            _shownBar = Follow(_shownBar, _targetBar, follow, 0.001f);
            _scoreBar.rectTransform.anchorMax = new Vector2(_shownBar, 1f);
            int stage = Mathf.RoundToInt(_shownStage);
            int total = Mathf.RoundToInt(_shownTotal);
            if (stage != _drawnStage || total != _drawnTotal) DrawScores(stage, total);
            // 홍채는 감정 색 쪽으로, 동공은 이번 겹 점수의 진행만큼 천천히 바뀐다.
            _iris.color = Color.Lerp(_iris.color, _irisGoal, 1f - Mathf.Exp(-3f / _irisTintSeconds * Time.unscaledDeltaTime));
            float progress = _scoreTarget > 0 ? Mathf.Clamp01(_shownStage / _scoreTarget) : 0f;
            float pupilGoal = Mathf.Lerp(1f, _pupilMaxScale, Mathf.SmoothStep(0f, 1f, progress));
            _pupilScale = Mathf.Lerp(_pupilScale, pupilGoal, 1f - Mathf.Exp(-3f / _pupilSeconds * Time.unscaledDeltaTime));
            _pupil.rectTransform.localScale = Vector3.one * _pupilScale;
            // 눈 속 구슬은 물리가 계산한 자리로 옮긴다.
            for (int i = 0; i < _boardCount; i++) _boardSlots[i].Rect.anchoredPosition = _pile.PositionOf(i);
        }

        void Awake()
        {
            foreach (OrbView slot in _handSlots)
            {
                slot.Clicked += OnHandClicked;
                slot.HoverChanged += OnHandHoverChanged;
            }
            OrbSynergyRules.SetEmotionColors(_emotionColors);
            foreach (OrbView slot in _boardSlots) slot.Clicked += OnBoardClicked;
            _tableButton.onClick.AddListener(ToggleTable);
            _submitButton.onClick.AddListener(OnSubmit);
            _rerollButton.onClick.AddListener(OnReroll);
            _rewardHandButton.onClick.AddListener(OnRewardHand);
            _rewardSelectButton.onClick.AddListener(OnRewardSelect);
            for (int i = 0; i < _treasureButtons.Length; i++)
            {
                int index = i;
                _treasureButtons[i].onClick.AddListener(() => RewardTreasurePicked?.Invoke(index));
            }
            _handY = _handSlots[0].Rect.anchoredPosition.y;
        }

        /// <summary>
        /// 바뀌지 않는 글을 문구 표에서 가져와 채우고 화면을 비운다. 문구 표를 읽은 뒤에 부른다.
        /// 입력값은 없으며, 안내 글과 구슬 칸, 눈꺼풀을 처음 상태로 바꾼다.
        /// </summary>
        public void Setup()
        {
            _hintLabel.text = Strings.Get("peel.hint");
            _restartLabel.text = Strings.Get("peel.restart");
            _tableButtonLabel.text = Strings.Get("peel.table_button");
            _tableTitle.text = Strings.Get("peel.table_title");
            _oddsTitle.text = Strings.Get("peel.odds_title");
            _calcTitle.text = Strings.Get("peel.calc_title");
            _gameOverTitle.text = Strings.Get("peel.gameover_title");
            _rewardTitle.text = Strings.Get("peel.reward_title");
            _submitLabel.text = Strings.Get("peel.submit");
            _attemptsLabel.text = Strings.Get("peel.attempts");
            ResetVisual();
        }

        /// <summary>
        /// 시너지표 본문을 규칙마다 한 칸씩 빈 줄로 나눠 보인다.
        /// lines를 사용하며, 시너지표 본문 글을 바꾼다.
        /// </summary>
        public void SetSynergyTable(IReadOnlyList<string> lines) => _tableBody.text = string.Join("\n\n", lines);

        /// <summary>
        /// 나올 확률 패널을 게이지 바로 보인다. 감정과 숫자는 줄마다 바를, 가진 보물은 글로 보인다.
        /// odds(확률 계산기)와 숫자 범위(minValue, maxValue)를 사용하며, 게이지 줄, 머리글, 본문 글을 바꾼다. 숫자 범위가 줄 수보다 넓으면 앞쪽 숫자만 보인다.
        /// </summary>
        public void ShowOdds(OrbOdds odds, int minValue, int maxValue)
        {
            _oddsEmotionHead.text = Strings.Get("peel.odds_color_head");
            _oddsNumberHead.text = Strings.Get("peel.odds_number_head", ("min", minValue), ("max", maxValue));

            // 감정: 같은 확률일 때 바가 절반쯤 차도록 기준 길이를 정한다.
            int emotionCount = Mathf.Min(OrbCard.EMOTION_COUNT, _emotionGauges.Length);
            var emotionPercents = new float[emotionCount];
            for (int i = 0; i < emotionCount; i++) emotionPercents[i] = odds.EmotionPercent((OrbEmotion)i);
            float emotionScale = GaugeScale(emotionPercents, OrbCard.EMOTION_COUNT);
            for (int i = 0; i < emotionCount; i++)
            {
                Color color = ColorOf((OrbEmotion)i);
                _emotionGauges[i].Set(OrbSynergyRules.EmotionName((OrbEmotion)i), color, color, emotionPercents[i] / emotionScale, PercentText(emotionPercents[i]));
            }
            for (int i = emotionCount; i < _emotionGauges.Length; i++) _emotionGauges[i].Hide();

            // 숫자
            int numberCount = Mathf.Clamp(maxValue - minValue + 1, 0, _numberGauges.Length);
            var numberPercents = new float[numberCount];
            for (int i = 0; i < numberCount; i++) numberPercents[i] = odds.NumberPercent(minValue + i, minValue, maxValue);
            float numberScale = GaugeScale(numberPercents, maxValue - minValue + 1);
            for (int i = 0; i < numberCount; i++)
                _numberGauges[i].Set((minValue + i).ToString(), Color.white, _numberBarColor, numberPercents[i] / numberScale, PercentText(numberPercents[i]));
            for (int i = numberCount; i < _numberGauges.Length; i++) _numberGauges[i].Hide();

            _oddsLines.Clear();
            odds.DescribeTreasures(_oddsLines);
            _oddsBody.text = string.Join("\n", _oddsLines);
        }

        /// <summary>
        /// 게이지 바가 가득 차는 확률을 정한다. 가장 큰 확률과 같은 확률일 때의 두 배 중 큰 쪽이라, 모두 같은 확률이면 바가 절반쯤 차고 늘어난 쪽만 길어진다.
        /// percents(묶음의 확률들)와 kinds(묶음의 종류 수)를 사용하며, 0보다 큰 기준 확률을 반환한다.
        /// </summary>
        private static float GaugeScale(float[] percents, int kinds)
        {
            float max = 0f;
            foreach (float percent in percents) max = Mathf.Max(max, percent);
            return Mathf.Max(max, 200f / Mathf.Max(1, kinds));
        }

        /// <summary>
        /// 확률 값을 게이지 옆 글로 바꾼다. 소수점 아래 필요한 만큼만(최대 첫째 자리) 쓴다.
        /// percent를 사용하며, 예를 들어 "25%"나 "11.1%" 같은 글을 반환한다.
        /// </summary>
        private static string PercentText(float percent) => Strings.Get("peel.odds_percent", ("percent", percent.ToString("0.#", CultureInfo.InvariantCulture)));

        /// <summary>
        /// 시너지표를 열거나 닫는다. 시너지표 버튼이 눌리면 부른다.
        /// 입력값은 없으며, 시너지표 판의 켜짐을 바꾼다.
        /// </summary>
        private void ToggleTable() => _tablePanel.SetActive(!_tablePanel.activeSelf);

        /// <summary>
        /// 연출로 바뀐 눈꺼풀과 겹 원판 크기를 처음 상태로 되돌리고 구슬 칸과 글을 비운다.
        /// 입력값은 없으며, 눈꺼풀 높이, 원판 크기, 구슬 칸, 메시지, 시너지 글을 바꾼다.
        /// </summary>
        public void ResetVisual()
        {
            SetLids(0f);
            // 흩어지던 알갱이를 멈추고 모두 끈다.
            StopAllCoroutines();
            foreach (Image piece in _dustPieces) piece.gameObject.SetActive(false);
            _dustNext = 0;
            foreach (Image ring in _layerRings) ring.rectTransform.localScale = Vector3.one;
            foreach (OrbView slot in _handSlots) slot.Hide();
            foreach (OrbView slot in _boardSlots) slot.Hide();
            _boardCount = 0;
            _pile.Clear();
            _irisGoal = _iris.color = Color.white;
            _pupilScale = 1f;
            _pupil.rectTransform.localScale = Vector3.one;
            ShowMessage("");
            _synergyLabel.text = "";
            _previewLabel.text = "";
            _rewardPanel.SetActive(false);
            _treasurePanel.SetActive(false);
            _gameOverPanel.SetActive(false);
            SetInputEnabled(true);
            // 처음 상태로 돌아갈 때는 숫자와 막대가 0에서 올라오지 않고 바로 맞춘다.
            _shownStage = _targetStage = 0;
            _shownTotal = _targetTotal = 0;
            _shownBar = _targetBar = 0f;
            _prevStageScore = 0;
            _drawnStage = _drawnTotal = -1;
        }

        /// <summary>
        /// 지금 깨는 겹을 정한다. 겹은 안쪽 원부터 깨지므로 지금 원보다 안쪽(번호가 큰) 원은 부서져 사라지고, 지금 원은 진하게, 바깥쪽 원은 옅게 원 선의 진하기를 바꾼다.
        /// ringIndex(0이 가장 바깥 원), stageNumber(몇 번째 스테이지인지, 1부터), stageCount, round(몇 번째 라운드인지, 1부터), roundCount를 사용하며, 원 선의 진하기와 라운드, 겹 번호 글을 바꾼다.
        /// </summary>
        public void ShowLayer(int ringIndex, int stageNumber, int stageCount, int round, int roundCount)
        {
            for (int i = 0; i < _layerRings.Length; i++)
            {
                bool peeled = i > ringIndex;
                bool current = i == ringIndex;
                SetRingAlpha(_layerRings[i], peeled ? _peeledAlpha : current ? _currentAlpha : _waitingAlpha);
            }
            _layerLabel.text = Strings.Get("peel.layer", ("round", round), ("rounds", roundCount), ("n", stageNumber), ("count", stageCount));
        }

        /// <summary>
        /// 손에 든 구슬을 개수에 맞춰 가로로 가운데 정렬해 보이고 남는 칸은 숨긴다.
        /// hand를 사용하며, 손 칸의 구슬, 자리, 켜짐을 바꾼다.
        /// </summary>
        public void ShowHand(IReadOnlyList<OrbCard> hand)
        {
            int count = Mathf.Min(hand.Count, _handSlots.Length);
            float spacing = count > 1 ? Mathf.Min(_handSpacing, _handMaxWidth / (count - 1)) : _handSpacing;
            for (int i = 0; i < _handSlots.Length; i++)
            {
                if (i >= count) { _handSlots[i].Hide(); continue; }
                _handSlots[i].SetHome(new Vector2((i - (count - 1) * 0.5f) * spacing, _handY));
                _handSlots[i].SetStyle(OrbView.Style.Hand);
                _handSlots[i].SetBaseScale(1f);
                _handSlots[i].Show(hand[i], ColorOf(hand[i].Emotion), OrbSynergyRules.EmotionName(hand[i].Emotion));
            }
        }

        /// <summary>
        /// 눈 속 구슬을 지금 겹의 원 안에 보이고 남는 칸은 숨긴다. 구슬 자리는 물리(OrbPile)가 정해 중력으로 떨어져 구르며 쌓인다.
        /// board(눈 속 구슬 전체, 앞쪽이 제출해 고정된 구슬), layerIndex, committedCount(고정된 구슬 수), 쌓기 설정을 사용하며, 눈 속 구슬 칸의 구슬, 자리, 크기, 켜짐, 모양과 물리의 원 크기, 구슬 목록을 바꾼다.
        /// </summary>
        public void ShowBoard(IReadOnlyList<OrbCard> board, int layerIndex, int committedCount)
        {
            int count = Mathf.Min(board.Count, _boardSlots.Length);
            float ringRadius = _layerRadii[layerIndex];
            float scale = layerIndex < _boardOrbScales.Length ? _boardOrbScales[layerIndex] : 1f;
            // 구슬이 많아 쌓인 높이가 한계를 넘으면 구슬을 조금씩 줄여 한계 안에 들어오게 한다.
            for (int guard = 0; guard < 40 && scale > _minPileScale; guard++)
            {
                if (PileTopY(count, ringRadius, scale) <= ringRadius * _pileCeiling) break;
                scale = Mathf.Max(_minPileScale, scale * PILE_SHRINK);
            }
            float diameter = _boardSlots[0].Rect.sizeDelta.x * scale;
            _pile.SetContainer(ringRadius - _pileMargin);
            _pile.Sync(board, count, diameter * 0.5f);
            _boardCount = count;
            for (int i = 0; i < count; i++)
            {
                OrbView slot = _boardSlots[i];
                OrbCard card = board[i];
                slot.Rect.anchoredPosition = _pile.PositionOf(i);
                slot.SetStyle(i < committedCount ? OrbView.Style.Committed : OrbView.Style.Embedded);
                slot.SetBaseScale(scale);
                slot.Show(card, ColorOf(card.Emotion), OrbSynergyRules.EmotionName(card.Emotion));
            }
            for (int i = count; i < _boardSlots.Length; i++) _boardSlots[i].Hide();
            _irisGoal = IrisTint(board, count);
        }

        /// <summary>
        /// 눈 속 구슬의 감정 색을 구슬 수만큼 섞어 홍채가 물들 색을 정한다. 구슬이 적으면 옅고 많을수록 진하다.
        /// board, count(보이는 구슬 수)와 홍채 물들기 설정을 사용하며, 홍채 그림에 곱할 색을 반환한다(구슬이 없으면 흰색).
        /// </summary>
        private Color IrisTint(IReadOnlyList<OrbCard> board, int count)
        {
            if (count == 0) return Color.white;
            Color mix = Color.black;
            for (int i = 0; i < count; i++) mix += ColorOf(board[i].Emotion);
            mix /= count;
            mix.a = 1f;
            float strength = _irisTintStrength * Mathf.Clamp01((float)count / _irisTintFullCount);
            return Color.Lerp(Color.white, mix, strength);
        }

        /// <summary>
        /// 손의 구슬을 지금 더 고를 수 있는지 정한다. 고를 수 없으면 손의 구슬이 흐려지고 마우스를 올려도 반응하지 않는다.
        /// on을 사용하며, 손 칸의 선택 가능 여부를 바꾼다.
        /// </summary>
        public void SetHandSelectable(bool on)
        {
            foreach (OrbView slot in _handSlots) slot.SetSelectable(on);
        }

        /// <summary>
        /// 감정에 맞는 구슬 색을 알려 준다. 확률 패널의 감정 글에 같은 색을 쓰도록 바깥에서 쓴다.
        /// emotion을 사용하며, 구슬 색을 반환한다.
        /// </summary>
        public Color EmotionColor(OrbEmotion emotion) => ColorOf(emotion);

        /// <summary>
        /// 구슬 count개를 줄을 지어 쌓았을 때 가장 위 줄의 높이를 어림한다. 구슬이 많을 때 얼마나 작게 줄일지 정하는 데 쓴다.
        /// count, ringRadius(그 겹 원 선의 반지름), scale(구슬 크기 배율)과 쌓기 설정을 사용하며, 가장 위 줄의 높이를 반환한다.
        /// </summary>
        private float PileTopY(int count, float ringRadius, float scale)
        {
            float diameter = _boardSlots[0].Rect.sizeDelta.x * scale;
            float limit = Mathf.Max(0f, ringRadius - diameter * 0.5f - _pileMargin);
            float step = diameter * PILE_STEP;
            float y = limit * _pileFloor;
            int placed = 0;
            float top = y;
            while (placed < count)
            {
                float half = Mathf.Sqrt(Mathf.Max(0f, limit * limit - y * y));
                placed += Mathf.Max(1, Mathf.FloorToInt(2f * half / step) + 1);
                top = y;
                y += diameter * _pileRowSpacing;
            }
            return top;
        }

        /// <summary>
        /// 지금 핸드와 선택 수를 보인다.
        /// hand(핸드), placed(이번 시도에 새로 박은 수), max(선택), pile(눈 속 구슬 수)를 사용하며, 핸드, 선택, 눈 속 구슬 수 글을 바꾼다.
        /// </summary>
        public void ShowCapacity(int hand, int placed, int max, int pile)
        {
            _capacityLabel.text = Strings.Get("peel.capacity", ("hand", hand), ("placed", placed), ("max", max), ("pile", pile));
        }

        /// <summary>
        /// 시너지표 아래 점수 패널을 채운다. 시도별 점수(아직 안 한 시도는 "-"), 스테이지 점수와 목표, 총 점수를 세 줄로 보인다.
        /// attemptScores, done(한 시도 수), stageScore, target, total을 사용하며, 점수 패널 글과 진행 막대의 폭과 색(목표를 넘기면 다른 색)을 바꾼다.
        /// </summary>
        public void ShowScores(int[] attemptScores, int done, int stageScore, int target, int total)
        {
            _scoreBar.color = target > 0 && stageScore >= target ? _barReachedColor : _barColor;
            // 스테이지 점수가 목표를 처음 넘는 순간 목표 판이 한 번 튄다.
            if (target > 0 && stageScore >= target && _prevStageScore < target) _fx.PulsePlate(_targetPlates[_currentRing].rectTransform);
            _prevStageScore = stageScore;
            // 숫자와 막대는 Update가 새 값까지 올려 보인다. 막대는 폭으로 채워 왼쪽 끝이 둥글게 유지된다.
            _scoreAttempts = attemptScores;
            _scoreDone = done;
            _scoreTarget = target;
            _targetStage = stageScore;
            _targetTotal = total;
            _targetBar = target > 0 ? Mathf.Clamp01((float)stageScore / target) : 0f;
            DrawScores(Mathf.RoundToInt(_shownStage), Mathf.RoundToInt(_shownTotal));
        }

        /// <summary>
        /// 점수 패널 글과 눈 위쪽 목표 판의 남은 점수를 지금 보이는 스테이지 점수와 총 점수로 다시 쓴다. 시도별 점수와 목표는 마지막으로 받은 값을 쓴다.
        /// stage(보이는 스테이지 점수), total(보이는 총 점수)을 사용하며, 점수 패널 글, 목표 판 이름과 숫자, 그린 값 기억을 바꾼다.
        /// </summary>
        private void DrawScores(int stage, int total)
        {
            _drawnStage = stage;
            _drawnTotal = total;
            var parts = new string[_scoreAttempts.Length];
            for (int i = 0; i < parts.Length; i++) parts[i] = i < _scoreDone ? _scoreAttempts[i].ToString() : "-";
            // 목표에서 지금 점수를 뺀 남은 점수를 가장 크게 보인다. 목표를 채우면 달성으로 바뀐다.
            bool reached = _scoreTarget > 0 && stage >= _scoreTarget;
            int remaining = Mathf.Max(0, _scoreTarget - stage);
            // 겹 위쪽 둥근 판에는 남은 점수 숫자만 보인다. 목표를 채우면 0이다.
            if (_currentRing < _targetLabels.Length) _targetLabels[_currentRing].text = remaining.ToString();
            _scoreLabel.text = string.Join("\n", new[]
            {
                reached ? Strings.Get("peel.score_reached") : Strings.Get("peel.score_remaining", ("remaining", remaining)),
                Strings.Get("peel.score_stage", ("stage", stage), ("target", _scoreTarget)),
                Strings.Get("peel.score_attempts", ("list", string.Join(" + ", parts))),
                Strings.Get("peel.score_total", ("total", total)),
            });
        }

        /// <summary>
        /// 보이는 값을 실제 값 쪽으로 옮긴다. 실제 값이 더 작아지면 바로 맞춘다.
        /// shown(보이는 값), actual(실제 값), follow(이번 프레임에 다가가는 비율), snap(이만큼 가까워지면 맞춤)을 사용하며, 새 보이는 값을 반환한다.
        /// </summary>
        private static float Follow(float shown, float actual, float follow, float snap = 0.5f)
        {
            if (actual < shown) return actual;
            float next = shown + (actual - shown) * follow;
            return actual - next < snap ? actual : next;
        }

        /// <summary>
        /// 제출한 점수를 계산 순서대로 보이는 연출이다. 구슬은 하나씩 튀어 오르며 그 값이 위쪽 남은 점수 판로 날아가 더해지고, 보너스와 배수는 남은 점수 판 위에 떠서 더하거나 곱해진다.
        /// 닿을 때마다 판의 남은 점수가 줄고 스테이지 점수와 막대가 따라 오른다. 가운데 "이번 시도" 숫자는 건드리지 않는다.
        /// steps(점수 단계, 마지막 단계의 점수가 이번 시도 점수), stageBefore(이번 시도 전의 스테이지 점수), target(목표 점수)과 연출 설정을 사용하며, 구슬 펄스와 물리 튀어 오름, 점수 글, 스테이지 점수와 막대의 목표 값을 바꾼다.
        /// </summary>
        public IEnumerator PlayScoreSequence(IReadOnlyList<OrbSynergyRules.Step> steps, int stageBefore, int target)
        {
            int count = steps.Count;
            float interval = count > 0 ? Mathf.Min(_scoreStepSeconds, _scoreMaxSeconds / count) : 0f;
            // 글이 남은 점수 판에 닿는 시간은 단계 간격을 넘지 않는다.
            float travel = Mathf.Min(_fx.FlySeconds, interval);
            // 점수 글은 위쪽 남은 점수 판로 날아가고, 닿을 때마다 남은 점수가 줄어든다.
            RectTransform plate = _targetPlates[_currentRing].rectTransform;
            Vector3 center = plate.position;
            foreach (OrbSynergyRules.Step step in steps)
            {
                float wait = travel;
                if (step.Kind == OrbSynergyRules.StepKind.Orb && step.OrbIndex < _boardCount)
                {
                    _boardSlots[step.OrbIndex].Pulse();
                    _pile.Hop(step.OrbIndex);
                    _fx.FlyGain(_boardSlots[step.OrbIndex].Rect.position, center, step.Text);
                }
                else
                {
                    _fx.PopGain(center, step.Text, step.Kind == OrbSynergyRules.StepKind.Multiply);
                    wait = travel * 0.5f;
                }
                yield return new WaitForSecondsRealtime(wait);
                // 글이 닿는 순간 스테이지 점수가 오르고 남은 점수가 줄어든다.
                _targetStage = stageBefore + step.Total;
                _targetBar = target > 0 ? Mathf.Clamp01((float)_targetStage / target) : 0f;
                _fx.PulsePlate(plate);
                if (interval > wait) yield return new WaitForSecondsRealtime(interval - wait);
            }
            if (_scoreEndPause > 0f) yield return new WaitForSecondsRealtime(_scoreEndPause);
        }

        /// <summary>
        /// 점수를 다 더한 뒤 이번 시도 점수 전체를 눈동자 위로 크게 띄운다.
        /// score(이번 시도 점수)를 사용하며, 떠오르는 점수를 재생한다.
        /// </summary>
        public void PlaySubmitFx(int score) => _fx.FloatScore(score);

        /// <summary>
        /// 제출 버튼을 누를 수 있는지 정한다. 구슬을 하나도 박지 않았거나 연출 중이면 누를 수 없다.
        /// on을 사용하며, 제출 버튼의 눌림 가능 여부를 바꾼다.
        /// </summary>
        public void SetSubmitInteractable(bool on) => _submitButton.interactable = on;

        /// <summary>
        /// 겹을 깬 뒤의 보상 창을 연다. 핸드와 선택 중 늘어나는 것이 없는 쪽 버튼은 누를 수 없다.
        /// hand, handNext(고르면 되는 핸드), select, selectNext(고르면 되는 선택)를 사용하며, 보상 창의 글과 버튼을 바꾸고 켠다.
        /// </summary>
        public void ShowReward(int hand, int handNext, int select, int selectNext)
        {
            _rewardHandLabel.text = Strings.Get("peel.reward_hand", ("amount", handNext - hand), ("from", hand), ("to", handNext));
            _rewardSelectLabel.text = Strings.Get("peel.reward_select", ("amount", selectNext - select), ("from", select), ("to", selectNext));
            _rewardHandButton.interactable = handNext > hand;
            _rewardSelectButton.interactable = selectNext > select;
            _rewardPanel.SetActive(true);
        }

        /// <summary>
        /// 보상 창을 닫는다.
        /// 입력값은 없으며, 보상 창을 끈다.
        /// </summary>
        public void HideReward() => _rewardPanel.SetActive(false);

        /// <summary>
        /// 한 라운드를 마친 뒤의 유물 창을 연다. 내놓을 유물이 모자란 칸은 숨긴다.
        /// round(마친 라운드 번호, 1부터)와 offers(내놓을 유물)를 사용하며, 유물 창의 제목, 글, 버튼을 바꾸고 켠다.
        /// </summary>
        public void ShowTreasureChoice(int round, IReadOnlyList<OrbTreasure> offers)
        {
            _treasureTitle.text = Strings.Get("peel.treasure_title", ("round", round));
            for (int i = 0; i < _treasureButtons.Length; i++)
            {
                bool has = i < offers.Count;
                _treasureButtons[i].gameObject.SetActive(has);
                if (has) _treasureLabels[i].text = Strings.Get("peel.reward_treasure", ("name", offers[i].DisplayName), ("description", offers[i].Description));
            }
            _treasurePanel.SetActive(true);
        }

        /// <summary>
        /// 유물 창을 닫는다.
        /// 입력값은 없으며, 유물 창을 끈다.
        /// </summary>
        public void HideTreasureChoice() => _treasurePanel.SetActive(false);

        /// <summary>
        /// 부서져 작아진 원 선들을 원래 크기로 되돌린다. 새 라운드를 시작할 때 쓴다.
        /// 입력값은 없으며, 모든 원 선의 크기를 바꾼다.
        /// </summary>
        public void RestoreRings()
        {
            foreach (Image ring in _layerRings) ring.rectTransform.localScale = Vector3.one;
        }

        /// <summary>
        /// 지금 겹의 목표 점수를 그 겹 원 선의 12시 자리에 보이고 다른 겹의 목표는 숨긴다.
        /// layerIndex(지금 겹)와 target을 사용하며, 목표 글과 목표 판의 글과 켜짐을 바꾼다.
        /// </summary>
        public void ShowTarget(int layerIndex, int target)
        {
            _currentRing = Mathf.Clamp(layerIndex, 0, _targetPlates.Length - 1);
            for (int i = 0; i < _targetLabels.Length; i++)
            {
                bool current = i == layerIndex;
                _targetLabels[i].text = current ? target.ToString() : "";
                _targetPlates[i].gameObject.SetActive(current);
            }
        }

        /// <summary>
        /// 지금 선택한 구슬의 이번 시도 점수를 제출 버튼에 보인다.
        /// sum을 사용하며, 제출 버튼 글을 바꾼다.
        /// </summary>
        public void ShowSum(int sum)
        {
            _submitLabel.text = sum > 0 ? Strings.Get("peel.submit_preview", ("score", sum)) : Strings.Get("peel.submit");
        }

        /// <summary>
        /// 남은 턴만큼 턴 점을 켠다.
        /// turnsLeft를 사용하며, 앞의 turnsLeft개를 켜고 나머지를 끈다.
        /// </summary>
        public void ShowTurns(int turnsLeft)
        {
            for (int i = 0; i < _turnPips.Length; i++) _turnPips[i].color = i < turnsLeft ? _pipOn : _pipOff;
        }

        /// <summary>
        /// 붙은 시너지를 한 줄씩 보인다.
        /// lines를 사용하며, 시너지 글을 바꾼다.
        /// </summary>
        public void ShowSynergies(IReadOnlyList<string> lines) => _synergyLabel.text = string.Join("\n", lines);

        /// <summary>
        /// 손의 구슬을 넣으면 어떻게 되는지 알리는 글을 보인다. 빈 글이면 지운다.
        /// text를 사용하며, 미리보기 글을 바꾼다.
        /// </summary>
        public void ShowPreview(string text) => _previewLabel.text = text;

        /// <summary>
        /// 가운데 아래 메시지를 보인다. 빈 글이면 지운다.
        /// text를 사용하며, 메시지 글을 바꾼다.
        /// </summary>
        public void ShowMessage(string text)
        {
            _messageLabel.text = text;
            _messagePlate.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>
        /// 구슬을 눌러도 되는지 정한다. 연출 중에는 막는다.
        /// on을 사용하며, 모든 구슬 칸의 눌림 가능 여부를 바꾼다.
        /// </summary>
        public void SetInputEnabled(bool on)
        {
            foreach (OrbView slot in _handSlots) slot.SetInteractable(on);
            foreach (OrbView slot in _boardSlots) slot.SetInteractable(on);
        }

        /// <summary>
        /// 남은 라이프를 하트로 보인다. 남은 만큼 진하게, 잃은 것은 흐리게, 최대 라이프를 넘는 하트는 숨긴다.
        /// lives(남은 라이프)와 maxLives(한 판의 라이프 수)를 사용하며, 하트의 켜짐과 색을 바꾼다.
        /// </summary>
        public void ShowLives(int lives, int maxLives)
        {
            for (int i = 0; i < _lifeIcons.Length; i++)
            {
                _lifeIcons[i].gameObject.SetActive(i < maxLives);
                _lifeIcons[i].color = i < lives ? _lifeOn : _lifeOff;
            }
        }

        /// <summary>
        /// 라이프를 모두 잃었을 때 게임 오버 창을 연다. 구슬 칸과 계산 글은 끝 상태로 정리한다.
        /// total(총 점수)을 사용하며, 게임 오버 창의 글과 켜짐, 끝 상태 화면을 바꾼다.
        /// </summary>
        public void ShowGameOver(int total)
        {
            ShowDone();
            _gameOverBody.text = Strings.Get("peel.gameover_body", ("total", total));
            _gameOverPanel.SetActive(true);
        }

        /// <summary>
        /// 눈 속 화면을 짧게 흔든다. 라이프를 잃을 때 쓴다.
        /// 입력값은 없으며, 흔들기 연출을 시작한다.
        /// </summary>
        public void Shake() => _fx.Shake();

        /// <summary>
        /// 세 겹을 다 벗긴 끝 상태를 보인다. 구슬 칸을 숨기고 계산 글을 지운다.
        /// 입력값은 없으며, 구슬 칸, 글, 턴 점을 바꾼다.
        /// </summary>
        public void ShowDone()
        {
            ShowTarget(-1, 0);
            foreach (OrbView slot in _handSlots) slot.Hide();
            foreach (OrbView slot in _boardSlots) slot.Hide();
            _boardCount = 0;
            _pile.Clear();
            _irisGoal = Color.white;
            _synergyLabel.text = "";
            ShowTurns(0);
        }

        /// <summary>
        /// 눈을 감았다 뜨는 연출을 진행한다. 완전히 감긴 순간 whileClosed를 부르고 잠시 머문 뒤 뜬다.
        /// whileClosed와 눈꺼풀 시간을 사용하며, 눈꺼풀 높이를 바꾼다.
        /// </summary>
        public IEnumerator Blink(Action whileClosed)
        {
            yield return AnimateLids(0f, 1f, _blinkCloseSeconds);
            whileClosed();
            yield return new WaitForSeconds(_blinkHoldSeconds);
            yield return AnimateLids(1f, 0f, _blinkOpenSeconds);
        }

        /// <summary>
        /// 겹 하나의 원 선이 먼지가 되어 부서지는 연출을 시작하고, 원 선이 옅어져 사라질 때까지 기다린다. 알갱이는 돌아온 뒤에도 계속 흩어진다.
        /// layerIndex와 부서지는 연출 값을 사용하며, 그 겹 원 선의 진하기와 알갱이 칸을 바꾼다.
        /// </summary>
        public IEnumerator Peel(int layerIndex)
        {
            Image ring = _layerRings[layerIndex];
            StartCoroutine(Shatter(_layerRadii[layerIndex]));
            _fx.Shake();
            float fromAlpha = ring.color.a;
            float fade = _dustSeconds * RING_FADE_SHARE;
            for (float t = 0f; t < fade; t += Time.deltaTime)
            {
                SetRingAlpha(ring, Mathf.Lerp(fromAlpha, 0f, t / fade));
                yield return null;
            }
            SetRingAlpha(ring, _peeledAlpha);
        }

        /// <summary>
        /// 원 선이 있던 자리를 따라 먼지 알갱이를 날린다. 알갱이는 제멋대로 흩어지고 바깥으로 번지며 아래로 가라앉고, 작아지면서 옅어져 사라진다.
        /// radius(원 선 반지름)와 부서지는 연출 값을 사용하며, 알갱이 칸의 켜짐, 자리, 크기, 색을 바꾸고 다 사라지면 끈다.
        /// </summary>
        private IEnumerator Shatter(float radius)
        {
            int count = Mathf.Min(_dustCount, _dustPieces.Length);
            if (count == 0) yield break;
            var pieces = new Image[count];
            var position = new Vector2[count];
            var velocity = new Vector2[count];
            var life = new float[count];
            var size = new float[count];
            float maxLife = 0f;
            for (int i = 0; i < count; i++)
            {
                pieces[i] = _dustPieces[(_dustNext + i) % _dustPieces.Length];
                float angle = UnityEngine.Random.value * Mathf.PI * 2f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                position[i] = direction * radius;
                velocity[i] = UnityEngine.Random.insideUnitCircle * _dustSpeed + direction * _dustOutward;
                life[i] = _dustSeconds * UnityEngine.Random.Range(DUST_LIFE_MIN, DUST_LIFE_MAX);
                size[i] = UnityEngine.Random.Range(_dustSize.x, _dustSize.y);
                maxLife = Mathf.Max(maxLife, life[i]);
                pieces[i].color = _dustColor;
                pieces[i].rectTransform.anchoredPosition = position[i];
                pieces[i].rectTransform.sizeDelta = new Vector2(size[i], size[i]);
                pieces[i].gameObject.SetActive(true);
            }
            _dustNext = (_dustNext + count) % _dustPieces.Length;

            for (float t = 0f; t < maxLife; t += Time.deltaTime)
            {
                for (int i = 0; i < count; i++)
                {
                    if (!pieces[i].gameObject.activeSelf) continue;
                    float progress = t / life[i];
                    if (progress >= 1f)
                    {
                        pieces[i].gameObject.SetActive(false);
                        continue;
                    }
                    velocity[i].y -= _dustFall * Time.deltaTime;
                    position[i] += velocity[i] * Time.deltaTime;
                    float scale = Mathf.Lerp(1f, DUST_END_SCALE, progress);
                    Color color = _dustColor;
                    color.a *= progress < DUST_HOLD ? 1f : 1f - (progress - DUST_HOLD) / (1f - DUST_HOLD);
                    pieces[i].rectTransform.anchoredPosition = position[i];
                    pieces[i].rectTransform.sizeDelta = new Vector2(size[i] * scale, size[i] * scale);
                    pieces[i].color = color;
                }
                yield return null;
            }
            foreach (Image piece in pieces) piece.gameObject.SetActive(false);
        }

        /// <summary>
        /// 눈꺼풀을 from에서 to 비율로 seconds 동안 움직인다.
        /// from, to(0이 뜬 눈, 1이 감긴 눈), seconds를 사용하며, 눈꺼풀 높이를 바꾼다.
        /// </summary>
        private IEnumerator AnimateLids(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                SetLids(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            SetLids(to);
        }

        /// <summary>
        /// 눈꺼풀을 감긴 비율만큼 내린다.
        /// closed(0이 뜬 눈, 1이 감긴 눈)와 _lidClosedHeight를 사용하며, 위아래 눈꺼풀 높이를 바꾼다.
        /// </summary>
        private void SetLids(float closed)
        {
            float height = _lidClosedHeight * closed;
            _upperLid.sizeDelta = new Vector2(_upperLid.sizeDelta.x, height);
            _lowerLid.sizeDelta = new Vector2(_lowerLid.sizeDelta.x, height);
        }

        /// <summary>
        /// 원 선 그림의 진하기만 바꾼다.
        /// ring과 alpha를 사용하며, ring의 색 투명도를 바꾼다.
        /// </summary>
        private static void SetRingAlpha(Image ring, float alpha)
        {
            Color color = ring.color;
            color.a = alpha;
            ring.color = color;
        }

        /// <summary>
        /// 감정에 맞는 구슬 색을 찾는다.
        /// emotion과 _emotionColors를 사용하며, 구슬 색을 반환한다.
        /// </summary>
        private Color ColorOf(OrbEmotion emotion) => _emotionColors[(int)emotion];

        /// <summary>
        /// 남은 리롤 수를 글로 보이고 리롤 버튼을 누를 수 있는지 정한다. 남은 리롤이 없으면 흐려진다.
        /// left(남은 리롤 수)와 on(누를 수 있는지)을 사용하며, 리롤 버튼 글과 눌림 가능 여부를 바꾼다.
        /// </summary>
        public void SetReroll(int left, bool on)
        {
            _rerollLabel.text = Strings.Get("peel.reroll", ("left", left));
            _rerollButton.interactable = on;
        }

        /// <summary>
        /// 리롤 버튼이 눌리면 Rerolled로 알린다.
        /// 입력값은 없으며, Rerolled 구독자에게 알린다.
        /// </summary>
        private void OnReroll() => Rerolled?.Invoke();

        /// <summary>
        /// 제출 버튼이 눌리면 Submitted로 알린다.
        /// 입력값은 없으며, Submitted 구독자에게 알린다.
        /// </summary>
        private void OnSubmit() => Submitted?.Invoke();

        /// <summary>
        /// 보상 창의 핸드 버튼이 눌리면 RewardHandPicked로 알린다.
        /// 입력값은 없으며, RewardHandPicked 구독자에게 알린다.
        /// </summary>
        private void OnRewardHand() => RewardHandPicked?.Invoke();

        /// <summary>
        /// 보상 창의 선택 버튼이 눌리면 RewardSelectPicked로 알린다.
        /// 입력값은 없으며, RewardSelectPicked 구독자에게 알린다.
        /// </summary>
        private void OnRewardSelect() => RewardSelectPicked?.Invoke();

        /// <summary>
        /// 손 칸이 눌리면 그 번호를 HandPicked로 알린다.
        /// slot을 사용하며, HandPicked 구독자에게 칸 번호를 넘긴다.
        /// </summary>
        private void OnHandClicked(OrbView slot) => HandPicked?.Invoke(Array.IndexOf(_handSlots, slot));

        /// <summary>
        /// 손 칸 위로 마우스가 올라오거나 벗어나면 그 번호(벗어나면 -1)를 HandHovered로 알린다.
        /// slot, hovering(올라왔는지)을 사용하며, HandHovered 구독자에게 번호를 넘긴다.
        /// </summary>
        private void OnHandHoverChanged(OrbView slot, bool hovering) => HandHovered?.Invoke(hovering ? Array.IndexOf(_handSlots, slot) : -1);

        /// <summary>
        /// 겹 칸이 눌리면 그 번호를 BoardPicked로 알린다.
        /// slot을 사용하며, BoardPicked 구독자에게 칸 번호를 넘긴다.
        /// </summary>
        private void OnBoardClicked(OrbView slot) => BoardPicked?.Invoke(Array.IndexOf(_boardSlots, slot));
    }
}

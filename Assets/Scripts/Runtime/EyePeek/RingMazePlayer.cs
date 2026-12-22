using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로의 플레이어. W, S로 층을 고르고 A, D로 그 층을 돌리며, 스페이스로 붙어 있는 노드의 방향으로 날아간다.
    /// 날아가다 노드에 닿으면 붙고, 벽에 막히면 원래 노드로 돌아오며, 동공에 닿으면 스테이지가 끝난다.
    /// 끝나면 영혼이 동공으로 빨려 들며 봉인된 동공에 금이 가고, 동공이 깨지는 순간 옛 미로도 함께 먼지로 흩어지고, 빈 눈에서 마음의 목소리와 파편이 나온 뒤 다음 스테이지가 나타난다. 마지막 스테이지 뒤에는 미로가 흩어진 채 모은 조각을 합치는 장면으로 넘어간다. R로 지금 스테이지를 처음부터 다시 한다. 워프홀을 지날 때는 짝 구멍으로 건너뛴다.
    /// </summary>
    public class RingMazePlayer : MonoBehaviour, IPeekPuzzle
    {
        private enum State { OnNode, Flying, Returning, Arrived, Pulling, Changing, Cleared }

        private const int FLAME_POINTS = 10;
        // 미리보기 선에서 한 칸을 나누는 점 수. 옆으로 날 때 원을 따라 휘게 그린다.
        private const int PREVIEW_SUBSTEPS = 6;

        [Header("연결")]
        [SerializeField] private RingMaze _maze;
        [SerializeField] private RingMazeStageChange _stageChange;
        [Tooltip("기억 구슬이 봉인된 동공. 영혼이 닿으면 금이 가고, 깨지는 순간 미로도 함께 흩어진다. 비워 두면 깨지지 않고 미로만 흩어진다")]
        [SerializeField] private PupilSeal _seal;
        [Tooltip("켜면 씬을 시작할 때 스테이지가 바뀔 때처럼 파동 뒤에 미로가 나타나고 동공이 봉인된 뒤 영혼이 나타난다")]
        [SerializeField] private bool _introOnStart = true;
        [Tooltip("봉인된 동공이 다 닫힌 뒤 영혼이 시작 칸에 나타나는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _soulAppearSeconds = 0.4f;
        [Tooltip("미로가 부서진 뒤 동공에서 마음의 목소리와 파편을 보여 주는 장면. 비워 두면 바로 다음 스테이지가 나타난다")]
        [SerializeField] private PupilVoice _voice;
        [Tooltip("기억 조각 세트의 마지막 스테이지 목소리가 끝나면 그 세트를 합치는 장면. 비워 두면 조합 없이 넘어간다")]
        [SerializeField] private FragmentFusion _fusion;
        [Tooltip("세트를 합친 뒤 내담자와 나누는 대화. 비워 두면 대화 없이 다음 스테이지로 넘어간다")]
        [SerializeField] private ClientTalk _talk;
        [Tooltip("마지막 스테이지의 목소리, 조합, 대화가 모두 끝나면 다음 씬으로 넘기는 씬 흐름. 비워 두면 끝난 채로 머문다")]
        [SerializeField] private PeekSceneFlow _sceneFlow;
        [Tooltip("키를 누르면 다음에 날아갈 길을 빛으로 보여 주는 힌트. 다시 시작하거나 스테이지가 바뀌면 끈다. 비워 두면 힌트 없이 동작한다")]
        [SerializeField] private RingMazeHint _hint;

        [Header("비행")]
        [Tooltip("날아갈 때 1초에 지나는 칸 수")]
        [SerializeField, Min(0.1f)] private float _cellsPerSecond = 5f;
        [Tooltip("막혀서 원래 노드로 돌아올 때 1초에 지나는 칸 수")]
        [SerializeField, Min(0.1f)] private float _returnCellsPerSecond = 10f;

        [Header("스테이지")]
        [Tooltip("동공에 닿은 뒤 영혼이 가운데에서 맥박치는 시간(초). 이어서 동공으로 빨려 든다")]
        [SerializeField, Min(0f)] private float _nextStageDelay = 1f;
        [Tooltip("맥박친 뒤 영혼이 작아지며 동공으로 빨려 들어가 사라지는 시간(초). 사라지면 스테이지가 바뀌는 장면이 시작된다")]
        [SerializeField, Min(0.01f)] private float _pullSeconds = 0.4f;

        [Header("개발자 키")]
        [Tooltip("누르면 지금 기억 조각 세트의 남은 미로를 다 푼 것으로 치고 그 세트의 대화로 바로 넘어가는 키. 에디터와 Development Build에서만 동작한다")]
        [SerializeField] private Key _skipToTalkKey = Key.F2;

        [Header("그리기")]
        [SerializeField] private Material _lineMaterial;
        [Tooltip("영혼 크기의 기준. 속 빛, 빛무리, 불꽃 크기가 이 값을 따라 커진다")]
        [SerializeField, Min(0.01f)] private float _orbSize = 0.2f;
        [Tooltip("영혼 속 빛의 색")]
        [SerializeField] private Color _orbColor = new Color(0.8f, 0.95f, 1f, 1f);
        [Tooltip("동공에 닿은 뒤 빛이 커졌다 작아지는 폭 (빛 크기에 대한 비율)")]
        [SerializeField, Range(0f, 1f)] private float _arrivedPulse = 0.4f;
        [Tooltip("영혼 테두리의 Sorting Order. 미로 선과 동공 위에 둔다. 빛무리와 불꽃은 하나 위, 속 빛은 둘 위, 궤적과 비행 미리보기 점선은 하나 아래에 그린다")]
        [SerializeField] private int _sortingOrder = 13;

        [Header("영혼")]
        [Tooltip("속 빛 크기 (영혼 크기에 대한 비율)")]
        [SerializeField, Range(0.1f, 1f)] private float _coreRatio = 0.6f;
        [Tooltip("속 빛을 감싸는 빛무리 크기 (영혼 크기에 대한 비율)")]
        [SerializeField, Min(1f)] private float _glowRatio = 2.2f;
        [SerializeField] private Color _glowColor = new Color(0.3f, 0.6f, 1f, 0.35f);
        [Tooltip("영혼 속 빛 밑에 까는 어두운 테두리 색. 흰 벽 위에서도 영혼 자리가 또렷하게 한다")]
        [SerializeField] private Color _orbCasingColor = new Color(0f, 0f, 0f, 0.6f);
        [Tooltip("영혼 테두리 크기 (속 빛 크기에 대한 비율)")]
        [SerializeField, Min(1f)] private float _orbCasingRatio = 1.7f;
        [Tooltip("빛 크기와 밝기가 일렁이는 폭 (비율)")]
        [SerializeField, Range(0f, 0.5f)] private float _flicker = 0.15f;
        [Tooltip("일렁이는 빠르기. 불꽃이 흔들리는 빠르기도 이 값을 따른다")]
        [SerializeField, Min(0f)] private float _flickerSpeed = 3f;
        [Tooltip("영혼에서 피어오르는 불꽃 가닥 수")]
        [SerializeField, Range(0, 6)] private int _flameCount = 3;
        [Tooltip("불꽃 가닥 길이")]
        [SerializeField, Min(0f)] private float _flameLength = 0.32f;
        [Tooltip("불꽃 가닥 밑동 두께. 끝으로 갈수록 가늘어진다")]
        [SerializeField, Min(0.005f)] private float _flameWidth = 0.13f;
        [Tooltip("불꽃 가닥끼리 벌어진 각도(도)")]
        [SerializeField, Range(0f, 120f)] private float _flameSpread = 35f;
        [Tooltip("불꽃 가닥이 옆으로 흔들리는 폭")]
        [SerializeField, Min(0f)] private float _flameSway = 0.05f;
        [Tooltip("가만히 있을 때 불꽃이 피어오르는 방향 (미로 기준). 움직이면 움직이는 반대쪽으로 끌린다")]
        [SerializeField] private Vector2 _flameRestDirection = Vector2.up;
        [Tooltip("이 빠르기(초당 거리) 이상으로 움직이면 불꽃이 완전히 뒤로 끌린다")]
        [SerializeField, Min(0.01f)] private float _flameDragSpeed = 2f;
        [Tooltip("불꽃 방향이 바뀐 방향을 따라가는 빠르기. 클수록 빨리 따라간다")]
        [SerializeField, Min(0.1f)] private float _flameFollow = 10f;
        [Tooltip("불꽃 밑동 색. 끝으로 갈수록 투명해진다")]
        [SerializeField] private Color _flameColor = new Color(0.35f, 0.7f, 1f, 0.8f);
        [Tooltip("노드에 붙어 있을 때 영혼 진하기 배율. 낮추면 영혼이 비쳐 밑의 노드 모양과 방향 꺾쇠가 보인다. 0이면 영혼은 숨고 노드의 서 있음 표시만 보인다")]
        [SerializeField, Range(0f, 1f)] private float _restAlpha = 1f;
        [Tooltip("노드에 붙거나 떠날 때 영혼과 서 있음 표시가 바뀌는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _restSeconds = 0.15f;
        [Tooltip("노드의 서 있음 표시가 가운데에서 가장자리까지 한 번 차오르는 데 걸리는 시간(초). 차오르고 나면 처음부터 다시 차오른다")]
        [SerializeField, Min(0.1f)] private float _restWaveSeconds = 1.4f;
        [Tooltip("차오르기 시작할 때의 크기 (노드 속 크기에 대한 비율)")]
        [SerializeField, Range(0f, 1f)] private float _restWaveStart = 0.15f;

        [Header("비행 미리보기")]
        [Tooltip("노드에 붙어 있을 때 지금 날아가면 지날 길을 그리는 점선의 두께")]
        [SerializeField, Min(0.005f)] private float _previewWidth = 0.05f;
        [Tooltip("노드나 동공에 닿는 비행의 점선 색")]
        [SerializeField] private Color _previewColor = new Color(0.55f, 0.85f, 1f, 0.6f);
        [Tooltip("벽에 막혀 돌아오는 비행의 점선 색")]
        [SerializeField] private Color _previewBlockedColor = new Color(1f, 0.45f, 0.45f, 0.5f);
        [Tooltip("층이 다 돈 뒤 미리보기 선이 나타나는 데 걸리는 시간(초). 층이 도는 동안에는 선을 숨긴다")]
        [SerializeField, Min(0.01f)] private float _previewFadeSeconds = 0.12f;
        [Tooltip("미리보기 점선에서 점 하나의 길이")]
        [SerializeField, Min(0.01f)] private float _previewDashLength = 0.1f;
        [Tooltip("미리보기 점선에서 점 사이 틈의 길이")]
        [SerializeField, Min(0.01f)] private float _previewGapLength = 0.12f;
        [Tooltip("미리보기 점선이 날아갈 쪽으로 흐르는 빠르기(초당 거리). 0이면 멈춰 있다")]
        [SerializeField, Min(0f)] private float _previewDashFlow = 0.25f;

        [Header("벽에 막히는 자리 강조")]
        [Tooltip("벽에 막히는 길이 벽에 닿는 자리에 맺히는 빛 색")]
        [SerializeField] private Color _wallHitColor = new Color(1f, 0.4f, 0.4f, 0.95f);
        [Tooltip("벽에 맺히는 빛 구슬 크기")]
        [SerializeField, Min(0.01f)] private float _previewHitSize = 0.14f;
        [Tooltip("벽에 맺히는 빛과 서 있는 자리 빛 밑에 까는 어두운 테두리 색. 흰 벽 위에서도 또렷하게 한다")]
        [SerializeField] private Color _previewCasingColor = new Color(0f, 0f, 0f, 0.65f);
        [Tooltip("어두운 테두리 크기 (빛 크기에 대한 배율)")]
        [SerializeField, Min(1f)] private float _previewCasingScale = 2.4f;

        [Header("서 있는 자리 빛")]
        [Tooltip("노드에 붙어 있을 때 영혼이 서 있는 자리에 작은 빛을 맺을지")]
        [SerializeField] private bool _showStandGlow = true;
        [Tooltip("노드에 붙어 있을 때 영혼이 서 있는 자리에 작게 맺히는 빛의 색. 날아갈 길이 보이는 동안 함께 보인다")]
        [SerializeField] private Color _standGlowColor = new Color(0.6f, 0.95f, 1f, 0.95f);
        [Tooltip("서 있는 자리 빛 크기")]
        [SerializeField, Min(0.01f)] private float _standGlowSize = 0.06f;

        [Header("궤적")]
        [Tooltip("궤적을 그리는 재질. 가운데가 밝고 가장자리가 번지며 아래 그림에 밝기를 더하는 빛줄기 재질을 쓴다")]
        [SerializeField] private Material _trailMaterial;
        [Tooltip("날아간 자리에 남은 궤적의 빛무리가 사라지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _trailSeconds = 0.4f;
        [Tooltip("궤적 빛무리의 머리 쪽 두께. 꼬리로 갈수록 가늘어진다")]
        [SerializeField, Min(0.005f)] private float _trailWidth = 0.12f;
        [Tooltip("궤적 빛무리의 머리 쪽 색. 꼬리로 갈수록 투명해진다")]
        [SerializeField] private Color _trailColor = new Color(0.3f, 0.65f, 1f, 0.7f);
        [Tooltip("궤적 가운데 밝은 속심의 두께. 빛무리 두께에 곱한다")]
        [SerializeField, Range(0.05f, 1f)] private float _trailCoreRatio = 0.3f;
        [Tooltip("속심이 사라지는 시간. 빛무리 시간에 곱한다")]
        [SerializeField, Range(0.05f, 1f)] private float _trailCoreLife = 0.6f;
        [Tooltip("속심의 머리 쪽 색. 꼬리로 갈수록 투명해진다")]
        [SerializeField] private Color _trailCoreColor = new Color(0.85f, 0.95f, 1f, 1f);

        private State _state;
        private int _node;
        private int _selectedRing;
        private float _progress;
        // 동공에 닿은 뒤나 빨려 들기 시작한 뒤 지난 시간
        private float _arrivedTime;
        // 목소리를 아직 다 보이지 않은, 방금 푼 스테이지 번호(-1이면 없음)와 그 목소리를 시작했는지
        private int _voiceStage = -1;
        private bool _voiceStarted;
        // 합치는 중이거나 그 뒤 대화 중인 조합 차례(-1이면 없음)와 대화를 시작했는지
        private int _setStep = -1;
        private bool _talking;
        // 연출 편집기의 장면 바로 가기가 고른 장면부터 대화를 시작하도록 시작 장면 필드 추가
        private string _talkStart;
        // 퍼즐 기록: 지금 기록 중인 스테이지 이름, 조작할 수 있게 되면 기록을 시작해야 하는지
        private string _metricKey;
        private bool _metricPending;
        // 다음 스테이지에서 봉인된 동공이 다 닫힌 뒤 지난 시간
        private float _soulAppearT;
        private List<RingFlightStep> _path = new List<RingFlightStep>();
        private RingFlight _flight;
        private LineRenderer _orb;
        private LineRenderer _orbCasing;
        private TrailRenderer _trail;
        private TrailRenderer _trailCore;
        // 비행 미리보기 점선의 점들. 프레임마다 필요한 만큼 앞에서부터 쓰고 남는 것은 숨긴다.
        private List<LineRenderer> _previewDashes = new List<LineRenderer>();
        private int _previewDashUsed;
        private List<Vector3> _dashPoints = new List<Vector3>();
        // 벽에 맺히는 빛 구슬과 서 있는 자리 빛, 각각 밑의 어두운 테두리
        private LineRenderer _wallHit;
        private LineRenderer _wallHitCasing;
        private LineRenderer _standGlow;
        private LineRenderer _standGlowCasing;
        private List<Vector3> _previewPoints = new List<Vector3>();
        // 미리보기 선의 보이는 정도. 층이 도는 동안 0이 되고, 다 돌면 1까지 차오른다.
        private float _previewAlpha;
        // 지금 경로에서 공이 이미 지난 칸 번호. 워프로 건너뛴 칸을 지났는지 알아내는 데 쓴다.
        private int _reachedStep;
        // 지금 비행의 방향. 벽까지 가는 방향을 정하는 데 쓴다.
        private RingFlyDirection _flyDirection;
        // 벽에 막혔을 때 마지막 칸 가운데에서 벽까지 더 가는 칸 수. 벽에 막히지 않았으면 0이다.
        private float _wallReach;
        private LineRenderer _glow;
        private LineRenderer[] _flames;
        private Vector3[] _flamePoints = new Vector3[FLAME_POINTS];
        // 불꽃이 향하는 미로 기준 각도(도). 움직임을 따라 부드럽게 바뀐다.
        private float _flameAngle = 90f;
        private Vector3 _lastOrbPosition;
        // 일렁임 노이즈의 출발점. 매번 같은 모양으로 일렁이지 않게 한다.
        private float _noiseSeed;
        // 불꽃 가닥 색과 지금 칠해 둔 영혼 진하기. 진하기가 바뀔 때만 불꽃 색을 다시 칠한다.
        private Gradient _flameGradient = new Gradient();
        private float _flameAlpha = -1f;
        // 노드에 붙어 옅어진 정도(0~1). 붙어 있으면 1로, 날아가면 0으로 간다.
        private float _restT;

        /// <summary>영혼이 붙어 있는 노드 번호</summary>
        public int CurrentNode => _node;
        /// <summary>영혼이 노드에 붙어 있어 층을 돌리고 날릴 수 있는 상태인지</summary>
        public bool IsOnNode => _state == State.OnNode;
        /// <summary>영혼이 날아가거나 막혀 돌아오는 중인지</summary>
        public bool IsFlying => _state == State.Flying || _state == State.Returning;

        /// <summary>차례로 푸는 스테이지 수</summary>
        public int StageCount => _maze.StageCount;
        /// <summary>지금까지 동공에 닿아 푼 스테이지 수</summary>
        public int SolvedStages => _maze.Stage + (_state == State.Arrived || _state == State.Pulling || _state == State.Cleared ? 1 : 0);
        /// <summary>판을 푼 뒤 목소리와 다음 미로를 멈춰 둘지. 푼 판의 단서를 보이는 쪽이 켜고 끈다</summary>
        public bool HoldAfterClear { get; set; }

        /// <summary>동공 껍질이 아직 깨지는 중인지</summary>
        private bool SealBreaking => _seal != null && _seal.IsBreaking;
        // 스테이지가 바뀔 때 영혼이 나타난 정도 (0~1). 봉인된 동공이 없으면 미로와 함께 나타난다.
        private float SoulAppear => _seal == null ? 1f : Mathf.Clamp01(_soulAppearT / _soulAppearSeconds);

        void Start()
        {
            CreateOrb();
            // 실패한 대화를 다시 하면 그 세트의 결론 뒤 대화부터 잇는다.
            if (ResumeAfterSet(CounselRetry.TakeResumePoint())) return;
            Restart();
            if (_introOnStart) BeginIntro();
            else if (_seal != null) _seal.Show();
        }

        void Update()
        {
            BeginMetricWhenPlayable();
            ReadInput();
            Advance(Time.deltaTime);
            PlaceOrb();
        }

        /// <summary>
        /// 다시 하기로 이 씬을 부른 경우, 조합 차례 step까지 모으고 합친 상태로 두고 그 세트 뒤 대화부터 시작한다. 다음 스테이지 미로는 대화가 끝난 뒤에 나타난다.
        /// 마음의 목소리, 조합, 대화가 없거나, step 뒤에 대화나 다음 스테이지가 없으면 아무것도 하지 않는다.
        /// step(이어 할 조합 차례, -1이면 처음부터)과 그 차례의 마지막 스테이지를 사용하며, 파편 칸, 얻은 결론, 미로 스테이지, 플레이어, 시작 장면, _setStep, _talking을 바꾸고 이었으면 true를 반환한다.
        /// </summary>
        private bool ResumeAfterSet(int step)
        {
            if (step < 0 || _voice == null || _fusion == null || _talk == null) return false;
            int last = _fusion.LastStageOf(step);
            if (last < 0 || last + 1 >= _maze.StageCount || _fusion.TalkSceneOf(step).Length == 0) return false;
            for (int stage = 0; stage <= last; stage++) _voice.Skip(stage);
            for (int done = 0; done <= step; done++) _fusion.MarkMade(done);
            _maze.LoadStage(last + 1);
            Restart();
            BeginIntro();
            // 대화는 다음 Advance에서 조합이 끝난 뒤처럼 시작하고, 끝나면 새 미로의 멈춤을 푼다.
            _stageChange.HoldBeforeAppear = true;
            _setStep = step;
            _talking = false;
            return true;
        }

        /// <summary>
        /// 지정한 번호의 링 미로 스테이지로 즉시 이동해 처음 상태로 시작한다.
        /// stage 번호를 사용하며, 진행 중인 연출(목소리·조합·대화·스테이지 전환)을 멈추고 미로와 플레이어 상태를 바꾼다.
        /// </summary>
        public void JumpToStage(int stage)
        {
            if (_maze == null || _maze.StageCount == 0) return;
            int target = Mathf.Clamp(stage, 0, _maze.StageCount - 1);
            SkipVoice();
            if (_fusion != null) _fusion.Stop();
            if (_talk != null) _talk.Stop();
            _setStep = -1;
            _talking = false;
            if (_stageChange != null) _stageChange.Stop();
            _maze.LoadStage(target);
            Restart();
            if (_seal != null) _seal.Show();
        }

        /// <summary>
        /// 현재 플레이 중인 스테이지를 동공 도달 상태로 즉시 전환해 다음 스테이지 흐름을 진행한다.
        /// 현재 플레이어 상태를 사용하며, _state와 _arrivedTime을 바꾼다.
        /// </summary>
        public void ClearCurrentStage()
        {
            if (_state != State.OnNode && _state != State.Flying && _state != State.Returning) return;
            EndMetric(true);
            _state = State.Arrived;
            _arrivedTime = 0f;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 연출 편집기의 장면 바로 가기가 미로 대화 장면으로 가도록 대화 바로 시작 추가
        /// <summary>
        /// 대화 장면 sceneId부터 대화를 바로 시작한다. 그 장면에 닿는 대화를 가진 조합 차례까지 모으고 합친 상태로 두고, 다음 스테이지 미로는 대화가 끝난 뒤에 나타난다.
        /// 진행 중인 목소리, 조합, 대화, 스테이지 바뀜 장면은 멈춘다. 그 장면에 닿는 차례가 없거나 그 차례 뒤에 스테이지가 없으면 아무것도 하지 않는다.
        /// sceneId와 조합 차례의 대화 장면을 사용하며, 파편 칸, 얻은 결론, 미로 스테이지, 플레이어, _setStep, _talking, _talkStart를 바꾸고 시작했으면 true를 반환한다.
        /// </summary>
        public bool JumpToTalk(string sceneId)
        {
            int step = TalkStepOf(sceneId);
            // 실패 엔딩 뒤 씬을 떠나는 중에 대화를 멈추면 씬 전환이 끊기므로 옮기지 않는다.
            if (step < 0 || _talk.IsLeaving) return false;
            int last = _fusion.LastStageOf(step);
            if (last < 0 || last + 1 >= _maze.StageCount) return false;
            SkipVoice();
            _fusion.Stop();
            _talk.Stop();
            if (_stageChange != null) _stageChange.Stop();
            _setStep = -1;
            _talking = false;
            if (!ResumeAfterSet(step)) return false;
            _talkStart = sceneId;
            return true;
        }

        // 장면 바로 가기가 앞 대화로 돌아갈 때 씬을 다시 부를지 정하도록 뒤 진행 확인 추가
        /// <summary>
        /// 조합 차례 step의 대화보다 뒤까지 이미 진행했는지 본다. 뒤 스테이지의 조각이나 뒤 차례의 결론을 얻었으면 그 대화 때의 단서 상태가 아니다.
        /// step, 마음의 목소리의 모은 조각, 조합의 얻은 결론을 사용하며, 뒤까지 진행했으면 true를 반환한다.
        /// </summary>
        public bool IsPastTalk(int step)
        {
            if (_voice == null || _fusion == null || step < 0) return false;
            int last = _fusion.LastStageOf(step);
            // 뒤 스테이지의 목소리가 도는 중이면 옮길 때 그 조각을 얻은 것으로 치므로 뒤까지 진행한 것으로 본다.
            if (_voiceStage > last) return true;
            foreach (string flag in _voice.Collected)
            {
                if (_voice.StageOf(flag) > last) return true;
            }
            return _fusion.Made.Count > step + 1;
        }

        /// <summary>
        /// 대화 장면 sceneId에 닿는 대화를 가진 조합 차례를 찾는다. 차례의 첫 대화 장면에서 선택지를 따라가 닿는지 본다.
        /// sceneId, 조합 차례의 대화 장면, 대화를 사용하며, 찾은 차례 번호(없으면 -1)를 반환한다.
        /// </summary>
        public int TalkStepOf(string sceneId)
        {
            if (_talk == null || _fusion == null || _voice == null || string.IsNullOrEmpty(sceneId)) return -1;
            for (int step = 0; step < _fusion.StepCount; step++)
            {
                string start = _fusion.TalkSceneOf(step);
                if (start.Length > 0 && _talk.Reaches(start, sceneId)) return step;
            }
            return -1;
        }

        /// <summary>
        /// 마지막 미로와 조합을 마치고 결론 문장을 넘기기 직전으로 이동한다.
        /// 미로의 마지막 스테이지와 조합 차례를 사용하며, 획득 조각과 결론, 미로 완료 상태와 결론 표시를 바꾼다.
        /// </summary>
        public void JumpToExitConclusion()
        {
            if (_voice == null || _fusion == null || _maze.StageCount == 0) return;
            int last = _maze.StageCount - 1;
            int step = _fusion.StepEndingAt(last);
            if (step < 0) return;

            JumpToStage(last);
            for (int stage = 0; stage <= last; stage++) _voice.Skip(stage);
            for (int done = 0; done < step; done++) _fusion.MarkMade(done);
            BeginStageChange();
            _stageChange.Stop();
            if (_seal != null) _seal.Empty();
            _voiceStage = -1;
            _setStep = step;
            _fusion.ShowConclusion(step);
        }
#endif

        /// <summary>
        /// 조작할 수 있는 상태가 되면 그 스테이지의 퍼즐 기록을 시작한다.
        /// _metricPending, _state, 미로 스테이지를 사용하며, 시작하면 _metricKey를 정하고 _metricPending을 끈다.
        /// </summary>
        private void BeginMetricWhenPlayable()
        {
            if (!_metricPending || _state != State.OnNode) return;
            _metricPending = false;
            _metricKey = "RingMaze-Stage" + _maze.Stage;
            PlayMetrics.PuzzleBegin(_metricKey);
        }

        /// <summary>
        /// 기록 중인 스테이지가 있으면 결과를 남기고 끝낸다.
        /// cleared(동공에 닿아 풀었는지)를 사용하며, _metricKey를 비운다.
        /// </summary>
        private void EndMetric(bool cleared)
        {
            if (_metricKey == null) return;
            PlayMetrics.PuzzleEnd(_metricKey, cleared);
            _metricKey = null;
        }

        /// <summary>
        /// 미로 회전, 사라진 노드, 플레이어를 처음 상태로 되돌린다.
        /// 배치의 시작 노드와 미로의 크기 배율을 사용하며, _maze의 회전과 사라진 노드, _node, _state, 고른 층, 궤적 두께를 바꾸고 남은 궤적을 지운다. 빛의 길 힌트가 있으면 끈다.
        /// </summary>
        private void Restart()
        {
            EndMetric(false);
            _metricPending = true;
            _maze.ResetTurns();
            _maze.ResetNodes();
            _node = _maze.Layout.StartNode;
            _state = State.OnNode;
            _selectedRing = _maze.Layout.Node(_node).Ring;
            _maze.SelectedRing = _selectedRing;
            _trail.widthMultiplier = _trailWidth * _maze.SizeScale;
            _trailCore.widthMultiplier = _trailWidth * _trailCoreRatio * _maze.SizeScale;
            ClearTrails();
            if (_hint != null) _hint.Hide();
        }

        /// <summary>
        /// 키 입력을 읽어 층 선택, 회전, 발사, 다시 시작을 처리한다.
        /// Keyboard.current를 사용하며, 고른 층과 미로 회전, 비행 상태를 바꾼다.
        /// </summary>
        private void ReadInput()
        {
            Keyboard kb = Keyboard.current;
            // 모은 단서를 읽는 동안에는 미로를 움직이지 않는다.
            if (kb == null || ModalInput.Blocks(Modal.Clues)) return;
            // 다음 씬으로 넘어가는 동안에는 다시 하지 않는다.
            if (_sceneFlow != null && _sceneFlow.IsLeaving) return;

            if (kb.rKey.wasPressedThisFrame)
            {
                SkipVoice();
                if (_fusion != null) _fusion.Stop();
                if (_talk != null) _talk.Stop();
                _setStep = -1;
                _talking = false;
                _stageChange.Stop();
                // 마지막 스테이지가 흩어져 미로가 비었으면 그 스테이지를 다시 그린다.
                if (_state == State.Cleared) _maze.LoadStage(_maze.Stage);
                Restart();
                if (_seal != null) _seal.Show();
                return;
            }
            if ((Application.isEditor || Debug.isDebugBuild) && _skipToTalkKey != Key.None && kb[_skipToTalkKey].wasPressedThisFrame)
            {
                SkipToTalk();
                return;
            }
            // 동공에 닿은 뒤 스테이지가 바뀌는 장면 동안과 모두 끝난 뒤에는 층을 고르지 않는다.
            if (_state == State.Arrived || _state == State.Pulling || _state == State.Changing || _state == State.Cleared) return;
            if (kb.wKey.wasPressedThisFrame) SelectRing(_selectedRing - 1);
            if (kb.sKey.wasPressedThisFrame) SelectRing(_selectedRing + 1);

            if (_state != State.OnNode) return;
            if (kb.aKey.wasPressedThisFrame) TurnSelected(-1);
            if (kb.dKey.wasPressedThisFrame) TurnSelected(1);
            if (kb.spaceKey.wasPressedThisFrame && !_maze.IsTurning) Launch();
        }

        /// <summary>
        /// 지금 기억 조각 세트의 남은 미로를 다 푼 것으로 치고 조각과 결론을 얻은 뒤, 그 세트의 대화로 바로 넘어간다. 대화가 없는 마지막 세트는 합치는 장면으로 넘어간다.
        /// 대화 중이거나 남은 세트가 없으면 아무것도 하지 않는다. 미로의 스테이지, _voiceStage, _setStep, 조합 차례를 사용하며, 파편 칸, 조합, 미로 스테이지, 스테이지 바뀜 장면, 봉인된 동공, _setStep을 바꾼다.
        /// </summary>
        private void SkipToTalk()
        {
            if (_voice == null || _fusion == null || _talk == null || _talking) return;
            // 이미 푼 스테이지의 목소리나 조합이 나오는 중이면 미로는 다음 스테이지를 불러온 뒤라, 푼 스테이지의 세트를 찾는다.
            bool pending = _voiceStage >= 0 || _setStep >= 0;
            if (_state == State.Cleared && !pending) return;
            int first = _voiceStage >= 0 ? _voiceStage : _setStep >= 0 ? 0 : _maze.Stage;
            int last = first;
            while (last < _maze.StageCount && (_setStep >= 0 ? _fusion.StepEndingAt(last) != _setStep : _fusion.StepEndingAt(last) < 0)) last++;
            if (last >= _maze.StageCount) return;

            int step = _fusion.StepEndingAt(last);
            bool talk = _fusion.TalkSceneOf(step).Length > 0;
            // 대화가 없는 마지막 세트를 이미 합치는 중이면 더 건너뛸 곳이 없다.
            if (_setStep >= 0 && !talk) return;
            _fusion.Stop();
            if (_setStep < 0) for (int stage = first; stage <= last; stage++) _voice.Skip(stage);
            if (talk) _fusion.Skip(step);
            else _fusion.Play(step);

            // 세트의 마지막 스테이지를 막 푼 것처럼 옛 미로를 흩뜨리고, 새 미로는 대화가 끝날 때까지 멈춰 둔다.
            _stageChange.Stop();
            // 마지막 스테이지를 푼 뒤에는 미로가 이미 흩어져 비었으므로 다시 그린 뒤 흩뜨린다.
            if (_maze.Stage != last || _state == State.Cleared) _maze.LoadStage(last);
            BeginStageChange();
            if (_seal != null) _seal.Empty();
            _voiceStage = -1;
            _setStep = step;
            _stageChange.HoldBeforeAppear = true;
        }

        /// <summary>
        /// 층을 고르고, 고른 층이 바뀌었을 때만 층 고르는 소리를 낸다. 층 범위를 넘으면 끝 층에 머문다. 0이 가장 바깥(위층)이고 큰 번호일수록 안쪽(아래층)이다.
        /// ring을 사용하며, _selectedRing과 미로의 고른 층을 바꾼다.
        /// </summary>
        private void SelectRing(int ring)
        {
            int before = _selectedRing;
            _selectedRing = Mathf.Clamp(ring, 0, _maze.Layout.RingCount - 1);
            _maze.SelectedRing = _selectedRing;
            // 끝 층에서 더 넘어가 고른 층이 그대로면 소리를 내지 않는다.
            if (_selectedRing != before)
            {
                GameSound.Play(SoundCue.RingSelect);
                if (_metricKey != null) PlayMetrics.PuzzleMove(_metricKey);
            }
        }

        /// <summary>
        /// 고른 층을 한 칸 돌리고 층 돌리는 소리를 낸다. 양수가 시계 방향이다.
        /// delta와 _selectedRing을 사용하며, 미로의 층 회전을 바꾼다.
        /// </summary>
        private void TurnSelected(int delta)
        {
            _maze.Turn(_selectedRing, delta);
            GameSound.Play(SoundCue.RingLayerTurn);
            if (_metricKey != null) PlayMetrics.PuzzleMove(_metricKey);
        }

        /// <summary>
        /// 붙어 있는 노드에서 지금 회전으로 날아간다. 벽에 막히는 비행이면 마지막 칸에서 벽까지 반 칸 더 가게 한다. 떠난 노드가 한 번 떠나면 사라지는 노드면 사라지게 한다. 발사 소리를 내고, 노드가 사라지면 사라짐 소리 신호도 보낸다(그 신호에 연결된 소리가 있을 때만 난다).
        /// _node, 미로 회전, 사라진 노드를 사용하며, _flight, _path, _progress, _flyDirection, _wallReach, _state, 미로의 사라진 노드를 바꾼다.
        /// </summary>
        private void Launch()
        {
            _flight = RingMazeRules.Fly(_maze.Layout, _maze.Turns, _node, _maze.GoneNodes);
            if (_metricKey != null) PlayMetrics.PuzzleSpace(_metricKey);
            // 한 번 떠나면 사라지는 노드는 다른 노드나 동공으로 날아가는 순간 사라진다.
            GameSound.Play(SoundCue.SoulLaunch);
            if (RingMazeRules.GoneAfter(_maze.Layout, _node, _flight, _maze.GoneNodes) != _maze.GoneNodes)
            {
                _maze.ConsumeNode(_node);
                GameSound.Play(SoundCue.NodeVanish);
            }
            _path = _flight.Path;
            _flyDirection = _maze.Layout.Node(_node).Direction;
            _wallReach = EndsAtWall(_flight) ? 0.5f : 0f;
            _progress = 0f;
            _reachedStep = 0;
            _state = State.Flying;
        }

        /// <summary>
        /// 비행이 벽에 막혀 끝나는지 확인한다. 돌고 돌아 자기 노드 칸으로 돌아온 경우는 벽이 아니라 노드에서 멈춘 것으로 본다.
        /// flight의 끝난 방식과 경로를 사용하며, 벽에 막혔으면 true를 반환한다.
        /// </summary>
        private bool EndsAtWall(RingFlight flight)
        {
            if (flight.End != RingFlightEnd.Blocked) return false;
            RingFlightStep first = flight.Path[0];
            RingFlightStep last = flight.Path[flight.Path.Count - 1];
            bool backToSelf = flight.Path.Count > 1 && last.Ring == first.Ring && _maze.Layout.Wrap(last.Sector) == _maze.Layout.Wrap(first.Sector);
            return !backToSelf;
        }

        /// <summary>
        /// 날아가는 중이면 경로를 따라 나아가고, 끝에 닿으면 결과에 따라 상태를 바꾼다.
        /// 동공에 닿은 뒤에는 _nextStageDelay 동안 맥박치고, _pullSeconds 동안 빨려 든 뒤 스테이지가 바뀌는 장면을 진행한다. 장면이 끝나면 노드에 붙은 상태가 된다.
        /// 노드에 붙으면 붙는 소리를, 벽에 막혀 돌아오면 막히는 소리를, 동공에 닿은 첫 프레임에는 금이 가는 소리를 내고 동공을 경련하듯 떨게 한다.
        /// 동공에 닿은 뒤에는 _nextStageDelay 동안 맥박치고, _pullSeconds 동안 빨려 든 뒤 스테이지가 바뀌는 장면을 진행한다. 장면이 끝나면 노드에 붙은 상태가 된다. 마지막 스테이지 뒤 장면이 모두 끝나면 씬 흐름에 다음 씬으로 넘기라고 알린다.
        /// dt와 _flight를 사용하며, _progress, _path, _node, _state, _arrivedTime과 미로 스테이지, 스테이지 바뀜 장면을 바꾼다.
        /// </summary>
        private void Advance(float dt)
        {
            if (_state == State.Flying)
            {
                _progress += dt * _cellsPerSecond;
                if (_progress < _path.Count - 1 + _wallReach) return;

                ClearTrailIfWarpAhead();
                switch (_flight.End)
                {
                    case RingFlightEnd.Node:
                        _node = _flight.Node;
                        _state = State.OnNode;
                        GameSound.Play(SoundCue.SoulLand);
                        break;
                    case RingFlightEnd.Pupil:
                        EndMetric(true);
                        _state = State.Arrived;
                        _arrivedTime = 0f;
                        break;
                    default:
                        // 벽에 부딪힌 때만 막힘 소리를 내고, 돌고 돌아 자기 노드에 닿은 때는 노드에 닿는 소리를 낸다.
                        GameSound.Play(_wallReach > 0f ? SoundCue.SoulBlocked : SoundCue.SoulLand);
                        // 막히면 벽에서부터 지나온 길을 거꾸로 되짚어 원래 노드로 돌아온다.
                        _path = ReversePath(_flight.Path);
                        _progress = -_wallReach;
                        _reachedStep = 0;
                        _state = State.Returning;
                        break;
                }
            }
            else if (_state == State.Arrived)
            {
                // 도착 연출을 잠시 보여 준 뒤 동공으로 빨려 든다.
                // 비행으로 닿든 바로 도착 상태가 되든, 도착 연출의 첫 프레임에 금 소리를 내고 동공을 경련하듯 떨게 한다.
                // 시간이 멈춰 dt가 0인 프레임에는 도착 연출을 진행하지 않아, 금 소리가 되풀이되지도 빠지지도 않는다.
                if (dt <= 0f) return;
                if (_arrivedTime <= 0f)
                {
                    // 도착 순간을 알려 연출 편집기에서 붙인 금 소리와 연출이 나오게 한다.
                    GameFx.NoteMoment(FxMoments.RING_ARRIVE);
                    if (_seal != null) _seal.Twitch();
                }
                _arrivedTime += dt;
                SetCrack(_arrivedTime);
                if (_arrivedTime < _nextStageDelay) return;
                _arrivedTime = 0f;
                _state = State.Pulling;
            }
            else if (_state == State.Pulling)
            {
                _arrivedTime += dt;
                SetCrack(_nextStageDelay + _arrivedTime);
                // 도착 순간에 게임 이어가기를 두면 그 시각까지 동공이 깨지지 않고 기다린다.
                if (_arrivedTime < _pullSeconds || GameFx.Holding(FxMoments.RING_ARRIVE)) return;
                // 영혼이 빨려 든 동공이 깨지는 순간 미로도 함께 흩어진다.
                if (_seal != null) _seal.Break();
                BeginStageChange();
            }
            else if (_state == State.Cleared)
            {
                _stageChange.Tick(dt);
                AdvanceVoice(!_stageChange.IsPlaying && !SealBreaking);
                AdvanceSet();
                // 마지막 스테이지 뒤 목소리와 조합, 대화가 모두 끝나면 다음 씬으로 넘어간다.
                bool done = _voiceStage < 0 && _setStep < 0 && !_stageChange.IsPlaying && !SealBreaking;
                if (done && _sceneFlow != null) _sceneFlow.Finish();
            }
            else if (_state == State.Changing)
            {
                // 새 미로는 동공이 다시 봉인되어 코어가 다 맺힌 뒤에 그 둘레부터 생긴다.
                _stageChange.HoldForCore = _seal != null && !_seal.IsSealed;
                // 앞 씬에서 넘어와 화면이 밝아지고 렌즈 초점이 맞는 동안에는 장면을 시작 자리에서 기다리게 한다.
                _stageChange.HoldAtStart = _sceneFlow != null && _sceneFlow.IsArriving;
                _stageChange.Tick(dt);
                // 목소리는 동공이 다 깨져 구슬이 드러난 뒤에 시작한다.
                AdvanceVoice(_stageChange.WaitingToAppear && !SealBreaking);
                AdvanceSet();
                // 새 미로가 맺히기 시작하면 빈 동공에도 다음 기억이 다시 봉인된다.
                if (_voiceStage < 0 && _setStep < 0 && _seal != null && _seal.NeedsReform && (_stageChange.WaitingToAppear || !_stageChange.IsPlaying)) _seal.Reform();
                // 영혼은 동공이 다 닫힌 뒤에야 나타난다.
                if (_seal != null && _seal.IsClosed) _soulAppearT += dt;
                if (_stageChange.IsPlaying || SoulAppear < 1f) return;
                _state = State.OnNode;
            }
            else if (_state == State.Returning)
            {
                _progress += dt * _returnCellsPerSecond;
                if (_progress < _path.Count - 1) return;

                ClearTrailIfWarpAhead();
                _state = State.OnNode;
            }
        }

        /// <summary>
        /// 씬을 시작할 때 첫 미로가 나타나는 장면을 시작한다. 옛 미로가 없는 것만 빼고 스테이지가 바뀔 때와 같이, 파동 뒤에 미로가 맺히고 빈 동공이 다시 봉인된 뒤 영혼이 나타난다.
        /// 앞 씬에서 넘어와 화면이 밝아지거나 렌즈 초점이 맞는 중이면 미로를 숨긴 채 기다리고, 다 밝아지고 초점이 맞은 뒤에 파동과 소리가 시작한다.
        /// 씬 전환의 밝아지는 중인지를 사용하며, 스테이지 바뀜 장면, 봉인된 동공, _voiceStage, _soulAppearT, _state, _lastOrbPosition을 바꾼다.
        /// </summary>
        private void BeginIntro()
        {
            _voiceStage = -1;
            _voiceStarted = false;
            _soulAppearT = 0f;
            _stageChange.HoldAtStart = _sceneFlow != null && _sceneFlow.IsArriving;
            _stageChange.HoldBeforeAppear = false;
            _stageChange.BeginAppear();
            if (_seal != null) _seal.Empty();
            _state = State.Changing;
            _lastOrbPosition = _maze.NodePosition(_node);
            _stageChange.Tick(0f);
        }

        /// <summary>
        /// 스테이지가 바뀌는 장면을 시작한다. 옛 미로 그림을 장면에 넘긴 뒤 다음 스테이지를 불러와 처음 상태로 두고, 새 미로를 숨긴 채 장면을 진행한다.
        /// 마지막 스테이지면 다음 스테이지를 불러오지 않고 옛 미로만 흩뜨린 뒤 끝난 상태로 둔다.
        /// 미로의 스테이지 번호를 사용하며, 스테이지 바뀜 장면, 미로 스테이지, _node, _state, _lastOrbPosition을 바꾼다.
        /// </summary>
        private void BeginStageChange()
        {
            bool last = _maze.Stage + 1 >= _maze.StageCount;
            // 목소리가 있으면 옛 미로가 흩어진 뒤 새 미로를 멈춰 두고 목소리를 먼저 보인다.
            _voiceStage = _voice != null ? _maze.Stage : -1;
            _voiceStarted = false;
            _setStep = -1;
            _talking = false;
            _soulAppearT = 0f;
            _stageChange.HoldBeforeAppear = _voiceStage >= 0;
            _stageChange.Begin(!last);
            if (last)
            {
                _state = State.Cleared;
                _stageChange.Tick(0f);
                return;
            }
            _maze.LoadStage(_maze.Stage + 1);
            Restart();
            _state = State.Changing;
            // 동공에서 시작 노드로 옮긴 거리를 움직임으로 보지 않아 불꽃이 끌리지 않게 한다.
            _lastOrbPosition = _maze.NodePosition(_node);
            _stageChange.Tick(0f);
        }

        /// <summary>
        /// 방금 푼 스테이지의 목소리 장면을 진행한다. 옛 미로가 다 흩어져 ready가 되고 HoldAfterClear가 풀리면 목소리를 시작하고, 목소리가 끝나고 HoldAfterClear도 풀려 있으면 새 미로의 멈춤을 푼다.
        /// 그 스테이지로 기억 조각 세트가 다 모였으면 멈춤을 풀지 않고 세트를 합치는 장면을 시작한다.
        /// ready, _voiceStage, _voiceStarted, _voice의 재생 중인지, 조합 차례를 사용하며, _voiceStage, _voiceStarted, _setStep, 조합, 스테이지 바뀜 장면의 멈춤을 바꾼다.
        /// </summary>
        private void AdvanceVoice(bool ready)
        {
            if (_voiceStage < 0) return;
            if (!_voiceStarted)
            {
                if (!ready || HoldAfterClear) return;
                _voice.Play(_voiceStage);
                _voiceStarted = true;
            }
            if (_voice.IsPlaying || HoldAfterClear) return;
            int stage = _voiceStage;
            _voiceStage = -1;
            // 이 스테이지로 기억 조각 세트가 다 모였으면 새 미로를 멈춰 둔 채 그 세트를 합친다.
            _setStep = _fusion != null ? _fusion.StepEndingAt(stage) : -1;
            if (_setStep >= 0)
            {
                _fusion.Play(_setStep);
                return;
            }
            _stageChange.HoldBeforeAppear = false;
        }

        /// <summary>
        /// 세트를 합치는 장면과 그 뒤 내담자와의 대화를 진행한다. 결론 문장을 넘기면 대화를 시작하고, 대화가 끝나면 새 미로의 멈춤을 푼다.
        /// 대화가 없는 마지막 세트는 결론을 동공에 남겨 두고, 그 밖에는 결론이 옅어지며 사라진다.
        /// _setStep, _talking, 조합과 대화의 진행 중인지, _state를 사용하며, _setStep, _talking, 조합과 대화, 스테이지 바뀜 장면의 멈춤을 바꾼다.
        /// </summary>
        private void AdvanceSet()
        {
            if (_setStep < 0) return;
            if (!_talking)
            {
                if (_fusion.IsPlaying) return;
                // 장면 바로 가기로 고른 장면이 있으면 그 장면부터 대화를 시작한다.
                string scene = string.IsNullOrEmpty(_talkStart) ? _fusion.TalkSceneOf(_setStep) : _talkStart;
                _talkStart = null;
                bool talk = _talk != null && scene.Length > 0;
                if (talk || _state != State.Cleared) _fusion.Release();
                if (talk)
                {
                    int step = _setStep;
                    _talk.Play(scene, _fusion.InputsOf(step), talkScene => _fusion.SceneThoughtsOf(step, talkScene), step);
                    _talking = _talk.IsPlaying;
                    if (_talking) return;
                }
            }
            else if (_talk.IsPlaying) return;
            _talking = false;
            _setStep = -1;
            _stageChange.HoldBeforeAppear = false;
        }

        /// <summary>
        /// 영혼이 동공에 닿은 뒤 지난 시간만큼 봉인된 동공에 금이 가게 한다. 맥박치고 빨려 드는 시간이 다 지나면 금이 끝까지 간다.
        /// elapsed(동공에 닿은 뒤 지난 시간), _nextStageDelay, _pullSeconds를 사용하며, _seal의 금을 바꾼다.
        /// </summary>
        private void SetCrack(float elapsed)
        {
            if (_seal == null) return;
            _seal.Crack = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _nextStageDelay + _pullSeconds));
        }

        /// <summary>
        /// 아직 다 보이지 않은 목소리 장면을 건너뛰고 그 스테이지의 파편은 얻은 것으로 친다. 새 미로의 멈춤도 푼다.
        /// _voiceStage를 사용하며, _voice의 장면과 파편 칸, _voiceStage, 스테이지 바뀜 장면의 멈춤을 바꾼다.
        /// </summary>
        private void SkipVoice()
        {
            if (_voiceStage < 0) return;
            _voice.Skip(_voiceStage);
            _voiceStage = -1;
            _stageChange.HoldBeforeAppear = false;
        }

        /// <summary>
        /// 경로가 끝나는 프레임에 아직 지나지 않은 칸 중 워프로 건너뛴 칸이 있으면 궤적을 지우고 워프 소리를 낸다.
        /// _path와 _reachedStep을 사용하며, 건너뛴 칸이 있으면 궤적을 비운다.
        /// </summary>
        private void ClearTrailIfWarpAhead()
        {
            for (int k = _reachedStep + 1; k < _path.Count; k++)
            {
                if (!_path[k].Warped) continue;
                ClearTrails();
                // 이 프레임에 상태가 바뀌어 공 그리기에서 건너뜀을 못 보므로 여기서 워프 소리를 낸다.
                GameSound.Play(SoundCue.SoulWarp);
                return;
            }
        }

        /// <summary>
        /// 경로를 거꾸로 뒤집는다. 워프로 건너뛴 표시는 건너뛴 구간의 뒤쪽 칸에 오도록 옮긴다.
        /// path를 사용하며, 뒤집은 새 목록을 반환한다.
        /// </summary>
        private static List<RingFlightStep> ReversePath(List<RingFlightStep> path)
        {
            List<RingFlightStep> reversed = new List<RingFlightStep>(path.Count);
            for (int k = path.Count - 1; k >= 0; k--)
            {
                bool warped = k + 1 < path.Count && path[k + 1].Warped;
                reversed.Add(new RingFlightStep(path[k].Ring, path[k].Sector, warped));
            }
            return reversed;
        }

        /// <summary>
        /// 플레이어 영혼(속 빛, 빛무리, 불꽃 가닥)과 날아갈 때 남는 궤적을 만든다. 비행 미리보기 선은 필요할 때 PreviewLine에서 만든다.
        /// 그리기, 영혼, 궤적 설정을 사용하며, _orb, _orbCasing, _glow, _flames, _trail, _trailCore를 이 오브젝트 아래에 만든다.
        /// </summary>
        private void CreateOrb()
        {
            GameObject go = new GameObject("플레이어 빛");
            go.transform.SetParent(transform, false);
            _orb = Shapes.Ensure(go, _lineMaterial, 8);
            Shapes.SetBlob(_orb, _orbSize * _coreRatio);
            Shapes.SetColor(_orb, _orbColor);
            _orb.sortingOrder = _sortingOrder + 2;

            GameObject casingObject = new GameObject("영혼 테두리");
            casingObject.transform.SetParent(go.transform, false);
            _orbCasing = Shapes.Ensure(casingObject, _lineMaterial, 8);
            Shapes.SetBlob(_orbCasing, _orbSize * _coreRatio * _orbCasingRatio);
            Shapes.SetColor(_orbCasing, _orbCasingColor);
            _orbCasing.sortingOrder = _sortingOrder;

            GameObject glowObject = new GameObject("빛무리");
            glowObject.transform.SetParent(go.transform, false);
            _glow = Shapes.Ensure(glowObject, _lineMaterial, 8);
            Shapes.SetBlob(_glow, _orbSize * _glowRatio);
            Shapes.SetColor(_glow, _glowColor);
            _glow.sortingOrder = _sortingOrder + 1;

            _flames = new LineRenderer[_flameCount];
            for (int k = 0; k < _flames.Length; k++)
            {
                GameObject flameObject = new GameObject($"불꽃 {k}");
                flameObject.transform.SetParent(transform, false);
                LineRenderer flame = Shapes.Ensure(flameObject, _lineMaterial, 4);
                flame.useWorldSpace = true;
                flame.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                flame.positionCount = FLAME_POINTS;
                flame.sortingOrder = _sortingOrder + 1;
                _flames[k] = flame;
            }
            _noiseSeed = Random.Range(0f, 100f);

            // 번지는 빛무리 위에 가늘고 밝은 속심을 겹쳐 빛줄기처럼 보이게 한다.
            _trail = CreateTrail("궤적 빛무리", go.transform, _trailWidth, _trailColor, _trailSeconds, _sortingOrder - 2);
            _trailCore = CreateTrail("궤적 속심", go.transform, _trailWidth * _trailCoreRatio, _trailCoreColor, _trailSeconds * _trailCoreLife, _sortingOrder - 1);
        }

        /// <summary>
        /// 머리에서 꼬리로 가늘어지고 옅어지는 궤적 하나를 parent 아래에 만든다.
        /// 오브젝트 이름 objectName, 부모 parent, 머리 쪽 두께 width, 머리 쪽 색 color, 사라지는 시간 seconds, Sorting Order order와 _trailMaterial을 사용하며, 만든 TrailRenderer를 반환한다.
        /// </summary>
        private TrailRenderer CreateTrail(string objectName, Transform parent, float width, Color color, float seconds, int order)
        {
            GameObject trailObject = new GameObject(objectName);
            trailObject.transform.SetParent(parent, false);
            TrailRenderer trail = trailObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = _trailMaterial;
            trail.textureMode = LineTextureMode.Stretch;
            trail.time = seconds;
            trail.widthMultiplier = width;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.minVertexDistance = 0.02f;
            trail.numCapVertices = 4;
            trail.alignment = LineAlignment.View;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.sortingOrder = order;
            trail.emitting = false;

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            return trail;
        }

        /// <summary>
        /// 남아 있는 궤적을 모두 지운다.
        /// _trail과 _trailCore의 점을 비운다.
        /// </summary>
        private void ClearTrails()
        {
            _trail.Clear();
            _trailCore.Clear();
        }

        /// <summary>
        /// 상태에 맞는 자리에 플레이어 빛을 둔다. 노드에 붙어 있으면 노드를 따라 함께 돈다. 노드에 붙어 있는 동안에는 밑의 노드가 보이게 옅어지며 그 노드의 서 있음 표시가 켜지고, 빨려 드는 동안에는 동공 가운데에서 작아지고, 스테이지가 바뀌는 동안에는 시작 노드에서 새 미로와 함께 짙어진다.
        /// _state, _node, _path, _progress, _arrivedTime, 스테이지 바뀜 장면의 나타난 정도, 쉴 때 진하기 배율을 사용하며, _restT, 노드의 서 있음 표시, _orb의 위치, 영혼의 일렁임, 궤적을 남길지를 바꾸고, 워프로 건너뛴 프레임에는 궤적을 지우고 워프 소리를 낸다. 비행 미리보기도 다시 그린다.
        /// </summary>
        private void PlaceOrb()
        {
            Vector3 position;
            bool resting = _state == State.OnNode || _state == State.Changing;
            _restT = Mathf.MoveTowards(_restT, resting ? 1f : 0f, Time.deltaTime / _restSeconds);
            float rest = Mathf.SmoothStep(0f, 1f, _restT);
            float size = _orbSize * _maze.SizeScale;
            float alpha = 1f;
            bool warpedNow = false;
            switch (_state)
            {
                case State.Flying:
                case State.Returning:
                    // 막힌 비행에서 마지막 칸 가운데를 지나 벽까지 간 정도. 돌아올 때는 벽에서 출발한다.
                    float beyond = _state == State.Flying ? _progress - (_path.Count - 1) : -_progress;
                    int reached;
                    if (_wallReach > 0f && beyond > 0f)
                    {
                        reached = _state == State.Flying ? _path.Count - 1 : 0;
                        position = _maze.WallPoint(_path[reached], _flyDirection, Mathf.Clamp01(beyond / _wallReach));
                    }
                    else
                    {
                        int i = Mathf.Min(Mathf.FloorToInt(_progress), _path.Count - 1);
                        int j = Mathf.Min(i + 1, _path.Count - 1);
                        float t = Mathf.Clamp01(_progress - i);
                        reached = i;
                        if (_path[j].Warped)
                        {
                            // 워프홀 사이는 미끄러지지 않고 반쯤 지났을 때 짝 구멍으로 건너뛴다.
                            bool jumped = t >= 0.5f;
                            if (jumped) reached = j;
                            position = _maze.FlightPoint(_path[reached], _path[reached], 0f);
                        }
                        else position = _maze.FlightPoint(_path[i], _path[j], t);
                    }

                    // 한 프레임에 여러 칸을 지나도 그 사이의 건너뜀을 놓치지 않는다.
                    for (int k = _reachedStep + 1; k <= reached; k++)
                    {
                        if (_path[k].Warped) warpedNow = true;
                    }
                    _reachedStep = Mathf.Max(_reachedStep, reached);
                    break;
                case State.Arrived:
                    position = _maze.transform.position;
                    size *= 1f + _arrivedPulse * Mathf.Sin(Time.time * 4f);
                    break;
                case State.Pulling:
                    position = _maze.transform.position;
                    size *= (1f + _arrivedPulse * Mathf.Sin(Time.time * 4f)) * (1f - Mathf.SmoothStep(0f, 1f, _arrivedTime / _pullSeconds));
                    break;
                case State.Changing:
                    position = _maze.NodePosition(_node);
                    alpha = _stageChange.Appear * SoulAppear;
                    break;
                case State.Cleared:
                    // 영혼은 동공으로 빨려 들어간 뒤 다시 나오지 않는다.
                    position = _maze.transform.position;
                    size = 0f;
                    alpha = 0f;
                    break;
                default:
                    position = _maze.NodePosition(_node);
                    break;
            }
            _orb.transform.position = position;
            PlaceSoul(position, size, alpha * Mathf.Lerp(1f, _restAlpha, rest), warpedNow);
            PlaceRestMark(alpha * rest);
            // 노드를 따라 층과 함께 돌 때는 궤적을 남기지 않고, 날아갈 때만 남긴다.
            _trail.emitting = (_state == State.Flying || _state == State.Returning) && !warpedNow;
            _trailCore.emitting = _trail.emitting;
            // 건너뛴 프레임에는 공을 옮긴 뒤 궤적을 지워, 두 구멍 사이에 선이 이어지지 않게 한다.
            if (warpedNow) ClearTrails();
            // 공이 짝 구멍으로 건너뛰는 프레임에 워프 소리를 낸다.
            if (warpedNow) GameSound.Play(SoundCue.SoulWarp);
            PlacePreview();
        }

        /// <summary>
        /// 노드에 붙어 있을 때 그 노드의 서 있음 표시(노드 모양의 빛)가 가운데에서 가장자리로 서서히 차오르며 옅어지기를 되풀이하게 한다. 영혼이 옅어지는 만큼 표시가 짙어진다.
        /// 진하기 alpha(0~1), _node, _restWaveSeconds, _restWaveStart를 사용하며, 미로 노드들의 서 있음 표시를 바꾼다.
        /// </summary>
        private void PlaceRestMark(float alpha)
        {
            // 가운데에서 빠르게 퍼지다 가장자리에서 느려지고, 차오를수록 옅어져 다음 물결로 자연스럽게 이어진다.
            float t = Mathf.Repeat(Time.time / _restWaveSeconds, 1f);
            float grow = 1f - (1f - t) * (1f - t);
            float fade = (1f - t) * Mathf.Clamp01(t / 0.15f);
            _maze.SetRest(alpha > 0.001f ? _node : -1, alpha * fade, Mathf.Lerp(_restWaveStart, 1f, grow), alpha);
        }

        /// <summary>
        /// 영혼이 일렁이게 한다. 속 빛과 빛무리는 크기와 밝기가 흔들리고, 불꽃 가닥은 흔들리며 피어오르다 움직이면 뒤로 끌린다.
        /// 영혼 위치 position, 크기 size, 진하기 alpha(0~1), 이번 프레임에 워프로 건너뛰었는지 jumped를 사용하며, _orb, _orbCasing, _glow, _flames의 굵기와 색, _flameAngle, _lastOrbPosition을 바꾼다.
        /// </summary>
        private void PlaceSoul(Vector3 position, float size, float alpha, bool jumped)
        {
            float time = Time.time * _flickerSpeed;
            float flicker = 1f + _flicker * (Mathf.PerlinNoise(time, _noiseSeed) * 2f - 1f);
            float glowFlicker = 1f + _flicker * (Mathf.PerlinNoise(time * 0.7f, _noiseSeed + 3f) * 2f - 1f);
            _orb.widthMultiplier = size * _coreRatio * flicker;
            _glow.widthMultiplier = size * _glowRatio * glowFlicker;
            Color core = _orbColor;
            core.a *= alpha;
            Shapes.SetColor(_orb, core);
            _orbCasing.widthMultiplier = size * _coreRatio * _orbCasingRatio;
            Color casing = _orbCasingColor;
            casing.a *= alpha;
            Shapes.SetColor(_orbCasing, casing);
            Color glow = _glowColor;
            glow.a *= flicker * alpha;
            Shapes.SetColor(_glow, glow);
            if (alpha != _flameAlpha) PaintFlames(alpha);

            // 가만히 있으면 정한 방향으로 피어오르고, 움직이면 움직이는 반대쪽으로 끌린다. 워프로 건너뛴 거리는 움직임으로 보지 않는다.
            Transform maze = _maze.transform;
            float targetAngle = Mathf.Atan2(_flameRestDirection.y, _flameRestDirection.x) * Mathf.Rad2Deg;
            float dt = Time.deltaTime;
            if (dt > 0f && !jumped)
            {
                Vector3 velocity = maze.InverseTransformDirection(position - _lastOrbPosition) / dt;
                float drag = Mathf.Clamp01(velocity.magnitude / _flameDragSpeed);
                if (drag > 0f) targetAngle = Mathf.LerpAngle(targetAngle, Mathf.Atan2(-velocity.y, -velocity.x) * Mathf.Rad2Deg, drag);
            }
            _flameAngle = Mathf.LerpAngle(_flameAngle, targetAngle, 1f - Mathf.Exp(-_flameFollow * dt));
            _lastOrbPosition = position;

            float scale = size / _orbSize;
            for (int k = 0; k < _flames.Length; k++)
            {
                // 가운데 가닥이 가장 길고 바깥 가닥일수록 짧다.
                float side = _flames.Length > 1 ? k / (float)(_flames.Length - 1) * 2f - 1f : 0f;
                float phase = _noiseSeed + k * 1.7f;
                float angle = _flameAngle + side * _flameSpread * 0.5f;
                float length = _flameLength * scale * (1f - 0.35f * Mathf.Abs(side)) * (0.75f + 0.5f * Mathf.PerlinNoise(time * 1.3f, phase));
                Vector3 forward = maze.TransformDirection(Shapes.Polar(1f, angle));
                Vector3 across = maze.TransformDirection(Shapes.Polar(1f, angle + 90f));
                for (int p = 0; p < FLAME_POINTS; p++)
                {
                    float u = p / (float)(FLAME_POINTS - 1);
                    float sway = Mathf.Sin(u * 3f - time * 2.5f + phase) * _flameSway * scale * u;
                    _flamePoints[p] = position + forward * (length * u) + across * sway;
                }
                _flames[k].SetPositions(_flamePoints);
                _flames[k].widthMultiplier = _flameWidth * scale * flicker;
            }
        }

        /// <summary>
        /// 불꽃 가닥 색을 진하기에 맞춰 칠한다. 밑동은 불꽃 색이고 끝으로 갈수록 투명해진다.
        /// alpha(0~1)와 _flameColor를 사용하며, _flameGradient, _flames의 색, _flameAlpha를 바꾼다.
        /// </summary>
        private void PaintFlames(float alpha)
        {
            _flameGradient.SetKeys(
                new[] { new GradientColorKey(_flameColor, 0f), new GradientColorKey(_flameColor, 1f) },
                new[] { new GradientAlphaKey(_flameColor.a * alpha, 0f), new GradientAlphaKey(0f, 1f) });
            foreach (LineRenderer flame in _flames) flame.colorGradient = _flameGradient;
            _flameAlpha = alpha;
        }

        /// <summary>
        /// 노드에 붙어 있을 때만 지금 회전으로 날아가면 지날 길을 흐르는 점선으로 그린다. 벽에 막히면 벽까지 막힘 색으로 그리고 벽에 닿는 자리에 빛이 맺히며, 노드나 동공에 닿으면 미리보기 색으로 칠한다.
        /// 워프홀에서는 선을 끊고 짝 구멍에서 다시 잇는다. _showStandGlow가 켜져 있으면 서 있는 자리에 작은 빛이 맺힌다. 층이 도는 동안에는 숨기고, 다 돌면 서서히 나타낸다.
        /// _state, _node, 미로 회전과 돌고 있는지를 사용하며, _previewAlpha와 점선, 벽 빛, 서 있는 자리 빛의 점, 색, 보이는지를 바꾼다.
        /// </summary>
        private void PlacePreview()
        {
            _previewDashUsed = 0;
            bool hitShown = false;
            // 미리보기는 다 돈 뒤의 회전으로 계산되므로, 층이 도는 동안 그리면 공보다 먼저 칸 단위로 튄다.
            bool settled = _state == State.OnNode && !_maze.IsTurning;
            _previewAlpha = settled ? Mathf.MoveTowards(_previewAlpha, 1f, Time.deltaTime / _previewFadeSeconds) : 0f;
            if (_previewAlpha > 0f)
            {
                RingFlight flight = RingMazeRules.Fly(_maze.Layout, _maze.Turns, _node, _maze.GoneNodes);
                List<RingFlightStep> path = flight.Path;
                bool wall = EndsAtWall(flight);
                Color color = wall ? _previewBlockedColor : _previewColor;
                color.a *= _previewAlpha;
                _previewPoints.Clear();
                Vector3 start = _maze.FlightPoint(path[0], path[0], 0f);
                _previewPoints.Add(start);
                for (int k = 1; k < path.Count; k++)
                {
                    if (path[k].Warped)
                    {
                        DrawPreview(color);
                        _previewPoints.Add(_maze.FlightPoint(path[k], path[k], 0f));
                        continue;
                    }
                    for (int p = 1; p <= PREVIEW_SUBSTEPS; p++) _previewPoints.Add(_maze.FlightPoint(path[k - 1], path[k], p / (float)PREVIEW_SUBSTEPS));
                }
                if (wall)
                {
                    RingFlyDirection direction = _maze.Layout.Node(_node).Direction;
                    for (int p = 1; p <= PREVIEW_SUBSTEPS; p++) _previewPoints.Add(_maze.WallPoint(path[path.Count - 1], direction, p / (float)PREVIEW_SUBSTEPS));
                }
                if (wall && _previewPoints.Count > 0)
                {
                    Color hit = _wallHitColor;
                    hit.a *= _previewAlpha;
                    PlaceGlow(ref _wallHitCasing, ref _wallHit, "벽 빛", _previewPoints[_previewPoints.Count - 1], hit, _previewHitSize * _maze.SizeScale);
                    hitShown = true;
                }
                DrawPreview(color);
                if (_showStandGlow)
                {
                    Color stand = _standGlowColor;
                    stand.a *= _previewAlpha;
                    PlaceGlow(ref _standGlowCasing, ref _standGlow, "서 있는 자리 빛", start, stand, _standGlowSize * _maze.SizeScale);
                }
                else HideGlow(_standGlowCasing, _standGlow);
            }
            else HideGlow(_standGlowCasing, _standGlow);
            for (int k = _previewDashUsed; k < _previewDashes.Count; k++) _previewDashes[k].enabled = false;
            if (!hitShown) HideGlow(_wallHitCasing, _wallHit);
        }

        /// <summary>
        /// 모아 둔 미리보기 점들을 따라 점선을 그리고 점 목록을 비운다. 점선은 시간이 지나며 날아갈 쪽으로 흐른다.
        /// color, _previewPoints, 점선 길이와 틈, 흐르는 빠르기, _previewWidth를 사용하며, _previewDashes와 _previewDashUsed를 바꾼다.
        /// </summary>
        private void DrawPreview(Color color)
        {
            int count = _previewPoints.Count;
            if (count >= 2)
            {
                float scale = _maze.SizeScale;
                float width = _previewWidth * scale;
                float dash = _previewDashLength * scale;
                float period = dash + _previewGapLength * scale;
                // 둥근 선 끝이 양쪽으로 두께의 절반씩 나오므로 그만큼 짧게 그려야 점 길이가 맞는다.
                float drawn = Mathf.Max(dash - width, dash * 0.2f);
                float[] along = new float[count];
                for (int i = 1; i < count; i++) along[i] = along[i - 1] + Vector3.Distance(_previewPoints[i - 1], _previewPoints[i]);
                float total = along[count - 1];
                float offset = Mathf.Repeat(Time.time * _previewDashFlow * scale, period);
                for (float start = offset - period; start < total; start += period)
                {
                    float from = Mathf.Max(0f, start);
                    float to = Mathf.Min(total, start + drawn);
                    if (to - from < 0.001f) continue;
                    DrawDash(along, from, to, width, color);
                }
            }
            _previewPoints.Clear();
        }

        /// <summary>
        /// 미리보기 길을 따라 from에서 to 거리까지의 점 하나를 그린다. 그 사이의 꺾인 점도 넣어 원을 따라 휘게 한다.
        /// 점마다의 누적 거리 along, 구간 from과 to, 두께 width, color, _previewPoints를 사용하며, 다음 점선 선 하나를 쓰고 _previewDashUsed를 늘린다.
        /// </summary>
        private void DrawDash(float[] along, float from, float to, float width, Color color)
        {
            _dashPoints.Clear();
            _dashPoints.Add(PreviewPointAt(along, from));
            for (int i = 0; i < along.Length; i++)
                if (along[i] > from && along[i] < to) _dashPoints.Add(_previewPoints[i]);
            _dashPoints.Add(PreviewPointAt(along, to));

            LineRenderer line = PreviewDash(_previewDashUsed++);
            line.enabled = true;
            line.widthMultiplier = width;
            Shapes.SetPoints(line, _dashPoints.ToArray(), false);
            Shapes.SetColor(line, color);
        }

        /// <summary>
        /// 미리보기 길에서 처음부터 distance만큼 간 점을 구한다.
        /// 점마다의 누적 거리 along, distance, _previewPoints를 사용하며, 그 점을 반환한다.
        /// </summary>
        private Vector3 PreviewPointAt(float[] along, float distance)
        {
            for (int i = 1; i < along.Length; i++)
            {
                if (along[i] < distance) continue;
                float length = along[i] - along[i - 1];
                float t = length > 0f ? (distance - along[i - 1]) / length : 0f;
                return Vector3.Lerp(_previewPoints[i - 1], _previewPoints[i], t);
            }
            return _previewPoints[along.Length - 1];
        }

        /// <summary>
        /// 번호에 맞는 점선 선을 찾고, 없으면 이 오브젝트 아래에 월드 좌표로 그리는 선을 만든다.
        /// 선 번호 index와 _lineMaterial, _sortingOrder를 사용하며, 그 LineRenderer를 반환하고 _previewDashes를 채운다.
        /// </summary>
        private LineRenderer PreviewDash(int index)
        {
            while (_previewDashes.Count <= index)
            {
                GameObject go = new GameObject($"비행 미리보기 점 {_previewDashes.Count}");
                go.transform.SetParent(transform, false);
                LineRenderer line = Shapes.Ensure(go, _lineMaterial, 4);
                line.useWorldSpace = true;
                // 궤적과 같은 층에 두어 영혼 아래에 그린다. 노드에 붙어 있을 때는 궤적이 없다.
                line.sortingOrder = _sortingOrder - 1;
                _previewDashes.Add(line);
            }
            return _previewDashes[index];
        }

        /// <summary>
        /// 자리에 어두운 테두리와 빛 구슬을 둔다. 처음 부를 때 두 구슬을 만든다. 테두리 진하기는 미리보기가 보이는 정도를 따른다.
        /// 테두리 casing과 빛 glow 참조, 이름 glowName, 자리 position, 빛 색 color, 크기 size, 테두리 설정을 사용하며, 두 구슬의 위치, 크기, 색, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceGlow(ref LineRenderer casing, ref LineRenderer glow, string glowName, Vector3 position, Color color, float size)
        {
            if (glow == null)
            {
                casing = NewLaserBlob($"{glowName} 테두리", _sortingOrder);
                glow = NewLaserBlob(glowName, _sortingOrder + 1);
            }
            Color dark = _previewCasingColor;
            dark.a *= _previewAlpha;
            casing.enabled = true;
            glow.enabled = true;
            casing.transform.position = position;
            glow.transform.position = position;
            casing.widthMultiplier = size * _previewCasingScale;
            glow.widthMultiplier = size;
            Shapes.SetColor(casing, dark);
            Shapes.SetColor(glow, color);
        }

        /// <summary>
        /// 빛 구슬과 그 테두리를 숨긴다. 아직 만들지 않았으면 아무것도 하지 않는다.
        /// casing과 glow를 사용하며, 두 구슬의 보이는지를 바꾼다.
        /// </summary>
        private static void HideGlow(LineRenderer casing, LineRenderer glow)
        {
            if (glow == null) return;
            casing.enabled = false;
            glow.enabled = false;
        }

        /// <summary>
        /// 벽 빛이나 서 있는 자리 빛에 쓰는 둥근 점 하나를 이 오브젝트 아래에 만든다. 자리는 쓸 때 오브젝트 위치로 옮긴다.
        /// 이름 blobName, Sorting Order order, _lineMaterial을 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer NewLaserBlob(string blobName, int order)
        {
            GameObject go = new GameObject(blobName);
            go.transform.SetParent(transform, false);
            LineRenderer blob = Shapes.Ensure(go, _lineMaterial, 8);
            Shapes.SetBlob(blob, 0.1f);
            blob.sortingOrder = order;
            return blob;
        }
    }
}

using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로가 부서진 빈 눈에서 마음의 목소리와 조각을 보여 준다. 동공에서 속마음 글이 한 줄씩 나와 눈 둘레를 떠다니고,
    /// 동공이 깨지며 드러난 구슬(PupilSeal에서 넘겨받음)이 조각 크기로 줄어 일렁이는 동안 공통 대화 칸(FragmentDialogue를 거쳐)에 Flags.csv에 적힌 그 조각의 설명이 이름 칸 없이 나온다.
    /// 기억 그림이 있는 조각은 그림이 먼저 눈 안에 펼쳐지고(MemoryPicture), 그 둘레에 목소리가 나온 뒤 설명이 나온다.
    /// 대화창을 넘기면 목소리가 옅어지고 조각이 파편 칸으로 날아가 칸이 채워진다. 빛 가루가 이어져 있으면 칸 대신 조각이 가루로 흩날려 막대로 모인다.
    /// 내담자에게 들켰을 때는 떠다니던 목소리가 붉게 변해 떨다가 글자마다 흩어지며 깨진다(ShatterChorus).
    /// 플레이어가 Play로 시작하고 IsPlaying으로 끝났는지 본다. 글과 칸, 대화창은 씬에 둔 UI를 참조만 한다.
    /// </summary>
    public class PupilVoice : MonoBehaviour
    {
        private enum Phase { Idle, Emerging, Reading, Leaving }

        [Header("연결")]
        [Tooltip("동공 자리와 크기를 알려 주는 링 미로")]
        [SerializeField] private RingMaze _maze;
        [Tooltip("링 미로가 없는 씬에서 동공 자리로 쓰는 눈의 가운데. 비워 두면 링 미로를 쓴다")]
        [SerializeField] private Transform _eyeCenter;
        [Tooltip("링 미로가 없는 씬에서 미로 바깥 반지름 대신 쓰는 값. 눈의 가운데를 정했을 때만 쓴다")]
        [SerializeField, Min(0.1f)] private float _eyeRadius = 3.25f;
        [Tooltip("눈을 비추는 카메라")]
        [SerializeField] private Camera _worldCamera;
        [Tooltip("눈을 떠다니는 글 칸들. 조합 화면에서는 합칠 조각들의 목소리 줄을 모두 보이므로 그 합보다 많아야 한다")]
        [SerializeField] private TMP_Text[] _lines;
        [Tooltip("동공이 깨지며 드러난 기억 구슬을 넘겨주는 봉인된 동공")]
        [SerializeField] private PupilSeal _seal;
        [Tooltip("동공에서 일렁이다 흰 빛을 내며 압축되는 기억 구슬 그림")]
        [SerializeField] private MemoryOrbGraphic _fragment;
        [Tooltip("압축된 빛이 파편 칸으로 날아가며 남기는 꼬리")]
        [SerializeField] private LightTrailGraphic _trail;
        [Tooltip("조각이 흩날리는 빛 가루. 비워 두면 조각이 파편 칸으로 날아간다")]
        [SerializeField] private LightDustGraphic _dust;
        [Tooltip("빛 가루가 모이는 막대. 가루는 막대가 찬 끝으로 간다. 빛 가루를 쓸 때만 필요하다")]
        [SerializeField] private RectTransform _dustTarget;
        [Tooltip("공용 파편 칸 줄에 놓이는 조각 그림들. 얻는 순서대로 하나씩 꺼내 줄 끝에 붙이고, 자리는 줄의 Layout Group이 정한다. 조각처럼 쪼개진 모양으로 그린다")]
        [SerializeField] private KeyGraphic[] _slots;
        [Tooltip("조각이 결론 하나의 몇 분의 몇인지 알려 주는 조합. 그 몫만큼 쪼개진 조각으로 그린다. 비워 두면 온전한 조각으로 그린다")]
        [SerializeField] private FragmentFusion _fusion;

        [Tooltip("조각의 설명을 보이는 아래 대화창")]
        [SerializeField] private FragmentDialogue _dialogue;
        [Tooltip("조각의 설명을 대화창 대신 적는 칸. 비워 두면 대화창을 쓴다")]
        [SerializeField] private FragmentNote _note;
        [Tooltip("기억 그림이 있는 조각에서 목소리와 설명보다 먼저 펼치는 그림. 비워 두면 그림 없이 진행한다")]
        [SerializeField] private MemoryPicture _picture;

        [Header("문구")]
        [Tooltip("스테이지 순서대로의 마음의 목소리와 조각 플래그")]
        [SerializeField] private PupilVoiceStage[] _stages;

        [Header("목소리")]
        [Tooltip("다음 줄이 동공에서 나오기까지의 간격(초)")]
        [SerializeField, Min(0.05f)] private float _lineInterval = 1f;
        [Tooltip("한 줄이 동공에서 나와 떠다닐 자리에 닿기까지의 시간(초)")]
        [SerializeField, Min(0.05f)] private float _emergeSeconds = 1.4f;
        [Tooltip("글이 떠다니는 원의 반지름 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _orbitRadius = 0.6f;
        [Tooltip("글이 눈 둘레를 도는 빠르기(초당 도). 음수면 반대로 돈다")]
        [SerializeField] private float _orbitSpeed = 6f;
        [Tooltip("글이 떠다니며 출렁이는 폭 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _bob = 0.04f;
        [Tooltip("글 크기 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0.01f)] private float _lineSize = 0.1f;
        [Tooltip("떠다니는 글의 진하기가 일렁이는 폭 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _lineShimmer = 0.25f;
        [Tooltip("글 아래 끝이 다 올라온 대화창(이름 칸 포함) 위쪽 끝에서 떨어지는 거리 (미로 바깥 반지름에 대한 비율). 대화창이 없을 때도 글은 처음부터 그 위에만 놓인다")]
        [SerializeField, Min(0f)] private float _dialogueGap = 0.03f;
        [Tooltip("기억 그림 둘레에 나오는 글이 그림 가장자리에서 떨어지는 거리 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _pictureGap = 0.03f;
        [Tooltip("기억 그림 둘레에 글이 서는 방향(도). 0이 오른쪽, 90이 위쪽이다. 순서가 줄 순서이고, 아래쪽은 조사 글 창과 겹치므로 비워 둔다")]
        [SerializeField] private float[] _pictureAngles = { 90f, 20f, 160f };

        [Header("조각")]
        [Tooltip("마지막 줄이 나오기 시작한 뒤 대화창이 올라오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _readDelay = 1.2f;
        [Tooltip("드러난 구슬이 동공 크기에서 조각 크기로 줄어드는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _shrinkSeconds = 0.8f;
        [Tooltip("동공에 맺힌 조각 크기 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0.01f)] private float _fragmentSize = 0.16f;
        [Tooltip("조각이 일렁이며 커졌다 작아지는 폭 (크기에 대한 비율)")]
        [SerializeField, Range(0f, 0.5f)] private float _wobbleScale = 0.12f;
        [Tooltip("조각이 일렁이며 기우는 각도(도)")]
        [SerializeField, Range(0f, 45f)] private float _wobbleAngle = 10f;
        [Tooltip("조각이 일렁이는 빠르기")]
        [SerializeField, Min(0f)] private float _wobbleSpeed = 2.5f;

        [Header("넘긴 뒤")]
        [Tooltip("대화창을 넘긴 뒤 떠다니던 글이 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _voiceFadeSeconds = 0.6f;
        [Tooltip("구슬이 흰 빛을 내며 압축되는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _compressSeconds = 0.7f;
        [Tooltip("다 압축된 구슬 크기 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0.001f)] private float _compressSize = 0.04f;
        [Tooltip("압축되는 동안 빛이 부풀었다 줄어드는 폭 (크기에 대한 비율)")]
        [SerializeField, Min(0f)] private float _compressSwell = 0.35f;
        [Tooltip("구슬이 내는 빛의 색")]
        [SerializeField] private Color _glowColor = Color.white;
        [Tooltip("빛이 날아가며 깜빡이듯 커졌다 작아지는 폭 (크기에 대한 비율)")]
        [SerializeField, Min(0f)] private float _lightFlicker = 0.25f;
        [Tooltip("꼬리가 남는 시간(초). 이보다 오래된 자리는 사라진다")]
        [SerializeField, Min(0.01f)] private float _trailSeconds = 0.35f;
        [Tooltip("파편 칸에 조각이 나타나며 흰 빛이 조각 색으로 가라앉는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _appearSeconds = 0.45f;
        [Tooltip("빛이 파편 칸까지 날아가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _flySeconds = 0.7f;
        [Tooltip("날아가는 길이 위로 휘는 높이 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField] private float _flyArc = 0.3f;

        [Header("합쳐질 때 목소리")]
        [Tooltip("조합 화면에서 다음 줄이 동공에서 나오기까지의 간격(초)")]
        [SerializeField, Min(0.01f)] private float _chorusInterval = 0.3f;
        [Tooltip("조합 화면에서 글이 떠다니는 원의 반지름 (미로 바깥 반지름에 대한 비율). 줄마다 안쪽과 바깥쪽을 번갈아 선다")]
        [SerializeField, Min(0f)] private float _chorusRadius = 0.6f;
        [Tooltip("번갈아 서는 안쪽과 바깥쪽 원이 기본 반지름에서 벌어진 정도 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _chorusSpread = 0.17f;
        [Tooltip("조합 화면의 글 크기 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0.01f)] private float _chorusSize = 0.075f;
        [Tooltip("조각이 가운데로 빨려 들 때 글이 함께 옅어지는 정도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _chorusPullFade = 0.6f;
        [Tooltip("조각이 합쳐진 뒤 글이 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _chorusFadeSeconds = 0.35f;

        [Header("들켰을 때")]
        [Tooltip("들켰을 때 목소리 글이 변하는 색")]
        [SerializeField] private Color _shatterColor = new Color(1f, 0.18f, 0.15f, 1f);
        [Tooltip("글이 붉게 변하며 떠는 시간(초). 이 뒤에 글자마다 흩어진다")]
        [SerializeField, Min(0.01f)] private float _shatterShakeSeconds = 0.6f;
        [Tooltip("글이 떠는 폭 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _shatterShake = 0.025f;
        [Tooltip("글자가 흩어지며 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _shatterBreakSeconds = 0.7f;
        [Tooltip("글자가 흩어지는 거리 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _shatterDistance = 0.35f;
        [Tooltip("글자가 흩어지며 도는 최대 각도(도)")]
        [SerializeField, Range(0f, 360f)] private float _shatterSpin = 120f;

        [Header("속마음이 바뀔 때")]
        [Tooltip("한 줄의 앞 글자가 모두 부서져 사라지기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _morphBreakSeconds = 0.6f;
        [Tooltip("한 줄의 새 글자가 모두 모여 또렷해지기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _morphFormSeconds = 0.8f;
        [Tooltip("줄마다 바뀌기 시작하는 시간차(초)")]
        [SerializeField, Min(0f)] private float _morphStagger = 0.15f;
        [Tooltip("한 줄 안에서 글자끼리 움직이기 시작하는 때가 퍼진 정도 (0이면 한꺼번에, 클수록 왼쪽부터 한 글자씩)")]
        [SerializeField, Range(0f, 0.95f)] private float _morphLetterSpread = 0.65f;
        [Tooltip("글자가 흩날리는 거리 (미로 바깥 반지름에 대한 비율). 들켰을 때보다 작게 둔다")]
        [SerializeField, Min(0f)] private float _morphDistance = 0.06f;
        [Tooltip("글자가 흩날리는 방향이 위쪽에서 벌어지는 최대 각도(도)")]
        [SerializeField, Range(0f, 180f)] private float _morphScatterAngle = 70f;
        [Tooltip("글자가 흩날리며 도는 최대 각도(도)")]
        [SerializeField, Range(0f, 360f)] private float _morphSpin = 30f;
        [Tooltip("흩날린 글자가 줄어드는 크기 (원래 크기에 대한 비율)")]
        [SerializeField, Range(0f, 1f)] private float _morphShrink = 0.4f;

        [Header("파편 칸")]
        [Tooltip("얻은 칸의 색")]
        [SerializeField] private Color _filledColor = new Color(0.4f, 0.65f, 1f, 1f);
        [Tooltip("조각이 닿은 칸이 잠깐 커지는 배율")]
        [SerializeField, Min(1f)] private float _fillPopScale = 1.5f;
        [Tooltip("커진 칸이 제 크기로 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fillPopSeconds = 0.35f;

        private RectTransform _root;
        private Canvas _canvas;
        private Phase _phase = Phase.Idle;
        // 장면 경과 시간과 넘긴 뒤 경과 시간
        private float _t;
        private float _leaveT;
        private int _stage;
        // 얻은 순서대로 모은 조각 플래그
        private readonly List<string> _collected = new List<string>();
        // 글 칸마다 지금 맡은 줄 번호(-1이면 쉬는 칸)와 처음 색
        private int[] _labelLine;
        private Color[] _labelColors;
        private Color _fragmentColor;
        // 동공에서 넘겨받은 구슬의 처음 캔버스 지름
        private float _startSize;
        // 넘길 때 조각이 있던 캔버스 자리와 크기
        private Vector2 _leaveFrom;
        private float _leaveSize;
        // 빛이 지나온 자리와 그 시각(넘긴 뒤 경과 시간), 칸에 닿았는지
        private readonly List<Vector2> _trailPoints = new List<Vector2>();
        private readonly List<float> _trailTimes = new List<float>();
        private readonly List<float> _trailFades = new List<float>();
        private bool _arrived;
        // 이번 장면의 목소리 시작 순간을 알렸는지
        private bool _voiceNoted;
        // 이번 장면에서 조각의 설명을 띄웠는지
        private bool _textOpened;
        // 칸이 커지는 장면 경과 시간(음수면 재생 중 아님)
        private float _popT = -1f;
        private int _popSlot;
        // 조각 플래그마다 맡은 칸 번호, 날아가는 빛이 향하는 칸 번호
        private readonly Dictionary<string, int> _slotOf = new Dictionary<string, int>();
        private int _leaveSlot = -1;
        // 조합 화면에서 떠다니는 목소리 줄, 나온 뒤 지난 시간, 가운데로 빨려 든 정도, 사라지기 시작한 뒤 지난 시간(음수면 사라지는 중 아님)
        private readonly List<string> _chorusLines = new List<string>();
        private float _chorusT;
        private float _chorusEndT = -1f;
        // 들켜 깨지기 시작한 뒤 지난 시간(음수면 깨지는 중 아님)
        private float _shatterT = -1f;
        // 속마음이 바뀌기 전의 문구들과 바뀌기 시작한 뒤 지난 시간(음수면 바뀌는 중 아님)
        private readonly List<string> _morphFrom = new List<string>();
        private float _morphT = -1f;

        /// <summary>목소리와 조각 장면이 아직 나오는 중인지</summary>
        public bool IsPlaying => _phase != Phase.Idle;

        /// <summary>조각의 기억 그림이 눈 안에 떠 있는지</summary>
        public bool IsPictureOpen => _picture != null && _picture.IsOpen;

        /// <summary>얻은 순서대로 모은 조각 플래그들. 조합에 쓴 조각도 남는다</summary>
        public IReadOnlyList<string> Collected => _collected;

        /// <summary>지금 조각에서 나온 빛 가루가 막대에 닿은 정도 (0~1). 다 닿아 모은 조각에 들어가면 0으로 돌아간다</summary>
        public float Delivering => _phase == Phase.Leaving && _dust != null && !_arrived ? _dust.Arrived : 0f;

        /// <summary>동공에서 깨진 구슬을 넘겨받지 않고, 조각이 그 자리에서 작게 맺혀 커지게 할지. 감각 모으기처럼 동공을 깨지 않는 퍼즐에서 켠다</summary>
        public bool GrowsFragment { get; set; }

        /// <summary>빛 가루를 막대로 모으지 않고 그 자리에서 흩어져 사라지게 할지. 진행도를 보이지 않는 연습에서 켠다</summary>
        public bool ScatterDust { get; set; }

        /// <summary>조합 화면의 목소리가 가운데로 빨려 든 정도 (0 제자리 ~ 1 가운데). 조합이 조각을 발사한 뒤 정한다</summary>
        public float ChorusPull { get; set; }

        /// <summary>목소리가 맴돌고 조각 빛이 떠나는 자리(월드 좌표). 비우면 동공 자리다. 감각 모으기처럼 기억이 동공 밖에서 맺히는 퍼즐이 정한다</summary>
        public Vector3? Anchor { get; set; }

        // 동공 자리와 크기의 기준. 눈의 가운데를 정하지 않았으면 링 미로다.
        private Transform EyeCenter => _eyeCenter != null ? _eyeCenter : _maze.transform;
        private float EyeRadius => _eyeCenter != null ? _eyeRadius : _maze.MazeOuterRadius;
        // 목소리 줄 수와 대화창이 올라오는 시각
        private int LineCount => _stages[_stage].Lines.Count;
        private float ReadAt => HasPicture ? _shrinkSeconds : Mathf.Max(0, LineCount - 1) * _lineInterval + _readDelay;
        // 이번 스테이지의 조각에 기억 그림이 있는지. 있으면 그림이 먼저 펼쳐지고 목소리가 그 뒤에 나온다.
        private bool HasPicture => _picture != null && _picture.Has(_stages[_stage].Flag);
        // 첫 목소리가 나오는 시각과, 기억 그림이 있을 때 조각의 설명이 나오는 시각
        private float VoiceAt => HasPicture ? ReadAt + _picture.OpenSeconds : 0f;
        private float PictureTextAt => VoiceAt + Mathf.Max(0, LineCount - 1) * _lineInterval + _readDelay;
        // 압축이 끝난 뒤 빛이 칸이나 막대에 닿기까지의 시간
        private float DeliverSeconds => _dust != null ? _dust.Duration : _flySeconds;
        // 조각의 설명이 떠 있는지
        private bool IsTextOpen => _note != null ? _note.IsOpen : _dialogue.IsOpen;

        void Awake()
        {
            _root = (RectTransform)transform;
            _canvas = GetComponent<Canvas>();
            _labelLine = new int[_lines.Length];
            _labelColors = new Color[_lines.Length];
            for (int i = 0; i < _lines.Length; i++)
            {
                _labelLine[i] = -1;
                _labelColors[i] = _lines[i].color;
                _lines[i].enabled = false;
            }
            _fragmentColor = _fragment.color;
            _fragment.enabled = false;
            _trail.enabled = false;
            if (_dust != null) _dust.enabled = false;
            // 몇 개를 모아야 하는지 미리 보이지 않게, 얻기 전의 칸은 숨긴다.
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].color = _filledColor;
                _slots[i].gameObject.SetActive(false);
            }
        }

        void LateUpdate()
        {
            if (IsPlaying) Advance(Time.deltaTime);
            else if (_chorusLines.Count > 0) AdvanceChorus(Time.deltaTime);
            PlacePop();
        }

        /// <summary>
        /// 스테이지마다 얻는 조각을 씬에 적힌 것 대신 넘겨받은 것으로 바꾼다. 첫 스테이지를 풀기 전에 부른다.
        /// flags(스테이지 순서의 조각 플래그. 모자란 스테이지에는 조각이 없다)를 사용하며, _stages를 바꾼다.
        /// </summary>
        public void UseFragments(IReadOnlyList<string> flags)
        {
            _stages = new PupilVoiceStage[flags.Count];
            for (int i = 0; i < flags.Count; i++) _stages[i] = new PupilVoiceStage(flags[i]);
        }

        /// <summary>
        /// 스테이지 하나의 목소리와 조각 장면을 처음부터 시작한다. 그 스테이지에 조각이 없으면 아무것도 하지 않는다.
        /// stage(푼 스테이지 번호)와 _stages를 사용하며, _stage, _phase, _t, 글 칸이 맡은 줄을 바꾼다.
        /// </summary>
        public void Play(int stage)
        {
            if (!HasFragment(stage)) return;
            Finish();
            _stage = stage;
            _t = 0f;
            // 동공이 깨지며 드러난 구슬을 같은 자리와 크기에서 이어 받는다. 동공을 깨지 않는 퍼즐에서는 작게 맺혀 커진다.
            _startSize = GrowsFragment ? 0f : _seal.TakeOrb();
            _phase = Phase.Emerging;
            _voiceNoted = false;
            _textOpened = false;
            Advance(0f);
        }

        /// <summary>
        /// 스테이지를 풀면 얻는 조각이 정해져 있는지 본다.
        /// stage와 _stages를 사용하며, 목록에 있고 플래그가 비어 있지 않으면 true를 반환한다.
        /// </summary>
        private bool HasFragment(int stage) => stage >= 0 && stage < _stages.Length && !string.IsNullOrEmpty(_stages[stage].Flag);

        /// <summary>
        /// 장면을 건너뛴다. 목소리, 조각, 대화창을 바로 숨기고, 그 스테이지의 파편 칸은 얻은 것으로 채운다. 칸 커짐은 보이지 않는다.
        /// stage(푼 스테이지 번호)를 사용하며, 장면 상태, 글과 조각, 대화창의 보이는지, 칸의 보이는지와 크기를 바꾼다.
        /// </summary>
        public void Skip(int stage)
        {
            Finish();
            if (_popT >= 0f)
            {
                _slots[_popSlot].rectTransform.localScale = Vector3.one;
                _slots[_popSlot].color = _filledColor;
            }
            _popT = -1f;
            Fill(stage, false);
        }

        /// <summary>
        /// 조합 화면에서 합칠 조각들의 마음의 목소리를 모두 동공에서 차례로 꺼내 눈 둘레에 떠다니게 한다. 스테이지 조각이 아닌 플래그는 건너뛴다.
        /// flags(합칠 조각 플래그들)와 _stages의 목소리 문구를 사용하며, _chorusLines, _chorusT, _chorusEndT, ChorusPull, 글 칸을 바꾼다.
        /// </summary>
        public void BeginChorus(IReadOnlyList<string> flags)
        {
            EndChorus(true);
            _shatterT = -1f;
            foreach (string flag in flags)
            {
                int stage = StageOf(flag);
                if (stage < 0) continue;
                foreach (string line in _stages[stage].Lines) _chorusLines.Add(Strings.Scene(line));
            }
            _chorusT = 0f;
            ChorusPull = 0f;
        }

        /// <summary>
        /// 대화 동안 정해 둔 문구들을 동공에서 차례로 꺼내 합친 조각들의 목소리처럼 눈 둘레에 떠다니게 한다.
        /// lines(씬 문구 key 또는 원문)를 사용하며, _chorusLines, _chorusT, _chorusEndT, ChorusPull, 글 칸을 바꾼다.
        /// </summary>
        public void BeginChorusLines(IReadOnlyList<string> lines)
        {
            EndChorus(true);
            _shatterT = -1f;
            foreach (string line in lines) _chorusLines.Add(Strings.Scene(line));
            _chorusT = 0f;
            ChorusPull = 0f;
        }

        /// <summary>
        /// 떠다니는 문구를 바꾼다. 떠 있는 줄마다 제자리에서 앞 글자가 부서지고, 그 자리에 새 글자가 모여 바뀐다. 떠 있는 목소리가 없거나 사라지는 중이면 새 문구가 동공에서 나온다. 깨지는 중이면 바꾸지 않는다.
        /// lines(씬 문구 key 또는 원문)와 지금 문구를 사용하며, _morphFrom, _morphT, _chorusLines, 또는 BeginChorusLines가 바꾸는 상태를 바꾼다.
        /// </summary>
        public void ChangeChorusLines(IReadOnlyList<string> lines)
        {
            if (_shatterT >= 0f) return;
            if (_chorusLines.Count == 0 || _chorusEndT >= 0f)
            {
                BeginChorusLines(lines);
                return;
            }
            _morphFrom.Clear();
            _morphFrom.AddRange(_chorusLines);
            _chorusLines.Clear();
            foreach (string line in lines) _chorusLines.Add(Strings.Scene(line));
            _morphT = 0f;
        }

        /// <summary>
        /// 조합 화면의 목소리를 끝낸다. immediate면 바로 숨기고, 아니면 옅어지며 사라진다.
        /// immediate를 사용하며, _chorusLines, _chorusEndT, ChorusPull, 글 칸의 보이는지를 바꾼다.
        /// </summary>
        public void EndChorus(bool immediate)
        {
            if (_chorusLines.Count == 0) return;
            if (!immediate)
            {
                if (_chorusEndT < 0f) _chorusEndT = 0f;
                return;
            }
            _morphFrom.Clear();
            _morphT = -1f;
            _chorusLines.Clear();
            _chorusEndT = -1f;
            _shatterT = -1f;
            ChorusPull = 0f;
            foreach (TMP_Text label in _lines) label.enabled = false;
        }

        /// <summary>
        /// 떠다니는 목소리를 들킨 모습으로 깨뜨린다. 글이 붉게 변해 떨다가 글자마다 흩어지며 사라지고, 다 사라지면 목소리를 끝낸다. 목소리가 없거나 이미 깨지는 중이면 아무것도 하지 않는다.
        /// 입력값은 없으며, _shatterT를 바꾼다.
        /// </summary>
        public void ShatterChorus()
        {
            if (_chorusLines.Count == 0 || _shatterT >= 0f) return;
            _shatterT = 0f;
            _chorusEndT = -1f;
            // 바뀌던 중이면 새 문구로 바로 두고 깨뜨린다.
            _morphFrom.Clear();
            _morphT = -1f;
        }

        /// <summary>
        /// 조합 화면의 목소리를 한 프레임 진행한다. 줄마다 동공에서 나와 안쪽과 바깥쪽 원을 번갈아 서서 천천히 돌고, ChorusPull만큼 가운데로 빨려 들며 옅어진다. 끝나는 중이면 옅어지다 숨기고, 문구가 바뀌는 중이면 줄마다 제자리에서 부서졌다 새 글자로 모인다.
        /// dt, 미로의 자리와 바깥 반지름, _chorusLines, ChorusPull, 바뀌기 전 문구, 목소리와 합쳐질 때와 바뀔 때 설정을 사용하며, _chorusT, _chorusEndT, _morphT, 글 칸의 글, 자리, 크기, 진하기, 글자 꼭짓점, 보이는지를 바꾼다.
        /// </summary>
        private void AdvanceChorus(float dt)
        {
            _chorusT += dt;
            if (_shatterT >= 0f)
            {
                _shatterT += dt;
                if (_shatterT >= _shatterShakeSeconds + _shatterBreakSeconds)
                {
                    EndChorus(true);
                    return;
                }
            }
            float endAlpha = 1f;
            if (_chorusEndT >= 0f)
            {
                _chorusEndT += dt;
                endAlpha = 1f - Mathf.Clamp01(_chorusEndT / _chorusFadeSeconds);
                if (endAlpha <= 0f)
                {
                    EndChorus(true);
                    return;
                }
            }
            int newCount = Mathf.Min(_chorusLines.Count, _lines.Length);
            int oldCount = _morphT >= 0f ? Mathf.Min(_morphFrom.Count, _lines.Length) : 0;
            if (_morphT >= 0f)
            {
                _morphT += dt;
                if (_morphT >= (Mathf.Max(newCount, oldCount) - 1) * _morphStagger + _morphBreakSeconds + _morphFormSeconds)
                {
                    _morphFrom.Clear();
                    _morphT = -1f;
                    oldCount = 0;
                }
            }
            Transform maze = EyeCenter;
            Vector2 pupil = ToCanvas(maze.position);
            float unit = Vector2.Distance(pupil, ToCanvas(maze.position + maze.TransformVector(Vector3.right * EyeRadius)));
            int count = Mathf.Max(newCount, oldCount);
            float pull = Mathf.Clamp01(ChorusPull);
            float floor = DialogueFloor(unit);
            for (int i = 0; i < _lines.Length; i++)
            {
                TMP_Text label = _lines[i];
                float age = _chorusT - i * _chorusInterval;
                string text = MorphLine(i, newCount, oldCount, out float progress, out bool forming);
                if (i >= count || age < 0f || text == null)
                {
                    label.enabled = false;
                    continue;
                }
                if (label.text != text) label.text = text;
                float emerge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / _emergeSeconds));
                // 이웃한 줄이 겹치지 않게 안쪽과 바깥쪽 원을 번갈아 선다.
                float ring = _chorusRadius + (i % 2 == 0 ? _chorusSpread : -_chorusSpread);
                float angle = 90f + i * 360f / count + _chorusT * _orbitSpeed + 360f * pull * pull;
                float wave = Mathf.Sin(_chorusT * 1.3f + i * 2.1f);
                float radius = (ring + _bob * wave) * unit * emerge * (1f - pull * pull);
                label.enabled = true;
                label.fontSize = _chorusSize * unit;
                float scale = Mathf.Lerp(0.6f, 1f, emerge) * Mathf.Lerp(1f, 0.5f, pull);
                Vector2 position = pupil + (Vector2)Shapes.Polar(radius, angle);
                position = AboveFloor(label, SquashAboveFloor(pupil, position, (_chorusRadius + _chorusSpread + _bob) * unit + label.fontSize, floor), scale, floor);
                label.rectTransform.anchoredPosition = position;
                label.rectTransform.localScale = Vector3.one * scale;
                Color color = _labelColors[i];
                color.a *= emerge * endAlpha * (1f - _chorusPullFade * pull) * (1f - _lineShimmer * 0.5f * (1f + Mathf.Sin(_chorusT * 2f + i * 1.7f)));
                if (_shatterT >= 0f) ShatterLine(label, i, color, unit);
                else
                {
                    // 색을 바꾸면 글 그림을 다시 만들므로, 색을 먼저 칠한 뒤 글자 꼭짓점을 옮긴다.
                    label.color = color;
                    if (forming ? progress < 1f : progress > 0f) MorphLetters(label, i, progress, forming, unit);
                }
            }
        }

        /// <summary>
        /// 속마음이 바뀌는 동안 줄 하나에 보일 글과 그 단계의 진행을 정한다. 줄마다 시간차를 두고, 앞 글자가 부서지는 단계 뒤에 새 글자가 모이는 단계가 온다. 앞이나 새 글이 없는 줄은 그 단계 동안 숨긴다.
        /// 줄 번호 index, 새 줄 수 newCount, 앞 줄 수 oldCount, _morphT, _morphFrom, _chorusLines, 바뀔 때 설정을 사용하며, 보일 글(숨기면 null)을 반환하고 progress(그 단계의 진행 0~1)와 forming(모이는 단계인지)을 내보낸다.
        /// </summary>
        private string MorphLine(int index, int newCount, int oldCount, out float progress, out bool forming)
        {
            progress = 0f;
            forming = false;
            string next = index < newCount ? _chorusLines[index] : null;
            if (_morphT < 0f) return next;
            float local = _morphT - index * _morphStagger;
            if (local < _morphBreakSeconds)
            {
                if (index >= oldCount) return null;
                progress = Mathf.Clamp01(local / _morphBreakSeconds);
                return _morphFrom[index];
            }
            forming = true;
            progress = Mathf.Clamp01((local - _morphBreakSeconds) / _morphFormSeconds);
            return next;
        }

        /// <summary>
        /// 속마음이 바뀌는 동안 글자마다 따로 움직인다. 왼쪽부터 조금씩 어긋나게, 부서질 때는 글자가 작아지며 위로 흩날려 옅어지고, 모일 때는 흩날린 자리에서 작게 나타나 부드럽게 제자리로 내려앉는다.
        /// label, 줄 번호 index, progress(단계 진행 0~1), forming(모이는 단계인지), unit과 바뀔 때 설정을 사용하며, 글 칸 글자의 꼭짓점과 진하기를 바꾼다.
        /// </summary>
        private void MorphLetters(TMP_Text label, int index, float progress, bool forming, float unit)
        {
            label.ForceMeshUpdate();
            TMP_TextInfo info = label.textInfo;
            int count = info.characterCount;
            float spread = Mathf.Clamp(_morphLetterSpread, 0f, 0.95f);
            // 캔버스 길이를 글 칸의 크기 배율로 나눠 글 칸 안의 길이로 바꾼다.
            float reach = _morphDistance * unit / Mathf.Max(0.01f, label.rectTransform.localScale.x);
            for (int c = 0; c < count; c++)
            {
                TMP_CharacterInfo ch = info.characterInfo[c];
                if (!ch.isVisible) continue;
                float seed = index * 31.7f + c * 7.3f + (forming ? 53.1f : 0f);
                // 왼쪽 글자부터 움직이되, 글자마다 시작이 조금씩 어긋난다.
                float order = count > 1 ? (float)c / (count - 1) : 0f;
                float start = Mathf.Clamp01(order * 0.8f + Mathf.PerlinNoise(seed, 1.3f) * 0.2f) * spread;
                float u = Mathf.Clamp01((progress - start) / (1f - spread));
                float away = forming ? 1f - u : u;
                float eased = away * away * (3f - 2f * away);
                if (eased <= 0f) continue;
                float angle = 90f + (Mathf.PerlinNoise(seed, 0.5f) - 0.5f) * 2f * _morphScatterAngle;
                Vector3 move = Shapes.Polar(reach * Mathf.Lerp(0.6f, 1.2f, Mathf.PerlinNoise(0.5f, seed)) * eased, angle);
                Quaternion turn = Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(seed, seed) - 0.5f) * 2f * _morphSpin * eased);
                float size = Mathf.Lerp(1f, _morphShrink, eased);
                TMP_MeshInfo mesh = info.meshInfo[ch.materialReferenceIndex];
                Vector3 center = (mesh.vertices[ch.vertexIndex] + mesh.vertices[ch.vertexIndex + 2]) * 0.5f;
                for (int v = 0; v < 4; v++)
                {
                    int k = ch.vertexIndex + v;
                    mesh.vertices[k] = center + turn * ((mesh.vertices[k] - center) * size) + move;
                    Color32 color = mesh.colors32[k];
                    color.a = (byte)(color.a * (1f - eased));
                    mesh.colors32[k] = color;
                }
            }
            label.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        /// <summary>
        /// 깨지는 중인 목소리 줄 하나를 붉게 칠하고 떨게 하며, 떠는 시간이 지나면 글자마다 흩어지게 한다.
        /// label, 줄 번호 index, 지금 색 color, 바깥 반지름의 캔버스 길이 unit, _shatterT와 들켰을 때 설정을 사용하며, 글 칸의 색, 자리, 글자 꼭짓점을 바꾼다.
        /// </summary>
        private void ShatterLine(TMP_Text label, int index, Color color, float unit)
        {
            float red = Mathf.Clamp01(_shatterT / (_shatterShakeSeconds * 0.4f));
            Color shattered = new Color(_shatterColor.r, _shatterColor.g, _shatterColor.b, Mathf.Max(color.a, _shatterColor.a * red));
            Color result = Color.Lerp(color, shattered, red);
            // 떠는 폭은 깨지기 직전까지 점점 커진다.
            float shake = _shatterShake * unit * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(_shatterT / _shatterShakeSeconds));
            label.rectTransform.anchoredPosition += new Vector2(Mathf.PerlinNoise(_shatterT * 25f, index * 3.1f) - 0.5f, Mathf.PerlinNoise(index * 5.7f, _shatterT * 25f) - 0.5f) * 2f * shake;
            float broken = Mathf.Clamp01((_shatterT - _shatterShakeSeconds) / _shatterBreakSeconds);
            result.a *= 1f - broken * broken;
            // 색을 바꾸면 글 그림을 다시 만들므로, 색을 먼저 칠한 뒤 글자 꼭짓점을 옮긴다.
            label.color = result;
            if (broken > 0f) ScatterLetters(label, index, broken, unit);
        }

        /// <summary>
        /// 글자마다 제 방향으로 날아가며 돌게 글자 꼭짓점을 옮긴다. 방향과 회전은 줄과 글자 번호로 정해 매 프레임 같다.
        /// label, 줄 번호 index, 흩어진 정도 broken(0~1), unit, _shatterDistance, _shatterSpin을 사용하며, 글 칸의 꼭짓점을 바꾼다.
        /// </summary>
        private void ScatterLetters(TMP_Text label, int index, float broken, float unit)
        {
            label.ForceMeshUpdate();
            TMP_TextInfo info = label.textInfo;
            float eased = 1f - (1f - broken) * (1f - broken);
            // 캔버스 길이를 글 칸의 크기 배율로 나눠 글 칸 안의 길이로 바꾼다.
            float distance = _shatterDistance * unit * eased / Mathf.Max(0.01f, label.rectTransform.localScale.x);
            for (int c = 0; c < info.characterCount; c++)
            {
                TMP_CharacterInfo ch = info.characterInfo[c];
                if (!ch.isVisible) continue;
                float seed = index * 31.7f + c * 7.3f;
                float angle = Mathf.PerlinNoise(seed, 0.5f) * 720f;
                Vector3 move = Shapes.Polar(distance * Mathf.Lerp(0.5f, 1.2f, Mathf.PerlinNoise(0.5f, seed)), angle) + Vector3.down * distance * 0.4f * eased;
                Quaternion spin = Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(seed, seed) - 0.5f) * 2f * _shatterSpin * eased);
                Vector3[] vertices = info.meshInfo[ch.materialReferenceIndex].vertices;
                Vector3 center = (vertices[ch.vertexIndex] + vertices[ch.vertexIndex + 2]) * 0.5f;
                for (int v = 0; v < 4; v++) vertices[ch.vertexIndex + v] = center + spin * (vertices[ch.vertexIndex + v] - center) + move;
            }
            label.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

        /// <summary>
        /// 플래그의 조각이 놓인 파편 칸을 찾는다. 조합이 조각을 꺼내 오는 자리로 쓴다.
        /// flag와 칸 맡김을 사용하며, 그 칸의 RectTransform 또는 (맡은 칸이 없으면) null을 반환한다.
        /// </summary>
        public RectTransform SlotOf(string flag)
        {
            return _slotOf.TryGetValue(flag, out int slot) ? _slots[slot].rectTransform : null;
        }

        /// <summary>
        /// 플래그의 조각이 놓인 파편 칸을 채우거나 비운다. 조합이 조각을 꺼내 가면 줄에서 빼 남은 조각이 당겨 서고, 조합을 멈추면 같은 자리로 돌려놓는다.
        /// flag와 filled, 칸 맡김을 사용하며, 그 칸이 줄에 있는지를 바꾼다.
        /// </summary>
        public void SetSlotFilled(string flag, bool filled)
        {
            if (!_slotOf.TryGetValue(flag, out int slot)) return;
            _slots[slot].gameObject.SetActive(filled);
        }

        /// <summary>
        /// 조각에 파편 칸 하나를 맡겨 공용 칸 줄 끝에 붙인다. 이미 맡은 칸이 있으면 그 칸을 쓴다. 칸은 줄에 들어가되 그림은 아직 숨긴다.
        /// flag, 칸 맡김, 쓰지 않은 칸들을 사용하며, 칸 맡김, 그 칸의 줄 순서, 모양, 줄에 있는지, 그림의 보이는지를 바꾸고 칸 번호(남은 칸이 없으면 -1)를 반환한다.
        /// </summary>
        private int AssignSlot(string flag)
        {
            if (_slotOf.TryGetValue(flag, out int slot)) return slot;
            slot = -1;
            for (int i = 0; i < _slots.Length && slot < 0; i++)
                if (!_slotOf.ContainsValue(i)) slot = i;
            if (slot < 0) return -1;
            _slotOf[flag] = slot;
            KeyGraphic graphic = _slots[slot];
            graphic.rectTransform.SetAsLastSibling();
            Shape(graphic, flag);
            graphic.enabled = false;
            graphic.gameObject.SetActive(true);
            // 빛이 이번 프레임에 날아갈 자리를 알도록 줄을 바로 다시 놓는다.
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)graphic.rectTransform.parent);
            return slot;
        }

        /// <summary>
        /// 플래그가 몇 번째 스테이지의 조각인지 찾는다.
        /// flag와 _stages를 사용하며, 스테이지 번호 또는 (없으면) -1을 반환한다.
        /// </summary>
        public int StageOf(string flag)
        {
            for (int i = 0; i < _stages.Length; i++)
            {
                if (_stages[i].Flag == flag) return i;
            }
            return -1;
        }

        /// <summary>
        /// 장면을 끝낸 상태로 둔다. 글 칸과 조각을 숨기고 대화창을 내린다.
        /// 입력값은 없으며, _phase, 글 칸이 맡은 줄과 보이는지, 조각의 보이는지, 대화창을 바꾼다.
        /// </summary>
        private void Finish()
        {
            if (_phase == Phase.Reading) CloseText();
            _phase = Phase.Idle;
            for (int i = 0; i < _lines.Length; i++)
            {
                _labelLine[i] = -1;
                _lines[i].enabled = false;
            }
            _fragment.enabled = false;
            _trail.enabled = false;
            if (_dust != null) _dust.enabled = false;
            _trailPoints.Clear();
            _trailTimes.Clear();
        }

        /// <summary>
        /// 조각의 설명을 띄운다. 적는 칸이 있으면 그 칸에, 없으면 대화창에 띄운다.
        /// flag를 사용하며, 칸이나 대화창의 글과 _textOpened를 바꾼다.
        /// </summary>
        private void OpenText(string flag)
        {
            _textOpened = true;
            if (_note != null) _note.Open(flag);
            else _dialogue.Open(flag);
        }

        /// <summary>
        /// 떠 있는 조각의 기억 그림과 설명을 바로 지운다.
        /// 입력값은 없으며, 기억 그림과 칸이나 대화창의 글을 바꾼다.
        /// </summary>
        private void CloseText()
        {
            if (IsPictureOpen) _picture.Hide();
            if (_note != null) _note.Close();
            else _dialogue.HideNow();
        }

        /// <summary>
        /// 조각 그림을 플래그의 무늬와, 조합에서의 몫만큼 쪼개진 모양으로 맞춘다.
        /// graphic, flag와 조합의 몫을 사용하며, 그 그림의 무늬, 쪼개짐, 몫을 바꾼다.
        /// </summary>
        private void Shape(KeyGraphic graphic, string flag)
        {
            float portion = _fusion != null ? _fusion.PortionOf(flag) : 1f;
            graphic.Seed = KeyGraphic.SeedOf(flag);
            graphic.Broken = portion < 1f;
            graphic.Portion = portion;
        }

        /// <summary>
        /// 장면을 한 프레임 진행한다. 목소리가 나와 떠다니고, 조각이 맺히면 대화창을 올리며, 기억 그림이 있는 조각은 그림을 먼저 펼친 뒤 목소리와 대화창을 차례로 꺼내고, 읽는 동안 넘기기 입력을 받고, 넘긴 뒤에는 빛으로 압축해 파편 칸으로 보내고 그 칸에 조각을 나타낸다.
        /// dt, Anchor(없으면 미로의 자리)와 미로의 바깥 반지름, 장면 설정을 사용하며, _t, _leaveT, _phase, _voiceNoted, 글과 조각, 기억 그림, 대화창, 칸을 바꾼다.
        /// </summary>
        private void Advance(float dt)
        {
            _t += dt;
            if (!_voiceNoted && _t >= VoiceAt)
            {
                // 목소리 시작 순간을 알려 연출 편집기에서 붙인 연출이 함께 나오게 한다.
                _voiceNoted = true;
                GameFx.NoteMoment(FxMoments.RING_VOICE_START);
            }
            Transform maze = EyeCenter;
            Vector2 pupil = ToCanvas(Anchor ?? maze.position);
            float unit = Vector2.Distance(pupil, ToCanvas(maze.position + maze.TransformVector(Vector3.right * EyeRadius)));

            if (_phase == Phase.Emerging && _t >= ReadAt)
            {
                if (HasPicture) _picture.Open(_stages[_stage].Flag);
                else OpenText(_stages[_stage].Flag);
                _phase = Phase.Reading;
            }
            else if (_phase == Phase.Reading && !_textOpened)
            {
                if (_t >= PictureTextAt) OpenText(_stages[_stage].Flag);
            }
            else if (_phase == Phase.Reading && !IsTextOpen)
            {
                // 설명을 넘기면 그림이 조각으로 줄어든 뒤에 조각이 떠난다.
                if (IsPictureOpen) _picture.Close();
                else BeginLeaving(pupil, unit);
            }

            float voiceAlpha = 1f;
            if (_phase == Phase.Leaving)
            {
                _leaveT += dt;
                voiceAlpha = 1f - Mathf.Clamp01(_leaveT / _voiceFadeSeconds);
            }
            PlaceLines(pupil, unit, voiceAlpha);
            if (IsPictureOpen) _picture.Place(pupil, _fragmentSize * unit, ToCanvas(maze.position));
            PlaceFragment(pupil, unit);

            // 빛이 칸에 닿으면 그 칸에 조각이 나타나고, 남은 꼬리가 다 사라지면 장면이 끝난다.
            if (_phase == Phase.Leaving && !_arrived && _leaveT >= _compressSeconds + DeliverSeconds)
            {
                _arrived = true;
                Fill(_stage, true);
            }
            if (_phase == Phase.Leaving && _leaveT >= Mathf.Max(_voiceFadeSeconds, _compressSeconds + DeliverSeconds + _trailSeconds)) Finish();
        }

        /// <summary>
        /// 대화창을 넘긴 뒤 구슬이 흰 빛을 내며 압축되기 시작하게 한다. 압축을 시작할 자리와 크기를 지금 일렁이는 구슬에서 잡는다.
        /// 동공의 캔버스 자리 pupil, 바깥 반지름의 캔버스 길이 unit을 사용하며, _phase, _leaveT, _leaveFrom, _leaveSize, _arrived, 꼬리 자리를 바꾼다.
        /// </summary>
        private void BeginLeaving(Vector2 pupil, float unit)
        {
            _leaveFrom = pupil;
            _leaveSize = _fragmentSize * unit;
            _leaveT = 0f;
            _arrived = false;
            _leaveSlot = AssignSlot(_stages[_stage].Flag);
            _trailPoints.Clear();
            _trailTimes.Clear();
            if (_dust != null) _dust.Begin(_leaveFrom, _leaveSize);
            _phase = Phase.Leaving;
        }

        /// <summary>
        /// 나온 목소리 줄마다 글 칸 하나를 맡겨, 동공에서 나와 눈 둘레의 제자리로 퍼진 뒤 천천히 돌며 떠다니게 한다. 줄끼리는 원을 같은 각도로 나눠 갖는다. 기억 그림이 있는 조각은 그림이 다 펼쳐진 뒤 그림 가장자리에서 나와 _pictureAngles의 방향에 떠 있고, 돌지 않는다.
        /// 동공의 캔버스 자리 pupil, 바깥 반지름의 캔버스 길이 unit, 넘긴 뒤 옅어지는 정도 voiceAlpha, _t와 목소리 설정을 사용하며, 글 칸의 글, 자리, 크기, 진하기, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceLines(Vector2 pupil, float unit, float voiceAlpha)
        {
            IReadOnlyList<string> texts = _stages[_stage].Lines;
            int count = Mathf.Min(texts.Count, _lines.Length);
            float floor = DialogueFloor(unit);
            bool pictured = HasPicture;
            float voiceAt = VoiceAt;
            for (int i = 0; i < _lines.Length; i++)
            {
                TMP_Text label = _lines[i];
                float age = _t - voiceAt - i * _lineInterval;
                if (i >= count || age < 0f || voiceAlpha <= 0f)
                {
                    label.enabled = false;
                    _labelLine[i] = -1;
                    continue;
                }
                if (_labelLine[i] != i)
                {
                    label.text = Strings.Scene(texts[i]);
                    _labelLine[i] = i;
                }
                float emerge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / _emergeSeconds));
                // 첫 줄은 동공 위쪽에서 시작하고, 다음 줄들은 원을 같은 각도로 나눠 그 뒤에 선다.
                float angle = pictured ? _pictureAngles[i % _pictureAngles.Length] : 90f + i * 360f / count + _t * _orbitSpeed;
                float wave = Mathf.Sin(_t * 1.3f + i * 2.1f);
                float radius = (_orbitRadius + _bob * wave) * unit * emerge;
                label.enabled = true;
                label.fontSize = _lineSize * unit;
                float scale = Mathf.Lerp(0.6f, 1f, emerge);
                Vector2 position = pupil + (Vector2)Shapes.Polar(radius, angle);
                position = AboveFloor(label, SquashAboveFloor(pupil, position, (_orbitRadius + _bob) * unit + label.fontSize, floor), scale, floor);
                if (pictured) position = OutsidePicture(label, angle, ((_pictureGap + _bob * (1f + wave)) * emerge - _lineSize * (1f - emerge)) * unit);
                label.rectTransform.anchoredPosition = position;
                label.rectTransform.localScale = Vector3.one * scale;
                Color color = _labelColors[i];
                color.a *= emerge * voiceAlpha * (1f - _lineShimmer * 0.5f * (1f + Mathf.Sin(_t * 2f + i * 1.7f)));
                label.color = color;
            }
        }

        /// <summary>
        /// 글의 네모가 다 펼친 기억 그림에 닿지 않는 가장 가까운 자리를 눈 가운데에서 angle 쪽으로 찾는다.
        /// 글 칸 label의 크기, 방향 angle(도), 그림 가장자리에서 떨어질 거리 gap, 그림의 반지름을 사용하며, 캔버스 자리를 반환한다.
        /// </summary>
        private Vector2 OutsidePicture(TMP_Text label, float angle, float gap)
        {
            Vector2 half = new Vector2(label.preferredWidth, label.preferredHeight) * 0.5f;
            Vector2 direction = Shapes.Polar(1f, angle);
            Vector2 ray = new Vector2(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
            float reach = _picture.Radius + gap;
            // 글이 그림의 위아래나 옆에 바로 서지 못하면 글의 모서리가 원에 닿는 거리를 쓴다.
            float distance;
            if (ray.x * (half.y + reach) <= half.x * ray.y) distance = (half.y + reach) / ray.y;
            else if (ray.y * (half.x + reach) <= half.y * ray.x) distance = (half.x + reach) / ray.x;
            else
            {
                float along = Vector2.Dot(ray, half);
                distance = along + Mathf.Sqrt(along * along - half.sqrMagnitude + reach * reach);
            }
            return ToCanvas(EyeCenter.position) + direction * distance;
        }

        /// <summary>
        /// 동공에서 넘겨받은 구슬을 조각 크기로 줄이며 그 자리에서 일렁이게 한다. 넘긴 뒤에는 흰 빛을 내며 작은 빛으로 압축되고, 그 빛이 꼬리를 남기며 파편 칸으로 날아간다. 기억 그림이 떠 있는 동안에는 숨긴다.
        /// 동공의 캔버스 자리 pupil, 바깥 반지름의 캔버스 길이 unit, _t, _phase, _startSize, 조각 설정, 이번 스테이지 칸을 사용하며, 구슬 그림의 자리, 크기, 기울기, 색, 보이는지와 꼬리를 바꾼다.
        /// </summary>
        private void PlaceFragment(Vector2 pupil, float unit)
        {
            if (_phase == Phase.Leaving && _leaveT >= _compressSeconds)
            {
                if (_dust != null) PlaceDust();
                else PlaceLight(unit);
                return;
            }
            if (IsPictureOpen)
            {
                _fragment.enabled = false;
                return;
            }
            float shrink = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / _shrinkSeconds));
            float time = _t * _wobbleSpeed;
            float size = Mathf.Lerp(_startSize, _fragmentSize * unit, shrink) * (1f + _wobbleScale * shrink * Mathf.Sin(time * 2.3f));
            float tilt = _wobbleAngle * Mathf.Sin(time * 1.7f);
            Vector2 position = pupil;
            Color color = _fragmentColor;
            if (_phase == Phase.Leaving)
            {
                // 흰 빛을 내며 부풀었다가 작은 빛으로 압축된다. 가루로 흩날릴 때는 압축되지 않고 제 크기로 돌아온다.
                float u = Mathf.Clamp01(_leaveT / _compressSeconds);
                float e = Mathf.SmoothStep(0f, 1f, u);
                position = _leaveFrom;
                size = Mathf.Lerp(_leaveSize, _dust != null ? _leaveSize : _compressSize * unit, e * e) * (1f + _compressSwell * Mathf.Sin(u * Mathf.PI));
                tilt *= 1f - e;
                color = Color.Lerp(_fragmentColor, _glowColor, Mathf.Clamp01(u * 2f));
            }
            _fragment.Seal = 0f;
            _fragment.Crack = 0f;
            _fragment.Shatter = 0f;
            _fragment.enabled = true;
            RectTransform rect = _fragment.rectTransform;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);
            rect.localRotation = Quaternion.Euler(0f, 0f, tilt);
            _fragment.color = color;
            _trail.enabled = false;
        }

        /// <summary>
        /// 흰 빛이 가루로 흩날려 막대가 찬 끝으로 모여들게 한다. ScatterDust가 켜져 있으면 모이지 않고 흩어져 사라진다. 가루가 떨어져 나간 만큼 빛은 작고 옅어진다.
        /// _leaveT, _leaveFrom, _leaveSize, _dustTarget, ScatterDust를 사용하며, 빛 가루와 구슬 그림의 자리, 크기, 색, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceDust()
        {
            float t = _leaveT - _compressSeconds;
            if (ScatterDust) _dust.Scatter(t);
            else
            {
                // 막대가 차는 동안에도 가루가 찬 끝을 따라가도록 자리를 매 프레임 다시 잰다.
                Rect bar = _dustTarget.rect;
                Vector3 tip = _dustTarget.TransformPoint(new Vector3(bar.xMax, bar.center.y, 0f));
                _dust.Place(t, (Vector2)_root.InverseTransformPoint(tip) - _root.rect.center);
            }

            float left = 1f - _dust.Released;
            _fragment.enabled = left > 0f;
            RectTransform rect = _fragment.rectTransform;
            rect.anchoredPosition = _leaveFrom;
            rect.sizeDelta = Vector2.one * (_leaveSize * Mathf.Sqrt(left));
            rect.localRotation = Quaternion.identity;
            Color color = _glowColor;
            color.a *= left;
            _fragment.color = color;
        }

        /// <summary>
        /// 압축된 빛을 위로 휘는 길을 따라 이번 스테이지의 파편 칸으로 날려 보내고, 지나온 자리에 꼬리를 남긴다. 칸에 닿으면 빛은 사라지고 꼬리만 옅어진다.
        /// 바깥 반지름의 캔버스 길이 unit, _leaveT, _leaveFrom, 날아가기와 꼬리 설정, 이번 스테이지 칸을 사용하며, 구슬 그림과 꼬리, _trailPoints, _trailTimes를 바꾼다.
        /// </summary>
        private void PlaceLight(float unit)
        {
            float flyT = _leaveT - _compressSeconds;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(flyT / _flySeconds));
            Vector2 target = _leaveFrom;
            if (_leaveSlot >= 0) target = (Vector2)_root.InverseTransformPoint(_slots[_leaveSlot].rectTransform.position) - _root.rect.center;
            Vector2 position = Vector2.Lerp(_leaveFrom, target, u) + Vector2.up * (Mathf.Sin(u * Mathf.PI) * _flyArc * unit);
            if (!_arrived)
            {
                _trailPoints.Add(position);
                _trailTimes.Add(_leaveT);
            }
            // 오래된 꼬리 자리는 버린다.
            while (_trailTimes.Count > 0 && _leaveT - _trailTimes[0] > _trailSeconds)
            {
                _trailTimes.RemoveAt(0);
                _trailPoints.RemoveAt(0);
            }

            _fragment.enabled = !_arrived;
            if (!_arrived)
            {
                float size = _compressSize * unit * (1f + _lightFlicker * Mathf.Sin(_leaveT * 40f));
                RectTransform rect = _fragment.rectTransform;
                rect.anchoredPosition = position;
                rect.sizeDelta = new Vector2(size, size);
                rect.localRotation = Quaternion.identity;
                _fragment.color = _glowColor;
            }

            _trailFades.Clear();
            foreach (float time in _trailTimes) _trailFades.Add(Mathf.Clamp01((_leaveT - time) / _trailSeconds));
            _trail.enabled = _trailPoints.Count > 1;
            _trail.color = _glowColor;
            _trail.SetPoints(_trailPoints, _trailFades, _compressSize * unit);
        }

        /// <summary>
        /// 스테이지의 조각을 공용 칸 줄에 놓아 보이고 모은 조각에 더한다. 빛 가루를 쓰면 칸에 놓지 않는다. pop이면 조각을 얻는 소리를 내고 칸이 잠깐 커졌다 돌아온다.
        /// stage와 pop, 칸 맡김을 사용하며, 칸 맡김과 칸의 보이는지, _collected, 칸 커짐 상태를 바꾼다.
        /// </summary>
        private void Fill(int stage, bool pop)
        {
            if (!HasFragment(stage)) return;
            string flag = _stages[stage].Flag;
            if (!_collected.Contains(flag)) _collected.Add(flag);
            if (_dust != null)
            {
                if (pop) GameSound.Play(SoundCue.FragmentPick);
                return;
            }
            int slot = AssignSlot(flag);
            if (slot < 0) return;
            _slots[slot].enabled = true;
            if (!pop) return;
            // 빛이 칸에 닿아 조각이 튀어나올 때만 조각 얻기 순간을 알려, 연출 편집기에서 붙인 소리와 연출이 나오게 한다.
            GameFx.NoteMoment(FxMoments.RING_FRAGMENT_GET);
            _popSlot = slot;
            _popT = 0f;
        }

        /// <summary>
        /// 빛이 닿은 칸에 조각이 흰 빛으로 나타나 잠깐 커졌다가 제 크기와 조각 색으로 돌아오게 한다.
        /// _popT, _popSlot, 칸 커짐 설정, _appearSeconds를 사용하며, _popT와 그 칸의 크기, 색을 바꾼다.
        /// </summary>
        private void PlacePop()
        {
            if (_popT < 0f) return;
            _popT += Time.deltaTime;
            float u = Mathf.Clamp01(_popT / _fillPopSeconds);
            KeyGraphic slot = _slots[_popSlot];
            slot.rectTransform.localScale = Vector3.one * Mathf.Lerp(_fillPopScale, 1f, 1f - (1f - u) * (1f - u));
            slot.color = Color.Lerp(_glowColor, _filledColor, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_popT / _appearSeconds)));
            if (_popT >= Mathf.Max(_fillPopSeconds, _appearSeconds)) _popT = -1f;
        }

        /// <summary>
        /// 아래 대화창이 다 올라왔을 때 글이 내려갈 수 있는 가장 낮은 자리를 이 캔버스의 가운데 기준 y로 찾는다. 대화창이 오르내려도 값이 같아 글이 움직이지 않는다.
        /// 바깥 반지름의 캔버스 길이 unit, 다 올라온 대화창의 화면 위쪽 끝, _dialogueGap을 사용하며, 바닥 y를 반환한다. 대화창을 쓰지 않으면 바닥이 없는 값을 반환한다.
        /// </summary>
        private float DialogueFloor(float unit)
        {
            if (_note != null) return float.MinValue;
            float top = _dialogue.RaisedScreenTop();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, new Vector2(0f, top), _canvas.worldCamera, out Vector2 local);
            return local.y - _root.rect.center.y + _dialogueGap * unit;
        }

        /// <summary>
        /// 글들이 도는 원이 대화창 위까지 내려가면, 원 전체를 대화창 위 공간에 맞게 세로로 눌러 자리를 옮긴다.
        /// 줄마다 따로 올리면 아래쪽 줄들이 같은 높이에 모여 겹치므로, 원의 맨 위는 두고 위아래 순서와 간격 비율은 지킨 채 줄인다.
        /// 동공의 캔버스 자리 pupil, 글 자리 position, 원 가운데에서 글 가장자리까지의 가장 먼 거리 reach, floor를 사용하며, 옮긴 자리를 반환한다.
        /// </summary>
        private static Vector2 SquashAboveFloor(Vector2 pupil, Vector2 position, float reach, float floor)
        {
            float top = pupil.y + reach;
            float lowest = pupil.y - reach;
            if (lowest >= floor || top <= floor) return position;
            float squash = (top - floor) / (top - lowest);
            position.y = top - (top - position.y) * squash;
            return position;
        }

        /// <summary>
        /// 글의 아래 끝이 floor보다 내려가지 않게 자리를 위로 올린다. 원을 눌러 옮긴 뒤에도 남는 글 높이만큼을 마저 막아 대화창에 글이 가리지 않게 한다.
        /// 글 칸 label의 글 높이와 기준점, 캔버스 자리 position, 크기 배율 scale, floor를 사용하며, 올린 자리를 반환한다.
        /// </summary>
        private static Vector2 AboveFloor(TMP_Text label, Vector2 position, float scale, float floor)
        {
            float bottom = position.y - label.preferredHeight * label.rectTransform.pivot.y * scale;
            if (bottom < floor) position.y += floor - bottom;
            return position;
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

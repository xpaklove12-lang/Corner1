using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기 안에 든 기계눈 하나. 창에 보일 때 렌즈 안에 불이 들어오고, 누르면 창 가까이 다가와 렌즈 안쪽이 창을 채운다.
    /// 어떤 눈이 보이고 누르면 무엇을 할지는 판독기가 정한다.
    /// </summary>
    public class EyeSocket : FieldInteractable
    {
        private static readonly int PUPIL_SIZE = Shader.PropertyToID("_PupilSize");
        private static readonly int LOOK = Shader.PropertyToID("_Look");
        private static readonly int GLOW = Shader.PropertyToID("_Glow");

        [Header("연결")]
        [Tooltip("이 칸이 들어 있는 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("기계눈 그림. 이 오브젝트가 떠오르고 창으로 다가온다")]
        [SerializeField] private SpriteRenderer _eye;
        [Tooltip("렌즈 안에 들어오는 불빛 그림")]
        [SerializeField] private SpriteRenderer _light;

        [Header("미로")]
        [Tooltip("이 눈에서 푸는 미로들. 위에서부터 차례로 나온다")]
        [SerializeField] private RingMazeStage[] _mazes = new RingMazeStage[0];
        [Tooltip("이 눈에서 푸는 한붓그리기들. 위에서부터 차례로 나온다. 채우면 위의 미로 대신 나오고, 비우면 미로가 나온다")]
        [SerializeField] private IrisStrokeStage[] _strokes = new IrisStrokeStage[0];
        [Tooltip("이 눈에서 모으는 감각 조각들. 정하면 위의 미로와 한붓그리기 대신 나온다")]
        [SerializeField] private SenseSet _senses;

        [Header("단서")]
        [Tooltip("이 눈을 들여다본 뒤 판독기 화면에 나오는 단서. 한 칸이 한 줄이다")]
        [SerializeField, SceneText] private string[] _clues = new string[0];
        [Tooltip("미로를 한 판 풀 때마다 얻는 조각의 플래그. 미로 수만큼 적는다. 단서를 조각에 고르게 나눠, 조각을 조사하고 나면 그 몫의 단서가 순서대로 적힌다. 비우면 조각 없이 단서만 나온다")]
        [SerializeField] private string[] _fragments = new string[0];
        [Tooltip("이 눈의 진짜 주인. 실종자 명단에 있는 사람의 이름과 똑같이 적는다. 이 이름을 입력해야 승인된다. 명단에 없는 사람이면 기록부 등에서 그 이름을 적어 승인받는다. 주인이 명단에 없는 눈(비웠거나 명단 밖의 이름)을 검색해 아무도 나오지 않으면 동료가 찾아온다")]
        [SerializeField] private string _owner;
        [Tooltip("발견한 눈 기록부에서 이 눈을 가리키는 ID. 기록부의 눈 ID와 똑같이 적는다. 비우면 기록부에 적지 않는다")]
        [SerializeField] private string _ledgerId;
        [Tooltip("이름보다 시신을 먼저 찾아야 하는 눈의 사건. 이으면 눈에서 나온 뒤 바로 죽기 전 기억이 나오고, 이 사건의 시신을 찾아 조사해야 이름을 보낼 수 있다. 비우면 이름을 맞힌 뒤에 죽기 전 기억이 나온다")]
        [SerializeField] private CrowCase _bodyCase;
        [Tooltip("들여다보기 전에 이 눈에서 나오는 마음의 소리. 비우면 침묵으로 나온다")]
        [SerializeField, SceneText] private string _voice;
        [Tooltip("들여다보고 온 뒤의 마음의 소리. 비우면 침묵으로 나온다")]
        [SerializeField, SceneText] private string _seenVoice;

        [Header("마지막 순간")]
        [Tooltip("죽기 전 기억에서 눈 아래에 나오는 상황 글. 이름을 찾은 순간에 나오고, 시신을 먼저 찾는 눈은 눈에서 나온 직후에 나온다")]
        [SerializeField, SceneText] private string _lastScene;
        [Tooltip("상황 글의 줄마다 눈 안에 펼쳐지는 죽기 직전의 시야. 위에서부터 줄 순서다. 비우면 글만 나온다")]
        [SerializeField] private Texture2D[] _lastViews = new Texture2D[0];
        [Tooltip("그때 눈 안에서 들리는 마음의 소리")]
        [SerializeField, SceneText] private string _lastThought;
        [Tooltip("그때 동공에 드러나는 감정")]
        [SerializeField] private EyeFeeling _feeling;
        [Tooltip("동공의 떨림과 시선이 움직이는 폭. 1이면 그 감정에 정해 둔 만큼이다")]
        [SerializeField, Range(0f, 2f)] private float _feelingStrength = 1f;

        [Header("움직임")]
        [Tooltip("가리켰을 때 떠오르는 거리")]
        [SerializeField] private float _hoverLift = 0.12f;
        [Tooltip("가리켰을 때 커지는 배율")]
        [SerializeField, Min(1f)] private float _hoverScale = 1.06f;
        [Tooltip("떠오르거나 가라앉는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _hoverSeconds = 0.15f;
        [Tooltip("기계 안으로 들어올 때 이만큼 위에서 내려온다")]
        [SerializeField] private float _loadHeight = 1.2f;

        [Header("불빛")]
        [Tooltip("불이 들어오거나 꺼지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _lightSeconds = 0.5f;

        private Vector3 _restPosition;
        private Vector3 _restScale;
        private float _hover;
        private float _lightNow;
        // 씬에 정해 둔 불빛 색과, 지금 입힌 색과 깜빡임 세기
        private Color _restColor;
        private Color _tint;
        private float _pulse = 1f;
        private float _slide;
        private float _loaded = 1f;
        // 동공을 바꿔 그리는 눈에서만 만들어지는 값 묶음과, 그때 홍채에 비치는 빛
        private MaterialPropertyBlock _pupil;
        private Color _pupilGlow;

        public override bool Available => _reader.CanPick(this);
        public override string Verb => Strings.Get("verb.look_into");

        /// <summary>이 눈에서 차례로 푸는 미로들</summary>
        public RingMazeStage[] Mazes => _mazes;
        /// <summary>이 눈에서 미로 대신 차례로 푸는 한붓그리기들. 미로를 푸는 눈은 비어 있다</summary>
        public IrisStrokeStage[] Strokes => _strokes;
        /// <summary>이 눈에서 미로와 한붓그리기 대신 모으는 감각 조각들. 정하지 않은 눈은 null이다</summary>
        public SenseSet Senses => _senses;
        /// <summary>이 눈에서 모은 단서 문구</summary>
        public string[] Clues => _clues;
        /// <summary>미로를 한 판 풀 때마다 얻는 조각 플래그</summary>
        public string[] Fragments => _fragments;
        /// <summary>이 눈의 진짜 주인 이름</summary>
        public string Owner => _owner;
        /// <summary>발견한 눈 기록부에서 이 눈을 가리키는 ID. 없으면 빈 글이다</summary>
        public string LedgerId => _ledgerId;
        /// <summary>이름보다 시신을 먼저 찾아야 하는 눈의 사건. 이름부터 맞히는 눈은 null이다</summary>
        public CrowCase BodyCase => _bodyCase;
        /// <summary>들여다보기 전에 나오는 마음의 소리</summary>
        public string Voice => _voice;
        /// <summary>들여다보고 온 뒤에 나오는 마음의 소리</summary>
        public string SeenVoice => _seenVoice;
        /// <summary>이름을 찾은 순간 나오는 상황 글</summary>
        public string LastScene => _lastScene;
        /// <summary>상황 글의 줄마다 눈 안에 펼쳐지는 죽기 직전의 시야. 없는 눈은 비어 있다</summary>
        public Texture2D[] LastViews => _lastViews;
        /// <summary>이름을 찾은 순간 눈 안에서 들리는 마음의 소리</summary>
        public string LastThought => _lastThought;
        /// <summary>이름을 찾은 순간 동공에 드러나는 감정</summary>
        public EyeFeeling Feeling => _feeling;
        /// <summary>동공의 떨림과 시선이 움직이는 폭의 배율</summary>
        public float FeelingStrength => _feelingStrength;
        /// <summary>렌즈 안의 불빛이 다 꺼졌는지</summary>
        public bool IsLightOff => _lightNow <= 0f;

        void Awake()
        {
            Transform eye = _eye.transform;
            _restPosition = eye.localPosition;
            _restScale = eye.localScale;
            _restColor = _light.color;
            _tint = _restColor;
            PaintLight();
        }

        /// <summary>
        /// 골랐다고 판독기에 알린다.
        /// flow는 쓰지 않으며, 판독기의 상태를 바꾼다.
        /// </summary>
        public override void Interact(GameFlow flow) => _reader.Choose(this);

        /// <summary>
        /// 기계눈이 기계 안으로 들어온 정도를 정한다.
        /// loaded(0이면 아직 없음, 1이면 자리를 잡음)를 사용하며, _loaded와 기계눈의 투명도를 바꾼다.
        /// </summary>
        public void SetLoaded(float loaded)
        {
            _loaded = loaded;
            Color color = _eye.color;
            color.a = Mathf.Clamp01(loaded * 2f);
            _eye.color = color;
        }

        /// <summary>
        /// 불빛을 서서히 바꾸지 않고 바로 그 세기로 둔다.
        /// light(0~1)를 사용하며, _lightNow와 불빛 그림의 투명도를 바꾼다.
        /// </summary>
        public void SnapLight(float light)
        {
            _lightNow = light;
            PaintLight();
        }

        /// <summary>
        /// 불빛에 색을 입히고 깜빡임 세기를 정한다. 다음 Tick에서 칠한다.
        /// color와 pulse(0이면 꺼짐, 1이면 그대로)를 사용하며, _tint와 _pulse를 바꾼다.
        /// </summary>
        public void SetTint(Color color, float pulse)
        {
            _tint = color;
            _pulse = pulse;
        }

        /// <summary>
        /// 불빛을 씬에 정해 둔 색으로 되돌리고 깜빡임을 멈춘다.
        /// _restColor를 사용하며, _tint와 _pulse를 바꾼다.
        /// </summary>
        public void ClearTint() => SetTint(_restColor, 1f);

        /// <summary>
        /// 불빛을 씬에 정해 둔 색으로 두고 깜빡임 세기만 정한다.
        /// pulse(0이면 꺼짐, 1이면 그대로)와 _restColor를 사용하며, _tint와 _pulse를 바꾼다.
        /// </summary>
        public void SetPulse(float pulse) => SetTint(_restColor, pulse);

        /// <summary>
        /// 창 가운데에서 옆으로 벗어난 거리를 정한다.
        /// slide를 사용하며, _slide를 바꾼다.
        /// </summary>
        public void SetSlide(float slide) => _slide = slide;

        /// <summary>
        /// 가리킨 정도와 불빛을 한 프레임 옮긴다.
        /// hovered(가리켰는지), light(불빛이 향할 세기), dt를 사용하며, _hover와 불빛의 세기를 바꾼다.
        /// </summary>
        public void Tick(bool hovered, float light, float dt)
        {
            _hover = Mathf.MoveTowards(_hover, hovered ? 1f : 0f, dt / _hoverSeconds);
            _lightNow = Mathf.MoveTowards(_lightNow, light, dt / _lightSeconds);
            PaintLight();
        }

        /// <summary>
        /// 기계눈을 판독기 안에 놓는다. 들어가는 동안에는 창으로 다가오듯 커지고, 창 밖으로 나간 부분은 가려진다.
        /// enter(들어가는 정도, 0~1)와 enterScale(다 들어갔을 때의 크기)을 사용하며, 기계눈의 자리와 크기를 바꾼다.
        /// </summary>
        public void Place(float enter, float enterScale)
        {
            Transform eye = _eye.transform;
            float hover = Mathf.SmoothStep(0f, 1f, _hover);
            eye.localPosition = _restPosition + Vector3.right * _slide + Vector3.up * (_hoverLift * hover * (1f - enter) + _loadHeight * (1f - _loaded * _loaded));
            eye.localScale = _restScale * Mathf.Lerp(1f, _hoverScale, hover);
            // 크기를 비율로 키워 끝까지 같은 빠르기로 다가오는 것처럼 보이게 한다.
            if (enter > 0f) eye.localScale *= Mathf.Pow(enterScale / eye.localScale.y, enter);
        }

        /// <summary>
        /// 동공의 크기와 시선, 홍채에 비치는 빛을 바꿔 그린다. 한 번 부른 눈은 그 뒤로 불빛 그림 대신 홍채의 결에 불이 들어온다.
        /// material(동공이 움직이는 재질), size(원래 동공이 1), look(홍채 반지름이 1인 자리), glow(불이 꺼져 있을 때 비치는 빛의 색과 세기)를 사용하며, 기계눈 그림의 재질과 그리는 값을 바꾼다.
        /// </summary>
        public void ShowPupil(Material material, float size, Vector2 look, Color glow)
        {
            if (_eye.sharedMaterial != material) _eye.sharedMaterial = material;
            if (_pupil == null) _pupil = new MaterialPropertyBlock();
            // 그림 자체의 값이 지워지지 않도록 지금 값에 덧쓴다.
            _eye.GetPropertyBlock(_pupil);
            _pupil.SetFloat(PUPIL_SIZE, size);
            _pupil.SetVector(LOOK, look);
            _pupilGlow = glow;
            PaintLight();
        }

        /// <summary>
        /// 불빛을 지금 색과 세기로 칠한다. 동공을 바꿔 그리는 눈은 불빛 그림이 동공을 덮지 않도록 홍채의 결만 빛나게 한다.
        /// _tint, _lightNow, _pulse, _pupilGlow를 사용하며, 불빛 그림의 색과 투명도, 홍채의 빛을 바꾼다.
        /// </summary>
        private void PaintLight()
        {
            Color color = _tint;
            color.a = _lightNow * _pulse;
            if (_pupil != null)
            {
                _pupil.SetColor(GLOW, _lightNow > 0f ? color : _pupilGlow);
                _eye.SetPropertyBlock(_pupil);
                color.a = 0f;
            }
            _light.color = color;
        }
    }
}

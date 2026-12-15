using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기 안에 든 기계눈 하나. 창에 보일 때 조리개가 열리며 불이 들어오고, 누르면 눈앞까지 올라온다.
    /// 어떤 눈이 보이고 누르면 무엇을 할지는 판독기가 정한다.
    /// </summary>
    public class EyeSocket : FieldInteractable
    {
        [Header("연결")]
        [Tooltip("이 칸이 들어 있는 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("기계눈 그림. 이 오브젝트가 떠오르고 눈앞까지 올라온다")]
        [SerializeField] private SpriteRenderer _eye;
        [Tooltip("렌즈 안에 들어오는 불빛 그림. 조리개가 닫히면 가려진다")]
        [SerializeField] private SpriteRenderer _light;
        [Tooltip("렌즈를 여닫는 조리개 그림")]
        [SerializeField] private SpriteRenderer _iris;

        [Header("단서")]
        [Tooltip("이 눈을 들여다본 뒤 판독기 화면에 나오는 단서. 한 칸이 한 줄이다")]
        [SerializeField, SceneText] private string[] _clues = new string[0];

        [Header("움직임")]
        [Tooltip("가리켰을 때 떠오르는 거리")]
        [SerializeField] private float _hoverLift = 0.12f;
        [Tooltip("가리켰을 때 커지는 배율")]
        [SerializeField, Min(1f)] private float _hoverScale = 1.06f;
        [Tooltip("떠오르거나 가라앉는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _hoverSeconds = 0.15f;
        [Tooltip("눈앞까지 올라왔을 때의 크기 배율")]
        [SerializeField, Min(0.01f)] private float _heldScale = 0.75f;

        [Tooltip("기계 안으로 들어올 때 이만큼 위에서 내려온다")]
        [SerializeField] private float _loadHeight = 1.2f;

        [Header("불빛")]
        [Tooltip("불이 들어오거나 꺼지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _lightSeconds = 0.5f;

        [Header("조리개")]
        [Tooltip("조리개가 벌어지는 단계별 그림. 첫 장이 닫힌 모습, 마지막 장이 다 열린 모습이다")]
        [SerializeField] private Sprite[] _irisFrames = new Sprite[0];
        [Tooltip("닫힌 조리개가 다 열리는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _irisSeconds = 0.45f;

        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private Vector3 _restScale;
        private int _restOrder;
        private int _restLightOrder;
        private int _restIrisOrder;
        private float _hover;
        private float _lightNow;
        private float _openNow;
        private float _slide;
        private float _loaded = 1f;

        public override bool Available => _reader.CanPick(this);
        public override string Verb => Strings.Get(_reader.IsHolding(this) ? "verb.look_into" : "verb.take_out");

        /// <summary>이 눈에서 모은 단서 문구</summary>
        public string[] Clues => _clues;

        void Awake()
        {
            Transform eye = _eye.transform;
            _restPosition = eye.localPosition;
            _restRotation = eye.localRotation;
            _restScale = eye.localScale;
            _restOrder = _eye.sortingOrder;
            _restLightOrder = _light.sortingOrder;
            _restIrisOrder = _iris.sortingOrder;
            PaintLight();
            PaintIris();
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
            color = _iris.color;
            color.a = _eye.color.a;
            _iris.color = color;
        }

        /// <summary>
        /// 창 가운데에서 옆으로 벗어난 거리를 정한다.
        /// slide를 사용하며, _slide를 바꾼다.
        /// </summary>
        public void SetSlide(float slide) => _slide = slide;

        /// <summary>
        /// 가리킨 정도와 불빛, 조리개를 한 프레임 옮긴다.
        /// hovered(가리켰는지), light(불빛이 향할 세기), open(조리개가 향할 벌어짐, 0~1), dt를 사용하며, _hover와 불빛의 세기, 조리개 그림을 바꾼다.
        /// </summary>
        public void Tick(bool hovered, float light, float open, float dt)
        {
            _hover = Mathf.MoveTowards(_hover, hovered ? 1f : 0f, dt / _hoverSeconds);
            _lightNow = Mathf.MoveTowards(_lightNow, light, dt / _lightSeconds);
            _openNow = Mathf.MoveTowards(_openNow, open, dt / _irisSeconds);
            PaintLight();
            PaintIris();
        }

        /// <summary>
        /// 기계눈을 판독기 안 제자리와 눈앞 사이에 놓는다.
        /// heldPosition과 heldRotation(눈앞 자리), held(0이면 제자리, 1이면 눈앞), heldOrder(눈앞에 있을 때의 그리는 순서)를 사용하며, 기계눈의 자리와 크기, 그리는 순서를 바꾼다.
        /// </summary>
        public void Place(Vector3 heldPosition, Quaternion heldRotation, float held, int heldOrder)
        {
            Transform eye = _eye.transform;
            Transform parent = eye.parent;
            float hover = Mathf.SmoothStep(0f, 1f, _hover);
            Vector3 rest = parent.TransformPoint(_restPosition + Vector3.right * _slide + Vector3.up * (_hoverLift * hover + _loadHeight * (1f - _loaded * _loaded)));
            eye.SetPositionAndRotation(Vector3.Lerp(rest, heldPosition, held), Quaternion.Slerp(parent.rotation * _restRotation, heldRotation, held));
            eye.localScale = _restScale * Mathf.Lerp(Mathf.Lerp(1f, _hoverScale, hover), _heldScale, held);
            bool front = held > 0f;
            // 기계 안에서는 창 밖으로 나간 부분을 가리고, 눈앞에 들면 통째로 보인다.
            SpriteMaskInteraction mask = front ? SpriteMaskInteraction.None : SpriteMaskInteraction.VisibleInsideMask;
            _eye.maskInteraction = mask;
            _light.maskInteraction = mask;
            _iris.maskInteraction = mask;
            _eye.sortingOrder = front ? heldOrder : _restOrder;
            _light.sortingOrder = front ? heldOrder + 1 : _restLightOrder;
            _iris.sortingOrder = front ? heldOrder + 2 : _restIrisOrder;
        }

        /// <summary>
        /// 조리개 그림을 지금 벌어진 정도에 맞는 장으로 바꾼다.
        /// _openNow와 _irisFrames를 사용하며, 조리개 그림을 바꾼다.
        /// </summary>
        private void PaintIris() => _iris.sprite = _irisFrames[Mathf.RoundToInt(_openNow * (_irisFrames.Length - 1))];

        /// <summary>
        /// 불빛 그림을 지금 세기로 칠한다.
        /// _lightNow를 사용하며, 불빛 그림의 투명도를 바꾼다.
        /// </summary>
        private void PaintLight()
        {
            Color color = _light.color;
            color.a = _lightNow;
            _light.color = color;
        }
    }
}

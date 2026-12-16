using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기의 눈 위에 있는 넘김 단추 하나. 누르면 안에 든 기계눈이 한 칸 돌아 다음 눈이 창에 나온다. 눈 속으로 들어갈 때는 사라지고 나오면 돌아온다. 넘길 눈이 없으면 보이지 않는다.
    /// </summary>
    public class EyeReaderButton : FieldInteractable
    {
        [Header("연결")]
        [Tooltip("이 단추가 달린 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("단추 그림. 누르면 움직이고 가리키면 밝아진다")]
        [SerializeField] private SpriteRenderer _art;

        [Header("동작")]
        [Tooltip("누르면 넘어갈 칸 수. 왼쪽 단추는 -1, 오른쪽 단추는 1이다")]
        [SerializeField] private int _step = 1;
        [Tooltip("눌렸을 때 움직이는 거리")]
        [SerializeField] private Vector3 _pressOffset = new Vector3(0f, -0.1f, 0f);
        [Tooltip("눌렸다가 돌아오는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _pressSeconds = 0.18f;

        [Header("색")]
        [SerializeField] private Color _idleColor = new Color(0.78f, 0.78f, 0.78f);
        [SerializeField] private Color _hoverColor = Color.white;

        private Vector3 _restPosition;
        private float _press;

        public override bool Available => _reader.CanBrowse && _reader.HasNeighbors;
        public override string Verb => Strings.Get(_step < 0 ? "verb.previous" : "verb.next");
        public override bool PointOnly => true;

        /// <summary>누르면 넘어갈 칸 수</summary>
        public int Step => _step;

        void Awake() => _restPosition = _art.transform.localPosition;

        void Update()
        {
            _press = Mathf.MoveTowards(_press, 0f, Time.deltaTime / _pressSeconds);
            _art.transform.localPosition = _restPosition + _pressOffset * Mathf.SmoothStep(0f, 1f, _press);
            Color color = _reader.IsPointed(this) ? _hoverColor : _idleColor;
            // 미로에서는 눈을 바꿀 수 없으므로 눈으로 다가가는 동안 사라진다.
            color.a *= _reader.HasNeighbors ? 1f - _reader.EnterAmount : 0f;
            if (_art.color != color) _art.color = color;
        }

        /// <summary>
        /// 판독기의 눈을 한 칸 넘긴다.
        /// flow는 쓰지 않고 _step을 사용하며, 판독기가 보이는 눈을 바꾼다.
        /// </summary>
        public override void Interact(GameFlow flow) => _reader.Turn(_step);

        /// <summary>
        /// 단추가 눌린 모습을 보인다. 키보드로 넘길 때도 쓴다.
        /// 입력값은 없으며, _press를 바꾼다.
        /// </summary>
        public void ShowPress() => _press = 1f;
    }
}

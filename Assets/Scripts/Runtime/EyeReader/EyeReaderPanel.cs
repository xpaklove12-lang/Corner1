using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 판독기 뒤에 숨어 있다가 손잡이를 누르면 미끄러져 나오는 판독기 창 하나.
    /// 쓸 수 없을 때는 손잡이까지 기계 뒤로 들어가 있다.
    /// </summary>
    public class EyeReaderPanel : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("움직이는 창 전체")]
        [SerializeField] private RectTransform _body;
        [Tooltip("눌러서 창을 꺼내고 넣는 손잡이")]
        [SerializeField] private RectTransform _handle;
        [Tooltip("손잡이 그림. 가리키면 밝아진다")]
        [SerializeField] private Image _handleArt;

        [Tooltip("같은 자리에 나오는 다른 창들. 그중 하나를 꺼내 둔 동안 이 창은 손잡이까지 들어가 있다. 없으면 비운다")]
        [SerializeField] private EyeReaderPanel[] _others = new EyeReaderPanel[0];

        [Header("자리")]
        [Tooltip("꺼냈을 때의 가로 자리")]
        [SerializeField] private float _openX;
        [Tooltip("넣었을 때의 가로 자리. 손잡이만 기계 옆으로 나온다")]
        [SerializeField] private float _closedX;
        [Tooltip("쓸 수 없을 때의 가로 자리. 손잡이도 기계에 가린다")]
        [SerializeField] private float _awayX;
        [Tooltip("미끄러지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _slideSeconds = 0.35f;
        [Tooltip("미끄러지는 빠르기. 가로는 시간(0~1), 세로는 간 거리(0~1)이고 1을 넘으면 살짝 지나쳤다 돌아온다")]
        [SerializeField] private AnimationCurve _slide = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("손잡이 색")]
        [SerializeField] private Color _idleColor = new Color(0.8f, 0.8f, 0.8f);
        [SerializeField] private Color _hoverColor = Color.white;

        private float _from;
        private float _to;
        private float _time = 1f;
        private bool _available;

        /// <summary>창을 꺼내 두었는지. 잠시 기계 뒤에 들어가 있어도 유지된다</summary>
        public bool IsOpen { get; private set; }
        public RectTransform Handle => _handle;
        /// <summary>손잡이를 누를 수 있는지. 창을 쓸 수 있고 다른 창이 나와 있지 않을 때다</summary>
        public bool CanPress => _available && !IsOtherOpen;
        /// <summary>같은 자리의 다른 창이 나와 있는지</summary>
        private bool IsOtherOpen => System.Array.Exists(_others, other => other.IsOpen);

        void Awake()
        {
            _from = _to = _awayX;
            Place(_awayX);
        }

        void Update()
        {
            float target = !_available || IsOtherOpen ? _awayX : IsOpen ? _openX : _closedX;
            if (!Mathf.Approximately(target, _to))
            {
                _from = _body.anchoredPosition.x;
                _to = target;
                _time = 0f;
            }
            if (_time >= 1f) return;
            _time = Mathf.MoveTowards(_time, 1f, Time.deltaTime / _slideSeconds);
            Place(_time >= 1f ? _to : Mathf.LerpUnclamped(_from, _to, _slide.Evaluate(_time)));
        }

        /// <summary>
        /// 지금 이 창을 쓸 수 있는지 정한다. 쓸 수 없으면 손잡이까지 기계 뒤로 들어간다.
        /// available을 사용하며, _available을 바꾼다.
        /// </summary>
        public void SetAvailable(bool available) => _available = available;

        /// <summary>
        /// 창을 꺼내거나 넣기 시작하며 소리를 낸다.
        /// open을 사용하며, IsOpen을 바꾼다.
        /// </summary>
        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            GameSound.Play(open ? SoundCue.PanelOpen : SoundCue.PanelClose);
        }

        /// <summary>
        /// 손잡이를 가리키는지에 맞춰 밝기를 바꾼다.
        /// hovered를 사용하며, 손잡이 그림의 색을 바꾼다.
        /// </summary>
        public void PaintHandle(bool hovered)
        {
            Color color = hovered ? _hoverColor : _idleColor;
            if (_handleArt.color != color) _handleArt.color = color;
        }

        /// <summary>
        /// 창을 가로 자리에 놓는다.
        /// x를 사용하며, 창의 가로 자리만 바꾼다.
        /// </summary>
        private void Place(float x) => _body.anchoredPosition = new Vector2(x, _body.anchoredPosition.y);
    }
}

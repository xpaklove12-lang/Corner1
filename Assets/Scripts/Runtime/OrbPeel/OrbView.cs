using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 구슬 칸 하나. 구슬의 숫자, 감정 이름, 색을 보이고 눌렀을 때 알린다.
    /// 손의 구슬(고를 수 있는 것)은 은은한 테두리에 마우스를 올리면 밝아지며 커지고, 눈 속에 박힌 구슬(되돌릴 수 있는 것)은 금빛 테두리로 구분된다.
    /// 시너지에 따른 곱하기, 더하기는 구슬에 표시하지 않고 계산 판이 따로 보인다.
    /// </summary>
    public class OrbView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>손에 든 구슬인지, 이번 시도에 새로 박은 구슬인지, 제출해 고정된 구슬인지</summary>
        public enum Style { Hand, Embedded, Committed }

        [Header("연결")]
        [SerializeField] private Button _button;
        [SerializeField] private Image _body;
        [SerializeField] private TMP_Text _value;
        [Tooltip("감정 이름. 손의 구슬 아래에 따로 보이고, 눈 속 구슬에서는 숨긴다")]
        [SerializeField] private TMP_Text _emotionName;
        [Tooltip("구슬 그림에 붙은 테두리 효과")]
        [SerializeField] private Outline _rim;
        [Tooltip("흐리게 할 때 쓰는 투명도 묶음")]
        [SerializeField] private CanvasGroup _group;

        [Header("모양")]
        [Tooltip("손의 구슬 테두리 색. 은은하게 두고 마우스를 올리면 또렷해진다")]
        [SerializeField] private Color _handRim = new Color(1f, 1f, 1f, 0.35f);

        [Tooltip("이번 시도에 새로 박은 구슬 테두리 색")]
        [SerializeField] private Color _embeddedRim = new Color(1f, 0.84f, 0.45f, 0.95f);
        [Tooltip("제출해 고정된 구슬 테두리 색. 투명하게 두어 이번 시도에 넣은 구슬과 구분한다")]
        [SerializeField] private Color _committedRim = new Color(0.85f, 0.78f, 0.62f, 0f);
        [Tooltip("제출해 고정된 구슬의 몸통 색에 곱하는 밝기(1이면 그대로)")]
        [SerializeField, Range(0.3f, 1f)] private float _committedShade = 0.78f;
        [Tooltip("이번 시도에 넣은(뺄 수 있는) 구슬의 테두리 굵기(캔버스 단위)")]
        [SerializeField, Min(0f)] private float _embeddedRimWidth = 4.5f;
        [Tooltip("이번 시도에 넣은 구슬 테두리가 밝아졌다 어두워지는 속도")]
        [SerializeField, Min(0f)] private float _embeddedPulseSpeed = 4f;
        [Tooltip("이번 시도에 넣은 구슬 테두리가 가장 어두울 때의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _embeddedPulseMin = 0.45f;
        [Tooltip("평소 테두리 굵기(캔버스 단위)")]
        [SerializeField, Min(0f)] private float _rimWidth = 2.5f;
        [Tooltip("마우스를 올렸을 때 테두리 굵기(캔버스 단위)")]
        [SerializeField, Min(0f)] private float _hoverRimWidth = 4f;

        [Header("나타남과 펄스")]
        [Tooltip("구슬이 새로 나타날 때 작게 시작하는 배율")]
        [SerializeField, Range(0.05f, 1f)] private float _popFrom = 0.4f;
        [Tooltip("나타날 때 팝으로 제 크기가 되는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _popSeconds = 0.22f;
        [Tooltip("제출할 때 구슬이 튀어 오르는 배율")]
        [SerializeField, Min(1f)] private float _pulseScale = 1.3f;
        [SerializeField, Min(0.01f)] private float _pulseSeconds = 0.28f;

        [Header("반응")]
        [Tooltip("마우스를 올렸을 때 구슬이 커지는 배율")]
        [SerializeField, Min(1f)] private float _hoverScale = 1.14f;
        [Tooltip("손의 카드에 마우스를 올렸을 때 위로 뜨는 높이(캔버스 단위)")]
        [SerializeField, Min(0f)] private float _hoverLift = 10f;
        [Tooltip("마우스를 올리거나 뗄 때 커지고 줄어드는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _hoverSeconds = 0.1f;
        [Tooltip("더 고를 수 없어 흐리게 보일 때의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _dimAlpha = 0.4f;

        private Style _style;
        // 쌓일 때의 크기 배율. 마우스 올림 배율이 여기에 곱해진다.
        private float _baseScale = 1f;
        private float _hover;
        private bool _hovering;
        private bool _selectable = true;
        private bool _interactable = true;
        // 손의 카드가 놓이는 제자리. 마우스를 올리면 여기서 위로 뜬다.
        private Vector2 _home;
        // 나타난 뒤 팝 진행(0~1, 1이면 끝)과 펄스 진행(0~1, 1이면 끝)
        private float _popT = 1f;
        private float _pulseT = 1f;

        /// <summary>구슬을 눌렀을 때 알린다. 누른 칸을 넘긴다.</summary>
        public event Action<OrbView> Clicked;
        /// <summary>마우스가 구슬 위로 올라오거나 벗어났을 때 알린다. 누른 칸과 올라왔는지(true)를 넘긴다.</summary>
        public event Action<OrbView, bool> HoverChanged;

        /// <summary>이 칸의 자리와 크기</summary>
        public RectTransform Rect => (RectTransform)transform;

        void Awake()
        {
            _button.onClick.AddListener(OnClick);
        }

        void OnDisable()
        {
            if (_hovering) HoverChanged?.Invoke(this, false);
            _hovering = false;
            _hover = 0f;
        }

        void Update()
        {
            bool reacts = _selectable && _interactable && _style != Style.Committed;
            float goal = _hovering && reacts ? 1f : 0f;
            _hover = Mathf.MoveTowards(_hover, goal, Time.unscaledDeltaTime / _hoverSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, _hover);
            _popT = Mathf.Min(1f, _popT + Time.unscaledDeltaTime / _popSeconds);
            _pulseT = Mathf.Min(1f, _pulseT + Time.unscaledDeltaTime / _pulseSeconds);
            float pop = Mathf.LerpUnclamped(_popFrom, 1f, EaseOutBack(_popT));
            float pulse = 1f + (_pulseScale - 1f) * Mathf.Sin(_pulseT * Mathf.PI);
            transform.localScale = Vector3.one * (_baseScale * pop * pulse * Mathf.Lerp(1f, _hoverScale, eased));
            // 손의 카드만 제자리에서 위로 뜬다. 눈 속 구슬의 자리는 물리가 정한다.
            if (_style == Style.Hand) Rect.anchoredPosition = _home + Vector2.up * (_hoverLift * eased);

            // 손의 카드 테두리는 은은하다가 마우스를 올리면 또렷해진다.
            // 이번 시도에 넣은(뺄 수 있는) 구슬은 굵은 테두리가 밝아졌다 어두워지고, 고정된 구슬은 테두리가 없다.
            Color rim = _style == Style.Hand ? _handRim : _style == Style.Embedded ? _embeddedRim : _committedRim;
            float width = _rimWidth;
            if (_style == Style.Hand) rim = Color.Lerp(rim, new Color(1f, 1f, 1f, 1f), eased);
            else if (_style == Style.Embedded)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _embeddedPulseSpeed);
                rim.a *= Mathf.Lerp(Mathf.Lerp(_embeddedPulseMin, 1f, wave), 1f, eased);
                width = _embeddedRimWidth;
            }
            _rim.effectColor = rim;
            _rim.effectDistance = Vector2.one * Mathf.Lerp(width, Mathf.Max(width, _hoverRimWidth), eased);
            _group.alpha = _selectable ? 1f : _dimAlpha;
        }

        /// <summary>
        /// 마우스가 구슬 위로 올라오면 올라왔다고 기억하고 HoverChanged로 알린다.
        /// eventData는 쓰지 않으며, _hovering을 바꾸고 HoverChanged 구독자에게 알린다.
        /// </summary>
        void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData)
        {
            _hovering = true;
            HoverChanged?.Invoke(this, true);
        }

        /// <summary>
        /// 마우스가 구슬에서 벗어나면 벗어났다고 기억하고 HoverChanged로 알린다.
        /// eventData는 쓰지 않으며, _hovering을 바꾸고 HoverChanged 구독자에게 알린다.
        /// </summary>
        void IPointerExitHandler.OnPointerExit(PointerEventData eventData)
        {
            _hovering = false;
            HoverChanged?.Invoke(this, false);
        }

        /// <summary>
        /// 버튼이 눌리면 Clicked를 부른다.
        /// 입력값은 없으며, Clicked 구독자에게 이 칸을 알린다.
        /// </summary>
        private void OnClick() => Clicked?.Invoke(this);

        /// <summary>
        /// 구슬을 이 칸에 보인다.
        /// card, color(구슬 색), emotionName(감정 이름)과 지금 모양을 사용하며, 칸을 켜고 숫자, 이름, 색(고정된 구슬은 어둡게)을 바꾼다. 모양(SetStyle)을 먼저 정한 뒤 부른다.
        /// </summary>
        public void Show(OrbCard card, Color color, string emotionName)
        {
            // 꺼져 있다가 새로 나타나는 구슬만 팝으로 나타난다.
            bool appearing = !gameObject.activeSelf;
            gameObject.SetActive(true);
            if (appearing) _popT = 0f;
            // 고정된 구슬은 조금 어둡게 보여 뺄 수 없음을 알린다.
            _body.color = _style == Style.Committed ? new Color(color.r * _committedShade, color.g * _committedShade, color.b * _committedShade, color.a) : color;
            _value.text = card.Value.ToString();
            _emotionName.text = emotionName;
        }

        /// <summary>
        /// 구슬이 한 번 튀어 올랐다 돌아오게 한다. 제출할 때 눈 속 구슬이 차례로 튀는 데 쓴다.
        /// 입력값은 없으며, 펄스 진행을 처음으로 돌린다.
        /// </summary>
        public void Pulse() => _pulseT = 0f;

        /// <summary>
        /// 팝에 쓰는 되튀는 곡선이다. 0에서 1로 가며 1을 조금 넘었다가 돌아온다.
        /// x(0~1)를 사용하며, 곡선 값을 반환한다.
        /// </summary>
        private static float EaseOutBack(float x)
        {
            const float C1 = 1.70158f;
            const float C3 = C1 + 1f;
            float k = x - 1f;
            return 1f + C3 * k * k * k + C1 * k * k;
        }

        /// <summary>
        /// 이 칸을 숨긴다.
        /// 입력값은 없으며, 칸을 끈다.
        /// </summary>
        public void Hide() => gameObject.SetActive(false);

        /// <summary>
        /// 이 칸을 눌러도 되는지 정한다. 누를 수 없을 때는 마우스를 올려도 반응하지 않는다.
        /// on을 사용하며, 버튼의 눌림 가능 여부를 바꾼다.
        /// </summary>
        public void SetInteractable(bool on)
        {
            _interactable = on;
            _button.interactable = on;
        }

        /// <summary>
        /// 구슬의 모양(손의 구슬, 이번 시도에 새로 박은 구슬, 제출해 고정된 구슬)을 정한다.
        /// style을 사용하며, 테두리 색과 감정 이름의 켜짐이 바뀐다. 이름은 손의 구슬에만 보인다.
        /// </summary>
        public void SetStyle(Style style)
        {
            _style = style;
            _emotionName.gameObject.SetActive(style == Style.Hand);
        }

        /// <summary>
        /// 지금 고를 수 있는 구슬인지 정한다. 고를 수 없으면 흐려지고 마우스를 올려도 반응하지 않는다.
        /// on을 사용하며, 선택 가능 여부를 바꾼다.
        /// </summary>
        public void SetSelectable(bool on) => _selectable = on;

        /// <summary>
        /// 손의 카드가 놓이는 제자리를 정하고 그 자리로 옮긴다. 마우스를 올리면 여기서 위로 뜬다.
        /// position(캔버스 단위 자리)을 사용하며, 제자리와 지금 자리를 바꾼다.
        /// </summary>
        public void SetHome(Vector2 position)
        {
            _home = position;
            Rect.anchoredPosition = position;
        }

        /// <summary>
        /// 구슬 크기의 기본 배율을 정한다. 마우스를 올리면 이 배율에 올림 배율이 곱해진다.
        /// scale을 사용하며, 기본 배율을 바꾼다.
        /// </summary>
        public void SetBaseScale(float scale) => _baseScale = scale;
    }
}

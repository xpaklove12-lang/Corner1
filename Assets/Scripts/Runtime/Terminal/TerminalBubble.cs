using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 터미널 대화의 한 칸. 상대의 말풍선, 내 말풍선, 입력 중 표시, 가운데 알림 줄 가운데 하나로 보인다.
    /// 글의 크기에 맞춰 스스로 크기를 정하고, 놓일 높이는 대화 목록이 정한다.
    /// </summary>
    public class TerminalBubble : MonoBehaviour
    {
        [Header("말풍선")]
        [Tooltip("이어지는 말의 첫 말풍선 옆에 나오는 상대의 그림")]
        [SerializeField] private Image _face;
        [SerializeField] private Image _fill;
        [Tooltip("말풍선의 테두리. 바탕 안에서 바탕과 같은 크기로 늘어난다")]
        [SerializeField] private Image _line;
        [SerializeField] private TMP_Text _text;
        [Tooltip("내 말풍선 옆에 나오는 읽음 표시")]
        [SerializeField] private TMP_Text _read;
        [Tooltip("입력 중일 때 말풍선 안에서 차례로 밝아지는 점들")]
        [SerializeField] private Image[] _dots = new Image[0];

        [Header("알림 줄")]
        [SerializeField] private TMP_Text _notice;
        [Tooltip("알림 글 양옆의 선")]
        [SerializeField] private RectTransform _leftRule;
        [SerializeField] private RectTransform _rightRule;

        [Header("크기")]
        [Tooltip("상대의 말풍선이 시작하는 왼쪽 자리")]
        [SerializeField, Min(0f)] private float _indent = 120f;
        [Tooltip("말풍선 안에서 글 둘레의 여백")]
        [SerializeField] private Vector2 _padding = new Vector2(30f, 18f);
        [Tooltip("글이 이보다 길면 줄을 바꾼다")]
        [SerializeField, Min(1f)] private float _maxTextWidth = 1500f;
        [Tooltip("입력 중 말풍선의 크기")]
        [SerializeField] private Vector2 _typingSize = new Vector2(150f, 84f);
        [Tooltip("알림 줄의 높이")]
        [SerializeField, Min(1f)] private float _noticeHeight = 60f;
        [Tooltip("알림 글과 선 사이, 읽음 표시와 말풍선 사이의 거리")]
        [SerializeField, Min(0f)] private float _sideGap = 24f;
        [Tooltip("크기를 딱 맞추는 도트 하나의 크기")]
        [SerializeField, Min(1f)] private float _dot = 6f;

        [Header("색")]
        [SerializeField] private Color _ink = Color.white;
        [SerializeField] private Color _paper = Color.black;
        [Tooltip("지운 말의 글자색")]
        [SerializeField] private Color _erasedInk = new Color(0.55f, 0.55f, 0.55f);
        [Tooltip("지운 말의 테두리와 어두운 점의 색")]
        [SerializeField] private Color _dimInk = new Color(0.275f, 0.275f, 0.275f);

        /// <summary>대화 목록 맨 위에서 이 칸의 위쪽까지의 거리</summary>
        public float Top { get; private set; }

        /// <summary>이 칸의 높이</summary>
        public float Height { get; private set; }

        /// <summary>
        /// 상대의 말풍선으로 보인다.
        /// text(말)와 withFace(옆에 그림을 붙일지)를 사용하며, 보이는 요소와 크기를 바꾼다.
        /// </summary>
        public void ShowMessage(string text, bool withFace)
        {
            Prepare(true);
            _face.enabled = withFace;
            Paint(_paper, _ink, _ink);
            Fit(text, false);
        }

        /// <summary>
        /// 내 말풍선으로 보인다. 오른쪽에 붙는다.
        /// text(말)를 사용하며, 보이는 요소와 크기를 바꾼다.
        /// </summary>
        public void ShowReply(string text)
        {
            Prepare(true);
            Paint(_ink, _ink, _paper);
            Fit(text, true);
        }

        /// <summary>
        /// 상대가 입력 중이라는 말풍선으로 보인다.
        /// withFace(옆에 그림을 붙일지)를 사용하며, 보이는 요소와 크기를 바꾼다.
        /// </summary>
        public void ShowTyping(bool withFace)
        {
            Prepare(true);
            _face.enabled = withFace;
            _text.enabled = false;
            Paint(_paper, _ink, _ink);
            foreach (Image dot in _dots) dot.enabled = true;
            Resize(_typingSize, false);
        }

        /// <summary>
        /// 가운데에 글이 있고 양옆에 선이 있는 알림 줄로 보인다.
        /// text(알림)를 사용하며, 보이는 요소와 크기를 바꾼다.
        /// </summary>
        public void ShowNotice(string text)
        {
            Prepare(false);
            _notice.text = text;
            SetHeight(_noticeHeight);
            float side = (((RectTransform)transform).rect.width - _notice.GetPreferredValues(text).x) * 0.5f - _sideGap;
            float width = Mathf.Max(0f, Snap(side));
            _leftRule.sizeDelta = new Vector2(width, _leftRule.sizeDelta.y);
            _rightRule.sizeDelta = new Vector2(width, _rightRule.sizeDelta.y);
        }

        /// <summary>
        /// 이미 보낸 상대의 말을 지운 흔적으로 바꾼다.
        /// text(지웠다는 글)를 사용하며, 글과 색, 크기를 바꾼다.
        /// </summary>
        public void Erase(string text)
        {
            Paint(_paper, _dimInk, _erasedInk);
            Fit(text, false);
        }

        /// <summary>
        /// 내 말풍선 옆에 읽음 표시를 켠다.
        /// text(읽음 표시)를 사용하며, 표시의 글과 보이는지를 바꾼다.
        /// </summary>
        public void MarkRead(string text)
        {
            _read.text = text;
            _read.enabled = true;
        }

        /// <summary>
        /// 입력 중 점들 가운데 하나만 어둡게 해서 움직이는 것처럼 보인다.
        /// beat(지금까지 바뀐 횟수)를 사용하며, 점들의 색을 바꾼다.
        /// </summary>
        public void TickDots(int beat)
        {
            for (int i = 0; i < _dots.Length; i++) _dots[i].color = beat % _dots.Length == i ? _ink : _dimInk;
        }

        /// <summary>
        /// 이 칸을 대화 목록의 정해진 높이에 놓는다.
        /// top(목록 맨 위에서의 거리)을 사용하며, Top과 자리를 바꾼다.
        /// </summary>
        public void PlaceAt(float top)
        {
            Top = top;
            ((RectTransform)transform).anchoredPosition = new Vector2(0f, -top);
        }

        /// <summary>
        /// 이 칸을 숨긴다.
        /// 입력값은 없으며, 오브젝트가 켜져 있는지를 바꾼다.
        /// </summary>
        public void Hide() => gameObject.SetActive(false);

        /// <summary>
        /// 칸을 켜고, 말풍선이나 알림 줄에 필요한 것만 남긴다.
        /// bubble(말풍선으로 쓸지)을 사용하며, 요소들이 보이는지를 바꾼다.
        /// </summary>
        private void Prepare(bool bubble)
        {
            gameObject.SetActive(true);
            _fill.gameObject.SetActive(bubble);
            _text.enabled = bubble;
            _face.enabled = false;
            _read.enabled = false;
            foreach (Image dot in _dots) dot.enabled = false;
            _notice.enabled = !bubble;
            _leftRule.gameObject.SetActive(!bubble);
            _rightRule.gameObject.SetActive(!bubble);
        }

        /// <summary>
        /// 말풍선의 색을 정한다.
        /// paper(바탕), line(테두리), ink(글자)를 사용하며, 그림과 글의 색을 바꾼다.
        /// </summary>
        private void Paint(Color paper, Color line, Color ink)
        {
            _fill.color = paper;
            _line.color = line;
            _text.color = ink;
        }

        /// <summary>
        /// 글을 쓰고 말풍선을 글의 크기에 맞춘다.
        /// text와 right(오른쪽에 붙일지), _maxTextWidth, _padding을 사용하며, 글과 말풍선의 크기를 바꾼다.
        /// </summary>
        private void Fit(string text, bool right)
        {
            _text.text = text;
            Vector2 size = _text.GetPreferredValues(text, _maxTextWidth, 0f);
            Resize(new Vector2(Snap(size.x), Snap(size.y)) + _padding * 2f, right);
        }

        /// <summary>
        /// 말풍선의 크기와 가로 자리를 정하고, 읽음 표시를 그 왼쪽에 둔다.
        /// size(말풍선 크기)와 right(오른쪽에 붙일지), _indent를 사용하며, 말풍선의 자리와 이 칸의 높이를 바꾼다.
        /// </summary>
        private void Resize(Vector2 size, bool right)
        {
            // 옆의 그림이 말풍선보다 크면 그림이 잘리지 않게 칸을 늘린다.
            SetHeight(_face.enabled ? Mathf.Max(size.y, _face.rectTransform.rect.height) : size.y);
            float x = right ? ((RectTransform)transform).rect.width - size.x : _indent;
            _fill.rectTransform.anchoredPosition = new Vector2(x, 0f);
            _fill.rectTransform.sizeDelta = size;
            _read.rectTransform.anchoredPosition = new Vector2(x - _sideGap, 0f);
        }

        /// <summary>
        /// 이 칸의 높이를 정한다.
        /// height를 사용하며, Height와 칸의 크기를 바꾼다.
        /// </summary>
        private void SetHeight(float height)
        {
            Height = height;
            RectTransform row = (RectTransform)transform;
            row.sizeDelta = new Vector2(row.sizeDelta.x, height);
        }

        /// <summary>
        /// 길이를 도트에 딱 맞게 올린다.
        /// value와 _dot을 사용하며, 맞춘 길이를 반환한다.
        /// </summary>
        private float Snap(float value) => Mathf.Ceil(value / _dot) * _dot;
    }
}

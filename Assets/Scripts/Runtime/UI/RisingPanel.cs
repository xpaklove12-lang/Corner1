using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 패널을 화면 아래에서 솟아오르게 하고, 숨길 때는 화면 아래로 내린다. 올라오는 만큼 뒤를 가리는 그림을 어둡게 한다.
    /// 씬에 저장된 자리가 올라온 자리이고, 숨은 자리는 그 자리에서 패널이 화면 밖으로 완전히 나가는 만큼 아래다.
    /// 올라오지 않게 보이라고 하면 제자리에서 투명도로 나타나고 같은 방식으로 사라진다.
    /// </summary>
    public class RisingPanel : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("올리고 내릴 패널")]
        [SerializeField] private RectTransform _panel;
        [Tooltip("패널이 올라와 있는 동안 뒤를 어둡게 하는 그림. 씬에서는 투명하게 둔다")]
        [SerializeField] private Graphic _backdrop;
        [Tooltip("제자리에 나타날 때 투명도를 바꿀 패널의 CanvasGroup")]
        [SerializeField] private CanvasGroup _panelGroup;

        [Header("뒤 어둡게")]
        [Tooltip("패널이 다 올라왔을 때 뒤 그림의 불투명도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _backdropAlpha = 0.45f;

        [Header("움직임")]
        [Tooltip("다 올라오거나 다 내려가는 데 걸리는 시간(초). 게임이 멈춰도 실제 시간으로 움직인다")]
        [SerializeField] private float _riseSeconds = 0.2f;
        [Tooltip("숨었을 때 화면 아래 끝에서 더 내려가 있는 거리(캔버스 단위)")]
        [SerializeField] private float _hiddenMargin = 20f;

        private Vector2 _shownPos;
        private bool _hasShownPos;
        private float _progress;
        private bool _shown;
        // 잠시 내려 둔 정도 추가. 0은 그대로, 1은 화면 밖
        private float _concealProgress;
        // 아래에서 올라오고 내려가는지, 제자리에서 나타나고 사라지는지. 움직이는 중에는 바꾸지 않는다.
        private bool _rise = true;

        // 올라온 상태와 글은 그대로 두고 화면 밖으로 잠시 내리는 값 추가
        public bool Concealed { get; set; }
        // 잠시 내리기나 다시 올리기가 끝나지 않았는지 묻는 프로퍼티 추가
        public bool IsConcealMoving => _concealProgress > 0f;

        /// <summary>패널이 다 올라와 있는지. 에디트 모드에서는 늘 올라와 있다.</summary>
        public bool IsRaised => !Application.isPlaying || _progress >= 1f;
        /// <summary>패널이 다 내려가 화면 밖에 있는지. 에디트 모드에서는 늘 아니다.</summary>
        public bool IsLowered => Application.isPlaying && _progress <= 0f;
        /// <summary>패널을 지금 자리에서 다 올라온 자리로 옮기는 월드 거리. 내려가 있어도 올라왔을 때의 자리를 미리 알 때 쓴다.</summary>
        public Vector3 RaisedWorldOffset => _hasShownPos ? _panel.parent.TransformVector(_shownPos - _panel.anchoredPosition) : Vector3.zero;

        void Awake()
        {
            _shownPos = _panel.anchoredPosition;
            _hasShownPos = true;
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, _riseSeconds);
            _progress = Mathf.MoveTowards(_progress, _shown ? 1f : 0f, step);
            // 패널 아래 끝에서 화면 아래 끝까지의 거리와 패널 높이만큼 내려야 화면 밖으로 나간다.
            RectTransform parent = (RectTransform)_panel.parent;
            float hiddenY = -(_panel.rect.height + _panel.anchorMin.y * parent.rect.height + _hiddenMargin);
            float eased = Mathf.SmoothStep(0f, 1f, _progress);
            // 제자리에 나타날 때는 자리를 옮기지 않고 투명도만 바꾼다.
            float y = _rise ? Mathf.Lerp(hiddenY, 0f, eased) : 0f;
            _concealProgress = Mathf.MoveTowards(_concealProgress, Concealed ? 1f : 0f, step);
            float concealed = Mathf.SmoothStep(0f, 1f, _concealProgress);
            Vector2 pos = _shownPos + new Vector2(0f, Mathf.Lerp(y, hiddenY, concealed));
            if (_panel.anchoredPosition != pos) _panel.anchoredPosition = pos;
            // 이름 칸처럼 판 위로 나온 부분이 남지 않게 내리면서 함께 투명해진다.
            float alpha = (_rise ? 1f : eased) * (1f - concealed);
            if (_panelGroup.alpha != alpha) _panelGroup.alpha = alpha;
            // 숨은 패널의 버튼이 눌리지 않게 다 숨으면 레이캐스트를 막지 않는다.
            bool clickable = _progress > 0f && !Concealed;
            if (_panelGroup.blocksRaycasts != clickable) _panelGroup.blocksRaycasts = clickable;
            Color c = _backdrop.color;
            c.a = eased * _backdropAlpha * (1f - concealed);
            if (_backdrop.color != c) _backdrop.color = c;
        }

        /// <summary>
        /// 패널을 보일지 숨길지 정한다. 움직임과 뒤 어둡게 하기는 Update에서 진행한다.
        /// rise는 아래에서 올라오고 내려갈지, 제자리에서 나타나고 사라질지이며, 패널이 다 보이거나 다 숨어 있을 때만 바꾼다.
        /// shown과 rise를 사용하며, _shown과 _rise를 바꾼다.
        /// </summary>
        public void SetShown(bool shown, bool rise = true)
        {
            // 다 보이거나 다 숨은 때는 두 방식의 자리와 투명도가 같아, 바꿔도 패널이 튀지 않는다.
            if (IsLowered || IsRaised) _rise = rise;
            _shown = shown;
        }
    }
}

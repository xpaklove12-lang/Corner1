using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 패널을 화면 아래에서 솟아오르게 하고, 숨길 때는 화면 아래로 내린다. 올라오는 만큼 뒤를 가리는 그림을 어둡게 한다.
    /// 씬에 저장된 자리가 올라온 자리이고, 숨은 자리는 그 자리에서 패널이 화면 밖으로 완전히 나가는 만큼 아래다.
    /// </summary>
    public class RisingPanel : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("올리고 내릴 패널")]
        [SerializeField] private RectTransform _panel;
        [Tooltip("패널이 올라와 있는 동안 뒤를 어둡게 하는 그림. 씬에서는 투명하게 둔다")]
        [SerializeField] private Graphic _backdrop;

        [Header("뒤 어둡게")]
        [Tooltip("패널이 다 올라왔을 때 뒤 그림의 불투명도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _backdropAlpha = 0.45f;

        [Header("움직임")]
        [Tooltip("다 올라오거나 다 내려가는 데 걸리는 시간(초). 게임이 멈춰도 실제 시간으로 움직인다")]
        [SerializeField] private float _riseSeconds = 0.2f;
        [Tooltip("숨었을 때 화면 아래 끝에서 더 내려가 있는 거리(캔버스 단위)")]
        [SerializeField] private float _hiddenMargin = 20f;

        private Vector2 _shownPos;
        private float _progress;
        private bool _shown;

        /// <summary>패널이 다 올라와 있는지. 에디트 모드에서는 늘 올라와 있다.</summary>
        public bool IsRaised => !Application.isPlaying || _progress >= 1f;
        /// <summary>패널이 다 내려가 화면 밖에 있는지. 에디트 모드에서는 늘 아니다.</summary>
        public bool IsLowered => Application.isPlaying && _progress <= 0f;

        void Awake()
        {
            _shownPos = _panel.anchoredPosition;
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
            float y = Mathf.Lerp(hiddenY, 0f, eased);
            Vector2 pos = _shownPos + new Vector2(0f, y);
            if (_panel.anchoredPosition != pos) _panel.anchoredPosition = pos;
            Color c = _backdrop.color;
            c.a = eased * _backdropAlpha;
            if (_backdrop.color != c) _backdrop.color = c;
        }

        /// <summary>
        /// 패널을 올릴지 내릴지 정한다. 움직임과 뒤 어둡게 하기는 Update에서 진행한다.
        /// shown을 사용하며, _shown을 바꾼다.
        /// </summary>
        public void SetShown(bool shown) => _shown = shown;
    }
}

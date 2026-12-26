using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>수사 단말의 작업 영역을 화면 비율에 맞추면서 창과 작업 표시줄을 함께 확대한다.</summary>
    public sealed class DesktopWorkspace : MonoBehaviour
    {
        [Header("작업 영역")]
        [SerializeField] private RectTransform _desktop;
        [Tooltip("빈 곳을 눌러 시작 메뉴를 닫는 투명 단추")]
        [SerializeField] private Button _backgroundButton;
        [SerializeField] private bool _fitToCanvas;
        [Tooltip("아이콘과 가장 큰 창, 작업 표시줄이 함께 들어가는 최소 가로세로 크기")]
        [SerializeField] private Vector2 _minimumSize = new Vector2(1160f, 720f);
        [Tooltip("CRT 유리 가장자리에서 띄울 가로와 세로 여백")]
        [SerializeField] private Vector2 _edgeMargin;
        private bool _fitting;
        private Vector2 _comparisonSize;

        internal Button BackgroundButton => _backgroundButton;

        /// <summary>비교에 필요한 최소 크기 size를 반영해 작업 영역을 맞추고 바탕 화면의 논리 영역을 반환한다. 영벡터면 원래 배율로 돌아간다.</summary>
        internal Rect FitComparison(Vector2 size)
        {
            _comparisonSize = size;
            FitWorkspace();
            return _desktop.rect;
        }

        void OnEnable()
        {
            FitWorkspace();
        }

        void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled) FitWorkspace();
        }

        /// <summary>부모 영역과 최소 크기를 기준으로 바탕 화면의 배율을 정하고 두 축을 화면 끝에 맞춘다.</summary>
        private void FitWorkspace()
        {
            if (!_fitToCanvas || _fitting || !Application.isPlaying) return;
            Vector2 size = ((RectTransform)_desktop.parent).rect.size - _edgeMargin * 2f;
            Vector2 minimum = Vector2.Max(_minimumSize, _comparisonSize);
            float scale = Mathf.Min(size.x / minimum.x, size.y / minimum.y);
            if (scale <= 0f) return;

            _fitting = true;
            _desktop.localScale = new Vector3(scale, scale, 1f);
            _desktop.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x / scale);
            _desktop.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y / scale);
            _fitting = false;
        }

        void OnValidate()
        {
            _edgeMargin = Vector2.Max(Vector2.zero, _edgeMargin);
            _minimumSize = Vector2.Max(Vector2.one, _minimumSize);
        }
    }
}

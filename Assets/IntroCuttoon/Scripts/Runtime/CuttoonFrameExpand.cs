using UnityEngine;

namespace IntroCuttoon
{
    /// <summary>
    /// 칸 테두리를 채울 영역(보통 화면 전체)까지 넓히는 칸 연출.
    /// 칸 화면은 채울 영역 크기에 고정해 두고 칸이 창처럼 넓어지며 더 보여 준다.
    /// 칸 카메라는 칸의 원래 자리가 원래 시야각으로 보이도록 비대칭 시야로 채울 영역 전체를 찍는다.
    /// </summary>
    public class CuttoonFrameExpand : CuttoonEffect
    {
        [Header("대상")]
        [SerializeField] private RectTransform _panel;
        [Tooltip("칸 카메라 그림을 보여 주는 화면. 채울 영역과 같은 크기로 고정된다")]
        [SerializeField] private RectTransform _view;
        [Tooltip("칸 카메라. 시야각은 칸의 원래 자리 세로 기준이다")]
        [SerializeField] private Camera _camera;
        [Tooltip("칸이 넓어져 닿을 영역")]
        [SerializeField] private RectTransform _fillArea;

        [Header("시간")]
        [SerializeField] private float _duration = 0.4f;
        [SerializeField] private AnimationCurve _curve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 2f), new Keyframe(1f, 1f, 0f, 0f));

        private readonly Vector3[] _corners = new Vector3[4];
        private Vector2 _restOffsetMin;
        private Vector2 _restOffsetMax;

        protected override float Duration => _duration;

        void Awake()
        {
            _restOffsetMin = _panel.offsetMin;
            _restOffsetMax = _panel.offsetMax;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            _duration = Mathf.Max(0f, _duration);
        }

        /// <summary>
        /// 진행 정도 t에 맞게 칸 테두리를 원래 자리에서 채울 영역까지 넓힌다.
        /// _panel의 offset을 바꾸고, _view를 채울 영역 자리에 맞추며, _camera의 시야를 다시 계산한다.
        /// </summary>
        protected override void Apply(float t)
        {
            RectTransform parent = (RectTransform)_panel.parent;
            Rect parentRect = parent.rect;
            Vector2 anchorMin = parentRect.min + Vector2.Scale(_panel.anchorMin, parentRect.size);
            Vector2 anchorMax = parentRect.min + Vector2.Scale(_panel.anchorMax, parentRect.size);
            Rect fill = FillRectIn(parent);

            float eased = _curve.Evaluate(t);
            Vector2 offsetMin = Vector2.LerpUnclamped(_restOffsetMin, fill.min - anchorMin, eased);
            Vector2 offsetMax = Vector2.LerpUnclamped(_restOffsetMax, fill.max - anchorMax, eased);
            _panel.offsetMin = offsetMin;
            _panel.offsetMax = offsetMax;

            // 칸 화면은 칸 가운데에 붙여 두고 채울 영역 자리로 밀어, 칸이 나타나며 미끄러질 때도 함께 움직이게 한다.
            Vector2 current = (anchorMin + offsetMin + anchorMax + offsetMax) * 0.5f;
            _view.anchorMin = new Vector2(0.5f, 0.5f);
            _view.anchorMax = new Vector2(0.5f, 0.5f);
            _view.pivot = new Vector2(0.5f, 0.5f);
            _view.sizeDelta = fill.size;
            _view.anchoredPosition = fill.center - current;

            Rect rest = Rect.MinMaxRect(anchorMin.x + _restOffsetMin.x, anchorMin.y + _restOffsetMin.y, anchorMax.x + _restOffsetMax.x, anchorMax.y + _restOffsetMax.y);
            ApplyProjection(rest, fill);
        }

        /// <summary>
        /// _fillArea의 네 모서리를 space 좌표로 옮긴 사각형을 돌려준다.
        /// </summary>
        private Rect FillRectIn(RectTransform space)
        {
            _fillArea.GetWorldCorners(_corners);
            Vector2 min = space.InverseTransformPoint(_corners[0]);
            Vector2 max = space.InverseTransformPoint(_corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// 칸 원래 자리 rest가 _camera 시야각으로 보이도록, 채울 영역 fill 전체를 찍는 비대칭 시야를 _camera에 넣는다.
        /// </summary>
        private void ApplyProjection(Rect rest, Rect fill)
        {
            float near = _camera.nearClipPlane;
            float scale = 2f * near * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / rest.height;
            Vector2 center = rest.center;
            _camera.projectionMatrix = Matrix4x4.Frustum(
                (fill.xMin - center.x) * scale,
                (fill.xMax - center.x) * scale,
                (fill.yMin - center.y) * scale,
                (fill.yMax - center.y) * scale,
                near,
                _camera.farClipPlane);
        }
    }
}

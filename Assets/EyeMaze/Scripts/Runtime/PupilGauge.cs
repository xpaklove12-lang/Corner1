using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 동공 테두리를 따라 위에서 시계 방향으로 차오르는 고리 게이지. 옅은 바탕 고리 위에 찬 만큼 밝은 고리를 긋는다.
    /// </summary>
    public class PupilGauge : MonoBehaviour
    {
        private const int SEGMENTS = 96;
        private const int TRACK_SORTING_ORDER = 6;
        private const int FILL_SORTING_ORDER = 7;

        [Header("연결")]
        [SerializeField] private LineRenderer _track;
        [SerializeField] private LineRenderer _fill;

        [Header("모양")]
        [Tooltip("고리 반지름. 동공 테두리 바로 바깥에 둔다")]
        [SerializeField] private float _radius = 0.95f;
        [SerializeField] private float _width = 0.06f;
        [SerializeField] private Color _trackColor = new Color(1f, 1f, 1f, 0.15f);
        [SerializeField] private Color _fillColor = new Color(0.75f, 0.85f, 1f, 1f);

        private float _amount = -1f;

        void Awake()
        {
            Shapes.SetCircle(_track, _radius, SEGMENTS);
            _track.widthMultiplier = _width;
            Shapes.SetColor(_track, _trackColor);
            _track.sortingOrder = TRACK_SORTING_ORDER;
            _fill.widthMultiplier = _width;
            Shapes.SetColor(_fill, _fillColor);
            _fill.sortingOrder = FILL_SORTING_ORDER;
            SetFill(0f);
        }

        /// <summary>
        /// 고리를 위에서 시계 방향으로 amount만큼 채운다. 값이 그대로면 다시 그리지 않는다.
        /// amount(0~1)와 고리 모양 설정을 사용하며, _fill의 점과 표시를 바꾼다.
        /// </summary>
        public void SetFill(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Approximately(amount, _amount)) return;
            _amount = amount;
            _fill.enabled = amount > 0f;
            if (amount <= 0f) return;
            int count = Mathf.Max(2, Mathf.CeilToInt(SEGMENTS * amount) + 1);
            var points = new Vector3[count];
            for (int k = 0; k < count; k++) points[k] = Shapes.Polar(_radius, 90f - 360f * amount * k / (count - 1));
            Shapes.SetPoints(_fill, points, false);
        }
    }
}

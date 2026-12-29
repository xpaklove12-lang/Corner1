using UnityEngine;

namespace EyeMaze
{
    /// <summary>검색 전의 지도를 제자리에 두고 결과가 도착하면 창 아래로 후보 목록을 펼친다.</summary>
    public sealed class MapWindowLayout : ResponsiveWindowLayout
    {
        private const float TOP = 36f;
        private const float EDGE = 7f;

        [Header("지도")]
        [SerializeField] private RectTransform _viewport;
        [SerializeField] private RectTransform _preview;
        [SerializeField] private RectTransform _smallMap;
        [SerializeField] private MapCandidates _map;
        [SerializeField] private CandidateWindowLayout _candidates;

        [Header("후보 목록 펼치기")]
        [SerializeField, Min(200f)] private float _mapHeight = 329f;
        [SerializeField, Min(1)] private int _visibleRows = 4;
        [SerializeField, Min(0f)] private float _openSeconds = .26f;
        [SerializeField, Min(3)] private int _focusColumns = 5;
        private float _openedAt;
        private float _closedHeight;
        private bool _opening;

        internal bool CandidatesShown => _candidates != null && _candidates.gameObject.activeSelf;

        protected override void OnEnable()
        {
            base.OnEnable();
            _map.RowsChanged += InvalidateLayout;
            Loc.LanguageChanged += InvalidateLayout;
        }

        protected override void OnDisable()
        {
            _opening = false;
            _map.RowsChanged -= InvalidateLayout;
            Loc.LanguageChanged -= InvalidateLayout;
            base.OnDisable();
        }

        void Update()
        {
            if (_opening) InvalidateLayout();
        }

        /// <summary>show가 처음 켜질 때 검색 전 높이를 기억한다. 후보 선택과 최소화 복원으로는 다시 펼치지 않는다.</summary>
        internal void ShowCandidates(bool show)
        {
            if (CandidatesShown == show) return;
            if (show)
            {
                // 같은 프레임에 다시 열어도 이전 결과나 비교 칸의 높이를 지도 높이로 기억하지 않는다.
                _closedHeight = Resizer.ManualHeight ?? _closedHeight;
                _openedAt = Time.unscaledTime;
            }
            _opening = show && isActiveAndEnabled && _openSeconds > 0f;
            Resizer.FollowContentHeight();
            _candidates.gameObject.SetActive(show);
            InvalidateLayout();
        }

        /// <summary>창의 width와 height를 기준으로 지도와 그 아래에 드러난 목록을 배치하고 현재 필요한 창 높이를 반환한다.</summary>
        protected override float Arrange(float width, float height)
        {
            float inner = width - EDGE * 2f;
            float closed = _closedHeight > 0f ? _closedHeight : TOP + _mapHeight + EDGE;
            float desired = closed;
            float mapHeight = height - TOP - EDGE;
            if (CandidatesShown)
            {
                float list = _candidates.MeasureList(inner, _visibleRows);
                float footer = _candidates.MeasureFooter(inner);
                float expanded = Resizer.ContentHeight(closed + EDGE + list + footer);
                // 비교 칸이나 작업 영역이 작을 때에도 최소 한 행과 파견 조작부를 남긴다.
                float room = expanded - TOP - EDGE * 2f - footer;
                mapHeight = Mathf.Min(closed - TOP - EDGE, Mathf.Max(room * .55f, room - 84f));
                // 최대화로 생긴 여분은 지도에 배분해 목록이 다음 행 중간에서 끝나지 않게 한다.
                if (Resizer.Maximized) mapHeight = Mathf.Max(mapHeight, room - list);
                float listTop = mapHeight + EDGE;
                float visible = Mathf.Max(0f, height - TOP - EDGE - listTop);
                SetRect((RectTransform)_candidates.transform, EDGE, TOP, inner, height - TOP - EDGE);
                _candidates.Place(inner, listTop, visible, room - mapHeight, footer);

                if (_opening && (!Resizer.AutoHeight || _openSeconds <= 0f || Time.unscaledTime - _openedAt >= _openSeconds))
                    _opening = false;
                desired = _opening ? Mathf.SmoothStep(closed, expanded, (Time.unscaledTime - _openedAt) / _openSeconds) : expanded;
            }

            SetRect(_viewport, EDGE, TOP, inner, mapHeight);
            if (_preview.gameObject.activeSelf)
            {
                SetRect(_preview, 0f, 0f, inner, mapHeight);
                _smallMap.anchoredPosition = new Vector2(inner, -mapHeight) * .5f;
                _smallMap.localScale = new Vector3(inner / _smallMap.rect.width, mapHeight / _smallMap.rect.height, 1f);
            }
            if (_map.gameObject.activeSelf)
                _map.FitMap(inner, mapHeight, CandidatesShown && _candidates.Focus ? _focusColumns : 0);
            return desired;
        }
    }
}

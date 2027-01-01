using UnityEngine;

namespace EyeMaze
{
    /// <summary>검색 전의 지도를 제자리에 두고 결과가 도착하면 창 아래로 후보 목록을 펼친다.</summary>
    public sealed class MapWindowLayout : ResponsiveWindowLayout
    {
        private const float TOP = 36f;
        private const float EDGE = 7f;
        private const float MIN_MAP_HEIGHT = 200f;

        [Header("지도")]
        [SerializeField] private RectTransform _viewport;
        [SerializeField] private RectTransform _preview;
        [SerializeField] private RectTransform _smallMap;
        [SerializeField] private MapCandidates _map;
        [SerializeField] private CandidateWindowLayout _candidates;

        [Header("후보 목록 펼치기")]
        [SerializeField, Min(MIN_MAP_HEIGHT)] private float _mapHeight = 226f;
        [Tooltip("지도 높이에 대한 후보 목록과 파견 영역의 높이 배수")]
        [SerializeField, Min(1f)] private float _candidateHeightRatio = 2f;
        [Tooltip("작은 비교 칸에서도 핀 번호가 겹치지 않도록 확보할 지도 높이")]
        [SerializeField, Min(0f)] private float _compactMapHeight = 144f;
        [Tooltip("본관 층별 지도가 목록과 파견 영역을 포함한 창에서 차지할 최대 비율")]
        [SerializeField, Range(.35f, .75f)] private float _planShare = .58f;
        [SerializeField, Min(0f)] private float _openSeconds = .26f;
        private float _openedAt;
        private float _closedHeight;
        private bool _opening;

        internal bool CandidatesShown => _candidates != null && _candidates.gameObject.activeSelf;
        // 목록이 다 펼쳐진 뒤에만 파견 영역을 포함한 창의 최소 높이를 적용한다.
        internal override float? MinimumHeight => CandidatesShown && !_opening ? null : TOP + MIN_MAP_HEIGHT + EDGE;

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
            // 펼칠 공간을 미리 계산해 검색 전후에 같은 크기의 지도를 유지한다.
            float preferred = _closedHeight > 0f ? _closedHeight - TOP - EDGE : _mapHeight;
            float parts = 1f + _candidateHeightRatio;
            float expanded = Resizer.ContentHeight(TOP + EDGE * 2f + preferred * parts);
            float body = expanded - TOP - EDGE * 2f;
            float mapShare = Mathf.Floor(body / parts);
            if (_map.IsFloorPlan)
            {
                float natural = inner * FacilityOverlay.HEIGHT / FacilityOverlay.WIDTH;
                mapShare = _map.Overview
                    ? Mathf.Min(natural + FacilityAtlas.NAV_HEIGHT + FacilityAtlas.INFO_HEIGHT, body)
                    : Mathf.Min(natural + FacilityAtlas.NAV_HEIGHT + (CandidatesShown ? MapCandidates.PLAN_STRIP : 0f),
                        body * _planShare + FacilityAtlas.NAV_HEIGHT);
            }
            float closed = TOP + mapShare + EDGE;
            float desired = closed;
            float mapHeight = height - TOP - EDGE;
            if (CandidatesShown)
            {
                float firstRow = _candidates.MeasureList(inner, 1);
                float footer = _candidates.MeasureFooter(inner);
                // 작은 비교 칸에서는 핀 번호와 첫 행을 우선하고 남은 공간이 좁아도 목록을 스크롤할 수 있게 한다.
                float room = body - footer;
                float minimum = Mathf.Min(_compactMapHeight, room * .65f);
                mapHeight = Mathf.Max(minimum, Mathf.Min(mapShare, room - firstRow));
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
                _map.FitMap(inner, mapHeight);
            return desired;
        }
    }
}

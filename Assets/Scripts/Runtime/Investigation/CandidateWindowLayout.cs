using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>수색 후보 창의 너비에 따라 표와 세로 목록을 전환하고 출동 정보와 단추를 목록 아래에 둔다.</summary>
    public sealed class CandidateWindowLayout : ResponsiveWindowLayout
    {
        [Header("후보 창")]
        [SerializeField] private RectTransform _content;
        [SerializeField] private RectTransform _body;
        [SerializeField] private RectTransform _paper;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _notes;
        [SerializeField] private RectTransform _progress;
        [SerializeField] private RectTransform _fill;

        [Header("시설 목록")]
        [SerializeField] private MapCandidates _map;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private RectTransform _listPaper;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private RectTransform _headingBack;
        [SerializeField] private TMP_Text _crowded;
        [SerializeField, Min(632f)] private float _tableWidth = 632f;

        [Header("출동")]
        [SerializeField] private RectTransform _footer;
        [SerializeField] private TMP_Text _summary;
        [SerializeField] private RectTransform _confirm;
        [SerializeField] private TMP_Text _confirmText;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_map != null) _map.RowsChanged += InvalidateLayout;
        }

        protected override void OnDisable()
        {
            if (_map != null) _map.RowsChanged -= InvalidateLayout;
            base.OnDisable();
        }

        /// <summary>창의 width와 height에서 출동 칸을 먼저 확보하고 나머지를 목록에 배정한 뒤 전체 필요 높이를 반환한다.</summary>
        protected override float Arrange(float width, float height)
        {
            float top = -_content.anchoredPosition.y;
            float inner = width - 14f;
            bool listed = _panel.gameObject.activeSelf && _scroll.gameObject.activeSelf;
            bool stacked = width < _tableWidth;
            float footer = ArrangeFooter(inner, stacked);
            float body = height - top - footer - 10f;
            SetRect(_content, 0f, top, width, height - top);
            SetRect(_footer, 7f, body + 4f, inner, footer);
            SetRect(_body, 7f, 4f, inner, body);
            SetRect(_paper, 2f, 2f, inner - 4f, body - 4f);

            // 좁은 목록은 각 행에서 항목을 구분하므로 고정된 열 위치를 쓰는 제목은 숨긴다.
            bool showHeader = !listed || !stacked;
            _heading.enabled = showHeader;
            _headingBack.gameObject.SetActive(showHeader);
            float header = showHeader ? Mathf.Max(42f, Measure(_heading, inner - 18f) + 8f) : 0f;
            SetRect(_heading.rectTransform, 8f, 0f, inner - 18f, header);
            SetRect(_headingBack, 0f, -header - 3f, inner - 12f, header - 4f);
            float area = body - header - 2f;
            SetRect(_panel, 1f, header, inner - 2f, area);
            SetRect(_listPaper, 2f, 2f, inner - 6f, area - 4f);
            SetRect(_crowded.rectTransform, 12f, 0f, inner - 26f, area);
            SetRect((RectTransform)_scroll.transform, 5f, 5f, inner - 12f, area - 10f);

            float textWidth = inner - 32f;
            SetRect(_progress, 16f, header + 8f, textWidth, 21f);
            SetRect(_fill, 3f, 3f, textWidth - 6f, 15f);
            float noteTop = header + (_progress.gameObject.activeSelf ? 38f : 8f);
            SetRect(_notes.rectTransform, 16f, noteTop, textWidth, body - noteTop - 8f);
            float desired = noteTop + Measure(_notes, textWidth) + 8f;
            if (listed && _map != null)
            {
                float rowWidth = inner - 12f - ((RectTransform)_scroll.verticalScrollbar.transform).rect.width;
                desired = header + 12f + _map.ArrangeRows(rowWidth, stacked);
            }
            else if (_panel.gameObject.activeSelf)
                desired = header + Measure(_crowded, inner - 26f) + 16f;

            return top + Mathf.Max(160f, desired) + footer + 10f;
        }

        /// <summary>가용 너비 width와 세로 배치 여부 stacked에 맞춰 출동 정보와 확인 단추를 놓고 하단 높이를 반환한다.</summary>
        private float ArrangeFooter(float width, bool stacked)
        {
            float buttonWidth = stacked ? width - 16f : 234f;
            float buttonHeight = Mathf.Max(48f, Measure(_confirmText, buttonWidth - 16f) + 12f);
            float summaryWidth = stacked ? width - 16f : width - buttonWidth - 24f;
            float summaryHeight = Measure(_summary, summaryWidth);
            float height = stacked ? summaryHeight + buttonHeight + 18f : Mathf.Max(78f, Mathf.Max(summaryHeight, buttonHeight) + 12f);
            SetRect(_summary.rectTransform, 8f, 6f, summaryWidth, stacked ? summaryHeight : height - 12f);
            SetRect(_confirm, width - buttonWidth - 8f, stacked ? summaryHeight + 12f : (height - buttonHeight) * 0.5f,
                buttonWidth, buttonHeight);
            return height;
        }

        /// <summary>시설 이름 name과 작업 record, 근무 정보 state를 width 안에서 stacked에 따라 배치하고 실제 행 높이를 반환한다.</summary>
        internal static float ArrangeRow(RectTransform row, TMP_Text name, TMP_Text record, TMP_Text state,
            float width, bool stacked, float minimum)
        {
            float height;
            if (stacked)
            {
                float textWidth = width - 20f;
                float nameHeight = Measure(name, textWidth);
                float workHeight = Measure(record, textWidth);
                float stateHeight = Measure(state, textWidth);
                SetRect(name.rectTransform, 10f, 7f, textWidth, nameHeight);
                SetRect(record.rectTransform, 10f, nameHeight + 11f, textWidth, workHeight);
                SetRect(state.rectTransform, 10f, nameHeight + workHeight + 15f, textWidth, stateHeight);
                height = nameHeight + workHeight + stateHeight + 22f;
            }
            else
            {
                // 기본 폭에서 확보한 글자 간격을 지키고 추가 폭은 열 제목 비율에 맞춰 나눈다.
                float extra = Mathf.Max(0f, width - 582f);
                float workLeft = 221f + Mathf.Round(extra * .37f);
                float stateLeft = 401f + Mathf.Round(extra * .67f);
                float nameWidth = workLeft - 15f;
                float workWidth = stateLeft - workLeft - 3f;
                float stateWidth = width - stateLeft;
                float textHeight = Mathf.Max(Measure(name, nameWidth), Measure(record, workWidth));
                height = Mathf.Max(minimum, Mathf.Max(textHeight, Measure(state, stateWidth)) + 2f);
                SetRect(name.rectTransform, 10f, 1f, nameWidth, height - 2f);
                SetRect(record.rectTransform, workLeft, 1f, workWidth, height - 2f);
                SetRect(state.rectTransform, stateLeft, 1f, stateWidth, height - 2f);
            }
            row.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            return height;
        }

        /// <summary>label 문구가 주어진 width에서 줄바꿈되는 높이를 올림해 반환한다.</summary>
        private static float Measure(TMP_Text label, float width) =>
            Mathf.Ceil(label.GetPreferredValues(label.text, width, Mathf.Infinity).y);
    }
}

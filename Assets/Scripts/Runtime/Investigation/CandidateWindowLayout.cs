using UnityEngine;

using UnityEngine.UI;

using TMPro;

using static EyeMaze.ResponsiveWindowLayout;

namespace EyeMaze
{
    /// <summary>지도 바로 아래의 후보 목록과 하단 파견 영역을 배치한다.</summary>
    public sealed class CandidateWindowLayout : MonoBehaviour
    {
        private const float BORDER = 3f;
        private const float TWO_ROW_WIDTH = 600f;

        [Header("시설 목록")]
        [SerializeField] private RectTransform _content;
        [SerializeField] private RectTransform _body;
        [SerializeField] private RectTransform _paper;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private RectTransform _listPaper;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private MapCandidates _map;

        [Header("출동")]
        [SerializeField] private RectTransform _footer;
        [SerializeField] private TMP_Text _summary;
        [SerializeField] private RectTransform _confirm;
        [SerializeField] private TMP_Text _confirmText;

        /// <summary>목록 너비 width에서 모든 행의 높이를 맞추고 처음 visibleRows개를 표시할 높이를 반환한다.</summary>
        internal float MeasureList(float width, int visibleRows)
        {
            float rowWidth = width - BORDER * 2f + _scroll.viewport.sizeDelta.x;
            return BORDER * 2f + _map.ArrangeRows(rowWidth, visibleRows);
        }

        /// <summary>창의 안쪽 폭 width를 기준으로 출동 정보와 파견 단추를 놓고 둘이 차지할 높이를 반환한다.</summary>
        internal float MeasureFooter(float width)
        {
            bool narrow = width < TWO_ROW_WIDTH;
            float buttonWidth = narrow ? width - 16f : 234f;
            float buttonHeight = Mathf.Max(44f, Measure(_confirmText, buttonWidth - 16f) + 12f);
            float summaryWidth = narrow ? width - 16f : width - buttonWidth - 24f;
            float summaryHeight = Mathf.Max(24f, Measure(_summary, summaryWidth));
            float used = narrow ? summaryHeight + buttonHeight + 18f : Mathf.Max(summaryHeight, buttonHeight) + 12f;
            SetRect(_summary.rectTransform, 8f, 6f, summaryWidth, narrow ? summaryHeight : used - 12f);
            SetRect(_confirm, width - buttonWidth - 8f, used - buttonHeight - 6f, buttonWidth, buttonHeight);
            return used;
        }

        /// <summary>목록을 width, top, listHeight에 맞추고 footer만큼 아래 조작부를 확보한다. 펼칠 때는 visible만큼만 노출한다.</summary>
        internal void Place(float width, float top, float visible, float listHeight, float footer)
        {
            // 마스크 높이만 바꿔 첫 행부터 드러나게 하고, 펼치는 동안에도 목록의 스크롤 범위는 고정한다.
            SetRect(_content, 0f, top, width, visible);
            SetRect(_body, 0f, 0f, width, listHeight);
            SetRect(_paper, 0f, 0f, width, listHeight);
            SetRect(_panel, 0f, 0f, width, listHeight);
            SetRect(_listPaper, 0f, 0f, width, listHeight);
            SetRect((RectTransform)_scroll.transform, BORDER, BORDER, width - BORDER * 2f, listHeight - BORDER * 2f);
            SetRect(_footer, 0f, listHeight, width, footer);
            _map.RevealSelection();
        }

        /// <summary>width에서 후보의 이름 name과 작업 record 옆에 근무 및 인원 state를 정렬하고 행 높이를 반환한다.</summary>
        internal static float ArrangeRow(RectTransform row, TMP_Text name, TMP_Text record, TMP_Text state,
            float width, float minimum, bool floorPlan)
        {
            if (floorPlan && width >= TWO_ROW_WIDTH)
            {
                float nameWidth = Mathf.Max(186f, Mathf.Min(width * .41f, name.preferredWidth + 8f));
                float statusWidth = state.text.Length == 0 ? 0f : Mathf.Min(width * .2f, state.preferredWidth + 10f);
                float recordWidth = width - nameWidth - statusWidth - 32f;
                float line = Mathf.Max(minimum, Mathf.Max(Measure(name, nameWidth), Measure(record, recordWidth)) + 12f);
                if (statusWidth > 0) line = Mathf.Max(line, Measure(state, statusWidth) + 12f);
                SetRect(name.rectTransform, 10f, 6f, nameWidth, line - 12f);
                SetRect(record.rectTransform, nameWidth + 20f, 6f, recordWidth, line - 12f);
                SetRect(state.rectTransform, width - statusWidth - 6f, 6f, statusWidth, line - 12f);
                row.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, line);
                return line;
            }
            float right = Mathf.Clamp(width * .27f, 94f, 170f);
            float text = width - right - 30f;
            float first = Measure(name, text);
            float second = Measure(record, text);
            float height = Mathf.Max(minimum, Mathf.Max(first + second + 4f, Measure(state, right)) + 16f);
            SetRect(name.rectTransform, 10f, 8f, text, first);
            SetRect(record.rectTransform, 10f, first + 12f, text, second);
            SetRect(state.rectTransform, width - right - 10f, 3f, right, height - 6f);
            row.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            return height;
        }

        /// <summary>label의 문구를 width에서 줄바꿈하는 데 필요한 높이를 반환한다.</summary>
        private static float Measure(TMP_Text label, float width) =>
            Mathf.Ceil(label.GetPreferredValues(label.text, width, Mathf.Infinity).y);
    }
}

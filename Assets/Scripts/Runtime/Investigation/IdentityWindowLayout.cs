using System;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>실종자 조회 창의 폭에 맞춰 필터, 명단, 기록을 배치하고 판정 단추는 스크롤 밖에 둔다.</summary>
    public sealed class IdentityWindowLayout : ResponsiveWindowLayout
    {
        private const float LABEL_WIDTH = 90f;
        private const float CHOICE_LEFT = 18f + LABEL_WIDTH + 6f;
        // 신고 기록의 항목 이름 한 줄 간격
        private const float ROW_HEIGHT = 28f;

        [Header("창")]
        [SerializeField] private IdentityWindow _window;
        [SerializeField] private CrtScrollRect _scroll;
        [SerializeField, Min(606f)] private float _tableWidth = 606f;

        [Header("검색 조건")]
        [SerializeField] private RectTransform _filterPaper;
        [SerializeField] private RectTransform[] _filterLabels;
        [SerializeField] private RectTransform[] _gender;
        [SerializeField] private RectTransform[] _hands;
        [SerializeField] private RectTransform[] _ages;
        [SerializeField] private RectTransform[] _features;
        [SerializeField] private RectTransform[] _jobs;
        [SerializeField] private RectTransform _jobButton;
        [SerializeField] private TMP_Text _jobNotice;

        [Header("명단")]
        [SerializeField] private RectTransform _columnPaper;
        [SerializeField] private TMP_Text _columns;
        [SerializeField] private RectTransform[] _rows;
        [SerializeField] private TMP_Text[] _rowLabels;
        [SerializeField] private RectTransform _scrollbar;
        [SerializeField] private TMP_Text _notice;
        [SerializeField] private RectTransform _line;

        [Header("신고 기록")]
        [SerializeField] private RectTransform _reportPaper;
        [SerializeField] private RectTransform _icon;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private RectTransform _divider;
        [SerializeField] private TMP_Text _labels;
        [SerializeField] private TMP_Text[] _details;

        [Header("판정")]
        [SerializeField] private RectTransform _footerLine;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private RectTransform _reset;
        [SerializeField] private RectTransform _search;
        [SerializeField] private RectTransform _exclude;
        [SerializeField] private RectTransform _submit;
        [SerializeField] private RectTransform _deceased;
        private bool _revealReport;

        /// <summary>사람을 선택한 뒤 길어진 신고 기록이 보이도록 다음 배치에서 본문 끝으로 이동한다.</summary>
        internal void RevealReport()
        {
            _revealReport = true;
            InvalidateLayout();
        }

        /// <summary>창의 width와 height 안에 고정 영역과 본문을 배치하고 본문 전체를 볼 수 있는 창 높이를 반환한다.</summary>
        protected override float Arrange(float width, float height)
        {
            bool stacked = width < _tableWidth;
            _window.SetStacked(stacked);
            float inner = width - 30f;
            float top = ArrangeFilters(inner, stacked);
            top = ArrangeRoster(inner, top, stacked);
            float body = ArrangeReport(inner, top, stacked);
            float footer = ArrangeFooter(width, height);
            float available = Mathf.Max(1f, height - 36f - footer);
            float range = Mathf.Max(0f, body - available);
            float offset = _revealReport ? range : Mathf.Clamp(_scroll.content.anchoredPosition.y, 0f, range);
            _revealReport = false;
            SetRect(_scroll.viewport, 6f, 36f, width - 12f, available);
            SetRect(_scroll.content, 0f, -offset, width - 12f, body);
            _scroll.enabled = range > 0f;
            return 36f + body + footer;
        }

        /// <summary>검색 영역의 width와 stacked 여부에 따라 필터를 배치하고 다음 영역의 시작점을 반환한다.</summary>
        private float ArrangeFilters(float width, bool stacked)
        {
            float space = width + 1f - CHOICE_LEFT;
            float top = 18f;
            // 넓은 창에서는 두 값만 있는 성별과 주 사용 손을 한 줄에 놓는다.
            float half = stacked ? space : (space - CHOICE_LEFT) * .5f;
            float second = stacked ? 0f : CHOICE_LEFT + half;
            SetRect(_filterLabels[0], 18f, top, LABEL_WIDTH, 32f);
            float next = PlaceChoices(_gender, CHOICE_LEFT, top, half, 2);
            if (stacked) top = next;
            SetRect(_filterLabels[1], 18f + second, top, LABEL_WIDTH, 32f);
            top = PlaceChoices(_hands, CHOICE_LEFT + second, top, half, 2);
            SetRect(_filterLabels[2], 18f, top, LABEL_WIDTH, 32f);
            top = PlaceChoices(_ages, CHOICE_LEFT, top, space, stacked ? 2 : 4);
            SetRect(_filterLabels[3], 18f, top, LABEL_WIDTH, 32f);
            top = PlaceChoices(_features, CHOICE_LEFT, top, space, stacked ? 2 : 3);
            SetRect(_filterLabels[4], 18f, top, LABEL_WIDTH, 32f);
            SetRect(_jobButton, CHOICE_LEFT, top, 147f, 32f);
            float notice = TextHeight(_jobNotice, space, 32f);
            SetRect(_jobNotice.rectTransform, CHOICE_LEFT, top, space, notice);
            top = _jobs[0].gameObject.activeSelf ? PlaceChoices(_jobs, CHOICE_LEFT, top, space, stacked ? 2 : 3) : top + notice + 6f;
            SetRect(_filterPaper, 9f, 10f, width, top - 8f);
            return top + 10f;
        }

        /// <summary>보이는 choices를 left와 top에서 시작해 width 안에 columns개씩 놓고 다음 조건의 시작점을 반환한다.</summary>
        private static float PlaceChoices(RectTransform[] choices, float left, float top, float width, int columns)
        {
            float step = (width + 6f) / columns;
            int count = 0;
            foreach (RectTransform choice in choices)
            {
                if (!choice.gameObject.activeSelf) continue;
                SetRect(choice, left + count % columns * step, top + count / columns * 38f, step - 6f, 32f);
                count++;
            }
            return top + Mathf.CeilToInt((float)count / columns) * 38f;
        }

        /// <summary>width와 top을 기준으로 stacked 명단의 줄바꿈 높이를 반영하고 신고 기록 시작점을 반환한다.</summary>
        private float ArrangeRoster(float width, float top, bool stacked)
        {
            // 열 위치의 백분율은 현재 글 영역을 기준으로 하므로 줄 수를 재기 전에 새 폭을 적용한다.
            _columns.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width - 36f);
            float head = TextHeight(_columns, width - 36f, 33f);
            SetRect(_columnPaper, 9f, top, width, head);
            SetRect(_columns.rectTransform, 16f, top, width - 36f, head);
            top += head;
            float start = top;
            float rowWidth = width - 22f;
            for (int i = 0; i < _rows.Length; i++)
            {
                if (!_rows[i].gameObject.activeSelf) continue;
                _rows[i].SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rowWidth);
                float height = TextHeight(_rowLabels[i], rowWidth - 14f, stacked ? 58f : 42f);
                SetRect(_rows[i], 9f, top, rowWidth, height);
                top += height;
            }
            if (top == start) top += TextHeight(_notice, width - 28f, 100f);
            SetRect(_notice.rectTransform, 23f, start, width - 28f, top - start);
            SetRect(_scrollbar, width - 11f, start, 20f, top - start);
            SetRect(_line, 9f, top, width, 1f);
            return top + 10f;
        }

        /// <summary>신고 기록을 width 안에 top부터 놓고 stacked에서는 항목을 본문에 포함해 전체 높이를 반환한다.</summary>
        private float ArrangeReport(float width, float top, bool stacked)
        {
            float start = top;
            float head = TextHeight(_heading, width - 60f, 40f);
            SetRect(_icon, 20f, top + (head - 25f) * 0.5f, 25f, 25f);
            SetRect(_heading.rectTransform, 54f, top, width - 60f, head);
            top += head;
            SetRect(_divider, 20f, top, width - 22f, 1f);
            top += 8f;
            float labelWidth = Mathf.Max(104f, Mathf.Ceil(_labels.preferredWidth));
            float first = top;
            float inset = stacked || string.IsNullOrEmpty(_labels.text) ? 12f : 11f + labelWidth + 10f;
            float textWidth = width - inset - 10f;
            // 지난 배치에서 넣은 빈 줄은 빼고 다시 센다.
            string[] names = _labels.text.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < _details.Length; i++)
            {
                TMP_Text value = _details[i];
                if (string.IsNullOrEmpty(value.text)) continue;
                float height = TextHeight(value, textWidth, ROW_HEIGHT);
                if (i < names.Length - 1)
                {
                    // 값이 여러 줄이면 이름에도 빈 줄을 넣어 다음 항목이 같은 높이에서 시작하게 한다.
                    int lines = Mathf.CeilToInt(height / ROW_HEIGHT);
                    height = lines * ROW_HEIGHT;
                    names[i] += new string('\n', lines - 1);
                }
                SetRect(value.rectTransform, 9f + inset, top, textWidth, height);
                top += height;
            }
            if (_labels.text.Length > 0) _labels.text = string.Join("\n", names);
            // 칸이 줄 수보다 낮으면 글자가 자동으로 작아지므로 값의 전체 높이만큼 늘린다.
            SetRect(_labels.rectTransform, 20f, first, labelWidth, Mathf.Max(names.Length * ROW_HEIGHT, top - first));
            top += 8f;
            SetRect(_reportPaper, 9f, start, width, top - start);
            return top + 7f;
        }

        /// <summary>현재 width와 height에 맞춰 단추와 판정 안내를 창 아래에 고정하고 필요한 높이를 반환한다.</summary>
        private float ArrangeFooter(float width, float height)
        {
            float status = TextHeight(_status, width - 20f, 30f);
            // 사망자 기록 단추는 신고 기록과 판정 안내 사이에 한 줄을 더 쓴다.
            float option = _deceased.gameObject.activeSelf ? 38f : 0f;
            float top = height - 53f;
            SetRect(_footerLine, 10f, top - status - option - 4f, width - 20f, 1f);
            SetRect(_deceased, 9f, top - status - option + 1f, Mathf.Min(width - 18f, 260f), 32f);
            SetRect(_status.rectTransform, 10f, top - status - 3f, width - 20f, status);
            SetRect(_reset, 9f, top, 76f, 43f);
            SetRect(_search, 90f, top, 76f, 43f);
            SetRect(_exclude, 171f, top, 121f, 43f);
            SetRect(_submit, width - 165f, top, 156f, 43f);
            return status + option + 60f;
        }

        /// <summary>주어진 width에 label을 줄바꿈했을 때의 높이를 minimum 이상으로 반환한다.</summary>
        private static float TextHeight(TMP_Text label, float width, float minimum) =>
            Mathf.Max(minimum, Mathf.Ceil(label.GetPreferredValues(label.text, width, Mathf.Infinity).y) + 4f);
    }
}

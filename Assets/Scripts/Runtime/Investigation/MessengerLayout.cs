using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>메신저 창 너비에 따라 연락처를 옆 목록이나 위쪽 탭으로 배치하고 답장과 출동 보고 자리를 남긴다.</summary>
    public sealed class MessengerLayout : ResponsiveWindowLayout
    {
        private const float TITLE_HEIGHT = 36f;
        private const float EDGE = 7f;

        [Serializable]
        private sealed class Contact
        {
            [SerializeField] private RectTransform _row;
            [SerializeField] private TMP_Text _name;

            internal bool Visible => _row.gameObject.activeSelf;

            /// <summary>탭의 너비 width에서 이름과 안 읽은 수가 차지하는 높이를 반환한다.</summary>
            internal float TabHeight(float width) =>
                Mathf.Ceil(_name.GetPreferredValues(_name.text, width - 8f, Mathf.Infinity).y) + 10f;

            /// <summary>compact와 탭의 위치 left, 크기 width, height에 따라 연락처 이름과 선택 영역을 정렬한다.</summary>
            internal void Arrange(bool compact, float left, float width, float height)
            {
                if (compact)
                {
                    SetRect(_row, left, 0f, width, height);
                    SetRect(_name.rectTransform, 4f, 0f, width - 8f, height);
                    _name.alignment = TextAlignmentOptions.Center;
                }
                else
                {
                    _row.sizeDelta = new Vector2(width, height);
                    SetRect(_name.rectTransform, 49f, 2f, width - 50f, 24f);
                    _name.alignment = TextAlignmentOptions.Left;
                }
            }
        }

        [Header("연락처")]
        [SerializeField, Min(1f)] private float _sidebarThreshold = 740f;
        [SerializeField, Min(1f)] private float _sidebarWidth = 245f;
        [SerializeField, Min(1f)] private float _rowHeight = 78f;
        [SerializeField] private RectTransform _sidebar;
        [SerializeField] private ScrollRect _contacts;
        [SerializeField] private VerticalLayoutGroup _list;
        [SerializeField] private ContentSizeFitter _fitter;
        [SerializeField] private Contact[] _people;
        [SerializeField] private GameObject[] _sidebarOnly;

        [Header("본문과 답장")]
        [SerializeField] private RectTransform _conversation;
        [SerializeField] private CaseChatLog _log;
        [SerializeField] private TMP_InputField _draft;
        [SerializeField] private TMP_Text _send;

        [Header("출동 보고")]
        [SerializeField] private RectTransform _report;
        [SerializeField] private RectTransform _reportHeader;
        [SerializeField] private RectTransform _reportIcon;
        [SerializeField] private RectTransform _reportCaption;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private TMP_Text _reply;
        [SerializeField] private RectTransform _field;
        [SerializeField] private RectTransform _paper;
        [SerializeField] private RectTransform _confirm;
        [SerializeField] private RectTransform _reconsider;

        /// <summary>창 크기 width, height에 맞춰 본문과 조작부를 배치하고 전체 대화가 들어가는 창 높이를 반환한다.</summary>
        protected override float Arrange(float width, float height)
        {
            bool reporting = _report.parent.gameObject.activeSelf;
            bool compact = width < _sidebarThreshold || height < 340f;
            bool hideTabs = reporting && compact;
            _sidebar.gameObject.SetActive(!hideTabs);
            float inner = width - EDGE * 2f;
            float top = TITLE_HEIGHT;
            float left = EDGE;
            if (!hideTabs)
            {
                float tabs = ArrangeContacts(compact, inner, height - top - EDGE);
                if (compact) top += tabs + EDGE;
                else left += _sidebarWidth + EDGE;
            }

            float bodyWidth = width - left - EDGE;
            float bodyHeight = height - top - EDGE;
            SetRect(_conversation, left, top, bodyWidth, bodyHeight);
            float footer = reporting ? ArrangeReport(left, bodyWidth, height) : ArrangeReply(bodyWidth, bodyHeight);
            float needed = _log.FitArea(footer) + top + EDGE;
            return compact ? needed : Mathf.Max(needed, TITLE_HEIGHT + 227f + _rowHeight * _people.Length + EDGE);
        }

        /// <summary>연락처를 compact이면 폭 width의 탭으로 바꾸고 아니면 높이 height의 세로 목록으로 복원한다. 탭 높이를 반환한다.</summary>
        private float ArrangeContacts(bool compact, float width, float height)
        {
            foreach (GameObject item in _sidebarOnly) item.SetActive(!compact);
            _list.enabled = _fitter.enabled = !compact;
            _contacts.vertical = !compact;
            if (!compact)
            {
                SetRect(_sidebar, EDGE, TITLE_HEIGHT, _sidebarWidth, height);
                SetRect(_contacts.viewport, 2f, 115f, _sidebarWidth - 4f, height - 227f);
                foreach (Contact person in _people) person.Arrange(false, 0f, _sidebarWidth - EDGE, _rowHeight);
                return 0f;
            }

            int count = 0;
            foreach (Contact person in _people)
                if (person.Visible) count++;
            float tabWidth = (width - 6f) / Mathf.Max(1, count);
            float tabHeight = 36f;
            foreach (Contact person in _people)
                if (person.Visible) tabHeight = Mathf.Max(tabHeight, person.TabHeight(tabWidth));

            SetRect(_sidebar, EDGE, TITLE_HEIGHT, width, tabHeight + 6f);
            SetRect(_contacts.viewport, 3f, 3f, width - 6f, tabHeight);
            _contacts.content.anchoredPosition = Vector2.zero;
            _contacts.content.sizeDelta = new Vector2(0f, tabHeight);
            float x = 0f;
            foreach (Contact person in _people)
            {
                if (!person.Visible) continue;
                person.Arrange(true, x, tabWidth, tabHeight);
                x += tabWidth;
            }
            return tabHeight + 6f;
        }

        /// <summary>대화 폭 width와 높이 height에서 답장 길이만큼 입력란과 전송 단추를 늘리고 남겨 둘 높이를 반환한다.</summary>
        private float ArrangeReply(float width, float height)
        {
            if (!_draft.gameObject.activeSelf) return 3f;
            float button = Mathf.Max(76f, Mathf.Ceil(_send.preferredWidth) + 18f);
            float field = width - button - 30f;
            float lines = _draft.textComponent.GetPreferredValues(_draft.text, field - 25f, Mathf.Infinity).y;
            float row = Mathf.Max(48f, Mathf.Ceil(lines) + 20f);
            float y = height - row - 12f;
            SetRect((RectTransform)_draft.transform, EDGE, y, field, row);
            SetRect((RectTransform)_send.transform.parent, field + 14f, y, button, row);
            return row + 20f;
        }

        /// <summary>출동 보고를 본문 시작점 left와 폭 width에 맞춰 창 높이 height의 아래에 놓고 확보한 높이를 반환한다.</summary>
        private float ArrangeReport(float left, float width, float height)
        {
            float panel = width - 20f;
            bool compact = panel < 560f;
            _reportIcon.gameObject.SetActive(!compact);
            _reportCaption.gameObject.SetActive(!compact);
            float start = compact ? 8f : 62f;
            float statusWidth = panel - start - (_reconsider.gameObject.activeSelf ? 152f : 8f);
            float field = panel - 135f;
            float row = Mathf.Max(54f, Mathf.Ceil(_reply.GetPreferredValues(_reply.text, field - 20f, Mathf.Infinity).y) + 12f);
            float header = Mathf.Max(86f, Mathf.Ceil(_status.GetPreferredValues(_status.text, statusWidth, Mathf.Infinity).y) + (compact ? 12f : 38f));
            float total = header + row + 20f;
            SetRect(_report, left + 9f, height - total - 12f, panel, total);
            SetRect(_reportHeader, 0f, 0f, panel, header);
            SetRect(_status.rectTransform, start, 4f, statusWidth, header - (compact ? 8f : 36f));
            SetRect(_reportCaption, start, header - 32f, statusWidth, 28f);
            SetRect(_reconsider, panel - 142f, (header - 54f) * .5f, 142f, 54f);
            SetRect(_field, 0f, header + 10f, field, row);
            SetRect(_paper, 2f, header + 12f, field - 4f, row - 4f);
            SetRect(_reply.rectTransform, 10f, header + 10f, field - 20f, row);
            SetRect(_confirm, panel - 125f, header + 10f + (row - 54f) * .5f, 125f, 54f);
            return total + 10f;
        }
    }
}

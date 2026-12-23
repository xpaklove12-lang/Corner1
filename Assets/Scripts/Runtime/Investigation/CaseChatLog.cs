using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>인계와 내부망 대화의 발신자 표시, 스크롤 위치와 읽지 않은 메시지를 관리한다.</summary>
    public sealed class CaseChatLog : MonoBehaviour
    {
        [Header("대화 기록")]
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Button _older;
        [SerializeField] private Button _latest;
        [SerializeField] private TMP_Text _label;
        private int _unread;

        private float Bottom => Mathf.Max(0f, _scroll.content.rect.height - _scroll.viewport.rect.height);
        private bool AtEnd => _scroll.content.anchoredPosition.y >= Bottom - 1f;

        void Awake()
        {
            _scroll.onValueChanged.AddListener(_ => RefreshButtons());
            _latest.onClick.AddListener(Latest);
        }

        /// <summary>상대 이름 sender와 수신한 line을 받아 파란 발신자가 붙은 대화 한 줄을 반환한다.</summary>
        internal static string Incoming(string sender, string line) => $"<color=#143F9B>{sender} ></color>  {line}";

        /// <summary>답장 line의 입력 문자를 그대로 보존하고 초록색 발신자가 붙은 대화 한 줄을 반환한다.</summary>
        internal static string Outgoing(string line) =>
            $"<color=#00643F>{Strings.Get("case.me")}</color>  {line.Replace("<", "<\u200B")}";

        /// <summary>대화 lines와 첨부 높이 footer로 본문을 갱신한다. 새 대화 reset 또는 맨 아래에서만 최신 줄로 이동한다.</summary>
        internal void Show(List<string> lines, bool reset = false, float footer = 0f)
        {
            bool follow = reset || AtEnd;
            _text.text = string.Join("\n", lines);
            float height = Mathf.Ceil(_text.preferredHeight) + footer;
            _scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            if (follow) Latest();
            else
            {
                _unread++;
                RefreshButtons();
            }
        }

        /// <summary>보이는 대화 높이만큼 위로 이동해 이전 내용을 보여 준다.</summary>
        internal void Previous() => MoveTo(_scroll.content.anchoredPosition.y - _scroll.viewport.rect.height);

        /// <summary>마지막 메시지로 이동하고 새 메시지 표시를 지운다.</summary>
        internal void Latest() => MoveTo(Bottom);

        /// <summary>본문 위쪽에서부터의 거리 y를 스크롤 범위에 맞추고 이동 단추를 갱신한다.</summary>
        private void MoveTo(float y)
        {
            _scroll.StopMovement();
            _scroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(y, 0f, Bottom));
            RefreshButtons();
        }

        /// <summary>본문 위치에 맞춰 이전과 최신 이동을 표시하고 끝까지 읽으면 새 메시지 수를 지운다.</summary>
        private void RefreshButtons()
        {
            _older.interactable = _scroll.content.anchoredPosition.y > 1f;
            if (AtEnd) _unread = 0;
            _latest.gameObject.SetActive(!AtEnd);
            _label.text = _unread > 0 ? string.Format(Strings.Get("case.unreadChat"), _unread) : Strings.Get("case.latest");
        }

        /// <summary>화면 좌표 point와 카메라 camera로 출동 보고 중에도 조작할 대화 영역인지 반환한다.</summary>
        internal bool Contains(Vector2 point, Camera camera) =>
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_scroll.transform, point, camera) ||
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_older.transform, point, camera) ||
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_latest.transform, point, camera);
    }
}

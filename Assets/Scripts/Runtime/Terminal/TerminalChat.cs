using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>대화 상대의 접속 상태</summary>
    public enum TerminalContact { Online, Typing, Offline }

    /// <summary>
    /// 터미널의 대화 쪽에 쌓이는 말풍선들. 상대의 말은 왼쪽, 내 말은 오른쪽에 붙이고, 위쪽 줄에 상대의 이름과 접속 상태를 보인다.
    /// 씬에 놓아 둔 말풍선을 차례로 쓰고, 모자라면 가장 오래된 것부터 다시 쓴다. 휠이나 위아래 키로 지난 말을 올려 본다.
    /// </summary>
    public class TerminalChat : MonoBehaviour
    {
        [Header("말풍선")]
        [Tooltip("말풍선이 보이는 칸. 칸 밖은 잘린다")]
        [SerializeField] private RectTransform _view;
        [Tooltip("말풍선들을 담고 위아래로 움직이는 묶음")]
        [SerializeField] private RectTransform _content;
        [SerializeField] private TerminalBubble[] _bubbles = new TerminalBubble[0];
        [Tooltip("상대가 입력 중일 때 맨 아래에 나오는 말풍선")]
        [SerializeField] private TerminalBubble _typing;
        [Tooltip("같은 사람의 말풍선 사이의 거리")]
        [SerializeField, Min(0f)] private float _gap = 12f;
        [Tooltip("말하는 사람이 바뀌거나 대화가 나뉠 때의 거리")]
        [SerializeField, Min(0f)] private float _turnGap = 30f;
        [Tooltip("휠 한 칸이나 키 한 번에 올라가는 거리")]
        [SerializeField, Min(1f)] private float _scrollStep = 120f;
        [Tooltip("입력 중 점이 한 번 바뀌는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _dotSeconds = 0.3f;

        [Header("상대")]
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Image _statusDot;
        [Tooltip("접속해 있을 때 이름과 점의 색")]
        [SerializeField] private Color _onlineInk = new Color(0.7215686f, 0.854902f, 0.9254902f);
        [Tooltip("접속이 끊겼을 때 이름과 점의 색")]
        [SerializeField] private Color _offlineInk = new Color(0.55f, 0.55f, 0.55f);

        [Header("문구")]
        [SerializeField, SceneText] private string _nameLabel;
        [Tooltip("접속 중, 입력 중, 접속 끊김 순서")]
        [SerializeField, SceneText] private string[] _statusLabels = new string[0];
        [Tooltip("새로 온 대화의 앞에 긋는 줄의 글")]
        [SerializeField, SceneText] private string _newLabel;
        [Tooltip("상대가 읽은 내 말 옆의 표시")]
        [SerializeField, SceneText] private string _readLabel;
        [Tooltip("상대가 지운 말 자리에 남는 글")]
        [SerializeField, SceneText] private string _erasedLabel;

        private readonly List<TerminalBubble> _shown = new List<TerminalBubble>();
        // 상대가 아직 읽지 않은 내 말
        private readonly List<TerminalBubble> _unread = new List<TerminalBubble>();
        // 다음 말풍선이 거리를 두기 전의 자리
        private float _bottom;
        // 마지막 말이 내 말이었는지. 대화가 막 시작했으면 null이다
        private bool? _lastSelf;
        private bool _isTyping;
        // 가장 아래에서 위로 올려 본 거리
        private float _scroll;

        void Update()
        {
            if (_isTyping) _typing.TickDots(Mathf.FloorToInt(Time.time / _dotSeconds));
        }

        /// <summary>
        /// 말풍선을 모두 비우고 상대를 접속한 상태로 둔다.
        /// 입력값은 없으며, 보이는 말풍선과 쌓인 높이, 올려 본 거리, 상대의 이름과 상태를 바꾼다.
        /// </summary>
        public void Clear()
        {
            foreach (TerminalBubble bubble in _bubbles) bubble.Hide();
            _typing.Hide();
            _shown.Clear();
            _unread.Clear();
            _bottom = 0f;
            _lastSelf = null;
            _isTyping = false;
            _name.text = Strings.Scene(_nameLabel);
            SetContact(TerminalContact.Online);
            StayAtBottom();
        }

        /// <summary>
        /// 다음 말부터 다른 대화로 나눈다. 새로 온 대화면 그 앞에 줄을 긋는다. 앞에 쌓인 말이 없으면 나누지 않는다.
        /// isNew(새로 온 대화인지)를 사용하며, 쌓인 말풍선과 _lastSelf를 바꾼다.
        /// </summary>
        public void BeginPart(bool isNew)
        {
            if (_shown.Count > 0 && isNew) Add(_turnGap).ShowNotice(Strings.Scene(_newLabel));
            if (_shown.Count > 0) EndAdd();
            _lastSelf = null;
        }

        /// <summary>
        /// 상대의 말을 맨 아래에 붙인다. 그 앞의 내 말은 읽은 것이 된다.
        /// text를 사용하며, 쌓인 말풍선과 읽음 표시를 바꾼다.
        /// </summary>
        public void AddMessage(string text)
        {
            MarkRead();
            bool first = _lastSelf != false;
            Add(first ? _turnGap : _gap).ShowMessage(text, first);
            _lastSelf = false;
            EndAdd();
        }

        /// <summary>
        /// 내 말을 맨 아래에 붙인다.
        /// text를 사용하며, 쌓인 말풍선과 읽지 않은 말의 목록을 바꾼다.
        /// </summary>
        public void AddReply(string text)
        {
            TerminalBubble bubble = Add(_lastSelf != true ? _turnGap : _gap);
            bubble.ShowReply(text);
            _unread.Add(bubble);
            _lastSelf = true;
            EndAdd();
        }

        /// <summary>
        /// 가운데 알림 줄을 맨 아래에 붙인다.
        /// text를 사용하며, 쌓인 말풍선을 바꾼다.
        /// </summary>
        public void AddNotice(string text)
        {
            Add(_turnGap).ShowNotice(text);
            _lastSelf = null;
            EndAdd();
        }

        /// <summary>
        /// 맨 아래의 상대 말을 지운 흔적으로 바꾼다.
        /// _erasedLabel을 사용하며, 마지막 말풍선과 쌓인 높이를 바꾼다.
        /// </summary>
        public void EraseLast()
        {
            _shown[_shown.Count - 1].Erase(Strings.Scene(_erasedLabel));
            EndAdd();
        }

        /// <summary>
        /// 상대가 입력 중인지를 맨 아래 말풍선과 위쪽 줄에 보인다. 입력을 시작하면 그 앞의 내 말은 읽은 것이 된다.
        /// on을 사용하며, 입력 중 말풍선과 접속 상태, 읽음 표시를 바꾼다.
        /// </summary>
        public void SetTyping(bool on)
        {
            if (_isTyping == on) return;
            _isTyping = on;
            SetContact(on ? TerminalContact.Typing : TerminalContact.Online);
            if (on)
            {
                MarkRead();
                bool first = _lastSelf != false;
                _typing.ShowTyping(first);
                _typing.PlaceAt(NextTop(first ? _turnGap : _gap));
            }
            else _typing.Hide();
            StayAtBottom();
        }

        /// <summary>
        /// 위쪽 줄에 상대의 접속 상태를 보인다.
        /// contact와 상태 문구, 색을 사용하며, 상태 글과 이름, 점의 색을 바꾼다.
        /// </summary>
        public void SetContact(TerminalContact contact)
        {
            _status.text = Strings.Scene(_statusLabels[(int)contact]);
            Color ink = contact == TerminalContact.Offline ? _offlineInk : _onlineInk;
            _name.color = ink;
            _statusDot.color = ink;
        }

        /// <summary>
        /// 휠과 위아래 키로 지난 말을 올려 보거나 내려 본다.
        /// 마우스와 키보드 입력, _scrollStep을 사용하며, _scroll과 말풍선들의 자리를 바꾼다.
        /// </summary>
        public void ReadScroll()
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            float move = wheel != 0f ? Mathf.Sign(wheel) : 0f;
            if (keyboard != null && keyboard.upArrowKey.wasPressedThisFrame) move += 1f;
            if (keyboard != null && keyboard.downArrowKey.wasPressedThisFrame) move -= 1f;
            if (move == 0f) return;
            _scroll += move * _scrollStep;
            Place();
        }

        /// <summary>
        /// 다음에 쓸 말풍선을 꺼내 맨 아래에 놓는다. 남은 것이 없으면 가장 오래된 것을 꺼내고 나머지를 그만큼 올린다.
        /// gap(앞 말풍선과의 거리)과 _bubbles를 사용하며, _shown과 _bottom을 바꾸고 꺼낸 말풍선을 반환한다.
        /// </summary>
        private TerminalBubble Add(float gap)
        {
            TerminalBubble bubble;
            if (_shown.Count < _bubbles.Length) bubble = _bubbles[_shown.Count];
            else
            {
                bubble = _shown[0];
                _shown.RemoveAt(0);
                _unread.Remove(bubble);
                float up = _shown[0].Top;
                foreach (TerminalBubble rest in _shown) rest.PlaceAt(rest.Top - up);
                EndAdd();
            }
            bubble.PlaceAt(NextTop(gap));
            _shown.Add(bubble);
            return bubble;
        }

        /// <summary>
        /// 마지막 말풍선의 크기가 정해진 뒤 쌓인 높이를 다시 재고 맨 아래를 보인다.
        /// _shown을 사용하며, _bottom과 말풍선들의 자리를 바꾼다.
        /// </summary>
        private void EndAdd()
        {
            TerminalBubble last = _shown[_shown.Count - 1];
            _bottom = last.Top + last.Height;
            StayAtBottom();
        }

        /// <summary>
        /// 다음 말풍선의 위쪽 자리를 구한다. 첫 말풍선은 맨 위에 놓는다.
        /// gap과 _bottom을 사용하며, 자리를 반환한다.
        /// </summary>
        private float NextTop(float gap) => _shown.Count == 0 ? 0f : _bottom + gap;

        /// <summary>
        /// 상대가 아직 읽지 않은 내 말에 모두 읽음 표시를 붙인다.
        /// _unread와 _readLabel을 사용하며, 말풍선의 표시와 _unread를 바꾼다.
        /// </summary>
        private void MarkRead()
        {
            foreach (TerminalBubble bubble in _unread) bubble.MarkRead(Strings.Scene(_readLabel));
            _unread.Clear();
        }

        /// <summary>
        /// 올려 보던 것을 멈추고 맨 아래를 보인다.
        /// 입력값은 없으며, _scroll과 말풍선들의 자리를 바꾼다.
        /// </summary>
        private void StayAtBottom()
        {
            _scroll = 0f;
            Place();
        }

        /// <summary>
        /// 쌓인 높이가 칸을 넘으면 맨 아래가 보이게 올리고, 올려 본 만큼 다시 내린다.
        /// _bottom, 입력 중 말풍선, _view의 높이, _scroll을 사용하며, _scroll과 _content의 자리를 바꾼다.
        /// </summary>
        private void Place()
        {
            float bottom = _isTyping ? _typing.Top + _typing.Height : _bottom;
            float hidden = Mathf.Max(0f, bottom - _view.rect.height);
            _scroll = Mathf.Clamp(_scroll, 0f, hidden);
            _content.anchoredPosition = new Vector2(0f, hidden - _scroll);
        }
    }
}

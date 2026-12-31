using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Localization;

using TMPro;

namespace EyeMaze
{
    /// <summary>메신저를 보고 있지 않을 때 온 연락을 작업 표시줄 위의 알림과 메신저 아이콘의 수로 알린다.</summary>
    public sealed class MessageAlert : MonoBehaviour
    {
        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textAlert;

        /// <summary>새 연락에 밀려 위로 올라간 앞 연락의 창 하나</summary>
        [System.Serializable]
        private sealed class OlderAlert
        {
            [SerializeField] private RectTransform _window;
            [SerializeField] private TMP_Text _title;
            [SerializeField] private TMP_Text _message;

            internal RectTransform Window => _window;
            internal TMP_Text Title => _title;
            internal TMP_Text Message => _message;
        }

        [Header("알림 창")]
        [SerializeField] private CaseMessenger _messenger;
        [Tooltip("프리팹에 놓인 자리가 다 올라왔을 때의 자리다")]
        [SerializeField] private RectTransform _window;
        [Tooltip("보낸 사람을 적는 제목 줄")]
        [SerializeField] private TMP_Text _title;
        [Tooltip("방금 온 글 한 줄을 적는 칸. 넘치면 글자 설정대로 끝을 줄인다")]
        [SerializeField] private TMP_Text _message;
        [Tooltip("다 올라온 뒤 저절로 내려가기까지의 시간(초)")]
        [SerializeField, Min(.5f)] private float _seconds = 6f;
        [Tooltip("올라오거나 내려가는 데 걸리는 시간(초)")]
        [SerializeField, Min(.01f)] private float _slideSeconds = .25f;
        private Vector2 _rest;
        private int _contact;
        private LocalizedString _sender;
        private System.Func<string> _line;
        private float _left;
        private float _raised;

        [Header("쌓이는 알림")]
        [Tooltip("쌓는 동안 앞 연락을 보여 줄 창. 아래에서 위 순서로 놓는다")]
        [SerializeField] private OlderAlert[] _older = new OlderAlert[0];
        [Tooltip("쌓인 창 사이의 간격")]
        [SerializeField, Min(0f)] private float _olderGap = 4f;
        // 가장 최근에 밀려난 연락이 앞에 온다.
        private readonly List<(LocalizedString sender, System.Func<string> line)> _pushed = new();
        private bool _piling;
        /// <summary>참이면 알림이 저절로 내려가지 않고, 새 연락이 올 때마다 앞 연락을 위로 밀어 쌓는다. 거짓으로 바꾸면 쌓인 알림을 모두 감춘다</summary>
        internal bool Piling
        {
            set
            {
                if (_piling && !value) Hide();
                _piling = value;
            }
        }

        [Header("메신저 아이콘")]
        [SerializeField] private GameObject _badge;
        [SerializeField] private TMP_Text _count;
        [Tooltip("안 읽은 수가 나타날 때의 크기 변화. 가로는 시간(초), 세로는 배율")]
        [SerializeField] private AnimationCurve _pop = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(.14f, 1.45f), new Keyframe(.32f, 1f));
        [Tooltip("읽을 때까지 커졌다 작아지는 정도")]
        [SerializeField, Range(0f, .5f)] private float _pulse = .14f;
        [Tooltip("한 번 커졌다 작아지는 데 걸리는 시간(초)")]
        [SerializeField, Min(.1f)] private float _pulseSeconds = 1.6f;
        private float _shownFor;

        void Awake()
        {
            _rest = _window.anchoredPosition;
        }

        /// <summary>연락처 번호 contact와 이름 문구 sender, 방금 온 줄을 현재 언어로 돌려주는 line을 기억해 알림에 표시하고 남은 시간을 처음으로 돌린다. stays가 참이면 메신저를 열거나 닫기를 누를 때까지 내려가지 않는다.</summary>
        internal void Show(int contact, LocalizedString sender, System.Func<string> line, bool stays = false)
        {
            if (_piling && _sender != null)
            {
                _pushed.Insert(0, (_sender, _line));
                if (_pushed.Count > _older.Length) _pushed.RemoveAt(_older.Length);
                _raised = 0f;
            }
            _contact = contact;
            _sender = sender;
            _line = line;
            RefreshLanguage();
            _left = stays || _piling ? float.PositiveInfinity : _seconds;
            Place();
            _window.gameObject.SetActive(true);
        }

        /// <summary>표시 중인 알림의 제목에 발신자를, 아래에 온 줄을 현재 언어로 다시 적고 남은 시간은 유지한다.</summary>
        internal void RefreshLanguage()
        {
            if (_sender == null) return;
            _title.text = string.Format(_textAlert.GetLocalizedString(), _sender.GetLocalizedString());
            _message.text = _line();
            for (int i = 0; i < _pushed.Count; i++)
            {
                _older[i].Title.text = string.Format(_textAlert.GetLocalizedString(), _pushed[i].sender.GetLocalizedString());
                _older[i].Message.text = _pushed[i].line();
            }
        }

        void Update()
        {
            if (!_badge.activeSelf) return;
            _shownFor += Time.unscaledDeltaTime;
            float popped = Mathf.Max(0f, _shownFor - _pop[_pop.length - 1].time);
            float wave = Mathf.Sin(popped / _pulseSeconds * Mathf.PI);
            _badge.transform.localScale = Vector3.one * (_pop.Evaluate(_shownFor) + _pulse * wave * wave);
        }

        /// <summary>안 읽은 글의 수 count를 메신저 아이콘에 표시하고 없으면 감춘다. 새로 나타날 때만 튀어나오는 움직임을 처음부터 시작한다.</summary>
        internal void ShowUnread(int count)
        {
            if (count > 0 && !_badge.activeSelf)
            {
                _shownFor = 0f;
                _badge.transform.localScale = Vector3.one * _pop.Evaluate(0f);
            }
            _badge.SetActive(count > 0);
            _count.text = count.ToString();
        }

        /// <summary>알림을 제자리로 올리고, _left에 남은 표시 시간이 지나면 내려서 감춘다.</summary>
        internal void Tick()
        {
            if (!_window.gameObject.activeSelf) return;
            if (_raised >= 1f) _left -= Time.unscaledDeltaTime;
            _raised = Mathf.MoveTowards(_raised, _left > 0f ? 1f : 0f, Time.unscaledDeltaTime / _slideSeconds);
            Place();
            if (_left <= 0f && _raised <= 0f) Hide();
        }

        /// <summary>_raised만큼 올라온 높이에 알림을 놓고 쌓인 알림을 그 위에 잇는다. 다 올라온 자리는 어떤 창이 앞에 있어도 프리팹에 놓인 _rest로 같다.</summary>
        private void Place()
        {
            _window.anchoredPosition = _rest + Vector2.down * ((1f - _raised) * (_window.rect.height + _rest.y));
            for (int i = 0; i < _older.Length; i++)
            {
                _older[i].Window.gameObject.SetActive(i < _pushed.Count);
                _older[i].Window.anchoredPosition = _rest + Vector2.up * ((i + _raised) * (_window.rect.height + _olderGap));
            }
        }

        /// <summary>알림을 누르면 알림을 감추고 보낸 사람의 대화를 연다.</summary>
        public void Press()
        {
            Hide();
            _messenger.OpenThread(_contact);
        }

        /// <summary>쌓인 것까지 알림만 바로 감춘다. 아이콘의 수는 그대로 둔다.</summary>
        public void Hide()
        {
            _sender = null;
            _left = 0f;
            _raised = 0f;
            _pushed.Clear();
            foreach (OlderAlert older in _older) older.Window.gameObject.SetActive(false);
            _window.gameObject.SetActive(false);
        }
    }
}

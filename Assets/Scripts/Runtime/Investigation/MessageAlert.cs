using UnityEngine.Localization;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>메신저를 보고 있지 않을 때 온 연락을 작업 표시줄 위의 알림과 메신저 아이콘의 수로 알린다.</summary>
    public sealed class MessageAlert : MonoBehaviour
    {
        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textAlert;

        [Header("알림 창")]
        [SerializeField] private CaseMessenger _messenger;
        [Tooltip("프리팹에 놓인 자리가 다 올라왔을 때의 자리다")]
        [SerializeField] private RectTransform _window;
        [SerializeField] private TMP_Text _message;
        [Tooltip("다 올라온 뒤 저절로 내려가기까지의 시간(초)")]
        [SerializeField, Min(.5f)] private float _seconds = 6f;
        [Tooltip("올라오거나 내려가는 데 걸리는 시간(초)")]
        [SerializeField, Min(.01f)] private float _slideSeconds = .25f;
        private Vector2 _rest;
        private Vector2 _clipHome;
        private int _contact;
        private LocalizedString _sender;
        private float _left;
        private float _raised;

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
            _clipHome = ((RectTransform)transform).anchoredPosition;
        }

        /// <summary>연락처 번호 contact와 이름 문구 sender를 기억해 알림에 표시하고 남은 시간을 처음으로 돌린다.</summary>
        internal void Show(int contact, LocalizedString sender)
        {
            _contact = contact;
            _sender = sender;
            RefreshLanguage();
            _left = _seconds;
            Place();
            _window.gameObject.SetActive(true);
        }

        /// <summary>표시 중인 알림의 발신자와 안내 문구를 현재 언어로 다시 적고 남은 시간은 유지한다.</summary>
        internal void RefreshLanguage()
        {
            if (_sender != null) _message.text = string.Format(_textAlert.GetLocalizedString(), _sender.GetLocalizedString());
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

        /// <summary>사진 창의 진행 단추 action을 피해 알림을 올리고, 표시 시간이 지나면 내려서 감춘다.</summary>
        internal void Tick(RectTransform action)
        {
            if (!_window.gameObject.activeSelf) return;
            if (_raised >= 1f) _left -= Time.unscaledDeltaTime;
            _raised = Mathf.MoveTowards(_raised, _left > 0f ? 1f : 0f, Time.unscaledDeltaTime / _slideSeconds);
            Place(action);
            if (_left <= 0f && _raised <= 0f) Hide();
        }

        /// <summary>오른쪽 여백을 유지하고 진행 단추 action과 겹칠 때만 알림과 표시 영역을 단추 위로 올린다.</summary>
        private void Place(RectTransform action = null)
        {
            RectTransform clip = (RectTransform)transform;
            Vector2 position = _clipHome;
            if (action && action.gameObject.activeInHierarchy)
            {
                // 기본 위치에서 알림이 올라오는 높이까지만 겹침을 확인한다.
                Rect area = clip.rect;
                area.position += (Vector2)clip.localPosition - clip.anchoredPosition + _clipHome;
                area.height = _rest.y + _window.rect.height;
                Bounds button = RectTransformUtility.CalculateRelativeRectTransformBounds(clip.parent, action);
                if (area.Overlaps(new Rect(button.min, button.size)))
                    position.y += button.max.y - area.yMin;
            }
            clip.anchoredPosition = position;
            _window.anchoredPosition = _rest + Vector2.down * ((1f - _raised) * (_window.rect.height + _rest.y));
        }

        /// <summary>알림을 누르면 알림을 감추고 보낸 사람의 대화를 연다.</summary>
        public void Press()
        {
            Hide();
            _messenger.OpenThread(_contact);
        }

        /// <summary>알림만 바로 감춘다. 아이콘의 수는 그대로 둔다.</summary>
        public void Hide()
        {
            _sender = null;
            _left = 0f;
            _raised = 0f;
            _window.gameObject.SetActive(false);
        }
    }
}

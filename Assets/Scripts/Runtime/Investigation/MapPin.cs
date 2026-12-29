using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>관할도의 한 구역에 꽂는 핀. 꽂힐 때 떨어지고, 후보에서 빠지면 회색으로 변해 뽑혀 나간다.</summary>
    public sealed class MapPin : MonoBehaviour
    {
        internal enum State { Hidden, Found, Picked, Searched, Faded }

        [Header("핀")]
        [Tooltip("핀 그림. 아래 끝이 가리키는 곳이다")]
        [SerializeField] private Image _image;
        [Tooltip("후보의 번호와 단추. 마지막 후보가 아닌 핀은 비워 둔다")]
        [SerializeField] private TMP_Text _number;
        [SerializeField] private Button _button;

        [Header("상태별 그림")]
        [SerializeField] private Sprite _found;
        [SerializeField] private Sprite _picked;
        [SerializeField] private Sprite _rejected;
        [SerializeField] private Sprite _searched;
        [Tooltip("후보에서 빠진 핀과 시신을 찾은 뒤 나머지 핀의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _fadedAlpha = 0.35f;

        [Header("움직임")]
        [SerializeField, Min(0f)] private float _height = 16f;
        [SerializeField, Min(0.01f)] private float _dropSeconds = 0.16f;
        [SerializeField, Min(0.01f)] private float _leaveSeconds = 0.4f;
        private State _state;
        private Vector2 _home;
        private float _time;
        private bool _moving;

        internal bool Visible => _state != State.Hidden;

        void Awake()
        {
            _home = _image.rectTransform.anchoredPosition;
            Settle();
        }

        void OnDisable()
        {
            // 지도를 바꾸거나 창을 닫으면 움직이던 핀이 공중에 남지 않게 바로 끝낸다.
            Settle();
        }

        /// <summary>한 구역의 폭 width와 높이 height에 맞춰 인접한 핀의 클릭 영역이 겹치지 않게 한다.</summary>
        internal void FitHitArea(float width, float height)
        {
            if (_button == null) return;
            RectTransform target = (RectTransform)transform;
            float dx = Mathf.Max(0f, (target.rect.width - width / target.localScale.x) * .5f);
            float dy = Mathf.Max(0f, (target.rect.height - height / target.localScale.y) * .5f);
            _button.targetGraphic.raycastPadding = new Vector4(dx, dy, dx, dy);
        }

        /// <summary>연결된 목록 행을 가리키는 동안 active에 맞춰 보통 핀을 살짝 올리거나 원위치로 돌린다.</summary>
        internal void Hover(bool active)
        {
            if (_state != State.Found || _moving) return;
            Place(active ? _height * .5f : 0f, 1f);
        }

        void Update()
        {
            if (!_moving) return;
            bool leaving = _state == State.Hidden;
            _time += Time.unscaledDeltaTime / (leaving ? _leaveSeconds : _dropSeconds);
            if (_time >= 1f)
            {
                Settle();
                return;
            }
            float rise = leaving ? _time * _time : 1f - _time * _time;
            Place(rise * _height, leaving ? 1f - _time : 1f);
        }

        /// <summary>핀을 상태 state로 바꾼다. number가 있으면 머리에 적고, usable이 참일 때만 누를 수 있다. 새로 꽂히거나 빠지면 움직임을 시작한다.</summary>
        internal void Show(State state, string number, bool usable)
        {
            if (_button != null)
            {
                _button.interactable = usable && (state == State.Found || state == State.Picked);
                _button.targetGraphic.raycastTarget = _button.interactable;
                _number.text = state == State.Searched || state == State.Hidden ? "" : number;
            }
            if (state == _state) return;
            bool moves = state == State.Hidden || _state == State.Hidden;
            _state = state;
            if (moves && isActiveAndEnabled)
            {
                _time = 0f;
                _moving = true;
                _image.enabled = true;
                Draw(state == State.Hidden ? _rejected : _found);
                Place(state == State.Hidden ? 0f : _height, 1f);
            }
            else Settle();
        }

        /// <summary>움직임을 끝내고 지금 상태의 그림을 제자리에 둔다.</summary>
        private void Settle()
        {
            _moving = false;
            _image.enabled = _state != State.Hidden;
            Draw(_state == State.Picked ? _picked : _state == State.Searched ? _searched : _found);
            Place(0f, _state == State.Faded ? _fadedAlpha : 1f);
        }

        /// <summary>핀 그림을 sprite로 바꾸고 그림의 원래 크기에 맞춘다.</summary>
        private void Draw(Sprite sprite)
        {
            _image.sprite = sprite;
            _image.SetNativeSize();
        }

        /// <summary>핀 그림을 제자리에서 height만큼 올리고 진하기를 alpha로 바꾼다.</summary>
        private void Place(float height, float alpha)
        {
            _image.rectTransform.anchoredPosition = _home + Vector2.up * Mathf.Round(height);
            Color color = _image.color;
            color.a = alpha;
            _image.color = color;
            if (_number != null) _number.alpha = alpha;
        }
    }
}

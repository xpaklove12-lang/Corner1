using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 화면 가장자리 밖에 숨어 있다가 필요할 때만 미끄러져 나오는 창.
    /// 씬에 저장된 자리가 나와 있는 자리이고, 숨은 자리는 그 자리에서 _hiddenOffset만큼 떨어진 곳이다.
    /// </summary>
    public class SideWindow : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("움직이는 창 전체")]
        [SerializeField] private RectTransform _body;

        [Header("움직임")]
        [Tooltip("숨었을 때 나와 있는 자리에서 떨어지는 거리. 오른쪽 창은 x를 양수로, 아래 창은 y를 음수로 둔다. 창의 크기와 여백을 더한 것보다 커야 화면 밖으로 다 나간다")]
        [SerializeField] private Vector2 _hiddenOffset = new Vector2(560f, 0f);
        [Tooltip("다 나오거나 다 들어가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _slideSeconds = 0.35f;

        private Vector2 _shownPosition;
        private float _amount;

        /// <summary>창이 나와 있거나 나오는 중인지</summary>
        public bool IsShown { get; private set; }

        void Awake()
        {
            _shownPosition = _body.anchoredPosition;
            Place();
        }

        void Update()
        {
            float target = IsShown ? 1f : 0f;
            if (_amount == target) return;
            _amount = Mathf.MoveTowards(_amount, target, Time.deltaTime / _slideSeconds);
            Place();
        }

        /// <summary>
        /// 창을 꺼내거나 넣기 시작하며 소리를 낸다. 이미 그 상태면 아무것도 하지 않는다.
        /// shown을 사용하며, IsShown을 바꾼다.
        /// </summary>
        public void SetShown(bool shown)
        {
            if (IsShown == shown) return;
            IsShown = shown;
            GameSound.Play(shown ? SoundCue.PanelOpen : SoundCue.PanelClose);
        }

        /// <summary>
        /// 창을 지금 나온 정도에 맞는 자리에 놓는다.
        /// _amount, _shownPosition, _hiddenOffset을 사용하며, 창의 자리를 바꾼다.
        /// </summary>
        private void Place() =>
            _body.anchoredPosition = _shownPosition + _hiddenOffset * (1f - Mathf.SmoothStep(0f, 1f, _amount));
    }
}

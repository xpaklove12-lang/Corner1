using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 맞는 열쇠로 문을 여는 장면 창. 열쇠를 든 손이 자물쇠 구멍으로 들어간 뒤, 열쇠를 45도와 90도로 돌린 그림으로 차례로 바꾸고 창이 닫힌다.
    /// 창은 흐려지지 않고 처음부터 끝까지 불투명하게 보인다. 판, 열쇠, 손 그림은 모두 같은 크기의 층이라 겹쳐 놓고, 열쇠 층만 단서 칸의 열쇠 색으로 칠한다.
    /// 창과 그림은 씬에 미리 만들어 두고 여기서는 참조만 한다.
    /// </summary>
    public class GateUnlockScene : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("손 층 Image. 처음 스프라이트는 열쇠를 꽂은 손 그림이다")]
        [SerializeField] private Image _handImage;
        [Tooltip("열쇠 층 Image. 처음 스프라이트는 꽂은 열쇠 그림이며, 단서 칸의 열쇠 색으로 칠한다")]
        [SerializeField] private Image _keyImage;
        [Tooltip("열쇠를 45도 돌린 손 그림")]
        [SerializeField] private Sprite _halfTurnHandSprite;
        [Tooltip("열쇠를 45도 돌린 열쇠 그림")]
        [SerializeField] private Sprite _halfTurnKeySprite;
        [Tooltip("열쇠를 90도 돌린 손 그림")]
        [SerializeField] private Sprite _turnedHandSprite;
        [Tooltip("열쇠를 90도 돌린 열쇠 그림")]
        [SerializeField] private Sprite _turnedKeySprite;
        [Tooltip("손과 열쇠가 출발하는 기준점. 열쇠 넣은 자리와의 차이만큼 두 층을 옮겨 놓고 출발한다")]
        [SerializeField] private RectTransform _handStart;
        [Tooltip("열쇠가 구멍에 들어간 기준점. 두 층이 원래 자리에 놓이는 때다")]
        [SerializeField] private RectTransform _handInserted;

        [Header("연출")]
        [Tooltip("창이 나타난 뒤 출발 자세로 멈춰 있는 시간(초)")]
        [SerializeField, Min(0f)] private float _startHoldSeconds = 0.2f;
        [Tooltip("손이 구멍까지 고른 속도로 가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _insertSeconds = 0.8f;
        [Tooltip("열쇠를 넣은 뒤 돌리기 전에 멈추는 시간(초)")]
        [SerializeField, Min(0f)] private float _pauseSeconds = 0.2f;
        [Tooltip("45도 돌린 그림이 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _halfTurnSeconds = 0.17f;
        [Tooltip("90도 돌린 그림이 창이 닫히기 전까지 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 0.55f;
        private Sprite _handSprite;
        private Sprite _keySprite;
        private Vector2 _handRest;
        private Vector2 _keyRest;
        private bool _saved;
        private bool _open;
        private float _elapsed;
        private Action _onFinished;

        /// <summary>장면 창이 열려 재생 중인지</summary>
        public bool IsOpen => _open;

        void Update()
        {
            // 대화 기록 창이 열려 있으면 장면을 멈춘다.
            if (!_open || DialogueLog.BlocksInput) return;
            _elapsed += Time.unscaledDeltaTime;
            Apply();
            if (_elapsed < TotalSeconds()) return;
            Action done = _onFinished;
            Close();
            done?.Invoke();
        }

        /// <summary>
        /// 장면 창을 열고 처음부터 재생한다. 열쇠 그림을 열쇠 색으로 칠하고, 끝나면 onFinished를 한 번 부른다.
        /// keyColor(단서 칸의 열쇠 색)와 onFinished를 사용하며, 창의 표시, 열쇠 색, 진행 시간, 끝 알림을 바꾼다.
        /// </summary>
        public void Open(Color keyColor, Action onFinished)
        {
            gameObject.SetActive(true);
            if (!_saved)
            {
                // 씬에 저장된 꽂은 그림과 층 자리를 기준으로 삼는다.
                _saved = true;
                _handSprite = _handImage.sprite;
                _keySprite = _keyImage.sprite;
                _handRest = _handImage.rectTransform.anchoredPosition;
                _keyRest = _keyImage.rectTransform.anchoredPosition;
            }
            _keyImage.color = keyColor;
            _onFinished = onFinished;
            _open = true;
            _elapsed = 0f;
            Apply();
        }

        /// <summary>
        /// 장면 창을 닫는다. 끝 알림은 보내지 않고 지운다.
        /// 입력값은 없으며, 창의 표시, 열림 상태, 끝 알림을 바꾼다.
        /// </summary>
        public void Close()
        {
            _onFinished = null;
            if (!_open) return;
            _open = false;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// 장면 전체 길이를 구한다.
        /// 각 구간의 시간을 사용하며, 합친 시간(초)을 반환한다.
        /// </summary>
        private float TotalSeconds()
        {
            return _startHoldSeconds + _insertSeconds + _pauseSeconds + _halfTurnSeconds + _holdSeconds;
        }

        /// <summary>
        /// 지금 진행 시간에 맞춰 손과 열쇠 층의 자리, 손과 열쇠 그림을 정한다.
        /// _elapsed와 각 구간의 시간, 두 기준점을 사용하며, _handImage와 _keyImage를 바꾼다.
        /// </summary>
        private void Apply()
        {
            float insertFrom = _startHoldSeconds;
            float halfTurnFrom = insertFrom + _insertSeconds + _pauseSeconds;
            float turnedFrom = halfTurnFrom + _halfTurnSeconds;

            // 두 층은 출발 기준점만큼 비켜 놓았다가 고른 속도로 원래 자리까지 함께 들어간다.
            float remain = 1f - Mathf.Clamp01((_elapsed - insertFrom) / _insertSeconds);
            Vector3 worldOffset = (_handStart.position - _handInserted.position) * remain;
            RectTransform hand = _handImage.rectTransform;
            RectTransform key = _keyImage.rectTransform;
            hand.anchoredPosition = _handRest + (Vector2)hand.parent.InverseTransformVector(worldOffset);
            key.anchoredPosition = _keyRest + (Vector2)key.parent.InverseTransformVector(worldOffset);

            // 돌리는 동작은 녹이지 않고 그림을 한 번에 바꿔 보여 준다.
            if (_elapsed < halfTurnFrom)
            {
                _handImage.sprite = _handSprite;
                _keyImage.sprite = _keySprite;
            }
            else if (_elapsed < turnedFrom)
            {
                _handImage.sprite = _halfTurnHandSprite;
                _keyImage.sprite = _halfTurnKeySprite;
            }
            else
            {
                _handImage.sprite = _turnedHandSprite;
                _keyImage.sprite = _turnedKeySprite;
            }
        }
    }
}

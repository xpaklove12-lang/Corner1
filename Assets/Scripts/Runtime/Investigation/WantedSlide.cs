using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>수배 전단 창의 칸들을 몽타주를 맞추는 배치와 조회한 수배자를 비교하는 배치 사이에서 밀어 옮긴다. 맞추는 배치는 프리팹에 놓은 자리 그대로다.</summary>
    public sealed class WantedSlide : MonoBehaviour
    {
        // 프레임이 길어도 움직임을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;

        /// <summary>비교할 때 옮기는 칸 하나</summary>
        [Serializable]
        private sealed class Move
        {
            [SerializeField] private RectTransform _target;
            [Tooltip("비교할 때의 Anchored Position")]
            [SerializeField] private Vector2 _position;
            [Tooltip("비교할 때의 Size Delta")]
            [SerializeField] private Vector2 _size;

            private Vector2 _homePosition;
            private Vector2 _homeSize;

            /// <summary>프리팹에 놓은 자리와 크기를 맞추는 배치로 기억한다.</summary>
            internal void Remember()
            {
                _homePosition = _target.anchoredPosition;
                _homeSize = _target.sizeDelta;
            }

            /// <summary>맞추는 배치(0)와 비교하는 배치(1) 사이의 amount에 해당하는 자리와 크기로 칸을 옮긴다.</summary>
            internal void Place(float amount)
            {
                _target.anchoredPosition = Vector2.Lerp(_homePosition, _position, amount);
                _target.sizeDelta = Vector2.Lerp(_homeSize, _size, amount);
            }
        }

        [Header("이동")]
        [Tooltip("한 배치에서 다른 배치로 미는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _seconds = 0.4f;
        [SerializeField] private Move[] _moves = new Move[0];

        [Header("배치마다 보이는 것")]
        [Tooltip("몽타주를 맞출 때만 보인다. 미는 동안에는 숨긴다")]
        [SerializeField] private GameObject[] _matchingOnly = new GameObject[0];
        [Tooltip("수배자를 비교할 때만 보인다. 미는 동안에는 숨긴다")]
        [SerializeField] private GameObject[] _comparingOnly = new GameObject[0];

        private float _amount;
        private float _goal;

        /// <summary>미는 중이 아닌지</summary>
        internal bool Settled => _amount == _goal;

        /// <summary>미는 것이 끝나면 알린다.</summary>
        internal event Action Arrived;

        void Awake()
        {
            foreach (Move move in _moves) move.Remember();
        }

        void Update()
        {
            if (Settled) return;
            _amount = Mathf.MoveTowards(_amount, _goal, Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP) / _seconds);
            Draw();
            if (Settled) Arrived?.Invoke();
        }

        /// <summary>comparing이 참이면 비교하는 배치로, 거짓이면 맞추는 배치로 밀기 시작한다.</summary>
        internal void Show(bool comparing)
        {
            _goal = comparing ? 1f : 0f;
            Draw();
        }

        /// <summary>밀지 않고 바로 맞추는 배치로 되돌린다.</summary>
        internal void ResetPlace()
        {
            _amount = _goal = 0f;
            Draw();
        }

        /// <summary>_amount에 맞춰 칸을 옮기고, 멈춰 있을 때만 그 배치의 단추를 보인다.</summary>
        private void Draw()
        {
            float eased = Mathf.SmoothStep(0f, 1f, _amount);
            foreach (Move move in _moves) move.Place(eased);
            foreach (GameObject item in _matchingOnly) item.SetActive(Settled && _goal == 0f);
            foreach (GameObject item in _comparingOnly) item.SetActive(Settled && _goal == 1f);
        }
    }
}

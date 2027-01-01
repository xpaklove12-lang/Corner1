using UnityEngine;

namespace EyeMaze
{
    /// <summary>틀린 것을 골랐을 때 잠깐 나타났다 사라지는 빨간 X</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class WrongMark : MonoBehaviour
    {
        [Header("시간")]
        [Tooltip("또렷하게 보이는 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 0.6f;
        [Tooltip("그 뒤 흐려져 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.3f;
        private float _elapsed;

        void Update()
        {
            _elapsed += PauseClock.DeltaTime;
            GetComponent<CanvasGroup>().alpha = 1f - Mathf.Clamp01((_elapsed - _holdSeconds) / _fadeSeconds);
            if (_elapsed >= _holdSeconds + _fadeSeconds) Hide();
        }

        /// <summary>월드 좌표 position에 X를 놓고 처음부터 다시 보인다.</summary>
        internal void ShowAt(Vector3 position)
        {
            transform.position = position;
            _elapsed = 0f;
            GetComponent<CanvasGroup>().alpha = 1f;
            gameObject.SetActive(true);
            GameSound.Play(SoundCue.LookupFail);
        }

        /// <summary>X를 바로 숨긴다.</summary>
        internal void Hide() => gameObject.SetActive(false);
    }
}

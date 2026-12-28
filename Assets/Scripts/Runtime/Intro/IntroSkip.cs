using UnityEngine;

namespace EyeMaze
{
    public class IntroSkip : MonoBehaviour
    {
        [Header("건너뛰기")]
        [SerializeField] private SkipIndicator _hint;
        [SerializeField, Min(0.1f)] private float _holdSeconds = 1f;

        public bool Skipped { get; private set; }

        void OnEnable()
        {
            Skipped = false;
            _hint.Show();
        }

        void Update()
        {
            if (Skipped) return;
            Skipped = _hint.ReadHold(Time.unscaledDeltaTime, _holdSeconds);
            if (Skipped) _hint.gameObject.SetActive(false);
        }

        void OnDisable()
        {
            _hint.gameObject.SetActive(false);
        }
    }
}

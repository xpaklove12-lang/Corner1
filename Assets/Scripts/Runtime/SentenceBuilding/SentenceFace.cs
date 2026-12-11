using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 문장 만들기 얼굴 칸의 몸 반응. 그녀에게 꺼낼 말이 완성되면 그녀가 움찔하며 잠깐 움츠러든다.
    /// 얼굴 그림의 자리와 크기는 씬에 둔 값을 기준으로 흔들기만 한다.
    /// </summary>
    public class SentenceFace : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("흔들 얼굴 그림")]
        [SerializeField] private RectTransform _face;

        [Header("움찔")]
        [Tooltip("움찔하며 떨리는 시간(초)")]
        [SerializeField] private float _flinchSeconds = 0.35f;
        [Tooltip("움찔할 때 옆으로 떨리는 폭(픽셀)")]
        [SerializeField] private float _flinchShake = 6f;
        [Tooltip("떨리는 빠르기(초당 왕복 수)")]
        [SerializeField] private float _flinchFrequency = 22f;
        [Tooltip("움찔하는 동안 몸이 움츠러드는 크기 배율")]
        [SerializeField] private float _tenseScale = 0.97f;
        [Tooltip("움츠러들고 돌아오는 시간(초)")]
        [SerializeField] private float _poseSeconds = 0.25f;

        private Vector2 _basePosition;
        private Vector3 _baseScale;
        private float _shake;
        private float _tense;

        void Awake()
        {
            _basePosition = _face.anchoredPosition;
            _baseScale = _face.localScale;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _shake = Mathf.Max(0f, _shake - dt);
            // 떨리는 동안만 움츠러들고, 떨림이 끝나면 원래 자세로 돌아온다.
            float tenseTarget = _shake > 0f ? 1f : 0f;
            _tense = Mathf.MoveTowards(_tense, tenseTarget, dt / Mathf.Max(0.01f, _poseSeconds));

            float shakeAmount = _flinchSeconds > 0f ? _shake / _flinchSeconds : 0f;
            float x = Mathf.Sin(Time.time * _flinchFrequency * Mathf.PI * 2f) * _flinchShake * shakeAmount;
            _face.anchoredPosition = _basePosition + new Vector2(x, 0f);
            _face.localScale = _baseScale * Mathf.Lerp(1f, _tenseScale, Mathf.SmoothStep(0f, 1f, _tense));
        }

        /// <summary>
        /// 그녀가 움찔한다.
        /// 입력값은 없으며, 떨림 시간을 처음부터 다시 센다.
        /// </summary>
        public void Flinch()
        {
            _shake = _flinchSeconds;
        }
    }
}

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 테두리 선들을 짧은 간격마다 제자리 근처로 조금씩 흔들어 바들바들 떨리게 보이게 한다.
    /// 씬에 저장된 선 자리를 기준으로 흔들고, 게임이 멈춰도 실제 시간으로 움직인다.
    /// </summary>
    public class TremblingFrame : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("떨게 할 테두리 선들. 선마다 따로 흔들린다")]
        [SerializeField] private RectTransform[] _lines = new RectTransform[0];

        [Header("떨림")]
        [Tooltip("선이 제자리에서 벗어나는 최대 거리(캔버스 단위)")]
        [SerializeField] private float _amplitude = 2f;
        [Tooltip("선 자리를 새로 정하는 간격(초). 짧을수록 빠르게 떤다")]
        [SerializeField] private float _interval = 0.05f;

        private Vector2[] _basePositions;
        private float _timer;
        private float _burstT;
        private float _burstAmplitude;

        void Awake()
        {
            _basePositions = new Vector2[_lines.Length];
            for (int i = 0; i < _lines.Length; i++) _basePositions[i] = _lines[i].anchoredPosition;
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.unscaledDeltaTime;
            if (_burstT > 0f) _burstT -= dt;
            _timer -= dt;
            if (_timer > 0f) return;
            _timer = Mathf.Max(0.01f, _interval);
            float amplitude = _burstT > 0f ? _burstAmplitude : _amplitude;
            for (int i = 0; i < _lines.Length; i++)
                _lines[i].anchoredPosition = _basePositions[i] + Random.insideUnitCircle * amplitude;
        }

        /// <summary>
        /// seconds초 동안 평소보다 크게 떤다.
        /// seconds와 amplitude(그동안의 최대 거리)를 사용하며, _burstT와 _burstAmplitude를 바꾼다.
        /// </summary>
        public void Burst(float seconds, float amplitude)
        {
            _burstT = seconds;
            _burstAmplitude = amplitude;
        }
    }
}

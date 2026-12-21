using UnityEngine;

namespace EyeMaze
{
    /// <summary>상담실과 빛 퍼즐에서 달튼의 눈꺼풀과 상체를 같은 박자로 움직인다.</summary>
    public sealed class DaltonIdle : MonoBehaviour
    {
        private static readonly int IDLE = Shader.PropertyToID("_Idle");

        [Header("초상화")]
        [SerializeField] private SpriteRenderer _portrait;
        [Tooltip("책상 앞에서 몸이 별도 렌더러일 때만 연결한다.")]
        [SerializeField] private SpriteRenderer _suit;

        [Header("눈 깜빡임 (초)")]
        [SerializeField, Min(1f)] private float _interval = 15f;
        [SerializeField, Min(0.01f)] private float _closeSeconds = 0.38f;
        [SerializeField, Min(0f)] private float _holdSeconds = 0.12f;
        [SerializeField, Min(0.01f)] private float _openSeconds = 0.5f;
        private float _blinkTime;

        [Header("호흡")]
        [SerializeField, Min(0.2f)] private float _breathSeconds = 4.4f;
        [SerializeField, Range(0f, 2f)] private float _breathStrength = 1f;
        [SerializeField, Range(0.25f, 0.65f)] private float _inhaleRatio = 0.42f;
        private float _phase;
        private MaterialPropertyBlock _block;

        void OnEnable()
        {
            _block = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            if (!_portrait.enabled || OpeningMonologue.IsPlaying) return;

            float dt = Time.deltaTime;
            _phase = Mathf.Repeat(_phase + dt / _breathSeconds, 3f);
            Vector4 motion = new Vector4(AdvanceBlink(dt), Breath(_phase), Breath(_phase - 0.03f), Breath(_phase - 0.06f));
            Apply(motion);
        }

        void OnDisable()
        {
            _phase = 0f;
            _blinkTime = 0f;
            if (_portrait != null) Apply(Vector4.zero);
        }

        /// <summary>deltaTime만큼 깜빡임을 진행하고 닫기, 유지, 열기 순서로 눈을 감은 비율을 반환한다.</summary>
        private float AdvanceBlink(float deltaTime)
        {
            _blinkTime += deltaTime;
            float elapsed = _blinkTime - _interval;
            if (elapsed < 0f) return 0f;
            if (elapsed < _closeSeconds) return Mathf.SmoothStep(0f, 1f, elapsed / _closeSeconds);
            float opening = elapsed - _closeSeconds - _holdSeconds;
            if (opening < _openSeconds) return Mathf.SmoothStep(1f, 0f, opening / _openSeconds);
            _blinkTime -= Mathf.Max(_interval, _closeSeconds + _holdSeconds + _openSeconds);
            return 0f;
        }

        /// <summary>phase와 들숨 비율로 세 번의 호흡에 깊이 차이를 주고 부위별 움직임 크기를 반환한다.</summary>
        private float Breath(float phase)
        {
            float t = Mathf.Repeat(phase, 1f);
            float depth = 0.94f + 0.06f * Mathf.Cos(phase * 2f * Mathf.PI / 3f);
            float rise = t < _inhaleRatio ? t / _inhaleRatio : (1f - t) / (1f - _inhaleRatio);
            return _breathStrength * depth * Mathf.SmoothStep(0f, 1f, rise);
        }

        /// <summary>motion의 눈 감김과 흉곽, 어깨, 옷의 호흡량을 표정별 속성을 유지하며 두 렌더러에 전달한다.</summary>
        private void Apply(Vector4 motion)
        {
            _portrait.GetPropertyBlock(_block);
            _block.SetVector(IDLE, motion);
            _portrait.SetPropertyBlock(_block);
            if (_suit == null) return;
            _suit.GetPropertyBlock(_block);
            _block.SetVector(IDLE, motion);
            _suit.SetPropertyBlock(_block);
        }
    }
}

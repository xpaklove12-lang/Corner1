using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 수사실 천장 형광등이 가끔 꺼질 듯 튀는 순간을 만든다. 자리에 앉아 있을 때만 틱 소리를 내고, 소리의 틱마다 실내등을 함께 어둡게 한다.
    /// 창밖 빛과 컴퓨터 화면은 그대로 둔다.
    /// </summary>
    public sealed class LightFlicker : MonoBehaviour
    {
        [Header("불빛")]
        [Tooltip("함께 깜빡일 실내등. 창밖에서 들어오는 빛은 넣지 않는다")]
        [SerializeField] private Light[] _lights;
        [Tooltip("소리가 시작된 뒤의 시간(초)마다 실내등 세기에 곱하는 배율. 소리의 틱 시각에 맞춰 둔 값이라, 소리를 바꾸면 함께 고친다")]
        [SerializeField] private AnimationCurve _brightness = AnimationCurve.Constant(0f, 1f, 1f);
        [Tooltip("소리가 스피커로 나오기까지 걸리는 만큼 불빛을 늦추는 시간(초)")]
        [SerializeField, Min(0f)] private float _lightDelaySeconds = 0.05f;

        [Header("언제")]
        [SerializeField] private OptographerStation _station;
        [Tooltip("다음에 튈 때까지 자리에서 보내는 가장 짧은 시간과 가장 긴 시간(초)")]
        [SerializeField, Min(1f)] private float _minGapSeconds = 60f;
        [SerializeField, Min(1f)] private float _maxGapSeconds = 130f;
        private float[] _baseIntensities;
        private float _wait;
        private float _elapsed;
        private bool _flickering;

        void Awake()
        {
            _baseIntensities = new float[_lights.Length];
            for (int i = 0; i < _lights.Length; i++) _baseIntensities[i] = _lights[i].intensity;
        }

        void OnEnable() => Rest();

        void Update()
        {
            if (_flickering) Flicker();
            else if (_station.AtSeat && !OptionsWindow.BlocksInput) Wait();
        }

        void OnDisable() => SetBrightness(1f);

        /// <summary>
        /// 다음에 튈 때까지 기다릴 시간을 새로 정하고 깜빡임을 끝낸다.
        /// _minGapSeconds와 _maxGapSeconds를 사용하며, _wait와 _flickering을 바꾼다.
        /// </summary>
        private void Rest()
        {
            _flickering = false;
            _wait = Random.Range(_minGapSeconds, _maxGapSeconds);
        }

        /// <summary>
        /// 자리에서 보낸 시간만큼 기다림을 줄이고, 다 지나면 틱 소리를 내며 깜빡임을 시작한다.
        /// 흐른 시간을 사용하며, _wait와 _elapsed, _flickering을 바꾼다.
        /// </summary>
        private void Wait()
        {
            _wait -= PauseClock.DeltaTime;
            if (_wait > 0f) return;
            _elapsed = -_lightDelaySeconds;
            _flickering = true;
            GameSound.Play(SoundCue.LightFlicker);
        }

        /// <summary>
        /// 소리와 같은 시간을 따라가며 실내등을 줄였다 되돌린다. 시작한 뒤에는 자리를 떠나도 소리와 함께 끝까지 간다.
        /// _brightness와 흐른 시간을 사용하며, 실내등 세기를 바꾸고 끝나면 다시 기다린다.
        /// </summary>
        private void Flicker()
        {
            _elapsed += PauseClock.DeltaTime;
            if (_elapsed < _brightness[_brightness.length - 1].time)
            {
                SetBrightness(_brightness.Evaluate(Mathf.Max(0f, _elapsed)));
                return;
            }
            SetBrightness(1f);
            Rest();
        }

        /// <summary>
        /// 실내등을 씬에 저장된 세기의 level배로 맞춘다.
        /// level과 _baseIntensities를 사용하며, 실내등 세기를 바꾼다.
        /// </summary>
        private void SetBrightness(float level)
        {
            for (int i = 0; i < _lights.Length; i++) _lights[i].intensity = _baseIntensities[i] * level;
        }
    }
}

using UnityEngine;

namespace EyeMaze
{
    [ExecuteAlways]
    [RequireComponent(typeof(Light), typeof(MeshFilter), typeof(MeshRenderer))]
    public class SpotLightBeam : MonoBehaviour
    {
        private static readonly int BEAM_COLOR = Shader.PropertyToID("_BeamColor");
        private static readonly int INTENSITY = Shader.PropertyToID("_Intensity");
        private static readonly int BEAM_RANGE = Shader.PropertyToID("_BeamRange");
        private static readonly int TAN_HALF_ANGLE = Shader.PropertyToID("_TanHalfAngle");
        private static readonly int START_RADIUS = Shader.PropertyToID("_StartRadius");
        private static readonly int FADE_POWER = Shader.PropertyToID("_FadePower");
        private static readonly int EDGE_POWER = Shader.PropertyToID("_EdgePower");
        private static readonly int DOT_PATTERN = Shader.PropertyToID("_DotPattern");
        private static readonly int DOT_SIZE = Shader.PropertyToID("_DotSize");

        [Header("빛줄기")]
        [Tooltip("빛줄기의 밝기. 조명의 Intensity와 따로 조절한다.")]
        [SerializeField, Range(0f, 2f)] private float _intensity = 0.3f;
        [Tooltip("조명 위치에서 빛줄기가 시작하는 반지름.")]
        [SerializeField, Min(0f)] private float _startRadius = 0.1f;
        [Tooltip("클수록 멀리 가기 전에 사라진다.")]
        [SerializeField, Range(0.1f, 5f)] private float _fadePower = 1.5f;
        [Tooltip("클수록 옆 가장자리가 부드럽다.")]
        [SerializeField, Range(0.1f, 8f)] private float _edgePower = 2f;

        [Header("점무늬")]
        [SerializeField] private bool _dotPattern;
        [SerializeField, Range(1f, 8f)] private float _dotSize = 2f;

        [Header("에디터")]
        [Tooltip("켜면 Play를 누르지 않아도 빛줄기가 보인다.")]
        [SerializeField] private bool _previewInEditMode;

        private Light _light;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;

        void OnEnable()
        {
            _light = GetComponent<Light>();
            _renderer = GetComponent<MeshRenderer>();
            _block = new MaterialPropertyBlock();
            ApplyBeam();
        }

        void LateUpdate()
        {
            ApplyBeam();
        }

        void OnDisable()
        {
            _renderer.forceRenderingOff = true;
        }

        /// <summary>
        /// 조명의 상태를 빛줄기에 옮긴다.
        /// 조명의 켜짐, 종류, 각도, 거리, 색과 Inspector 설정을 사용하며, 렌더러의 표시 여부와 범위, 머티리얼 값을 바꾼다.
        /// </summary>
        private void ApplyBeam()
        {
            bool isVisible = _light.enabled && _light.type == LightType.Spot && (Application.isPlaying || _previewInEditMode);
            _renderer.forceRenderingOff = !isVisible;
            if (!isVisible) return;

            float tanHalfAngle = Mathf.Tan(_light.spotAngle * 0.5f * Mathf.Deg2Rad);
            float endRadius = _startRadius + _light.range * tanHalfAngle;

            // 셰이더가 정점을 옮기므로 화면 밖 판정에 쓸 범위를 원뿔 크기로 맞춘다. 이 값들은 씬에 저장되지 않는다.
            _renderer.localBounds = new Bounds(
                Vector3.forward * (_light.range * 0.5f),
                new Vector3(endRadius * 2f, endRadius * 2f, _light.range));

            _block.SetColor(BEAM_COLOR, _light.color);
            _block.SetFloat(INTENSITY, _intensity);
            _block.SetFloat(BEAM_RANGE, _light.range);
            _block.SetFloat(TAN_HALF_ANGLE, tanHalfAngle);
            _block.SetFloat(START_RADIUS, _startRadius);
            _block.SetFloat(FADE_POWER, _fadePower);
            _block.SetFloat(EDGE_POWER, _edgePower);
            _block.SetFloat(DOT_PATTERN, _dotPattern ? 1f : 0f);
            _block.SetFloat(DOT_SIZE, _dotSize);
            _renderer.SetPropertyBlock(_block);
        }
    }
}

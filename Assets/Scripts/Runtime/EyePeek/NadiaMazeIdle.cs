using UnityEngine;

namespace EyeMaze
{
    public sealed class NadiaMazeIdle : MonoBehaviour
    {
        private static readonly int IdleId = Shader.PropertyToID("_Idle");
        private static readonly int BowId = Shader.PropertyToID("_Bow");
        private static readonly int ReflectionId = Shader.PropertyToID("_Reflection");
        private static readonly int PortraitMatrix = Shader.PropertyToID("_WorldToPortrait");
        private static readonly int CoverTint = Shader.PropertyToID("_CoverTint");
        private static readonly int EntryLine = Shader.PropertyToID("_EntryLine");

        [Header("눈꺼풀 합성")]
        private MeshRenderer _cover;
        private Material _originalCover;
        private MaterialPropertyBlock _coverBlock;

        [Header("눈 미로와 배경 초상화")]
        [SerializeField] private RingMazePlayer _player;
        [SerializeField] private SpriteRenderer _portrait;
        [Tooltip("미로 눈의 중심에서 가로 거리별로 덮개가 가릴 높이. 마지막 점은 눈꼬리 위치다.")]
        [SerializeField] private AnimationCurve _coverOutline = new AnimationCurve(
            new Keyframe(0f, 3.7f, 0f, 0f),
            new Keyframe(1f, 3.5f, -0.32f, -0.32f),
            new Keyframe(2f, 2.99f, -0.55f, -0.55f),
            new Keyframe(3f, 2.28f, -0.8f, -0.8f),
            new Keyframe(4f, 1.32f, -0.98f, -0.98f),
            new Keyframe(5.22f, 0f, -1.1f, -1.1f));

        [Header("첫 미로 진입")]
        [SerializeField, Min(0.01f)] private float _liftSeconds = 1.1f;
        [SerializeField, Min(0.01f)] private float _traceWidth = 0.052f;
        [SerializeField, Min(0.1f)] private float _traceHalfSpan = 5.072f;
        [SerializeField, Min(0.01f)] private float _entryOpenSeconds = 0.8f;
        [Tooltip("고개를 드는 시간 중 두 눈을 뜨기 시작할 지점. 0이면 동시에 시작하고 1이면 다 든 뒤 시작한다.")]
        [SerializeField, Range(0f, 1f)] private float _openStartRatio = 0.5f;
        [Tooltip("눈을 뜨는 시간 중 파동과 동공 봉인을 시작할 지점. 0이면 눈을 뜨기 시작할 때, 1이면 다 떴을 때다.")]
        [SerializeField, Range(0f, 1f)] private float _rippleStartRatio = 0.25f;
        [SerializeField, Range(0f, 1.4f)] private float _bowStrength = 1f;
        private float _entryTime;

        [Header("깜박임 (초)")]
        [SerializeField, Min(1f)] private float _interval = 15f;
        [SerializeField, Min(0.01f)] private float _closeSeconds = 0.38f;
        [SerializeField, Min(0f)] private float _holdSeconds = 0.12f;
        [SerializeField, Min(0.01f)] private float _openSeconds = 0.5f;

        [Header("눈동자와 미로 중심 반사광")]
        [Tooltip("일반 깜박임을 마친 뒤 반사광이 보이는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _reflectionSeconds = 0.85f;
        [SerializeField, Range(0f, 1f)] private float _reflectionStrength = 0.68f;
        [Tooltip("첫 미로가 맺히는 동안 파란빛이 한 번 일렁이는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _entryPulseSeconds = 0.95f;
        [Tooltip("마지막 테두리가 완성되기 전 반사광이 서서히 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _entryFadeSeconds = 0.24f;
        private bool _entryReflection;
        private float _reflectionPhase = 1f;
        private float _previousClosed;

        [Header("호흡")]
        [SerializeField, Min(0.2f)] private float _breathSeconds = 4.4f;
        [SerializeField, Range(0f, 2f)] private float _breathStrength = 1f;

        [Header("머리카락")]
        [Tooltip("호흡에 따라 흔들리는 옆머리와 머리끝의 세기. 0이면 멈춘다.")]
        [SerializeField, Range(0f, 2f)] private float _hairStrength = 1f;
        private MaterialPropertyBlock _block;
        private float _elapsed;
        private float _breathPhase;

        public AnimationCurve CoverOutline => _coverOutline;
        public bool Entering { get; private set; }
        public bool WaitingForRipple => Entering && _entryTime < _liftSeconds * _openStartRatio + _entryOpenSeconds * _rippleStartRatio;
        private float EntryOpening => Mathf.Clamp01((_entryTime - _liftSeconds * _openStartRatio) / _entryOpenSeconds);

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _coverBlock = new MaterialPropertyBlock();
        }

        /// <summary>디렉터 활성 여부에 따라 연결된 플레이어의 진입 대상을 등록하거나 해제한다.</summary>
        public void RegisterEntry(bool active)
        {
            if (_player != null) _player.EntryPortrait = active ? this : null;
            if (!active) Entering = false;
        }

        void OnDisable()
        {
            DrawOnCover(null);
            Entering = false;
            _block.SetFloat(BowId, 0f);
            _block.SetFloat(ReflectionId, 0f);
            if (_player != null) _player.SetPupilReflection(0f);
            _previousClosed = 0f;
            _entryReflection = false;
            _reflectionPhase = 1f;
            _elapsed = 0f;
            _breathPhase = 0f;
            _portrait.SetPropertyBlock(null);
        }

        /// <summary>
        /// cover의 닫힌 영역에 초상화의 현재 좌표와 움직임을 합성하고, 사용이 끝나면 기존 재질을 복구한다.
        /// </summary>
        public void DrawOnCover(MeshRenderer cover)
        {
            if (cover == null || !cover.enabled || !_portrait.enabled) cover = null;
            if (_cover != cover)
            {
                if (_cover != null)
                {
                    _cover.sharedMaterial = _originalCover;
                    _cover.SetPropertyBlock(null);
                }
                _cover = cover;
                if (cover != null)
                {
                    _originalCover = cover.sharedMaterial;
                    cover.sharedMaterial = _portrait.sharedMaterial;
                }
            }
            if (cover == null) return;

            Bounds bounds = _portrait.sprite.bounds;
            Vector3 scale = new Vector3((_portrait.flipX ? -1f : 1f) / bounds.size.x,
                (_portrait.flipY ? -1f : 1f) / bounds.size.y, 1f);
            Matrix4x4 uv = Matrix4x4.Translate(new Vector3(0.5f, 0.5f, 0f)) * Matrix4x4.Scale(scale);
            _portrait.GetPropertyBlock(_coverBlock);
            _coverBlock.SetMatrix(PortraitMatrix, uv * _portrait.transform.worldToLocalMatrix);
            _coverBlock.SetColor(CoverTint, _portrait.color);
            float open = Mathf.SmoothStep(0f, 1f, EntryOpening);
            _coverBlock.SetVector(EntryLine, Entering ? new Vector4(1f, open, _traceHalfSpan, _traceWidth) : Vector4.zero);
            cover.SetPropertyBlock(_coverBlock);
        }

        /// <summary>
        /// 첫 진입 요청으로 고개를 숙인 상태에서 시작하도록 타이머와 상태를 초기화한다.
        /// </summary>
        public void BeginEntry()
        {
            _previousClosed = 1f;
            _entryReflection = false;
            _reflectionPhase = 1f;
            _entryTime = 0f;
            _breathPhase = 0f;
            _elapsed = 0f;
            Entering = true;
        }

        /// <summary>
        /// deltaTime으로 진입을 진행하고 고개를 든 비율을 lift에, 두 눈의 닫힘 비율을 반환값에 담는다.
        /// </summary>
        private float AdvanceEntry(float deltaTime, out float lift)
        {
            _entryTime += deltaTime;
            lift = Mathf.SmoothStep(0f, 1f, _entryTime / _liftSeconds);
            float opening = EntryOpening;
            Entering = _entryTime < _liftSeconds || opening < 1f;
            return Mathf.SmoothStep(1f, 0f, opening);
        }

        /// <summary>
        /// deltaTime만큼 진입부터 대기까지 호흡과 머리카락을 이어서 움직인다.
        /// 초상화의 재질 값을 갱신하고 미로 눈에도 적용할 닫힘 비율을 반환한다.
        /// </summary>
        public float Advance(float deltaTime)
        {
            if (_player == null) return 0f;
            if (!_player.isActiveAndEnabled)
            {
                _player.SetPupilReflection(0f);
                _entryReflection = false;
                _reflectionPhase = 1f;
                _previousClosed = 0f;
                _block.SetFloat(ReflectionId, 0f);
                _portrait.SetPropertyBlock(_block);
                return 0f;
            }

            float lift = 1f;
            bool entryFrame = Entering;
            float closed = entryFrame ? AdvanceEntry(deltaTime, out lift) : AdvanceBlink(deltaTime);
            if (_previousClosed > 0.15f && closed <= 0.15f)
            {
                _entryReflection = entryFrame;
                _reflectionPhase = 0f;
            }
            _previousClosed = closed;
            // 모션 한 주기에는 강도가 다른 호흡 세 번이 들어 있다.
            _breathPhase = Mathf.Repeat(_breathPhase + deltaTime / (3f * _breathSeconds), 1f);
            _block.SetFloat(BowId, _bowStrength * (1f - lift));
            _block.SetVector(IdleId, new Vector4(closed, _breathStrength, _breathPhase, _hairStrength * lift));
            return closed;
        }

        /// <summary>
        /// 미로 갱신 뒤 deltaTime만큼 반사광을 진행해 초상화와 미로 동공에 같은 밝기를 적용한다.
        /// </summary>
        public void ApplyReflection(float deltaTime)
        {
            if (_player == null || !_player.isActiveAndEnabled) return;
            float reflection = AdvanceReflection(deltaTime);
            _player.SetPupilReflection(reflection);
            _block.SetFloat(ReflectionId, reflection);
            _portrait.SetPropertyBlock(_block);
        }

        /// <summary>
        /// deltaTime으로 반사광 위상을 진행하고 첫 미로의 남은 생성 시간이나 일반 깜박임 주기에 맞춘 밝기를 반환한다.
        /// </summary>
        private float AdvanceReflection(float deltaTime)
        {
            if (_entryReflection)
            {
                float remaining = _player.IntroBuildSecondsRemaining;
                if (remaining <= 0f)
                {
                    _entryReflection = false;
                    _reflectionPhase = 1f;
                    return 0f;
                }

                _reflectionPhase += deltaTime / _entryPulseSeconds;
                float rise = Mathf.SmoothStep(0f, 1f, _reflectionPhase / 0.22f);
                float pulse = 0.84f + 0.16f * Mathf.Sin(_reflectionPhase * 2f * Mathf.PI);
                float fade = Mathf.SmoothStep(0f, 1f, remaining / _entryFadeSeconds);
                return _reflectionStrength * rise * pulse * fade;
            }

            _reflectionPhase = Mathf.Clamp01(_reflectionPhase + deltaTime / _reflectionSeconds);
            float envelope = Mathf.Min(_reflectionPhase / 0.22f, (1f - _reflectionPhase) / 0.78f);
            return Mathf.SmoothStep(0f, _reflectionStrength, envelope);
        }

        /// <summary>
        /// 퍼즐 조작 중에만 deltaTime으로 자동 깜박임 주기를 세고 두 눈의 닫힘 비율을 반환한다.
        /// </summary>
        private float AdvanceBlink(float deltaTime)
        {
            if (_player.KeepEyesOpen || (!_player.IsOnNode && !_player.IsFlying))
            {
                _elapsed = 0f;
                return 0f;
            }

            _elapsed += deltaTime;
            float blink = 0f;
            float time = _elapsed - _interval;
            if (time >= 0f)
            {
                float opening = time - _closeSeconds - _holdSeconds;
                blink = Mathf.SmoothStep(0f, 1f, time / _closeSeconds)
                      - Mathf.SmoothStep(0f, 1f, opening / _openSeconds);
                if (opening >= _openSeconds) _elapsed -= _interval;
            }

            return blink;
        }
    }
}

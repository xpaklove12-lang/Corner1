using UnityEngine;

namespace EyeMaze
{
    public sealed class TalkInkTrace : MonoBehaviour
    {
        private const int SPARKS_PER_SIDE = 60;
        private const int TRAIL_QUAD = 1 + SPARKS_PER_SIDE * 2;
        private const int QUADS = TRAIL_QUAD + 1 + SPARKS_PER_SIDE;
        private static readonly int PhaseId = Shader.PropertyToID("_Phase");
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");
        private static readonly int AfterglowId = Shader.PropertyToID("_Afterglow");

        [Header("대화와 배경")]
        [SerializeField] private ClientTalk _talk;
        [SerializeField] private MeshRenderer _trace;

        [Header("먹빛 흐름")]
        [SerializeField, Min(0.1f)] private float _period = 7.2f;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.6f;
        [SerializeField, Range(0f, 2f)] private float _strength = 1f;
        [Tooltip("화면 너비에 대한 먹빛 꼬리의 길이")]
        [SerializeField, Range(0.2f, 1f)] private float _trailLength = 0.72f;
        [Tooltip("화면 높이에 대한 먹빛의 전체 두께")]
        [SerializeField, Range(0.04f, 0.6f)] private float _trailHeight = 0.28f;
        [Tooltip("대화 첫 화면부터 양끝에 깔리는 잔광과 부유 입자의 강도. 0이면 잔광을 끈다.")]
        [SerializeField, Range(0f, 1f)] private float _afterglowStrength = 0.30f;
        [SerializeField, Range(0f, 1f)] private float _startPhase = 0.55f;

        [Header("위아래 빛 알갱이")]
        [SerializeField, Range(0f, 0.3f)] private float _sparkSpread = 0.125f;
        [SerializeField, Range(0f, 3f)] private float _sparkSize = 1f;
        [SerializeField, Range(0f, 2f)] private float _sparkStrength = 1f;
        private readonly Vector3[] _vertices = new Vector3[QUADS * 4];
        private readonly Vector3[] _seeds = new Vector3[QUADS];
        private MeshFilter _filter;
        private Mesh _original;
        private Mesh _mesh;
        private MaterialPropertyBlock _properties;
        private float _phase;
        private float _fade;

        void Awake()
        {
            _properties = new MaterialPropertyBlock();
            _filter = _trace.GetComponent<MeshFilter>();
            _original = _filter.sharedMesh;
            BuildTrace();
        }

        void OnEnable()
        {
            _filter.sharedMesh = _mesh;
        }

        /// <summary>
        /// 먹빛과 양방향 입자의 개수에 맞춰 사각형과 고유한 이동값을 한 번 만들어 메시를 준비한다.
        /// </summary>
        private void BuildTrace()
        {
            var uv = new Vector2[_vertices.Length];
            var indices = new int[QUADS * 6];
            var random = new System.Random(351);
            for (int i = 0; i < QUADS; i++)
            {
                int v = i * 4;
                int t = i * 6;
                uv[v] = Vector2.zero;
                uv[v + 1] = Vector2.right;
                uv[v + 2] = Vector2.one;
                uv[v + 3] = Vector2.up;
                indices[t] = indices[t + 3] = v;
                indices[t + 1] = v + 1;
                indices[t + 2] = indices[t + 4] = v + 2;
                indices[t + 5] = v + 3;
                _seeds[i] = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
            }
            _mesh = new Mesh { name = "대화 먹빛과 잔광" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.uv = uv;
            _mesh.triangles = indices;
            _mesh.bounds = _original.bounds;
        }

        /// <summary>
        /// 화면 중심 기준 위치와 반폭, 반높이, 입자의 밝기를 받아 index의 꼭짓점 네 개를 갱신한다.
        /// </summary>
        private void PlaceQuad(int index, float x, float y, float w, float h, float light)
        {
            int v = index * 4;
            _vertices[v] = new Vector3(x - w, y - h, light);
            _vertices[v + 1] = new Vector3(x + w, y - h, light);
            _vertices[v + 2] = new Vector3(x + w, y + h, light);
            _vertices[v + 3] = new Vector3(x - w, y + h, light);
        }

        /// <summary>
        /// 현재 주기와 꼬리 길이로 먹빛과 위아래 입자를 옮기고, 화면 전체의 잔광과 부유 입자를 갱신한다.
        /// </summary>
        private void MoveTrace()
        {
            float head = Mathf.Lerp(-0.5f, 0.5f + _trailLength, _phase);
            PlaceQuad(0, head - _trailLength * 0.5f, 0f, _trailLength * 0.5f, _trailHeight * 0.5f, -1f);
            for (int i = 1; i < TRAIL_QUAD; i++)
            {
                Vector3 seed = _seeds[i];
                float age = Mathf.Repeat(seed.x + _phase * (3f + seed.z), 1f);
                float side = i % 2 == 0 ? 1f : -1f;
                float x = head - _trailLength * (0.24f + 0.07f * seed.y + age * (0.42f + 0.19f * seed.z));
                float y = side * _sparkSpread * (0.38f + seed.y * 0.62f) * age * (2f - age);
                float size = _sparkSize * (0.0028f + 0.004f * seed.z);
                float light = _sparkStrength * (0.45f + 0.55f * seed.z) * 4f * age * (1f - age);
                PlaceQuad(i, x, y, size, size, light);
            }

            _properties.SetFloat(AfterglowId, _afterglowStrength);
            PlaceQuad(TRAIL_QUAD, 0f, 0f, 0.5f, _trailHeight * 0.5f, -2f);
            for (int i = TRAIL_QUAD + 1; i < QUADS; i++)
            {
                Vector3 seed = _seeds[i];
                float t = Time.time * (0.65f + seed.z) + seed.y * 2f * Mathf.PI;
                float y = _sparkSpread * ((seed.y - 0.5f) * 1.3f + 0.12f * Mathf.Sin(t));
                float size = _sparkSize * (0.0025f + 0.003f * seed.z);
                float light = _afterglowStrength * _sparkStrength * (0.45f + 0.28f * Mathf.Cos(t));
                PlaceQuad(i, seed.x - 0.5f, y, size, size, light);
            }
            _mesh.vertices = _vertices;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            bool talking = _talk != null && _talk.IsPlaying;
            if (talking && _fade <= 0f) _phase = _startPhase;
            _fade = talking ? 1f : Mathf.MoveTowards(_fade, 0f, dt / _fadeSeconds);
            _trace.enabled = _fade > 0f;
            if (!_trace.enabled)
            {
                return;
            }

            _phase = Mathf.Repeat(_phase + dt / _period, 1f);
            MoveTrace();
            _properties.SetFloat(PhaseId, _phase);
            _properties.SetFloat(StrengthId, _strength * Mathf.SmoothStep(0f, 1f, _fade));
            _trace.SetPropertyBlock(_properties);
        }

        void OnDisable()
        {
            _trace.enabled = false;
            _filter.sharedMesh = _original;
            _phase = _fade = 0f;
        }

        void OnDestroy()
        {
            Destroy(_mesh);
        }
    }
}

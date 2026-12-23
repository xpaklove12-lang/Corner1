using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 다 푼 한붓그리기 그림을 먼지로 흩뜨린다. 동공에서 파동이 바깥으로 퍼지고, 파동이 닿은 선부터 먼지가 되어 사라진다.
    /// 링 미로가 부서지는 장면과 같은 모양이다. 이 오브젝트의 원점이 홍채 중심이다.
    /// </summary>
    public class IrisStrokeShatter : MonoBehaviour
    {
        private const int RIPPLE_SEGMENTS = 96;
        private const float RIPPLE_FADE_TAIL = 0.25f;
        private const int MAX_GRAINS = 20000;

        [Header("연결")]
        [Tooltip("파동과 먼지를 그리는 재질")]
        [SerializeField] private Material _material;

        [Header("파동")]
        [Tooltip("파동이 동공에서 바깥 끝까지 가는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _rippleSeconds = 0.6f;
        [SerializeField, Min(0.01f)] private float _rippleWidth = 0.12f;
        [SerializeField] private Color _rippleColor = new Color(0.7f, 0.73f, 0.75f, 1f);

        [Header("먼지")]
        [Tooltip("선의 길이 1마다 날리는 먼지 알갱이 수")]
        [SerializeField, Min(1f)] private float _dustPerLength = 30f;
        [Tooltip("먼지를 날린 선이 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _lineFadeSeconds = 0.12f;
        [Tooltip("먼지 알갱이가 남아 있는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _dustSeconds = 1.4f;
        [Tooltip("먼지 알갱이가 흩어지는 빠르기")]
        [SerializeField, Min(0f)] private float _dustSpeed = 0.25f;
        [Tooltip("먼지 알갱이가 가라앉는 정도 (중력 배율)")]
        [SerializeField, Min(0f)] private float _dustFall = 0.03f;
        [SerializeField, Min(0.001f)] private float _dustSize = 0.07f;

        [Header("그리는 순서")]
        [Tooltip("파동과 먼지의 Sorting Order")]
        [SerializeField] private int _sortingOrder = 7;

        private GameObject _drawing;
        private readonly List<Piece> _pieces = new List<Piece>();
        private LineRenderer _ripple;
        private ParticleSystem _dust;
        private float _fromRadius;
        private float _toRadius;
        private float _time;

        /// <summary>그림이 흩어지는 중인지</summary>
        public bool IsPlaying => _drawing != null;

        void Awake()
        {
            _ripple = MakeRipple();
            _dust = MakeDust();
        }

        void Update()
        {
            if (IsPlaying) Advance(Time.deltaTime);
        }

        /// <summary>
        /// 그림을 넘겨받아 흩뜨리기 시작하고 미로가 흩어지는 소리를 낸다.
        /// 그림 묶음 drawing, 파동이 출발할 반지름 fromRadius, 끝날 반지름 toRadius를 사용하며, 이 장면의 상태를 모두 바꾼다. 다 흩어지면 drawing을 지운다.
        /// </summary>
        public void Play(GameObject drawing, float fromRadius, float toRadius)
        {
            _drawing = drawing;
            _fromRadius = fromRadius;
            _toRadius = toRadius;
            _time = 0f;
            _pieces.Clear();
            foreach (LineRenderer line in drawing.GetComponentsInChildren<LineRenderer>())
            {
                if (line.enabled && line.widthMultiplier > 0f) _pieces.Add(new Piece(line, transform, toRadius));
            }
            _ripple.enabled = true;
            GameSound.Play(SoundCue.MazeRipple);
            Advance(0f);
        }

        /// <summary>
        /// 장면을 한 프레임 진행한다. 파동을 키우고, 파동이 닿은 선을 먼지로 바꾸며 옅어지게 한다. 다 사라지면 그림을 지운다.
        /// 지난 시간 seconds와 파동, 먼지 설정을 사용하며, _time, _ripple, _pieces, _dust, _drawing을 바꾼다.
        /// </summary>
        private void Advance(float seconds)
        {
            _time += seconds;
            float t = Mathf.Clamp01(_time / _rippleSeconds);
            // 파동은 처음에 빠르고 바깥으로 갈수록 느려진다.
            float radius = Mathf.Lerp(_fromRadius, _toRadius, 1f - (1f - t) * (1f - t));
            Shapes.SetCircle(_ripple, radius, RIPPLE_SEGMENTS);
            Color ripple = _rippleColor;
            ripple.a *= Mathf.Clamp01((1f - t) / RIPPLE_FADE_TAIL);
            Shapes.SetColor(_ripple, ripple);

            foreach (Piece piece in _pieces)
            {
                if (piece.HitAt < 0f && radius >= piece.Distance)
                {
                    piece.HitAt = _time;
                    EmitDust(piece);
                }
                if (piece.HitAt < 0f) continue;
                Color color = piece.Color;
                color.a *= 1f - Mathf.Clamp01((_time - piece.HitAt) / _lineFadeSeconds);
                Shapes.SetColor(piece.Line, color);
            }

            if (_time < _rippleSeconds + _lineFadeSeconds) return;
            _ripple.enabled = false;
            _pieces.Clear();
            Destroy(_drawing);
            _drawing = null;
        }

        /// <summary>
        /// 선 하나를 따라 그 색의 먼지 알갱이를 고르게 날린다.
        /// piece의 점과 색, 먼지 설정을 사용하며, _dust에 알갱이를 내보낸다.
        /// </summary>
        private void EmitDust(Piece piece)
        {
            for (int i = 1; i < piece.Points.Length; i++)
            {
                Vector3 from = piece.Points[i - 1];
                Vector3 to = piece.Points[i];
                float amount = Vector3.Distance(from, to) * _dustPerLength;
                // 짧은 마디는 알갱이 하나보다 적으므로 남은 몫만큼의 확률로 하나를 더 날린다.
                int count = Mathf.FloorToInt(amount) + (Random.value < amount % 1f ? 1 : 0);
                for (int k = 0; k < count; k++)
                {
                    var grain = new ParticleSystem.EmitParams
                    {
                        position = Vector3.Lerp(from, to, Random.value),
                        velocity = Random.insideUnitCircle * _dustSpeed,
                        startLifetime = _dustSeconds * Random.Range(0.6f, 1.3f),
                        startSize = _dustSize * Random.Range(0.7f, 1.8f),
                        startColor = piece.Color,
                    };
                    _dust.Emit(grain, 1);
                }
            }
        }

        /// <summary>
        /// 동공에서 퍼질 파동 선을 숨긴 채 자식으로 만든다.
        /// _material, _rippleWidth, _sortingOrder를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer MakeRipple()
        {
            var go = new GameObject("파동");
            go.transform.SetParent(transform, false);
            go.layer = gameObject.layer;
            LineRenderer ripple = Shapes.Ensure(go, _material, 2);
            ripple.widthMultiplier = _rippleWidth;
            ripple.sortingOrder = _sortingOrder;
            ripple.enabled = false;
            return ripple;
        }

        /// <summary>
        /// 점점 투명해지고 작아지는 먼지 파티클을 자식으로 만든다. 알갱이는 EmitDust가 내보낸다.
        /// _material, _dustFall, _sortingOrder를 사용하며, 만든 ParticleSystem을 반환한다.
        /// </summary>
        private ParticleSystem MakeDust()
        {
            var go = new GameObject("먼지");
            go.transform.SetParent(transform, false);
            go.layer = gameObject.layer;
            ParticleSystem dust = go.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = dust.main;
            main.playOnAwake = false;
            main.maxParticles = MAX_GRAINS;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = _dustFall;
            ParticleSystem.EmissionModule emission = dust.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = dust.shape;
            shape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule fade = dust.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystem.SizeOverLifetimeModule shrink = dust.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            ParticleSystemRenderer dustRenderer = go.GetComponent<ParticleSystemRenderer>();
            dustRenderer.sharedMaterial = _material;
            dustRenderer.sortingOrder = _sortingOrder;
            return dust;
        }

        /// <summary>
        /// 흩어질 선 하나. 처음 색, 월드 자리의 점들, 홍채 중심에서의 평균 거리, 파동이 닿은 때를 기억한다.
        /// </summary>
        private class Piece
        {
            public LineRenderer Line { get; }
            public Color Color { get; }
            public Vector3[] Points { get; }
            public float Distance { get; }
            // 파동이 닿은 때(초). 음수면 아직 닿지 않았다.
            public float HitAt { get; set; } = -1f;

            /// <summary>
            /// 선의 지금 모양을 기억한다.
            /// line, 홍채 중심 center, 파동이 닿는 가장 먼 거리 reach를 사용하며, Line, Color, Points, Distance를 정한다.
            /// </summary>
            public Piece(LineRenderer line, Transform center, float reach)
            {
                Line = line;
                Color = line.startColor;
                Points = new Vector3[line.positionCount];
                line.GetPositions(Points);
                float sum = 0f;
                for (int i = 0; i < Points.Length; i++)
                {
                    Points[i] = line.transform.TransformPoint(Points[i]);
                    sum += ((Vector2)center.InverseTransformPoint(Points[i])).magnitude;
                }
                Distance = Mathf.Min(sum / Points.Length, reach);
            }
        }
    }
}

using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로의 스테이지가 바뀌는 장면을 맡는다. 동공에서 파동이 바깥으로 퍼지며 옛 미로 선을 먼지로 흩뜨리고,
    /// 파동이 끝나면 새 스테이지 미로가 굵고 옅은 선에서 가늘고 짙은 선으로 초점이 맞듯 나타난다. 마지막 스테이지 뒤에는 새 미로 없이 옛 미로만 흩어진다.
    /// 장면은 플레이어가 Begin, Tick, Stop으로 진행한다.
    /// </summary>
    public class RingMazeStageChange : MonoBehaviour
    {
        // 파동 선의 원 조각 수와 끝에서 투명해지는 구간
        private const int RIPPLE_SEGMENTS = 96;
        private const float RIPPLE_FADE_TAIL = 0.25f;

        // 옛 미로 선 하나와 처음 색, 먼지를 날릴 월드 좌표 점들, 미로 가운데에서 점들까지의 평균 거리, 먼지가 된 시점(음수면 아직)
        private struct Ghost
        {
            public LineRenderer Line;
            public Color Color;
            public Vector3[] Points;
            public float Mid;
            public float DustAt;
        }

        [Header("연결")]
        [SerializeField] private RingMaze _maze;

        [Header("파동")]
        [Tooltip("파동이 동공에서 미로 바깥 테두리까지 가는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _rippleSeconds = 0.6f;
        [Tooltip("파동 선 굵기. 미로 벽 굵기에 대한 배율")]
        [SerializeField, Min(0.1f)] private float _rippleWidthScale = 1.5f;
        [Tooltip("파동 선의 진하기 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _rippleAlpha = 1f;

        [Header("먼지")]
        [Tooltip("옛 미로 선의 길이 1마다 날리는 먼지 알갱이 수")]
        [SerializeField, Min(1f)] private float _dustPerLength = 30f;
        [Tooltip("먼지를 날린 옛 미로 선이 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _dustLineFadeSeconds = 0.12f;
        [Tooltip("먼지 알갱이가 남아 있는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _dustSeconds = 1.4f;
        [Tooltip("먼지 알갱이가 흩어지는 빠르기")]
        [SerializeField, Min(0f)] private float _dustSpeed = 0.1f;
        [Tooltip("먼지 알갱이가 가라앉는 정도 (중력 배율)")]
        [SerializeField, Min(0f)] private float _dustFall = 0.015f;
        [Tooltip("먼지 알갱이 크기. 미로 벽 굵기에 대한 배율")]
        [SerializeField, Min(0.1f)] private float _dustSizeScale = 1f;

        [Header("새 미로")]
        [Tooltip("파동이 바깥 테두리에 닿은 뒤 새 미로가 나타나기 시작하기까지의 시간(초). 옛 선이 사라지는 시간보다 짧으면 그 시간을 쓴다")]
        [SerializeField, Min(0f)] private float _appearDelaySeconds = 0.15f;
        [Tooltip("새 미로가 다 나타나는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _appearSeconds = 0.9f;
        [Tooltip("새 미로가 보이기 시작할 때의 선 굵기 배율. 나타나며 1로 가늘어진다")]
        [SerializeField, Min(1f)] private float _appearWidthScale = 3f;

        [Header("그리기")]
        [Tooltip("파동과 먼지의 Sorting Order. 미로 선 위, 플레이어 궤적 아래에 둔다")]
        [SerializeField] private int _sortingOrder = 7;

        // 장면 경과 시간(음수면 재생 중 아님)
        private float _t = -1f;
        // 미로에서 떼어 온 옛 그림 묶음과 그 안의 선들
        private Transform _ghostRoot;
        private readonly List<Ghost> _ghosts = new List<Ghost>();
        // 동공에서 퍼지는 파동 선, 옛 미로가 흩어지는 먼지, 장면이 끝난 뒤에도 흩어지는 중인 먼지
        private LineRenderer _ripple;
        private ParticleSystem _dust;
        private ParticleSystem _leftDust;
        // 파동 뒤에 새 미로를 나타낼지
        private bool _showNext;

        /// <summary>스테이지가 바뀌는 장면이 재생 중인지</summary>
        public bool IsPlaying => _t >= 0f;
        /// <summary>새 미로가 나타난 정도(0~1). 장면 밖에서는 1이다.</summary>
        public float Appear { get; private set; } = 1f;

        // 옛 선이 다 사라진 뒤 새 미로가 나오기까지의 대기와 장면 전체 시간
        private float AppearWaitSeconds => Mathf.Max(_appearDelaySeconds, _dustLineFadeSeconds);
        private float TotalSeconds => _showNext ? _rippleSeconds + AppearWaitSeconds + _appearSeconds : _rippleSeconds + _dustLineFadeSeconds;

        /// <summary>
        /// 장면을 시작한다. 미로의 지금 그림을 떼어 옛 미로로 삼고, 파동과 먼지를 준비한 뒤 맵 바뀌는 소리를 낸다.
        /// showNext면 부른 뒤 새 스테이지를 불러오고 Tick을 부르면 새 미로가 숨은 채로 시작한다. 아니면 옛 미로가 다 흩어지면 끝나고 미로는 비어 있다.
        /// showNext와 _maze의 그림과 모양 설정을 사용하며, _showNext, _ghostRoot, _ghosts, _ripple, _dust, Appear, _t를 바꾼다.
        /// </summary>
        public void Begin(bool showNext)
        {
            if (IsPlaying) Stop();
            _showNext = showNext;
            CaptureGhosts();
            _ripple = MakeRipple();
            _dust = MakeDust();
            Appear = 0f;
            _t = 0f;
            GameSound.Play(SoundCue.MazeRipple);
        }

        /// <summary>
        /// 장면을 한 프레임 진행한다. 파동이 퍼지며 닿은 옛 선을 먼지로 흩뜨리고, 파동이 끝나면 새 미로를 나타낸다. 장면 시간이 다 지나면 끝낸다.
        /// dt와 파동, 먼지, 나타남 시간 설정을 사용하며, 파동 선, 옛 선의 색과 보이는지, 먼지, Appear, 미로의 나타남, _t를 바꾼다.
        /// </summary>
        public void Tick(float dt)
        {
            if (!IsPlaying) return;
            _t += dt;

            float q = Mathf.Clamp01(_t / _rippleSeconds);
            float radius = RippleRadius(q);
            _ripple.enabled = q < 1f;
            Shapes.SetCircle(_ripple, radius, RIPPLE_SEGMENTS);
            Color ring = _maze.WallColor;
            ring.a *= Mathf.Clamp01((1f - q) / RIPPLE_FADE_TAIL) * _rippleAlpha;
            Shapes.SetColor(_ripple, ring);

            for (int i = 0; i < _ghosts.Count; i++)
            {
                Ghost g = _ghosts[i];
                // 파동이 닿은 선은 한 번만 먼지를 날리고, 그 뒤로는 다시 보이지 않는다.
                if (g.DustAt < 0f && radius >= g.Mid)
                {
                    // 프레임이 길게 끊겨도 파동이 실제로 닿은 시각부터 사라지게 하고, 이미 사라졌어야 할 선은 먼지를 늦게 날리지 않는다.
                    g.DustAt = Mathf.Min(_t, RippleTimeAt(g.Mid));
                    if (_t - g.DustAt < _dustLineFadeSeconds) EmitDust(g);
                    _ghosts[i] = g;
                }
                float gone = g.DustAt < 0f ? 0f : Mathf.Clamp01((_t - g.DustAt) / _dustLineFadeSeconds);
                g.Line.enabled = gone < 1f;
                if (!g.Line.enabled) continue;
                Color c = g.Color;
                c.a *= 1f - gone;
                Shapes.SetColor(g.Line, c);
            }

            if (_showNext)
            {
                float a = Mathf.Clamp01((_t - _rippleSeconds - AppearWaitSeconds) / _appearSeconds);
                Appear = Mathf.SmoothStep(0f, 1f, a);
                _maze.SetAppear(Appear, _appearWidthScale);
            }
            if (_t >= TotalSeconds) End(true);
        }

        /// <summary>
        /// 재생 중인 장면을 바로 멈추고 새 미로를 다 보이게 한다. 처음부터 다시 할 때 부른다.
        /// 입력값은 없으며, 장면이 끝난 뒤 흩어지는 중인 먼지는 늘 지운다. 옛 그림, 파동, 먼지, 미로의 나타남, Appear, _t를 바꾸고 맵 바뀌는 소리를 끈다.
        /// </summary>
        public void Stop()
        {
            if (_leftDust != null) Destroy(_leftDust.gameObject);
            _leftDust = null;
            if (!IsPlaying) return;
            GameSound.Stop(SoundCue.MazeRipple);
            End(false);
        }

        /// <summary>
        /// 미로에서 지금 그림 묶음을 떼어 와 보이는 선마다 처음 색, 먼지를 날릴 월드 좌표 점들, 미로 가운데에서의 평균 거리를 기억한다.
        /// _maze를 사용하며, _ghostRoot와 _ghosts를 바꾼다.
        /// </summary>
        private void CaptureGhosts()
        {
            _ghostRoot = _maze.DetachDrawing();
            _ghosts.Clear();
            Transform center = _maze.transform;
            foreach (LineRenderer line in _ghostRoot.GetComponentsInChildren<LineRenderer>(false))
            {
                if (!line.enabled || line.startColor.a <= 0.01f || line.positionCount == 0) continue;
                var points = new Vector3[line.positionCount];
                line.GetPositions(points);
                float sum = 0f;
                for (int i = 0; i < points.Length; i++)
                {
                    if (!line.useWorldSpace) points[i] = line.transform.TransformPoint(points[i]);
                    sum += ((Vector2)center.InverseTransformPoint(points[i])).magnitude;
                }
                _ghosts.Add(new Ghost { Line = line, Color = line.startColor, Points = points, Mid = sum / points.Length, DustAt = -1f });
            }
        }

        /// <summary>
        /// 동공 둘레에서 퍼질 파동 선을 미로 아래에 만든다. 처음에는 숨겨 둔다.
        /// 미로의 선 재질과 벽 굵기, _rippleWidthScale, _sortingOrder를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer MakeRipple()
        {
            var go = new GameObject("스테이지 바뀜 파동");
            go.transform.SetParent(_maze.transform, false);
            LineRenderer ripple = Shapes.Ensure(go, _maze.LineMaterial, 2);
            ripple.widthMultiplier = _maze.WallWidth * _rippleWidthScale;
            ripple.sortingOrder = _sortingOrder;
            ripple.loop = true;
            ripple.enabled = false;
            return ripple;
        }

        /// <summary>
        /// 점점 투명해지고 작아지는 먼지 파티클을 미로 옆에 만든다. 알갱이는 EmitDust에서 하나씩 내보낸다.
        /// 미로의 선 재질, _dustFall, _sortingOrder를 사용하며, 만든 ParticleSystem을 반환한다.
        /// </summary>
        private ParticleSystem MakeDust()
        {
            var go = new GameObject("스테이지 바뀜 먼지");
            go.transform.SetParent(_maze.transform.parent, false);
            ParticleSystem dust = go.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = dust.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 20000;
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
            var dustRenderer = go.GetComponent<ParticleSystemRenderer>();
            dustRenderer.material = _maze.LineMaterial;
            dustRenderer.sortingOrder = _sortingOrder;
            return dust;
        }

        /// <summary>
        /// 옛 미로 선 하나를 따라 그 선 색의 먼지 알갱이를 날린다. 알갱이는 천천히 흩어지며 가라앉고 작아지면서 사라진다.
        /// g(선의 점들과 색), _dustPerLength, 먼지 빠르기, 남는 시간, 크기 설정을 사용하며, _dust에 알갱이를 내보낸다.
        /// </summary>
        private void EmitDust(Ghost g)
        {
            Vector3[] pts = g.Points;
            if (pts.Length < 2) return;
            float length = 0f;
            for (int i = 1; i < pts.Length; i++) length += Vector3.Distance(pts[i - 1], pts[i]);
            if (g.Line.loop) length += Vector3.Distance(pts[pts.Length - 1], pts[0]);
            int count = Mathf.Max(1, Mathf.RoundToInt(length * _dustPerLength));
            float grain = _maze.WallWidth * _dustSizeScale;
            for (int k = 0; k < count; k++)
            {
                float target = length * (k + Random.value) / count;
                var emit = new ParticleSystem.EmitParams
                {
                    position = PointAlong(pts, g.Line.loop, target),
                    velocity = Random.insideUnitCircle * _dustSpeed,
                    startLifetime = _dustSeconds * Random.Range(0.6f, 1.3f),
                    startSize = grain * Random.Range(0.7f, 1.8f),
                    startColor = g.Color,
                };
                _dust.Emit(emit, 1);
            }
            _dust.Play();
        }

        /// <summary>
        /// 점들을 이은 선에서 처음부터 distance만큼 간 자리를 계산한다. loop면 마지막 점에서 첫 점으로 닫힌 구간도 센다.
        /// pts, loop, distance를 사용하며, 그 자리의 좌표를 반환한다. 선보다 길면 끝 점을 반환한다.
        /// </summary>
        private static Vector3 PointAlong(Vector3[] pts, bool loop, float distance)
        {
            int segments = loop ? pts.Length : pts.Length - 1;
            for (int i = 0; i < segments; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[(i + 1) % pts.Length];
                float seg = Vector3.Distance(a, b);
                if (distance <= seg) return Vector3.Lerp(a, b, seg > 0f ? distance / seg : 0f);
                distance -= seg;
            }
            return loop ? pts[0] : pts[pts.Length - 1];
        }

        /// <summary>
        /// 파동의 진행 q(0~1)에 따른 파동 반지름을 계산한다. 처음에 빠르고 바깥 테두리에 가까울수록 느려진다.
        /// q와 미로의 동공, 바깥 반지름을 사용하며, 미로 기준 반지름을 반환한다.
        /// </summary>
        private float RippleRadius(float q)
        {
            float eased = 1f - (1f - q) * (1f - q);
            return Mathf.Lerp(_maze.PupilRadius, _maze.MazeOuterRadius, eased);
        }

        /// <summary>
        /// 파동이 반지름 radius에 닿는 장면 시각을 계산한다. 파동 반지름 계산을 거꾸로 푼 값이다.
        /// radius, 미로의 동공, 바깥 반지름, _rippleSeconds를 사용하며, 장면 시작부터의 초를 반환한다.
        /// </summary>
        private float RippleTimeAt(float radius)
        {
            float eased = Mathf.InverseLerp(_maze.PupilRadius, _maze.MazeOuterRadius, radius);
            return (1f - Mathf.Sqrt(1f - eased)) * _rippleSeconds;
        }

        /// <summary>
        /// 장면을 끝낸 상태로 둔다. 옛 그림과 파동을 지우고 새 미로를 다 보이게 한다.
        /// keepDust(먼지를 끝까지 흩어지게 둘지)를 사용하며, 옛 그림, 파동, 먼지와 남은 먼지 기억, 미로의 나타남, Appear, _t를 바꾼다.
        /// </summary>
        private void End(bool keepDust)
        {
            if (_ghostRoot != null) Destroy(_ghostRoot.gameObject);
            _ghostRoot = null;
            _ghosts.Clear();
            if (_ripple != null) Destroy(_ripple.gameObject);
            _ripple = null;
            if (_dust != null) Destroy(_dust.gameObject, keepDust ? _dustSeconds * 1.5f : 0f);
            _leftDust = keepDust ? _dust : null;
            _dust = null;
            Appear = 1f;
            _maze.SetAppear(1f, _appearWidthScale);
            _t = -1f;
        }
    }
}

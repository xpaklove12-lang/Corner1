using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로의 스테이지가 바뀌는 장면을 맡는다. 동공에서 파동이 바깥으로 퍼지며 옛 미로 선을 먼지로 흩뜨리고,
    /// 파동이 끝나면 새 스테이지 미로가 마음을 감싸듯 동공 경계(박동)부터 안쪽 층, 바깥 층, 바깥 테두리 순으로 굵고 옅은 선에서 가늘고 짙은 선으로 맺히고, 다 닫힌 뒤 영혼이 나타날 차례가 된다.
    /// 마지막 스테이지 뒤에는 새 미로 없이 옛 미로만 흩어진다.
    /// 장면은 플레이어가 Begin, Tick, Stop으로 진행한다.
    /// </summary>
    public class RingMazeStageChange : MonoBehaviour
    {
        // 파동 선의 원 조각 수와 끝에서 투명해지는 구간
        private const int RIPPLE_SEGMENTS = 96;
        private const float RIPPLE_FADE_TAIL = 0.25f;
        // 노드 스프라이트가 먼지를 날릴 둘레 점 수
        private const int SPRITE_DUST_POINTS = 12;

        // 옛 미로 선이나 노드 스프라이트 하나와 처음 색, 먼지를 날릴 월드 좌표 점들과 그 점들이 닫혀 있는지, 미로 가운데에서 점들까지의 평균 거리, 먼지가 된 시점(음수면 아직)
        private struct Ghost
        {
            public LineRenderer Line;
            public SpriteRenderer Sprite;
            public Color Color;
            public Vector3[] Points;
            public bool Loop;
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
        [Tooltip("층 하나(그 층의 안쪽 경계, 벽, 노드, 워프홀)가 다 맺히는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _appearSeconds = 0.9f;
        [Tooltip("층이 보이기 시작할 때의 선 굵기 배율. 맺히며 1로 가늘어진다")]
        [SerializeField, Min(1f)] private float _appearWidthScale = 3f;
        [Tooltip("한 층이 맺히기 시작한 뒤 바로 바깥 층이 맺히기 시작하기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _layerInterval = 0.22f;

        [Header("동공 경계 박동")]
        [Tooltip("동공을 감싸는 경계가 나타나며 뛰는 시간(초). 이 시간이 지나야 첫 층이 맺히기 시작한다")]
        [SerializeField, Min(0.05f)] private float _coreBeatSeconds = 0.7f;
        [Tooltip("동공 경계가 뛰는 횟수")]
        [SerializeField, Min(1)] private int _coreBeats = 2;
        [Tooltip("동공 경계가 뛸 때 가장 굵어지는 선 굵기 배율")]
        [SerializeField, Min(1f)] private float _coreBeatWidthScale = 2.5f;
        [Tooltip("동공 경계가 다 진해지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _coreFadeSeconds = 0.2f;

        [Header("영혼")]
        [Tooltip("바깥 테두리까지 다 맺힌 뒤 영혼이 다 나타나는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _soulSeconds = 0.4f;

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
        // 맵 바뀌는 소리를 아직 내지 않았는지. 장면 시각이 처음 흐르는 프레임에 낸다.
        private bool _rippleSoundPending;

        /// <summary>스테이지가 바뀌는 장면이 재생 중인지</summary>
        public bool IsPlaying => _t >= 0f;
        /// <summary>새 미로가 다 맺힌 뒤 영혼이 나타난 정도(0~1). 장면 밖에서는 1이다.</summary>
        public float Appear { get; private set; } = 1f;
        /// <summary>참이면 옛 미로가 다 흩어진 뒤 새 미로가 나타나기 직전에서 멈춰 기다린다. 거짓이 되면 이어서 나타난다.</summary>
        public bool HoldBeforeAppear { get; set; }
        /// <summary>참이면 HoldBeforeAppear처럼 새 미로가 나타나기 직전에서 기다린다. 동공 안의 코어가 다 맺히기를 기다릴 때 쓴다.</summary>
        public bool HoldForCore { get; set; }
        /// <summary>참이면 장면을 시작 자리에서 멈춰 두고 파동 선을 숨긴다. 거짓이 되면 파동과 맵 바뀌는 소리가 함께 시작한다. 화면이 다 밝아지기를 기다릴 때 쓴다.</summary>
        public bool HoldAtStart { get; set; }
        /// <summary>새 미로가 나타나기 직전 자리에 닿았는지. 새 미로를 나타내지 않는 장면에서는 늘 거짓이다.</summary>
        public bool WaitingToAppear => IsPlaying && _showNext && _t >= AppearStartSeconds;

        // 옛 선이 다 사라진 뒤 새 미로가 나오기까지의 대기와 장면 전체 시간
        private float AppearWaitSeconds => Mathf.Max(_appearDelaySeconds, _dustLineFadeSeconds);
        private float AppearStartSeconds => _rippleSeconds + AppearWaitSeconds;
        // 마지막 단계(바깥 테두리)까지 다 맺히는 시각
        private float BuiltSeconds => StepStartSeconds(_maze.AppearSteps - 1) + _appearSeconds;
        private float TotalSeconds => _showNext ? BuiltSeconds + _soulSeconds : _rippleSeconds + _dustLineFadeSeconds;

        /// <summary>
        /// 장면을 시작한다. 미로의 지금 그림을 떼어 옛 미로로 삼고, 파동과 먼지를 준비한다. 맵 바뀌는 소리는 Tick에서 장면 시각이 처음 흐를 때 난다.
        /// showNext면 부른 뒤 새 스테이지를 불러오고 Tick을 부르면 새 미로가 숨은 채로 시작한다. 아니면 옛 미로가 다 흩어지면 끝나고 미로는 비어 있다.
        /// showNext와 _maze의 그림과 모양 설정을 사용하며, _showNext, _ghostRoot, _ghosts, _ripple, _dust, Appear, _t, _rippleSoundPending을 바꾼다.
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
            _rippleSoundPending = true;
        }

        /// <summary>
        /// 옛 미로 없이 새 미로가 나타나는 장면만 시작한다. 씬을 시작할 때처럼 지금 미로를 숨긴 채 파동이 동공에서 퍼진 뒤 스테이지가 바뀔 때와 같이 나타난다. 맵 바뀌는 소리는 Tick에서 장면 시각이 처음 흐를 때 난다.
        /// 부른 뒤 Tick을 부르면 미로가 숨은 채로 시작한다. _maze의 모양 설정을 사용하며, _showNext, _ghosts, _ripple, _dust, Appear, _t, _rippleSoundPending을 바꾼다.
        /// </summary>
        public void BeginAppear()
        {
            if (IsPlaying) Stop();
            _showNext = true;
            _ghosts.Clear();
            _ripple = MakeRipple();
            _dust = MakeDust();
            Appear = 0f;
            _t = 0f;
            _rippleSoundPending = true;
        }

        /// <summary>
        /// 장면을 한 프레임 진행한다. 파동이 퍼지며 닿은 옛 선을 먼지로 흩뜨리고, 파동이 끝나면 새 미로를 나타낸다. 장면 시간이 다 지나면 끝낸다.
        /// HoldAtStart가 참이면 시작 자리에서 시간을 멈추고 파동 선을 숨기며, 풀리는 프레임에 맵 바뀌는 소리를 낸다.
        /// HoldBeforeAppear가 참이면 새 미로가 나타나기 직전에서 시간을 멈춘다. 이미 날린 먼지는 멈추지 않고 흩어진다.
        /// 새 미로가 나타나는 동안 차례마다 경계 박동, 층 맺힘, 영혼 나타남 소리를 낸다.
        /// dt와 파동, 먼지, 나타남 시간 설정을 사용하며, 파동 선, 옛 선의 색과 보이는지, 먼지, Appear, 미로의 나타남, _t, _rippleSoundPending을 바꾼다.
        /// </summary>
        public void Tick(float dt)
        {
            if (!IsPlaying) return;
            // 시작 자리에서 기다리는 동안에는 시간을 흘리지 않고, 기다림이 없거나 풀린 첫 프레임에 맵 바뀌는 소리를 낸다.
            bool waiting = HoldAtStart && _t <= 0f;
            if (waiting) dt = 0f;
            else if (_rippleSoundPending)
            {
                _rippleSoundPending = false;
                GameSound.Play(SoundCue.MazeRipple);
                GameFx.NoteMoment(FxMoments.RING_MAZE_RIPPLE);
            }
            float before = _t;
            _t += dt;
            // 파동 순간에 게임 이어가기를 두면 그 시각까지 새 미로가 나타나기 직전에서 기다린다.
            if ((HoldBeforeAppear || HoldForCore || GameFx.Holding(FxMoments.RING_MAZE_RIPPLE)) && _showNext) _t = Mathf.Min(_t, AppearStartSeconds);
            if (_showNext) PlayAppearSounds(before);

            float q = Mathf.Clamp01(_t / _rippleSeconds);
            float radius = RippleRadius(q);
            _ripple.enabled = q < 1f && !waiting;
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
                Color c = g.Color;
                c.a *= 1f - gone;
                if (g.Line != null)
                {
                    g.Line.enabled = gone < 1f;
                    Shapes.SetColor(g.Line, c);
                }
                else
                {
                    g.Sprite.enabled = gone < 1f;
                    g.Sprite.color = c;
                }
            }

            if (_showNext)
            {
                PlaceAppear();
                Appear = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_t - BuiltSeconds) / _soulSeconds));
            }
            if (_t >= TotalSeconds) End(true);
        }

        /// <summary>
        /// 새 미로를 단계마다 맺히게 한다. 동공 경계는 진해지며 _coreBeats번 굵어졌다 돌아오고, 층과 바깥 테두리는 시작 시각부터 굵고 옅은 선에서 가늘고 짙은 선이 된다.
        /// _t, 단계 시작 시각, 동공 경계 박동과 층 설정을 사용하며, 미로 선의 굵기와 색을 바꾼다.
        /// </summary>
        private void PlaceAppear()
        {
            float core = _t - AppearStartSeconds;
            float coreAlpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(core / _coreFadeSeconds));
            // 박동마다 0에서 올라갔다 0으로 돌아오므로 박동이 끝나면 원래 굵기다.
            float beat = core < _coreBeatSeconds ? Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Max(0f, core) / _coreBeatSeconds * _coreBeats), 2f) : 0f;
            _maze.SetAppear(0, coreAlpha, Mathf.Lerp(1f, _coreBeatWidthScale, beat));
            for (int step = 1; step < _maze.AppearSteps; step++)
            {
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_t - StepStartSeconds(step)) / _appearSeconds));
                _maze.SetAppear(step, a, Mathf.Lerp(_appearWidthScale, 1f, a));
            }
        }

        /// <summary>
        /// 새 스테이지 장면 차례를 지나는 프레임에 경계 박동, 층 맺힘, 영혼 나타남 소리를 낸다.
        /// before(지난 프레임의 장면 시각)와 차례별 시작 시각을 사용하며, 바꾸는 상태는 없다.
        /// </summary>
        private void PlayAppearSounds(float before)
        {
            // 기다리는 동안은 _t가 AppearStartSeconds에 멈춰 있으므로 그 시각을 지나야 경계가 뛰기 시작한 것이다.
            // 소리마다 같은 때의 게임 순간을 알려 연출 편집기에서 붙인 연출과 소리가 나오게 한다.
            if (Passed(before, AppearStartSeconds))
            {
                GameSound.Play(SoundCue.PupilBeat);
                GameFx.NoteMoment(FxMoments.RING_MAZE_BEAT);
            }
            for (int step = 1; step < _maze.AppearSteps; step++)
            {
                if (!Passed(before, StepStartSeconds(step))) continue;
                GameSound.Play(SoundCue.LayerForm);
                GameFx.NoteMoment(FxMoments.RING_MAZE_LAYER);
            }
            if (Passed(before, BuiltSeconds))
            {
                GameSound.Play(SoundCue.SoulAppear);
                GameFx.NoteMoment(FxMoments.RING_SOUL_APPEAR);
            }
        }

        /// <summary>
        /// 이번 프레임에 장면 시각이 at을 지났는지 확인한다.
        /// before(지난 프레임의 장면 시각), at, _t를 사용하며, 지났으면 true를 반환한다.
        /// </summary>
        private bool Passed(float before, float at)
        {
            return before <= at && _t > at;
        }

        /// <summary>
        /// 새 미로의 한 단계가 맺히기 시작하는 장면 시각을 계산한다. 동공 경계는 나타나기 시작할 때, 층은 경계가 다 뛴 뒤부터 층 간격마다 시작한다.
        /// step, AppearStartSeconds, _coreBeatSeconds, _layerInterval을 사용하며, 장면 시작부터의 초를 반환한다.
        /// </summary>
        private float StepStartSeconds(int step)
        {
            if (step <= 0) return AppearStartSeconds;
            return AppearStartSeconds + _coreBeatSeconds + (step - 1) * _layerInterval;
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
            GameFx.StopMoment(FxMoments.RING_MAZE_RIPPLE);
            End(false);
        }

        /// <summary>
        /// 미로에서 지금 그림 묶음을 떼어 와 보이는 선과 노드 스프라이트마다 처음 색, 먼지를 날릴 월드 좌표 점들, 미로 가운데에서의 평균 거리를 기억한다.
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
                _ghosts.Add(new Ghost { Line = line, Color = line.startColor, Points = points, Loop = line.loop, Mid = ReachableRadius(sum / points.Length), DustAt = -1f });
            }
            // 노드와 워프홀 스프라이트는 테두리 근처의 원을, 미로 막대는 막대의 가운데 선을 먼지를 날릴 점들로 삼는다.
            foreach (SpriteRenderer sprite in _ghostRoot.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (!sprite.enabled || sprite.color.a <= 0.01f) continue;
                Vector3[] points;
                bool loop;
                if (sprite.drawMode == SpriteDrawMode.Simple)
                {
                    Bounds bounds = sprite.bounds;
                    float radius = Mathf.Min(bounds.extents.x, bounds.extents.y) * 0.8f;
                    points = new Vector3[SPRITE_DUST_POINTS];
                    for (int i = 0; i < points.Length; i++) points[i] = bounds.center + Shapes.Polar(radius, 360f * i / points.Length);
                    loop = true;
                }
                else
                {
                    // 길이를 슬라이스 크기로 맞춘 미로 막대는 둥근 끝을 뺀 가운데 선을 따라 먼지를 날린다.
                    Vector3 scale = sprite.transform.lossyScale;
                    float half = Mathf.Max(0f, sprite.size.x * scale.x - sprite.size.y * scale.y) * 0.5f;
                    Vector3 along = sprite.transform.right * half;
                    points = new[] { sprite.transform.position - along, sprite.transform.position + along };
                    loop = false;
                }
                float mid = 0f;
                foreach (Vector3 point in points) mid += ((Vector2)center.InverseTransformPoint(point)).magnitude;
                _ghosts.Add(new Ghost { Sprite = sprite, Color = sprite.color, Points = points, Loop = loop, Mid = ReachableRadius(mid / points.Length), DustAt = -1f });
            }
        }

        /// <summary>
        /// 옛 그림 조각의 거리를 파동이 닿을 수 있는 거리로 맞춘다. 파동은 바깥 테두리 반지름에서 멈추므로, 바깥 테두리 위 조각이 계산 오차로 그보다 조금 멀게 재지면 먼지가 되지 않고 남는다.
        /// 미로 가운데에서의 거리 radius와 미로 바깥 반지름을 사용하며, 바깥 반지름을 넘지 않는 거리를 반환한다.
        /// </summary>
        private float ReachableRadius(float radius)
        {
            return Mathf.Min(radius, _maze.MazeOuterRadius);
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
        /// 옛 미로 선이나 노드 스프라이트 하나를 따라 그 색의 먼지 알갱이를 날린다. 알갱이는 천천히 흩어지며 가라앉고 작아지면서 사라진다.
        /// g(선의 점들과 색), _dustPerLength, 먼지 빠르기, 남는 시간, 크기 설정을 사용하며, _dust에 알갱이를 내보낸다.
        /// </summary>
        private void EmitDust(Ghost g)
        {
            Vector3[] pts = g.Points;
            if (pts.Length < 2) return;
            float length = 0f;
            for (int i = 1; i < pts.Length; i++) length += Vector3.Distance(pts[i - 1], pts[i]);
            if (g.Loop) length += Vector3.Distance(pts[pts.Length - 1], pts[0]);
            int count = Mathf.Max(1, Mathf.RoundToInt(length * _dustPerLength));
            float grain = _maze.WallWidth * _dustSizeScale;
            for (int k = 0; k < count; k++)
            {
                float target = length * (k + Random.value) / count;
                var emit = new ParticleSystem.EmitParams
                {
                    position = PointAlong(pts, g.Loop, target),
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
            _rippleSoundPending = false;
            Appear = 1f;
            _maze.EndAppear();
            _t = -1f;
        }
    }
}

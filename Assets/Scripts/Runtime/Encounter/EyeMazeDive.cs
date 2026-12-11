using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 깊이 옵션을 켠 미로에서 동공에 닿았을 때 다음 깊이로 파고드는 장면을 맡는다.
    /// 지금 미로를 잔상으로 떠서 바깥으로 키워 홍채 밖으로 밀어내고, 그 동공 안에 들어 있던 다음 깊이의 미로를 같은 비율로 키워 눈 안을 채운다.
    /// 미로 안의 미로로 끊김 없이 다가가는 느낌을 준다. 먼지 방식은 시선이 동공 한가운데로 빨려 들어간 뒤 파동이 퍼지며 새 미로가 나타난다.
    /// </summary>
    public class EyeMazeDive : MonoBehaviour
    {
        /// <summary>동공에 들어간 뒤 파동을 보이는 방식</summary>
        public enum RippleStyle
        {
            [InspectorName("파동 없음(확대)")] None = 0,
            [InspectorName("먼지 뒤 초점 맞추기")] DustFocus = 2
        }

        // 잔상을 그리는 층. 홍채 바탕과 테두리보다 위, 새 미로의 벽과 문, 파편보다 아래라 녹는 잔상이 새 미로를 가리지 않는다.
        private const int GHOST_SORTING_ORDER = -2;
        // 파동 선의 원 조각 수, 그리는 층, 끝에서 투명해지는 구간
        private const int RIPPLE_SEGMENTS = 96;
        private const int RIPPLE_SORTING_ORDER = 6;
        private const float RIPPLE_FADE_TAIL = 0.25f;

        // 잔상 선 하나와 처음 색, 잔상 기준 가장 먼 점까지의 거리, 지워지는 시점(음수면 따로 지우지 않음)
        private struct Ghost
        {
            public LineRenderer Line;
            public Color Color;
            public float Reach;
            public float EraseAt;
            // 결 그림을 입힌 벽의 잔상인지
            public bool IsWall;
            // 먼지를 날릴 선 점들(잔상 기준), 점들의 평균 거리, 먼지가 된 시점(음수면 아직)
            public Vector3[] Points;
            public float Mid;
            public float DustAt;
        }

        [Header("파고들기")]
        [Tooltip("미로 안의 미로로 다가가는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _diveSeconds = 1f;
        [Tooltip("지금 미로가 바탕색에 녹기 시작하는 시점(0~1)")]
        [SerializeField, Range(0f, 1f)] private float _oldFadeFrom = 0.25f;
        [Tooltip("다음 미로가 바탕색에서 다 떠오르는 시점(0~1)")]
        [SerializeField, Range(0.05f, 1f)] private float _newFadeUntil = 0.6f;
        [Tooltip("시선 점이 동공 안 자리에서 새 미로의 출발 칸까지 다 옮겨 가는 시점(0~1)")]
        [SerializeField, Range(0.05f, 1f)] private float _cursorUntil = 0.45f;
        [Tooltip("동공 둘레 벽이 시선 점이 지나간 자리부터 번지듯 다 지워지는 시점(0~1)")]
        [SerializeField, Range(0.05f, 1f)] private float _eraseUntil = 0.35f;
        [Tooltip("동공 둘레 벽 한 조각이 사라지는 데 걸리는 구간(0~1)")]
        [SerializeField, Range(0.01f, 0.5f)] private float _eraseSpan = 0.08f;

        // 동공에 들어간 뒤 파동과 먼지, 새 미로가 나타나는 설정
        [Header("파동")]
        [Tooltip("파동을 보이는 방식. 먼지 뒤 초점 맞추기는 파동이 지나간 옛 미로가 먼지로 흩어진 뒤, 새 미로가 제자리에서 굵고 흐린 선으로 떠올라 가늘고 선명해진다. 파동 없음은 확대해 들어가는 예전 장면이다")]
        [SerializeField] private RippleStyle _rippleStyle = RippleStyle.DustFocus;
        [Tooltip("파동이 동공에서 홍채 끝까지 가는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _rippleSeconds = 0.6f;
        [Tooltip("파동이 홍채 끝에 닿은 뒤 새 미로가 나타나기 시작하기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _appearDelaySeconds = 0.15f;
        [Tooltip("새 미로가 다 나타나는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _appearSeconds = 0.9f;
        [Tooltip("동공에 들어간 시선 점이 제자리에서 사라지는 시간(초). 새 미로가 나타나기 시작할 때보다 길면 그때까지로 줄인다. 새 미로가 나타날 때 바깥 테두리 문 앞 칸에서 새 미로와 함께 짙어지며 다시 나타난다")]
        [SerializeField, Min(0.01f)] private float _cursorHideSeconds = 0.2f;
        [Tooltip("옛 미로 선의 길이 1마다 날리는 먼지 알갱이 수. 먼지의 빠르기, 가라앉음, 색, 남는 시간은 미로의 먼지 설정을 쓴다")]
        [SerializeField, Min(1f)] private float _dustPerLength = 30f;
        [Tooltip("먼지를 날린 옛 미로 선이 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _dustLineFadeSeconds = 0.12f;
        [Tooltip("파동 선 굵기. 지금 벽 굵기에 대한 배율")]
        [SerializeField, Min(0.1f)] private float _rippleWidthScale = 1.5f;
        [Tooltip("파동 선의 진하기 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _rippleAlpha = 1f;

        // 만남 상태. 디렉터가 Bind로 넘긴다.
        private IGazeContext _context;
        // 장면 경과 시간(음수면 재생 중 아님)
        private float _t = -1f;
        // 파동 장면 전에 시선이 동공 한가운데로 빨려 들어가기를 기다리는 중인지
        private bool _pulling;
        // 장면을 시작할 때의 미로 크기, 시선이 들어온 칸, 한 깊이만큼 들어가는 확대 배율
        private Vector3 _baseScale = Vector3.one;
        private int _sector;
        private float _depthZoom = 1f;
        // 시선 점이 옮겨 가는 출발 자리와 도착 자리(미로 기준 반지름과 각도)
        private float _cursorFromRadius;
        private float _cursorFromAngle;
        private float _cursorToRadius;
        private float _cursorToAngle;
        // 지금 미로를 뜬 잔상과 그 묶음
        private readonly List<Ghost> _ghosts = new List<Ghost>();
        private Transform _ghostRoot;
        // 동공 둘레에서 퍼지는 파동 선, 옛 미로가 흩어지는 먼지와 장면이 끝난 뒤에도 흩어지는 중인 먼지, 장면 전 초점과 먼지 알갱이 크기, 함께 떠오를 새 미로의 벽과 문
        private LineRenderer _ripple;
        private ParticleSystem _dust;
        private ParticleSystem _leftDust;
        private float _baseFocus = 1f;
        private float _grain;
        private readonly List<MazeWall> _appearWalls = new List<MazeWall>();
        private readonly List<MazeGate> _appearGates = new List<MazeGate>();
        // 장면 전 시선 점 색, 시선 점이 다 사라졌는지와 바깥 문 앞 칸으로 옮겼는지
        private Color _cursorColor = Color.white;
        private bool _cursorHidden;
        private bool _cursorAtDoor;

        /// <summary>파고드는 장면이 재생 중인지</summary>
        public bool IsPlaying => _t >= 0f;

        /// <summary>다음 깊이의 미로가 눈 안을 다 채워 장면이 끝났다</summary>
        public event Action Finished;

        // 길 판 추가: 새 깊이에서 시선이 나타날 미로 기준 자리(반지름, 각도)를 다른 컴포넌트가 정할 수 있게 한다
        /// <summary>새 깊이에서 시선이 나타날 자리(x 반지름, y 각도)를 알려 주는 함수. 비우면 들어온 칸 방향의 가장 바깥 칸이다.</summary>
        public Func<Vector2> ArrivalPolar { get; set; }

        private IrisMaze Maze => _context.Maze;
        private GazeCursor Cursor => _context.Cursor;
        // 먼지 방식인지, 옛 선이 다 사라진 뒤 새 미로가 나오기까지의 대기, 먼지 방식 장면 전체 시간
        private bool UsesDust => _rippleStyle != RippleStyle.None;
        private float AppearWaitSeconds => Mathf.Max(_appearDelaySeconds, _dustLineFadeSeconds);
        private float DustTotalSeconds => _rippleSeconds + AppearWaitSeconds + _appearSeconds;

        /// <summary>
        /// 이 컴포넌트가 읽을 만남 상태를 정한다. 디렉터가 켜질 때 부른다.
        /// context를 사용하며, _context를 바꾼다.
        /// </summary>
        public void Bind(IGazeContext context) => _context = context;

        /// <summary>
        /// 다음 깊이로 파고드는 장면을 시작한다. 이미 재생 중이거나 더 들어갈 깊이가 없으면 시작하지 않는다.
        /// 먼지 방식이고 문 연출 컴포넌트와 시선이 있으면, 시선이 동공 한가운데로 빨려 들어가는 장면을 먼저 시작하고 끝나면 파동 장면을 시작한다. 그 밖에는 바로 파동 장면이나 확대 장면을 시작한다.
        /// 시선의 칸과 문 연출 컴포넌트를 사용하며, 시선이 들어온 칸, 빨려 들기 대기 상태, 장면 상태를 바꾼다.
        /// </summary>
        public void Begin()
        {
            if (IsPlaying || Maze == null || !Maze.HasDeeperDepth) return;
            _sector = Cursor != null ? Cursor.Sector : 0;
            _t = 0f;
            // 마지막 문을 열 때와 같은 모습으로 시선이 동공 한가운데로 빨려 들어간 뒤에 파동이 퍼진다
            EyeMazeDoorFx doorFx = _context.DoorFx;
            if (UsesDust && doorFx != null && Cursor != null)
            {
                _pulling = true;
                doorFx.StartDepthPull();
                return;
            }
            BeginScene();
        }

        /// <summary>
        /// 지금 보이는 미로 선을 잔상으로 뜬 뒤 실제 미로를 다음 깊이로 바꾼다. 확대 방식은 새 미로를 지금 미로의 동공 크기로 줄여 바탕색에 녹인 채 두고, 먼지 방식은 파동과 맵 바뀌는 소리를 시작하고 새 미로를 보이지 않게 둔다. 초점은 새 미로가 나타나기 시작할 때부터 맞춘다.
        /// 확대 방식은 시선 점을 보인 채 두고 지금 자리에서 새 깊이의 가장 바깥 칸까지 옮겨 갈 자리를 정한다. 먼지 방식은 장면 전 시선 점 색을 기억해 두고, 시선 점을 제자리에서 지웠다가 바깥 문 앞 칸에서 새 미로와 함께 나타낸다.
        /// 미로의 지금 크기, 반지름, 시선의 자리와 Begin에서 정한 칸을 사용하며, 잔상, 미로의 깊이와 크기, 깊이 흐림과 바탕색, 시선이 옮겨 갈 자리, 장면 상태를 바꾼다.
        /// </summary>
        private void BeginScene()
        {
            _baseScale = Maze.transform.localScale;
            _depthZoom = Maze.OuterRadius / Mathf.Max(0.01f, Maze.InnerRadius);
            CaptureGhosts();
            Maze.Depth = Maze.Depth + 1;
            Maze.DepthArrive = 0f;
            if (Cursor != null)
            {
                // 새 미로는 지금 미로보다 한 깊이 배율만큼 작게 시작하므로, 서 있던 자리에서 끊기지 않게 반지름을 그만큼 늘려 잡는다.
                _cursorFromRadius = Cursor.Radius * _depthZoom;
                _cursorFromAngle = Cursor.Angle;
                _cursorToRadius = Maze.RingMid(Maze.DepthFirstRing);
                _cursorToAngle = (_sector + 0.5f) * Maze.SectorDeg;
            }
            _t = 0f;
            // 먼지 방식이면 파동과 먼지를 준비하고 맵 바뀌는 소리를 낸다
            if (UsesDust) { BeginRipple(); ApplyDust(0f); return; }
            Apply(0f);
        }

        /// <summary>
        /// 장면을 한 프레임 진행한다. 시선이 빨려 들어가기를 기다리는 중이면 문 연출 컴포넌트의 빨려 들기가 끝난 프레임에 파동 장면을 시작한다.
        /// 장면이 끝나면 잔상을 지우고 시선을 새 깊이의 가장 바깥 칸에 둔 뒤 Finished를 알린다.
        /// 확대 방식은 _diveSeconds 동안 잔상을 키우며 새 미로를 원래 크기로 키우고, 먼지 방식은 파동, 먼지, 새 미로의 초점과 진하기, 시선 점의 진하기를 시간대로 바꾼다.
        /// dt, _diveSeconds와 먼지 방식의 시간 값을 사용하며, 잔상과 미로의 크기, 깊이 흐림과 초점, 벽과 문의 표시 투명도, 시선 위치와 진하기를 바꾼다.
        /// </summary>
        public void Tick(float dt)
        {
            if (!IsPlaying) return;
            // 시선이 다 빨려 들어가면 그 프레임에 파동 장면을 시작한다
            if (_pulling)
            {
                if (_context.DoorFx.IsAbyssPulling) return;
                _pulling = false;
                BeginScene();
                return;
            }
            _t += dt;
            // 먼지 방식은 파동, 먼지, 새 미로가 나타나는 시간대로 진행한다
            if (UsesDust)
            {
                ApplyDust(_t);
                if (_t < DustTotalSeconds) return;
            }
            else
            {
                float p = Mathf.Clamp01(_t / _diveSeconds);
                Apply(Mathf.SmoothStep(0f, 1f, p));
                if (p < 1f) return;
            }
            End(true);
            if (Cursor != null) SnapArrival();
            Finished?.Invoke();
        }

        /// <summary>
        /// 재생 중인 장면을 멈추고 잔상을 지우며 미로 크기와 흐림, 바탕색, 시선 표시를 되돌린다. 처음부터 다시 할 때 부른다.
        /// 입력값은 없으며, 장면이 끝난 뒤 흩어지는 중인 먼지는 늘 지우고, 재생 중이 아니면 그 밖에는 아무것도 하지 않는다. 빨려 들어가기를 기다리는 중이면 기다림만 멈춘다. 먼지, 잔상, 미로 크기, 깊이 흐림과 바탕색, 시선 표시, 빨려 들기 대기 상태, 장면 상태를 바꾼다.
        /// </summary>
        public void Stop()
        {
            // 처음부터 다시 할 때 지난 장면의 먼지가 남지 않게 지운다
            if (_leftDust != null) Destroy(_leftDust.gameObject);
            _leftDust = null;
            if (!IsPlaying) return;
            // 빨려 들어가는 중이면 아직 미로를 바꾸지 않았으므로 기다림만 멈춘다. 시선 크기와 소리는 문 연출 컴포넌트가 되돌린다.
            if (_pulling)
            {
                _pulling = false;
                _t = -1f;
                return;
            }
            // 처음부터 다시 할 때 맵 바뀌는 소리도 끈다
            if (UsesDust) GameSound.Stop(SoundCue.MazeRipple);
            End(false);
        }

        /// <summary>
        /// 다가간 정도 t에 맞춰 화면을 맞춘다. 잔상은 한 깊이 배율의 t제곱만큼, 실제 미로는 그보다 한 깊이 작게 키워 새 미로가 늘 잔상의 동공 안에 맞는다.
        /// 홍채 밖으로 밀려난 잔상 선은 끄고, 잔상은 바탕색에 녹이며, 새 미로는 바탕색에서 떠오르게 한다. 시선 점은 새 미로와 함께 커지며 출발 칸으로 옮겨 간다.
        /// t(0~1), _depthZoom, 시점 설정과 미로의 바깥 반지름, 바탕색, 시선이 옮겨 갈 자리를 사용하며, 잔상 크기와 색, 미로 크기, 깊이 흐림과 바탕색, 시선 위치를 바꾼다.
        /// </summary>
        private void Apply(float t)
        {
            float oldScale = Mathf.Pow(_depthZoom, t);
            SetScale(Maze.transform, oldScale / _depthZoom);
            if (Cursor != null)
            {
                float m = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / _cursorUntil));
                Cursor.Radius = Mathf.Lerp(_cursorFromRadius, _cursorToRadius, m);
                Cursor.Angle = Mathf.Repeat(_cursorFromAngle + Mathf.DeltaAngle(_cursorFromAngle, _cursorToAngle) * m, 360f);
            }
            Maze.DepthFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / _newFadeUntil));
            Maze.DepthArrive = t;
            if (_ghostRoot == null) return;
            SetScale(_ghostRoot, oldScale);
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_oldFadeFrom, 1f, t));
            Color bg = Maze.DepthBackground ?? Color.black;
            float edge = Maze.OuterRadius * Mathf.Abs(_baseScale.x);
            foreach (Ghost g in _ghosts)
            {
                // 홍채 밖으로 밀려난 선과 다 지워진 동공 둘레 벽은 끈다.
                float erase = g.EraseAt < 0f ? 0f : Mathf.InverseLerp(g.EraseAt - _eraseSpan, g.EraseAt, t);
                g.Line.enabled = g.Reach * oldScale <= edge && erase < 1f;
                if (!g.Line.enabled) continue;
                Color c = Color.Lerp(g.Color, new Color(bg.r, bg.g, bg.b, g.Color.a), Mathf.Max(fade, erase));
                // 결 벽 잔상은 바탕색에 거의 다 녹으면 투명해진다
                if (g.IsWall) c.a *= Maze.WallFadeAlpha(1f - Mathf.Max(fade, erase));
                Shapes.SetColor(g.Line, c);
            }
        }

        /// <summary>
        /// 미로 아래에서 지금 보이는 선(벽, 문, 파편)을 모두 잔상으로 뜬다. 시선 점은 뜨지 않는다. 잔상은 미로와 같은 자리와 회전의 묶음 아래에 같은 모양과 색으로 두고, 새 미로보다 아래 층에 그린다.
        /// 지금 깊이의 가장 안쪽 원호 벽과 문(동공 둘레)은 시선 점의 각도에서 떨어진 만큼 늦게 지워지도록 지워질 시점을 정한다.
        /// 미로의 LineRenderer들과 Transform, 지금 깊이의 가장 안쪽 고리, 시선 점의 각도, _eraseUntil을 사용하며, _ghostRoot와 _ghosts를 만든다.
        /// </summary>
        private void CaptureGhosts()
        {
            int pupilRing = Maze.DepthLastRing;
            float cursorAngle = Cursor != null ? Cursor.Angle : 0f;
            var root = new GameObject("깊이 잔상").transform;
            root.SetParent(Maze.transform.parent, false);
            root.localPosition = Maze.transform.localPosition;
            root.localRotation = Maze.transform.localRotation;
            root.localScale = _baseScale;
            _ghostRoot = root;
            foreach (LineRenderer source in Maze.GetComponentsInChildren<LineRenderer>(false))
            {
                if (!source.enabled || source.startColor.a <= 0.01f || source.positionCount == 0) continue;
                // 시선 점은 장면 동안 감추므로 잔상으로 뜨지 않는다.
                if (Cursor != null && source.transform.IsChildOf(Cursor.transform)) continue;
                var points = new Vector3[source.positionCount];
                source.GetPositions(points);
                float reach = 0f;
                // 파동이 지나간 시점을 정할 점들의 거리 합
                float sum = 0f;
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 world = source.useWorldSpace ? points[i] : source.transform.TransformPoint(points[i]);
                    points[i] = root.InverseTransformPoint(world);
                    reach = Mathf.Max(reach, ((Vector2)points[i]).magnitude * Mathf.Abs(_baseScale.x));
                    sum += ((Vector2)points[i]).magnitude;
                }
                // 동공 둘레 벽과 문은 시선 점이 지나간 자리에서 멀수록 늦게 지워진다.
                float eraseAt = -1f;
                if (IsPupilWall(source, pupilRing))
                {
                    Vector3 mid = points[points.Length / 2];
                    float angle = Mathf.Atan2(mid.y, mid.x) * Mathf.Rad2Deg;
                    eraseAt = _eraseSpan + (_eraseUntil - _eraseSpan) * Mathf.Abs(Mathf.DeltaAngle(cursorAngle, angle)) / 180f;
                }
                var go = new GameObject("잔상");
                go.transform.SetParent(root, false);
                LineRenderer line = Shapes.Ensure(go, source.sharedMaterial, source.numCapVertices);
                line.widthMultiplier = source.widthMultiplier;
                line.widthCurve = source.widthCurve;
                // 벽 결이 원본과 같은 길이로 반복되게 반복 방식과 배율을 복사한다
                line.textureMode = source.textureMode;
                line.textureScale = source.textureScale;
                // 결 띠 문의 선 길이와 흑백 부분 색도 원본과 같게 넘긴다
                var block = new MaterialPropertyBlock();
                source.GetPropertyBlock(block);
                line.SetPropertyBlock(block);
                line.sortingOrder = GHOST_SORTING_ORDER;
                Shapes.SetPoints(line, points, source.loop);
                Shapes.SetColor(line, source.startColor);
                // 벽 잔상인지, 먼지를 날릴 점들과 평균 거리, 먼지가 되기 전 표시를 함께 담는다
                _ghosts.Add(new Ghost { Line = line, Color = source.startColor, Reach = reach, EraseAt = eraseAt, IsWall = source.GetComponent<MazeWall>() != null, Points = points, Mid = sum / points.Length, DustAt = -1f });
            }
        }

        /// <summary>
        /// 먼지 방식 장면을 준비한다. 동공 둘레에서 퍼질 파동 선과 옛 미로가 흩어질 먼지를 만들고, 장면 전 초점과 먼지 알갱이 크기를 기억하며, 차례로 떠오를 새 미로의 벽과 문을 모은 뒤 맵 바뀌는 소리를 낸다.
        /// 미로의 선 재질, 지금 벽 굵기와 초점, 미로의 벽과 문, _rippleWidthScale을 사용하며, _ripple, _dust, _baseFocus, _grain, _appearWalls, _appearGates를 바꾼다.
        /// </summary>
        private void BeginRipple()
        {
            var go = new GameObject("파고들기 파동");
            go.transform.SetParent(Maze.transform.parent, false);
            go.transform.localPosition = Maze.transform.localPosition;
            go.transform.localRotation = Maze.transform.localRotation;
            go.transform.localScale = _baseScale;
            _ripple = Shapes.Ensure(go, Maze.LineMaterial, 2);
            _ripple.widthMultiplier = Maze.WallWidthNow * _rippleWidthScale;
            _ripple.sortingOrder = RIPPLE_SORTING_ORDER;
            _ripple.enabled = false;
            _baseFocus = Maze.Focus;
            _grain = Maze.WallWidthNow;
            _dust = MakeDust();
            _appearWalls.Clear();
            _appearGates.Clear();
            _appearWalls.AddRange(Maze.GetComponentsInChildren<MazeWall>(false));
            _appearGates.AddRange(Maze.GetComponentsInChildren<MazeGate>(false));
            _cursorHidden = false;
            _cursorAtDoor = false;
            if (Cursor != null) _cursorColor = Cursor.Color;
            GameSound.Play(SoundCue.MazeRipple);
        }

        /// <summary>
        /// 문이 먼지로 흩어질 때와 같은 모양(미로 선 재질, 점점 투명해지고 작아짐)의 먼지 파티클을 미로 옆에 만든다.
        /// 미로의 선 재질과 먼지 가라앉음을 사용하며, 만든 ParticleSystem을 반환한다.
        /// </summary>
        private ParticleSystem MakeDust()
        {
            var go = new GameObject("파고들기 먼지");
            go.transform.SetParent(Maze.transform.parent, false);
            ParticleSystem dust = go.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = dust.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 20000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = Maze.DustFall;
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
            dustRenderer.material = Maze.LineMaterial;
            dustRenderer.sortingOrder = RIPPLE_SORTING_ORDER;
            return dust;
        }

        /// <summary>
        /// 먼지 방식 장면을 time(장면 경과 초)에 맞춘다. 파동이 동공에서 홍채 끝까지 퍼지며 닿은 옛 미로 선을 먼지로 흩뜨리고, 시선 점은 동공으로 빨려 들어가듯 제자리에서 사라진다.
        /// 파동이 끝난 뒤 새 미로가 초점이 맞듯 나타나고, 시선 점은 새 미로 바깥 테두리 문 앞 칸에서 새 미로와 함께 짙어진다. 눈 속 바탕색은 장면 내내 새 깊이 색으로 바뀐다.
        /// time과 파동, 나타남, 시선이 사라지는 시간 설정을 사용하며, 파동 선, 잔상과 먼지, 시선 위치와 색, 미로의 깊이 흐림과 바탕색, 초점, 벽과 문의 표시 투명도를 바꾼다.
        /// </summary>
        private void ApplyDust(float time)
        {
            float q = Mathf.Clamp01(time / _rippleSeconds);
            float radius = RippleRadius(q);
            _ripple.enabled = q < 1f;
            Shapes.SetCircle(_ripple, radius, RIPPLE_SEGMENTS);
            Color ring = Maze.WallColor;
            ring.a *= Mathf.Clamp01((1f - q) / RIPPLE_FADE_TAIL) * _rippleAlpha;
            Shapes.SetColor(_ripple, ring);
            float a = Mathf.Clamp01((time - _rippleSeconds - AppearWaitSeconds) / _appearSeconds);
            if (Cursor != null)
            {
                // 밀려나지 않고 제자리에서 사라졌다가, 새 미로와 같은 진하기로 바깥 문 앞 칸에 나타난다.
                // 시선 점은 색을 자기 Update에서 그리므로, 다 사라진 색이 한 번 그려진 다음 프레임에 자리를 옮겨 문 앞에서 번쩍이지 않게 한다.
                // 새 미로가 나타나기 시작할 때는 이미 사라져 있어야 문 앞에서 함께 나타날 수 있다.
                float hide = Mathf.Clamp01(time / Mathf.Min(_cursorHideSeconds, _rippleSeconds + AppearWaitSeconds));
                if (_cursorHidden && !_cursorAtDoor)
                {
                    SnapArrival();
                    // 동공으로 빨려 들어가며 작아진 시선 점은 다 사라진 뒤 문 앞으로 옮길 때 원래 크기로 되돌린다
                    Cursor.Size = 1f;
                    _cursorAtDoor = true;
                }
                if (hide >= 1f) _cursorHidden = true;
                Color dot = _cursorColor;
                dot.a *= _cursorAtDoor ? Mathf.SmoothStep(0f, 1f, a) : 1f - hide;
                Cursor.Color = dot;
            }
            Color bg = Maze.DepthBackground ?? Color.black;
            for (int i = 0; i < _ghosts.Count; i++)
            {
                Ghost g = _ghosts[i];
                // 파동이 닿은 선은 한 번만 먼지를 날리고, 그 뒤로는 다시 보이지 않는다.
                if (g.DustAt < 0f && radius >= g.Mid)
                {
                    // 프레임이 길게 끊겨도 파동이 실제로 닿은 시각부터 사라지게 하고, 이미 사라졌어야 할 선은 먼지를 늦게 날리지 않는다.
                    g.DustAt = Mathf.Min(time, RippleTimeAt(g.Mid));
                    if (time - g.DustAt < _dustLineFadeSeconds) EmitDust(g);
                    _ghosts[i] = g;
                }
                float gone = g.DustAt < 0f ? 0f : Mathf.Clamp01((time - g.DustAt) / _dustLineFadeSeconds);
                g.Line.enabled = gone < 1f;
                if (!g.Line.enabled) continue;
                Color c = Color.Lerp(g.Color, new Color(bg.r, bg.g, bg.b, g.Color.a), gone);
                c.a *= 1f - gone;
                Shapes.SetColor(g.Line, c);
            }
            Maze.DepthArrive = Mathf.Clamp01(time / DustTotalSeconds);
            ShowNewMaze(a);
        }

        /// <summary>
        /// 새 미로가 나타난 정도 a(0~1)에 맞춰 새 미로를 보인다. 굵고 흐린 선이 바탕색에서 짙어지며 장면 전 초점까지 가늘고 선명해진다.
        /// a와 장면 전 초점을 사용하며, 미로의 깊이 흐림과 초점, 벽과 문의 표시 투명도를 바꾼다.
        /// </summary>
        private void ShowNewMaze(float a)
        {
            float f = Mathf.SmoothStep(0f, 1f, a);
            Maze.DepthFade = f;
            if (a > 0f) Maze.Focus = Mathf.Lerp(0f, _baseFocus, f);
            // 깊이 바탕색이 없는 미로에서도 새 벽과 문이 나타나기 전에는 보이지 않게 한다.
            foreach (MazeWall wall in _appearWalls) wall.VisualAlpha = f;
            foreach (MazeGate gate in _appearGates) gate.VisualAlpha = f;
        }

        /// <summary>
        /// 파동이 반지름 radius에 닿는 장면 시각을 계산한다. 파동 반지름 계산을 거꾸로 푼 값이다.
        /// radius, 미로의 안쪽과 바깥 반지름, _rippleSeconds를 사용하며, 장면 시작부터의 초를 반환한다.
        /// </summary>
        private float RippleTimeAt(float radius)
        {
            float eased = Mathf.InverseLerp(Maze.InnerRadius, Maze.OuterRadius, radius);
            return (1f - Mathf.Sqrt(1f - eased)) * _rippleSeconds;
        }

        /// <summary>
        /// 파동의 진행 q(0~1)에 따른 파동 반지름을 계산한다. 처음에 빠르고 홍채 끝에 가까울수록 느려진다.
        /// q와 미로의 안쪽, 바깥 반지름을 사용하며, 미로 기준 반지름을 반환한다.
        /// </summary>
        private float RippleRadius(float q)
        {
            float eased = 1f - (1f - q) * (1f - q);
            return Mathf.Lerp(Maze.InnerRadius, Maze.OuterRadius, eased);
        }

        /// <summary>
        /// 옛 미로 선 하나를 따라 먼지 알갱이를 날린다. 문이 먼지로 흩어질 때처럼 알갱이는 천천히 흩어지며 가라앉고 작아지면서 사라진다.
        /// g(잔상 선과 점들), _dustPerLength, 미로의 먼지 빠르기, 색, 남는 시간과 _grain을 사용하며, _dust에 알갱이를 내보낸다.
        /// </summary>
        private void EmitDust(Ghost g)
        {
            Vector3[] pts = g.Points;
            if (pts.Length < 2) return;
            float length = 0f;
            for (int i = 1; i < pts.Length; i++) length += Vector3.Distance(pts[i - 1], pts[i]);
            int count = Mathf.Max(1, Mathf.RoundToInt(length * _dustPerLength));
            float seconds = Mathf.Max(0.05f, Maze.DustSeconds);
            Color color = Maze.DustColor;
            color.a *= Mathf.Lerp(0.5f, 1f, Maze.WallAlpha);
            for (int k = 0; k < count; k++)
            {
                float target = length * (k + UnityEngine.Random.value) / count;
                Vector3 p = pts[pts.Length - 1];
                for (int i = 1; i < pts.Length; i++)
                {
                    float seg = Vector3.Distance(pts[i - 1], pts[i]);
                    if (target <= seg) { p = Vector3.Lerp(pts[i - 1], pts[i], seg > 0f ? target / seg : 0f); break; }
                    target -= seg;
                }
                var emit = new ParticleSystem.EmitParams
                {
                    position = _ghostRoot.TransformPoint(p),
                    velocity = UnityEngine.Random.insideUnitCircle * Maze.DustSpeed,
                    startLifetime = seconds * UnityEngine.Random.Range(0.6f, 1.3f),
                    startSize = _grain * UnityEngine.Random.Range(0.7f, 1.8f),
                    startColor = color,
                };
                _dust.Emit(emit, 1);
            }
            _dust.Play();
        }

        /// <summary>
        /// 선이 지금 깊이의 가장 안쪽 원호 벽이나 그 자리의 문(동공 둘레)인지 판단한다.
        /// source(선)와 pupilRing(지금 깊이의 가장 안쪽 고리)을 사용하며, 동공 둘레면 true를 반환한다.
        /// </summary>
        private static bool IsPupilWall(LineRenderer source, int pupilRing)
        {
            MazeWall wall = source.GetComponent<MazeWall>();
            if (wall != null) return wall.WallKind == MazeWall.Kind.Arc && wall.Ring == pupilRing;
            MazeGate gate = source.GetComponent<MazeGate>();
            return gate != null && gate.Ring == pupilRing;
        }

        /// <summary>
        /// 장면을 끝낸 상태로 둔다. 잔상을 지우고 미로를 원래 크기로, 깊이 흐림과 바탕색을 다 보이게 되돌리고 시선을 보인다.
        /// keepDust(먼지를 끝까지 흩어지게 둘지)와 _baseScale을 사용하며, 잔상, 파동, 먼지와 남은 먼지 기억, 미로 크기, 깊이 흐림과 바탕색, 새 미로의 벽·문 표시 투명도와 초점, 시선 표시와 크기와 색, _t를 바꾼다.
        /// </summary>
        private void End(bool keepDust)
        {
            if (_ghostRoot != null) Destroy(_ghostRoot.gameObject);
            _ghostRoot = null;
            _ghosts.Clear();
            // 파동 선을 지우고, 먼지는 끝까지 흩어지게 두거나 바로 지우며, 새 미로의 표시 투명도와 초점을 되돌린다
            if (_ripple != null) Destroy(_ripple.gameObject);
            _ripple = null;
            if (_dust != null) Destroy(_dust.gameObject, keepDust ? Maze.DustSeconds * 1.5f : 0f);
            _leftDust = keepDust ? _dust : null;
            _dust = null;
            foreach (MazeWall wall in _appearWalls) if (wall != null) wall.VisualAlpha = 1f;
            foreach (MazeGate gate in _appearGates) if (gate != null) gate.VisualAlpha = 1f;
            _appearWalls.Clear();
            _appearGates.Clear();
            if (UsesDust)
            {
                Maze.Focus = _baseFocus;
                if (Cursor != null) Cursor.Color = _cursorColor;
            }
            SetScale(Maze.transform, 1f);
            Maze.DepthFade = 1f;
            Maze.DepthArrive = 1f;
            if (Cursor != null)
            {
                Cursor.Visible = true;
                // 빨려 들어가 작아진 채로 장면이 멈춰도 시선 점이 원래 크기로 보이게 한다
                Cursor.Size = 1f;
            }
            _t = -1f;
        }

        // 길 판 추가: 새 깊이에서 시선을 놓는 자리를 ArrivalPolar가 정하면 그 자리에 놓는다
        /// <summary>
        /// 시선을 새 깊이의 나타날 자리에 놓는다. ArrivalPolar가 있으면 그 자리, 없으면 들어온 칸 방향의 가장 바깥 칸이다.
        /// ArrivalPolar와 Begin에서 정한 칸을 사용하며, 시선의 자리를 바꾼다.
        /// </summary>
        private void SnapArrival()
        {
            if (ArrivalPolar == null)
            {
                Cursor.SnapTo(Maze.DepthFirstRing, _sector);
                return;
            }
            Vector2 polar = ArrivalPolar();
            Cursor.Radius = polar.x;
            Cursor.Angle = Mathf.Repeat(polar.y, 360f);
        }

        /// <summary>
        /// 장면을 시작할 때의 미로 크기에 배율을 곱해 target의 크기를 정한다.
        /// target, m(배율), _baseScale을 사용하며, target의 localScale을 바꾼다.
        /// </summary>
        private void SetScale(Transform target, float m)
        {
            target.localScale = new Vector3(_baseScale.x * m, _baseScale.y * m, _baseScale.z);
        }
    }
}

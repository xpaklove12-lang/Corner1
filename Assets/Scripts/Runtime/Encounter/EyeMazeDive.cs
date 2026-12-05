using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 깊이 옵션을 켠 미로에서 동공에 닿았을 때 다음 깊이로 파고드는 장면을 맡는다.
    /// 지금 미로를 잔상으로 떠서 바깥으로 키워 홍채 밖으로 밀어내고, 그 동공 안에 들어 있던 다음 깊이의 미로를 같은 비율로 키워 눈 안을 채운다.
    /// 미로 안의 미로로 끊김 없이 다가가는 느낌을 준다.
    /// </summary>
    public class EyeMazeDive : MonoBehaviour
    {
        // 잔상을 그리는 층. 홍채 바탕과 테두리보다 위, 새 미로의 벽과 문, 파편보다 아래라 녹는 잔상이 새 미로를 가리지 않는다.
        private const int GHOST_SORTING_ORDER = -2;

        // 잔상 선 하나와 처음 색, 잔상 기준 가장 먼 점까지의 거리, 지워지는 시점(음수면 따로 지우지 않음)
        private struct Ghost
        {
            public LineRenderer Line;
            public Color Color;
            public float Reach;
            public float EraseAt;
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

        // 만남 상태. 디렉터가 Bind로 넘긴다.
        private IGazeContext _context;
        // 장면 경과 시간(음수면 재생 중 아님)
        private float _t = -1f;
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

        /// <summary>파고드는 장면이 재생 중인지</summary>
        public bool IsPlaying => _t >= 0f;

        /// <summary>다음 깊이의 미로가 눈 안을 다 채워 장면이 끝났다</summary>
        public event Action Finished;

        private IrisMaze Maze => _context.Maze;
        private GazeCursor Cursor => _context.Cursor;

        /// <summary>
        /// 이 컴포넌트가 읽을 만남 상태를 정한다. 디렉터가 켜질 때 부른다.
        /// context를 사용하며, _context를 바꾼다.
        /// </summary>
        public void Bind(IGazeContext context) => _context = context;

        /// <summary>
        /// 다음 깊이로 파고드는 장면을 시작한다. 이미 재생 중이거나 더 들어갈 깊이가 없으면 시작하지 않는다.
        /// 지금 보이는 미로 선을 잔상으로 뜬 뒤 실제 미로를 다음 깊이로 바꾸고, 지금 미로의 동공 크기로 줄여 바탕색에 녹인 채 둔다.
        /// 시선 점은 보인 채 두고, 지금 자리에서 새 깊이의 가장 바깥 칸까지 옮겨 갈 자리를 정한다.
        /// 미로의 지금 크기, 반지름, 시선의 자리와 칸을 사용하며, 잔상, 미로의 깊이와 크기, 깊이 흐림과 바탕색, 시선이 옮겨 갈 자리, 장면 상태를 바꾼다.
        /// </summary>
        public void Begin()
        {
            if (IsPlaying || Maze == null || !Maze.HasDeeperDepth) return;
            _baseScale = Maze.transform.localScale;
            _depthZoom = Maze.OuterRadius / Mathf.Max(0.01f, Maze.InnerRadius);
            _sector = Cursor != null ? Cursor.Sector : 0;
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
            Apply(0f);
        }

        /// <summary>
        /// 장면을 한 프레임 진행한다. 다 다가가면 잔상을 지우고 시선을 새 깊이의 가장 바깥 칸에 둔 뒤 Finished를 알린다.
        /// dt와 _diveSeconds를 사용하며, 잔상과 미로의 크기, 깊이 흐림과 바탕색, 시선 위치와 표시를 바꾼다.
        /// </summary>
        public void Tick(float dt)
        {
            if (!IsPlaying) return;
            _t += dt;
            float p = Mathf.Clamp01(_t / _diveSeconds);
            Apply(Mathf.SmoothStep(0f, 1f, p));
            if (p < 1f) return;
            End();
            if (Cursor != null) Cursor.SnapTo(Maze.DepthFirstRing, _sector);
            Finished?.Invoke();
        }

        /// <summary>
        /// 재생 중인 장면을 멈추고 잔상을 지우며 미로 크기와 흐림, 바탕색, 시선 표시를 되돌린다. 처음부터 다시 할 때 부른다.
        /// 입력값은 없으며, 재생 중이 아니면 아무것도 하지 않는다. 잔상, 미로 크기, 깊이 흐림과 바탕색, 시선 표시, 장면 상태를 바꾼다.
        /// </summary>
        public void Stop()
        {
            if (!IsPlaying) return;
            End();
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
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 world = source.useWorldSpace ? points[i] : source.transform.TransformPoint(points[i]);
                    points[i] = root.InverseTransformPoint(world);
                    reach = Mathf.Max(reach, ((Vector2)points[i]).magnitude * Mathf.Abs(_baseScale.x));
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
                line.sortingOrder = GHOST_SORTING_ORDER;
                Shapes.SetPoints(line, points, source.loop);
                Shapes.SetColor(line, source.startColor);
                _ghosts.Add(new Ghost { Line = line, Color = source.startColor, Reach = reach, EraseAt = eraseAt });
            }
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
        /// _baseScale을 사용하며, 잔상, 미로 크기, 깊이 흐림과 바탕색, 시선 표시, _t를 바꾼다.
        /// </summary>
        private void End()
        {
            if (_ghostRoot != null) Destroy(_ghostRoot.gameObject);
            _ghostRoot = null;
            _ghosts.Clear();
            SetScale(Maze.transform, 1f);
            Maze.DepthFade = 1f;
            Maze.DepthArrive = 1f;
            if (Cursor != null) Cursor.Visible = true;
            _t = -1f;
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

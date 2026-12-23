using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>한 광선의 실제 경로와 그 끝에서 켜진 표적을 함께 전달한다.</summary>
    internal readonly struct IrisBeamPath
    {
        internal Vector2 Origin { get; }
        internal Vector2? Bend { get; }
        internal Vector2 End { get; }
        internal int Target { get; }
        internal bool Split { get; }

        /// <summary>시작과 끝, 표적 번호, 굴절점 bend와 프리즘 도달 여부 split을 담은 경로를 만든다.</summary>
        internal IrisBeamPath(Vector2 origin, Vector2 end, int target = -1, Vector2? bend = null, bool split = false)
        {
            Origin = origin;
            End = end;
            Target = target;
            Bend = bend;
            Split = split;
        }
    }

    /// <summary>고리 번호는 바깥부터 센다. 노드와 가림막은 같은 고리의 회전량을 더한 칸에 있다.</summary>
    [Serializable]
    internal sealed class IrisBeamStage
    {
        [Tooltip("바깥 고리부터 차례로 발사점을 둔다. 프리즘 판은 바깥에 하나만 둔다. Walls는 빛을 막는 칸이다.")]
        [SerializeField] private RingMazeLayout _layout;
        [Tooltip("테두리 표적 칸. 프리즘 판에서는 굴절 후에도 하늘색, 민트색, 보라색 순서로 둔다.")]
        [SerializeField] private int[] _goals;

        [Header("삼각 프리즘")]
        [Tooltip("안쪽 고리에서 프리즘이 놓일 칸")]
        [SerializeField, Min(0)] private int _prismSector;
        [Tooltip("가운데 빛에서 양쪽으로 벌어지는 표적 칸 수. 0이면 프리즘이 없다.")]
        [SerializeField, Min(0)] private int _prismSpread;

        [Header("굴절 벽")]
        [Tooltip("빛을 꺾는 고리. 바깥부터 0으로 센다.")]
        [SerializeField, Min(0)] private int _deflectorRing;
        [Tooltip("고리와 함께 도는 화살표 칸. 일반 가림막과 겹치지 않게 둔다.")]
        [SerializeField, Min(0)] private int _deflectorSector;
        [Tooltip("화살표에서 표적 원까지 시계 방향으로 비껴 나갈 칸 수. 음수는 반시계 방향, 0은 굴절 벽 없음.")]
        [SerializeField] private int _exitOffset;

        internal RingMazeLayout Layout => _layout;
        internal int[] Goals => _goals;
        internal bool HasPrism => _prismSpread > 0;
        private int PrismRing => _layout.RingCount - 1;
        internal int DeflectorRing => _deflectorRing;
        internal bool HasDeflector => _exitOffset != 0;

        /// <summary>칸 sector의 중심 방향을 미로 평면의 단위 벡터로 반환한다.</summary>
        internal Vector2 Direction(float sector) => Shapes.Polar(1f, 90f - (sector + 0.5f) * 360f / _layout.Sectors);

        /// <summary>고리의 회전 turn과 목표 반지름 goalRadius를 사용해 굴절 벽 중심과 표적 원 위 출구를 반환한다.</summary>
        internal (Vector2 wall, Vector2 exit) Deflector(IrisDial maze, float turn, float goalRadius)
        {
            float sector = _deflectorSector + turn;
            return (Direction(sector) * maze.RingMidRadius(_deflectorRing), Direction(sector + _exitOffset) * goalRadius);
        }

        /// <summary>maze의 안쪽 고리 회전량을 반영한 프리즘의 중심 좌표를 반환한다.</summary>
        internal Vector2 PrismPoint(IrisDial maze) =>
            Direction(_prismSector + maze.ShownTurn(PrismRing)) * maze.RingMidRadius(PrismRing);

        /// <summary>maze의 발사 고리에서 goalRadius까지 첫 경로를 반환한다. 반폭 halfWidth로 벽과 등장한 광학 요소를 판정한다.</summary>
        internal IrisBeamPath Trace(IrisDial maze, int sourceRing, float halfWidth, float goalRadius, bool visible)
        {
            float sector = _layout.Node(sourceRing).Sector + maze.ShownTurn(sourceRing);
            Vector2 direction = Direction(sector);
            Vector2 origin = direction * maze.RingMidRadius(sourceRing);
            for (int ring = sourceRing + 1; ring < _layout.RingCount; ring++)
            {
                if (visible && HasPrism && ring == PrismRing &&
                    Distance(sector, _prismSector + maze.ShownTurn(ring)) <= halfWidth)
                    return new IrisBeamPath(origin, PrismPoint(maze), split: true);
                if (visible && HasDeflector && AtDeflector(maze, ring, sector, halfWidth))
                    return TraceBend(maze, origin, halfWidth, goalRadius);
                if (Blocked(maze, ring, sector, halfWidth))
                    return new IrisBeamPath(origin, direction * maze.RingMidRadius(ring));
            }

            float opposite = sector + _layout.Sectors * 0.5f;
            for (int ring = _layout.RingCount - 1; ring >= 0; ring--)
            {
                if (visible && HasPrism && ring == PrismRing &&
                    Distance(opposite, _prismSector + maze.ShownTurn(ring)) <= halfWidth)
                    return new IrisBeamPath(origin, PrismPoint(maze), split: true);
                if (visible && HasDeflector && AtDeflector(maze, ring, opposite, halfWidth))
                    return new IrisBeamPath(origin, -direction * maze.RingMidRadius(ring));
                if (Blocked(maze, ring, opposite, halfWidth))
                    return new IrisBeamPath(origin, -direction * maze.RingMidRadius(ring));
            }
            return new IrisBeamPath(origin, -direction * goalRadius, HasPrism ? -1 : TargetAt(opposite));
        }

        /// <summary>입사 경로 source의 진행 방향에서 branch 갈래를 goalRadius까지 추적해 벽 반폭 halfWidth와 같은 색 표적을 판정한다.</summary>
        internal IrisBeamPath TraceBranch(IrisDial maze, IrisBeamPath source, int branch, float halfWidth, float goalRadius)
        {
            float straight = _prismSector + maze.ShownTurn(PrismRing);
            if (Vector2.Dot(source.Origin, source.End) > 0f) straight += _layout.Sectors * 0.5f;
            float sector = straight + (branch - 1) * _prismSpread;
            int target = TargetAt(sector) == branch ? branch : -1;
            IrisBeamPath path = TraceExit(maze, source.End, Direction(sector) * goalRadius, target, halfWidth, out bool deflected);
            return deflected ? TraceBend(maze, source.End, halfWidth, goalRadius, branch) : path;
        }

        /// <summary>origin에서 굴절 벽을 거친 경로를 반환한다. 프리즘 판에서는 branch와 같은 색 표적만 켠다.</summary>
        private IrisBeamPath TraceBend(IrisDial maze, Vector2 origin, float halfWidth, float goalRadius, int branch = -1)
        {
            float turn = maze.ShownTurn(_deflectorRing);
            var (wall, exit) = Deflector(maze, turn, goalRadius);
            int target = TargetAt(_deflectorSector + turn + _exitOffset);
            if (HasPrism && target != branch) target = -1;
            IrisBeamPath outgoing = TraceExit(maze, wall, exit, target, halfWidth, out _);
            return new IrisBeamPath(origin, outgoing.End, outgoing.Target, wall);
        }

        /// <summary>wall에서 exit까지 가장 가까운 벽 또는 표적까지의 경로를 반환하고 첫 충돌이 굴절 벽인지 deflected에 담는다.</summary>
        private IrisBeamPath TraceExit(IrisDial maze, Vector2 wall, Vector2 exit, int target, float halfWidth, out bool deflected)
        {
            deflected = false;
            Vector2 direction = (exit - wall).normalized;
            float projection = Vector2.Dot(wall, direction);
            float nearest = Vector2.Distance(wall, exit);
            for (int ring = 0; ring < _layout.RingCount; ring++)
            {
                float radius = maze.RingMidRadius(ring);
                float discriminant = projection * projection + radius * radius - wall.sqrMagnitude;
                if (discriminant < 0f) continue;
                float offset = Mathf.Sqrt(discriminant);
                for (int side = -1; side <= 1; side += 2)
                {
                    float distance = -projection + side * offset;
                    if (distance <= 0.0001f || distance >= nearest) continue;
                    Vector2 point = wall + direction * distance;
                    float sector = Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg * _layout.Sectors / 360f - 0.5f;
                    bool arrow = HasPrism && HasDeflector && AtDeflector(maze, ring, sector, halfWidth);
                    if (!arrow && !Blocked(maze, ring, sector, halfWidth)) continue;
                    deflected = arrow;
                    nearest = distance;
                    target = -1;
                }
            }
            return new IrisBeamPath(wall, wall + direction * nearest, target);
        }

        /// <summary>maze에서 ring의 sector가 굴절 벽의 반폭 halfWidth 안에 들어오는지 반환한다.</summary>
        private bool AtDeflector(IrisDial maze, int ring, float sector, float halfWidth) =>
            ring == _deflectorRing && Distance(sector, _deflectorSector + maze.ShownTurn(ring)) <= halfWidth;

        /// <summary>표적 원에 도달한 칸 sector와 일치하는 표적 번호를 반환한다. 빗나가면 -1이다.</summary>
        private int TargetAt(float sector)
        {
            for (int i = 0; i < _goals.Length; i++)
                if (Distance(sector, _goals[i]) < 0.02f) return i;
            return -1;
        }

        /// <summary>sector의 광선이 ring의 발사점이나 반폭 halfWidth인 가림막을 지나는지 반환한다.</summary>
        private bool Blocked(IrisDial maze, int ring, float sector, float halfWidth)
        {
            float local = sector - maze.ShownTurn(ring);
            if (ring < _layout.NodeCount && Distance(local, _layout.Node(ring).Sector) <= halfWidth) return true;
            foreach (int wall in _layout.Ring(ring).Walls)
                if (Distance(local, wall) <= halfWidth) return true;
            return false;
        }

        /// <summary>칸 a와 b의 차를 한 바퀴 안으로 감아 더 짧은 칸 거리를 반환한다.</summary>
        private float Distance(float a, float b)
        {
            float half = _layout.Sectors * 0.5f;
            return Mathf.Abs(Mathf.Repeat(a - b + half, _layout.Sectors) - half);
        }
    }
}

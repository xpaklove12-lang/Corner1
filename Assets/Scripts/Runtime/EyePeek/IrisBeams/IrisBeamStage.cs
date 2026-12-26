using System;
using System.Collections.Generic;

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
        [Tooltip("발사점은 고리마다 하나까지 둔다. Ring이 놓인 고리다. 프리즘 판은 바깥에 하나만 둔다. Walls는 빛을 막는 칸이다.")]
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

        [Header("색깔 렌즈")]
        [Tooltip("지나는 빛을 물들이는 렌즈. 프리즘 판에서는 쓰지 않는다.")]
        [SerializeField] private IrisLens[] _lenses = new IrisLens[0];
        [Tooltip("눈 가운데의 렌즈 색. 가운데를 지나는 빛을 물들인다. White면 렌즈가 없다.")]
        [SerializeField] private IrisColor _coreColor;
        [Tooltip("가운데 반반 렌즈에서 나머지 반의 색. 고리를 돌려도 움직이지 않고, 빛은 나가는 쪽 반의 색으로 물든다. White면 한 가지 색 렌즈다.")]
        [SerializeField] private IrisColor _coreOther;
        [Tooltip("가운데 반반 렌즈에서 Core Color 쪽 반이 시작하는 화면 기준 칸. 여기서 시계 방향으로 판의 절반이 그 색이다. 경계가 칸 사이에 놓여 빛이 닿지 않는다.")]
        [SerializeField, Min(0)] private int _coreSector;
        [Tooltip("표적마다 필요한 빛의 색. 비우면 모두 흰색이다.")]
        [SerializeField] private IrisColor[] _goalColors = new IrisColor[0];

        internal RingMazeLayout Layout => _layout;
        internal int[] Goals => _goals;
        internal bool HasPrism => _prismSpread > 0;
        private int PrismRing => _layout.RingCount - 1;
        internal int DeflectorRing => _deflectorRing;
        internal bool HasDeflector => _exitOffset != 0;
        internal IrisLens[] Lenses => _lenses;
        /// <summary>가운데 렌즈의 색. 렌즈가 없으면 White다.</summary>
        internal IrisColor CoreColor => _coreColor;
        /// <summary>가운데 반반 렌즈에서 나머지 반의 색. 한 가지 색이면 White다.</summary>
        internal IrisColor CoreOther => _coreOther;
        /// <summary>빛의 색을 따지는 판인지</summary>
        internal bool UsesColor => !HasPrism && (_coreColor != IrisColor.White || _lenses.Length > 0 || Array.Exists(_goalColors, color => color != IrisColor.White));

        /// <summary>빨간 구슬이나 빨간 표적이 있어, 빗나감을 빨간색으로 알릴 수 없는 판인지</summary>
        internal bool UsesRed => UsesColor && (_coreColor == IrisColor.Red || _coreOther == IrisColor.Red || Array.Exists(_lenses, lens => lens.Color == IrisColor.Red || lens.Outer == IrisColor.Red) || Array.Exists(_goalColors, color => color == IrisColor.Red));

        /// <summary>고리 ring에 놓인 발사점의 번호를 반환한다. 발사점이 없는 고리면 -1이다.</summary>
        internal int EmitterAt(int ring)
        {
            for (int i = 0; i < _layout.NodeCount; i++)
                if (_layout.Node(i).Ring == ring) return i;
            return -1;
        }

        /// <summary>고리 ring의 발사점이 눈 가운데가 아니라 바깥으로 쏘는지 반환한다. 발사점이 없는 고리면 거짓이다.</summary>
        internal bool ShootsOutward(int ring)
        {
            int emitter = EmitterAt(ring);
            return emitter >= 0 && _layout.Node(emitter).Direction == RingFlyDirection.Outward;
        }

        /// <summary>가운데 반반 렌즈의 첫 반이 시작하는 화면 기준 칸. 고리와 함께 돌지 않는다.</summary>
        internal int CoreSector => _coreSector;

        /// <summary>가운데 렌즈를 지나 direction으로 나가는 빛의 색을 반환한다.</summary>
        internal IrisColor CoreDye(Vector2 direction)
        {
            if (_coreOther == IrisColor.White) return _coreColor;
            // 칸 번호는 칸의 한가운데를 가리키므로 반 칸을 더해 칸의 시작부터 잰다.
            float passed = Mathf.Repeat(SectorOf(direction) + 0.5f - _coreSector, _layout.Sectors);
            return passed < _layout.Sectors * 0.5f ? _coreColor : _coreOther;
        }

        /// <summary>눈 가운데에서 point를 보는 방향의 칸을 소수까지 반환한다. 정수가 칸의 한가운데다.</summary>
        private float SectorOf(Vector2 point) => Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg * _layout.Sectors / 360f - 0.5f;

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

        /// <summary>maze의 emitter번 발사점에서 goalRadius까지 첫 경로를 반환한다. 반폭 halfWidth로 벽과 등장한 광학 요소를 판정한다.</summary>
        internal IrisBeamPath Trace(IrisDial maze, int emitter, float halfWidth, float goalRadius, bool visible)
        {
            int sourceRing = _layout.Node(emitter).Ring;
            float sector = _layout.Node(emitter).Sector + maze.ShownTurn(sourceRing);
            Vector2 direction = Direction(sector);
            Vector2 origin = direction * maze.RingMidRadius(sourceRing);
            if (ShootsOutward(sourceRing))
            {
                // 가운데를 지나지 않고 자기보다 바깥 고리만 차례로 지난다.
                for (int ring = sourceRing - 1; ring >= 0; ring--)
                {
                    if (visible && HasDeflector && AtDeflector(maze, ring, sector, halfWidth))
                        return TraceBend(maze, origin, halfWidth, goalRadius);
                    if (Blocked(maze, ring, sector, halfWidth))
                        return new IrisBeamPath(origin, direction * maze.RingMidRadius(ring));
                }
                return new IrisBeamPath(origin, direction * goalRadius, HasPrism ? -1 : TargetAt(sector));
            }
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
                    return TraceBend(maze, origin, halfWidth, goalRadius);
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

        /// <summary>index번 표적에 필요한 빛의 색을 반환한다.</summary>
        internal IrisColor GoalColor(int index) => index < _goalColors.Length ? _goalColors[index] : IrisColor.White;

        /// <summary>흰빛이 지나간 길 path를 고리 위의 렌즈와 가운데 렌즈마다 끊어 색과 함께 pieces에 더한다. 마지막 색이 표적과 다르면 표적을 끈 길을 반환한다.</summary>
        internal IrisBeamPath Dye(IrisDial maze, IrisBeamPath path, float halfWidth, List<IrisBeamPiece> pieces)
        {
            int first = pieces.Count;
            IrisColor color = IrisColor.White;
            if (path.Bend.HasValue) color = DyeLine(maze, path.Origin, path.Bend.Value, color, halfWidth, pieces);
            color = DyeLine(maze, path.Bend ?? path.Origin, path.End, color, halfWidth, pieces);
            if (path.Target < 0) return path;
            if (GoalColor(path.Target) == color)
            {
                for (int i = first; i < pieces.Count; i++) pieces[i] = new IrisBeamPiece(pieces[i].From, pieces[i].To, pieces[i].Color, true);
                return path;
            }
            return new IrisBeamPath(path.Origin, path.End, -1, path.Bend, path.Split);
        }

        /// <summary>from에서 to까지 곧은 빛이 만나는 고리 위의 렌즈와 가운데 렌즈를 가까운 순서로 찾아 토막을 pieces에 더하고 마지막 색을 반환한다.</summary>
        private IrisColor DyeLine(IrisDial maze, Vector2 from, Vector2 to, IrisColor color, float halfWidth, List<IrisBeamPiece> pieces)
        {
            const float GAP = 0.0001f;
            float length = Vector2.Distance(from, to);
            Vector2 direction = (to - from) / Mathf.Max(length, GAP);
            float projection = Vector2.Dot(from, direction);
            float passed = 0f;
            while (true)
            {
                float nearest = length - GAP;
                IrisColor? next = null;
                // 꺾이지 않은 빛만 눈 가운데를 지난다.
                if (_coreColor != IrisColor.White && from.sqrMagnitude - projection * projection < GAP && -projection > passed + GAP && -projection < nearest)
                {
                    nearest = -projection;
                    next = CoreDye(direction);
                }
                foreach (IrisLens lens in _lenses)
                {
                    float radius = maze.RingMidRadius(lens.Ring);
                    float discriminant = projection * projection + radius * radius - from.sqrMagnitude;
                    if (discriminant < 0f) continue;
                    float offset = Mathf.Sqrt(discriminant);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float distance = -projection + side * offset;
                        if (distance <= passed + GAP || distance >= nearest) continue;
                        Vector2 point = from + direction * distance;
                        float sector = SectorOf(point);
                        if (Distance(sector, lens.Sector + maze.ShownTurn(lens.Ring)) > halfWidth) continue;
                        nearest = distance;
                        // 고리의 원과 만나는 두 곳 가운데 뒤쪽이 원 밖으로 나가는 자리다.
                        next = lens.Dye(side > 0);
                    }
                }
                Vector2 start = from + direction * passed;
                if (!next.HasValue)
                {
                    pieces.Add(new IrisBeamPiece(start, to, color));
                    return color;
                }
                pieces.Add(new IrisBeamPiece(start, from + direction * nearest, color));
                color = next.Value;
                passed = nearest;
            }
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
                    float sector = SectorOf(point);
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
            int emitter = EmitterAt(ring);
            if (emitter >= 0 && Distance(local, _layout.Node(emitter).Sector) <= halfWidth) return true;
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

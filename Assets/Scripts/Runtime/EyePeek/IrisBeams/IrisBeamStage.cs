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

        /// <summary>발사점 origin, 종점 end, 표적 번호 target과 선택적인 굴절점 bend로 경로를 만든다.</summary>
        internal IrisBeamPath(Vector2 origin, Vector2 end, int target = -1, Vector2? bend = null)
        {
            Origin = origin;
            End = end;
            Target = target;
            Bend = bend;
        }
    }

    /// <summary>고리 번호는 바깥부터 센다. 노드와 가림막은 같은 고리의 회전량을 더한 칸에 있다.</summary>
    [Serializable]
    internal sealed class IrisBeamStage
    {
        [Tooltip("고리마다 같은 번호의 안쪽 방향 노드를 하나씩 둔다. 각 고리의 Walls는 빛을 가리는 칸이다.")]
        [SerializeField] private RingMazeLayout _layout;
        [Tooltip("바깥 테두리 안쪽에 고정되는 표적 칸. 발사점마다 표적 하나를 둔다.")]
        [SerializeField] private int[] _goals;

        [Header("굴절 벽 또는 눈물")]
        [Tooltip("켜면 바깥쪽에서 들어온 빛을 머금을 때만 반대편 빛이 꺾인다.")]
        [SerializeField] private bool _tear;
        [Tooltip("빛을 꺾는 고리. 바깥부터 0으로 센다.")]
        [SerializeField, Min(0)] private int _deflectorRing;
        [Tooltip("고리와 함께 도는 화살표 칸. 일반 가림막과 겹치지 않게 둔다.")]
        [SerializeField, Min(0)] private int _deflectorSector;
        [Tooltip("화살표에서 표적 원까지 시계 방향으로 비껴 나갈 칸 수. 음수는 반시계 방향, 0은 굴절 벽 없음.")]
        [SerializeField] private int _exitOffset;

        internal RingMazeLayout Layout => _layout;
        internal int[] Goals => _goals;
        internal int DeflectorRing => _deflectorRing;
        internal bool HasDeflector => !_tear && _exitOffset != 0;
        internal bool HasTear => _tear && _exitOffset != 0;

        /// <summary>칸 sector의 중심 방향을 미로 평면의 단위 벡터로 반환한다.</summary>
        private Vector2 Direction(float sector) => Shapes.Polar(1f, 90f - (sector + 0.5f) * 360f / _layout.Sectors);

        /// <summary>고리의 회전 turn과 목표 반지름 goalRadius를 사용해 굴절 벽 중심과 표적 원 위 출구를 반환한다.</summary>
        internal (Vector2 wall, Vector2 exit) Deflector(RingMaze maze, float turn, float goalRadius)
        {
            float sector = _deflectorSector + turn;
            return (Direction(sector) * maze.RingMidRadius(_deflectorRing), Direction(sector + _exitOffset) * goalRadius);
        }

        /// <summary>maze에서 눈물에 바깥쪽부터 가림막 없이 닿는 발사 고리 번호를 반환한다. halfWidth 밖이거나 막히면 -1이다.</summary>
        internal int TearSource(RingMaze maze, float halfWidth)
        {
            if (!HasTear) return -1;
            for (int source = _deflectorRing - 1; source >= 0; source--)
            {
                float sector = _layout.Node(source).Sector + maze.ShownTurn(source);
                if (!AtDeflector(maze, _deflectorRing, sector, halfWidth)) continue;
                for (int ring = source + 1; ring < _deflectorRing; ring++)
                    if (Blocked(maze, ring, sector, halfWidth)) return -1;
                return source;
            }
            return -1;
        }

        /// <summary>maze의 발사 고리에서 goalRadius까지 경로를 반환한다. 반폭 halfWidth로 충돌을 검사하고 활성화된 벽이나 차오른 눈물만 빛을 꺾는다.</summary>
        internal IrisBeamPath Trace(RingMaze maze, int sourceRing, float halfWidth, float goalRadius, bool visible, bool canBend)
        {
            float sector = _layout.Node(sourceRing).Sector + maze.ShownTurn(sourceRing);
            Vector2 direction = Direction(sector);
            Vector2 origin = direction * maze.RingMidRadius(sourceRing);
            for (int ring = sourceRing + 1; ring < _layout.RingCount; ring++)
            {
                if (visible && AtDeflector(maze, ring, sector, halfWidth))
                {
                    if (HasTear) return new IrisBeamPath(origin, Deflector(maze, maze.ShownTurn(ring), goalRadius).wall);
                    return TraceBend(maze, origin, halfWidth, goalRadius);
                }
                if (Blocked(maze, ring, sector, halfWidth))
                    return new IrisBeamPath(origin, direction * maze.RingMidRadius(ring));
            }

            float opposite = sector + _layout.Sectors * 0.5f;
            for (int ring = _layout.RingCount - 1; ring >= 0; ring--)
            {
                if (canBend && AtDeflector(maze, ring, opposite, halfWidth))
                {
                    if (HasTear) return TraceBend(maze, origin, halfWidth, goalRadius);
                    return new IrisBeamPath(origin, -direction * maze.RingMidRadius(ring));
                }
                if (Blocked(maze, ring, opposite, halfWidth))
                    return new IrisBeamPath(origin, -direction * maze.RingMidRadius(ring));
            }
            return new IrisBeamPath(origin, -direction * goalRadius, TargetAt(opposite));
        }

        /// <summary>origin에서 화살표를 거친 뒤 goalRadius로 가는 선과 각 고리의 교점을 검사해 가장 가까운 차단점 또는 표적까지의 경로를 반환한다.</summary>
        private IrisBeamPath TraceBend(RingMaze maze, Vector2 origin, float halfWidth, float goalRadius)
        {
            float turn = maze.ShownTurn(_deflectorRing);
            var (wall, exit) = Deflector(maze, turn, goalRadius);
            Vector2 direction = (exit - wall).normalized;
            float projection = Vector2.Dot(wall, direction);
            float nearest = Vector2.Distance(wall, exit);
            int target = TargetAt(_deflectorSector + turn + _exitOffset);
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
                    if (!Blocked(maze, ring, sector, halfWidth)) continue;
                    nearest = distance;
                    target = -1;
                }
            }
            return new IrisBeamPath(origin, wall + direction * nearest, target, wall);
        }

        /// <summary>maze에서 ring의 sector가 굴절 벽의 반폭 halfWidth 안에 들어오는지 반환한다.</summary>
        private bool AtDeflector(RingMaze maze, int ring, float sector, float halfWidth) =>
            ring == _deflectorRing && Distance(sector, _deflectorSector + maze.ShownTurn(ring)) <= halfWidth;

        /// <summary>표적 원에 도달한 칸 sector와 일치하는 표적 번호를 반환한다. 빗나가면 -1이다.</summary>
        private int TargetAt(float sector)
        {
            for (int i = 0; i < _goals.Length; i++)
                if (Distance(sector, _goals[i]) < 0.02f) return i;
            return -1;
        }

        /// <summary>sector의 광선이 ring의 발사점이나 반폭 halfWidth인 가림막을 지나는지 반환한다.</summary>
        private bool Blocked(RingMaze maze, int ring, float sector, float halfWidth)
        {
            float local = sector - maze.ShownTurn(ring);
            if (Distance(local, _layout.Node(ring).Sector) <= halfWidth) return true;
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

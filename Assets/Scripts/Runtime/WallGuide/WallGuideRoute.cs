using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 눈 미로의 칸 사이 통행과, 안쪽 문 앞까지의 가장 짧은 길을 찾는다.
    /// 칸은 x가 고리, y가 화면 기준 칸 번호다.
    /// </summary>
    public class WallGuideRoute
    {
        // 길이 같은 길이 여럿이면 이 번호 순서로 먼저 찾은 길을 쓴다.
        public const int OUT = 0;
        public const int CLOCKWISE = 1;
        public const int IN = 2;
        public const int COUNTER_CLOCKWISE = 3;

        private readonly IrisMaze _maze;
        private readonly Person _person;

        public WallGuideRoute(IrisMaze maze, Person person)
        {
            _maze = maze;
            _person = person;
        }

        /// <summary>화면 기준 칸 cell을 층 회전을 뺀 층 기준 칸으로 바꿔 반환한다.</summary>
        public Vector2Int ToLocal(Vector2Int cell) => new Vector2Int(cell.x, _maze.Mod(cell.y - _maze.Offset(_maze.LayerOfRing(cell.x))));

        /// <summary>층 기준 칸 local을 지금 화면 기준 칸으로 바꿔 반환한다.</summary>
        public Vector2Int ToWorld(Vector2Int local) => new Vector2Int(local.x, _maze.Mod(local.y + _maze.Offset(_maze.LayerOfRing(local.x))));

        /// <summary>cell에서 direction의 옆 칸을 반환한다.</summary>
        public Vector2Int Neighbor(Vector2Int cell, int direction)
        {
            if (direction == OUT) return new Vector2Int(cell.x - 1, cell.y);
            if (direction == IN) return new Vector2Int(cell.x + 1, cell.y);
            return new Vector2Int(cell.x, _maze.Mod(cell.y + (direction == COUNTER_CLOCKWISE ? 1 : -1)));
        }

        /// <summary>cell에서 direction으로 벽과 잠긴 문 없이 지금 깊이 안을 갈 수 있는지 반환한다.</summary>
        public bool CanMove(Vector2Int cell, int direction)
        {
            if (direction == CLOCKWISE) return _maze.IsRadialOpen(cell.x, _maze.Mod(cell.y - 1));
            if (direction == COUNTER_CLOCKWISE) return _maze.IsRadialOpen(cell.x, cell.y);
            if (!_maze.InDepth(Neighbor(cell, direction).x)) return false;
            int arcRing = direction == OUT ? cell.x - 1 : cell.x;
            return _maze.IsArcOpen(arcRing, cell.y, out MazeGate gate) && (gate == null || gate.CanPass(_person));
        }

        /// <summary>cell이 지금 깊이의 안쪽 문 바로 앞 칸인지 반환한다.</summary>
        public bool IsGoal(Vector2Int cell)
        {
            if (cell.x != _maze.DepthLastRing) return false;
            _maze.IsArcOpen(cell.x, cell.y, out MazeGate gate);
            return gate != null;
        }

        /// <summary>cell의 안쪽에 있는 문을 반환한다. 없으면 null이다.</summary>
        public MazeGate InnerGate(Vector2Int cell)
        {
            _maze.IsArcOpen(cell.x, cell.y, out MazeGate gate);
            return gate;
        }

        /// <summary>from에서 안쪽 문 앞까지 길이 남아 있는지 반환한다.</summary>
        public bool CanReachGoal(Vector2Int from) => FindShortestPath(from) != null;

        /// <summary>
        /// from에서 안쪽 문 앞까지의 가장 짧은 길을 찾는다.
        /// from과 지금 벽 배치를 사용하며, from부터 문 앞까지의 화면 기준 칸 목록을 반환한다. 길이 없으면 null이다.
        /// </summary>
        public List<Vector2Int> FindShortestPath(Vector2Int from)
        {
            var parents = new Dictionary<Vector2Int, Vector2Int> { { from, from } };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                if (IsGoal(cell))
                {
                    var path = new List<Vector2Int> { cell };
                    while (cell != from)
                    {
                        cell = parents[cell];
                        path.Add(cell);
                    }
                    path.Reverse();
                    return path;
                }
                for (int direction = 0; direction < 4; direction++)
                {
                    Vector2Int next = Neighbor(cell, direction);
                    if (!CanMove(cell, direction) || parents.ContainsKey(next)) continue;
                    parents.Add(next, cell);
                    queue.Enqueue(next);
                }
            }
            return null;
        }
    }
}

using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>출발하기 전에 시선이 갈 길을 미로 위에 선으로 그린다.</summary>
    public class WallGuidePathView
    {
        private const int POINTS_PER_STEP = 4;

        private readonly IrisMaze _maze;
        private readonly LineRenderer _line;

        public WallGuidePathView(IrisMaze maze)
        {
            _maze = maze;
            var view = new GameObject("가는 길");
            view.transform.SetParent(maze.transform, false);
            _line = Shapes.Ensure(view, maze.LineMaterial, 5);
            _line.enabled = false;
        }

        /// <summary>
        /// 칸 목록 path를 잇는 선을 그린다. 같은 고리를 옆으로 가는 구간은 둥글게 잇는다.
        /// path(화면 기준 칸), color, width를 사용하며, 선의 모양과 표시 상태를 바꾼다.
        /// </summary>
        public void Show(List<Vector2Int> path, Color color, float width)
        {
            var points = new List<Vector3> { _maze.CellLocal(path[0].x, path[0].y) };
            for (int i = 1; i < path.Count; i++)
            {
                Vector2Int from = path[i - 1];
                Vector2Int to = path[i];
                for (int n = 1; n <= POINTS_PER_STEP; n++)
                {
                    float progress = n / (float)POINTS_PER_STEP;
                    float radius = Mathf.Lerp(_maze.RingMid(from.x), _maze.RingMid(to.x), progress);
                    float angle = Mathf.LerpAngle((from.y + 0.5f) * _maze.SectorDeg, (to.y + 0.5f) * _maze.SectorDeg, progress);
                    points.Add(Shapes.Polar(radius, angle));
                }
            }

            Shapes.SetPoints(_line, points.ToArray(), false);
            Shapes.SetColor(_line, color);
            _line.widthMultiplier = width;
            _line.enabled = true;
        }

        /// <summary>선을 감춘다.</summary>
        public void Hide() => _line.enabled = false;
    }
}

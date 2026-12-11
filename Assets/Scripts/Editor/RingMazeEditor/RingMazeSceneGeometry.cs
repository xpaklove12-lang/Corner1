using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 씬 화면의 링 미로와 칸 번호 사이를 오가는 도구. 마우스 광선을 층과 칸으로 바꾸고, 칸과 벽 자리를 씬에 덧그린다.
    /// 칸은 맨 위에서 시작해 시계 방향으로 센다.
    /// </summary>
    public static class RingMazeSceneGeometry
    {
        private const int ARC_STEPS = 8;

        /// <summary>
        /// 층 경계의 반지름을 계산한다. 층 0의 바깥 경계가 t=0이다.
        /// maze, layout, 층 ring, 층 안 위치 t(0 바깥, 1 안쪽)를 사용하며, 로컬 반지름을 반환한다.
        /// </summary>
        public static float Radius(RingMaze maze, RingMazeLayout layout, int ring, float t)
        {
            return Mathf.Lerp(maze.MazeOuterRadius, maze.PupilRadius, (ring + t) / layout.RingCount);
        }

        /// <summary>
        /// 로컬 반지름과 칸 위치를 씬 좌표로 바꾼다.
        /// maze, layout, radius, 칸 위치 sectorPos(0은 칸 0의 왼쪽 경계)를 사용하며, 월드 좌표를 반환한다.
        /// </summary>
        public static Vector3 Point(RingMaze maze, RingMazeLayout layout, float radius, float sectorPos)
        {
            float rad = (90f - sectorPos * 360f / layout.Sectors) * Mathf.Deg2Rad;
            return maze.transform.TransformPoint(new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f));
        }

        /// <summary>
        /// 마우스 광선이 가리키는 층과 칸을 찾는다.
        /// maze, layout, 광선 ray를 사용하며, 찾으면 true와 층, 화면 칸, 칸 안 위치 fraction(0 왼쪽 끝, 1 오른쪽 끝)을 반환한다. 미로 밖이나 동공이면 false다.
        /// </summary>
        public static bool HitTest(RingMaze maze, RingMazeLayout layout, Ray ray, out int ring, out int screen, out float fraction)
        {
            ring = -1;
            screen = -1;
            fraction = 0f;
            Transform t = maze.transform;
            Plane plane = new Plane(t.forward, t.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            Vector3 local = t.InverseTransformPoint(ray.GetPoint(distance));
            float radius = new Vector2(local.x, local.y).magnitude;
            float outer = maze.MazeOuterRadius;
            float inner = maze.PupilRadius;
            if (radius > outer || radius < inner) return false;

            ring = Mathf.Clamp(Mathf.FloorToInt((outer - radius) / (outer - inner) * layout.RingCount), 0, layout.RingCount - 1);
            float clockwise = Mathf.Repeat(90f - Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg, 360f);
            float pos = clockwise / 360f * layout.Sectors;
            screen = Mathf.Clamp(Mathf.FloorToInt(pos), 0, layout.Sectors - 1);
            fraction = pos - screen;
            return true;
        }

        /// <summary>
        /// 칸 하나를 반투명 색으로 덧칠한다.
        /// maze, layout, 층, 화면 칸, 색을 사용하며, 씬 화면에 그린다.
        /// </summary>
        public static void FillCell(RingMaze maze, RingMazeLayout layout, int ring, int screen, Color color)
        {
            float outer = Radius(maze, layout, ring, 0f);
            float inner = Radius(maze, layout, ring, 1f);
            Handles.color = color;
            for (int i = 0; i < ARC_STEPS; i++)
            {
                float a0 = screen + i / (float)ARC_STEPS;
                float a1 = screen + (i + 1) / (float)ARC_STEPS;
                Handles.DrawAAConvexPolygon(Point(maze, layout, inner, a0), Point(maze, layout, outer, a0), Point(maze, layout, outer, a1), Point(maze, layout, inner, a1));
            }
        }

        /// <summary>
        /// 칸 사이의 벽 자리를 선으로 그린다.
        /// maze, layout, 층, 경계 번호 boundary(칸 k의 왼쪽이 k), 색, 굵기를 사용하며, 씬 화면에 그린다.
        /// </summary>
        public static void DrawWallSpot(RingMaze maze, RingMazeLayout layout, int ring, int boundary, Color color, float width)
        {
            Handles.color = color;
            Handles.DrawAAPolyLine(width, Point(maze, layout, Radius(maze, layout, ring, 1f), boundary), Point(maze, layout, Radius(maze, layout, ring, 0f), boundary));
        }

        /// <summary>
        /// 칸의 안쪽 경계 호를 선으로 그린다.
        /// maze, layout, 층, 화면 칸, 색, 굵기를 사용하며, 씬 화면에 그린다.
        /// </summary>
        public static void DrawInnerArc(RingMaze maze, RingMazeLayout layout, int ring, int screen, Color color, float width)
        {
            float radius = Radius(maze, layout, ring, 1f);
            Vector3[] pts = new Vector3[ARC_STEPS + 1];
            for (int i = 0; i <= ARC_STEPS; i++) pts[i] = Point(maze, layout, radius, screen + i / (float)ARC_STEPS);
            Handles.color = color;
            Handles.DrawAAPolyLine(width, pts);
        }
    }
}

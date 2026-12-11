using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>에디터 창에서 고를 수 있는 도구.</summary>
    public enum RingMazeTool { Select, Wall, Gap, RotatingNode, FixedNode, Warp, Direction, Erase }

    /// <summary>
    /// 고른 도구를 클릭한 칸에 적용한다. 워프홀을 두 번에 나눠 놓는 상태를 들고 있다.
    /// 실제 쓰기는 RingMazeEditOps, 놓기 판단은 RingMazeEditRules가 맡는다.
    /// </summary>
    public class RingMazeToolApplier
    {
        public static readonly RingFlyDirection[] DIRECTION_ORDER =
        {
            RingFlyDirection.Inward, RingFlyDirection.Outward, RingFlyDirection.Clockwise, RingFlyDirection.CounterClockwise
        };

        public RingFlyDirection PlaceDirection { get; set; } = RingFlyDirection.Inward;
        public bool WarpPending { get; private set; }
        public int WarpRing { get; private set; }
        public int WarpScreen { get; private set; }

        /// <summary>워프홀 첫 구멍만 놓은 상태를 취소한다. WarpPending을 false로 만든다.</summary>
        public void CancelWarp() => WarpPending = false;

        /// <summary>
        /// 도구를 칸에 적용한다. 선택 도구는 아무것도 바꾸지 않는다.
        /// so, layout, tool, 층 ring, 화면 칸 screen, 칸의 오른쪽 절반을 눌렀는지 rightHalf를 사용하며, 에셋을 바꾸고 알릴 말을 반환한다. 알릴 것이 없으면 빈 글이다.
        /// </summary>
        public string Apply(SerializedObject so, RingMazeLayout layout, RingMazeTool tool, int ring, int screen, bool rightHalf)
        {
            int local = RingMazeEditRules.LocalSector(layout, ring, screen);
            string reason;
            switch (tool)
            {
                case RingMazeTool.Wall:
                {
                    int wall = rightHalf ? local : layout.Wrap(local - 1);
                    bool on = layout.Ring(ring).HasWall(wall);
                    RingMazeEditOps.ToggleWall(so, ring, wall);
                    return (rightHalf ? "오른쪽 벽 " : "왼쪽 벽 ") + (on ? "끔" : "켬");
                }
                case RingMazeTool.Gap:
                {
                    int gapSector = ring == layout.RingCount - 1 ? screen : local;
                    bool on = layout.Ring(ring).HasGap(gapSector);
                    RingMazeEditOps.ToggleGap(so, ring, gapSector);
                    return "안쪽 길 " + (on ? "막음" : "뚫음");
                }
                case RingMazeTool.RotatingNode:
                    if (!RingMazeEditRules.CanPlaceRotating(layout, ring, screen, out reason)) return reason;
                    RingMazeEditOps.AddNode(so, RingNodeKind.Rotating, ring, local, PlaceDirection);
                    return "회전 노드를 놓았다.";
                case RingMazeTool.FixedNode:
                    if (!RingMazeEditRules.CanPlaceFixed(layout, ring, screen, out reason)) return reason;
                    RingMazeEditOps.AddNode(so, RingNodeKind.Fixed, ring, screen, PlaceDirection);
                    return "고정 노드를 놓았다.";
                case RingMazeTool.Warp:
                    return ApplyWarp(so, layout, ring, screen, local);
                case RingMazeTool.Direction:
                    return TurnDirection(so, layout, ring, screen);
                case RingMazeTool.Erase:
                    return Erase(so, layout, ring, screen);
                default:
                    return "";
            }
        }

        /// <summary>
        /// 워프홀 도구를 적용한다. 첫 클릭은 첫 구멍을 정하고, 두 번째 클릭은 짝 구멍을 놓아 한 쌍을 만든다.
        /// so, layout, ring, screen, local을 사용하며, 알릴 말을 반환한다.
        /// </summary>
        private string ApplyWarp(SerializedObject so, RingMazeLayout layout, int ring, int screen, int local)
        {
            if (!RingMazeEditRules.CanPlaceWarp(layout, ring, screen, out string reason)) return reason;
            if (!WarpPending)
            {
                WarpPending = true;
                WarpRing = ring;
                WarpScreen = screen;
                return "첫 구멍을 정했다. 짝 구멍 칸을 누른다.";
            }
            if (ring == WarpRing && screen == WarpScreen) return "첫 구멍과 같은 칸이다.";
            RingMazeEditOps.AddWarp(so, WarpRing, RingMazeEditRules.LocalSector(layout, WarpRing, WarpScreen), ring, local);
            WarpPending = false;
            return "워프홀 한 쌍을 놓았다.";
        }

        /// <summary>
        /// 칸의 노드 방향을 다음 방향으로 돌린다. 순서는 동공 쪽, 바깥쪽, 시계, 반시계다.
        /// so, layout, ring, screen을 사용하며, 그 노드의 방향을 바꾸고 알릴 말을 반환한다.
        /// </summary>
        private static string TurnDirection(SerializedObject so, RingMazeLayout layout, int ring, int screen)
        {
            int node = RingMazeEditRules.FindNode(layout, ring, screen);
            if (node < 0) return "방향을 돌릴 노드가 없다.";
            int next = (System.Array.IndexOf(DIRECTION_ORDER, layout.Node(node).Direction) + 1) % DIRECTION_ORDER.Length;
            RingMazeEditOps.SetDirection(so, node, DIRECTION_ORDER[next]);
            return "방향을 돌렸다.";
        }

        /// <summary>
        /// 칸의 노드나 워프홀을 지운다. 노드가 먼저고, 없으면 워프홀 쌍을 지운다.
        /// so, layout, ring, screen을 사용하며, 알릴 말을 반환한다.
        /// </summary>
        private static string Erase(SerializedObject so, RingMazeLayout layout, int ring, int screen)
        {
            int node = RingMazeEditRules.FindNode(layout, ring, screen);
            if (node >= 0)
            {
                RingMazeEditOps.RemoveNode(so, node);
                return "노드를 지웠다.";
            }
            int warp = RingMazeEditRules.FindWarp(layout, ring, screen, out _);
            if (warp >= 0)
            {
                RingMazeEditOps.RemoveWarp(so, warp);
                return "워프홀 쌍을 지웠다.";
            }
            return "지울 노드나 워프홀이 없다.";
        }
    }
}

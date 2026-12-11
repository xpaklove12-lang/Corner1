namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 링 미로 에디터가 칸에 무엇을 놓을 수 있는지 판단하는 규칙 모음.
    /// 칸 번호 변환과 칸 안의 노드, 워프홀 찾기도 함께 맡는다.
    /// </summary>
    public static class RingMazeEditRules
    {
        public const int MAX_NODES = 32;

        /// <summary>
        /// 층 기준 칸을 시작 회전을 적용한 화면 칸으로 바꾼다.
        /// layout, ring, local을 사용하며, 화면 칸 번호를 반환한다.
        /// </summary>
        public static int ScreenSector(RingMazeLayout layout, int ring, int local) => layout.Wrap(local + layout.Ring(ring).StartTurn);

        /// <summary>
        /// 화면 칸을 층 기준 칸으로 바꾼다.
        /// layout, ring, screen을 사용하며, 층 기준 칸 번호를 반환한다.
        /// </summary>
        public static int LocalSector(RingMazeLayout layout, int ring, int screen) => layout.Wrap(screen - layout.Ring(ring).StartTurn);

        /// <summary>
        /// 노드가 시작 상태에서 놓인 화면 칸을 계산한다.
        /// layout, node를 사용하며, 화면 칸 번호를 반환한다.
        /// </summary>
        public static int NodeScreenSector(RingMazeLayout layout, RingNode node)
        {
            return node.Kind == RingNodeKind.Fixed ? layout.Wrap(node.Sector) : ScreenSector(layout, node.Ring, node.Sector);
        }

        /// <summary>
        /// 화면 칸에 놓인 노드를 찾는다.
        /// layout, ring, screen을 사용하며, 노드 번호를 반환한다. 없으면 -1이다.
        /// </summary>
        public static int FindNode(RingMazeLayout layout, int ring, int screen)
        {
            for (int i = 0; i < layout.NodeCount; i++)
            {
                RingNode n = layout.Node(i);
                if (n.Ring == ring && NodeScreenSector(layout, n) == screen) return i;
            }
            return -1;
        }

        /// <summary>
        /// 화면 칸에 놓인 워프홀 구멍을 찾는다.
        /// layout, ring, screen을 사용하며, 워프홀 번호를 반환하고 isB에 짝 쪽 구멍인지 담는다. 없으면 -1이다.
        /// </summary>
        public static int FindWarp(RingMazeLayout layout, int ring, int screen, out bool isB)
        {
            isB = false;
            for (int i = 0; i < layout.WarpCount; i++)
            {
                RingWarp w = layout.Warp(i);
                if (w.RingA == ring && ScreenSector(layout, ring, w.SectorA) == screen) return i;
                if (w.RingB == ring && ScreenSector(layout, ring, w.SectorB) == screen)
                {
                    isB = true;
                    return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// 층에 회전 노드나 워프홀 구멍이 있는지 확인한다.
        /// layout, ring을 사용하며, 있으면 true를 반환한다.
        /// </summary>
        public static bool HasMoving(RingMazeLayout layout, int ring)
        {
            for (int i = 0; i < layout.NodeCount; i++)
            {
                RingNode n = layout.Node(i);
                if (n.Kind == RingNodeKind.Rotating && n.Ring == ring) return true;
            }
            for (int i = 0; i < layout.WarpCount; i++)
            {
                RingWarp w = layout.Warp(i);
                if (w.RingA == ring || w.RingB == ring) return true;
            }
            return false;
        }

        /// <summary>
        /// 칸이 비어 있는지 확인한다.
        /// layout, ring, screen을 사용하며, 비어 있으면 true를, 아니면 reason에 이유를 담아 false를 반환한다.
        /// </summary>
        private static bool IsEmpty(RingMazeLayout layout, int ring, int screen, out string reason)
        {
            reason = "";
            if (FindNode(layout, ring, screen) >= 0) reason = "이미 노드가 있는 칸이다.";
            else if (FindWarp(layout, ring, screen, out _) >= 0) reason = "이미 워프홀 구멍이 있는 칸이다.";
            return reason.Length == 0;
        }

        /// <summary>
        /// 칸에 회전 노드를 놓을 수 있는지 확인한다.
        /// layout, ring, screen을 사용하며, 놓을 수 있으면 true를, 아니면 reason에 이유를 담아 false를 반환한다.
        /// </summary>
        public static bool CanPlaceRotating(RingMazeLayout layout, int ring, int screen, out string reason)
        {
            if (layout.NodeCount >= MAX_NODES) { reason = "노드는 32개까지 둘 수 있다."; return false; }
            if (!IsEmpty(layout, ring, screen, out reason)) return false;
            if (RingMazeRules.HasFixedNodes(layout, ring)) { reason = "이 층에는 고정 노드가 있어 도는 것을 섞을 수 없다."; return false; }
            reason = "";
            return true;
        }

        /// <summary>
        /// 칸에 고정 노드를 놓을 수 있는지 확인한다.
        /// layout, ring, screen을 사용하며, 놓을 수 있으면 true를, 아니면 reason에 이유를 담아 false를 반환한다.
        /// </summary>
        public static bool CanPlaceFixed(RingMazeLayout layout, int ring, int screen, out string reason)
        {
            if (layout.NodeCount >= MAX_NODES) { reason = "노드는 32개까지 둘 수 있다."; return false; }
            if (!IsEmpty(layout, ring, screen, out reason)) return false;
            if (HasMoving(layout, ring)) { reason = "이 층에는 회전 노드나 워프홀이 있어 고정 노드를 섞을 수 없다."; return false; }
            reason = "";
            return true;
        }

        /// <summary>
        /// 칸에 워프홀 구멍을 놓을 수 있는지 확인한다.
        /// layout, ring, screen을 사용하며, 놓을 수 있으면 true를, 아니면 reason에 이유를 담아 false를 반환한다.
        /// </summary>
        public static bool CanPlaceWarp(RingMazeLayout layout, int ring, int screen, out string reason)
        {
            if (!IsEmpty(layout, ring, screen, out reason)) return false;
            if (RingMazeRules.HasFixedNodes(layout, ring)) { reason = "이 층에는 고정 노드가 있어 도는 것을 섞을 수 없다."; return false; }
            reason = "";
            return true;
        }
    }
}

using System.Collections.Generic;

using UnityEngine;

using static EyeMaze.FacilityEquipment;

namespace EyeMaze
{
    /// <summary>건물의 복도와 부속실, 출입구를 같은 도면 좌표로 그려 수색 후보와 시야를 대조한다.</summary>
    internal sealed class FacilityOverlay
    {
        internal const int WIDTH = 720;
        internal const int HEIGHT = 432;
        private const int WALL = 5;
        private static readonly Color32 Ink = new Color32(40, 61, 71, 255);
        private static readonly Color32 Detail = new Color32(90, 115, 125, 255);
        private static readonly Color32 Paper = new Color32(253, 251, 239, 255);
        private static readonly Color32 Hall = new Color32(246, 224, 178, 255);
        private static readonly Color32 Glass = new Color32(53, 145, 158, 255);
        private static readonly Color32 Rail = new Color32(171, 53, 34, 255);
        private static readonly Color32 Yellow = new Color32(255, 202, 54, 255);
        private static readonly Color32 Metal = new Color32(192, 208, 206, 255);
        private static readonly Color32 Route = new Color32(0, 104, 85, 255);
        private static readonly Color32 Sight = new Color32(8, 75, 145, 255);
        private static readonly Color32 Match = new Color32(142, 206, 252, 255);
        private static readonly Color32 PhotoEdge = new Color32(221, 101, 12, 255);
        private static readonly RectInt Sheet = new RectInt(0, 0, WIDTH, HEIGHT);
        private readonly Color32[] _pixels = new Color32[WIDTH * HEIGHT];
        private IdentityCase _plan;
        private PlanSpace _local;
        private int _selected;
        private int _hover;
        private int _found;
        private int _excluded;
        private int _hints;

        /// <summary>도면 plan에 사진 단서 hints를 표시하고 복도를 연결해 전체도 atlas의 area만 갱신한다.</summary>
        internal void Stamp(Texture2D atlas, IdentityCase plan, RectInt area, int hints)
        {
            Draw(null, plan, -1, -1, -1, 0, hints);
            _local = new PlanSpace(Sheet, DoorSide.North);
            foreach (RectInt hall in plan.Halls)
            {
                if (hall.xMin <= 16) Fill(0, hall.y + 3, hall.x + 5, hall.height - 6, Hall);
                if (hall.xMax >= WIDTH - 16) Fill(hall.xMax - 5, hall.y + 3, WIDTH - hall.xMax + 5, hall.height - 6, Hall);
                if (hall.yMin <= 20) Fill(hall.x + 3, 0, hall.width - 6, hall.y + 5, Hall);
                if (hall.yMax >= HEIGHT - 20) Fill(hall.x + 3, hall.yMax - 5, hall.width - 6, HEIGHT - hall.yMax + 5, Hall);
            }
            atlas.SetPixels32(area.x, FacilityCampusPlan.HEIGHT - area.yMax, WIDTH, HEIGHT, _pixels);
        }

        /// <summary>도면 plan에 사진 단서 hints, 선택 selected, 커서 hover, 발견 found와 제외 excluded를 그려 texture를 갱신한다.</summary>
        internal void Draw(Texture2D texture, IdentityCase plan, int selected, int hover, int found, int excluded,
            int hints)
        {
            if (_plan == plan && _selected == selected && _hover == hover && _found == found &&
                _excluded == excluded && _hints == hints) return;
            _plan = plan;
            _selected = selected;
            _hover = hover;
            _found = found;
            _excluded = excluded;
            _hints = hints;

            _local = new PlanSpace(Sheet, DoorSide.North);
            Corridors(plan.Halls);
            foreach (PlanStructure feature in plan.Structures) Structure(feature);
            if (found < 0 && selected >= 0) DispatchPath(plan, selected);
            for (int i = 0; i < plan.CandidateCount; i++)
            {
                _local = plan.SpaceAt(i);
                bool crossed = (excluded & (1 << i)) != 0;
                bool marked = (hints & (1 << i)) != 0;
                Color32 floor = i == found ? new Color32(255, 194, 164, 255) :
                    i == selected ? new Color32(255, 224, 142, 255) :
                    i == hover ? new Color32(199, 228, 247, 255) :
                    crossed ? new Color32(210, 211, 202, 255) :
                    marked ? Match : Paper;
                Room(plan.RoomAt(i).Equipment, floor);
                if (!crossed && marked) TraceRoom();
                if (crossed) Strike();
            }
            if (found < 0 && hover >= 0) ShowSight(plan.SpaceAt(hover), plan.Halls);
            if (texture != null)
            {
                texture.SetPixels32(_pixels);
                texture.Apply(false);
            }
        }

        /// <summary>현재 방의 너비와 깊이에 맞춰 출입구를 비우고 보고 있는 사진의 범위를 주황색으로 두른다.</summary>
        private void TraceRoom()
        {
            int w = _local.Width;
            int h = _local.Depth;
            int line = 5;
            Fill(WALL, WALL, line, h - 2 * WALL, PhotoEdge);
            Fill(w - WALL - line, WALL, line, h - 2 * WALL, PhotoEdge);
            Fill(WALL, h - WALL - line, w - 2 * WALL, line, PhotoEdge);
            Fill(WALL, WALL, w / 2 - 16 - WALL, line, PhotoEdge);
            Fill(w / 2 + 16, WALL, w / 2 - 16 - WALL, line, PhotoEdge);
        }

        /// <summary>통로 halls의 외벽을 먼저 놓고 겹친 구간을 열어 하나의 복도로 연결한다.</summary>
        private void Corridors(IReadOnlyList<RectInt> halls)
        {
            Fill(0, 0, WIDTH, HEIGHT, new Color32(231, 230, 213, 255));
            Color32 grid = new Color32(211, 214, 199, 255);
            for (int x = 0; x < WIDTH; x += 16) Fill(x, 0, 1, HEIGHT, grid);
            for (int y = 0; y < HEIGHT; y += 16) Fill(0, y, WIDTH, 1, grid);
            foreach (RectInt r in halls) Fill(r.x - 2, r.y - 2, r.width + 4, r.height + 4, Ink);
            foreach (RectInt r in halls) Fill(r.x + 2, r.y + 2, r.width - 4, r.height - 4, Hall);
            foreach (RectInt r in halls)
            {
                Color32 seam = new Color32(205, 177, 132, 255);
                if (r.width > r.height)
                    for (int x = r.x + 20; x < r.xMax - 8; x += 24) Fill(x, r.y + 4, 1, r.height - 8, seam);
                else
                    for (int y = r.y + 20; y < r.yMax - 8; y += 24) Fill(r.x + 4, y, r.width - 8, 1, seam);
            }
        }

        /// <summary>평면도 부속 공간 feature에 계단, 화물 승강기, 원통 탱크나 설비실을 표시한다.</summary>
        private void Structure(PlanStructure feature)
        {
            _local = feature.Space;
            int w = _local.Width;
            int h = _local.Depth;
            int middle = w / 2;
            Frame(0, 0, w, h, WALL, Ink, Metal);
            switch (feature.Kind)
            {
                case StructureKind.Stairs:
                    Fill(5, -2, w - 10, h - 7, Hall);
                    for (int y = 12; y < h - 8; y += 10) Fill(11, y, w - 22, 2, Detail);
                    Fill(7, 6, 5, h - 14, Rail);
                    Fill(w - 12, 6, 5, h - 14, Rail);
                    Fill(middle - 2, 18, 4, h - 36, Ink);
                    for (int i = 0; i < 10; i++) Fill(middle - i, h - 15 - i, 2 * i + 1, 1, Ink);
                    break;
                case StructureKind.Lift:
                    for (int y = 0; y <= h - 24; y++)
                    {
                        int offset = y * (w - 24) / (h - 24);
                        Fill(11 + offset, y + 11, 4, 4, Ink);
                        Fill(w - 14 - offset, y + 11, 4, 4, Ink);
                    }
                    Fill(middle - 20, -2, 40, 7, Hall);
                    Fill(middle - 1, 0, 3, 6, Ink);
                    break;
                case StructureKind.Tanks:
                    Fill(middle - 3, 6, 6, h - 12, Detail);
                    for (int y = 32; y < h - 20; y += 56) Tank(middle, y, 20);
                    break;
                case StructureKind.Utility:
                    for (int x = 12; x < w - 20; x += 20) Frame(x, 10, 16, h - 20, 2, Detail, Paper);
                    break;
            }
        }

        /// <summary>현재 방의 너비와 깊이에 맞춰 벽체와 입구, 바닥색 floor와 시설 equipment를 배치한다.</summary>
        private void Room(FacilityEquipment equipment, Color32 floor)
        {
            int w = _local.Width;
            int h = _local.Depth;
            int mid = w / 2;
            Frame(0, 0, w, h, WALL, Ink, floor);
            Fill(mid - 15, -2, 30, 7, Hall);
            Fill(mid - 15, 4, 3, 29, Ink);
            for (int k = 0; k <= 46; k++)
            {
                float a = k * Mathf.PI / 92f;
                Fill(mid - 15 + Mathf.RoundToInt(29 * Mathf.Cos(a)), 4 + Mathf.RoundToInt(29 * Mathf.Sin(a)), 2, 2, Detail);
            }
            for (int x = 0; x < w; x += w - 10)
            {
                Fill(x, 0, 10, 10, Ink);
                Fill(x, h - 10, 10, 10, Ink);
            }

            if ((equipment & Archive) != 0) Stacks(equipment);
            else if ((equipment & Pool) != 0) Reservoir(equipment);
            else if ((equipment & (SingleScreen | MultipleScreens)) != 0) Surveillance(equipment);
            else if ((equipment & Tanks) != 0)
            {
                int spacing = Mathf.Min(48, (w - 20) / 3);
                Fill(8, h - 32, w - 16, 5, Glass);
                for (int n = -1; n <= 1; n++) Tank(mid + n * spacing, h - 30, 17);
                if ((equipment & WaterSupply) != 0) Fill(10, 24, 6, h - 55, Glass);
            }
            else Observation(equipment);
        }

        /// <summary>서쪽 구역의 equipment를 사용해 관찰석과 유리 칸막이 또는 작업대를 그린다.</summary>
        private void Observation(FacilityEquipment equipment)
        {
            int w = _local.Width;
            int h = _local.Depth;
            if ((equipment & ThreeSeats) != 0)
            {
                int divider = Mathf.Max(44, h * 3 / 5);
                for (int i = -1; i <= 1; i++)
                {
                    int x = w / 2 + i * Mathf.Min(36, (w - 16) / 3);
                    int y = (h + divider) / 2 - 10;
                    Frame(x - 10, y, 20, 18, 3, Ink, new Color32(68, 149, 104, 255));
                    Fill(x - 11, y + 16, 22, 5, Ink);
                }
                Fill(4, divider, w - 8, 5, Glass);
                Fill(4, divider + 7, w - 8, 2, Detail);
                Fill(7, divider, 12, 8, Ink);
                Fill(w - 19, divider, 12, 8, Ink);
                Frame(10, divider - 21, w / 4, 16, 2, Detail, Metal);
            }
            else if ((equipment & ColdStorage) != 0)
            {
                for (int i = 0; i < 5; i++)
                    Frame(10 + i * (w - 20) / 5, h - 48, (w - 20) / 5 - 2, 36, 3, Detail, Metal);
                Fill(5, h - 56, w - 10, 4, Glass);
            }
            else if ((equipment & WaterSupply) != 0)
            {
                for (int i = 0; i < 3; i++)
                    Frame(11, 43 + i * 24, w - 43, 20, 3, Detail, new Color32(159, 207, 218, 255));
                Fill(w - 26, 30, 6, h - 38, Glass);
            }
            else
            {
                for (int i = 0; i < 3; i++) Frame(12 + i * 29, h - 41, 26, 27, 3, Detail, Metal);
                Fill(w - 22, 35, 7, h - 42, Yellow);
            }
        }

        /// <summary>보행교와 벽 쪽 통로, 계단과 사다리, 야간 철문의 배치를 equipment에 따라 그린다.</summary>
        private void Reservoir(FacilityEquipment equipment)
        {
            int w = _local.Width;
            int h = _local.Depth;
            int end = h - 15;
            Frame(12, 38, w - 24, h - 51, 4, Ink, new Color32(111, 183, 209, 255));
            for (int y = 52; y < end - 10; y += 26)
                for (int x = 21 + y % 3 * 5; x < w - 36; x += 38)
                {
                    Fill(x, y, 11, 2, Paper);
                    Fill(x + 8, y + 4, 10, 2, Paper);
                }

            int cx = (equipment & Bridge) == 0 ? 25 : w / 2;
            int length = end - 83;
            Frame(cx - 13, 34, 26, length + 4, 2, Ink, Yellow);
            Fill(cx - 7, 35, 14, length + 2, Detail);
            for (int y = 42; y < end - 50; y += 12) Fill(cx - 7, y, 14, 2, Metal);
            if ((equipment & SubmergedSteps) != 0)
            {
                Frame(cx - 20, end - 47, 40, 38, 3, Ink, Yellow);
                for (int i = 0; i < 5; i++) Fill(cx - 13, end - 42 + 6 * i, 26, 4, Ink);
            }
            else
            {
                Fill(cx - 7, end - 48, 3, 34, Ink);
                Fill(cx + 5, end - 48, 3, 34, Ink);
                for (int k = 0; k < 4; k++) Fill(cx - 6, end - 47 + 9 * k, 12, 2, Ink);
            }

            if ((equipment & BlockedBridge) == 0) return;
            int gate = h / 2;
            Fill(cx - 26, gate - 10, 52, 20, Ink);
            for (int i = 0; i < 14; i++)
                for (int k = -20; k < 20; k += 10)
                    Fill(cx + k - 3 + i / 2, gate - 7 + i, 6, 1, Rail);
        }

        /// <summary>감시 화면을 정면으로 볼 때의 창 방향과 칸막이 재질을 equipment에서 읽어 배치한다.</summary>
        private void Surveillance(FacilityEquipment equipment)
        {
            int w = _local.Width;
            int h = _local.Depth;
            if ((equipment & Tanks) != 0)
            {
                // 모니터를 향하면 출입구를 볼 때와 좌우가 바뀐다.
                int side = (equipment & RightTanks) != 0 ? 0 : w - WALL;
                Fill(side - 1, h / 3, 7, h / 2, Glass);
                Fill(side + 2, h / 3 + 2, 1, h / 2 - 4, Paper);
            }
            int count = (equipment & MultipleScreens) == 0 ? 1 : 5;
            int pitch = Mathf.Min(24, (w - 18) / 5);
            int cx = w / 2;
            for (int i = 0; i < count; i++)
                Frame(cx - count * pitch / 2 + pitch * i, h - 28, pitch - 2, 16, 3, Ink, Glass);
            Frame(cx - 40, h - 53, 80, 19, 2, Detail, Metal);
            Frame(cx - 10, h - 74, 20, 16, 2, Ink, Paper);
            if ((equipment & MeshDoor) != 0)
            {
                Fill(9, 14, 32, 23, Ink);
                for (int u = 0; u < 4; u++)
                    for (int v = 0; v < 3; v++) Fill(11 + 8 * u, 16 + 7 * v, 6, 5, Paper);
            }
            else if ((equipment & GlassDoor) != 0) Frame(9, 14, 32, 23, 3, Glass, Paper);
        }

        /// <summary>서가의 줄 수와 문을 바라볼 때의 비상구 표지 위치를 equipment에 맞춘다.</summary>
        private void Stacks(FacilityEquipment equipment)
        {
            int w = _local.Width;
            int h = _local.Depth;
            int count = (equipment & ThreeStacks) != 0 ? 3 : 2;
            int pitch = (w - 18) / count;
            for (int i = 0; i < count; i++)
            {
                int x = 9 + i * pitch + pitch / 2 - 9;
                Frame(x, 50, 18, h - 66, 3, Ink, new Color32(201, 176, 135, 255));
                bool banded = (equipment & RedBands) != 0;
                for (int y = 63; y < h - 19; y += 14)
                    Fill(x + 2, y, 14, banded ? 5 : 2, banded ? Rail : Detail);
            }
            if ((equipment & ExitSign) == 0) return;
            int left = (equipment & LeftExit) != 0 ? 12 : w - 44;
            Frame(left, 11, 32, 22, 2, Ink, new Color32(10, 120, 68, 255));
            // 도면에는 유도등의 위치만 표시해 사고 당시 바뀐 화살표와 구별한다.
            Fill(left + 6, 18, 20, 8, Paper);
            Fill(left + 10, 20, 12, 4, Glass);
        }

        /// <summary>선택한 방 selected의 출입문과 구역 plan의 회수기 진입점을 연결하고 출발 표식을 그린다.</summary>
        private void DispatchPath(IdentityCase plan, int selected)
        {
            _local = new PlanSpace(Sheet, DoorSide.North);
            PlanSpace room = plan.SpaceAt(selected);
            Vector2Int door = room.Point(room.Width / 2, -7);
            Vector2Int entry = plan.RecoveryEntry;
            for (int i = 0; i < plan.Halls.Count; i++)
            {
                if (!plan.Halls[i].Contains(entry)) continue;
                if (!Connect(plan.Halls, i, entry, door, 0)) continue;
                Frame(entry.x - 8, entry.y - 8, 17, 17, 4, Route, Paper);
                Frame(door.x - 6, door.y - 6, 13, 13, 3, Route, Yellow);
                return;
            }
        }

        /// <summary>복도 halls 중 index에서 교차점을 거쳐 door로 갈 수 있으면 start부터 경로를 그려 참을 반환한다. visited는 이미 지난 구간이다.</summary>
        private bool Connect(IReadOnlyList<RectInt> halls, int index, Vector2Int start, Vector2Int door, int visited)
        {
            RectInt hall = halls[index];
            visited |= 1 << index;
            if (hall.Contains(door))
            {
                RunAlong(hall, start, door);
                return true;
            }
            for (int i = 0; i < halls.Count; i++)
            {
                RectInt next = halls[i];
                if ((visited & (1 << i)) != 0 || !hall.Overlaps(next)) continue;
                Vector2Int junction = (Vector2Int.Max(hall.min, next.min) + Vector2Int.Min(hall.max, next.max)) / 2;
                if (!Connect(halls, i, junction, door, visited)) continue;
                RunAlong(hall, start, junction);
                return true;
            }
            return false;
        }

        /// <summary>복도 hall의 긴 축을 따라 두 점 a와 b 사이에 벽을 통과하지 않는 유도선을 그린다.</summary>
        private void RunAlong(RectInt hall, Vector2Int a, Vector2Int b)
        {
            bool horizontal = hall.width >= hall.height;
            Vector2Int center = Vector2Int.RoundToInt(hall.center);
            Vector2Int first = horizontal ? new Vector2Int(a.x, center.y) : new Vector2Int(center.x, a.y);
            Vector2Int last = horizontal ? new Vector2Int(b.x, center.y) : new Vector2Int(center.x, b.y);
            RouteLine(a, first);
            RouteLine(first, last);
            RouteLine(last, b);
        }

        /// <summary>같은 축에 놓인 a와 b를 모서리에서도 이어지는 녹색 선으로 표시한다.</summary>
        private void RouteLine(Vector2Int a, Vector2Int b)
        {
            Vector2Int min = Vector2Int.Min(a, b);
            Vector2Int span = Vector2Int.Max(a, b) - min;
            Fill(min.x - 3, min.y - 3, span.x + 7, span.y + 7, Route);
        }

        /// <summary>커서가 가리킨 방 room의 문 중앙에서 복도 halls의 맞은편 첫 벽까지 직선 시야를 표시한다.</summary>
        private void ShowSight(PlanSpace room, IReadOnlyList<RectInt> halls)
        {
            _local = room;
            int mid = room.Width / 2;
            int distance = 1;
            while (distance < WIDTH && InCorridor(room.Point(mid, -distance), halls)) distance++;
            for (int step = -8; step < distance - 9; step += 9)
                Fill(mid - 2, -step, 4, 6, Sight);
            for (int k = 0; k < 10; k++) Fill(mid - k, -distance + 1 + k, k * 2 + 1, 1, Sight);
        }

        /// <summary>점 point가 통로 halls의 어느 구간에 속하는지 확인해 복도 안이면 참을 반환한다.</summary>
        private static bool InCorridor(Vector2Int point, IReadOnlyList<RectInt> halls)
        {
            for (int i = 0; i < halls.Count; i++)
                if (halls[i].Contains(point)) return true;
            return false;
        }

        /// <summary>플레이어가 수색에서 제외한 현재 방 안에 대각선을 그린다.</summary>
        private void Strike()
        {
            int width = _local.Width - 30;
            int height = _local.Depth - 55;
            for (int x = 0; x < width; x++)
                Fill(15 + x, _local.Depth - 16 - x * height / width, 2, 5, Rail);
        }

        /// <summary>중심 x, y와 반지름 radius를 기준으로 원통 탱크와 점검구를 표시한다.</summary>
        private void Tank(int x, int y, int radius)
        {
            int inside = radius - 4;
            for (int dy = -radius; dy <= radius; dy++)
            {
                int r = Mathf.FloorToInt(Mathf.Sqrt(radius * radius - dy * dy));
                Fill(x - r, y + dy, 2 * r + 1, 1, Ink);
                if (Mathf.Abs(dy) > inside) continue;
                r = Mathf.FloorToInt(Mathf.Sqrt(inside * inside - dy * dy));
                Fill(x - r, y + dy, 2 * r + 1, 1, Metal);
            }
            Fill(x - 4, y - 4, 9, 9, Detail);
        }

        /// <summary>원점 x, y에서 너비 w, 높이 h의 사각형에 두께 stroke의 벽 edge와 바탕 fill을 그린다.</summary>
        private void Frame(int x, int y, int w, int h, int stroke, Color32 edge, Color32 fill)
        {
            Fill(x, y, w, h, edge);
            Fill(x + stroke, y + stroke, w - 2 * stroke, h - 2 * stroke, fill);
        }

        /// <summary>로컬 좌표 x, y와 크기 w, h를 방의 회전 방향에 맞춰 색 color로 채운다.</summary>
        private void Fill(int x, int y, int w, int h, Color32 color)
        {
            if (w <= 0 || h <= 0) return;
            RectInt area = _local.Area(x, y, w, h);
            area.ClampToBounds(Sheet);
            for (int row = area.y; row < area.yMax; row++)
                System.Array.Fill(_pixels, color, (HEIGHT - 1 - row) * WIDTH + area.x, area.width);
        }
    }
}

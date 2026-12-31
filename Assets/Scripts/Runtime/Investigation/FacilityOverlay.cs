using UnityEngine;

using static EyeMaze.FacilityEquipment;

namespace EyeMaze
{
    /// <summary>재단 평면도 좌표로 벽체, 복도와 방 안의 구조를 지도와 미리보기의 공용 원판에 그린다.</summary>
    internal sealed class FacilityOverlay
    {
        internal const int WIDTH = 720;
        internal const int HEIGHT = 276;
        private const int WALL = 4;
        private static readonly Color32 Ink = new Color32(45, 66, 78, 255);
        private static readonly Color32 Detail = new Color32(97, 123, 132, 255);
        private static readonly Color32 Paper = new Color32(253, 251, 239, 255);
        private static readonly Color32 Hall = new Color32(249, 226, 171, 255);
        private static readonly Color32 Glass = new Color32(74, 156, 179, 255);
        private static readonly Color32 Rail = new Color32(182, 55, 37, 255);
        private static readonly Color32 Yellow = new Color32(255, 191, 43, 255);

        private readonly Color32[] _pixels = new Color32[WIDTH * HEIGHT];
        private IdentityCase _plan;
        private int _selected;
        private int _hover;
        private int _found;

        /// <summary>화면에 적용할 원판 texture를 방 배치 plan과 선택 selected, 가리킨 방 hover, 발견 지점 found가 바뀔 때만 갱신한다.</summary>
        internal void Draw(Texture2D texture, IdentityCase plan, int selected, int hover, int found)
        {
            if (_plan == plan && _selected == selected && _hover == hover && _found == found) return;
            _plan = plan;
            _selected = selected;
            _hover = hover;
            _found = found;
            Fill(0, 0, WIDTH, HEIGHT, new Color32(231, 230, 213, 255));
            Color32 grid = new Color32(212, 215, 201, 255);
            for (int x = 0; x < WIDTH; x += 16) Fill(x, 0, 1, HEIGHT, grid);
            for (int y = 0; y < HEIGHT; y += 16) Fill(0, y, WIDTH, 1, grid);
            Frame(10, 108, WIDTH - 20, 56, WALL, Ink, Hall);
            for (int x = 21; x < WIDTH - 22; x += 18) Fill(x, 135, 10, 2, Detail);
            foreach (RectInt stair in plan.Stairs) Stairwell(stair);
            for (int i = 0; i < plan.CandidateCount; i++)
            {
                RectInt room = plan.RoomAt(i);
                Color32 floor = i == found ? new Color32(255, 194, 164, 255) :
                    i == selected ? new Color32(145, 204, 250, 255) :
                    i == hover ? new Color32(199, 228, 247, 255) : Paper;
                Frame(room.x, room.y, room.width, room.height, WALL, Ink, floor);
                Entrance(room);
                Fixtures(room, plan.EquipmentAt(i));
            }
            texture.SetPixels32(_pixels);
            texture.Apply(false);
        }

        /// <summary>계단실 room에 복도 쪽 입구, 디딤판과 양옆의 붉은 난간을 표시한다.</summary>
        private void Stairwell(RectInt room)
        {
            int x = room.x;
            int y = room.y;
            int w = room.width;
            int h = room.height;
            Frame(x, y, w, h, WALL, Ink, Hall);
            bool north = y < HEIGHT / 2;
            Fill(x + 5, north ? room.yMax - 5 : y, w - 10, 6, Hall);
            for (int k = 11; k < h - 6; k += 9) Fill(x + 10, y + k, w - 20, 2, Detail);
            Fill(x + 6, y + 7, 5, h - 14, Rail);
            Fill(room.xMax - 11, y + 7, 5, h - 14, Rail);
            int cx = (int)room.center.x;
            Fill(cx - 2, y + 21, 4, h - 40, Ink);
            for (int i = 0; i < 9; i++)
                Fill(cx - i, north ? y + 18 + i : room.yMax - 18 - i, 2 * i + 1, 1, Ink);
        }

        /// <summary>방 room의 복도 쪽 벽을 열고 안쪽으로 여는 출입문의 회전 반경을 그린다.</summary>
        private void Entrance(RectInt room)
        {
            const int RADIUS = 22;
            int x = (int)room.center.x - RADIUS / 2;
            bool north = room.y < HEIGHT / 2;
            int y = north ? room.yMax - WALL : room.y;
            int direction = north ? -1 : 1;
            Fill(x, y, RADIUS, WALL, Hall);
            Fill(x, north ? y - RADIUS : y, 3, RADIUS, Ink);
            for (int k = 0; k <= 32; k++)
            {
                float a = k * Mathf.PI / 64f;
                Fill(x + Mathf.RoundToInt(RADIUS * Mathf.Cos(a)), y + direction * Mathf.RoundToInt(RADIUS * Mathf.Sin(a)), 2, 2, Detail);
            }
        }

        /// <summary>방 room의 설비 equipment를 읽어 관찰창, 수조, 감시석 등 사진과 대조할 형상을 그린다.</summary>
        private void Fixtures(RectInt room, FacilityEquipment equipment)
        {
            int x = room.x + 10;
            int w = room.width - 20;
            int y = room.y < HEIGHT / 2 ? room.y + 9 : room.yMax - 36;
            int center = (int)room.center.x;
            if ((equipment & Archive) != 0)
            {
                Stacks(room, equipment);
                return;
            }
            if ((equipment & Pool) != 0)
            {
                Reservoir(room, equipment);
                return;
            }
            if ((equipment & (SingleScreen | MultipleScreens)) != 0)
            {
                Surveillance(room, equipment, y);
                return;
            }
            if ((equipment & Tanks) != 0)
            {
                for (int n = -1; n <= 1; n++) Tank(center + 40 * n, y + 12);
                Fill(x, y + 30, w, 3, Glass);
            }
            else if ((equipment & ThreeSeats) != 0)
            {
                for (int n = -1; n <= 1; n++)
                {
                    int seat = center + n * 24;
                    Frame(seat - 8, y, 16, 15, 2, Ink, new Color32(188, 207, 206, 255));
                    Fill(seat - 9, y + 13, 18, 4, Ink);
                }
                int glass = room.y < HEIGHT / 2 ? y + 23 : y - 7;
                Fill(x, glass, w, 4, Glass);
                Fill(x, glass + 6, w, 1, Detail);
            }
            else if ((equipment & ColdStorage) != 0)
            {
                for (int n = 0; n < 5; n++) Frame(x + n * 34, y, 31, 23, 2, Detail, Paper);
                Fill(x, y + 26, w, 4, Glass);
            }
            else if ((equipment & WaterSupply) != 0)
            {
                for (int n = 0; n < 3; n++) Frame(x + n * 39, y, 33, 20, 3, Detail, new Color32(159, 207, 218, 255));
                Frame(x + w - 25, y, 22, 42, 3, Detail, Paper);
            }
            else
            {
                Frame(x + 7, y, w - 14, 26, 3, Ink, Paper);
                for (int i = 0; i < 20; i++)
                {
                    Fill(x + 10 + i * (w - 20) / 20, y + 3 + i, 3, 2, Detail);
                    Fill(x + 10 + i * (w - 20) / 20, y + 22 - i, 3, 2, Detail);
                }
            }
        }

        /// <summary>서고 room의 서가 줄 수와 유도등, 맞은편 승강기를 equipment에 맞춰 표시한다.</summary>
        private void Stacks(RectInt room, FacilityEquipment equipment)
        {
            bool north = room.y < HEIGHT / 2;
            int count = (equipment & ThreeStacks) != 0 ? 3 : 2;
            int x = room.x + 11;
            int w = room.width - 22;
            for (int row = 0; row < count; row++)
            {
                int y = north ? room.y + 10 + 18 * row : room.yMax - 22 - 18 * row;
                Frame(x, y, w, 12, 2, Ink, new Color32(200, 184, 148, 255));
                for (int shelf = x + 16; shelf < x + w - 4; shelf += 16)
                    Fill(shelf, y + 2, 2, 8, Detail);
            }
            if ((equipment & ExitSign) != 0)
            {
                int y = north ? room.yMax - 22 : room.y + 22;
                Fill(x, y - 10, 30, 20, new Color32(8, 123, 72, 255));
                Fill(x + 5, y - 2, 13, 4, Paper);
                for (int i = 0; i < 8; i++) Fill(x + 16 + i, y - 7 + i, 2, 15 - 2 * i, Paper);
            }
            if ((equipment & FreightLift) != 0) LiftAcross(room);
        }

        /// <summary>서고 room의 문 맞은편 양옆 방 사이에 X자 승강기와 복도 쪽 이중문을 그린다.</summary>
        private void LiftAcross(RectInt room)
        {
            int center = (int)room.center.x;
            int left = 0;
            int right = WIDTH;
            RectInt opposite = default;
            for (int i = 0; i < _plan.CandidateCount; i++)
            {
                RectInt other = _plan.RoomAt(i);
                if ((other.y < HEIGHT / 2) == (room.y < HEIGHT / 2)) continue;
                if (other.xMax <= center) left = Mathf.Max(left, other.xMax);
                if (other.xMin > center && other.xMin < right)
                {
                    right = other.xMin;
                    opposite = other;
                }
            }
            if (left == 0 || right == WIDTH) return;
            Frame(left, opposite.y, right - left, opposite.height, WALL, Ink, new Color32(208, 218, 219, 255));
            int h = opposite.height - 24;
            for (int i = 0; i <= h; i++)
            {
                int dx = i * (right - left - 24) / h;
                Fill(left + 10 + dx, opposite.y + 10 + i, 4, 4, Ink);
                Fill(right - 14 - dx, opposite.y + 10 + i, 4, 4, Ink);
            }
            int door = opposite.y < HEIGHT / 2 ? opposite.yMax - 5 : opposite.y;
            Fill(center - 21, door, 42, 5, Hall);
            Fill(center - 1, door, 3, 5, Ink);
        }

        /// <summary>수조실 room의 통로와 계단을 equipment에 맞춰 서로 다른 위치에 놓는다.</summary>
        private void Reservoir(RectInt room, FacilityEquipment equipment)
        {
            int x = room.x + 12;
            int w = room.width - 24;
            int y = room.y < HEIGHT / 2 ? room.y + 9 : room.yMax - 64;
            Frame(x, y, w, 54, 3, Ink, new Color32(111, 183, 209, 255));
            for (int dx = 9; dx < w - 25; dx += 32)
            {
                Fill(x + dx, y + 13, 11, 2, Paper);
                Fill(x + dx + 8, y + 40, 11, 2, Paper);
            }
            int deck = (equipment & Bridge) != 0 ? y + 19 : y + 2;
            Fill(x, deck, w, 15, Ink);
            Fill(x, deck + 2, w, 11, Yellow);
            Fill(x, deck + 5, w, 5, Detail);
            if ((equipment & SubmergedSteps) != 0)
            {
                int steps = x + w - 52;
                Fill(steps, deck, 34, y + 51 - deck, Yellow);
                for (int sy = deck + 4; sy < y + 49; sy += 5) Fill(steps + 4, sy, 26, 3, Ink);
            }
            else
            {
                Fill(x + w - 18, deck, 3, 26, Ink);
                Fill(x + w - 10, deck, 3, 26, Ink);
                for (int k = 0; k < 4; k++) Fill(x + w - 18, deck + 5 * k, 10, 2, Ink);
            }
        }

        /// <summary>감시실 room의 화면 수, 차단문과 창밖 원통 탱크를 equipment와 기준선 y에 맞춰 그린다.</summary>
        private void Surveillance(RectInt room, FacilityEquipment equipment, int y)
        {
            int x = room.x + 9;
            if ((equipment & Tanks) != 0)
            {
                Frame(room.x - 68, room.y + 1, 68, room.height - 2, WALL, Ink, new Color32(207, 219, 212, 255));
                Tank(room.x - 34, room.y + 26);
                Tank(room.x - 34, room.yMax - 26);
                Fill(room.x, room.y + 14, 4, room.height - 28, Glass);
            }
            int count = (equipment & MultipleScreens) != 0 ? 5 : 1;
            for (int i = 0; i < count; i++)
                Frame((int)room.center.x - count * 10 + 20 * i, y, 17, 14, 3, Ink, Glass);
            Fill(x, y + 16, room.width - 18, 3, Detail);
            int gate = room.y < HEIGHT / 2 ? room.yMax - 36 : room.y + 11;
            if ((equipment & MeshDoor) != 0)
            {
                Fill(x, gate, 30, 22, Ink);
                for (int u = 0; u < 4; u++)
                    for (int v = 0; v < 3; v++) Fill(x + 2 + 7 * u, gate + 2 + 7 * v, 5, 5, Paper);
            }
            else if ((equipment & GlassDoor) != 0) Frame(x, gate, 30, 21, 3, Glass, Paper);
        }

        /// <summary>원통형 탱크의 중심 x, y에서 원형 벽과 중심축을 그린다.</summary>
        private void Tank(int x, int y)
        {
            for (int dy = -15; dy <= 15; dy++)
            {
                int r = Mathf.FloorToInt(Mathf.Sqrt(225 - dy * dy));
                Fill(x - r, y + dy, 2 * r + 1, 1, Ink);
                if (Mathf.Abs(dy) > 11) continue;
                r = Mathf.FloorToInt(Mathf.Sqrt(121 - dy * dy));
                Fill(x - r, y + dy, 2 * r + 1, 1, new Color32(184, 208, 208, 255));
            }
            Fill(x - 3, y - 3, 7, 7, Detail);
        }

        /// <summary>원점 x, y에서 너비 w, 높이 h의 사각형에 두께 stroke의 벽 edge와 바탕 fill을 그린다.</summary>
        private void Frame(int x, int y, int w, int h, int stroke, Color32 edge, Color32 fill)
        {
            Fill(x, y, w, h, edge);
            Fill(x + stroke, y + stroke, w - 2 * stroke, h - 2 * stroke, fill);
        }

        /// <summary>왼쪽 위 x, y부터 너비 w, 높이 h의 영역을 도면 범위 안에서 color로 채운다.</summary>
        private void Fill(int x, int y, int w, int h, Color32 color)
        {
            int left = Mathf.Clamp(x, 0, WIDTH);
            int right = Mathf.Min(x + w, WIDTH);
            if (left >= right) return;
            for (int row = Mathf.Max(0, y); row < Mathf.Min(y + h, HEIGHT); row++)
                System.Array.Fill(_pixels, color, (HEIGHT - 1 - row) * WIDTH + left, right - left);
        }
    }
}

using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>지하동 전체도의 연결 회랑과 판독실, 수색 대상 바깥의 부속 시설을 그린다.</summary>
    internal sealed class FacilityCampusPlan
    {
        internal const int WIDTH = 2400;
        internal const int HEIGHT = 1440;
        private static readonly Color32 Ink = new Color32(68, 87, 92, 255);
        private static readonly Color32 Wall = new Color32(121, 137, 137, 255);
        private static readonly Color32 Detail = new Color32(151, 164, 160, 255);
        private static readonly Color32 Metal = new Color32(196, 207, 201, 255);
        private static readonly Color32 Floor = new Color32(236, 236, 221, 255);
        private static readonly Color32 Hall = new Color32(246, 224, 178, 255);
        private readonly Color32[] _pixels = new Color32[WIDTH * HEIGHT];

        /// <summary>서쪽, 동쪽, 중앙, 남쪽 순의 구역 경계 wings에 회랑을 연결하고 아래 줄부터 저장한 전체도 원판을 반환한다.</summary>
        internal Color32[] Draw(RectInt[] wings)
        {
            Array.Fill(_pixels, new Color32(231, 230, 213, 255));
            Color32 grid = new Color32(211, 214, 199, 255);
            for (int x = 0; x < WIDTH; x += 16) Fill(x, 0, 1, HEIGHT, grid);
            for (int y = 0; y < HEIGHT; y += 16) Fill(0, y, WIDTH, 1, grid);

            Passageways(wings[0], wings[1], wings[2], wings[3]);
            ReadingRoom();
            Isolation();
            Cooling();
            Loading();
            Generators();

            // 중앙 회랑 남북의 부속실은 세로 통로를 비워 두고 배치한다.
            Offices(826, 800, 223, 91, 3, false);
            Offices(1112, 800, 180, 113, 2, false);
            Offices(1358, 800, 197, 90, 3, false);
            Offices(945, 595, 141, 143, 2, true);
            Offices(1085, 595, 190, 143, 2, true);
            Offices(1334, 595, 220, 143, 3, true);
            return _pixels;
        }

        /// <summary>네 구역 west, east, central, south의 통로 끝에서 주회랑과 외곽 연결부를 이어 교차로를 연다.</summary>
        private void Passageways(RectInt west, RectInt east, RectInt central, RectInt south)
        {
            int top = central.y + 203;
            int bottom = south.y + 212;
            int middle = west.y + 294;
            RectInt[] halls =
            {
                new RectInt(west.xMax, middle - 30, east.x - west.xMax, 62),
                new RectInt(central.x + 455, central.yMax, 58, middle - central.yMax),
                new RectInt(882, 535, 672, 60),
                new RectInt(882, 535, 62, middle - 535),
                new RectInt(south.x + 208, middle, 58, south.y - middle),
                new RectInt(south.x + 452, middle, 58, south.y - middle),
                new RectInt(24, top - 33, central.x - 24, 66),
                new RectInt(central.xMax, top - 33, WIDTH - central.xMax, 66),
                new RectInt(0, bottom - 33, south.x, 66),
                new RectInt(south.xMax, bottom - 33, 770, 66),
                new RectInt(west.x + 440, top, 56, west.y - top),
                new RectInt(west.x + 440, west.yMax, 56, bottom - west.yMax),
                new RectInt(east.x + 430, top, 66, east.y - top),
                new RectInt(east.x + 430, east.yMax, 66, bottom - east.yMax),
                new RectInt(0, west.y + 166, west.x, 56),
                new RectInt(east.xMax, east.y + 174, WIDTH - east.xMax, 52),
                new RectInt(central.x + 404, 0, 50, central.y),
                new RectInt(south.x + 208, south.yMax, 58, HEIGHT - south.yMax),
                new RectInt(south.x + 452, south.yMax, 58, HEIGHT - south.yMax)
            };
            foreach (RectInt r in halls) Fill(r.x - 2, r.y - 2, r.width + 4, r.height + 4, Ink);
            // 복도의 양 끝은 구역 경계까지 열어 상세 도면을 덮은 뒤 벽이 남지 않게 한다.
            foreach (RectInt r in halls)
            {
                int dx = r.width < r.height && r.x > 0 && r.xMax < WIDTH ? 3 : 0;
                int dy = 3 - dx;
                Fill(r.x + dx, r.y + dy, r.width - 2 * dx, r.height - 2 * dy, Hall);
            }
            foreach (RectInt r in halls)
            {
                Color32 seam = new Color32(211, 189, 148, 255);
                if (r.width > r.height)
                    for (int x = r.x + 24; x < r.xMax - 6; x += 32) Fill(x, r.y + 5, 2, r.height - 10, seam);
                else
                    for (int y = r.y + 24; y < r.yMax - 6; y += 32) Fill(r.x + 5, y, r.width - 10, 2, seam);
            }
        }

        /// <summary>북서쪽 외벽에 제2판독실과 북향 유리창을 그리고 남쪽 문을 격리 회랑에 연결한다.</summary>
        private void ReadingRoom()
        {
            Frame(24, 16, 432, 222, 8, Ink, new Color32(249, 246, 224, 255));
            Fill(72, 10, 336, 20, Ink);
            Fill(78, 13, 324, 14, new Color32(53, 145, 158, 255));
            Fill(78, 18, 324, 4, Floor);
            for (int x = 128; x < 408; x += 56) Fill(x - 3, 10, 6, 20, Ink);

            // 회랑 이름표의 왼쪽에 출입구가 보이도록 한다.
            Fill(38, 230, 40, 17, Hall);
            Fill(38, 208, 5, 22, Ink);
        }

        /// <summary>북서쪽 격리 승강장의 분리된 승강로와 양쪽 계단, 대기실을 그린다.</summary>
        private void Isolation()
        {
            Offices(75, 304, 314, 123, 4, false);
            Offices(583, 304, 209, 90, 3, false);
            Frame(456, 34, 258, 204, 6, Wall, Metal);
            for (int i = 0; i < 3; i++)
            {
                int x = 468 + 82 * i;
                Frame(x, 54, 70, 126, 6, Wall, Floor);
                for (int j = 0; j < 100; j++)
                {
                    Fill(x + 10 + j * 46 / 100, 65 + j, 4, 4, Detail);
                    Fill(x + 56 - j * 46 / 100, 65 + j, 4, 4, Detail);
                }
                Fill(x + 14, 173, 42, 10, Metal);
                Fill(x + 18, 229, 34, 14, Hall);
            }
            Stairwell(714, 57, 181);
            Stairwell(389, 304, 153);
        }

        /// <summary>북동쪽 냉각 설비의 원통 탱크와 이들을 묶는 순환 배관을 표시한다.</summary>
        private void Cooling()
        {
            Frame(1628, 25, 682, 213, 6, Wall, Metal);
            Fill(1720, 55, WIDTH - 1720, 12, Wall);
            Fill(1720, 81, WIDTH - 1720, 7, Detail);
            for (int i = 0; i < 4; i++)
            {
                int x = 1720 + 164 * i;
                Fill(x - 6, 55, 12, 100, Wall);
                for (int y = -59; y <= 59; y++)
                {
                    int radius = (int)Mathf.Sqrt(59 * 59 - y * y);
                    Fill(x - radius, 151 + y, 2 * radius + 1, 1, Wall);
                    if (Mathf.Abs(y) > 52) continue;
                    radius = (int)Mathf.Sqrt(52 * 52 - y * y);
                    Fill(x - radius, 151 + y, 2 * radius + 1, 1, new Color32(178, 201, 204, 255));
                }
                Frame(x - 14, 137, 28, 28, 5, Wall, Metal);
                Fill(x - 12, 230, 24, 12, Hall);
            }
            Offices(1615, 304, 436, 122, 4, false);
            Stairwell(2132, 304, 158);
            Offices(2226, 304, 192, 101, 2, false);
        }

        /// <summary>남서쪽 하역장에 화물 적치대와 셔터, 외부로 이어지는 접안로를 맞춰 그린다.</summary>
        private void Loading()
        {
            Offices(132, 946, 351, 159, 3, true);
            Offices(540, 989, 263, 116, 3, true);
            Frame(45, 1171, 661, 152, 6, Wall, Floor);
            for (int i = 0; i < 4; i++)
            {
                int x = 74 + i * 159;
                Fill(x + 56, 1164, 29, 14, Hall);
                for (int k = 0; k < 6; k++)
                    Frame(x + k % 3 * 39, 1195 + k / 3 * 37, 34, 32, 4, Detail, Metal);
                Frame(x + 8, 1304, 100, 29, 4, Wall, Metal);
                for (int k = 0; k < 5; k++) Fill(x + 14 + k * 19, 1306, 4, 25, Detail);
                Fill(x + 11, 1333, 5, 107, Detail);
                Fill(x + 101, 1333, 5, 107, Detail);
            }
            Stairwell(706, 1171, 199);
        }

        /// <summary>남동쪽 예비 발전실에 병렬 발전기, 배기 덕트와 독립 운전실을 배치한다.</summary>
        private void Generators()
        {
            Offices(1657, 962, 406, 143, 4, true);
            Offices(2132, 976, 199, 129, 2, true);
            Frame(1589, 1171, 505, 228, 6, Wall, Floor);
            for (int i = 0; i < 3; i++)
            {
                int x = 1617 + i * 159;
                Fill(x + 48, 1164, 30, 14, Hall);
                Fill(x + 47, 1338, 26, 102, Wall);
                Frame(x, 1210, 120, 149, 6, Wall, Metal);
                Frame(x + 13, 1223, 94, 29, 4, Detail, Floor);
                for (int k = 0; k < 6; k++) Fill(x + 18, 1264 + k * 14, 84, 7, Wall);
            }
            Offices(2094, 1171, 238, 151, 2, false);
        }

        /// <summary>좌측 상단 x, y와 깊이 h로 두 계단참과 가운데 벽을 그린다.</summary>
        private void Stairwell(int x, int y, int h)
        {
            Frame(x, y, 94, h, 5, Wall, Floor);
            for (int offset = 22; offset < h - 17; offset += 10) Fill(x + 9, y + offset, 76, 4, Detail);
            Fill(x + 44, y + 13, 6, h - 26, Wall);
            Fill(x + 9, y < 238 ? y + h - 6 : y, 31, 6, Floor);
        }

        /// <summary>범위 x, y, w, h에 부속실 count개를 나누고 north에 따라 복도 쪽 출입구와 작업대를 표시한다.</summary>
        private void Offices(int x, int y, int w, int h, int count, bool north)
        {
            int span = w / count;
            for (int i = 0; i < count; i++)
            {
                int left = x + span * i;
                int desk = north ? y + 17 : y + h - 42;
                Frame(left, y, span, h, 5, Wall, Floor);
                Fill(left + 12, north ? y + h - 7 : y - 5, 25, 12, Hall);
                Fill(left + 12, north ? y + h - 30 : y + 5, 4, 25, Wall);
                Frame(left + 12, desk, span - 24, 25, 4, Detail, Metal);
                Fill(left + 18, north ? desk + 31 : desk - 17, 15, 12, Detail);
            }
        }

        /// <summary>영역 x, y, w, h를 두께 border의 외벽 wall과 내부 바탕 floor로 구분한다.</summary>
        private void Frame(int x, int y, int w, int h, int border, Color32 wall, Color32 floor)
        {
            Fill(x + 6, y + 6, w, h, new Color32(200, 202, 187, 255));
            Fill(x, y, w, h, wall);
            Fill(x + border, y + border, w - border * 2, h - border * 2, floor);
        }

        /// <summary>좌상단 기준 사각형 x, y, w, h를 도면에 맞춰 자르고 원판에 아래 행부터 color를 채운다.</summary>
        private void Fill(int x, int y, int w, int h, Color32 color)
        {
            int left = Mathf.Max(0, x);
            int count = Mathf.Min(WIDTH, x + w) - left;
            if (count <= 0) return;
            for (int row = Mathf.Max(0, y); row < Mathf.Min(HEIGHT, y + h); row++)
                Array.Fill(_pixels, color, (HEIGHT - 1 - row) * WIDTH + left, count);
        }
    }
}

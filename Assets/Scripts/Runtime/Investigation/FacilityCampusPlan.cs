using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>재단의 층별 안내도에 판독실과 하행 계단, 1층 출구를 그린다.</summary>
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
        private static readonly Color32 Route = new Color32(18, 97, 101, 255);
        private static readonly Color32 Exit = new Color32(13, 103, 71, 255);
        private static readonly string[] FloorNumbers =
        {
            "010110010010111",
            "111001111100111",
            "111001111001111",
            "101101111001001"
        };
        private readonly Color32[] _pixels = new Color32[WIDTH * HEIGHT];

        /// <summary>감지 중인 activeFloor를 강조하고 구역 경계 wings에 맞춰 위층부터 판독실과 대피 경로를 배치하고 아래 행부터 저장한 도면 픽셀을 반환한다.</summary>
        internal Color32[] Draw(RectInt[] wings, int activeFloor = 0)
        {
            Array.Fill(_pixels, new Color32(231, 230, 213, 255));
            for (int i = 0; i < 3; i++)
            {
                int top = i * 448;
                FloorShell(top);
                Fill(0, top + 8, 260, 440, activeFloor == 4 - i ? Route : Ink);
                FloorLabel(4 - i, top + 224, 28);
            }

            RectInt transfer = wings[0];
            RectInt water = wings[1];
            RectInt control = wings[2];
            RectInt archive = wings[3];

            // 구역 내부는 상세 평면도로 교체되므로 외벽과 설비는 경계 바깥에 둔다.
            foreach (RectInt wing in wings)
                Frame(wing.x - 10, wing.y - 8, wing.width + 20, wing.height + 16, 8, Ink, Wall);
            ServiceSpaces(water, archive, transfer, control);
            ReadingRoom(340, 640);
            Corridor(660, water.y + 284, water.x);
            DownSteps(water.xMax, water.y + 200, 2190, transfer.y + 294, transfer.xMax);
            int junction = (archive.xMax + transfer.x) / 2;
            int archiveHall = archive.y + 212;
            int transferHall = transfer.y + 194;
            Fill(junction - 40, transferHall - 34, 80, archiveHall - transferHall + 68, Ink);
            Corridor(archive.xMax, archiveHall, junction - 32);
            Corridor(junction + 32, transferHall, transfer.x);
            Fill(junction - 32, transferHall - 26, 64, archiveHall - transferHall + 52, Hall);

            // 양쪽을 같은 기호로 표시해 창가 사진과 대조할 여지를 남긴다.
            int arrival = control.y + 203;
            DownSteps(archive.x + 237, archive.yMax + 32, archive.x + 237, arrival, control.x);
            DownSteps(transfer.x + 468, transfer.yMax + 32, transfer.x + 468, arrival, control.xMax);
            ExitHall(control.x + 483, activeFloor == 1);
            return _pixels;
        }

        /// <summary>층 시작점 top을 기준으로 양쪽 내력벽과 층간 슬래브, 수직 배관을 그린다.</summary>
        private void FloorShell(int top)
        {
            for (int x = 284; x < WIDTH - 32; x += 48)
                Fill(x, top + 12, 2, 424, Metal);
            for (int y = top + 32; y < top + 436; y += 48)
                Fill(294, y, 1986, 2, Metal);
            Fill(0, top, WIDTH, 8, Ink);
            Fill(260, top + 436, WIDTH - 260, 12, Wall);
            Fill(260, top, 34, 448, Ink);
            Fill(WIDTH - 34, top, 34, 448, Ink);
            for (int y = top + 16; y < top + 448; y += 112)
            {
                Fill(266, y, 48, 30, Wall);
                Fill(WIDTH - 54, y, 48, 30, Wall);
            }
            Fill(2280, top, 78, 448, Wall);
            for (int x = 2290; x < 2350; x += 22)
            {
                Fill(x, top, 14, 448, Detail);
                Fill(x, top, 5, 448, Metal);
            }
            for (int y = top + 44; y < top + 448; y += 112)
                Fill(2280, y, 78, 10, Ink);
        }

        /// <summary>저수동 water, 기록동 archive, 이송동 transfer, 관제동 control 옆에 공조기와 배관을 배치한다.</summary>
        private void ServiceSpaces(RectInt water, RectInt archive, RectInt transfer, RectInt control)
        {
            VentBank(980, 30, water.x - 990, 218);
            PipeRun(340, 404, water.x);
            PipeRun(910, 350, water.x);
            VentBank(water.xMax + 10, 24, 230, 140);
            PipeRun(water.xMax + 10, 788, 2280);
            PipeRun(water.xMax + 10, 820, 2280);

            int bridge = archive.xMax + 10;
            int span = transfer.x - 10 - bridge;
            VentBank(bridge, archive.y + 12, span, 140);
            VentBank(bridge, archive.y + 260, span, 160);

            int landing = control.y + 203;
            int leftStair = archive.x + 237;
            int rightStair = transfer.x + 468;
            VentBank(330, control.y + 14, leftStair - 90 - 330, 142);
            VentBank(leftStair + 90, control.y + 14, control.x - leftStair - 100, 142);
            VentBank(control.xMax + 10, control.y + 14, rightStair - control.xMax - 100, 142);
            VentBank(rightStair + 90, control.y + 14, 2280 - rightStair - 90, 142);
            Frame(330, landing + 42, control.x - 340, 170, 8, Wall, Floor);
            Frame(control.xMax + 10, landing + 42, 2280 - control.xMax - 10, 170, 8, Wall, Floor);
            PipeRun(340, landing + 159, control.x - 20);
            PipeRun(control.xMax + 20, landing + 159, 2270);
            VentBank(2036, landing + 50, 230, 100);
        }

        /// <summary>가로 구간 left부터 right까지 높이 y에 평행 관로와 고정대를 그린다.</summary>
        private void PipeRun(int left, int y, int right)
        {
            Fill(left, y, right - left, 32, Wall);
            Fill(left, y + 4, right - left, 8, Metal);
            Fill(left, y + 18, right - left, 8, Metal);
            for (int x = left + 20; x < right - 12; x += 80)
                Fill(x, y - 4, 10, 40, Detail);
        }

        /// <summary>좌상단 x, y와 폭 width, 높이 height 안에 흡기 그릴과 송풍기 축을 반복 배치한다.</summary>
        private void VentBank(int x, int y, int width, int height)
        {
            Frame(x, y, width, height, 8, Wall, Detail);
            int count = Mathf.Max(1, width / 112);
            int pitch = (width - 16) / count;
            int centerY = y + height / 2;
            for (int i = 0; i < count; i++)
            {
                int left = x + 8 + pitch * i;
                int centerX = left + pitch / 2;
                Fill(left + 4, y + 12, pitch - 8, height - 24, Metal);
                for (int row = y + 20; row < y + height - 16; row += 12)
                    Fill(left + 10, row, pitch - 20, 5, Detail);
                for (int row = -30; row <= 30; row++)
                {
                    int half = (int)Mathf.Sqrt(900 - row * row);
                    Fill(centerX - half, centerY + row, half * 2 + 1, 1, Wall);
                }
                for (int blade = 0; blade < 4; blade++)
                {
                    int dx = blade == 0 ? 14 : blade == 2 ? -14 : 0;
                    int dy = blade == 1 ? 14 : blade == 3 ? -14 : 0;
                    Fill(centerX + dx - dy / 2 - 7, centerY + dy + dx / 2 - 7, 14, 14, Metal);
                }
                Fill(centerX - 5, centerY - 5, 10, 10, Detail);
            }
        }

        /// <summary>층 번호 floor와 F를 중심 높이 centerY에 한 칸 unit 크기로 그린다.</summary>
        private void FloorLabel(int floor, int centerY, int unit)
        {
            int x = 130 - unit * 7 / 2;
            int y = centerY - unit * 5 / 2;
            string number = FloorNumbers[floor - 1];
            for (int i = 0; i < number.Length; i++)
                if (number[i] == '1') Fill(x + i % 3 * unit, y + i / 3 * unit, unit, unit, Floor);
            x += unit * 4;
            Fill(x, y, unit, unit * 5, Floor);
            Fill(x, y, unit * 3, unit, Floor);
            Fill(x, y + unit * 2, unit * 2, unit, Floor);
        }

        /// <summary>높이 y의 두 지점 a와 b를 복도색 띠와 외벽으로 연결한다.</summary>
        private void Corridor(int a, int y, int b)
        {
            int left = Mathf.Min(a, b);
            int width = Mathf.Abs(a - b);
            Fill(left, y - 34, width, 68, Ink);
            Fill(left, y - 26, width, 52, Hall);
            for (int x = left + 36; x < left + width - 8; x += 48)
            {
                Fill(x, y - 26, 4, 8, Detail);
                Fill(x, y + 18, 4, 8, Detail);
            }
        }

        /// <summary>위층의 출발점 from과 아래층의 도착점 to를 중심선 x의 계단으로 연결해 top에서 bottom까지 하행 방향을 표시한다.</summary>
        private void DownSteps(int from, int top, int x, int bottom, int to)
        {
            Corridor(from, top, x);
            Corridor(x, bottom, to);
            StairFlight(x, top - 32, bottom + 32);
            if (from == x) Fill(x - 26, top - 32, 52, 20, Hall);
            else Fill(x - 80, top - 26, 16, 52, Hall);
            Fill(to < x ? x - 80 : x + 64, bottom - 26, 16, 52, Hall);
        }

        /// <summary>중심선 x와 상하단 top, bottom에 맞춰 계단 난간과 디딤판, 하행 화살표를 그린다.</summary>
        private void StairFlight(int x, int top, int bottom)
        {
            int height = bottom - top;
            int mid = top + height / 2;
            int size = Mathf.Min(48, (height - 20) / 3);
            Fill(x - 80, top, 160, height, Ink);
            Fill(x - 70, top + 8, 140, height - 16, Hall);
            int inset = height > 160 ? 62 : 14;
            for (int y = top + inset; y < bottom - inset; y += 16)
                Fill(x - 56, y, 112, 5, Wall);
            Fill(x - 62, top + inset, 6, height - inset * 2, Route);
            Fill(x + 56, top + inset, 6, height - inset * 2, Route);
            Fill(x - size / 4, mid - size, size / 2, size, Route);
            for (int row = 0; row < size; row++)
                Fill(x - size + row, mid + row, (size - row) * 2, 1, Route);
        }

        /// <summary>왼쪽 left부터 너비 width만큼 판독실과 외벽 유리창을 그리고 아래쪽 출입구를 연다.</summary>
        private void ReadingRoom(int left, int width)
        {
            Frame(left, 30, width, 236, 10, Ink, new Color32(249, 246, 224, 255));
            Fill(left + 40, 22, width - 80, 26, Ink);
            Fill(left + 47, 27, width - 94, 15, new Color32(53, 145, 158, 255));
            for (int x = left + 110; x < left + width - 40; x += 70) Fill(x, 22, 7, 26, Ink);
            for (int x = left + 22; x < left + width - 40; x += width - 84)
            {
                Fill(x, 68, 40, 164, Wall);
                for (int y = 74; y < 224; y += 32)
                    Fill(x + 5, y, 30, 25, Metal);
            }
            Fill(left + width / 2 - 34, 256, 68, 70, Ink);
            Fill(left + width / 2 - 26, 248, 52, 70, Hall);
            Fill(left + width / 2 - 33, 213, 7, 43, Ink);
        }

        /// <summary>active이면 층 번호를 강조하고 1층 도착 지점 x와 외부를 잇는 퇴실 통로를 초록색 띠와 출구 화살표로 표시한다.</summary>
        private void ExitHall(int x, bool active)
        {
            Fill(0, 1344, WIDTH, 96, Ink);
            Fill(260, 1352, WIDTH - 260, 88, Exit);
            if (active) Fill(0, 1352, 260, 88, Route);
            FloorLabel(1, 1392, 15);
            StairFlight(x, 1336, HEIGHT);
            Fill(x - 26, 1336, 52, 10, Hall);
            Fill(x + 64, 1368, 16, 48, Hall);
            Fill(2028, 1387, 128, 18, Floor);
            for (int i = 0; i < 33; i++) Fill(2156 + i, 1363 + i, 1, 66 - i * 2, Floor);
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

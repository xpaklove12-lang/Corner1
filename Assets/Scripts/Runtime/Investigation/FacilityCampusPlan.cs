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
            Color32 grid = new Color32(211, 214, 199, 255);
            for (int x = 0; x < WIDTH; x += 24) Fill(x, 0, 1, HEIGHT, grid);
            for (int y = 0; y < HEIGHT; y += 24) Fill(0, y, WIDTH, 1, grid);

            for (int i = 0; i < 3; i++)
            {
                int top = i * 448;
                Fill(0, top, WIDTH, 8, Ink);
                Fill(0, top + 8, 260, 440, activeFloor == 4 - i ? Route : Ink);
                FloorLabel(4 - i, top + 224, 28);
            }

            RectInt transfer = wings[0];
            RectInt water = wings[1];
            RectInt control = wings[2];
            RectInt archive = wings[3];

            ReadingRoom(340, 640);
            Corridor(660, water.y + 284, water.x);
            DownSteps(water.xMax, water.y + 200, 2190, transfer.y + 294, transfer.xMax);
            int junction = (archive.xMax + transfer.x) / 2;
            int archiveHall = archive.y + 212;
            int transferHall = transfer.y + 194;
            Corridor(archive.xMax, archiveHall, junction);
            Corridor(junction, transferHall, transfer.x);
            int upper = Mathf.Min(archiveHall, transferHall);
            int offset = Mathf.Abs(archiveHall - transferHall);
            Fill(junction - 6, upper - 32, 12, offset + 64, Ink);
            Fill(junction - 6, upper - 26, 12, offset + 52, Hall);

            // 양쪽을 같은 기호로 표시해 창가 사진과 대조할 여지를 남긴다.
            int arrival = control.y + 203;
            DownSteps(archive.x + 237, archive.yMax - 30, archive.x + 237, arrival, control.x);
            DownSteps(transfer.x + 468, transfer.yMax - 30, transfer.x + 468, arrival, control.xMax);
            ExitHall(control.x + 483, activeFloor == 1);
            return _pixels;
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
            Fill(left, y - 32, width, 64, Ink);
            Fill(left, y - 26, width, 52, Hall);
        }

        /// <summary>위층의 출발점 from과 아래층의 도착점 to를 중심선 x의 계단으로 연결해 top에서 bottom까지 하행 방향을 표시한다.</summary>
        private void DownSteps(int from, int top, int x, int bottom, int to)
        {
            Corridor(from, top, x);
            Corridor(x, bottom, to);
            int mid = (top + bottom) / 2;
            Fill(x - 63, top - 32, 126, bottom - top + 64, Ink);
            Fill(x - 56, top - 26, 112, bottom - top + 52, Hall);
            if (from != x) Fill(x - 64, top - 26, 64, 52, Hall);
            Fill(to < x ? x - 64 : x, bottom - 26, 64, 52, Hall);
            for (int y = top + 36; y < bottom - 28; y += 16)
                Fill(x - 54, y, 108, 5, Wall);
            Fill(x - 10, mid - 60, 20, 81, Route);
            for (int row = 0; row < 46; row++)
                Fill(x - 46 + row, mid + 18 + row, 92 - row * 2, 1, Route);
        }

        /// <summary>왼쪽 left부터 너비 width만큼 판독실과 외벽 유리창을 그리고 아래쪽 출입구를 연다.</summary>
        private void ReadingRoom(int left, int width)
        {
            Frame(left, 30, width, 236, 10, Ink, new Color32(249, 246, 224, 255));
            Fill(left + 40, 22, width - 80, 26, Ink);
            Fill(left + 47, 27, width - 94, 15, new Color32(53, 145, 158, 255));
            for (int x = left + 110; x < left + width - 40; x += 70) Fill(x, 22, 7, 26, Ink);
            Fill(left + width / 2 - 28, 252, 56, 42, Hall);
            Fill(left + width / 2 - 28, 213, 7, 43, Ink);
        }

        /// <summary>active이면 층 번호를 강조하고 1층 도착 지점 x와 외부를 잇는 퇴실 통로를 초록색 띠와 출구 화살표로 표시한다.</summary>
        private void ExitHall(int x, bool active)
        {
            Fill(0, 1344, WIDTH, 96, Ink);
            Fill(260, 1352, WIDTH - 260, 88, Exit);
            if (active) Fill(0, 1352, 260, 88, Route);
            FloorLabel(1, 1392, 15);
            Fill(x - 29, 1328, 58, 27, Exit);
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

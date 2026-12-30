using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>시설 도면의 방과 복도에 현재 사진과 고정한 사진의 설비를 그린다.</summary>
    internal sealed class FacilityOverlay
    {
        private readonly Color32[] _pixels;
        private readonly int _width;
        private readonly int _height;
        private readonly int _scale;
        private readonly Color32[] _colors;
        private readonly Color32 _match;
        private readonly Color32 _edge;

        /// <summary>도면의 pixels와 한 줄의 폭 width, 방 한 칸의 점 수 scale 및 설비별 색을 저장한다.</summary>
        internal FacilityOverlay(Color32[] pixels, int width, int scale, Color32[] colors, Color32 match, Color32 edge)
        {
            _pixels = pixels;
            _width = width;
            _height = pixels.Length / width;
            _scale = scale;
            _colors = colors;
            _match = match;
            _edge = edge;
        }

        /// <summary>사건 plan의 받은 사진 photos 중 선택한 설비 active를 방 단위로 겹치고, 모든 조건을 갖춘 방 수를 반환한다.</summary>
        internal int Draw(IdentityCase plan, IReadOnlyList<int> photos, FacilityEquipment active)
        {
            Array.Clear(_pixels, 0, _pixels.Length);
            if (active == FacilityEquipment.None) return 0;

            int matches = 0;
            for (int i = 0; i < plan.CandidateCount; i++)
            {
                FacilityEquipment present = plan.EquipmentAt(i) & active;
                if (present == FacilityEquipment.None) continue;
                string room = plan.BlockOf(i);
                int x = (room[0] - 'A') * _scale;
                int y = (room[1] - '1') * _scale;
                bool complete = present == active;
                if (complete) matches++;
                Color32 color = _edge;
                foreach (int photo in photos)
                    if ((plan.LayerAt(photo) & present) != 0) color = _colors[photo % _colors.Length];

                bool overlap = complete && (((int)active & ((int)active - 1)) != 0);
                Color32 fill = overlap ? _match : color;
                if (!overlap) fill.a = complete ? (byte)106 : (byte)42;
                Color32 border = overlap ? _edge : color;
                if (!complete) border.a = 140;
                Box(x + 2, y + 2, x + _scale - 3, y + _scale - 3, border);
                Box(x + 3, y + 3, x + _scale - 4, y + _scale - 4, fill);
            }

            foreach (int photo in photos)
            {
                FacilityEquipment layer = plan.LayerAt(photo);
                if ((active & layer) == 0) continue;
                DrawNetwork(plan, photo, layer, _colors[photo % _colors.Length]);
            }
            return matches;
        }

        /// <summary>사건 plan에서 사진 photo와 일치하는 방만 모아 layer에 맞는 복도 분기와 기호를 color로 표시한다.</summary>
        private void DrawNetwork(IdentityCase plan, int photo, FacilityEquipment layer, Color32 color)
        {
            // 관찰창과 철망은 방 안의 구조다. 레일과 배선만 복도를 따라 연결한다.
            bool connected = layer != FacilityEquipment.Window && layer != FacilityEquipment.MeshDoor;
            bool track = layer == FacilityEquipment.Rails;
            int bus = (layer == FacilityEquipment.Lever || layer == FacilityEquipment.ReadingFeed || track ? 6 : 3) * _scale;
            int left = _width;
            int right = 0;
            for (int i = 0; i < plan.CandidateCount; i++)
            {
                if (!plan.InRange(photo, i)) continue;
                string block = plan.BlockOf(i);
                int column = block[0] - 'A';
                int direction = column % 2 == 0 ? 1 : -1;
                int x = column * _scale + _scale / 2;
                int y = (block[1] - '1') * _scale + _scale / 2;
                int lane = x + direction * (_scale / 2);
                int terminal = x + direction * (_scale / 4);
                if (connected)
                {
                    left = Mathf.Min(left, lane);
                    right = Mathf.Max(right, lane);
                    Line(lane, bus, lane, y, track, color);
                    Line(lane, y, terminal, y, track, color);
                }
                if (layer == FacilityEquipment.Window)
                {
                    Box(x - 5, y - 5, x + 5, y - 4, color);
                    Box(x - 5, y - 2, x + 5, y - 2, color);
                }
                else if (layer == FacilityEquipment.MeshDoor)
                {
                    for (int dy = -6; dy <= 6; dy += 3) Box(terminal - 2, y + dy, terminal + 2, y + dy, color);
                    for (int dx = -2; dx <= 2; dx += 2) Box(terminal + dx, y - 6, terminal + dx, y + 6, color);
                }
                else if (layer == FacilityEquipment.Battery || layer == FacilityEquipment.MultipleScreens)
                {
                    for (int k = -1; k <= 1; k++) Box(x + k * 4 - 1, y - 6, x + k * 4 + 1, y - 3, color);
                }
                else if (!track)
                {
                    Box(terminal - 2, y - 2, terminal + 2, y + 2, color);
                    Box(terminal - 1, y - 1, terminal + 1, y + 1, Color.white);
                }
            }
            if (right > left) Line(left, bus, right, bus, track, color);
        }

        /// <summary>두 점 사이의 수평·수직 경로를 color로 긋고 track이면 두 줄의 이송 레일로 나눈다.</summary>
        private void Line(int x, int y, int endX, int endY, bool track, Color32 color)
        {
            int dx = y == endY ? 0 : 1;
            int dy = 1 - dx;
            if (track)
            {
                Box(x - dx, y - dy, endX - dx, endY - dy, color);
                Box(x + dx, y + dy, endX + dx, endY + dy, color);
            }
            else Box(x, y, endX + dx, endY + dy, color);
        }

        /// <summary>왼쪽 위 원점의 두 모서리를 도면 안으로 잘라 해당 사각형의 점을 color로 바꾼다.</summary>
        private void Box(int x, int y, int endX, int endY, Color32 color)
        {
            int left = Mathf.Max(0, Mathf.Min(x, endX));
            int right = Mathf.Min(_width - 1, Mathf.Max(x, endX));
            int top = Mathf.Max(0, Mathf.Min(y, endY));
            int bottom = Mathf.Min(_height - 1, Mathf.Max(y, endY));
            for (int row = top; row <= bottom; row++)
            {
                int start = (_height - 1 - row) * _width;
                for (int col = left; col <= right; col++) _pixels[start + col] = color;
            }
        }
    }
}

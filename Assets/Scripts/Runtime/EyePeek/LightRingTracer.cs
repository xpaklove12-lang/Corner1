using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>빛이 나아가는 방향. 시계, 반시계는 고리를 따라, 안쪽, 바깥쪽은 가운데를 향한 직선이다.</summary>
    public enum LightDir { Clockwise, CounterClockwise, Inward, Outward }

    /// <summary>빛이 끝난 까닭. Center만 성공이다.</summary>
    public enum LightEnd { None, Center, Wall, Escaped, Emitter, Loop }

    /// <summary>빛이 지나간 칸 하나. 들어온 방향과 나간 방향을 함께 둔다.</summary>
    public struct LightStep
    {
        public int Ring;
        public int Sector;
        public LightDir In;
        public LightDir Out;
    }

    /// <summary>
    /// 빛 길 잇기 퍼즐의 판정을 맡는다. 층마다 칸 내용과 경계 벽을 받고, 층마다 돌린 칸 수에 따라 빛이 지나는 칸과 끝난 까닭을 구한다.
    /// 층 0이 바깥, 칸 번호는 반시계로 늘어난다. 빛은 칸 경계를 넘을 때 그 경계에 벽이 있으면 멈추고, 칸 안의 거울에서 꺾인다.
    /// </summary>
    public class LightRingTracer
    {
        public const char EMPTY = '.';
        public const char WALL = '#';
        public const char MIRROR_INWARD = '/';
        public const char MIRROR_OUTWARD = '\\';
        public const char EMITTER = 'E';

        private readonly LightRingLayer[] _layers;
        private readonly int _steps;
        private readonly LightDir _emitDir;
        private readonly HashSet<int> _visited = new HashSet<int>();

        /// <summary>발사체가 있는 바깥 층의 칸 번호. 없으면 -1이다.</summary>
        public int EmitterCell { get; }

        /// <summary>
        /// 층 내용과 칸 수, 발사 방향을 받아 만든다. 발사체는 바깥 층에서 찾는다.
        /// layers(층마다 칸과 벽), steps(한 바퀴 칸 수), emitDir(발사 방향)를 사용하며, EmitterCell을 정한다.
        /// </summary>
        public LightRingTracer(LightRingLayer[] layers, int steps, LightDir emitDir)
        {
            _layers = layers;
            _steps = steps;
            _emitDir = emitDir;
            EmitterCell = layers.Length > 0 && layers[0].Cells != null ? layers[0].Cells.IndexOf(EMITTER) : -1;
            if (EmitterCell >= steps) EmitterCell = -1;
        }

        /// <summary>
        /// 층 안의 칸 글자를 읽는다. 적지 않은 칸은 빈칸이다.
        /// ring(층)과 cell(그 층 기준 칸 번호)을 사용하며, 칸 글자를 반환한다.
        /// </summary>
        public char LocalCell(int ring, int cell) => CharAt(_layers[ring].Cells, cell);

        /// <summary>
        /// 칸의 시계 쪽 경계에 반지름 벽이 있는지 본다.
        /// ring과 cell(그 층 기준 칸 번호)을 사용하며, 벽이 있으면 true를 반환한다.
        /// </summary>
        public bool HasSideWall(int ring, int cell) => CharAt(_layers[ring].SideWalls, cell) == WALL;

        /// <summary>
        /// 칸의 바깥 경계에 원호 벽이 있는지 본다.
        /// ring과 cell(그 층 기준 칸 번호)을 사용하며, 벽이 있으면 true를 반환한다.
        /// </summary>
        public bool HasOuterWall(int ring, int cell) => CharAt(_layers[ring].OuterWalls, cell) == WALL;

        /// <summary>
        /// 칸의 안쪽 경계에 원호 벽이 있는지 본다.
        /// ring과 cell(그 층 기준 칸 번호)을 사용하며, 벽이 있으면 true를 반환한다.
        /// </summary>
        public bool HasInnerWall(int ring, int cell) => CharAt(_layers[ring].InnerWalls, cell) == WALL;

        /// <summary>
        /// 빛을 발사체에서 쏘아 끝날 때까지 따라간다. 발사체 칸이 path의 첫 칸이다.
        /// offsets(층마다 반시계로 돌린 칸 수)를 사용하며, path를 지나간 칸으로 채우고 끝난 까닭을 반환한다.
        /// </summary>
        public LightEnd Trace(int[] offsets, List<LightStep> path)
        {
            path.Clear();
            _visited.Clear();
            if (EmitterCell < 0) return LightEnd.None;

            int ring = 0;
            int sector = Wrap(EmitterCell + offsets[0]);
            LightDir dir = _emitDir;
            path.Add(new LightStep { Ring = ring, Sector = sector, In = dir, Out = dir });

            while (true)
            {
                if (Blocked(ring, sector, dir, offsets)) return LightEnd.Wall;
                if (dir == LightDir.Inward && ring == _layers.Length - 1) return LightEnd.Center;
                if (dir == LightDir.Outward && ring == 0) return LightEnd.Escaped;
                switch (dir)
                {
                    case LightDir.Clockwise: sector = Wrap(sector - 1); break;
                    case LightDir.CounterClockwise: sector = Wrap(sector + 1); break;
                    case LightDir.Inward: ring++; break;
                    default: ring--; break;
                }

                char cell = LocalCell(ring, Wrap(sector - offsets[ring]));
                if (cell == EMITTER) return LightEnd.Emitter;
                // 같은 칸에 같은 방향으로 다시 들어오면 그 뒤로는 같은 길을 끝없이 돈다.
                if (!_visited.Add((ring * _steps + sector) * 4 + (int)dir)) return LightEnd.Loop;

                LightDir next = Reflect(cell, dir);
                path.Add(new LightStep { Ring = ring, Sector = sector, In = dir, Out = next });
                dir = next;
            }
        }

        /// <summary>
        /// 칸에서 dir 쪽 경계를 넘으려 할 때 벽에 막히는지 본다. 두 층 사이 원호 경계는 어느 쪽 층의 벽이든 막는다.
        /// ring, sector(화면 기준 칸 번호), dir, offsets를 사용하며, 막히면 true를 반환한다.
        /// </summary>
        private bool Blocked(int ring, int sector, LightDir dir, int[] offsets)
        {
            int local = Wrap(sector - offsets[ring]);
            switch (dir)
            {
                case LightDir.Clockwise:
                    return HasSideWall(ring, local);
                case LightDir.CounterClockwise:
                    return HasSideWall(ring, Wrap(local + 1));
                case LightDir.Inward:
                    if (HasInnerWall(ring, local)) return true;
                    return ring + 1 < _layers.Length && HasOuterWall(ring + 1, Wrap(sector - offsets[ring + 1]));
                default:
                    if (HasOuterWall(ring, local)) return true;
                    return ring > 0 && HasInnerWall(ring - 1, Wrap(sector - offsets[ring - 1]));
            }
        }

        /// <summary>
        /// 글자 줄에서 칸 하나의 글자를 읽는다. 적지 않은 칸은 빈칸이다.
        /// row와 index를 사용하며, 글자를 반환한다.
        /// </summary>
        private static char CharAt(string row, int index) => row != null && index < row.Length ? row[index] : EMPTY;

        /// <summary>
        /// 거울에 닿은 빛의 새 방향을 구한다. 거울이 아니면 그대로 간다.
        /// cell(칸 글자)과 dir(들어온 방향)을 사용하며, 나갈 방향을 반환한다.
        /// </summary>
        public static LightDir Reflect(char cell, LightDir dir)
        {
            if (cell == MIRROR_INWARD)
            {
                switch (dir)
                {
                    case LightDir.Clockwise: return LightDir.Inward;
                    case LightDir.CounterClockwise: return LightDir.Outward;
                    case LightDir.Inward: return LightDir.Clockwise;
                    default: return LightDir.CounterClockwise;
                }
            }
            if (cell == MIRROR_OUTWARD)
            {
                switch (dir)
                {
                    case LightDir.Clockwise: return LightDir.Outward;
                    case LightDir.CounterClockwise: return LightDir.Inward;
                    case LightDir.Inward: return LightDir.CounterClockwise;
                    default: return LightDir.Clockwise;
                }
            }
            return dir;
        }

        /// <summary>
        /// 칸 번호를 한 바퀴 안으로 맞춘다.
        /// value와 칸 수를 사용하며, 0 이상 칸 수 미만의 번호를 반환한다.
        /// </summary>
        public int Wrap(int value) => ((value % _steps) + _steps) % _steps;
    }
}

using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 깊이 하나의 판을 만든다. 먼저 시선이 모든 기억을 지나 문에 닿는 길을 하나 정하고, 그 길이 되도록 틈과 벽을 놓은 뒤 층을 돌려 흐트러뜨린다.
    /// 그래서 만든 판은 층을 되돌리고 규칙이 허락한 벽과 틈을 쓰면 반드시 풀린다.
    /// </summary>
    public static class WallGuideBoardMaker
    {
        /// <summary>
        /// 판을 만든 결과. 몇 번 만에 만들었는지, 층만 돌려 풀리는 맞춤이 얼마나 되는지, 정해 둔 풀이에 쓰이는 벽과 틈을 담는다.
        /// </summary>
        public class Report
        {
            private readonly List<WallGuideBoard.Edge> _walls = new List<WallGuideBoard.Edge>();
            private readonly List<WallGuideBoard.Edge> _opens = new List<WallGuideBoard.Edge>();

            public int Tried { get; set; }
            public int EasySolutions { get; set; }
            public int Flips { get; set; }
            public int Length { get; set; }
            public List<WallGuideBoard.Edge> Walls => _walls;
            public List<WallGuideBoard.Edge> Opens => _opens;
        }

        /// <summary>
        /// 고리 하나에서 시선이 가는 길. 들어온 칸에서 가던 쪽으로 Out칸을 가고, Back이 0 이상이면 벽에 닿아 돌아서서 Back칸을 간 뒤 떨어진다.
        /// </summary>
        private struct Leg
        {
            public int Entry;
            public int Direction;
            public int Out;
            public int Back;

            public int Exit => Back < 0 ? Entry + Direction * Out : Entry + Direction * (Out - Back);
            public int ExitDirection => Back < 0 ? Direction : -Direction;
            public int Length => Back < 0 ? Out : Out + Back;
        }

        private const int PLAN_TRIES = 200;
        private const int SCRAMBLE_TRIES = 12;
        private const int SAMPLES = 1200;
        private const int MAX_OUT = 8;
        private const int MAX_PAST_ENTRY = 8;
        private const int MIN_LENGTH = 16;
        private const int MAX_LENGTH = 64;

        /// <summary>
        /// 규칙에 맞는 판을 만든다. 처음에는 기억을 하나도 지나지 않고, 층만 돌려서는 쉽게 풀리지 않는 판을 고른다.
        /// 판의 크기, 출발 칸(화면 기준), 문 자리, 기억의 칸(층 기준), 규칙, seed를 사용하며, 흐트러뜨린 판을 반환하고 report에 만든 결과를 담는다.
        /// </summary>
        public static WallGuideBoard Make(int rings, int sectors, int ringsPerBand, Vector2Int start, int gateSector, int gateBand,
            IReadOnlyList<Vector2Int> targets, WallGuideRule rule, int seed, out Report report)
        {
            WallGuideBoard best = null;
            report = new Report();
            int bestScore = int.MinValue;
            var legs = new Leg[rings];
            bool hands = rule.Walls + rule.Opens > 0;
            int tried = 0;
            while (tried < rule.Tries)
            {
                tried++;
                var random = new System.Random(seed * 7919 + tried);
                var current = new Report();
                WallGuideBoard board = Build(random, rings, sectors, ringsPerBand, start, gateSector, gateBand, targets, rule, legs, current);
                if (board == null) continue;
                bool calm = Scramble(random, board, rule);
                current.EasySolutions = CountEasy(random, board, rule);

                // 손길이 있는 규칙은 층만 돌려서는 풀리지 않아야 하고, 없는 규칙은 풀리는 맞춤이 적을수록 좋다.
                bool fits = calm && current.Flips == rule.Flips
                    && (hands ? current.EasySolutions == 0 : current.EasySolutions <= rule.MaxEasySolutions);
                int score = (calm ? 0 : -100000) - (rule.Flips - current.Flips) * 10000 - current.EasySolutions;
                if (score > bestScore || best == null)
                {
                    bestScore = score;
                    best = board;
                    report = current;
                }
                if (fits) break;
            }
            report.Tried = tried;
            if (best != null) return best;

            // 길을 정하지 못한 드문 경우에는 기억 없이 문까지 가는 판을 만든다.
            Debug.LogWarning("벽 이끌기: 모든 기억을 지나는 판을 만들지 못했다.");
            best = Build(new System.Random(seed), rings, sectors, ringsPerBand, start, gateSector, gateBand,
                new List<Vector2Int>(), rule, legs, report);
            // 그 길마저 정하지 못하면 틈과 벽이 없는 빈 판을 돌려준다.
            best ??= new WallGuideBoard(rings, sectors, ringsPerBand) { Start = start, GateSector = gateSector, GateBand = gateBand };
            best.SetTargets(targets, null);
            return best;
        }

        /// <summary>
        /// 시선이 모든 기억을 지나 문에 닿는 길을 정하고, 그 길이 되도록 틈과 벽, 뒤바뀌는 자리, 풀이에 쓰일 손길의 자리를 놓는다.
        /// random, 판의 크기와 자리, targets, rule을 사용하며, 층을 돌리지 않은 판을 반환하고 report에 풀이를 담는다. 길을 정하지 못하면 null을 반환한다.
        /// </summary>
        private static WallGuideBoard Build(System.Random random, int rings, int sectors, int ringsPerBand, Vector2Int start,
            int gateSector, int gateBand, IReadOnlyList<Vector2Int> targets, WallGuideRule rule, Leg[] legs, Report report)
        {
            var board = new WallGuideBoard(rings, sectors, ringsPerBand)
            {
                Start = start,
                StartDirection = random.Next(2) == 0 ? 1 : -1,
                GateSector = gateSector,
                GateBand = gateBand,
            };
            board.SetTargets(targets, null);
            bool planned = false;
            for (int i = 0; i < PLAN_TRIES && !planned; i++) planned = Plan(random, board, legs, rule.Bounces);
            if (!planned) return null;

            // 길이 지나가는 칸의 안쪽에는 틈이, 칸 사이에는 벽이 있으면 안 된다.
            var keepWall = new bool[rings, sectors];
            var keepFree = new bool[rings, sectors];
            var evenVisits = new int[rings, sectors];
            var plugs = new List<WallGuideBoard.Edge>();
            var closing = new List<WallGuideBoard.Edge>();
            var exits = new List<WallGuideBoard.Edge>();
            var opening = new List<WallGuideBoard.Edge>();
            var bounces = new List<WallGuideBoard.Edge>();
            var read = new bool[targets.Count];
            int blinks = 0;
            report.Length = 0;
            for (int ring = 0; ring < rings; ring++)
            {
                Leg leg = legs[ring];
                report.Length += leg.Length + 1;
                int direction = leg.Direction;
                int cell = board.Mod(leg.Entry);
                for (int step = 0; step <= leg.Length; step++)
                {
                    for (int i = 0; i < targets.Count; i++)
                    {
                        if (read[i] || targets[i].x != ring || board.Mod(targets[i].y) != cell) continue;
                        read[i] = true;
                        blinks++;
                    }
                    bool last = step == leg.Length;
                    if (ring < rings - 1)
                    {
                        if (last)
                        {
                            var exit = new WallGuideBoard.Edge(true, ring, cell);
                            exits.Add(exit);
                            if ((blinks & 1) == 1) opening.Add(exit);
                        }
                        else
                        {
                            if (!keepWall[ring, cell]) plugs.Add(new WallGuideBoard.Edge(true, ring, cell));
                            keepWall[ring, cell] = true;
                            if ((blinks & 1) == 0) evenVisits[ring, cell]++;
                        }
                    }
                    if (last) break;
                    if (leg.Back >= 0 && step == leg.Out)
                    {
                        bounces.Add(new WallGuideBoard.Edge(false, ring, direction > 0 ? cell : board.Mod(cell - 1)));
                        direction = -direction;
                    }
                    keepFree[ring, direction > 0 ? cell : board.Mod(cell - 1)] = true;
                    cell = board.Mod(cell + direction);
                }
            }
            foreach (WallGuideBoard.Edge plug in plugs)
            {
                if (evenVisits[plug.Ring, plug.Sector] == 0) closing.Add(plug);
            }

            // 뒤바뀌는 자리, 풀이에 쓰일 벽, 풀이에 쓰일 틈을 서로 겹치지 않게 고른다.
            var used = new List<WallGuideBoard.Edge>();
            var flips = new List<WallGuideBoard.Edge>();
            var flipPool = new List<WallGuideBoard.Edge>(closing);
            flipPool.AddRange(opening);
            Pick(random, flipPool, rule.Flips, used, flips);
            var wallPool = new List<WallGuideBoard.Edge>(plugs);
            wallPool.AddRange(bounces);
            Pick(random, wallPool, rule.Walls, used, report.Walls);
            Pick(random, exits, rule.Opens, used, report.Opens);
            report.Flips = flips.Count;

            foreach (WallGuideBoard.Edge exit in exits) board.SetGap(exit.Ring, exit.Sector, !report.Opens.Contains(exit) && !flips.Contains(exit));
            foreach (WallGuideBoard.Edge bounce in bounces) board.SetBarrier(bounce.Ring, bounce.Sector, !report.Walls.Contains(bounce));
            foreach (WallGuideBoard.Edge wall in report.Walls)
            {
                if (wall.Arc) board.SetGap(wall.Ring, wall.Sector, true);
            }
            foreach (WallGuideBoard.Edge flip in flips)
            {
                board.SetFlip(flip.Ring, flip.Sector, true);
                if (!exits.Contains(flip)) board.SetGap(flip.Ring, flip.Sector, true);
            }
            Decorate(random, board, rule, keepWall, keepFree, exits, bounces);

            // 정해 둔 풀이대로 손을 댔을 때 정말 모든 기억을 지나 문에 닿는지 확인한다.
            foreach (WallGuideBoard.Edge wall in report.Walls) board.PlaceWall(wall);
            foreach (WallGuideBoard.Edge open in report.Opens) board.PlaceOpen(open);
            var path = new List<Vector2Int>();
            bool solved = board.Flow(path) && board.LastMissed == 0;
            board.ClearHands();
            return solved ? board : null;
        }

        /// <summary>
        /// 고리마다 시선이 갈 길을 바깥에서 안쪽으로 차례로 고른다. 기억이 있는 고리에서는 기억을 모두 지나고, 마지막 고리에서는 문에 닿는 길만 고른다.
        /// random과 board의 크기, 출발 칸, 문 자리, 기억, bounces(벽에 닿아 돌아서는 구간을 써도 되는지)를 사용하며, legs를 채우고 끝까지 골랐으면 true를 반환한다.
        /// </summary>
        private static bool Plan(System.Random random, WallGuideBoard board, Leg[] legs, bool bounces)
        {
            int entry = board.Start.y;
            int direction = board.StartDirection;
            int gate = board.GateWorld;
            int length = 0;
            for (int ring = 0; ring < board.Rings; ring++)
            {
                bool last = ring == board.Rings - 1;
                double total = 0.0;
                Leg chosen = default;
                for (int reach = 0; reach <= board.Sectors - 2; reach++)
                {
                    var leg = new Leg { Entry = entry, Direction = direction, Out = reach, Back = -1 };
                    if (last && board.Mod(leg.Exit) != gate) continue;
                    if (!Covers(board, ring, leg)) continue;
                    double weight = reach == 0 ? 0.15 : 1.0 / (1 + Mathf.Abs(reach - 4));
                    total += weight;
                    if (random.NextDouble() * total < weight) chosen = leg;
                }
                for (int reach = 1; bounces && reach <= MAX_OUT; reach++)
                {
                    for (int past = 1; past <= MAX_PAST_ENTRY; past++)
                    {
                        if (reach + past > board.Sectors - 2) continue;
                        var leg = new Leg { Entry = entry, Direction = direction, Out = reach, Back = reach + past };
                        if (last && board.Mod(leg.Exit) != gate) continue;
                        if (!Covers(board, ring, leg)) continue;
                        double weight = 0.2 / (1 + Mathf.Abs(leg.Length - 7));
                        total += weight;
                        if (random.NextDouble() * total < weight) chosen = leg;
                    }
                }
                if (total <= 0.0) return false;
                legs[ring] = chosen;
                length += chosen.Length + 1;
                entry = board.Mod(chosen.Exit);
                direction = chosen.ExitDirection;
            }
            return length >= MIN_LENGTH && length <= MAX_LENGTH;
        }

        /// <summary>
        /// 고리에서 고른 길이 그 고리의 기억을 모두 지나는지 확인한다.
        /// board의 기억과 ring, leg를 사용하며, 모두 지나면 true를 반환한다.
        /// </summary>
        private static bool Covers(WallGuideBoard board, int ring, Leg leg)
        {
            foreach (Vector2Int target in board.Targets)
            {
                if (target.x != ring) continue;
                int ahead = board.Mod((target.y - leg.Entry) * leg.Direction);
                int behind = board.Mod((leg.Entry - target.y) * leg.Direction);
                if (ahead <= leg.Out) continue;
                if (leg.Back >= 0 && behind <= leg.Back - leg.Out) continue;
                return false;
            }
            return true;
        }

        /// <summary>
        /// 후보 가운데 아직 쓰지 않은 자리를 무작위로 골라 담는다.
        /// random, pool, count(고를 수), used(이미 쓴 자리)를 사용하며, picked와 used에 고른 자리를 더한다.
        /// </summary>
        private static void Pick(System.Random random, List<WallGuideBoard.Edge> pool, int count, List<WallGuideBoard.Edge> used,
            List<WallGuideBoard.Edge> picked)
        {
            var left = new List<WallGuideBoard.Edge>();
            foreach (WallGuideBoard.Edge edge in pool)
            {
                if (!used.Contains(edge) && !left.Contains(edge)) left.Add(edge);
            }
            while (picked.Count < count && left.Count > 0)
            {
                int index = random.Next(left.Count);
                picked.Add(left[index]);
                used.Add(left[index]);
                left.RemoveAt(index);
            }
        }

        /// <summary>
        /// 정한 길을 건드리지 않는 자리에 눈속임 틈과 벽을 더 놓는다. 벽은 고리 하나에 하나까지만 선다.
        /// random, rule의 틈과 벽 수, 길이 지나가는 자리(keepWall, keepFree), 길의 틈(exits)과 돌아서는 벽(bounces)을 사용하며, board의 틈과 벽을 바꾼다.
        /// </summary>
        private static void Decorate(System.Random random, WallGuideBoard board, WallGuideRule rule, bool[,] keepWall, bool[,] keepFree,
            List<WallGuideBoard.Edge> exits, List<WallGuideBoard.Edge> bounces)
        {
            for (int ring = 0; ring < board.Rings - 1; ring++)
            {
                var gaps = new List<int>();
                for (int sector = 0; sector < board.Sectors; sector++)
                {
                    if (board.IsBaseGap(ring, sector) || exits.Contains(new WallGuideBoard.Edge(true, ring, sector))) gaps.Add(sector);
                }
                int open = 0;
                foreach (int sector in gaps)
                {
                    if (board.IsBaseGap(ring, sector) && !board.IsFlip(ring, sector)) open++;
                }
                // 처음부터 열려 있는 틈이 하나도 없는 고리는 시선이 끝없이 맴돌게 되므로 눈속임 틈을 하나는 둔다.
                int wanted = Mathf.Max(rule.GapsPerRing - gaps.Count, open == 0 ? 1 : 0);
                for (int attempt = 0; attempt < board.Sectors * 3 && wanted > 0; attempt++)
                {
                    int sector = random.Next(board.Sectors);
                    if (keepWall[ring, sector] || !Spaced(board, gaps, sector, rule.GapSpacing)) continue;
                    board.SetGap(ring, sector, true);
                    gaps.Add(sector);
                    wanted--;
                }
            }

            var free = new List<int>();
            for (int ring = 0; ring < board.Rings; ring++)
            {
                bool taken = false;
                foreach (WallGuideBoard.Edge bounce in bounces) taken |= bounce.Ring == ring;
                if (!taken) free.Add(ring);
            }
            for (int placed = 0; placed < rule.Barriers && free.Count > 0; placed++)
            {
                int index = random.Next(free.Count);
                int ring = free[index];
                free.RemoveAt(index);
                for (int attempt = 0; attempt < board.Sectors * 2; attempt++)
                {
                    int sector = random.Next(board.Sectors);
                    if (keepFree[ring, sector]) continue;
                    board.SetBarrier(ring, sector, true);
                    break;
                }
            }
        }

        /// <summary>
        /// 새 틈이 같은 고리의 다른 틈과 충분히 떨어져 있는지 확인한다.
        /// board의 칸 수, gaps(이미 있는 틈), sector, spacing을 사용하며, 모두 spacing칸 이상 떨어져 있으면 true를 반환한다.
        /// </summary>
        private static bool Spaced(WallGuideBoard board, List<int> gaps, int sector, int spacing)
        {
            foreach (int gap in gaps)
            {
                int distance = board.Mod(sector - gap);
                if (Mathf.Min(distance, board.Sectors - distance) < spacing) return false;
            }
            return true;
        }

        /// <summary>
        /// 돌릴 수 있는 층을 무작위로 돌려 판을 흐트러뜨린다. 시선이 문에는 닿되 기억은 하나도 지나지 않는 맞춤을 고른다.
        /// random, board, rule을 사용하며, board의 층이 돌아간 칸 수를 바꾸고 그런 맞춤을 찾았으면 true를 반환한다.
        /// </summary>
        private static bool Scramble(System.Random random, WallGuideBoard board, WallGuideRule rule)
        {
            var path = new List<Vector2Int>();
            var best = new int[board.Bands];
            int bestMissed = -1;
            for (int attempt = 0; attempt < SCRAMBLE_TRIES; attempt++)
            {
                for (int band = 0; band < board.Bands; band++)
                {
                    board.SetTurn(band, rule.CanTurn(band) ? 1 + random.Next(board.Sectors - 1) : 0);
                }
                bool reaches = board.Flow(path);
                int missed = reaches ? board.LastMissed : board.LastMissed - 1;
                if (missed <= bestMissed) continue;
                bestMissed = missed;
                for (int band = 0; band < board.Bands; band++) best[band] = board.Turn(band);
                if (reaches && missed == board.Targets.Count) break;
            }
            for (int band = 0; band < board.Bands; band++) board.SetTurn(band, best[band]);
            return bestMissed == board.Targets.Count;
        }

        /// <summary>
        /// 벽과 틈 없이 층만 돌려 풀리는 맞춤이 얼마나 되는지 센다. 맞춤이 많으면 일부만 뽑아 보고 전체 수를 어림한다.
        /// random, board, rule을 사용하며, 풀리는 맞춤의 수(어림)를 반환한다. board의 층은 처음대로 되돌린다.
        /// </summary>
        private static int CountEasy(System.Random random, WallGuideBoard board, WallGuideRule rule)
        {
            var bands = new List<int>();
            var kept = new int[board.Bands];
            long total = 1;
            for (int band = 0; band < board.Bands; band++)
            {
                kept[band] = board.Turn(band);
                if (!rule.CanTurn(band)) continue;
                bands.Add(band);
                total *= board.Sectors;
            }
            var path = new List<Vector2Int>();
            int count = (int)Mathf.Min(total, SAMPLES);
            int solved = 0;
            for (int i = 0; i < count; i++)
            {
                long code = i;
                foreach (int band in bands)
                {
                    board.SetTurn(band, total <= SAMPLES ? (int)(code % board.Sectors) : random.Next(board.Sectors));
                    code /= board.Sectors;
                }
                if (board.Flow(path) && board.LastMissed == 0) solved++;
            }
            for (int band = 0; band < board.Bands; band++) board.SetTurn(band, kept[band]);
            return total <= SAMPLES ? solved : (int)(solved * total / count);
        }
    }
}

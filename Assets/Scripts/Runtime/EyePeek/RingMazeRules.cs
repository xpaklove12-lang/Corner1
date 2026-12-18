using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>비행이 끝난 방식. 노드에 붙음, 동공에 닿음, 벽에 막힘.</summary>
    public enum RingFlightEnd { Node, Pupil, Blocked }

    /// <summary>
    /// 비행 경로의 한 칸. Ring이 층 수와 같으면 동공이다. Sector는 화면 기준 칸이며 이어진 구간 안에서는 감지 않은 값이다.
    /// Warped가 true면 앞 칸에서 워프홀을 지나 이 칸으로 건너뛴 것이다.
    /// </summary>
    public readonly struct RingFlightStep
    {
        public readonly int Ring;
        public readonly int Sector;
        public readonly bool Warped;

        public RingFlightStep(int ring, int sector, bool warped = false)
        {
            Ring = ring;
            Sector = sector;
            Warped = warped;
        }
    }

    /// <summary>한 번 날아간 결과. 지나간 칸들과 끝난 방식, 붙은 노드를 담는다.</summary>
    public class RingFlight
    {
        public List<RingFlightStep> Path { get; } = new List<RingFlightStep>();
        public RingFlightEnd End { get; set; }
        public int Node { get; set; } = -1;

        /// <summary>
        /// 배치 layout을 기준으로 워프까지 마친 최종 동공 진입 칸을 반환한다. 미도착은 -1이다.
        /// </summary>
        public int PupilSector(RingMazeLayout layout) => End == RingFlightEnd.Pupil ? layout.Wrap(Path[Path.Count - 1].Sector) : -1;
    }

    /// <summary>스테이지 검사 결과. 검사했는지, 최소 수(풀 수 없으면 -1), 갇히는 상태 수, 갈 수 있는 상태 수를 담는다.</summary>
    public readonly struct RingMazeReport
    {
        public readonly bool Checked;
        public readonly int MinMoves;
        public readonly int DeadStates;
        public readonly int ReachableStates;

        public RingMazeReport(bool isChecked, int minMoves, int deadStates, int reachableStates)
        {
            Checked = isChecked;
            MinMoves = minMoves;
            DeadStates = deadStates;
            ReachableStates = reachableStates;
        }
    }

    /// <summary>
    /// 링 미로의 규칙. 노드와 워프홀이 지금 어느 칸에 있는지, 날아가면 어떻게 되는지 계산하고,
    /// 스테이지 전체 상태를 살펴 풀 수 있는지와 갇히는 상태가 있는지 검사한다.
    /// 상태는 층마다의 회전, 붙어 있는 노드, 사라진 노드들이다. 사라진 노드는 노드 번호를 비트로 묶은 gone으로 나타낸다.
    /// </summary>
    public static class RingMazeRules
    {
        private const int NONE = -1;
        private const int GOAL = -2;

        /// <summary>
        /// 노드가 지금 있는 칸을 계산한다.
        /// layout, 층별 회전 turns, node 번호를 사용하며, 층과 화면 기준 칸(감은 값)을 반환한다.
        /// </summary>
        public static (int ring, int sector) NodeCell(RingMazeLayout layout, IReadOnlyList<int> turns, int node)
        {
            RingNode n = layout.Node(node);
            if (n.Kind == RingNodeKind.Rotating) return (n.Ring, layout.Wrap(n.Sector + turns[n.Ring]));
            return (n.Ring, layout.Wrap(n.Sector));
        }

        /// <summary>
        /// 화면 기준 칸에 지금 있는 노드를 찾는다. 사라진 노드는 없는 것으로 본다.
        /// layout, turns, ring, sector, 사라진 노드 비트 gone을 사용하며, 노드 번호를 반환한다. 없으면 -1이다.
        /// </summary>
        public static int NodeAt(RingMazeLayout layout, IReadOnlyList<int> turns, int ring, int sector, int gone = 0)
        {
            int wrapped = layout.Wrap(sector);
            for (int i = 0; i < layout.NodeCount; i++)
            {
                if ((gone & (1 << i)) != 0) continue;
                (int r, int s) = NodeCell(layout, turns, i);
                if (r == ring && s == wrapped) return i;
            }
            return NONE;
        }

        /// <summary>
        /// 화면 기준 칸에 지금 워프홀이 있으면 짝 구멍의 칸을 찾는다. 워프홀은 놓인 층과 함께 돈다.
        /// layout, turns, ring, sector를 사용하며, 있으면 true와 짝 구멍의 층, 화면 기준 칸을 내보낸다.
        /// </summary>
        public static bool TryWarp(RingMazeLayout layout, IReadOnlyList<int> turns, int ring, int sector, out int exitRing, out int exitSector)
        {
            int wrapped = layout.Wrap(sector);
            for (int i = 0; i < layout.WarpCount; i++)
            {
                RingWarp warp = layout.Warp(i);
                if (warp.RingA == ring && layout.Wrap(warp.SectorA + turns[ring]) == wrapped)
                {
                    exitRing = warp.RingB;
                    exitSector = layout.Wrap(warp.SectorB + turns[warp.RingB]);
                    return true;
                }
                if (warp.RingB == ring && layout.Wrap(warp.SectorB + turns[ring]) == wrapped)
                {
                    exitRing = warp.RingA;
                    exitSector = layout.Wrap(warp.SectorA + turns[warp.RingA]);
                    return true;
                }
            }
            exitRing = NONE;
            exitSector = NONE;
            return false;
        }

        /// <summary>
        /// 노드에서 정해진 방향으로 날아간 결과를 계산한다. 워프홀에 들어가면 짝 구멍에서 나와 같은 방향으로 계속 난다. 사라진 노드의 자리는 빈 칸처럼 지나간다.
        /// layout, 층별 시계 방향 회전 turns, 출발 노드 nodeIndex, 사라진 노드 비트 gone을 사용하며, 경로와 끝난 방식을 반환한다.
        /// </summary>
        public static RingFlight Fly(RingMazeLayout layout, IReadOnlyList<int> turns, int nodeIndex, int gone = 0)
        {
            RingFlight flight = new RingFlight();
            RingFlyDirection direction = layout.Node(nodeIndex).Direction;
            (int ring, int sector) = NodeCell(layout, turns, nodeIndex);
            flight.Path.Add(new RingFlightStep(ring, sector));

            int Local(int r) => layout.Wrap(sector - turns[r]);

            bool radial = direction == RingFlyDirection.Inward || direction == RingFlyDirection.Outward;
            int step = direction == RingFlyDirection.Inward || direction == RingFlyDirection.Clockwise ? 1 : -1;
            // 워프홀끼리 돌고 도는 경로도 끝나도록 칸 수를 넉넉히 제한한다.
            int maxSteps = layout.Sectors * layout.RingCount * 4;
            for (int i = 0; i < maxSteps; i++)
            {
                if (radial)
                {
                    // 층 경계는 그 경계를 안쪽 경계로 가진 층의 뚫린 칸으로만 지나간다. 동공을 감싸는 경계는 돌지 않아 화면 기준 칸으로 본다.
                    int boundary = step > 0 ? ring : ring - 1;
                    if (boundary < 0) return End(flight, RingFlightEnd.Blocked, NONE);
                    int gapSector = boundary == layout.RingCount - 1 ? layout.Wrap(sector) : Local(boundary);
                    if (!layout.Ring(boundary).HasGap(gapSector)) return End(flight, RingFlightEnd.Blocked, NONE);
                    ring += step;
                    flight.Path.Add(new RingFlightStep(ring, sector));
                    if (ring >= layout.RingCount) return End(flight, RingFlightEnd.Pupil, NONE);
                }
                else
                {
                    int local = Local(ring);
                    if (layout.Ring(ring).HasWall(step > 0 ? local : layout.Wrap(local - 1))) return End(flight, RingFlightEnd.Blocked, NONE);
                    sector += step;
                    flight.Path.Add(new RingFlightStep(ring, sector));
                }

                int hit = NodeAt(layout, turns, ring, sector, gone);
                if (hit < 0 && TryWarp(layout, turns, ring, sector, out int exitRing, out int exitSector))
                {
                    ring = exitRing;
                    sector = exitSector;
                    flight.Path.Add(new RingFlightStep(ring, sector, true));
                    hit = NodeAt(layout, turns, ring, sector, gone);
                }
                if (hit >= 0) return hit == nodeIndex ? End(flight, RingFlightEnd.Blocked, NONE) : End(flight, RingFlightEnd.Node, hit);
            }
            return End(flight, RingFlightEnd.Blocked, NONE);
        }

        /// <summary>
        /// 노드에서 날아간 뒤 사라진 노드들을 계산한다. 한 번 떠나면 사라지는 노드에서 날아가 다른 노드나 동공에 닿으면 그 노드가 사라진다.
        /// layout, 출발 노드 nodeIndex, 날아간 결과 flight, 지금까지 사라진 노드 비트 gone을 사용하며, 날아간 뒤의 사라진 노드 비트를 반환한다.
        /// </summary>
        public static int GoneAfter(RingMazeLayout layout, int nodeIndex, RingFlight flight, int gone)
        {
            if (flight.End == RingFlightEnd.Blocked || !layout.Node(nodeIndex).OneShot) return gone;
            return gone | (1 << nodeIndex);
        }

        /// <summary>
        /// 층에 고정 노드가 있는지 확인한다. 고정 노드가 있는 층은 벽과 뚫린 칸만 노드 밑에서 돈다.
        /// layout, ring을 사용하며, 있으면 true를 반환한다.
        /// </summary>
        public static bool HasFixedNodes(RingMazeLayout layout, int ring)
        {
            for (int i = 0; i < layout.NodeCount; i++)
            {
                RingNode n = layout.Node(i);
                if (n.Kind == RingNodeKind.Fixed && n.Ring == ring) return true;
            }
            return false;
        }

        /// <summary>
        /// 고정 노드와 도는 것(회전 노드, 워프홀)이 함께 있는 층을 찾는다. 이런 층은 돌다가 같은 칸에 겹쳐 판정이 모호해진다.
        /// layout을 사용하며, 그런 층 번호 목록을 반환한다. 비어 있으면 층마다 역할이 나뉘어 있다.
        /// </summary>
        public static List<int> FindMixedRings(RingMazeLayout layout)
        {
            bool[] moving = new bool[layout.RingCount];
            for (int i = 0; i < layout.NodeCount; i++)
            {
                RingNode n = layout.Node(i);
                if (n.Kind == RingNodeKind.Rotating && n.Ring < moving.Length) moving[n.Ring] = true;
            }
            for (int i = 0; i < layout.WarpCount; i++)
            {
                RingWarp w = layout.Warp(i);
                if (w.RingA < moving.Length) moving[w.RingA] = true;
                if (w.RingB < moving.Length) moving[w.RingB] = true;
            }

            List<int> mixed = new List<int>();
            for (int r = 0; r < moving.Length; r++)
            {
                if (moving[r] && HasFixedNodes(layout, r)) mixed.Add(r);
            }
            return mixed;
        }

        /// <summary>
        /// 시작 상태에서 갈 수 있는 모든 상태를 살펴 최소 수와 갇히는 상태를 센다. 한 칸 회전과 한 번 발사를 각각 한 수로 센다. 사라지는 노드가 있으면 어느 노드가 사라졌는지도 상태에 넣는다.
        /// layout과 검사할 최대 상태 수 maxStates를 사용하며, 검사 결과를 반환한다. 상태가 너무 많으면 검사하지 않는다.
        /// </summary>
        public static RingMazeReport Analyze(RingMazeLayout layout, int maxStates)
        {
            int sectors = layout.Sectors;
            int ringCount = layout.RingCount;
            long turnCodes = 1;
            for (int r = 0; r < ringCount; r++) turnCodes *= sectors;
            List<int> shots = OneShotNodes(layout);
            long total = turnCodes * layout.NodeCount * (1L << shots.Count);
            if (ringCount == 0 || layout.NodeCount == 0 || layout.NodeCount > 32 || total > maxStates) return new RingMazeReport(false, -1, 0, 0);
            StateCode code = new StateCode(sectors, turnCodes, layout.NodeCount, shots);

            int moveCount = ringCount * 2 + 1;
            int[] orderOf = new int[total];
            for (int i = 0; i < orderOf.Length; i++) orderOf[i] = NONE;
            List<int> states = new List<int>();
            List<int> dist = new List<int>();
            List<int> next = new List<int>();

            int[] turns = new int[ringCount];
            for (int r = 0; r < ringCount; r++) turns[r] = layout.Wrap(layout.Ring(r).StartTurn);
            int start = code.Encode(turns, layout.StartNode, 0);
            orderOf[start] = 0;
            states.Add(start);
            dist.Add(0);

            int minMoves = -1;
            for (int i = 0; i < states.Count; i++)
            {
                code.Decode(states[i], turns, out int node, out int gone);
                for (int r = 0; r < ringCount; r++)
                {
                    for (int d = -1; d <= 1; d += 2)
                    {
                        int keep = turns[r];
                        turns[r] = layout.Wrap(keep + d);
                        next.Add(Visit(code.Encode(turns, node, gone), dist[i] + 1, orderOf, states, dist));
                        turns[r] = keep;
                    }
                }

                RingFlight flight = Fly(layout, turns, node, gone);
                if (flight.End == RingFlightEnd.Pupil)
                {
                    next.Add(GOAL);
                    if (minMoves < 0) minMoves = dist[i] + 1;
                }
                else if (flight.End == RingFlightEnd.Node) next.Add(Visit(code.Encode(turns, flight.Node, GoneAfter(layout, node, flight, gone)), dist[i] + 1, orderOf, states, dist));
                else next.Add(NONE);
            }

            int dead = CountDeadStates(states.Count, moveCount, next);
            return new RingMazeReport(true, minMoves, dead, states.Count);
        }

        /// <summary>
        /// 한 번 떠나면 사라지는 노드 번호들을 모은다.
        /// layout을 사용하며, 노드 번호 목록을 반환한다.
        /// </summary>
        public static List<int> OneShotNodes(RingMazeLayout layout)
        {
            List<int> shots = new List<int>();
            for (int i = 0; i < layout.NodeCount; i++) if (layout.Node(i).OneShot) shots.Add(i);
            return shots;
        }

        /// <summary>
        /// 동공까지 갈 수 없는 상태 수를 센다. 동공에 닿는 상태에서 거꾸로 거슬러 올라가며 갈 수 있는 상태를 표시한다.
        /// 상태 수 count, 상태마다의 다음 칸 수 moveCount, 다음 상태 목록 next를 사용하며, 갇히는 상태 수를 반환한다.
        /// </summary>
        private static int CountDeadStates(int count, int moveCount, List<int> next)
        {
            int[] predStart = new int[count + 1];
            for (int k = 0; k < next.Count; k++) if (next[k] >= 0) predStart[next[k] + 1]++;
            for (int i = 0; i < count; i++) predStart[i + 1] += predStart[i];
            int[] fill = new int[count];
            int[] preds = new int[predStart[count]];
            for (int k = 0; k < next.Count; k++)
            {
                int to = next[k];
                if (to < 0) continue;
                preds[predStart[to] + fill[to]++] = k / moveCount;
            }

            bool[] win = new bool[count];
            Queue<int> queue = new Queue<int>();
            for (int k = 0; k < next.Count; k++)
            {
                int from = k / moveCount;
                if (next[k] != GOAL || win[from]) continue;
                win[from] = true;
                queue.Enqueue(from);
            }
            while (queue.Count > 0)
            {
                int s = queue.Dequeue();
                for (int p = predStart[s]; p < predStart[s + 1]; p++)
                {
                    if (win[preds[p]]) continue;
                    win[preds[p]] = true;
                    queue.Enqueue(preds[p]);
                }
            }

            int dead = 0;
            for (int i = 0; i < count; i++) if (!win[i]) dead++;
            return dead;
        }

        /// <summary>
        /// 상태를 처음 보면 목록에 넣는다.
        /// 상태 code, 걸린 수 d, orderOf, states, dist를 사용하며, 그 상태의 목록 번호를 반환한다.
        /// </summary>
        private static int Visit(int code, int d, int[] orderOf, List<int> states, List<int> dist)
        {
            if (orderOf[code] >= 0) return orderOf[code];
            orderOf[code] = states.Count;
            states.Add(code);
            dist.Add(d);
            return orderOf[code];
        }

        /// <summary>
        /// 비행 결과의 끝난 방식과 붙은 노드를 채운다.
        /// flight, end, node를 사용하며, 채운 flight를 반환한다.
        /// </summary>
        private static RingFlight End(RingFlight flight, RingFlightEnd end, int node)
        {
            flight.End = end;
            flight.Node = node;
            return flight;
        }
    }

    /// <summary>
    /// 링 미로 상태(층별 회전, 붙은 노드, 사라진 노드)를 정수 하나로 묶고 푼다. 사라진 노드는 사라지는 노드들만 차례로 비트에 담아 줄여 센다.
    /// </summary>
    public readonly struct StateCode
    {
        private readonly int _sectors;
        private readonly long _turnCodes;
        private readonly int _nodeCount;
        private readonly List<int> _shots;

        public StateCode(int sectors, long turnCodes, int nodeCount, List<int> shots)
        {
            _sectors = sectors;
            _turnCodes = turnCodes;
            _nodeCount = nodeCount;
            _shots = shots;
        }

        /// <summary>
        /// 회전, 노드, 사라진 노드를 정수 하나로 묶는다.
        /// turns(감은 값), node, 사라진 노드 비트 gone(노드 번호 기준)을 사용하며, 상태 번호를 반환한다.
        /// </summary>
        public int Encode(int[] turns, int node, int gone)
        {
            long code = 0;
            for (int r = turns.Length - 1; r >= 0; r--) code = code * _sectors + turns[r];
            int packed = 0;
            for (int k = 0; k < _shots.Count; k++) if ((gone & (1 << _shots[k])) != 0) packed |= 1 << k;
            return (int)(((long)packed * _nodeCount + node) * _turnCodes + code);
        }

        /// <summary>
        /// 상태 번호를 회전, 노드, 사라진 노드로 푼다.
        /// code를 사용하며, turns를 채우고 node와 사라진 노드 비트 gone(노드 번호 기준)을 내보낸다.
        /// </summary>
        public void Decode(int code, int[] turns, out int node, out int gone)
        {
            long rest = code % _turnCodes;
            long upper = code / _turnCodes;
            node = (int)(upper % _nodeCount);
            int packed = (int)(upper / _nodeCount);
            gone = 0;
            for (int k = 0; k < _shots.Count; k++) if ((packed & (1 << k)) != 0) gone |= 1 << _shots[k];
            for (int r = 0; r < turns.Length; r++)
            {
                turns[r] = (int)(rest % _sectors);
                rest /= _sectors;
            }
        }
    }
}

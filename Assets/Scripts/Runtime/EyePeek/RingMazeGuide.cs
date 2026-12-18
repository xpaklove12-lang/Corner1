using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>동공까지 가는 길의 발사 하나. 발사 전에 맞출 층 회전(감은 값), 날아갈 노드, 그때 사라진 노드들이다.</summary>
    public class RingRouteStep
    {
        public int[] Turns { get; }
        public int Node { get; }
        public int Gone { get; }

        public RingRouteStep(int[] turns, int node, int gone)
        {
            Turns = turns;
            Node = node;
            Gone = gone;
        }
    }

    /// <summary>
    /// 링 미로 스테이지 하나에서 시작 상태로부터 갈 수 있는 모든 상태의 동공까지 남은 최소 수를 미리 세어 두고,
    /// 지금 상태에서 가장 빨리 동공에 닿는 방법의 다음 발사(그때의 층 회전)나 길 전체를 찾는다. 한 칸 회전과 한 번 발사를 각각 한 수로 센다.
    /// </summary>
    public class RingMazeGuide
    {
        private const int NONE = -1;
        private const int GOAL = -2;
        private const int UNREACHED = int.MaxValue;
        // 길 하나의 발사 수 상한. 발사마다 남은 수가 줄어 그 전에 끝나지만, 잘못된 배치에서 멈추지 않는 일을 막는다.
        private const int MAX_ROUTE_STEPS = 64;

        private readonly RingMazeLayout _layout;
        private readonly StateCode _code;
        private readonly long _turnCodes;
        // 상태 번호마다의 목록 번호. 시작에서 갈 수 없는 상태는 NONE이다.
        private readonly int[] _orderOf;
        // 목록 번호마다 지금 노드에서 날아간 결과(다음 목록 번호, GOAL, NONE)와 동공까지 남은 최소 수.
        private readonly int[] _launchNext;
        private readonly int[] _goalDistance;
        private readonly int[] _turns;
        private readonly int[] _candidate;

        public RingMazeLayout Layout => _layout;

        /// <summary>
        /// 미리 센 결과로 길잡이를 만든다. Build에서만 부른다.
        /// layout, 상태 묶음 code, 회전 가짓수 turnCodes, orderOf, launchNext, goalDistance를 사용하며, 그 값을 담는다.
        /// </summary>
        private RingMazeGuide(RingMazeLayout layout, StateCode code, long turnCodes, int[] orderOf, int[] launchNext, int[] goalDistance)
        {
            _layout = layout;
            _code = code;
            _turnCodes = turnCodes;
            _orderOf = orderOf;
            _launchNext = launchNext;
            _goalDistance = goalDistance;
            _turns = new int[layout.RingCount];
            _candidate = new int[layout.RingCount];
        }

        /// <summary>
        /// 시작 상태에서 갈 수 있는 모든 상태를 살피고, 동공에서 거슬러 올라가며 상태마다 동공까지 남은 최소 수를 센다.
        /// layout과 최대 상태 수 maxStates, 목표 칸 targetSector를 받아 길잡이를 반환한다. 음수는 모든 입구다. 상태가 너무 많거나 노드가 없으면 null이다.
        /// </summary>
        public static RingMazeGuide Build(RingMazeLayout layout, int maxStates, int targetSector = -1)
        {
            int sectors = layout.Sectors;
            int ringCount = layout.RingCount;
            long turnCodes = 1;
            for (int r = 0; r < ringCount; r++) turnCodes *= sectors;
            List<int> shots = RingMazeRules.OneShotNodes(layout);
            long total = turnCodes * layout.NodeCount * (1L << shots.Count);
            if (ringCount == 0 || layout.NodeCount == 0 || layout.NodeCount > 32 || total > maxStates) return null;
            StateCode code = new StateCode(sectors, turnCodes, layout.NodeCount, shots);

            int[] orderOf = new int[total];
            for (int i = 0; i < orderOf.Length; i++) orderOf[i] = NONE;
            List<int> states = new List<int>();
            // 상태마다 층별 양쪽 회전과 발사 한 번의 결과를 차례로 담는다.
            int moveCount = ringCount * 2 + 1;
            List<int> next = new List<int>();

            int[] turns = new int[ringCount];
            for (int r = 0; r < ringCount; r++) turns[r] = layout.Wrap(layout.Ring(r).StartTurn);
            Visit(code.Encode(turns, layout.StartNode, 0), orderOf, states);

            for (int i = 0; i < states.Count; i++)
            {
                code.Decode(states[i], turns, out int node, out int gone);
                for (int r = 0; r < ringCount; r++)
                {
                    for (int d = -1; d <= 1; d += 2)
                    {
                        int keep = turns[r];
                        turns[r] = layout.Wrap(keep + d);
                        next.Add(Visit(code.Encode(turns, node, gone), orderOf, states));
                        turns[r] = keep;
                    }
                }

                RingFlight flight = RingMazeRules.Fly(layout, turns, node, gone);
                if (flight.End == RingFlightEnd.Pupil)
                    next.Add(targetSector < 0 || flight.PupilSector(layout) == targetSector ? GOAL : NONE);
                else if (flight.End == RingFlightEnd.Node) next.Add(Visit(code.Encode(turns, flight.Node, RingMazeRules.GoneAfter(layout, node, flight, gone)), orderOf, states));
                else next.Add(NONE);
            }

            int count = states.Count;
            int[] launchNext = new int[count];
            for (int i = 0; i < count; i++) launchNext[i] = next[i * moveCount + moveCount - 1];
            return new RingMazeGuide(layout, code, turnCodes, orderOf, launchNext, GoalDistances(count, moveCount, next));
        }

        /// <summary>
        /// 지금 상태에서 동공까지 가장 빨리 가는 방법의 다음 발사를 찾는다. 그 발사 전에 맞춰야 할 층 회전을 target에 채운다.
        /// 같은 수로 갈 수 있으면 keep(지금 보여 주는 회전, 없으면 null)을 그대로 쓰고, 아니면 덜 돌려도 되는 회전을 고른다.
        /// 지금 회전 turns, 노드 node, 사라진 노드 gone, keep을 사용하며, target(감은 회전)을 채우고 찾았으면 true를 반환한다. 갇힌 상태거나 모르는 상태면 false를 반환한다.
        /// </summary>
        public bool TryNextLaunch(IReadOnlyList<int> turns, int node, int gone, int[] keep, int[] target)
        {
            int ringCount = _layout.RingCount;
            int sectors = _layout.Sectors;
            for (int r = 0; r < ringCount; r++) _turns[r] = _layout.Wrap(turns[r]);
            if (!Known(_turns, node, gone)) return false;

            int bestTotal = UNREACHED;
            int bestTurnCost = UNREACHED;
            for (int r = 0; r < ringCount; r++) _candidate[r] = 0;
            for (long c = 0; c < _turnCodes; c++)
            {
                int total = LaunchTotal(_candidate, node, gone, out int turnCost);
                if (total < bestTotal || (total == bestTotal && turnCost < bestTurnCost))
                {
                    bestTotal = total;
                    bestTurnCost = turnCost;
                    for (int r = 0; r < ringCount; r++) target[r] = _candidate[r];
                }

                // 층 회전을 자릿수처럼 하나씩 올려 모든 회전을 살핀다.
                for (int r = 0; r < ringCount; r++)
                {
                    if (++_candidate[r] < sectors) break;
                    _candidate[r] = 0;
                }
            }
            if (bestTotal == UNREACHED) return false;

            if (keep != null && keep.Length == ringCount)
            {
                for (int r = 0; r < ringCount; r++) _candidate[r] = _layout.Wrap(keep[r]);
                if (LaunchTotal(_candidate, node, gone, out _) == bestTotal)
                {
                    for (int r = 0; r < ringCount; r++) target[r] = _candidate[r];
                }
            }
            return true;
        }

        /// <summary>
        /// 지금 상태에서 동공까지 가장 빨리 가는 길 전체를 발사 단위로 찾는다. 발사마다 TryNextLaunch로 회전을 고르고 그대로 날아간 상태에서 다음 발사를 찾는다.
        /// 첫 발사는 keep(지금 보여 주는 회전, 없으면 null)과 같은 수면 그것을 쓴다.
        /// 지금 회전 turns, 노드 node, 사라진 노드 gone, keep을 사용하며, route를 비우고 발사들로 채운 뒤 찾았으면 true를 반환한다. 갇힌 상태거나 모르는 상태면 false를 반환한다.
        /// </summary>
        public bool TryRoute(IReadOnlyList<int> turns, int node, int gone, int[] keep, List<RingRouteStep> route)
        {
            route.Clear();
            IReadOnlyList<int> from = turns;
            for (int step = 0; step < MAX_ROUTE_STEPS; step++)
            {
                int[] target = new int[_layout.RingCount];
                if (!TryNextLaunch(from, node, gone, step == 0 ? keep : null, target))
                {
                    route.Clear();
                    return false;
                }
                route.Add(new RingRouteStep(target, node, gone));
                RingFlight flight = RingMazeRules.Fly(_layout, target, node, gone);
                if (flight.End == RingFlightEnd.Pupil) return true;
                gone = RingMazeRules.GoneAfter(_layout, node, flight, gone);
                node = flight.Node;
                from = target;
            }
            route.Clear();
            return false;
        }

        /// <summary>
        /// 시작에서 갈 수 있는 상태인지 확인한다.
        /// 감은 회전 turns, node, gone을 사용하며, 알면 true를 반환한다.
        /// </summary>
        private bool Known(int[] turns, int node, int gone)
        {
            if (node < 0 || node >= _layout.NodeCount) return false;
            return _orderOf[_code.Encode(turns, node, gone)] >= 0;
        }

        /// <summary>
        /// 지금 회전 _turns에서 candidate 회전으로 돌린 뒤 날아갔을 때 동공까지 드는 모든 수를 센다.
        /// candidate(감은 회전), node, gone, _turns를 사용하며, 모든 수를 반환하고 돌리는 수를 turnCost로 내보낸다. 그 발사로는 동공에 닿을 수 없으면 UNREACHED를 반환한다.
        /// </summary>
        private int LaunchTotal(int[] candidate, int node, int gone, out int turnCost)
        {
            turnCost = 0;
            int sectors = _layout.Sectors;
            for (int r = 0; r < candidate.Length; r++)
            {
                int d = _layout.Wrap(candidate[r] - _turns[r]);
                turnCost += d < sectors - d ? d : sectors - d;
            }

            int order = _orderOf[_code.Encode(candidate, node, gone)];
            if (order < 0) return UNREACHED;
            int after = _launchNext[order];
            if (after == GOAL) return turnCost + 1;
            if (after == NONE || _goalDistance[after] == UNREACHED) return UNREACHED;
            return turnCost + 1 + _goalDistance[after];
        }

        /// <summary>
        /// 동공에 닿는 발사가 있는 상태부터 거슬러 올라가며 상태마다 동공까지 남은 최소 수를 센다.
        /// 상태 수 count, 상태마다의 다음 칸 수 moveCount, 다음 상태 목록 next를 사용하며, 목록 번호마다의 남은 수를 반환한다. 갈 수 없으면 UNREACHED다.
        /// </summary>
        private static int[] GoalDistances(int count, int moveCount, List<int> next)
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

            int[] distance = new int[count];
            for (int i = 0; i < count; i++) distance[i] = UNREACHED;
            Queue<int> queue = new Queue<int>();
            for (int k = 0; k < next.Count; k++)
            {
                int from = k / moveCount;
                if (next[k] != GOAL || distance[from] != UNREACHED) continue;
                distance[from] = 1;
                queue.Enqueue(from);
            }
            // 모든 수의 값이 1이라 먼저 꺼낸 상태의 남은 수가 가장 작다.
            while (queue.Count > 0)
            {
                int s = queue.Dequeue();
                for (int p = predStart[s]; p < predStart[s + 1]; p++)
                {
                    int from = preds[p];
                    if (distance[from] != UNREACHED) continue;
                    distance[from] = distance[s] + 1;
                    queue.Enqueue(from);
                }
            }
            return distance;
        }

        /// <summary>
        /// 상태를 처음 보면 목록에 넣는다.
        /// 상태 code, orderOf, states를 사용하며, 그 상태의 목록 번호를 반환한다.
        /// </summary>
        private static int Visit(int code, int[] orderOf, List<int> states)
        {
            if (orderOf[code] >= 0) return orderOf[code];
            orderOf[code] = states.Count;
            states.Add(code);
            return orderOf[code];
        }
    }
}

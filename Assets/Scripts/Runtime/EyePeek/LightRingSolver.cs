using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>
    /// 빛 길 잇기 퍼즐의 모든 회전 상태를 따라가 풀이를 센다. 레벨을 만들 때 풀 수 있는지와 처음 상태에서 최소 몇 번 돌려야 하는지 확인하는 데 쓴다.
    /// 모든 층을 같이 돌린 상태는 결과가 같으므로 바깥 층은 0칸으로 두고 센다.
    /// </summary>
    public class LightRingSolver
    {
        private readonly LightRingTracer _tracer;
        private readonly int _layers;
        private readonly int _steps;

        /// <summary>
        /// 판정기와 층 수, 칸 수를 받아 만든다.
        /// tracer, layers(층 수), steps(한 바퀴 칸 수)를 사용하며, 셀 대상을 정한다.
        /// </summary>
        public LightRingSolver(LightRingTracer tracer, int layers, int steps)
        {
            _tracer = tracer;
            _layers = layers;
            _steps = steps;
        }

        /// <summary>
        /// 빛이 가운데에 닿는 회전 상태를 모두 찾는다.
        /// 층 수와 칸 수를 사용하며, 층마다 돌린 칸 수 배열의 목록을 반환한다. 바깥 층은 늘 0칸이다.
        /// </summary>
        public List<int[]> FindSolutions()
        {
            var solutions = new List<int[]>();
            var path = new List<LightStep>();
            var offsets = new int[_layers];
            while (true)
            {
                if (_tracer.Trace(offsets, path) == LightEnd.Center) solutions.Add((int[])offsets.Clone());
                // 바깥 층을 뺀 층들의 칸 수를 자리올림하며 모두 돈다.
                int i = 1;
                while (i < _layers && ++offsets[i] == _steps)
                {
                    offsets[i] = 0;
                    i++;
                }
                if (i >= _layers) break;
            }
            return solutions;
        }

        /// <summary>
        /// 처음 상태에서 가장 가까운 풀이까지 몇 번 돌려야 하는지 구한다. 모든 층을 같이 돌린 만큼은 따로 세지 않는다.
        /// start(층마다 처음 칸 수)와 solutions를 사용하며, 최소 회전 수를 반환한다. 풀이가 없으면 -1이다.
        /// </summary>
        public int MinTurns(int[] start, List<int[]> solutions)
        {
            int best = -1;
            foreach (int[] solution in solutions)
            {
                for (int shift = 0; shift < _steps; shift++)
                {
                    int total = 0;
                    for (int l = 0; l < _layers; l++)
                    {
                        int s = l < start.Length ? start[l] : 0;
                        int d = _tracer.Wrap(s - solution[l] - shift);
                        total += d < _steps - d ? d : _steps - d;
                    }
                    if (best < 0 || total < best) best = total;
                }
            }
            return best;
        }
    }
}

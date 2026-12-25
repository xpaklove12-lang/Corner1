using System;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>고리의 모든 회전을 게임 판정으로 돌려 보고 정답 수와 최소 조작을 센다. 편집이 끊기지 않게 나눠서 센다.</summary>
    internal sealed class IrisPuzzleSolver
    {
        private readonly IrisDial _dial;
        private readonly int[] _start;
        private readonly int[] _turns;
        private readonly int _sectors;
        private readonly int _total;
        private int _next;

        internal bool Done => _next >= _total;
        internal float Progress => _next / (float)_total;
        internal int Solutions { get; private set; }
        /// <summary>정답까지 돌리는 최소 칸 수. 정답이 없으면 -1이다.</summary>
        internal int Moves { get; private set; } = -1;
        /// <summary>최소 조작으로 푸는 고리별 칸 수. 양수는 오른쪽이다. 정답이 없으면 null이다.</summary>
        internal int[] Best { get; private set; }

        /// <summary>판 stage의 시작 회전을 기준으로 셀 준비를 한다.</summary>
        internal IrisPuzzleSolver(IrisBeamStage stage)
        {
            _dial = new IrisDial(stage);
            _sectors = stage.Layout.Sectors;
            _start = new int[stage.Layout.RingCount];
            _turns = new int[_start.Length];
            _total = 1;
            for (int i = 0; i < _start.Length; i++)
            {
                _start[i] = stage.Layout.Ring(i).StartTurn;
                _total *= _sectors;
            }
        }

        /// <summary>seconds 동안 남은 회전을 이어서 세고 정답 수와 최소 조작을 갱신한다.</summary>
        internal void Run(double seconds)
        {
            double until = EditorApplication.timeSinceStartup + seconds;
            while (!Done)
            {
                Check(_next++);
                if (_next % 64 == 0 && EditorApplication.timeSinceStartup >= until) return;
            }
        }

        /// <summary>번호 state를 고리별 회전으로 풀어 판정하고, 정답이면 정답 수와 최소 조작에 반영한다.</summary>
        private void Check(int state)
        {
            int moves = 0;
            for (int i = 0; i < _turns.Length; i++)
            {
                int steps = Shortest(state % _sectors, _sectors);
                state /= _sectors;
                moves += Math.Abs(steps);
                _turns[i] = _start[i] + steps;
            }
            _dial.Place(_turns);
            if (!_dial.Complete) return;
            Solutions++;
            if (Moves >= 0 && moves >= Moves) return;
            Moves = moves;
            Best = new int[_turns.Length];
            for (int i = 0; i < Best.Length; i++) Best[i] = _turns[i] - _start[i];
        }

        /// <summary>오른쪽으로 steps칸 돈 것을 한 바퀴 sectors 안에서 더 짧은 방향의 칸 수로 바꿔 반환한다.</summary>
        private static int Shortest(int steps, int sectors) => steps > sectors / 2 ? steps - sectors : steps;
    }
}

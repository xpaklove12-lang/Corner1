using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 화면에 보이는 선. 판의 선이 한 번에 멀리 바뀌어도 순간이동하지 않고, 달라진 자리까지 지워졌다가 새 길을 따라 빠르게 그어지며 쫓아간다.
    /// </summary>
    [Serializable]
    public class IrisStrokeTrace
    {
        private const int NONE = -1;

        [Tooltip("보이는 선이 쫓아가는 가장 느린 속도 (1초에 가는 길이). 보통의 긋기보다 빨라야 마우스에 뒤처지지 않는다")]
        [SerializeField, Min(0.1f)] private float _minSpeed = 18f;
        [Tooltip("멀리 벌어졌을 때 따라잡는 시간(초). 작을수록 먼 길을 빨리 그린다")]
        [SerializeField, Min(0.01f)] private float _catchUpSeconds = 0.1f;

        private readonly List<int> _path = new List<int>();
        private int _target = NONE;

        /// <summary>보이는 선이 지난 갈림길들. 첫 번호가 시작점이다</summary>
        public IReadOnlyList<int> Path => _path;
        /// <summary>보이는 선의 끝이 향하는 갈림길. 갈림길에 멈춰 있으면 마지막 갈림길이다</summary>
        public int Target => _target == NONE ? _path[_path.Count - 1] : _target;
        /// <summary>Target으로 가는 길을 간 정도 (0~1)</summary>
        public float Progress { get; private set; }
        /// <summary>보이는 선이 판의 선을 다 따라잡았는지</summary>
        public bool IsCaughtUp { get; private set; }

        /// <summary>
        /// 시작점만 있는 선으로 되돌린다.
        /// 시작점 번호 start를 사용하며, 선의 상태를 모두 바꾼다.
        /// </summary>
        public void Reset(int start)
        {
            _path.Clear();
            _path.Add(start);
            _target = NONE;
            Progress = 0f;
            IsCaughtUp = true;
        }

        /// <summary>
        /// 판의 선을 향해 쫓아간다. 벌어진 길이가 길수록 빨리 간다.
        /// 판의 선 goal, 그 끝이 향하는 갈림길 target과 간 정도 progress, 두 갈림길 사이의 길이를 재는 length, 지난 시간 seconds를 사용하며, 선의 상태를 바꾼다.
        /// </summary>
        public void Follow(IReadOnlyList<int> goal, int target, float progress, Func<int, int, float> length, float seconds)
        {
            if (target == goal[goal.Count - 1]) progress = 0f;
            float budget = seconds * Mathf.Max(_minSpeed, Remaining(goal, target, progress, length) / _catchUpSeconds);
            IsCaughtUp = false;
            while (budget > 0f)
            {
                int head = _path[_path.Count - 1];
                int shared = Shared(goal);
                if (shared < _path.Count)
                {
                    // 판의 선과 갈라진 자리까지 온 길로 지운다.
                    if (Progress > 0f) Move(head, 0f, length, ref budget);
                    else
                    {
                        _path.RemoveAt(_path.Count - 1);
                        _target = head;
                        Progress = 1f;
                    }
                    continue;
                }

                bool passes = shared < goal.Count;
                int next = passes ? goal[shared] : target;
                float until = passes ? 1f : progress;
                if (_target != next && Progress > 0f)
                {
                    Move(head, 0f, length, ref budget);
                    continue;
                }
                _target = until > 0f ? next : NONE;
                if (_target != NONE) Move(head, until, length, ref budget);
                if (passes && Progress >= 1f)
                {
                    _path.Add(next);
                    _target = NONE;
                    Progress = 0f;
                    continue;
                }
                IsCaughtUp = !passes && Progress == until;
                return;
            }
        }

        /// <summary>
        /// 선 끝을 지금 길 위에서 움직인다.
        /// 길이 시작되는 갈림길 head, 갈 정도 until(0~1), 길이를 재는 length, 갈 수 있는 길이 budget을 사용하며, Progress를 바꾸고 budget에서 간 길이를 뺀다.
        /// </summary>
        private void Move(int head, float until, Func<int, int, float> length, ref float budget)
        {
            float link = length(head, _target);
            float before = Progress;
            Progress = Mathf.MoveTowards(Progress, until, budget / link);
            // 다 가지 못했으면 남은 길이를 모두 쓴 것이다. 아주 작은 나머지가 남아 같은 자리를 되풀이하지 않게 0으로 둔다.
            budget = Progress == until ? budget - Mathf.Abs(Progress - before) * link : 0f;
        }

        /// <summary>
        /// 판의 선을 따라잡기까지 지우고 그어야 할 길이를 구한다.
        /// 판의 선 goal, 그 끝이 향하는 target과 간 정도 progress, 길이를 재는 length를 사용하며, 길이를 반환한다.
        /// </summary>
        private float Remaining(IReadOnlyList<int> goal, int target, float progress, Func<int, int, float> length)
        {
            int shared = Shared(goal);
            float total = Progress > 0f ? Progress * length(_path[_path.Count - 1], _target) : 0f;
            for (int i = shared; i < _path.Count; i++) total += length(_path[i - 1], _path[i]);
            for (int i = shared; i < goal.Count; i++) total += length(goal[i - 1], goal[i]);
            return progress > 0f ? total + progress * length(goal[goal.Count - 1], target) : total;
        }

        /// <summary>
        /// 보이는 선과 판의 선이 시작점부터 똑같이 지나는 갈림길 수를 센다.
        /// 판의 선 goal과 _path를 사용하며, 갈림길 수를 반환한다.
        /// </summary>
        private int Shared(IReadOnlyList<int> goal)
        {
            int count = 0;
            while (count < _path.Count && count < goal.Count && _path[count] == goal[count]) count++;
            return count;
        }
    }
}

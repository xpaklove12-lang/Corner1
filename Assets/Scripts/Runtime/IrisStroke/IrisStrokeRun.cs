using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 완성된 선을 따라 시작점에서 동공까지 달려가는 빛의 진행. 처음에는 느리고 갈수록 빨라지며, 선의 길이와 상관없이 정해진 시간에 닿는다.
    /// 지나온 길은 완성 색으로 남는다. 그림은 IrisStrokeView가 그린다.
    /// </summary>
    [Serializable]
    public class IrisStrokeRun
    {
        private const int NOT_STARTED = -1;

        [Tooltip("빛이 시작점에서 동공까지 가는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _seconds = 0.8f;
        [Tooltip("갈수록 빨라지는 정도. 1이면 같은 빠르기로 간다")]
        [SerializeField, Range(1f, 4f)] private float _speedUp = 1.6f;
        [Tooltip("빛이 지나간 선의 색")]
        [SerializeField] private Color _color = new Color(1f, 0.78f, 0.36f, 1f);
        [Tooltip("맨 앞에서 달리는 빛의 색")]
        [SerializeField] private Color _headColor = new Color(1f, 0.95f, 0.8f, 1f);
        [Tooltip("맨 앞에서 달리는 빛의 크기")]
        [SerializeField, Min(0.01f)] private float _headSize = 0.24f;
        [Tooltip("점을 하나 지날 때마다 맨 앞의 빛이 커지는 크기")]
        [SerializeField, Min(0f)] private float _headGrowth = 0.035f;

        private float _time;

        /// <summary>빛이 지나간 선의 색</summary>
        public Color Color => _color;
        /// <summary>맨 앞에서 달리는 빛의 색</summary>
        public Color HeadColor => _headColor;
        /// <summary>빛이 마지막으로 지난 갈림길의 순서. 시작점이 0이고, 아직 달리지 않았으면 -1이다</summary>
        public int Passed { get; private set; } = NOT_STARTED;
        /// <summary>마지막으로 지난 갈림길에서 다음 갈림길까지 간 정도 (0~1)</summary>
        public float Along { get; private set; }
        /// <summary>빛이 동공에 닿았는지</summary>
        public bool HasArrived => _time >= _seconds;
        /// <summary>빛이 선 위를 달리는 중인지</summary>
        public bool IsRunning => Passed != NOT_STARTED && !HasArrived;

        /// <summary>
        /// 아직 달리지 않은 상태로 되돌린다.
        /// 입력값은 없으며, _time, Passed, Along을 바꾼다.
        /// </summary>
        public void Reset()
        {
            _time = 0f;
            Passed = NOT_STARTED;
            Along = 0f;
        }

        /// <summary>
        /// 빛을 선을 따라 나아가게 한다. 처음 부르면 시작점에서 출발하며 소리를 낸다.
        /// 동공에서 끝나는 선 path, 두 갈림길 사이의 길이를 재는 length, 지난 시간 seconds를 사용하며, _time, Passed, Along을 바꾼다.
        /// </summary>
        public void Tick(IReadOnlyList<int> path, Func<int, int, float> length, float seconds)
        {
            if (HasArrived) return;
            if (Passed == NOT_STARTED) GameSound.Play(SoundCue.SoulLaunch);
            _time += seconds;
            int last = path.Count - 1;
            Along = 0f;
            Passed = last;
            if (HasArrived) return;

            float left = 0f;
            for (int i = 0; i < last; i++) left += length(path[i], path[i + 1]);
            left *= Mathf.Pow(_time / _seconds, _speedUp);
            for (Passed = 0; Passed < last; Passed++)
            {
                float link = length(path[Passed], path[Passed + 1]);
                if (left < link)
                {
                    Along = left / link;
                    return;
                }
                left -= link;
            }
        }

        /// <summary>
        /// 맨 앞에서 달리는 빛의 크기를 구한다.
        /// 지나온 점의 수 points와 크기 설정을 사용하며, 지름을 반환한다.
        /// </summary>
        public float HeadSize(int points) => _headSize + _headGrowth * points;
    }
}

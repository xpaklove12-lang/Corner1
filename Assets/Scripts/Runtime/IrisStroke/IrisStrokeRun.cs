using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 완성된 선을 따라 시작점에서 동공까지 달려가는 빛의 진행. 한결같은 빠르기로, 선의 길이와 상관없이 정해진 시간 동안 달린다. 점에 닿으면 잠깐 멈췄다가 이어 달린다.
    /// 막 지나간 길은 하얗게 뜨겁고, 시간이 지나며 완성 색으로 식는다. 그림은 IrisStrokeView가 그린다.
    /// </summary>
    [Serializable]
    public class IrisStrokeRun
    {
        private const int NOT_STARTED = -1;

        [Tooltip("빛이 시작점에서 동공까지 달리는 시간(초). 점에서 멈추는 시간은 여기에 더해진다")]
        [SerializeField, Min(0.05f)] private float _seconds = 1.2f;
        [Tooltip("점에 닿았을 때 멈추는 시간(초)")]
        [SerializeField, Min(0f)] private float _restSeconds = 0.08f;
        [Tooltip("멈추는 시간을 모두 더한 가장 긴 시간(초). 점이 많으면 한 번에 멈추는 시간이 줄어든다")]
        [SerializeField, Min(0f)] private float _maxRestSeconds = 0.4f;
        [Tooltip("멈춘 동안 맨 앞의 빛이 더 커지는 크기")]
        [SerializeField, Min(0f)] private float _restSwell = 0.1f;
        [Tooltip("빛이 지나가고 다 식은 선의 색")]
        [SerializeField] private Color _color = new Color(1f, 0.88f, 0.62f, 1f);
        [Tooltip("빛이 막 지나간 선의 색")]
        [SerializeField] private Color _hotColor = new Color(1f, 0.99f, 0.95f, 1f);
        [Tooltip("빛이 지나간 선의 두께. 둘레의 빛은 Glow가 그린다")]
        [SerializeField, Min(0.01f)] private float _width = 0.07f;
        [Tooltip("막 지나간 자리가 다 식는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _coolSeconds = 0.7f;
        [Tooltip("빛이 동공에 닿을 때 선 전체가 밝아졌다 가라앉는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _flareSeconds = 0.8f;
        [Tooltip("맨 앞에서 달리는 빛의 색")]
        [SerializeField] private Color _headColor = new Color(1f, 0.95f, 0.8f, 1f);
        [Tooltip("맨 앞에서 달리는 빛의 크기")]
        [SerializeField, Min(0.01f)] private float _headSize = 0.24f;
        [Tooltip("점을 하나 지날 때마다 맨 앞의 빛이 커지는 크기")]
        [SerializeField, Min(0f)] private float _headGrowth = 0.035f;

        // 달린 시간. 멈춘 동안에는 흐르지 않는다.
        private float _time;
        // 이번에 멈추는 시간과 남은 시간, 마지막으로 멈춘 갈림길의 순서
        private float _rest;
        private float _restLeft;
        private int _restedAt = NOT_STARTED;
        // 달리기 시작한 뒤의 시간. 동공에 닿은 뒤에도 흐른다.
        private float _clock;
        // 갈림길마다 빛이 지난 때
        private readonly List<float> _passedAt = new List<float>();

        /// <summary>빛이 지나간 선의 두께</summary>
        public float Width => _width;
        /// <summary>빛이 지나가고 다 식은 선의 색</summary>
        public Color Color => _color;
        /// <summary>맨 앞에서 달리는 빛의 색</summary>
        public Color HeadColor => _headColor;
        /// <summary>빛이 마지막으로 지난 갈림길의 순서. 시작점이 0이고, 아직 달리지 않았으면 -1이다</summary>
        public int Passed { get; private set; } = NOT_STARTED;
        /// <summary>마지막으로 지난 갈림길에서 다음 갈림길까지 간 정도 (0~1)</summary>
        public float Along { get; private set; }
        /// <summary>점에서 멈춘 동안 부풀었다 가라앉는 정도 (0~1). 달리는 중이면 0이다</summary>
        public float RestAmount => _restLeft > 0f ? Mathf.Sin(Mathf.PI * Mathf.Sqrt(1f - _restLeft / _rest)) : 0f;
        /// <summary>빛이 동공에 닿았는지</summary>
        public bool HasArrived => _time >= _seconds;
        /// <summary>빛이 선 위를 달리는 중인지</summary>
        public bool IsRunning => Passed != NOT_STARTED && !HasArrived;

        /// <summary>
        /// 아직 달리지 않은 상태로 되돌린다.
        /// 입력값은 없으며, _time, _restLeft, _restedAt, _clock, _passedAt, Passed, Along을 바꾼다.
        /// </summary>
        public void Reset()
        {
            _time = 0f;
            _clock = 0f;
            _restLeft = 0f;
            _restedAt = NOT_STARTED;
            _passedAt.Clear();
            Passed = NOT_STARTED;
            Along = 0f;
        }

        /// <summary>
        /// 빛을 선을 따라 나아가게 하고, 지난 자리를 식힌다. 점에 닿으면 잠깐 멈춘다. 처음 부르면 시작점에서 출발하며 소리를 낸다.
        /// 동공에서 끝나는 선 path, 두 갈림길 사이의 길이를 재는 length, 점이 있는 갈림길의 순서를 작은 것부터 담은 stops, 지난 시간 seconds를 사용하며, _time, _restLeft, _restedAt, _clock, _passedAt, Passed, Along을 바꾼다.
        /// </summary>
        public void Tick(IReadOnlyList<int> path, Func<int, int, float> length, IReadOnlyList<int> stops, float seconds)
        {
            _clock += seconds;
            if (HasArrived) return;
            if (_restLeft > 0f)
            {
                _restLeft -= seconds;
                if (_restLeft > 0f) return;
                // 다 쉬고 남은 시간만큼 이어 달린다.
                seconds = -_restLeft;
                _restLeft = 0f;
            }
            Advance(path, length, stops, seconds);
            while (_passedAt.Count <= Passed) _passedAt.Add(_clock);
        }

        /// <summary>
        /// 그 순서의 갈림길이 아직 얼마나 뜨거운지 구한다. 막 지났으면 1이고 식으면 0이며, 빛이 동공에 닿으면 모두 한 번 달아올랐다 가라앉는다.
        /// 갈림길의 순서 order와 _clock, _passedAt을 사용하며, 뜨거운 정도(0~1)를 반환한다.
        /// </summary>
        public float HeatAt(int order)
        {
            float heat = 1f - Mathf.Clamp01((_clock - _passedAt[order]) / _coolSeconds);
            if (!HasArrived) return heat;
            float flare = 1f - Mathf.Clamp01((_clock - _passedAt[_passedAt.Count - 1]) / _flareSeconds);
            return Mathf.Max(heat, flare);
        }

        /// <summary>
        /// 뜨거운 정도에 맞는 선의 색을 구한다.
        /// heat(0~1)를 사용하며, 색을 반환한다.
        /// </summary>
        public Color ColorOf(float heat) => Color.Lerp(_color, _hotColor, heat);

        /// <summary>
        /// 빛이 지금 있는 자리를 구한다. 아직 멈추지 않은 점을 지나치면 그 점으로 되돌려 멈춘다.
        /// path, length, stops, seconds를 사용하며, _time, _rest, _restLeft, _restedAt, Passed, Along을 바꾼다.
        /// </summary>
        private void Advance(IReadOnlyList<int> path, Func<int, int, float> length, IReadOnlyList<int> stops, float seconds)
        {
            if (Passed == NOT_STARTED) GameSound.Play(SoundCue.SoulLaunch);
            _time += seconds;
            int last = path.Count - 1;
            float total = 0f;
            for (int i = 0; i < last; i++) total += length(path[i], path[i + 1]);
            float left = total * Mathf.Clamp01(_time / _seconds);
            foreach (int stop in stops)
            {
                if (stop <= _restedAt) continue;
                float distance = 0f;
                for (int i = 0; i < stop; i++) distance += length(path[i], path[i + 1]);
                if (left < distance) break;
                _time = _seconds * distance / total;
                _rest = _restLeft = Mathf.Min(_restSeconds, _maxRestSeconds / stops.Count);
                _restedAt = stop;
                Passed = stop;
                Along = 0f;
                return;
            }

            Along = 0f;
            Passed = last;
            if (HasArrived) return;
            for (Passed = 0; Passed < last; Passed++)
            {
                float link = length(path[Passed], path[Passed + 1]);
                if (left < link)
                {
                    // 계산 오차로 방금 멈췄던 점의 앞으로 되돌아가지 않게 한다.
                    if (Passed < _restedAt)
                    {
                        Passed = _restedAt;
                        return;
                    }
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
        public float HeadSize(int points) => _headSize + _headGrowth * points + _restSwell * RestAmount;
    }
}

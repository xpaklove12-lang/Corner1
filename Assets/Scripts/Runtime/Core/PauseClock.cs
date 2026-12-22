using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 편집기 멈춤 동안 서는 실제 시간 시계. 게임 시간 배속과 상관없이 흐르다가, 연출 편집기가 멈춤을 켜면 그 자리에 서고
    /// 풀면 멈춘 시간을 빼고 다시 흐른다. 소리 기다림과 글 기다림이 멈춤 동안 지나가 버리지 않게 같은 시계를 쓴다.
    /// </summary>
    public static class PauseClock
    {
        private static bool _paused;
        private static float _pausedAt;
        private static float _offset;

        /// <summary>멈춤이 켜지거나 풀릴 때 알린다. 인자는 멈췄는지다</summary>
        public static event Action<bool> Changed;

        public static bool Paused => _paused;
        /// <summary>지금 시각. 멈춘 동안에는 멈춘 순간의 값에 머문다</summary>
        public static float Now => _paused ? _pausedAt : Time.unscaledTime - _offset;
        /// <summary>이번 프레임에 흐른 시간. 멈춘 동안에는 0이다</summary>
        public static float DeltaTime => _paused ? 0f : Time.unscaledDeltaTime;

        /// <summary>
        /// 시계를 세우거나 다시 흐르게 한다. 값이 바뀔 때만 Changed로 알린다.
        /// paused를 사용하며, _paused, _pausedAt, _offset을 바꾼다.
        /// </summary>
        public static void SetPaused(bool paused)
        {
            if (paused == _paused) return;
            if (paused) _pausedAt = Now;
            else _offset = Time.unscaledTime - _pausedAt;
            _paused = paused;
            Changed?.Invoke(paused);
        }

        /// <summary>
        /// Play를 시작할 때 앞 Play에서 남은 멈춤과 밀린 시간을 지운다. 편집기에서 도메인을 다시 읽지 않고 Play할 때도 처음부터 흐르게 한다.
        /// 입력값은 없으며, 멈춤 상태와 밀린 시간을 지운다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _paused = false;
            _pausedAt = 0f;
            _offset = 0f;
        }
    }
}

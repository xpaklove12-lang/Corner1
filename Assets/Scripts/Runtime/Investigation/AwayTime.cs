using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 게임 창을 벗어난 시간을 잰다. 그동안 소리는 멈추지만 돌아온 뒤 한 프레임에 그 시간이 한꺼번에 더해지므로,
    /// 소리와 맞춰 흐르는 장면이 이 시간을 뺀 프레임 시간을 쓰게 한다.
    /// </summary>
    internal sealed class AwayTime
    {
        private float _leftAt;
        private float _away;

        /// <summary>
        /// 게임이 멈추거나 다시 흐를 때 벗어난 시간을 잰다.
        /// paused를 사용하며, 멈춘 시각을 _leftAt에, 벗어난 시간을 _away에 저장한다.
        /// </summary>
        internal void SetPaused(bool paused)
        {
            if (paused) _leftAt = Time.realtimeSinceStartup;
            else if (_leftAt > 0f)
            {
                _away += Time.realtimeSinceStartup - _leftAt;
                _leftAt = 0f;
            }
        }

        /// <summary>앞에서 재고 아직 빼지 않은 시간을 지운다. 장면을 시작할 때 부른다.</summary>
        internal void Clear() => _away = 0f;

        /// <summary>
        /// 이번 프레임에 흐른 실제 시간에서 게임 창을 벗어난 시간을 빼서 반환한다.
        /// 벗어난 시간은 돌아온 다음 프레임에 더해지기도 하므로, 그 시간이 들어 있는 프레임이 올 때 _away를 지운다.
        /// </summary>
        internal float DeltaTime()
        {
            float dt = Time.unscaledDeltaTime;
            if (_away <= 0f || dt < _away) return dt;
            dt -= _away;
            _away = 0f;
            return dt;
        }
    }
}

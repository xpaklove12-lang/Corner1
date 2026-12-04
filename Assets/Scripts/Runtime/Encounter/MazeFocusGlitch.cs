using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 벽에 세게 부딪혔을 때 미로 초점이 지지직 불규칙하게 떨어졌다가 돌아오는 연출을 맡는다.
    /// 요동 시간과 세기는 시선 이동 컴포넌트의 Inspector 값을 받아 쓴다.
    /// </summary>
    public class MazeFocusGlitch
    {
        // 요동 중인지, 남은 시간, 요동 전 초점, 다음 무작위 값까지 남은 시간, 지금 무작위 값
        private bool _glitching;
        private float _t;
        private float _baseFocus = 1f;
        private float _sampleT;
        private float _noise;

        /// <summary>
        /// 미로 초점 요동을 시작한다. 이미 요동 중이면 남은 시간만 다시 채우고 처음 기준값을 유지한다.
        /// maze와 seconds(요동 시간)를 사용하며, 요동 상태와 기준 초점을 바꾼다.
        /// </summary>
        public void Start(IrisMaze maze, float seconds)
        {
            if (maze == null || seconds <= 0f) return;
            if (!_glitching) _baseFocus = maze.Focus;
            _glitching = true;
            _t = seconds;
            _sampleT = 0f;
        }

        /// <summary>
        /// 요동 중이면 남은 비율과 무작위 값으로 미로 초점을 낮추고, 시간이 끝나면 기준값으로 되돌린다.
        /// maze, dt, seconds(요동 시간), strength(가장 크게 떨어지는 양), rate(초당 튀는 횟수)를 사용하며, 미로 초점과 요동 상태를 바꾼다.
        /// </summary>
        public void Tick(IrisMaze maze, float dt, float seconds, float strength, float rate)
        {
            if (!_glitching) return;
            _t -= dt;
            if (_t <= 0f) { Stop(maze); return; }

            // 정해진 간격마다 새 무작위 값을 뽑아 초점이 불규칙하게 튀게 한다.
            _sampleT -= dt;
            if (_sampleT <= 0f)
            {
                _noise = Random.value;
                _sampleT = 1f / Mathf.Max(1f, rate);
            }
            float remain = _t / Mathf.Max(0.01f, seconds);
            maze.Focus = Mathf.Clamp01(_baseFocus - strength * remain * _noise);
        }

        /// <summary>
        /// 초점 요동을 끝내고 미로 초점을 요동 전 기준값으로 되돌린다.
        /// maze를 사용하며, 미로 초점과 요동 상태를 바꾼다.
        /// </summary>
        public void Stop(IrisMaze maze)
        {
            if (!_glitching) return;
            _glitching = false;
            _t = 0f;
            if (maze != null) maze.Focus = _baseFocus;
        }
    }
}

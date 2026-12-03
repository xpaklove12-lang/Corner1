using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 새로 열린 문을 하나씩 보여 주는 연출의 차례와 진행을 맡는다.
    /// 대화 칸이 내려가면 화면이 문으로 다가가고, 문이 빛나며 사라진 뒤 원래 자리로 돌아온다.
    /// </summary>
    public class GateReveal
    {
        /// <summary>연출 단계별 시간(초). 디렉터의 Inspector 값으로 매번 만든다</summary>
        public struct Timing
        {
            public float Lower;
            public float Approach;
            public float Hold;
            public float Vanish;
            public float After;
            public float Return;
        }

        private readonly List<MazeGate> _queue = new List<MazeGate>();
        private MazeGate _gate;
        // 진행 시간. 0 미만이면 대화 칸의 글이 사라지기를 기다리는 중이다.
        private float _t = -1f;

        /// <summary>문을 보여 주는 연출 중인지(대화 칸 글을 기다리는 동안 포함)</summary>
        public bool Active => _gate != null;

        /// <summary>대화 칸 글이 사라져 연출이 실제로 시작됐는지</summary>
        public bool Started => _gate != null && _t >= 0f;

        /// <summary>보여 주고 있는 문의 월드 자리. 연출 중이 아니면 원점이다</summary>
        public Vector3 Target => _gate != null ? _gate.WorldCenter : Vector3.zero;

        /// <summary>
        /// 보여 줄 문을 차례 끝에 넣는다.
        /// gate를 사용하며, 차례를 바꾼다.
        /// </summary>
        public void Enqueue(MazeGate gate) => _queue.Add(gate);

        /// <summary>
        /// 화면이 문으로 다가간 정도를 계산한다. 0이면 원래 자리, 1이면 문을 크게 비춘 자리다.
        /// time(단계별 시간)을 사용하며, 다가간 정도를 반환한다.
        /// </summary>
        public float Zoom(Timing time)
        {
            if (_gate == null || _t < 0f) return 0f;
            float t = _t - time.Lower;
            if (t <= 0f) return 0f;
            if (t < time.Approach) return Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, time.Approach));
            t -= time.Approach + time.Hold + time.Vanish + time.After;
            if (t <= 0f) return 1f;
            return 1f - Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, time.Return));
        }

        /// <summary>
        /// 연출을 진행한다. 보여 주는 문이 없으면 차례에서 다음 문을 꺼내고, 대화 칸이 비면 시작한다.
        /// dt, time, canTake(지금 새 문을 꺼내도 되는지), textClear(대화 칸이 비었는지), onTake(새 문을 꺼낼 때 부를 처리)를 사용하며,
        /// 문 하나를 다 보여 주고 차례가 비었으면 true를 반환한다. 문의 Reveal과 연출 상태를 바꾼다.
        /// </summary>
        public bool Tick(float dt, Timing time, bool canTake, bool textClear, Action onTake)
        {
            if (_gate == null)
            {
                // 깜빡임으로 층이 새로 만들어지면 기다리던 문이 사라질 수 있다.
                _queue.RemoveAll(g => g == null);
                if (_queue.Count == 0 || !canTake) return false;
                _gate = _queue[0];
                _queue.RemoveAt(0);
                _t = -1f;
                onTake?.Invoke();
            }
            if (_t < 0f)
            {
                // 남은 반응 글을 다 넘겨 대화 칸이 비면 연출을 시작한다.
                if (!textClear) return false;
                _t = 0f;
            }
            _t += dt;
            float vanishStart = time.Lower + time.Approach + time.Hold;
            _gate.Reveal = Mathf.Clamp01((_t - vanishStart) / Mathf.Max(0.01f, time.Vanish));
            float total = vanishStart + time.Vanish + time.After + time.Return;
            if (_t < total) return false;
            _gate.Reveal = -1f;
            _gate = null;
            _t = -1f;
            return _queue.Count == 0;
        }

        /// <summary>
        /// 연출과 차례를 모두 지우고 문을 원래 모습으로 되돌린다.
        /// 입력값은 없으며, 문의 Reveal과 연출 상태를 바꾼다.
        /// </summary>
        public void Clear()
        {
            if (_gate != null) _gate.Reveal = -1f;
            foreach (MazeGate g in _queue) if (g != null) g.Reveal = -1f;
            _queue.Clear();
            _gate = null;
            _t = -1f;
        }
    }
}

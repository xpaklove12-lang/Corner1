using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>
    /// 미로 스테이지의 대화 계기(문에 닿음, 파편 줍기 등)를 들어온 순서대로 기다리게 하고, 이미 나온 계기를 기억한다.
    /// 어떤 장면을 띄울지는 디렉터가 정하고, 이 클래스는 차례와 기록만 맡는다.
    /// </summary>
    public class TriggerQueue
    {
        private readonly List<string> _pending = new List<string>();
        private readonly HashSet<string> _fired = new HashSet<string>();

        /// <summary>기다리는 계기가 있는지</summary>
        public bool HasPending => _pending.Count > 0;

        /// <summary>다음 차례의 계기. 없으면 null이다</summary>
        public string Next => _pending.Count > 0 ? _pending[0] : null;

        /// <summary>
        /// 계기를 차례 끝에 넣는다. 이미 기다리는 계기면 넣지 않는다.
        /// key를 사용하며, 기다리는 계기 목록을 바꾼다.
        /// </summary>
        public void Enqueue(string key)
        {
            if (!_pending.Contains(key)) _pending.Add(key);
        }

        /// <summary>
        /// 다음 차례의 계기를 꺼낸다.
        /// 입력값은 없으며, 꺼낸 계기를 반환하고 기다리는 계기 목록에서 뺀다. 없으면 null이다.
        /// </summary>
        public string Dequeue()
        {
            if (_pending.Count == 0) return null;
            string key = _pending[0];
            _pending.RemoveAt(0);
            return key;
        }

        /// <summary>
        /// prefix로 시작하는 계기가 기다리는 중인지 판단한다.
        /// prefix를 사용하며, 있으면 true를 반환한다.
        /// </summary>
        public bool HasPendingWith(string prefix) => _pending.Exists(k => k.StartsWith(prefix));

        /// <summary>
        /// 이미 나온 계기인지 판단한다.
        /// key를 사용하며, 나왔으면 true를 반환한다.
        /// </summary>
        public bool WasFired(string key) => _fired.Contains(key);

        /// <summary>
        /// 계기가 나왔다고 기록한다.
        /// key를 사용하며, 처음 나온 계기면 true를 반환하고 나온 계기 목록을 바꾼다.
        /// </summary>
        public bool MarkFired(string key) => _fired.Add(key);

        /// <summary>
        /// 기다리는 계기만 비운다.
        /// 입력값은 없으며, 기다리는 계기 목록을 비운다.
        /// </summary>
        public void ClearPending() => _pending.Clear();

        /// <summary>
        /// 기다리는 계기와 나온 계기 기록을 모두 비운다. 상담을 처음부터 다시 할 때 쓴다.
        /// 입력값은 없으며, 두 목록을 비운다.
        /// </summary>
        public void Clear()
        {
            _pending.Clear();
            _fired.Clear();
        }
    }
}

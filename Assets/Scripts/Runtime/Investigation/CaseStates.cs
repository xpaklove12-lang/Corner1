using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>같은 날의 사건마다 진행 상태를 하나씩 따로 보관한다.</summary>
    internal sealed class CaseStates<T> where T : new()
    {
        private readonly Dictionary<CaseDay, T> _states = new Dictionary<CaseDay, T>();

        /// <summary>사건 day의 상태를 반환한다. 처음 찾는 사건이면 새 상태를 만들어 보관한다.</summary>
        internal T Of(CaseDay day)
        {
            if (!_states.TryGetValue(day, out T state)) _states[day] = state = new T();
            return state;
        }
    }
}

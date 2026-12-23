using UnityEngine;

namespace EyeMaze
{
    /// <summary>날짜 순서로 놓은 사건 목록에서 오늘 맡은 사건을 알려 준다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/사건 달력", fileName = "CaseCalendar")]
    public sealed class CaseCalendar : ScriptableObject
    {
        private const int NOT_STARTED = -1;

        // 씬을 다시 불러도 남는 오늘의 번호. 제목 화면을 거치지 않았으면 정해지지 않은 상태다.
        private static int _today = NOT_STARTED;

        [Header("날짜 순서")]
        [SerializeField] private CaseDay[] _days = new CaseDay[0];
        [Tooltip("수사실 씬만 열어 재생할 때 시작할 날. 제목 화면에서 시작하면 늘 1일차다")]
        [SerializeField, Min(1)] private int _startDay = 1;

        private int Index => _today == NOT_STARTED ? Mathf.Clamp(_startDay, 1, _days.Length) - 1 : _today;
        internal CaseDay Today => _days[Index];
        internal bool HasNext => Index + 1 < _days.Length;

        /// <summary>에디터에서 재생할 때마다 오늘의 번호를 정해지지 않은 상태로 되돌린다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _today = NOT_STARTED;

        /// <summary>새 게임을 시작할 때 오늘을 1일차로 되돌린다.</summary>
        internal static void ResetForNewGame() => _today = 0;

        /// <summary>오늘을 다음 날로 넘긴다.</summary>
        internal void Advance() => _today = Index + 1;
    }
}

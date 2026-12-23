using UnityEngine;

namespace EyeMaze
{
    /// <summary>날짜 순서로 놓은 사건 목록에서 오늘 맡은 사건을 알려 준다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/사건 달력", fileName = "CaseCalendar")]
    public sealed class CaseCalendar : ScriptableObject
    {
        [Header("날짜 순서")]
        [SerializeField] private CaseDay[] _days = new CaseDay[0];

        internal CaseDay Today => _days[0];
    }
}

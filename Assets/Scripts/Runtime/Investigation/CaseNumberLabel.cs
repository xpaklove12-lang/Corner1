using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>화면에 적힌 사건 번호를 지금 맡은 날의 번호로 채운다.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class CaseNumberLabel : MonoBehaviour
    {
        [Header("사건 번호")]
        [SerializeField] private CaseCalendar _calendar;
        [Tooltip("표시할 글. {0}에 사건 번호가 들어간다")]
        [SerializeField] private string _format = "{0}";

        void Awake()
        {
            GetComponent<TMP_Text>().text = string.Format(_format, _calendar.Today.Number);
        }
    }
}

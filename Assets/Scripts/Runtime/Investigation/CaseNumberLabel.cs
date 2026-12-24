using UnityEngine.Localization;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>화면에 적힌 사건 번호를 지금 보는 사건의 번호로 채우고 선택한 언어로 표시한다.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class CaseNumberLabel : MonoBehaviour
    {
        [Header("사건 번호")]
        [SerializeField] private CaseCalendar _calendar;
        [Tooltip("Game 표의 문구. {0}에 사건 번호가 들어간다")]
        [SerializeField] private LocalizedString _key;

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            _calendar.CaseChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
            _calendar.CaseChanged -= Refresh;
        }

        /// <summary>_key의 문구를 현재 언어로 읽고 지금 보는 사건의 번호를 넣어 라벨의 글을 바꾼다.</summary>
        private void Refresh() =>
            GetComponent<TMP_Text>().text = string.Format(_key.GetLocalizedString(), _calendar.Current.Number);
    }
}

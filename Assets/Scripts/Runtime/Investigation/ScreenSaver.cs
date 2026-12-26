using System;
using System.Globalization;

using UnityEngine;
using UnityEngine.Localization;

using TMPro;

namespace EyeMaze
{
    /// <summary>하루를 시작할 때 모니터를 덮는 화면 보호기. 날짜를 보여 주고, 깨우면 기다림 없이 바탕 화면을 드러낸다.</summary>
    public sealed class ScreenSaver : MonoBehaviour
    {
        [Header("날짜")]
        [SerializeField] private TMP_Text _date;
        [Tooltip("요일까지 나오는 언어별 날짜 서식")]
        [SerializeField] private LocalizedString _dateFormat = new LocalizedString("Investigation", "case.saver.date");

        /// <summary>화면 보호기를 깨워 바탕 화면이 드러났는지</summary>
        internal bool Woken { get; private set; }
        /// <summary>바탕 화면이 드러날 때 알린다.</summary>
        internal event Action WokenUp;

        /// <summary>사건 일시 day를 현재 언어의 날짜와 요일로 바꿔 화면에 적는다.</summary>
        internal void ShowDate(DateTime day)
        {
            _date.text = day.ToString(_dateFormat.GetLocalizedString(), CultureInfo.GetCultureInfo(Loc.Current));
        }

        /// <summary>화면 보호기를 바로 걷고 바탕 화면이 드러났다고 알린다. 입력값은 없으며 Woken을 참으로 바꾼다.</summary>
        internal void Wake()
        {
            Woken = true;
            gameObject.SetActive(false);
            WokenUp?.Invoke();
        }
    }
}

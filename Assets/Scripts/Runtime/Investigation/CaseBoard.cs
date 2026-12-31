using UnityEngine;

namespace EyeMaze
{
    /// <summary>게시판에 오늘까지의 사건을 걸고 신원을 확인한 사람의 이름을 남긴다.</summary>
    public sealed class CaseBoard : MonoBehaviour
    {
        [Header("게시판")]
        [SerializeField] private CaseCalendar _calendar;
        [Tooltip("날짜 순으로 놓는다. 같은 날의 다른 피해자는 첫 피해자 바로 다음 칸을 쓴다.")]
        [SerializeField] private CaseNameCard[] _cards;
        [SerializeField] private Light[] _lamps;

        void Start()
        {
            int slot = 0;
            foreach (CaseDay day in _calendar.DaysSoFar)
            {
                bool past = day != _calendar.Today;
                _cards[slot++].Show(day, past);
                foreach (CaseDay other in day.Others) _cards[slot++].Show(other, past);
            }
            for (; slot < _cards.Length; slot++) _cards[slot].gameObject.SetActive(false);
        }

        /// <summary>신원을 확인한 사건 day의 카드에 이름과 확인 도장을 표시한다.</summary>
        internal void Record(CaseDay day)
        {
            foreach (CaseNameCard card in _cards)
            {
                if (card.Subject != day) continue;
                card.Show(day, true);
                return;
            }
        }

        /// <summary>종결 기록을 고친 뒤 걸려 있는 카드에서 잘못 적힌 글을 고친다.</summary>
        internal void Correct()
        {
            foreach (CaseNameCard card in _cards)
                if (card.Subject != null) card.Correct();
        }

        /// <summary>하루가 끝나면 게시판과 책상을 비추는 스탠드의 불을 끈다. 다음 날에는 씬에 저장한 조명이 켜진다.</summary>
        internal void LightsOut()
        {
            foreach (Light lamp in _lamps) lamp.enabled = false;
        }
    }
}

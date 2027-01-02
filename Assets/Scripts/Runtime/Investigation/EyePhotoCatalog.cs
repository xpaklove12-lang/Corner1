using System.Collections.Generic;
using System.Linq;

namespace EyeMaze
{
    /// <summary>분석과 경찰 검색, 주요 단서에서 같은 순서로 쓰는 수사 사진 목록.</summary>
    internal static class EyePhotoCatalog
    {
        /// <summary>눈 사진 한 장과 그 사진이 나온 눈</summary>
        internal readonly struct Entry
        {
            /// <summary>사진이 나온 사건</summary>
            internal CaseDay Day { get; }
            internal CaseDay.Shot Shot { get; }
            /// <summary>그 눈에서 1부터 센 사진의 순서</summary>
            internal int Number { get; }
            /// <summary>그 눈이 몇 번째로 받은 눈인지</summary>
            internal int Eye { get; }
            internal int DayNumber { get; }
            internal bool MultipleEyes { get; }

            /// <summary>dayNumber일차 사건 day의 눈 번호 eye와 사진 순서 number, 사진 shot, 같은 날 여러 눈을 받는지 multipleEyes를 담는다.</summary>
            internal Entry(CaseDay day, CaseDay.Shot shot, int number, int eye, int dayNumber, bool multipleEyes)
            {
                Day = day;
                Shot = shot;
                Number = number;
                Eye = eye;
                DayNumber = dayNumber;
                MultipleEyes = multipleEyes;
            }
        }

        /// <summary>오늘까지의 사건 days에서 눈마다 사진을 받는 순서대로 모아 반환한다. cluesOnly가 켜져 있으면 까마귀가 찍힌 사진만 담는다.</summary>
        internal static Entry[] Collect(IEnumerable<CaseDay> days, bool cluesOnly)
        {
            List<Entry> entries = new List<Entry>();
            int eye = 0;
            int dayNumber = 0;
            foreach (CaseDay first in days)
            {
                dayNumber++;
                foreach (CaseDay day in first.Others.Prepend(first))
                {
                    eye++;
                    int number = 0;
                    foreach (CaseDay.Shot shot in day.Frames.SelectMany(frame => frame.Photos).Take(day.PhotoTotal))
                    {
                        number++;
                        if (!cluesOnly || shot.ShowsCrow) entries.Add(new Entry(day, shot, number, eye, dayNumber, first.Others.Length > 0));
                    }
                }
            }
            return entries.ToArray();
        }
    }
}

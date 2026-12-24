using System;
using System.Globalization;

namespace EyeMaze
{
    /// <summary>게임과 대사 편집기에서 같은 사건 일시를 언어별로 표시한다.</summary>
    public readonly struct CaseTime
    {
        public const string DATE_TOKEN = "[date]";
        public const string TIME_TOKEN = "[time]";

        public string Date { get; }
        public string Clock { get; }

        /// <summary>사건 일시 value를 언어 locale의 날짜와 시각 서식으로 표시하고 잘못된 서식에는 해당 문화권의 짧은 표기를 쓴다.</summary>
        public CaseTime(DateTime value, string locale, string dateFormat, string clockFormat)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(locale);
            Date = value.ToString(IsValid(dateFormat, false) ? dateFormat : "d", culture);
            Clock = value.ToString(IsValid(clockFormat, true) ? clockFormat : "t", culture);
        }

        /// <summary>clock에 따라 서식 pattern에 시와 분 또는 연월일이 들어 있고 날짜로 출력할 수 있는지 반환한다.</summary>
        public static bool IsValid(string pattern, bool clock)
        {
            if (string.IsNullOrWhiteSpace(pattern) || pattern.IndexOfAny(new[] { '\n', '\r', '{', '}', '[', ']' }) >= 0) return false;
            if (pattern.Length == 1) return clock ? pattern == "t" || pattern == "T" : pattern == "d" || pattern == "D";
            try
            {
                DateTime sample = new DateTime(2002, 1, 11, 9, 0, 0);
                string text = sample.ToString(pattern, CultureInfo.InvariantCulture);
                if (clock)
                    return text != sample.AddHours(1).ToString(pattern, CultureInfo.InvariantCulture) &&
                           text != sample.AddMinutes(1).ToString(pattern, CultureInfo.InvariantCulture);
                return text != sample.AddYears(1).ToString(pattern, CultureInfo.InvariantCulture) &&
                       text != sample.AddMonths(1).ToString(pattern, CultureInfo.InvariantCulture) &&
                       text != sample.AddDays(1).ToString(pattern, CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>문구 text에서 날짜와 시각 표시만 현재 사건의 표기로 바꿔 다른 서식 인자가 보존된 글을 반환한다.</summary>
        public string Expand(string text) => text.Replace(DATE_TOKEN, Date).Replace(TIME_TOKEN, Clock);
    }
}

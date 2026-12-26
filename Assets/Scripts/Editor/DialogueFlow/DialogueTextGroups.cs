using System;
using System.Text.RegularExpressions;

namespace EyeMaze
{
    /// <summary>
    /// 화면 글의 이름으로 목록의 큰 묶음과 작은 묶음을 정한다.
    /// </summary>
    public static class DialogueTextGroups
    {
        private const string COMMON = "1일차와 공용";
        private const string OUTSIDE = "수사실 밖";
        private const int ORDER_SPAN = 100;
        private const int OUTSIDE_ORDER = int.MaxValue / ORDER_SPAN - 1;

        private static readonly Regex DAY = new Regex(@"^day(\d{1,4})\.");
        private static readonly Regex CASE_TEXT = new Regex(@"^(case[._]|caseclue\.)");

        // 위에서부터 처음 맞는 묶음에 넣는다. 마지막 줄은 모든 글에 맞는다.
        private static readonly (string Name, Regex Pattern)[] CASE_GROUPS =
        {
            ("사진 조사 글과 마음의 소리", new Regex(@"^(case_|caseclue\.)")),
            ("후보 시설과 지도 범위", new Regex(@"^case\.(candidate|range|point)\d")),
            ("검안 정보와 신원 확인", new Regex(@"^case\.(autopsy|identity)(\.|$)")),
            ("소지품", new Regex(@"^case\.belonging")),
            ("실종자", new Regex(@"^case\.person\d")),
            ("명단의 값", new Regex(@"^case\.roster\.")),
            ("인계와 동료 대화", new Regex(@"^case\.(brief|field|lab)(\.|$)")),
            ("출동 대화", new Regex(@"^case\.operation\.")),
            ("그 밖의 수사실 글", new Regex("")),
        };

        private static readonly (string Name, Regex Pattern)[] OUTSIDE_GROUPS =
        {
            ("홀로그램", new Regex(@"^holo\.")),
            ("안내와 버튼 등", new Regex("")),
        };

        /// <summary>
        /// 글이 들어갈 묶음을 정한다.
        /// id(글의 이름)를 사용하며, 큰 묶음과 작은 묶음의 이름, 목록에서의 차례를 반환한다. 차례가 같으면 같은 묶음이다.
        /// </summary>
        public static (string Big, string Small, int Order) Of(string id)
        {
            Match day = DAY.Match(id);
            if (day.Success)
            {
                int number = int.Parse(day.Groups[1].Value);
                return Find(CASE_GROUPS, id.Substring(day.Length), $"{number}일차", number + 1);
            }
            return CASE_TEXT.IsMatch(id) ? Find(CASE_GROUPS, id, COMMON, 0) : Find(OUTSIDE_GROUPS, id, OUTSIDE, OUTSIDE_ORDER);
        }

        /// <summary>
        /// 작은 묶음 가운데 이름이 처음 맞는 것을 찾는다.
        /// groups, id, big(큰 묶음 이름), bigOrder(큰 묶음의 차례)를 사용하며, 묶음 이름과 차례를 반환한다.
        /// </summary>
        private static (string Big, string Small, int Order) Find((string Name, Regex Pattern)[] groups, string id, string big, int bigOrder)
        {
            int k = Array.FindIndex(groups, g => g.Pattern.IsMatch(id));
            return (big, groups[k].Name, bigOrder * ORDER_SPAN + k);
        }
    }
}

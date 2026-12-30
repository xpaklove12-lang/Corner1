using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using UnityEditor;

namespace EyeMaze
{
    /// <summary>
    /// 글의 키와 번역 표, 사건 자료의 참조로 목록의 일차와 용도 묶음을 정한다.
    /// </summary>
    internal sealed class DialogueTextGroups
    {
        internal const int COMMON = 0;
        private const int CLUE = 0;
        private const int PLACE = 1;
        private const int PERSON = 2;
        private const int TALK = 3;
        private const int WANTED = 4;
        private const int OTHER = 5;
        private const int ORDER_SPAN = 100;
        private const int OUTSIDE_ORDER = int.MaxValue / ORDER_SPAN - 1;

        /// <summary>여러 묶음을 합친 큰 용도의 이름. 순서는 묶음에 적은 용도 번호와 같다.</summary>
        internal static readonly string[] Uses = { "단서", "시설과 지도", "실종자 명단", "대화", "수배", "그 밖" };

        private static readonly Regex DAY = new Regex(@"^day(\d{1,4})\.");
        private static readonly Regex DAY_TABLE = new Regex(@"^Case(\d{1,4})$");
        private static readonly Regex CASE_TEXT = new Regex(@"^(case[._]|caseclue\.)");

        // 위에서부터 처음 맞는 묶음에 넣는다. 마지막 줄은 모든 글에 맞는다.
        private static readonly (string Name, int Use, Regex Pattern)[] CASE_GROUPS =
        {
            ("사진 조사 글과 마음의 소리", CLUE, new Regex(@"^(case_|caseclue\.)")),
            ("눈 안의 붉은 글", CLUE, new Regex(@"^case\.red(\.|$)")),
            ("사진 판독 보고서", CLUE, new Regex(@"^case\d+\.report\.")),
            ("후보 시설과 지도 범위", PLACE, new Regex(@"^case\.(candidate|range|point)\d")),
            ("검안 정보와 신원 확인", CLUE, new Regex(@"^case\.(autopsy|identity)(\.|$)")),
            ("소지품", CLUE, new Regex(@"^case\.belonging")),
            ("실종자", PERSON, new Regex(@"^case\.person\d")),
            ("근무지", PERSON, new Regex(@"^workplace\.")),
            ("명단의 값", PERSON, new Regex(@"^case\.roster\.")),
            ("인계와 동료 대화", TALK, new Regex(@"^case\.(brief|field|lab)(\.|$)")),
            ("출동 대화", TALK, new Regex(@"^case\.operation\.")),
            ("수배", WANTED, new Regex(@"^case\.wanted(\.|$)")),
            ("그 밖의 수사실 글", OTHER, new Regex("")),
        };

        private static readonly (string Name, int Use, Regex Pattern)[] OUTSIDE_GROUPS =
        {
            ("홀로그램", OTHER, new Regex(@"^holo\.")),
            ("안내와 버튼 등", OTHER, new Regex("")),
        };

        private readonly Dictionary<long, HashSet<int>> _uses = new Dictionary<long, HashSet<int>>();
        private readonly Dictionary<long, (int Day, int Use, string Title, int Order)> _groups = new Dictionary<long, (int Day, int Use, string Title, int Order)>();

        /// <summary>
        /// 번역 표 tables의 모든 글을 묶음에 나눈다.
        /// 플레이 순서로 놓인 사건 days의 참조를 읽으며, 글마다 쓰는 일차와 묶음을 _uses와 _groups에 저장한다.
        /// </summary>
        internal DialogueTextGroups(DialogueTables tables, CaseDay[] days)
        {
            for (int i = 0; i < days.Length; i++)
            {
                foreach (CaseDay eye in days[i].Others.Prepend(days[i]))
                {
                    ReadUses(eye, i + 1);
                    ReadUses(eye.Identity, i + 1);
                    ReadUses(eye.Records, i + 1);
                }
            }
            foreach (var entry in tables.Entries)
                _groups[entry.Id] = Classify(entry.Id, entry.Key, tables.TableName(entry.Id));
        }

        /// <summary>글 id의 묶음 제목과 목록에서의 차례를 반환한다. 차례가 같으면 같은 묶음이다.</summary>
        internal (string Title, int Order) Of(long id) => (_groups[id].Title, _groups[id].Order);

        /// <summary>글 id의 원래 일차를 반환한다. 공용 글이면 COMMON이다.</summary>
        internal int DayOf(long id) => _groups[id].Day;

        /// <summary>글 id의 큰 용도를 Uses의 번호로 반환한다.</summary>
        internal int UseOf(long id) => _groups[id].Use;

        /// <summary>글 id가 일차 day의 글인지 반환한다. 다른 일차의 글이라도 그날 쓰면 포함하고, 공용 글은 day가 COMMON일 때만 포함한다.</summary>
        internal bool Belongs(long id, int day)
        {
            int home = _groups[id].Day;
            return home == day || (home != COMMON && _uses.TryGetValue(id, out var uses) && uses.Contains(day));
        }

        /// <summary>자료 asset이 참조하는 글 번호를 모두 찾아 일차 day에서 쓰는 글로 _uses에 더한다.</summary>
        private void ReadUses(UnityEngine.Object asset, int day)
        {
            using var data = new SerializedObject(asset);
            using var property = data.GetIterator();
            while (property.Next(property.propertyType != SerializedPropertyType.String))
            {
                if (property.name != "m_KeyId" || property.longValue == 0) continue;
                if (!_uses.TryGetValue(property.longValue, out var uses)) _uses[property.longValue] = uses = new HashSet<int>();
                uses.Add(day);
            }
        }

        /// <summary>글 번호 id와 키 key, 표 이름 table로 일차와 용도를 정해 묶음의 제목, 차례와 함께 반환한다.</summary>
        private (int Day, int Use, string Title, int Order) Classify(long id, string key, string table)
        {
            Match prefix = DAY.Match(key);
            Match owner = prefix.Success ? prefix : DAY_TABLE.Match(table);
            int day = COMMON;
            if (owner.Success) day = int.Parse(owner.Groups[1].Value);
            else if (_uses.TryGetValue(id, out var uses) && uses.Count == 1) day = uses.First();

            if (day == COMMON && !CASE_TEXT.IsMatch(key)) return Find(OUTSIDE_GROUPS, key, COMMON, "수사실 밖", OUTSIDE_ORDER);
            // 같은 날의 둘째 피해자 글도 첫 피해자와 같은 용도로 묶는다.
            string name = key.Substring(prefix.Length).Replace("partner.", "");
            return Find(CASE_GROUPS, name, day, day == COMMON ? "공용" : $"{day}일차", day);
        }

        /// <summary>
        /// 작은 묶음 가운데 이름이 처음 맞는 것을 찾는다.
        /// groups, name(글의 이름), day(일차), big(큰 묶음 이름), bigOrder(큰 묶음의 차례)를 사용하며, 일차와 큰 용도, 묶음 제목, 차례를 반환한다.
        /// </summary>
        private static (int Day, int Use, string Title, int Order) Find((string Name, int Use, Regex Pattern)[] groups, string name, int day, string big, int bigOrder)
        {
            int k = Array.FindIndex(groups, g => g.Pattern.IsMatch(name));
            return (day, groups[k].Use, big + "  /  " + groups[k].Name, bigOrder * ORDER_SPAN + k);
        }
    }
}

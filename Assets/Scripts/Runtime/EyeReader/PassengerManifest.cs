using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기에서 조회하는 탑승 명단. 사고가 난 곳에 있던 사람들의 이름과 기본 정보를 담고, 검색한 말에 맞는 사람을 찾는다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/탑승 명단", fileName = "PassengerManifest")]
    public class PassengerManifest : ScriptableObject
    {
        // 같은 말을 찾기 시작하는 자모 수. 글자 하나도 되기 전에는 엉뚱한 묶음까지 걸린다.
        private const int MIN_SAME_KEYS = 3;

        /// <summary>탑승자 한 사람의 정보</summary>
        [Serializable]
        public class Passenger
        {
            [Tooltip("이름. 기계눈의 주인으로 적을 때도 이 이름을 쓴다")]
            [SerializeField] private string _name;
            [Tooltip("나이")]
            [SerializeField, Min(0)] private int _age;
            [Tooltip("직업")]
            [SerializeField, SceneText] private string _job;
            [Tooltip("객실")]
            [SerializeField] private string _cabin;
            [Tooltip("특이 사항. 명단에서 사람을 눌러야 보이지만 검색에는 걸린다")]
            [SerializeField, SceneText] private string _note;

            public string Name => _name;
            public int Age => _age;
            public string Job => _job;
            public string Cabin => _cabin;
            public string Note => _note;
        }

        [Header("탑승자")]
        [Tooltip("위에서부터 명단에 나오는 순서다")]
        [SerializeField] private Passenger[] _passengers = new Passenger[0];

        [Header("검색")]
        [Tooltip("같은 말로 치는 낱말 묶음. 한 칸에 쉼표로 나눠 적는다. 예: 의사, 닥터")]
        [SerializeField, SceneText] private string[] _sameWords = new string[0];
        [Tooltip("나이로 검색할 때 맞춰 보는 글. {age}는 나이, {decade}는 나이대로 바뀐다")]
        [SerializeField, SceneText] private string _ageWords;

        public Passenger[] Passengers => _passengers;

        /// <summary>
        /// 검색한 말에 맞는 사람을 명단 순서대로 찾는다. 띄어 쓴 낱말이 모두 맞아야 하고, 빈 글이면 모두 찾는다.
        /// keys(자모 순서로 푼 검색한 말)를 사용하며, found를 비우고 맞는 사람의 번호로 채운다.
        /// </summary>
        public void Find(string keys, List<int> found)
        {
            found.Clear();
            string[] terms = keys.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            List<string>[] words = Array.ConvertAll(terms, SameWords);
            for (int i = 0; i < _passengers.Length; i++)
            {
                string[] fields = FieldsOf(_passengers[i]);
                if (Array.TrueForAll(words, same => Matches(fields, same))) found.Add(i);
            }
        }

        /// <summary>
        /// 그 낱말과 같은 말로 치는 낱말을 모두 모은다. 치는 도중에 목록이 비지 않도록 낱말의 앞부분만 쳐도 같은 말로 본다.
        /// term(자모 순서)과 _sameWords를 사용하며, 자기 자신을 포함한 낱말 목록을 반환한다.
        /// </summary>
        private List<string> SameWords(string term)
        {
            var same = new List<string> { term };
            if (term.Length < MIN_SAME_KEYS) return same;
            foreach (string group in _sameWords)
            {
                string[] words = Array.ConvertAll(Strings.Scene(group).Split(','), word => HangulKeys.ToKeys(word.Trim()));
                if (Array.Exists(words, word => word.StartsWith(term, StringComparison.Ordinal))) same.AddRange(words);
            }
            return same;
        }

        /// <summary>
        /// 그 사람의 정보 가운데 검색에 걸리는 글을 화면에 보이는 언어로 모은다.
        /// person과 _ageWords를 사용하며, 글 목록을 반환한다.
        /// </summary>
        private string[] FieldsOf(Passenger person)
        {
            string age = Strings.Fill(Strings.Scene(_ageWords), "age", person.Age.ToString());
            age = Strings.Fill(age, "decade", (person.Age / 10 * 10).ToString());
            return new[] { Strings.Name(person.Name), age, Strings.Scene(person.Job), person.Cabin, Strings.Scene(person.Note) };
        }

        /// <summary>
        /// 글 가운데 하나라도 낱말 하나에 맞는지 본다.
        /// fields(맞춰 볼 글)와 words(같은 말로 치는 낱말)를 사용하며, 맞으면 true를 반환한다.
        /// </summary>
        private static bool Matches(string[] fields, List<string> words)
        {
            foreach (string field in fields)
                for (int i = 0; i < field.Length; i++)
                {
                    // 글자 중간의 자모부터 맞으면 엉뚱한 사람이 걸리므로 글자가 시작하는 곳에서만 맞춘다.
                    string rest = HangulKeys.ToKeys(field.Substring(i));
                    if (words.Exists(word => rest.StartsWith(word, StringComparison.Ordinal))) return true;
                }
            return false;
        }
    }
}

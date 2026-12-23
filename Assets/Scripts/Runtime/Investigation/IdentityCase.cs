using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>눈 하나로 시작하는 사건의 정답 장소와 출동 횟수, 실종자 명단과 검색 항목.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/신원 확인 사건", fileName = "IdentityCase")]
    public sealed class IdentityCase : ScriptableObject
    {
        internal const int NONE = -1;
        internal const int CATEGORY_COUNT = 4;

        private enum Category { Job, Age, Hand, Feature }

        /// <summary>실종자 한 사람의 문구 key와 검색 항목별 값</summary>
        [Serializable]
        private sealed class Person
        {
            [Tooltip("이름 문구 key. 뒤에 .note를 붙인 key가 비고다")]
            [SerializeField] private string _key;
            [SerializeField, Min(1)] private int _age;
            [Tooltip("직업 값의 번호. 맨 위가 0이다")]
            [SerializeField, Min(0)] private int _job;
            [Tooltip("주 사용 손 값의 번호. 맨 위가 0이다")]
            [SerializeField, Min(0)] private int _hand;
            [Tooltip("신체 특징 값의 번호. 신고서에 없으면 -1이다")]
            [SerializeField, Min(NONE)] private int _feature = NONE;

            internal string Key => _key;
            internal int Age => _age;
            internal int Job => _job;
            internal int Hand => _hand;
            internal int Feature => _feature;
        }

        /// <summary>수색할 수 있는 시설 하나의 문구 key와 구역</summary>
        [Serializable]
        private sealed class Candidate
        {
            [Tooltip("시설 이름 문구 key. 뒤에 .record를 붙인 key가 시설 기록이다")]
            [SerializeField] private string _key;
            [Tooltip("관할도 구역. 예: B7")]
            [SerializeField] private string _block;

            internal string Key => _key;
            internal string Block => _block;
        }

        [Header("장소")]
        [Tooltip("시신이 있는 관할도 구역. 예: H6")]
        [SerializeField] private string _site;
        [Tooltip("시신이 없는 곳에 수사팀을 보낼 수 있는 횟수. 이만큼 틀리면 게임오버다")]
        [SerializeField, Min(1)] private int _attempts = 2;
        [Tooltip("사진을 모두 받으면 남는 시설. 위에서부터 1번이다")]
        [SerializeField] private Candidate[] _candidates = new Candidate[0];
        [Tooltip("사진을 한 장, 두 장 받았을 때 마지막 후보 말고도 남는 구역. 빈칸으로 나눠 적는다")]
        [SerializeField] private string[] _extraBlocks = new string[0];

        [Header("검색 항목")]
        [Tooltip("항목마다 고를 수 있는 값의 문구 key")]
        [SerializeField] private string[] _jobs = new string[0];
        [Tooltip("나이대 값의 문구 key. 첫 값이 아래 나이부터이고 열 살씩 올라가며 마지막 값은 그 위를 모두 포함한다")]
        [SerializeField] private string[] _ages = new string[0];
        [SerializeField, Min(0)] private int _youngest = 20;
        [SerializeField] private string[] _hands = new string[0];
        [SerializeField] private string[] _features = new string[0];
        [Tooltip("명단을 추리는 데 필요한 값의 수")]
        [SerializeField, Range(1, CATEGORY_COUNT)] private int _minimumPicks = 3;

        [Header("신원")]
        [Tooltip("위에서부터 결과에 나오는 순서다")]
        [SerializeField] private Person[] _people = new Person[0];
        [Tooltip("눈 주인의 번호. 명단의 맨 위가 0이다")]
        [SerializeField, Min(0)] private int _owner;
        [Tooltip("검안서를 받으면 적히는 시신의 특징 문구 key")]
        [SerializeField] private string[] _bodyFacts = new string[0];

        internal int Attempts => _attempts;
        internal int MinimumPicks => _minimumPicks;
        internal int PeopleCount => _people.Length;
        internal string[] BodyFacts => _bodyFacts;
        internal string Site => _site;

        /// <summary>후보 번호 candidate의 시설 이름 문구 key를 반환한다.</summary>
        internal string CandidateKey(int candidate) => _candidates[candidate].Key;

        /// <summary>후보 번호 candidate의 구역을 반환한다.</summary>
        internal string BlockOf(int candidate) => _candidates[candidate].Block;

        /// <summary>구역 block이 받은 사진 photos장과 맞으면 참을 반환한다. 사진을 모두 받았으면(final) 마지막 후보만 맞는다.</summary>
        internal bool Matches(string block, int photos, bool final)
        {
            foreach (Candidate candidate in _candidates)
                if (candidate.Block == block) return true;
            return !final && photos <= _extraBlocks.Length && Array.IndexOf(_extraBlocks[photos - 1].Split(' '), block) >= 0;
        }

        /// <summary>실종자 번호 person이 눈 주인이면 참을 반환한다.</summary>
        internal bool IsOwner(int person) => person == _owner;

        /// <summary>실종자 번호 person의 이름을 반환한다.</summary>
        internal string NameOf(int person) => Strings.Get(_people[person].Key);

        /// <summary>실종자 번호 person의 비고를 반환한다.</summary>
        internal string NoteOf(int person) => Strings.Get(_people[person].Key + ".note");

        /// <summary>실종자 번호 person의 이름, 나이, 직업을 명단 한 줄로 반환한다.</summary>
        internal string LineOf(int person) => string.Format(Strings.Get("case.identity.person"),
            NameOf(person), _people[person].Age, Strings.Get(_jobs[_people[person].Job]));

        /// <summary>검색 항목 번호 category에서 고를 수 있는 값의 문구 key를 반환한다.</summary>
        internal string[] Options(int category)
        {
            switch ((Category)category)
            {
                case Category.Job: return _jobs;
                case Category.Age: return _ages;
                case Category.Hand: return _hands;
                default: return _features;
            }
        }

        /// <summary>실종자 번호 person이 항목별로 고른 값 picks에 모두 맞으면 참을 반환한다. 비운 항목은 보지 않는다.</summary>
        internal bool Matches(int person, int[] picks)
        {
            for (int i = 0; i < picks.Length; i++)
                if (picks[i] != NONE && picks[i] != ValueOf(_people[person], (Category)i)) return false;
            return true;
        }

        /// <summary>실종자 person이 항목 category에서 어느 값에 속하는지 번호로 반환한다. 적히지 않았으면 음수다.</summary>
        private int ValueOf(Person person, Category category)
        {
            switch (category)
            {
                case Category.Job: return person.Job;
                case Category.Age: return Mathf.Clamp((person.Age - _youngest) / 10, 0, _ages.Length - 1);
                case Category.Hand: return person.Hand;
                default: return person.Feature;
            }
        }
    }
}

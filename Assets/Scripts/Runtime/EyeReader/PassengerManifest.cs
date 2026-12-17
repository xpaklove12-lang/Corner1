using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기에서 조회하는 탑승 명단. 사고가 난 곳에 있던 사람들의 이름과 기본 정보를 담는다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/탑승 명단", fileName = "PassengerManifest")]
    public class PassengerManifest : ScriptableObject
    {
        // 기계눈으로 바꾸는 나이. 나이대는 이 나이부터 열 살씩 나눈다.
        private const int FIRST_AGE = 20;
        private const int AGE_BAND = 10;
        private const int NONE = -1;

        /// <summary>명단을 검색하는 카테고리. 명단의 카테고리 칸도 이 순서다</summary>
        public enum CategoryKind { Job, AgeBand, Origin, Hand, Body, Companion, Purpose }
        public enum OriginKind { Earth, Moon, Mars, Station }
        public enum HandKind { Left, Right }
        public enum BodyKind { Scar, Tattoo, Prosthetic, None }
        public enum CompanionKind { None, Spouse, Child, Parent }
        public enum PurposeKind { Work, Migration, Travel, Return }

        /// <summary>검색 카테고리 하나의 이름과 고를 수 있는 값</summary>
        [Serializable]
        public class Category
        {
            [Tooltip("카테고리 이름")]
            [SerializeField, SceneText] private string _label;
            [Tooltip("고를 수 있는 값. 직업은 사람마다 적은 직업과 똑같이 적고, 나이대는 20대부터 열 살씩, 나머지는 사람의 항목에 나오는 순서대로 적는다")]
            [SerializeField, SceneText] private string[] _options = new string[0];

            public string Label => _label;
            public string[] Options => _options;
        }

        /// <summary>카테고리 하나에서 고른 값</summary>
        [Serializable]
        public class Pick
        {
            [SerializeField] private CategoryKind _category;
            [Tooltip("명단의 카테고리에 적은 값의 번호. 맨 위가 0이다")]
            [SerializeField, Min(0)] private int _option;

            public int Category => (int)_category;
            public int Option => _option;
        }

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
            [Tooltip("출신지")]
            [SerializeField] private OriginKind _origin;
            [Tooltip("주로 쓰는 손")]
            [SerializeField] private HandKind _hand;
            [Tooltip("몸의 특징")]
            [SerializeField] private BodyKind _body;
            [Tooltip("함께 탄 사람")]
            [SerializeField] private CompanionKind _companion;
            [Tooltip("탑승 목적")]
            [SerializeField] private PurposeKind _purpose;
            [Tooltip("비고. 검색 조건이 아니며, 명단에서 사람을 눌러야 보인다")]
            [SerializeField, SceneText] private string _note;

            public string Name => _name;
            public int Age => _age;
            public string Job => _job;
            public string Cabin => _cabin;
            public OriginKind Origin => _origin;
            public HandKind Hand => _hand;
            public BodyKind Body => _body;
            public CompanionKind Companion => _companion;
            public PurposeKind Purpose => _purpose;
            public string Note => _note;
        }

        [Header("검색 카테고리")]
        [Tooltip("직업, 나이대, 출신지, 주로 쓰는 손, 몸의 특징, 동승자, 탑승 목적 순서로 둔다")]
        [SerializeField] private Category[] _categories = new Category[0];

        [Header("탑승자")]
        [Tooltip("명단에 오른 전체 인원. 단서를 넣기 전의 사람 수로 보이며, 아래에 적은 사람보다 많아도 된다")]
        [SerializeField, Min(1)] private int _totalCount = 2432;
        [Tooltip("위에서부터 명단에 나오는 순서다")]
        [SerializeField] private Passenger[] _passengers = new Passenger[0];

        /// <summary>명단에 오른 전체 인원. 아래에 적지 않은 사람까지 센다</summary>
        public int TotalCount => _totalCount;
        public Passenger[] Passengers => _passengers;
        /// <summary>검색 카테고리들. CategoryKind의 순서다</summary>
        public Category[] Categories => _categories;

        /// <summary>
        /// 그 사람이 고른 값에 모두 맞는지 본다. 비워 둔 카테고리는 보지 않는다.
        /// passenger와 picks(카테고리마다 고른 값 번호, 비웠으면 -1)를 사용하며, 모두 맞으면 true를 반환한다.
        /// </summary>
        public bool Matches(Passenger passenger, int[] picks)
        {
            for (int i = 0; i < picks.Length; i++)
                if (picks[i] != NONE && picks[i] != OptionOf(passenger, (CategoryKind)i)) return false;
            return true;
        }

        /// <summary>
        /// 그 사람이 카테고리의 어느 값에 속하는지 구한다.
        /// passenger와 category를 사용하며, 값 번호(어디에도 속하지 않으면 -1)를 반환한다.
        /// </summary>
        private int OptionOf(Passenger passenger, CategoryKind category)
        {
            string[] options = _categories[(int)category].Options;
            switch (category)
            {
                case CategoryKind.Job: return Array.IndexOf(options, passenger.Job);
                case CategoryKind.AgeBand: return passenger.Age < FIRST_AGE ? NONE : Mathf.Min((passenger.Age - FIRST_AGE) / AGE_BAND, options.Length - 1);
                case CategoryKind.Origin: return (int)passenger.Origin;
                case CategoryKind.Hand: return (int)passenger.Hand;
                case CategoryKind.Body: return (int)passenger.Body;
                case CategoryKind.Companion: return (int)passenger.Companion;
                default: return (int)passenger.Purpose;
            }
        }
    }
}

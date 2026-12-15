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
            [Tooltip("특이 사항. 명단에서 사람을 눌러야 보인다")]
            [SerializeField, SceneText] private string _note;

            public string Name => _name;
            public int Age => _age;
            public string Job => _job;
            public string Cabin => _cabin;
            public string Note => _note;
        }

        [Header("탑승자")]
        [Tooltip("명단에 오른 전체 인원. 단서를 넣기 전의 사람 수로 보이며, 아래에 적은 사람보다 많아도 된다")]
        [SerializeField, Min(1)] private int _totalCount = 2432;
        [Tooltip("위에서부터 명단에 나오는 순서다")]
        [SerializeField] private Passenger[] _passengers = new Passenger[0];

        /// <summary>명단에 오른 전체 인원. 아래에 적지 않은 사람까지 센다</summary>
        public int TotalCount => _totalCount;
        public Passenger[] Passengers => _passengers;
    }
}

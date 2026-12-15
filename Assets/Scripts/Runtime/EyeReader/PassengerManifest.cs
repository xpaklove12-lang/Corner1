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

            public string Name => _name;
            public int Age => _age;
            public string Job => _job;
            public string Cabin => _cabin;
        }

        [Header("탑승자")]
        [Tooltip("위에서부터 명단에 나오는 순서다")]
        [SerializeField] private Passenger[] _passengers = new Passenger[0];

        public Passenger[] Passengers => _passengers;
    }
}

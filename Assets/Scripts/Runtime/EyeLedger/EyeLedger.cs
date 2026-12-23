using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 사고에서 발견한 기계눈 전체의 기록부. 눈마다 고정 ID, 주인, 알아낸 것을 정리한 글, 사연 요약 글, 어떤 조각이 주인의 어떤 정보를 드러내는지를 담는다.
    /// 기록부의 칸 번호는 이 목록의 순서다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/발견한 눈 기록부", fileName = "EyeLedger")]
    public class EyeLedger : ScriptableObject
    {
        /// <summary>기록 칸에 적는 주인의 기본 정보 항목. 기록 칸에도 이 순서로 보인다</summary>
        public enum Field { Age, Job, Body, Reporter }

        /// <summary>조각 하나가 드러내는 기본 정보 항목</summary>
        [Serializable]
        public class Reveal
        {
            [Tooltip("이 조각을 얻으면 항목이 드러난다. 기계눈 칸의 조각 플래그와 똑같이 적는다")]
            [SerializeField] private string _fragment;
            [Tooltip("드러나는 기본 정보 항목")]
            [SerializeField] private Field _field;

            public string Fragment => _fragment;
            public Field Field => _field;
        }

        /// <summary>발견한 눈 하나의 기록</summary>
        [Serializable]
        public class Entry
        {
            [Tooltip("씬과 상관없는 눈의 ID. 기계눈 칸의 기록부 ID와 똑같이 적는다. 아직 판독기에 놓이지 않는 눈은 비워 둔다")]
            [SerializeField] private string _id;
            [Tooltip("주인 이름. 실종자 명단의 원래 이름과 같으면 명단의 기본 정보를 쓴다")]
            [SerializeField] private string _owner;
            [Tooltip("전임 수사관이 이미 끝낸 사건인지. 켜면 처음부터 이름, 기본 정보, 시신이 발견된 곳, 사연이 모두 보인다")]
            [SerializeField] private bool _closed;
            [Tooltip("주인이 실종자 명단에 없을 때의 나이. 0이면 기록이 없다고 나온다")]
            [SerializeField, Min(0)] private int _age;
            [Tooltip("시신이 발견된 곳. 시신을 조사했거나 이름을 맞힌 뒤 보이고, 비우면 칸에 나오지 않는다")]
            [SerializeField, SceneText] private string _place;
            [Tooltip("시신에서 알아낸 것. 한 칸이 한 줄이고, 시신을 조사한 뒤 보인다. 비우면 칸에 나오지 않는다")]
            [SerializeField, SceneText] private string[] _bodyFindings = new string[0];
            [Tooltip("눈에 다녀온 뒤 보이는, 알아낸 것을 정리한 글. 위의 기본 정보 칸에 있는 직업이나 신체 특징은 되풀이하지 않는다. 비우면 얻은 조각의 이름을 보인다")]
            [SerializeField, SceneText(3)] private string _findings;
            [Tooltip("이름을 맞힌 뒤 보이는 사연 요약 글")]
            [SerializeField, SceneText(3)] private string _story;
            [Tooltip("주인이 실종자 명단에 없을 때, 눈에서 알아내 이름을 맞힌 뒤 채우는 기본 정보. 적지 않은 항목은 기록이 없다고 나온다")]
            [SerializeField] private PassengerManifest.Pick[] _known = new PassengerManifest.Pick[0];
            [Tooltip("조각을 얻을 때 먼저 드러나는 기본 정보. 적지 않은 항목은 이름을 맞힐 때 채워진다")]
            [SerializeField] private Reveal[] _reveals = new Reveal[0];

            public string Id => _id;
            public string Owner => _owner;
            public bool Closed => _closed;
            public int Age => _age;
            public string Place => _place;
            public string[] BodyFindings => _bodyFindings;
            public string Findings => _findings;
            public string Story => _story;
            public PassengerManifest.Pick[] Known => _known;
            public Reveal[] Reveals => _reveals;
        }

        [Header("연결")]
        [Tooltip("주인의 기본 정보를 찾는 실종자 명단")]
        [SerializeField] private PassengerManifest _manifest;

        [Header("담당")]
        [Tooltip("전임 수사관의 이름. 전임 수사관이 끝낸 사건의 담당으로 나오고, 누르면 판독기 이름 라벨에 적힌다. 눈의 주인이면 눈 자리에 적은 이름과 같아야 한다")]
        [SerializeField] private string _investigator;

        [Header("눈")]
        [Tooltip("발견한 눈 전체. 위에서부터 1번이다")]
        [SerializeField] private Entry[] _entries = new Entry[0];

        public PassengerManifest Manifest => _manifest;
        public string Investigator => _investigator;
        public Entry[] Entries => _entries;

        /// <summary>
        /// 기록부 ID로 눈 번호를 찾는다.
        /// id를 사용하며, 눈 번호(없으면 -1)를 반환한다.
        /// </summary>
        public int IndexOf(string id) => string.IsNullOrEmpty(id) ? -1 : System.Array.FindIndex(_entries, entry => entry.Id == id);

        /// <summary>
        /// 주인 이름으로 실종자 명단의 사람을 찾는다.
        /// entry를 사용하며, 명단의 사람(없으면 null)을 반환한다.
        /// </summary>
        public PassengerManifest.Passenger PassengerOf(Entry entry)
        {
            if (string.IsNullOrEmpty(entry.Owner)) return null;
            foreach (PassengerManifest.Passenger passenger in _manifest.Passengers)
                if (passenger.Name == entry.Owner) return passenger;
            return null;
        }
    }
}

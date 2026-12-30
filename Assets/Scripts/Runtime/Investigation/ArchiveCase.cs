using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>경찰 자료 검색에서 찾는 사람과 앞뒤로 주고받는 말을 담는다. 맞는 수배자가 없는 날의 수배 전단 자료에 연결한다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/경찰 자료 검색", fileName = "ArchiveCase")]
    public sealed class ArchiveCase : ScriptableObject
    {
        [Header("검색을 알려 주는 대화")]
        [Tooltip("맞는 수배자가 없다고 나온 뒤 오세림과 주고받는 말")]
        [SerializeField] private CaseDay.Exchange[] _callTalk = new CaseDay.Exchange[0];
        [Tooltip("답장을 모두 보낸 뒤 오는 오세림의 마지막 말. 이 말 뒤에 검색을 쓸 수 있다")]
        [SerializeField] private LocalizedString _callLine = new LocalizedString();

        [Header("사진에서 고르는 사람")]
        [Tooltip("단체 사진의 왼쪽부터 센 정답의 순서. 1부터 센다")]
        [SerializeField, Min(1)] private int _answer = 1;
        [Tooltip("틀린 사람을 이만큼 확정하면 수사에서 제외된다")]
        [SerializeField, Min(1)] private int _chances = 2;
        [Tooltip("틀린 사람을 확정했지만 기회가 남았을 때 오세림의 말")]
        [SerializeField] private LocalizedString _wrong = new LocalizedString();
        [Tooltip("틀린 사람을 확정해 기회가 다 떨어졌을 때 오세림의 말")]
        [SerializeField] private LocalizedString _removed = new LocalizedString();

        [Header("맞는 사람을 찾은 뒤의 대화")]
        [SerializeField] private CaseDay.Exchange[] _foundTalk = new CaseDay.Exchange[0];
        [SerializeField] private LocalizedString _foundLine = new LocalizedString();
        [Tooltip("이어서 오는 강연수의 말. 답장은 할 수 없고, 다 읽으면 하루를 마친다")]
        [SerializeField] private LocalizedString _lastLine = new LocalizedString();

        internal CaseDay.Exchange[] CallTalk => _callTalk;
        internal LocalizedString CallLine => _callLine;
        internal int Chances => _chances;
        internal LocalizedString WrongReply => _wrong;
        internal LocalizedString RemovedReply => _removed;
        internal CaseDay.Exchange[] FoundTalk => _foundTalk;
        internal LocalizedString FoundLine => _foundLine;
        internal LocalizedString LastLine => _lastLine;

        /// <summary>단체 사진의 왼쪽부터 센 번호 person(0부터)이 찾는 사람이면 참을 반환한다.</summary>
        internal bool Matches(int person) => person == _answer - 1;
    }
}

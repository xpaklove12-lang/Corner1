using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>눈 주인을 살아 있는 채로 찾는 마지막 날의 자료. 신원을 확정하는 대신 주고받는 말과, 종결 기록을 고친 뒤의 말을 담는다. 그날의 사건 자료에 연결한다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/종결 기록", fileName = "ClosingCase")]
    public sealed class ClosingCase : ScriptableObject
    {
        [Header("파견 (한서진)")]
        [Tooltip("출동을 물을 때의 말. {0}에 시설 이름이 들어간다")]
        [SerializeField] private LocalizedString _standby = new LocalizedString();
        [Tooltip("출동을 부탁하는 내 답장")]
        [SerializeField] private LocalizedString _order = new LocalizedString();
        [Tooltip("눈 주인을 찾았다는 보고에 대한 내 답장. 이 답장 뒤에 소지품이 온다")]
        [SerializeField] private LocalizedString _foundReply = new LocalizedString();
        [Tooltip("눈 주인을 찾은 뒤 지도에 적는 글. {0}에 시설 이름이 들어간다")]
        [SerializeField] private LocalizedString _foundNote = new LocalizedString();
        [Tooltip("다른 곳을 찾았지만 기회가 남았을 때의 말")]
        [SerializeField] private LocalizedString _empty = new LocalizedString();
        [Tooltip("다른 곳을 찾아 기회가 다 떨어졌을 때의 말")]
        [SerializeField] private LocalizedString _removed = new LocalizedString();

        [Header("눈 주인의 말 (한서진이 옮긴다)")]
        [SerializeField] private CaseDay.Exchange[] _ownerTalk = new CaseDay.Exchange[0];
        [SerializeField] private LocalizedString _ownerLine = new LocalizedString();

        [Header("오세림의 고백")]
        [SerializeField] private CaseDay.Exchange[] _confession = new CaseDay.Exchange[0];
        [Tooltip("답장을 모두 보낸 뒤 오는 마지막 말. 이 말 뒤에 종결 기록이 온다")]
        [SerializeField] private LocalizedString _confessionLine = new LocalizedString();

        [Header("종결 기록을 저장한 뒤 (한서진)")]
        [Tooltip("답장은 할 수 없고, 다 읽으면 하루를 마친다")]
        [SerializeField] private LocalizedString _lastLine = new LocalizedString();

        internal LocalizedString Standby => _standby;
        internal LocalizedString Order => _order;
        internal LocalizedString FoundReply => _foundReply;
        internal LocalizedString FoundNote => _foundNote;
        internal LocalizedString Empty => _empty;
        internal LocalizedString Removed => _removed;
        internal CaseDay.Exchange[] OwnerTalk => _ownerTalk;
        internal LocalizedString OwnerLine => _ownerLine;
        internal CaseDay.Exchange[] Confession => _confession;
        internal LocalizedString ConfessionLine => _confessionLine;
        internal LocalizedString LastLine => _lastLine;
    }
}

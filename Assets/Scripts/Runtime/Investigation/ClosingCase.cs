using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>눈 주인을 살아 있는 채로 찾는 마지막 날의 자료. 신원을 확정하는 대신 주고받는 말과, 종결 기록을 고친 뒤의 말을 담는다. 그날의 사건 자료에 연결한다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/종결 기록", fileName = "ClosingCase")]
    public sealed class ClosingCase : ScriptableObject
    {
        [Header("눈 주인을 만났다는 연락 (한서진)")]
        [Tooltip("마지막 기사를 본 뒤 주고받는 말. 답장을 모두 보내면 소지품이 온다")]
        [SerializeField] private CaseDay.Exchange[] _meetTalk = new CaseDay.Exchange[0];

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

        internal CaseDay.Exchange[] MeetTalk => _meetTalk;
        internal CaseDay.Exchange[] OwnerTalk => _ownerTalk;
        internal LocalizedString OwnerLine => _ownerLine;
        internal CaseDay.Exchange[] Confession => _confession;
        internal LocalizedString ConfessionLine => _confessionLine;
        internal LocalizedString LastLine => _lastLine;
    }
}

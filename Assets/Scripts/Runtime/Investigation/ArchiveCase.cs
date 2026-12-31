using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>경찰 자료 검색에서 찾는 사람과 앞뒤로 주고받는 말을 담는다. 사건 자료의 경찰 자료 검색 칸에 연결한다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/경찰 자료 검색", fileName = "ArchiveCase")]
    public sealed class ArchiveCase : ScriptableObject
    {
        /// <summary>증거를 보내는 동안 오는 강연수의 말 하나</summary>
        [System.Serializable]
        internal sealed class PressLine
        {
            [Tooltip("사진을 이만큼 다 보내면 온다")]
            [SerializeField, Min(1)] private int _after = 1;
            [SerializeField] private LocalizedString _text = new LocalizedString();

            internal int After => _after;
            internal LocalizedString Text => _text;
        }

        [Header("검색에 앞선 대화 (강연수)")]
        [Tooltip("안구 기록을 모두 쓴 뒤 강연수와 주고받는 말. 오늘의 눈으로 기사를 찾는 날에는 쓰지 않는다")]
        [SerializeField] private CaseDay.Exchange[] _partnerTalk = new CaseDay.Exchange[0];
        [Tooltip("답장을 모두 보낸 뒤 오는 강연수의 마지막 말. 이어서 오세림이 연락한다")]
        [SerializeField] private LocalizedString _partnerLine = new LocalizedString();

        [Header("검색을 알려 주는 대화")]
        [Tooltip("검색을 쓰기 전에 오세림과 주고받는 말")]
        [SerializeField] private CaseDay.Exchange[] _callTalk = new CaseDay.Exchange[0];
        [Tooltip("답장을 모두 보낸 뒤 오는 오세림의 마지막 말. 이 말 뒤에 검색을 쓸 수 있다")]
        [SerializeField] private LocalizedString _callLine = new LocalizedString();

        [Header("오늘의 눈으로 찾는 기사")]
        [Tooltip("오늘 받은 눈 사진 가운데 기사를 찾아 주는 사진의 순서. 1부터 센다. 0이면 이제까지의 눈마다 까마귀가 찍힌 사진을 모두 넣고, 찾은 단체 사진에서 사람을 고른다")]
        [SerializeField, Min(0)] private int _photo;
        [Tooltip("찾은 뒤 기사 옆에 보일 얼굴의 자리. 왼쪽 아래가 0, 오른쪽 위가 1이다")]
        [SerializeField] private Vector2 _faceCenter = new Vector2(0.5f, 0.5f);
        [SerializeField, Range(1f, 8f)] private float _faceZoom = 1f;

        [Header("사진에서 고르는 사람")]
        [Tooltip("찾는 얼굴의 몽타주를 읽을 수배 전단 자료. 오늘의 눈으로 기사를 찾는 날에는 비운다")]
        [SerializeField] private WantedList _montage;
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

        [Header("증거를 제출하는 동안의 연락 (강연수)")]
        [Tooltip("보낸 사진 수에 맞춰 오는 말. 답장은 할 수 없다")]
        [SerializeField] private PressLine[] _pressLines = new PressLine[0];
        [Tooltip("노크할 때마다 차례로 보내는 말. 다 보내면 마지막 말을 되풀이한다")]
        [SerializeField] private LocalizedString[] _knockLines = new LocalizedString[0];
        [Tooltip("마지막 사진을 보내는 동안 거칠게 두드릴 때마다 차례로 보내는 말. 다 보내면 마지막 말을 되풀이한다")]
        [SerializeField] private LocalizedString[] _poundLines = new LocalizedString[0];

        [Header("강연수가 체포된 뒤의 대화 (한서진)")]
        [Tooltip("증거를 모두 제출하고 강연수의 이름이 흐려진 뒤 주고받는 말")]
        [SerializeField] private CaseDay.Exchange[] _arrestTalk = new CaseDay.Exchange[0];
        [Tooltip("답장을 모두 보낸 뒤 오는 마지막 말. 다 읽으면 하루를 마친다")]
        [SerializeField] private LocalizedString _arrestLine = new LocalizedString();

        internal CaseDay.Exchange[] PartnerTalk => _partnerTalk;
        internal LocalizedString PartnerLine => _partnerLine;
        /// <summary>찾는 얼굴의 몽타주가 적힌 수배 전단 자료</summary>
        internal WantedList Montage => _montage;
        internal CaseDay.Exchange[] CallTalk => _callTalk;
        internal LocalizedString CallLine => _callLine;
        internal int Chances => _chances;
        internal LocalizedString WrongReply => _wrong;
        internal LocalizedString RemovedReply => _removed;
        internal CaseDay.Exchange[] FoundTalk => _foundTalk;
        internal LocalizedString FoundLine => _foundLine;
        internal PressLine[] PressLines => _pressLines;
        internal LocalizedString[] KnockLines => _knockLines;
        internal LocalizedString[] PoundLines => _poundLines;
        internal CaseDay.Exchange[] ArrestTalk => _arrestTalk;
        internal LocalizedString ArrestLine => _arrestLine;
        /// <summary>오늘 받은 눈 사진 한 장만 넣어 기사를 찾는지. 이때는 기사에서 사람을 고르지 않는다</summary>
        internal bool OnePhoto => _photo > 0;
        /// <summary>찾은 얼굴을 보일 때 사진 재질에 넘기는 색. 빨강과 초록은 자리, 파랑은 보이는 범위다</summary>
        internal Color FaceView => new Color(_faceCenter.x, _faceCenter.y, 1f / _faceZoom, 1f);

        /// <summary>사진 shot이 찾는 사진이면 참을 반환한다. number는 그 눈에서 1부터 센 사진의 순서다.</summary>
        internal bool Accepts(CaseDay.Shot shot, int number) => OnePhoto ? number == _photo : shot.ShowsCrow;

        /// <summary>단체 사진의 왼쪽부터 센 번호 person(0부터)이 찾는 사람이면 참을 반환한다.</summary>
        internal bool Matches(int person) => person == _answer - 1;
    }
}

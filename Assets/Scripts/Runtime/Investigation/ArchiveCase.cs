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
            [Tooltip("사진을 이만큼 보냈을 때 온다. 0이면 보내기 시작할 때, 1.5이면 둘째 사진을 절반 보냈을 때다")]
            [SerializeField, Min(0f)] private float _after = 1f;
            [SerializeField] private LocalizedString _text = new LocalizedString();

            internal float After => _after;
            internal LocalizedString Text => _text;
        }

        /// <summary>눈 사진 한 장에서 찾는 물건이나 사람</summary>
        [System.Serializable]
        internal sealed class Subject
        {
            [Tooltip("오늘 받은 눈 사진의 순서. 1부터 센다")]
            [SerializeField, Min(1)] private int _photo = 1;
            [Tooltip("찾는 것의 이름")]
            [SerializeField] private LocalizedString _name = new LocalizedString();
            [Tooltip("찾는 것의 가운데 자리. 왼쪽 아래가 0, 오른쪽 위가 1이다")]
            [SerializeField] private Vector2 _center = new Vector2(0.5f, 0.5f);
            [SerializeField, Range(1f, 8f)] private float _zoom = 2f;
            [Tooltip("켜면 눈의 주인과 상관없는 기사만 실린 면이 나온다")]
            [SerializeField] private bool _unrelated;

            internal int Photo => _photo;
            internal LocalizedString Name => _name;
            internal bool Unrelated => _unrelated;
            /// <summary>찾는 것을 확대해 보일 때 사진 재질에 넘기는 색. 빨강과 초록은 자리, 파랑은 보이는 범위다</summary>
            internal Color View => new Color(_center.x, _center.y, 1f / _zoom, 1f);
        }

        [Header("검색에 앞선 대화 (강연수)")]
        [Tooltip("눈 주인의 이름을 밝힌 뒤 강연수와 주고받는 말. 오늘의 눈으로 기사를 찾는 날에는 쓰지 않는다")]
        [SerializeField] private CaseDay.Exchange[] _partnerTalk = new CaseDay.Exchange[0];
        [Tooltip("답장을 모두 보낸 뒤 증거가 있는지 묻는 강연수의 말. 이어서 한서진이 눈 주인의 검안 정보와 소지품을 보낸다")]
        [SerializeField] private LocalizedString _partnerLine = new LocalizedString();
        [Tooltip("소지품을 받은 뒤 강연수에게 반박하며 주고받는 말. 첫 연락을 비우면 바로 소지품을 기다린다")]
        [SerializeField] private CaseDay.Exchange[] _proofTalk = new CaseDay.Exchange[0];
        [Tooltip("반박을 모두 마친 뒤 오는 강연수의 마지막 말. 이어서 오세림이 연락한다")]
        [SerializeField] private LocalizedString _proofLine = new LocalizedString();

        [Header("검색을 알려 주는 대화")]
        [Tooltip("검색을 쓰기 전에 오세림과 주고받는 말")]
        [SerializeField] private CaseDay.Exchange[] _callTalk = new CaseDay.Exchange[0];
        [Tooltip("답장을 모두 보낸 뒤 오는 오세림의 마지막 말. 이 말 뒤에 검색을 쓸 수 있다")]
        [SerializeField] private LocalizedString _callLine = new LocalizedString();
        [Tooltip("까마귀의 단서를 다 모으지 못했을 때 이어서 오는 말. 비우면 오지 않는다")]
        [SerializeField] private LocalizedString _missingLine = new LocalizedString();

        [Tooltip("까마귀의 단서로 찾았는데 맞는 사람이 없을 때 처음 한 번 오는 말. 비우면 오지 않는다")]
        [SerializeField] private LocalizedString _noneLine = new LocalizedString();

        [Header("오늘의 눈으로 찾는 기사")]
        [Tooltip("오늘 받은 눈 사진 가운데 기사를 찾아 주는 사진의 순서. 1부터 센다. 0이면 까마귀 폴더의 단서로 찾고, 찾은 기사의 사진에서 단서와 같은 곳을 맞춘다")]
        [SerializeField, Min(0)] private int _photo;
        [Tooltip("켜면 까마귀 폴더의 몽타주 한 장만 넣는다. 맞는 사람이 없고, 결과가 나온 뒤 아래의 \"맞는 사람을 찾은 뒤의 대화\"로 잇는다. 위의 순서는 0으로 둔다")]
        [SerializeField] private bool _montageOnly;
        [Tooltip("찾은 뒤 기사 옆에 보일 얼굴의 자리. 왼쪽 아래가 0, 오른쪽 위가 1이다")]
        [SerializeField] private Vector2 _faceCenter = new Vector2(0.5f, 0.5f);
        [SerializeField, Range(1f, 8f)] private float _faceZoom = 1f;
        [Tooltip("사진마다 찾는 것. 채우면 위의 순서와 얼굴 자리 대신 이것을 쓰고, 여기에 없는 사진으로는 찾지 못한다")]
        [SerializeField] private Subject[] _subjects = new Subject[0];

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
        [Tooltip("답장을 모두 보낸 뒤 오는 마지막 말. 다 읽으면 안구 기록을 쓰고 하루를 마친다")]
        [SerializeField] private LocalizedString _arrestLine = new LocalizedString();

        internal CaseDay.Exchange[] PartnerTalk => _partnerTalk;
        internal LocalizedString PartnerLine => _partnerLine;
        internal CaseDay.Exchange[] ProofTalk => _proofTalk;
        internal LocalizedString ProofLine => _proofLine;
        internal CaseDay.Exchange[] CallTalk => _callTalk;
        internal LocalizedString CallLine => _callLine;
        internal LocalizedString MissingLine => _missingLine;
        internal LocalizedString NoneLine => _noneLine;
        internal CaseDay.Exchange[] FoundTalk => _foundTalk;
        internal LocalizedString FoundLine => _foundLine;
        internal PressLine[] PressLines => _pressLines;
        internal LocalizedString[] KnockLines => _knockLines;
        internal LocalizedString[] PoundLines => _poundLines;
        internal CaseDay.Exchange[] ArrestTalk => _arrestTalk;
        internal LocalizedString ArrestLine => _arrestLine;
        /// <summary>오늘 받은 눈 사진 한 장만 넣어 기사를 찾는지. 이때는 기사에서 사람을 고르지 않는다</summary>
        internal bool OnePhoto => _photo > 0;
        /// <summary>까마귀 폴더의 몽타주 한 장만 넣는지. 이때는 늘 맞는 사람이 없다</summary>
        internal bool MontageOnly => _montageOnly;
        /// <summary>찾은 얼굴을 보일 때 사진 재질에 넘기는 색. 빨강과 초록은 자리, 파랑은 보이는 범위다</summary>
        internal Color FaceView => new Color(_faceCenter.x, _faceCenter.y, 1f / _faceZoom, 1f);

        /// <summary>오늘 받은 number번째 사진으로 기사를 찾을 수 있으면 참을 반환한다. number는 1부터 센다.</summary>
        internal bool Accepts(int number) => _subjects.Length > 0 ? SubjectOf(number) != null : number == _photo;

        /// <summary>오늘 받은 number번째 사진에서 찾는 것을 반환한다. 정해 둔 것이 없으면 null이다.</summary>
        internal Subject SubjectOf(int number) => System.Array.Find(_subjects, subject => subject.Photo == number);
    }
}

using System;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>하루에 맡는 사건 하나의 답, 눈 퍼즐, 사진과 글을 묶는다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/하루 사건", fileName = "CaseDay")]
    public sealed class CaseDay : ScriptableObject
    {
        /// <summary>기억을 떠올릴 때 사진에서 차례로 보는 한 곳과 그곳을 보기까지의 눈 움직임</summary>
        [Serializable]
        internal sealed class Look
        {
            [Tooltip("사진에서 볼 곳의 중심. 왼쪽 아래가 0, 오른쪽 위가 1이다")]
            [SerializeField] private Vector2 _center = new Vector2(.5f, .5f);
            [Tooltip("원 안에 담는 범위. 가로로 긴 사진은 1이면 높이가 모두 보인다. 세로로 긴 사진은 사진 창의 모양에 맞춰 더 좁게 보이므로 1보다 크게 넣는다")]
            [SerializeField, Range(.1f, 1.5f)] private float _size = 1f;
            [Tooltip("0보다 크면 깜빡이지 않고, 앞서 보던 곳에서 이 시간(초) 동안 옮겨 간다. 아래의 눈 움직임은 쓰지 않는다")]
            [SerializeField, Min(0f)] private float _pullSeconds;
            [Tooltip("앞서 보던 곳에서 눈을 감는 시간(초). 첫 번째 곳에서는 쓰지 않는다")]
            [SerializeField, Min(0f)] private float _closeSeconds = .17f;
            [Tooltip("감은 채로 있는 시간(초). 첫 번째 곳에서는 쓰지 않는다")]
            [SerializeField, Min(0f)] private float _shutSeconds = .13f;
            [SerializeField, Min(.01f)] private float _openSeconds = .3f;
            [Tooltip("눈을 다 뜬 뒤 초점이 마저 잡히는 시간(초)")]
            [SerializeField, Min(0f)] private float _focusSeconds = .35f;
            [Tooltip("눈을 뜬 순간의 눈부심. 초점이 잡히는 동안 가라앉는다")]
            [SerializeField, Range(0f, 2f)] private float _glare = .35f;
            [Tooltip("또렷해진 뒤 머무는 시간(초). 마지막 곳에서는 글이 나오기까지의 시간이다")]
            [SerializeField, Min(0f)] private float _holdSeconds = .9f;

            internal Vector2 Center => _center;
            internal float Size => _size;
            internal float PullSeconds => _pullSeconds;
            internal float CloseSeconds => _closeSeconds;
            internal float ShutSeconds => _shutSeconds;
            internal float OpenSeconds => _openSeconds;
            internal float FocusSeconds => _focusSeconds;
            internal float Glare => _glare;
            internal float HoldSeconds => _holdSeconds;
        }

        /// <summary>판독으로 받는 사진 한 장과 보여 줄 자리</summary>
        [Serializable]
        internal sealed class Shot
        {
            [SerializeField] private LocalizedString _survey;
            [SerializeField] private LocalizedString _reportTitle;
            [SerializeField] private LocalizedString _reportBody;
            [SerializeField] private LocalizedString _range;
            [SerializeField] private Texture2D _photo;
            [SerializeField] private Vector2 _center;
            [SerializeField, Range(1f, 4f)] private float _zoom = 1f;
            [Tooltip("기억을 떠올릴 때 눈을 깜빡이며 차례로 볼 곳. 비우면 눈을 한 번 떠 사진 전체를 본다")]
            [SerializeField] private Look[] _looks = Array.Empty<Look>();
            [Tooltip("켜면 까마귀가 찍힌 사진이다. 여기서 얻은 단서 그림이 까마귀 폴더에 들어간다")]
            [SerializeField] private bool _showsCrow;
            [Tooltip("까마귀가 찍힌 사진에서 얻는 범인의 단서")]
            [SerializeField] private Clue _clue = new Clue();
            [Tooltip("범인의 얼굴에 새로 난 상처를 찾을 때 누르는 범위. 누르면 이 눈의 얼굴로 몽타주를 고치고, 맞추면 몽타주에 상처가 그려진다. 크기가 0이면 상처가 없는 사진이다")]
            [SerializeField] private Rect _woundArea;
            [Tooltip("키를 잴 사람. 결과 글을 비우면 재지 않는 사진이다")]
            [SerializeField] private Figure _figure = new Figure();

            internal LocalizedString Survey => _survey;
            internal LocalizedString ReportTitle => _reportTitle;
            internal LocalizedString ReportBody => _reportBody;
            internal LocalizedString Range => _range;
            internal Texture2D Photo => _photo;
            internal Vector2 Center => _center;
            internal float Zoom => _zoom;
            internal Look[] Looks => _looks;
            internal bool ShowsCrow => _showsCrow;
            internal Clue Clue => _clue;
            internal Rect WoundArea => _woundArea;
            internal bool HasWound => _woundArea.width > 0f;
            internal Figure Figure => _figure;

            /// <summary>이 사진을 _center와 _zoom에 맞춰 picture에 보인다.</summary>
            internal void Print(RawImage picture)
            {
                picture.texture = PicturePrinter.Of(_photo);
                // 사진 재질은 색을 보여 줄 자리와 배율로 읽는다.
                picture.color = new Color(_center.x, _center.y, 1f / _zoom, 1f);
            }

            /// <summary>이 사진에서 얻은 단서 그림을 picture에 보인다. 단서에 따로 정한 그림이 없으면 사진에서 단서가 있는 부분을 오려 낸다.</summary>
            internal void PrintClue(RawImage picture)
            {
                if (_clue.Picture)
                {
                    picture.texture = _clue.Picture;
                    picture.color = new Color(.5f, .5f, 1f, 1f);
                    return;
                }
                picture.texture = PicturePrinter.Of(_photo);
                Vector3 view = _clue.View;
                picture.color = new Color(view.x, view.y, view.z, 1f);
            }
        }

        /// <summary>까마귀의 단서를 얻는 방법</summary>
        internal enum ClueSource
        {
            /// <summary>사진 분석에 넣고 눌러 찾는다</summary>
            Photo,
            /// <summary>사진 분석에 넣고 눌러 키를 재면 얻는다</summary>
            Height,
            /// <summary>사진 분석에 넣고 사람을 누른 뒤 몽타주를 맞추면 얻는다</summary>
            Montage
        }

        /// <summary>까마귀가 찍힌 사진에서 얻는 범인의 단서</summary>
        [Serializable]
        internal sealed class Clue
        {
            [SerializeField] private ClueSource _source;
            [SerializeField] private LocalizedString _name = new LocalizedString();
            [Tooltip("범인에 대해 알려 주는 것")]
            [SerializeField] private LocalizedString _meaning = new LocalizedString();
            [Tooltip("폴더에 들어가는 단서 그림. 비우면 사진에서 누르는 범위를 오려 쓴다")]
            [SerializeField] private Texture2D _picture;
            [Tooltip("범인의 얼굴에서 상처를 찾은 뒤에 쓰는 단서 그림. 비우면 그림이 바뀌지 않는다")]
            [SerializeField] private Texture2D _woundedPicture;
            [Tooltip("사진에서 찾을 때 누르는 범위. 사진의 왼쪽 아래가 (0, 0), 오른쪽 위가 (1, 1)이다")]
            [SerializeField] private Rect _area;
            [Tooltip("사진에서 오려 낼 때 누르는 범위보다 얼마나 넓게 담을지")]
            [SerializeField, Range(1f, 3f)] private float _margin = 1.1f;

            internal ClueSource Source => _source;
            internal LocalizedString Name => _name;
            internal LocalizedString Meaning => _meaning;
            internal Texture2D Picture => _woundedPicture && CaseCalendar.WoundFound ? _woundedPicture : _picture;
            internal Rect Area => _area;
            /// <summary>사진에서 오려 낼 부분의 가운데(x, y)와 사진에 대한 크기(z)</summary>
            internal Vector3 View => new Vector3(_area.center.x, _area.center.y, Mathf.Min(1f, Mathf.Max(_area.width, _area.height) * _margin));

            /// <summary>단서의 이름과 뜻을 현재 언어의 한 줄로 이어 반환한다.</summary>
            internal string Describe() => $"{_name.GetLocalizedString()} - {_meaning.GetLocalizedString()}";
        }

        /// <summary>사진에서 키를 잴 사람과 옆에 놓인 높이를 아는 물건의 자리. 사진의 왼쪽 아래가 (0, 0), 오른쪽 위가 (1, 1)이다</summary>
        [Serializable]
        internal sealed class Figure
        {
            [Tooltip("머리끝의 높이")]
            [SerializeField, Range(0f, 1f)] private float _head;
            [Tooltip("발끝의 높이")]
            [SerializeField, Range(0f, 1f)] private float _feet;
            [Tooltip("높이를 아는 물건의 자리")]
            [SerializeField] private Rect _marker;
            [Tooltip("다 재면 적히는 글")]
            [SerializeField] private LocalizedString _result = new LocalizedString();

            internal bool Exists => !_result.IsEmpty;
            internal float Head => _head;
            internal float Feet => _feet;
            internal Rect Marker => _marker;
            internal LocalizedString Result => _result;
        }

        /// <summary>기록 하나에 묶인 사진들과 지도 위의 자리</summary>
        [Serializable]
        internal sealed class Frame
        {
            [Tooltip("사진이 붙는 기록의 식별자")]
            [SerializeField] private string _flag;
            [SerializeField] private Shot[] _photos;
            [SerializeField] private Vector2 _point;

            internal string Flag => _flag;
            internal Shot[] Photos => _photos;
            internal Vector2 Point => _point;
        }

        /// <summary>받은 편지함에 놓이는 편지 하나</summary>
        [Serializable]
        internal sealed class Mail
        {
            [SerializeField] private LocalizedString _sender;
            [SerializeField] private LocalizedString _subject;
            [SerializeField] private LocalizedString _body;

            internal LocalizedString Sender => _sender;
            internal LocalizedString Subject => _subject;
            internal LocalizedString Body => _body;
        }

        /// <summary>시신에서 나온 물건 하나의 글과 앞뒷면 그림</summary>
        [Serializable]
        internal sealed class Belonging
        {
            [SerializeField] private LocalizedString _name;
            [SerializeField] private LocalizedString _frontNote;
            [SerializeField] private LocalizedString _backNote;
            [SerializeField] private Texture2D _front;
            [SerializeField] private Texture2D _back;

            internal LocalizedString Name => _name;
            internal LocalizedString FrontNote => _frontNote;
            internal LocalizedString BackNote => _backNote;

            /// <summary>뒷면을 보는지 back에 따라 앞면이나 뒷면 그림을 반환한다.</summary>
            internal Texture2D Picture(bool back) => back ? _back : _front;
        }

        /// <summary>동료의 연락 하나와 그에 대한 답장</summary>
        [Serializable]
        internal sealed class Exchange
        {
            [SerializeField] private LocalizedString _message;
            [SerializeField] private LocalizedString _answer;
            [Tooltip("답장하려면 내야 하는 소지품의 번호. 첫 물건이 1이고, 0이면 바로 답장한다")]
            [SerializeField, Min(0)] private int _proof;
            [Tooltip("다른 소지품을 냈을 때 상대가 하는 말")]
            [SerializeField] private LocalizedString _wrongProof;

            internal LocalizedString Message => _message;
            internal LocalizedString Answer => _answer;
            internal int Proof => _proof;
            internal LocalizedString WrongProof => _wrongProof;
        }

        [Serializable]
        internal sealed class Document
        {
            [SerializeField] private string _id;
            [SerializeField] private LocalizedString _title;
            [SerializeField] private LocalizedString _file;
            [SerializeField] private LocalizedString _body;
            [SerializeField] private LocalizedString _message;

            internal string Id => _id;
            internal LocalizedString Title => _title;
            internal LocalizedString File => _file;
            internal LocalizedString Body => _body;
            internal LocalizedString Message => _message;
        }

        [Header("사건")]
        [Tooltip("사건 번호. 사진 창의 제목에 나온다")]
        [SerializeField] private string _number;
        [Tooltip("시신이 있는 곳, 후보, 실종자 명단과 눈 주인")]
        [SerializeField] private IdentityCase _identity;
        [Tooltip("사진 기록과 출동 기록의 제목과 본문")]
        [SerializeField] private FlagDefinitions _records;

        [Header("같은 날의 다른 눈")]
        [Tooltip("이 눈과 같은 날에 함께 맡는 사건. 비우면 눈이 하나인 날이다. 인계 대화와 우편은 이 사건의 글을 쓴다")]
        [SerializeField] private CaseDay[] _others = new CaseDay[0];
        [Tooltip("켜면 그날의 눈이 모두 이 사건의 후보, 범위, 출동 기회를 함께 쓴다. 범위는 이 사건의 사진부터 눈 순서대로 사진마다 하나씩 둔다")]
        [SerializeField] private bool _sharedMap;

        [Header("사건 일시")]
        [SerializeField, Min(1)] private int _year = 2002;
        [SerializeField, Range(1, 12)] private int _month = 1;
        [SerializeField, Range(1, 31)] private int _day = 11;
        [SerializeField, Range(0, 23)] private int _hour = 9;
        [SerializeField, Range(0, 59)] private int _minute;
        [SerializeField] private CaseSchedule _schedule;
        // 사진마다 오는 간격을 정하는 필드 추가
        [Tooltip("가운데 사진의 판독에 걸리는 시간(분)을 차례로 적는다. 첫 사진은 시작부터 첫 판독까지, 마지막 사진은 남은 파견까지가 걸리는 시간이다. 비우면 고르게 나눈다")]
        [SerializeField, Min(0)] private int[] _photoGaps = Array.Empty<int>();
        // 하루가 가장 늦게 끝나는 시각을 정하는 필드 추가
        [Tooltip("아무리 오래 해도 이 시각을 넘기지 않게 시계가 멈춘다")]
        [SerializeField, Range(0, 23)] private int _endHour = 23;
        [SerializeField, Range(0, 59)] private int _endMinute = 45;
        [SerializeField, HideInInspector] private CaseClockNode[] _clockNodes = Array.Empty<CaseClockNode>();
        [Tooltip("언어별 날짜 서식")]
        [SerializeField] private LocalizedString _date = new LocalizedString("Case01", "case.date");
        [Tooltip("언어별 시각 서식")]
        [SerializeField] private LocalizedString _clockFormat = new LocalizedString("Desktop", "case.desktop.clock");

        [Header("인계")]
        [Tooltip("강연수의 말. 비우면 강연수 없이 판독실의 연락으로 하루를 시작한다")]
        [SerializeField] private LocalizedString[] _messages;
        [SerializeField] private LocalizedString[] _answers;
        [SerializeField] private LocalizedString _beforeDispatch;
        [Tooltip("눈 주인을 찾았을 때의 보고. 비우면 출동 보고 창의 기본 글이 나온다")]
        [SerializeField] private LocalizedString _foundReport;
        [Tooltip("맞는 곳이 작년에 이미 시신이 나온 곳일 때 지도에 적는 글. {0}에 시설 이름이 들어간다. 비우면 시신을 새로 찾는 날이다")]
        [SerializeField] private LocalizedString _knownSiteNote = new LocalizedString();
        [Tooltip("작년에 이미 시신이 나온 곳이라는 보고에 대한 내 답장. 위의 글이 있는 날에만 쓴다")]
        [SerializeField] private LocalizedString _knownSiteReply = new LocalizedString();
        [SerializeField] private Document[] _documents;
        [Tooltip("이 날 아침 받은 편지함에 들어와 있는 편지. 먼저 온 것부터 적는다. 눈이 여럿인 날에는 첫 사건의 편지를 쓴다")]
        [SerializeField] private Mail[] _mails = new Mail[0];
        [Tooltip("켜면 인계를 마칠 때 접수기록을 함께 보낸다. 눈이 여럿인 날에는 첫 사건의 설정을 쓴다")]
        [SerializeField] private bool _sendsProfile;
        [Tooltip("켜면 첫 사진을 받은 뒤 현장팀이 소포 조사기록을 보낸다. 눈이 여럿인 날에는 첫 사건의 설정을 쓴다")]
        [SerializeField] private bool _sendsFieldReport;

        [Header("판독실 연락")]
        [Tooltip("강연수의 인계가 끝난 뒤 판독실과 주고받는 말. 눈이 여럿인 날에는 첫 사건의 글을 쓴다")]
        [SerializeField] private Exchange[] _readingTalk = new Exchange[0];
        [Tooltip("판독실의 마지막 말. 이 말 뒤에 망막 파일이 온다. 비우면 판독실의 연락 없이 강연수가 망막 파일을 보낸다")]
        [SerializeField] private LocalizedString _readingLine = new LocalizedString();

        [Header("사진 분석을 배우는 날")]
        [Tooltip("사진을 모두 받은 뒤 판독실과 주고받는 말. 마지막 말이 있는 날에만 쓴다")]
        [SerializeField] private Exchange[] _analysisTalk = new Exchange[0];
        [Tooltip("사진 분석을 쓰라는 판독실의 마지막 말. 넣으면 이 말을 다 읽고 까마귀의 단서를 찾아야 지도로 넘어간다. 비우면 단서를 찾지 않아도 넘어간다")]
        [SerializeField] private LocalizedString _analysisLine = new LocalizedString();

        [Header("시범")]
        [Tooltip("시범 사진을 모두 받은 뒤 판독실과 주고받는 말. 비우면 바로 마지막 말이 온다")]
        [SerializeField] private Exchange[] _practiceTalk = new Exchange[0];
        [Tooltip("시범 사진을 모두 받은 뒤 판독실의 마지막 말. 넣으면 사건이 아니라 첫날 앞에 장비를 익히는 시범이고, 지도를 쓰지 않는다. 비우면 평소의 날이다")]
        [SerializeField] private LocalizedString _practiceEnd = new LocalizedString();

        [Header("눈 퍼즐")]
        [Tooltip("이 날 푸는 판 수. 한 판에 사진 한 장을 받으며 나머지 판은 열리지 않는다")]
        [SerializeField, Min(1)] private int _plates = 3;
        [Tooltip("판마다 처음 나오는 안내 문구")]
        [SerializeField] private LocalizedString[] _instructions;
        [SerializeField] private IrisBeamStage[] _stages;

        [Header("사진")]
        [Tooltip("이 날 대조하는 사진 묶음 수. 묶음 하나에 든 사진 수만큼 판을 푼다")]
        [SerializeField, Min(1)] private int _groups = 1;
        [SerializeField] private Frame[] _frames;

        [Header("눈 안의 붉은 글")]
        [Tooltip("이 눈의 마지막 사진을 받은 뒤 눈 안에 떠오르는 글. 비우면 나오지 않는다")]
        [SerializeField] private LocalizedString _redMessage = new LocalizedString();
        [Tooltip("전날 헛걸음을 했을 때 대신 나오는 글. {0}에 헛걸음한 횟수가 들어간다. 비우면 늘 위의 글이 나온다")]
        [SerializeField] private LocalizedString _redMessageMissed = new LocalizedString();

        [Header("실종자 조회 프로그램")]
        [Tooltip("넣으면 한서진이 검안 정보와 함께 실종자 조회 프로그램을 보내는 날이고, 실행해야 아이콘이 나온다. 프로그램을 받기 전에 주고받는 말을 적고, 마지막 말은 검안 정보 문서의 연락에 적는다. 비우면 아이콘이 처음부터 있다")]
        [SerializeField] private Exchange[] _identityTalk = new Exchange[0];

        [Header("소지품")]
        [Tooltip("검안 정보를 읽은 뒤에 받는 물건. 비우면 소지품이 없는 날이다")]
        [SerializeField] private Belonging[] _belongings = new Belonging[0];
        [Tooltip("검안 정보를 받고 이 시간(초)이 지나면 명단을 검색하지 않아도 소지품 연락이 온다. 그 전에 값을 하나라도 골라 검색하면 더 일찍 온다. 0이면 검색해야만 온다")]
        [SerializeField, Min(0f)] private float _belongingsDelay;

        [Header("바탕 화면 추가 기능")]
        [Tooltip("기본 아이콘 네 개 말고 이 날 바탕 화면에 더 나오는 기능. 전화번호부는 소지품을 받은 뒤, 수배자 조회는 신원을 확정한 뒤 받은 프로그램을 실행하면 나온다. 눈이 여럿인 날에는 첫 사건의 설정을 쓴다")]
        [SerializeField] private DesktopApps _apps;

        [Header("수배 전단")]
        [Tooltip("신원을 확정한 뒤 강연수와 주고받는 말. 수배자 조회를 쓰는 날에는 프로그램과 함께 오는 마지막 말을 수배 전단 문서의 연락에 적는다")]
        [SerializeField] private Exchange[] _wantedTalk = new Exchange[0];
        [Tooltip("수배자 조회를 쓰지 않는 날에 위의 대화를 마치는 강연수의 말. 다 읽으면 안구 기록을 쓰고 하루를 마친다. 비우면 이 대화가 없다")]
        [SerializeField] private LocalizedString _partnerLine = new LocalizedString();
        [Tooltip("몽타주를 맞출 사진과 부위, 수배 전단 창에서 쓰는 수배자. 이 눈의 사진으로 몽타주를 만들거나 고칠 때 쓴다")]
        [SerializeField] private WantedList _wantedList;

        [Header("기사로 눈 주인을 찾는 날")]
        [Tooltip("넣으면 실종자 명단 대신 옛 기사로 신원을 밝히는 날이다. 맞는 곳에 다녀온 뒤 오세림이 검색을 보내고, 눈 사진 한 장으로 찾은 기사에서 눈 주인을 확인한다. 비우면 평소의 날이다")]
        [SerializeField] private ArchiveCase _ownerSearch;
        [Tooltip("기사로 신원을 밝힌 뒤 한서진과 주고받는 말. 마지막 말은 검안 정보 문서의 연락에 적고, 그 뒤에 검안 정보와 소지품이 함께 온다")]
        [SerializeField] private Exchange[] _ownerTalk = new Exchange[0];

        [Header("경찰 자료 검색을 처음 받는 날")]
        [Tooltip("넣으면 시신을 찾은 뒤 오세림이 검색 프로그램을 보내고, 눈 사진 한 장으로 찾은 기사에서 같은 물건을 눌러야 검안 정보가 온다. 비우면 시신을 찾은 뒤 바로 검안 정보가 온다")]
        [SerializeField] private ArchiveCase _siteSearch;
        [Tooltip("넣으면 신원을 확정한 뒤 몽타주로 검색해 결과를 봐야 강연수와의 마지막 대화가 온다. 비우면 바로 그 대화가 온다")]
        [SerializeField] private ArchiveCase _faceSearch;

        [Header("경찰 자료 검색")]
        [Tooltip("오늘의 눈 한 장으로 기사를 찾는 자료를 넣으면 사진을 다 받은 뒤 오세림이 검색을 열어 주고, 기사를 마지막까지 보면 한서진이 연락한다. 이제까지의 눈으로 까마귀를 찾는 자료를 넣으면 안구 기록을 모두 쓴 뒤 열어 주고, 까마귀를 찾아야 하루를 마친다")]
        [SerializeField] private ArchiveCase _archive;

        [Header("안구 기록")]
        [Tooltip("망막 파일과 함께 받고, 눈 주인을 찾은 뒤 채우는 기록. 비우면 이 눈에는 기록이 없다")]
        [SerializeField] private EyeRecord _eyeRecord;

        [Header("산 사람을 찾는 날")]
        [Tooltip("넣으면 신원을 확정하지 않는 날이다. 시신 대신 살아 있는 눈 주인을 찾고, 종결 기록을 고쳐 저장하면 하루를 마친다. 비우면 평소의 날이다")]
        [SerializeField] private ClosingCase _closing;

        public string Number => _number;
        public DateTime StartTime => new DateTime(_year, _month, _day, _hour, _minute, 0);
        public LocalizedString Date => _date;
        public LocalizedString ClockFormat => _clockFormat;
        public CaseSchedule Schedule => _schedule;
        public System.Collections.Generic.IReadOnlyList<CaseClockNode> ClockNodes => _clockNodes;
        internal IdentityCase Identity => _identity;
        internal FlagDefinitions Records => _records;
        internal CaseDay[] Others => _others;
        internal bool SharedMap => _sharedMap;
        /// <summary>사진 창의 기록과 눈을 고르는 단추에 나오는 눈 주인의 이름표</summary>
        internal string Victim => _records.Definitions.First(record => record.Id == _frames[0].Flag).TitleKey.GetLocalizedString();
        internal int Replies => _answers.Length;
        internal LocalizedString[] Messages => _messages;
        internal LocalizedString[] Answers => _answers;
        internal Exchange[] ReadingTalk => _readingTalk;
        internal LocalizedString ReadingLine => _readingLine;
        internal Exchange[] AnalysisTalk => _analysisTalk;
        internal LocalizedString AnalysisLine => _analysisLine;
        /// <summary>판독실이 사진 분석을 알려 주고, 단서를 찾아야 지도로 넘어가는 날인지</summary>
        internal bool TeachesAnalysis => !_analysisLine.IsEmpty;
        internal Exchange[] PracticeTalk => _practiceTalk;
        internal LocalizedString PracticeEnd => _practiceEnd;
        /// <summary>첫날 앞에 장비를 익히는 시범인지</summary>
        internal bool Practice => !_practiceEnd.IsEmpty;
        internal bool HasRedMessage => !_redMessage.IsEmpty;

        /// <summary>전날 헛걸음한 횟수 misses에 맞는 붉은 글을 현재 언어로 반환한다.</summary>
        internal string RedMessageFor(int misses) => misses > 0 && !_redMessageMissed.IsEmpty
            ? string.Format(_redMessageMissed.GetLocalizedString(), misses)
            : _redMessage.GetLocalizedString();

        internal LocalizedString BeforeDispatch => _beforeDispatch;
        internal LocalizedString FoundReport => _foundReport;
        /// <summary>맞는 곳에 가도 시신이 없고, 작년에 나온 시신의 기록을 받는 날인지</summary>
        internal bool KnownSite => !_knownSiteNote.IsEmpty;
        internal LocalizedString KnownSiteNote => _knownSiteNote;
        internal LocalizedString KnownSiteReply => _knownSiteReply;
        internal Mail[] Mails => _mails;
        internal bool SendsProfile => _sendsProfile;
        internal bool SendsFieldReport => _sendsFieldReport;
        internal int Plates => Mathf.Min(_stages.Length, _plates);
        internal LocalizedString[] Instructions => _instructions;
        internal IrisBeamStage[] Stages => _stages;
        internal int Groups => _groups;
        /// <summary>사진 묶음 하나에 든 사진 수</summary>
        internal int PhotosPerGroup => _frames[0].Photos.Length;
        /// <summary>이 눈에서 받는 사진 수</summary>
        internal int PhotoTotal => _groups * PhotosPerGroup;
        internal Frame[] Frames => _frames;
        /// <summary>이 눈에서 까마귀가 찍힌 사진. 없으면 null이다</summary>
        internal Shot CrowShot => _frames.SelectMany(frame => frame.Photos).Take(PhotoTotal).FirstOrDefault(shot => shot.ShowsCrow);
        /// <summary>범인의 얼굴에 새로 난 상처가 찍힌 눈인지</summary>
        internal bool ShowsWound => _frames.SelectMany(frame => frame.Photos).Take(PhotoTotal).Any(shot => shot.HasWound);
        internal Exchange[] IdentityTalk => _identityTalk;
        /// <summary>실종자 조회를 처음부터 쓰지 않고 한서진에게서 프로그램으로 받는 날인지</summary>
        internal bool SendsIdentityProgram => _identityTalk.Length > 0;
        internal Belonging[] Belongings => _belongings;
        internal float BelongingsDelay => _belongingsDelay;
        internal DesktopApps Apps => _apps;
        internal Exchange[] WantedTalk => _wantedTalk;
        internal WantedList WantedList => _wantedList;
        internal LocalizedString PartnerLine => _partnerLine;
        /// <summary>신원을 확정한 뒤 강연수와의 대화로 하루를 마치는 날인지</summary>
        internal bool EndsWithPartner => !_partnerLine.IsEmpty;
        /// <summary>신원을 확정한 뒤 수배 전단을 쓰는 날인지</summary>
        internal bool UsesWanted => (_apps & DesktopApps.WantedList) != 0;
        /// <summary>오늘 쓰는 경찰 자료 검색. 쓰지 않는 날이면 없다</summary>
        internal ArchiveCase Archive => _archive;
        /// <summary>눈 주인의 기사를 찾는 자료. 기사로 신원을 밝히지 않는 날이면 없다</summary>
        internal ArchiveCase OwnerSearch => _ownerSearch;
        /// <summary>실종자 명단 대신 옛 기사로 신원을 밝히는 날인지</summary>
        internal bool NamedByArticle => _ownerSearch;
        internal Exchange[] OwnerTalk => _ownerTalk;
        /// <summary>시신을 찾은 뒤 눈 사진으로 그곳의 기사를 찾는 자료. 검색 프로그램을 처음 받는 날에만 있다</summary>
        internal ArchiveCase SiteSearch => _siteSearch;
        /// <summary>신원을 확정한 뒤 몽타주로 찾아보는 자료. 쓰지 않는 날이면 없다</summary>
        internal ArchiveCase FaceSearch => _faceSearch;
        /// <summary>오늘 받은 눈 사진 한 장으로 기사를 찾는 날인지</summary>
        internal bool FindsArticle => _archive && _archive.OnePhoto;
        /// <summary>안구 기록을 모두 쓴 뒤 이제까지의 눈 사진으로 까마귀를 찾는 날인지</summary>
        internal bool FindsCrow => _archive && !_archive.OnePhoto;
        /// <summary>신원을 확인한 뒤 수배자나 까마귀를 찾는 일, 강연수와의 대화가 남아 안구 기록을 하루의 끝에 쓰는 날인지</summary>
        internal bool WritesRecordLast => UsesWanted || FindsCrow || EndsWithPartner;
        internal EyeRecord EyeRecord => _eyeRecord;
        internal ClosingCase Closing => _closing;
        /// <summary>사진을 지도에 대조해 수사팀을 보내는 날인지. 산 사람을 찾는 날과 시범에는 지도를 쓰지 않는다</summary>
        internal bool UsesMap => !_closing && !Practice;
        /// <summary>신원 확정이나 수배자 보고가 아니라 마지막 대화로 하루를 마치는 날인지</summary>
        internal bool EndsWithTalk => _closing || FindsCrow || EndsWithPartner || (UsesWanted && _wantedList.NoMatch);
        /// <summary>강연수의 인계 없이 판독실의 연락으로 시작하는 날인지. 이날은 강연수와 대화할 수 없다</summary>
        internal bool PartnerAbsent => _messages.Length == 0;

        void OnValidate()
        {
            _year = Mathf.Clamp(_year, 1, 9999);
            _month = Mathf.Clamp(_month, 1, 12);
            _day = Mathf.Clamp(_day, 1, DateTime.DaysInMonth(_year, _month));
            _hour = Mathf.Clamp(_hour, 0, 23);
            _minute = Mathf.Clamp(_minute, 0, 59);
        }

        /// <summary>단계 stage까지 지난 사건의 일시를 현재 언어로 반환한다. 앞 단계보다 이른 설정은 시계를 되돌리지 않는다.</summary>
        internal CaseTime TimeAt(CaseStage stage) => TimeAt(StageTime(stage));

        /// <summary>단계 stage까지 적용한 시간표에서 가장 늦은 사건 일시를 반환한다.</summary>
        internal DateTime StageTime(CaseStage stage)
        {
            DateTime value = StartTime;
            for (CaseStage step = CaseStage.FirstReading; step <= stage; step++)
            {
                DateTime next = Schedule.At(StartTime, step);
                if (next > value) value = next;
            }
            return value;
        }

        // 하루가 가장 늦게 끝나는 일시를 계산하는 프로퍼티 추가
        /// <summary>시계가 넘지 않는 이 사건의 가장 늦은 일시</summary>
        internal DateTime LatestEnd => StartTime.Date.AddHours(_endHour).AddMinutes(_endMinute);

        // 사진을 받은 시각을 계산하는 메서드 추가
        /// <summary>
        /// 지도에 필요한 사진 total장 가운데 received장을 받기까지 판독에 걸린 시간만 시작 일시에 더해 반환한다. 플레이한 시간은 들어 있지 않다.
        /// 받은 사진이 없으면 시작, 첫 사진은 첫 판독, 마지막 사진은 파견 일시이고, 사이 사진은 정해 둔 간격만큼 뒤다. 간격이 없으면 고르게 나눈다.
        /// </summary>
        internal DateTime PhotoTime(int received, int total)
        {
            if (received <= 0) return StartTime;
            DateTime first = StageTime(CaseStage.FirstReading);
            DateTime last = StageTime(CaseStage.Dispatch);
            if (received >= total) return last;
            if (_photoGaps.Length == 0) return first + (last - first) * ((received - 1) / (double)(total - 1));
            DateTime value = first.AddMinutes(_photoGaps.Take(received - 1).Sum());
            return value < last ? value : last;
        }

        /// <summary>기록 당시 일시 value를 현재 언어의 날짜와 시각으로 반환한다.</summary>
        internal CaseTime TimeAt(DateTime value) =>
            new CaseTime(value, Loc.Current, Date.GetLocalizedString(), ClockFormat.GetLocalizedString());

        /// <summary>대사 지점 point의 지정 시각이 현재 시각 current보다 늦으면 그 값, 아니면 현재 시각을 반환한다.</summary>
        internal DateTime ClockAt(string point, DateTime current)
        {
            if (point == null) return current;
            foreach (CaseClockNode node in _clockNodes)
            {
                if (node.Point != point) continue;
                DateTime target = node.At(StartTime);
                if (target > current) return target;
            }
            return current;
        }

        /// <summary>현재 언어의 문구 key에 단계 stage의 날짜와 시각을 넣고 완성된 대사 또는 문서 본문을 반환한다.</summary>
        internal string Text(LocalizedString key, CaseStage stage = CaseStage.Start) => Text(key, StageTime(stage));

        /// <summary>문구 key에 대사가 기록된 일시 value를 현재 언어로 넣어 반환한다.</summary>
        internal string Text(LocalizedString key, DateTime value)
        {
            string text = key.GetLocalizedString();
            return text.Contains(CaseTime.DATE_TOKEN) || text.Contains(CaseTime.TIME_TOKEN) ? TimeAt(value).Expand(text) : text;
        }

        /// <summary>문서 식별자 id에 맞는 오늘의 파일과 연결 문구를 반환한다.</summary>
        internal Document DocumentOf(string id) => Array.Find(_documents, document => document.Id == id);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace EyeMaze
{
    /// <summary>건물 평면도와 회수기 화면에서 함께 쓰는 방의 특징.</summary>
    [Flags]
    internal enum FacilityEquipment
    {
        None = 0,
        Window = 1,
        AcrossStairs = 2,
        EmergencyLight = 4,
        Pool = 8,
        Bridge = 16,
        SubmergedSteps = 32,
        MultipleScreens = 64,
        MeshDoor = 128,
        ReadingFeed = 256,
        Live = 512,
        ThreeSeats = 1024,
        WaterSupply = 2048,
        GlassDoor = 4096,
        SingleScreen = 8192,
        ColdStorage = 16384,
        Generator = 32768,
        Tanks = 65536,
        Archive = 131072,
        ThreeStacks = 262144,
        FreightLift = 524288,
        ExitSign = 1048576,
        BlockedBridge = 2097152,
        RightTanks = 4194304,
        LeftExit = 8388608,
        ClosedStairs = 16777216,
        ThirdFloorLanding = 33554432,
        LandingWindow = 67108864,
        RedBands = 134217728
    }

    /// <summary>눈 하나로 시작하는 사건의 정답 장소와 출동 횟수, 실종자 명단과 검색 항목.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/신원 확인 사건", fileName = "IdentityCase")]
    public sealed class IdentityCase : ScriptableObject
    {
        internal const int NONE = -1;
        internal const int CATEGORY_COUNT = 5;
        internal const int JOB = (int)Category.Job;
        internal const int FEATURE = (int)Category.Feature;
        private const string NO_TRAIT = "—";
        private const int JOB_SLOTS = 6;

        private enum Category { Job, Age, Hand, Feature, Gender }
        private enum Shape { Circle, Sector, Path }

        /// <summary>실종자 한 사람의 문구 key와 검색 항목별 값</summary>
        [Serializable]
        private sealed class Person
        {
            [Tooltip("이름 문구 key. 뒤에 .note를 붙인 key가 신고 내용이다")]
            [SerializeField] private LocalizedString _key;
            [Tooltip("신고 내용. 언제 어떻게 사라졌는지만 적고 몸에 관한 것과 신고자는 적지 않는다")]
            [SerializeField] private LocalizedString _note;
            [Tooltip("실종 신고를 한 사람")]
            [SerializeField] private LocalizedString _reporter;
            [Tooltip("특이사항에 문장으로 적는 특징이나 다친 일. 비우면 아래 특징 번호의 이름이 나온다")]
            [SerializeField] private LocalizedString _trait;
            [SerializeField, Min(1)] private int _age;
            [Tooltip("직업 문구 key. 명단에 적힌 직업이 신원 확인 창의 직업 버튼이 된다")]
            [SerializeField] private LocalizedString _job;
            [SerializeField] private LocalizedString _workplace;
            [Tooltip("주 사용 손 값의 번호. 맨 위가 0이다")]
            [SerializeField, Min(0)] private int _hand;
            [Tooltip("켜면 특이사항에 주 사용 손을 적는다. 끄더라도 검색에는 쓰인다")]
            [SerializeField] private bool _handReported;
            [Tooltip("검색할 특징 번호. 맨 위가 0이고 여러 개를 넣을 수 있다. 비우면 해당 없음")]
            [SerializeField] private int[] _marks;
            [Tooltip("성별 값의 번호. 맨 위가 0이다")]
            [SerializeField, Min(0)] private int _gender;

            internal LocalizedString Key => _key;
            internal LocalizedString Note => _note;
            internal LocalizedString Reporter => _reporter;
            internal LocalizedString Trait => _trait;
            internal int Age => _age;
            internal LocalizedString Job => _job;
            internal LocalizedString Workplace => _workplace;
            internal int Hand => _hand;
            internal bool HandReported => _handReported;
            internal int[] Marks => _marks;
            internal int Gender => _gender;
        }

        /// <summary>도면과 파견 보고, 회수기에서 같은 장소를 가리키는 이름과 기록, 설비.</summary>
        [Serializable]
        internal class Facility
        {
            [Tooltip("시설 이름 문구 key. 뒤에 .record를 붙인 key가 시설 기록이다")]
            [SerializeField] private LocalizedString _key;
            [SerializeField] private LocalizedString _note;
            [Tooltip("도면과 회수기 화면에 함께 표시할 설비")]
            [SerializeField] private FacilityEquipment _equipment;

            internal LocalizedString Key => _key;
            internal LocalizedString Note => _note;
            internal FacilityEquipment Equipment => _equipment;
        }

        /// <summary>수색할 시설의 지도 좌표와 출입구.</summary>
        [Serializable]
        internal sealed class Candidate : Facility
        {
            [Tooltip("관할도 구역. 예: B7")]
            [SerializeField] private string _block;
            [Tooltip("평면도 왼쪽 위를 기준으로 한 방의 위치와 크기 (720 × 432)")]
            [SerializeField] private RectInt _room;
            [Tooltip("방 안에서 복도로 나가는 방향")]
            [SerializeField] private DoorSide _door;

            internal string Block => _block;
            internal RectInt Room => _room;
            internal DoorSide Door => _door;
        }

        /// <summary>사진이 가리키는 범위 한 조각. 원, 부채꼴 또는 강처럼 길게 이어진 띠다. 자리는 관할도의 왼쪽 위가 0이고 구역 한 칸이 1이다.</summary>
        [Serializable]
        private sealed class Area
        {
            [SerializeField] private Shape _shape;
            [Tooltip("원의 중심, 부채꼴의 꼭짓점 또는 띠의 시작점. 예: B7의 가운데는 1.5, 6.5")]
            [SerializeField] private Vector2 _center;
            [Tooltip("띠의 끝점. 띠에만 쓴다")]
            [SerializeField] private Vector2 _end;
            [Tooltip("원과 부채꼴의 반지름 또는 띠 너비의 절반")]
            [SerializeField, Min(0.1f)] private float _radius = 1f;
            [Tooltip("부채꼴이 펼쳐진 각도")]
            [SerializeField, Range(1f, 180f)] private float _angle = 70f;
            [Tooltip("부채꼴의 가운데가 향하는 방향. 위가 0이고 시계 방향으로 커진다")]
            [SerializeField, Range(-180f, 180f)] private float _direction;

            /// <summary>점 point가 테두리에서 안쪽으로 들어온 깊이를 반환한다. 밖이면 음수다. 원은 가운데부터, 부채꼴은 한쪽 변부터, 띠는 시작점부터 칠할 때 이 점의 차례를 0에서 1로 order에 담는다.</summary>
            internal float Depth(Vector2 point, out float order)
            {
                Vector2 offset = point - _center;
                if (_shape == Shape.Path)
                {
                    Vector2 path = _end - _center;
                    order = Mathf.Clamp01(Vector2.Dot(offset, path) / path.sqrMagnitude);
                    return _radius - (offset - path * order).magnitude;
                }
                float distance = offset.magnitude;
                float depth = _radius - distance;
                order = distance / _radius;
                if (_shape == Shape.Circle || depth < 0f) return depth;
                float turn = Mathf.DeltaAngle(_direction, Mathf.Atan2(offset.x, -offset.y) * Mathf.Rad2Deg);
                float half = _angle * 0.5f;
                order = Mathf.Clamp01((turn + half) / _angle);
                // 변에서 떨어진 거리는 변과 이루는 각이 직각을 넘으면 꼭짓점까지의 거리로 센다.
                float side = distance * Mathf.Sin(Mathf.Clamp(half - Mathf.Abs(turn), -90f, 90f) * Mathf.Deg2Rad);
                return Mathf.Min(depth, side);
            }
        }

        /// <summary>사진 한 장이 가리키는 범위. 여러 조각으로 흩어져 있을 수 있다.</summary>
        [Serializable]
        private sealed class SearchRange
        {
            // 조각이 여럿일 때 하나가 다 칠해지는 데 드는 시간의 비율. 앞 조각이 끝나기 전에 다음 조각이 시작된다.
            private const float AREA_SPAN = 0.3f;

            [Tooltip("사고 전의 기억처럼 장소를 추리할 때 제외할 사진")]
            [SerializeField] private bool _memoryOnly;
            [Tooltip("사진에서 찾은 설비 중 하나라도 있는 방을 표시한다. 비워 두면 후보를 더 좁히지 않는다.")]
            [SerializeField] private FacilityEquipment _equipment;
            [Tooltip("평면도에서 사진과 대조할 방향과 설비")]
            [SerializeField] private LocalizedString _hint;
            [Tooltip("지리 지도에서 위에서부터 차례로 칠하는 조각")]
            [SerializeField] private Area[] _areas = new Area[0];

            internal bool MemoryOnly => _memoryOnly;
            internal FacilityEquipment Equipment => _equipment;
            internal string Hint => _hint.GetLocalizedString();

            /// <summary>점 point가 조각 가운데 하나에 들어온 깊이를 반환한다. 모두 밖이면 음수다. 칠하는 차례는 order에, 지우는 차례는 erase에 0에서 1로 담는다.</summary>
            internal float Depth(Vector2 point, out float order, out float erase)
            {
                float deepest = float.MinValue;
                order = erase = 1f;
                for (int i = 0; i < _areas.Length; i++)
                {
                    float depth = _areas[i].Depth(point, out float local);
                    deepest = Mathf.Max(deepest, depth);
                    if (depth < 0f) continue;
                    bool single = _areas.Length == 1;
                    float turn = single ? 0f : i / (_areas.Length - 1f);
                    order = Mathf.Min(order, single ? local : turn * (1f - AREA_SPAN) + local * AREA_SPAN);
                    // 조각이 하나뿐이면 칠한 순서대로, 여럿이면 조각째 지운다.
                    erase = Mathf.Min(erase, single ? local : turn);
                }
                return deepest;
            }
        }

        [Header("번역")]
        [SerializeField] private LocalizedString _personFormat = new LocalizedString();

        [Header("장소")]
        [Tooltip("건물 평면도에서 방을 직접 고른다. 끄면 지리 지도의 범위 조각을 쓴다.")]
        [SerializeField] private bool _isFacility;
        [SerializeField] private LocalizedString _planTitle;
        [Tooltip("구역 도면에서 회수기가 진입하는 복도 안의 좌표")]
        [SerializeField] private Vector2Int _recoveryEntry;
        [Tooltip("평면도 왼쪽 위를 원점으로 하는 복도 구간. 겹치는 구간은 이어진다.")]
        [SerializeField] private RectInt[] _halls = Array.Empty<RectInt>();
        [Tooltip("계단실과 승강기, 탱크실 등 수색 대상 밖의 공간")]
        [SerializeField] private PlanStructure[] _structures = Array.Empty<PlanStructure>();
        [Tooltip("시신이 있는 관할도 구역. 예: H6")]
        [SerializeField] private string _site;
        [Tooltip("시신이 없는 곳에 수사팀을 보낼 수 있는 횟수. 이만큼 틀리면 게임오버다")]
        [SerializeField, Min(1)] private int _attempts = 2;
        [Tooltip("건물 평면도에서는 해당 구역의 모든 방, 지리 지도에서는 모든 범위에 드는 곳이 후보다.")]
        [SerializeField] private Candidate[] _candidates = new Candidate[0];
        [Tooltip("전체도에서 수색할 층간 계단. 영역은 2400×1440 전체도 좌상단 기준이다.")]
        [SerializeField] private Candidate[] _stairs = Array.Empty<Candidate>();
        [Tooltip("받는 순서대로 사진마다 하나씩 두는 범위. 구역의 가운데가 범위를 벗어난 시설은 후보에서 빠진다")]
        [SerializeField] private SearchRange[] _ranges = new SearchRange[0];

        [Header("검색 항목")]
        [Tooltip("나이대 값의 문구 key. 첫 값이 아래 나이부터이고 열 살씩 올라가며 마지막 값은 그 위를 모두 포함한다")]
        [SerializeField] private LocalizedString[] _ages = Array.Empty<LocalizedString>();
        [SerializeField, Min(0)] private int _youngest = 20;
        [SerializeField] private LocalizedString[] _hands = Array.Empty<LocalizedString>();
        [Tooltip("특이사항에 적는 주 사용 손. 순서는 위의 검색 값과 같다")]
        [SerializeField] private LocalizedString[] _handedness = Array.Empty<LocalizedString>();
        [Tooltip("특이사항 검색 단추 순서")]
        [SerializeField] private LocalizedString[] _features = Array.Empty<LocalizedString>();
        [SerializeField] private LocalizedString[] _genders = Array.Empty<LocalizedString>();

        [Header("신원")]
        [Tooltip("위에서부터 결과에 나오는 순서다")]
        [SerializeField] private Person[] _people = new Person[0];
        [Tooltip("눈 주인의 번호. 명단의 맨 위가 0이다")]
        [SerializeField, Min(0)] private int _owner;
        [Tooltip("검안 정보를 받으면 적히는 시신의 특징 문구 key")]
        [SerializeField] private LocalizedString[] _bodyFacts = Array.Empty<LocalizedString>();

        internal int Attempts => _attempts;
        internal int JobCount => JobOptions().Length;
        internal int PeopleCount => _people.Length;
        internal int OwnerIndex => _owner;
        internal string OwnerName => NameOf(_owner);
        internal string OwnerAssignment => $"{JobOf(_owner)}  /  {WorkplaceOf(_owner)}";
        internal LocalizedString[] BodyFacts => _bodyFacts;
        internal string Site => _site;
        internal LocalizedString SiteName => FacilityAt(_site);
        internal bool IsFacility => _isFacility;
        internal string PlanTitle => _planTitle.GetLocalizedString();
        internal Vector2Int RecoveryEntry => _recoveryEntry;
        internal IReadOnlyList<RectInt> Halls => _halls;
        internal IReadOnlyList<PlanStructure> Structures => _structures;
        internal int SpatialPhotoCount => _isFacility ? _ranges.Count(range => !range.MemoryOnly) : RangeCount;
        internal int RangeCount => _ranges.Length;
        internal bool SearchesStairs => _stairs.Length > 0;
        internal Candidate[] Stairs => _stairs;
        internal Candidate[] Rooms => _candidates;
        internal int CandidateCount => _candidates.Length;

        void OnValidate()
        {
            int jobs = _people.Select(person => person.Job.TableEntryReference).Distinct().Count();
            if (jobs > JOB_SLOTS)
                Debug.LogWarning($"[신원 확인] {name}의 직업이 {jobs}가지다. 버튼은 {JOB_SLOTS}개라 나머지 직업은 고를 수 없다.", this);
        }

        /// <summary>후보 번호 candidate의 수색 시설을 반환한다.</summary>
        internal Facility RoomAt(int candidate) => _candidates[candidate];

        /// <summary>이 구역의 방 코드 block으로 수색 시설을 반환한다.</summary>
        internal Facility RoomIn(string block)
        {
            if (SearchesStairs)
            {
                Candidate stair = Array.Find(_stairs, item => item.Block == block);
                if (stair != null) return stair;
            }
            return RoomAt(IndexOfRoom(block));
        }

        /// <summary>검안 기록에 넣을 방 코드 block의 발견 장소 이름을 반환한다.</summary>
        internal LocalizedString FacilityAt(string block) => RoomIn(block).Key;

        /// <summary>파견한 방 코드 block과 시설 room이 실제 발견 장소에 해당하는지 반환한다.</summary>
        internal bool IsSite(string block, Facility room) => block == _site && (!_isFacility || room == RoomIn(block));

        /// <summary>후보 번호 candidate의 구역을 반환한다.</summary>
        internal string BlockOf(int candidate) => _candidates[candidate].Block;

        /// <summary>이 도면에 포함된 방 코드 block의 후보 번호를 반환하며 다른 구역이면 -1을 반환한다.</summary>
        internal int IndexOfRoom(string block)
        {
            for (int i = 0; i < _candidates.Length; i++)
                if (_candidates[i].Block == block) return i;
            return -1;
        }

        /// <summary>후보 번호 candidate의 크기와 문 방향으로 방 안에서 출구를 보는 좌표계를 반환한다.</summary>
        internal PlanSpace SpaceAt(int candidate) => new PlanSpace(_candidates[candidate].Room, _candidates[candidate].Door);

        /// <summary>사진 번호 photo가 수색 시점 이전에 기록된 기억이면 참을 반환한다.</summary>
        internal bool MemoryOnly(int photo) => _ranges[photo].MemoryOnly;

        /// <summary>현재 사진 photo에서 살펴볼 방향과 설비를 현재 언어로 반환한다.</summary>
        internal string PlanHint(int photo) => _ranges[photo].Hint;

        /// <summary>현재 사진 selected의 설비와 일치하는 방을 수색 대상 rooms의 비트로 반환한다.</summary>
        internal int MatchRooms(Candidate[] rooms, int selected)
        {
            if (selected < 0 || _ranges[selected].MemoryOnly) return 0;
            FacilityEquipment equipment = _ranges[selected].Equipment;
            int matches = 0;
            for (int i = 0; i < rooms.Length; i++)
                if ((rooms[i].Equipment & equipment) != 0) matches |= 1 << i;
            return matches;
        }

        /// <summary>사진 번호 photo의 범위에서 관할도의 점 point가 안쪽으로 들어온 깊이를 반환한다. 밖이면 음수다. 칠하는 차례는 order에, 지우는 차례는 erase에 담는다.</summary>
        internal float RangeDepth(int photo, Vector2 point, out float order, out float erase) => _ranges[photo].Depth(point, out order, out erase);

        /// <summary>후보 번호 candidate의 구역 가운데가 사진 번호 photo의 범위에 들면 참을 반환한다.</summary>
        internal bool InRange(int photo, int candidate)
        {
            string block = BlockOf(candidate);
            return RangeDepth(photo, new Vector2(block[0] - 'A' + 0.5f, block[1] - '1' + 0.5f), out _, out _) >= 0f;
        }

        /// <summary>실종자 번호 person이 눈 주인이면 참을 반환한다.</summary>
        internal bool IsOwner(int person) => person == _owner;

        /// <summary>실종자 번호 person의 이름 문구 key를 반환한다. 다른 사건의 명단에 있는 같은 사람을 알아보는 데 쓴다.</summary>
        internal TableEntryReference KeyOf(int person) => _people[person].Key.TableEntryReference;

        /// <summary>실종자 번호 person의 이름을 반환한다.</summary>
        internal string NameOf(int person) => _people[person].Key.GetLocalizedString();

        /// <summary>실종자 번호 person의 직업을 현재 언어로 반환한다.</summary>
        internal string JobOf(int person) => _people[person].Job.GetLocalizedString();

        /// <summary>실종자 번호 person의 근무처를 현재 언어로 반환한다.</summary>
        internal string WorkplaceOf(int person) => _people[person].Workplace.GetLocalizedString();

        /// <summary>실종자 번호 person의 성별을 현재 언어로 반환한다.</summary>
        internal string GenderOf(int person) => _genders[_people[person].Gender].GetLocalizedString();

        /// <summary>실종자 번호 person의 나이를 반환한다.</summary>
        internal int AgeOf(int person) => _people[person].Age;

        /// <summary>실종자 번호 person의 신고 내용을 현재 언어로 반환한다.</summary>
        internal string NoteOf(int person) => _people[person].Note.GetLocalizedString();

        /// <summary>실종자 번호 person을 신고한 사람을 현재 언어로 반환한다.</summary>
        internal string ReporterOf(int person) => _people[person].Reporter.GetLocalizedString();

        /// <summary>실종자 번호 person의 특이사항을 현재 언어로 반환한다. 신고된 주 사용 손과 몸의 특징을 한 줄로 묶고, 둘 다 없으면 NO_TRAIT를 쓴다.</summary>
        internal string TraitsOf(int person)
        {
            Person record = _people[person];
            string hand = record.HandReported ? _handedness[record.Hand].GetLocalizedString() : "";
            string trait = !record.Trait.IsEmpty ? record.Trait.GetLocalizedString() :
                string.Join(" ", Array.ConvertAll(record.Marks, mark => _features[mark].GetLocalizedString()));
            if (hand.Length == 0) return trait.Length == 0 ? NO_TRAIT : trait;
            return trait.Length == 0 ? hand : $"{hand} {trait}";
        }

        /// <summary>실종자 번호 person의 이름, 성별, 나이, 직업을 명단 한 줄로 반환한다.</summary>
        internal string LineOf(int person) => string.Format(_personFormat.GetLocalizedString(),
            NameOf(person), GenderOf(person), AgeOf(person), JobOf(person));

        /// <summary>검색 항목 번호 category에서 고를 수 있는 값의 문구 key를 반환한다.</summary>
        internal LocalizedString[] Options(int category)
        {
            switch ((Category)category)
            {
                case Category.Job: return JobOptions();
                case Category.Age: return _ages;
                case Category.Hand: return _hands;
                case Category.Feature: return _features;
                default: return _genders;
            }
        }

        /// <summary>검색 항목 번호 category가 창에서 차지하는 칸 수를 반환한다. 직업은 값의 수와 상관없이 늘 같은 칸을 쓴다.</summary>
        internal int SlotCount(int category) => (Category)category == Category.Job ? JOB_SLOTS : Options(category).Length;

        /// <summary>실종자 번호 person이 항목별로 고른 값 picks에 모두 맞고 고른 특징 marks를 모두 가졌으면 참을 반환한다. 비운 항목은 보지 않는다.</summary>
        internal bool Matches(int person, int[] picks, HashSet<int> marks)
        {
            foreach (int mark in marks)
                if (Array.IndexOf(_people[person].Marks, mark) < 0) return false;
            for (int i = 0; i < picks.Length; i++)
                if (picks[i] != NONE && picks[i] != ValueOf(_people[person], (Category)i)) return false;
            return true;
        }

        /// <summary>명단 _people에 있는 직업의 문구 key를 겹치지 않게 모아 화면에 보이는 이름의 가나다순으로 반환한다.</summary>
        private LocalizedString[] JobOptions() => _people.Select(person => person.Job).GroupBy(job => job.TableEntryReference).Select(group => group.First())
            .OrderBy(job => job.GetLocalizedString(), StringComparer.Ordinal).ToArray();

        /// <summary>실종자 person이 항목 category에서 어느 값에 속하는지 번호로 반환한다. 적히지 않았으면 음수다.</summary>
        private int ValueOf(Person person, Category category)
        {
            switch (category)
            {
                case Category.Job: return Array.FindIndex(JobOptions(), job => job.TableEntryReference.Equals(person.Job.TableEntryReference));
                case Category.Age: return Mathf.Clamp((person.Age - _youngest) / 10, 0, _ages.Length - 1);
                case Category.Hand: return person.Hand;
                case Category.Feature: return NONE;
                default: return person.Gender;
            }
        }
    }
}

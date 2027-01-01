using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>날짜 순서로 놓은 사건 목록에서 오늘 맡은 사건을 알려 준다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/사건 달력", fileName = "CaseCalendar")]
    public sealed class CaseCalendar : ScriptableObject
    {
        private const int NOT_STARTED = -1;

        internal enum DepartureState { None, Anonymous, Identified }

        private static readonly HashSet<int> _inspectedStaff = new HashSet<int>();
        private static string[] _notes = Array.Empty<string>();
        internal static int Hypothesis { get; private set; } = -1;
        internal static DepartureState Departure { get; private set; }
        internal static DateTime? DepartureTime { get; private set; }
        // 씬을 다시 불러도 남는 오늘의 번호. 제목 화면을 거치지 않았으면 정해지지 않은 상태다.
        private static int _today = NOT_STARTED;
        // 오늘 맡은 눈 가운데 지금 보는 눈의 번호.
        private static int _case;

        [Header("날짜 순서")]
        [SerializeField] private CaseDay[] _days = new CaseDay[0];
        [Tooltip("수사실 씬만 열어 재생할 때 시작할 날. 제목 화면에서 시작하면 늘 1일차다")]
        [SerializeField, Min(1)] private int _startDay = 1;
        [Tooltip("수사실 씬만 열어 재생할 때 날짜 순서 대신 열어 볼 날. 마치면 1일차로 이어진다. 평소에는 비워 둔다")]
        [SerializeField] private CaseDay _trialDay;

        // 저장할 때보다 날이 적은 판에서도 열리게 있는 날 안으로 맞춘다.
        private int Index => Mathf.Clamp(_today == NOT_STARTED ? _startDay - 1 : _today, 0, _days.Length - 1);
        private bool OnTrial => _today == NOT_STARTED && _trialDay != null;
        /// <summary>오늘의 첫 사건. 날짜와 인계처럼 그날의 눈이 함께 쓰는 글은 여기서 읽는다</summary>
        internal CaseDay Today => OnTrial ? _trialDay : _days[Index];
        /// <summary>첫날부터 오늘까지의 날</summary>
        internal IEnumerable<CaseDay> DaysSoFar => OnTrial ? new[] { _trialDay } : _days.Take(Index + 1);
        /// <summary>오늘 맡은 사건 가운데 지금 보는 사건</summary>
        internal CaseDay Current => CaseAt(_case);
        internal int CaseIndex => _case;
        internal int CaseCount => Today.Others.Length + 1;
        internal bool SharedMap => Today.SharedMap;
        internal bool HasNext => OnTrial || Index + 1 < _days.Length;

        /// <summary>지금 보는 사건이 바뀌면 알린다.</summary>
        internal event Action CaseChanged;

        /// <summary>재생을 시작할 때마다 날짜와 사건 번호, 조직도 조사 기록과 수첩을 초기화한다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ResetForNewGame();
            _today = NOT_STARTED;
        }

        /// <summary>새 게임을 시작할 때 1일차 첫 사건으로 돌아가고 퇴실 단계, 조직도 조사 기록과 수첩을 비운다.</summary>
        internal static void ResetForNewGame()
        {
            _today = _case = 0;
            Departure = DepartureState.None;
            DepartureTime = null;
            Hypothesis = -1;
            _inspectedStaff.Clear();
            _notes = Array.Empty<string>();
        }

        /// <summary>조직도 직원 배열의 0부터 시작하는 순번 index를 조사 기록에 한 번만 추가한다.</summary>
        internal static void InspectStaff(int index)
        {
            if (index >= 0) _inspectedStaff.Add(index);
        }

        /// <summary>조직도 직원 배열의 순번 index에 해당하는 사람을 조사했는지 반환한다.</summary>
        internal static bool HasInspectedStaff(int index) => _inspectedStaff.Contains(index);

        /// <summary>
        /// 저장 파일에서 해당 날짜의 첫 사건과 조직도 조사 기록, 수첩, 퇴실 단계를 복원한다.
        /// 저장이 없으면 아무것도 바꾸지 않는다.
        /// </summary>
        internal static void ContinueSaved()
        {
            if (!CaseSave.TryLoad(out int day, out int[] inspectedStaff, out string[] notes, out int hypothesis, out var departure, out var time)) return;
            _notes = notes;
            Departure = departure;
            DepartureTime = time;
            _today = day;
            _case = 0;
            _inspectedStaff.Clear();
            foreach (int index in inspectedStaff) InspectStaff(index);
            Hypothesis = HasInspectedStaff(hypothesis) ? hypothesis : -1;
        }

        /// <summary>직원 순번 index를 내 가설로 표시하고 같은 사람을 다시 고르면 표시를 지워 저장한다.</summary>
        internal static void ToggleHypothesis(int index)
        {
            Hypothesis = Hypothesis == index ? -1 : index;
            SaveProgress();
        }

        /// <summary>본인 확인이 끝난 문 앞의 단말 시각 time을 수첩과 함께 저장한다.</summary>
        internal static void SaveDeparture(DateTime time)
        {
            Departure = DepartureState.Identified;
            DepartureTime = time;
            SaveProgress();
        }

        /// <summary>타이틀에서 시작한 게임의 날짜와 조사 기록, 메모, 가설, 퇴실 단계를 함께 저장한다.</summary>
        private static void SaveProgress()
        {
            if (_today != NOT_STARTED) CaseSave.Store(_today, _inspectedStaff.ToArray(), _notes, Hypothesis, Departure, DepartureTime);
        }

        internal static int NoteCount => _notes.Length;

        /// <summary>괴이 순번 index에 남긴 개인 메모를 반환한다. 수첩이 없는 이전 저장은 빈 글로 연다.</summary>
        internal static string Note(int index) => index < _notes.Length ? _notes[index] ?? "" : "";

        /// <summary>괴이 순번 index에 note를 기록하고 타이틀에서 시작한 게임은 현재 사건을 이어 할 수 있게 저장한다.</summary>
        internal static void WriteNote(int index, string note)
        {
            if (index >= _notes.Length) Array.Resize(ref _notes, index + 1);
            _notes[index] = note;
            SaveProgress();
        }

        /// <summary>다음 날 첫 사건으로 넘어가며 날짜와 조사한 직원 순번, 수첩을 저장한다. 시험 삼아 연 날은 저장하지 않는다.</summary>
        internal void Advance()
        {
            bool trial = OnTrial;
            Departure = DepartureState.None;
            DepartureTime = null;
            _today = trial ? 0 : Index + 1;
            _case = 0;
            if (!trial) SaveProgress();
        }

        /// <summary>오늘 맡은 순서 index의 사건을 반환한다.</summary>
        internal CaseDay CaseAt(int index) => index == 0 ? Today : Today.Others[index - 1];

        /// <summary>사건 day의 지도와 출동을 맡는 사건을 반환한다. 지도를 함께 쓰는 날이면 늘 첫 사건이다.</summary>
        internal CaseDay MapCaseOf(CaseDay day) => SharedMap ? Today : day;

        /// <summary>지금 보는 사건을 순서 index의 사건으로 바꾸고 알린다.</summary>
        internal void SelectCase(int index)
        {
            _case = index;
            CaseChanged?.Invoke();
        }
    }
}

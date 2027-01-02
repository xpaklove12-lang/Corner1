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
        // 범인의 얼굴에서 상처를 찾은 것을 단서와 함께 저장할 때 쓰는 이름. 사건 번호와 겹치지 않는다.
        private const string WOUND = "wound";

        // 씬을 다시 불러도 남는 오늘의 번호. 제목 화면을 거치지 않았으면 정해지지 않은 상태다.
        private static int _today = NOT_STARTED;
        // 오늘 맡은 눈 가운데 지금 보는 눈의 번호.
        private static int _case;
        // 오늘 헛걸음한 횟수와 전날의 횟수.
        private static int _misses;
        private static int _missesYesterday;
        // 이번 게임에서 시범을 마쳤는지.
        private static bool _practiced;
        // 이제까지 단서를 찾은 눈의 사건 번호.
        private static readonly HashSet<string> _clues = new HashSet<string>();
        private static readonly HashSet<string> _checkedPhotos = new HashSet<string>();
        // 찾은 단서를 적지 않던 저장이나 수사실 씬만 연 재생처럼, 지난 날의 단서를 모두 찾은 것으로 볼지.
        private static bool _pastCluesKept = true;
#if UNITY_EDITOR
        private static bool _debugSession;
#endif

        [Header("날짜 순서")]
        [SerializeField] private CaseDay[] _days = new CaseDay[0];
        [Tooltip("1일차를 시작하기 전에 장비를 익히는 시범. 비우면 바로 1일차가 시작된다")]
        [SerializeField] private CaseDay _practice;
        [Tooltip("수사실 씬만 열어 재생할 때 시작할 날. 제목 화면에서 시작하면 늘 1일차다")]
        [SerializeField, Min(1)] private int _startDay = 1;
        [Tooltip("수사실 씬만 열어 재생할 때 날짜 순서 대신 열어 볼 날. 마치면 1일차로 이어진다. 평소에는 비워 둔다")]
        [SerializeField] private CaseDay _trialDay;

        // 저장할 때보다 날이 적은 판에서도 열리게 있는 날 안으로 맞춘다.
        private int Index => Mathf.Clamp(_today == NOT_STARTED ? _startDay - 1 : _today, 0, _days.Length - 1);
        private bool OnTrial => _today == NOT_STARTED && _trialDay != null;
        private bool Practicing => _practice && !_practiced && !OnTrial && Index == 0;
        /// <summary>날짜 순서에서 오늘에 해당하는 사건. 시범을 하는 동안에도 1일차다</summary>
        private CaseDay Listed => OnTrial ? _trialDay : _days[Index];
        /// <summary>오늘의 첫 사건. 날짜와 인계처럼 그날의 눈이 함께 쓰는 글은 여기서 읽는다. 시범을 하는 동안에는 시범이다</summary>
        internal CaseDay Today => Practicing ? _practice : Listed;
        /// <summary>첫날부터 오늘까지의 날. 시범은 들어 있지 않다</summary>
        internal IEnumerable<CaseDay> DaysSoFar => OnTrial ? new[] { _trialDay } : _days.Take(Index + 1);
        /// <summary>오늘 맡은 사건 가운데 지금 보는 사건</summary>
        internal CaseDay Current => CaseAt(_case);
        internal int CaseIndex => _case;
        internal int CaseCount => Today.Others.Length + 1;
        internal bool SharedMap => Today.SharedMap;
        /// <summary>전날 헛걸음한 횟수. 첫날이거나 알 수 없으면 0이다</summary>
        internal int MissesYesterday => _missesYesterday;
        /// <summary>범인의 얼굴에 새로 난 상처를 찾아 몽타주에 그려 넣었는지</summary>
        internal static bool WoundFound => _clues.Contains(WOUND);
        internal bool HasNext => OnTrial || Index + 1 < _days.Length;

        /// <summary>지금 보는 사건이 바뀌면 알린다.</summary>
        internal event Action CaseChanged;

        /// <summary>에디터에서 재생할 때마다 오늘의 번호를 정해지지 않은 상태로 되돌린다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
#if UNITY_EDITOR
            _debugSession = false;
#endif
            _today = NOT_STARTED;
            _case = _misses = _missesYesterday = 0;
            _practiced = false;
            _clues.Clear();
            _checkedPhotos.Clear();
            _pastCluesKept = true;
        }

        /// <summary>새 게임을 시작할 때 오늘을 시범부터 하는 1일차로 되돌리고 헛걸음한 횟수와 찾은 단서를 지운다.</summary>
        internal static void ResetForNewGame()
        {
#if UNITY_EDITOR
            _debugSession = false;
#endif
            _today = _case = _misses = _missesYesterday = 0;
            _practiced = false;
            _clues.Clear();
            _checkedPhotos.Clear();
            _pastCluesKept = false;
        }

        /// <summary>시범을 마친 것으로 남겨 오늘의 사건을 1일차로 바꾸고 알린다.</summary>
        internal void EndPractice()
        {
            _practiced = true;
            SelectCase(0);
        }

        /// <summary>날 day가 오늘보다 앞선 날이면 참을 반환한다. 시범을 하는 동안 1일차는 지난 날이 아니다.</summary>
        internal bool IsPast(CaseDay day) => day != Listed && !Listed.Others.Contains(day);

        /// <summary>
        /// 저장된 날을 오늘로 삼고 첫 사건부터 보게 한다. 저장이 없으면 아무것도 바꾸지 않는다.
        /// 저장 파일을 사용하며, _today와 _case, 헛걸음한 횟수, 찾은 단서를 바꾼다.
        /// </summary>
        internal static void ContinueSaved()
        {
            if (!CaseSave.TryLoad(out int day, out int misses, out string[] clues, out string[] checkedPhotos)) return;
#if UNITY_EDITOR
            _debugSession = false;
#endif
            _today = day;
            _case = _misses = 0;
            _missesYesterday = misses;
            _clues.Clear();
            _checkedPhotos.Clear();
            _pastCluesKept = clues == null;
            if (clues != null) _clues.UnionWith(clues);
            if (checkedPhotos != null) _checkedPhotos.UnionWith(checkedPhotos);
        }

        /// <summary>눈 day에서 까마귀의 단서를 찾았으면 참을 반환한다.</summary>
        internal bool HasClue(CaseDay day) => _clues.Contains(day.Number) || (_pastCluesKept && IsPast(day));

        /// <summary>눈 day에서 까마귀의 단서를 찾은 것으로 남긴다.</summary>
        internal void KeepClue(CaseDay day) => _clues.Add(day.Number);

        /// <summary>범인의 얼굴에서 상처를 찾은 것으로 남긴다.</summary>
        internal void KeepWound() => _clues.Add(WOUND);

        /// <summary>오늘까지의 눈 가운데 몽타주를 얻는 눈을 반환한다. 없으면 null이다.</summary>
        internal CaseDay MontageDay() => DaysSoFar.SelectMany(day => day.Others.Prepend(day))
            .FirstOrDefault(day => day.CrowShot?.Clue.Source == CaseDay.ClueSource.Montage);

        /// <summary>사건 day의 number번째 사진에서 분석을 마친 적이 있는지 반환한다.</summary>
        internal static bool WasChecked(CaseDay day, int number) => _checkedPhotos.Contains($"{day.Number}/{number}");

        /// <summary>사건 day의 number번째 사진을 조사한 것으로 기록한다.</summary>
        internal static void MarkChecked(CaseDay day, int number) => _checkedPhotos.Add($"{day.Number}/{number}");

        /// <summary>오늘 헛걸음한 횟수에 change를 더한다. 수사를 다시 하면 음수로 되돌린다.</summary>
        internal void CountMisses(int change) => _misses += change;

        /// <summary>오늘을 다음 날로 넘기고 첫 사건부터 보게 한다. 넘어간 날과 오늘 헛걸음한 횟수, 찾은 단서를 저장하되, 시험 삼아 연 날에서 넘어가면 저장하지 않는다.</summary>
        internal void Advance()
        {
            bool trial = OnTrial;
            // 넘어가면 오늘도 지난 날이 되므로, 지금까지 찾은 것만 먼저 적어 둔다.
            _clues.UnionWith(DaysSoFar.SelectMany(day => day.Others.Prepend(day)).Where(HasClue).Select(day => day.Number).ToArray());
            _pastCluesKept = false;
            _today = trial ? 0 : Index + 1;
            _case = 0;
            _missesYesterday = trial ? 0 : _misses;
            _misses = 0;
#if UNITY_EDITOR
            if (_debugSession) return;
#endif
            if (!trial) CaseSave.Store(_today, _missesYesterday, _clues.ToArray(), _checkedPhotos.ToArray());
        }

#if UNITY_EDITOR
        internal IReadOnlyList<CaseDay> DebugDays => _days;
        internal bool HasPractice => _practice != null;

        /// <summary>선택한 날짜 index의 첫 사건으로 옮긴다. 음수는 시범이다. 지난 날의 단서는 비우고 자동 저장은 멈춘다.</summary>
        internal void StartDebugDay(int index)
        {
            ResetStatics();
            _today = Mathf.Max(0, index);
            _practiced = index >= 0;
            _debugSession = true;
            _pastCluesKept = false;
        }
#endif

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

using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기에 놓인 기계눈 가운데 어떤 눈에 들어갔고 어떤 눈을 마쳤는지, 눈마다 어떤 카테고리 값을 골라 검색했고 누구의 눈이라고 적었는지, 눈이 도착하기 전 동료와의 장면이 어디까지 왔는지, 나중에 오는 새 눈을 받았는지를 씬이 바뀌어도 기억한다.
    /// </summary>
    public static class EyeReaderProgress
    {
        /// <summary>눈이 도착하기 전 동료가 찾아오는 장면이 어디까지 왔는지</summary>
        public enum BriefingStage { NotStarted, Practicing, Done }

        private const int NONE = -1;

        private static readonly HashSet<int> _done = new HashSet<int>();
        private static readonly Dictionary<int, string> _owners = new Dictionary<int, string>();
        private static readonly HashSet<int> _searched = new HashSet<int>();
        private static readonly HashSet<int> _readingsSeen = new HashSet<int>();
        private static readonly HashSet<int> _memorySeen = new HashSet<int>();
        private static readonly Dictionary<int, int[]> _picks = new Dictionary<int, int[]>();
        private static int _entered = NONE;

        /// <summary>눈이 도착하기 전 동료가 찾아오는 장면이 어디까지 왔는지. 연습하러 씬을 떠났다 와도 이어 간다</summary>
        public static BriefingStage Briefing { get; set; }
        /// <summary>처음 온 눈들을 플레이어가 판독기에 넣었는지. 눈을 직접 넣는 씬에서만 쓴다</summary>
        public static bool ReceivedFirstEyes { get; set; }
        /// <summary>처음 온 눈들의 주인을 모두 찾은 뒤 오는 새 눈을 받았는지</summary>
        public static bool ReceivedNewEye { get; set; }
        /// <summary>주인이 명단에 없는 눈을 검색해 해당 없음을 끝까지 봤는지</summary>
        public static bool FoundUnlisted { get; set; }
        /// <summary>판독기에 음성추출 모듈이 끼워져 있는지</summary>
        public static bool HasVoiceModule { get; set; }
        /// <summary>새 눈들의 주인을 모두 찾은 뒤 동료가 찾아와 말했는지</summary>
        public static bool VisitedAfterVoices { get; set; }
        /// <summary>동료가 면담 기록과 함께 가져온 눈들을 받았는지</summary>
        public static bool ReceivedRecords { get; set; }
        /// <summary>면담 기록의 눈들의 주인을 모두 찾은 뒤 동료가 찾아와 말했는지</summary>
        public static bool VisitedAfterRecords { get; set; }
        /// <summary>음성추출 모듈을 받은 뒤 이름을 음성 기록에서 고르는지. 씬의 음성 기록 창이 정한다</summary>
        public static bool PicksNamesByVoice { get; set; } = true;
        /// <summary>이름을 음성 기록에서 고르는 때인지. 음성추출 모듈을 받은 뒤부터 면담 기록의 눈들을 받기 전까지이고, 음성 기록 창이 이름 고르기를 끈 씬에서는 아니다. 그 밖에는 명단과 기록부에서 고른다</summary>
        public static bool NamesByVoice => HasVoiceModule && !ReceivedRecords && PicksNamesByVoice;
        /// <summary>들어간 눈 번호. 들어간 눈이 없으면 -1이다</summary>
        public static int Entered => _entered;
        /// <summary>판독기의 창을 거쳐 미로에 들어와 있는지. 고른 기계눈이든 교보재든 참이고, 미로 씬을 바로 시작했으면 거짓이다</summary>
        public static bool CameFromReader => _entered != NONE || Briefing == BriefingStage.Practicing;
        /// <summary>들어간 눈의 단서들. 씬 문구 key이고, 판독기를 거치지 않았으면 비어 있다</summary>
        public static string[] CarriedClues { get; private set; } = new string[0];
        /// <summary>들어간 눈에서 판마다 얻는 조각 플래그. 조각이 정해지지 않은 눈이면 비어 있다</summary>
        public static string[] CarriedFragments { get; private set; } = new string[0];
        /// <summary>들어간 눈에서 차례로 푸는 미로들. 판독기에서 고른 눈이 아니면 비어 있다</summary>
        public static RingMazeStage[] CarriedMazes { get; private set; } = new RingMazeStage[0];
        /// <summary>들어간 눈에서 미로 대신 차례로 푸는 한붓그리기들. 미로를 푸는 눈이면 비어 있다</summary>
        public static IrisStrokeStage[] CarriedStrokes { get; private set; } = new IrisStrokeStage[0];
        /// <summary>들어간 눈에서 미로와 한붓그리기 대신 모으는 감각 조각들. 정해지지 않은 눈이면 null이다</summary>
        public static SenseSet CarriedSenses { get; private set; }

        /// <summary>
        /// Play를 새로 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 마친 눈, 적은 이름, 고른 카테고리 값, 검색한 눈, 동료와의 장면, 처음 온 눈과 새 눈, 음성추출 모듈을 받았는지, 들어간 눈과 미로에 넘긴 내용을 비운다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _done.Clear();
            _owners.Clear();
            _searched.Clear();
            _readingsSeen.Clear();
            _memorySeen.Clear();
            _picks.Clear();
            Briefing = BriefingStage.NotStarted;
            ReceivedFirstEyes = false;
            ReceivedNewEye = false;
            FoundUnlisted = false;
            HasVoiceModule = false;
            VisitedAfterVoices = false;
            ReceivedRecords = false;
            VisitedAfterRecords = false;
            _entered = NONE;
            CarryToMaze(new string[0], new string[0], new RingMazeStage[0], new IrisStrokeStage[0], null);
        }

        /// <summary>
        /// 새 게임을 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 마친 눈, 적은 이름, 고른 카테고리 값, 검색한 눈, 동료와의 장면, 처음 온 눈과 새 눈, 음성추출 모듈을 받았는지, 들어간 눈을 비운다.
        /// </summary>
        public static void ResetForNewGame() => ResetStatics();

        /// <summary>
        /// 그 눈을 마쳤는지 알려 준다.
        /// index(판독기 안의 눈 번호)를 사용하며, 마쳤으면 true를 반환한다.
        /// </summary>
        public static bool IsDone(int index) => _done.Contains(index);

        /// <summary>
        /// 그 눈의 주인으로 적은 이름을 알려 준다.
        /// index를 사용하며, 적은 이름(없으면 빈 글)을 반환한다.
        /// </summary>
        public static string OwnerOf(int index) => _owners.TryGetValue(index, out string owner) ? owner : "";

        /// <summary>
        /// 그 눈의 주인 이름을 적는다. 이미 적었으면 바꾼다.
        /// index와 owner(명단의 원래 이름)를 사용하며, 적은 이름을 바꾼다.
        /// </summary>
        public static void SetOwner(int index, string owner) => _owners[index] = owner;

        /// <summary>
        /// 그 눈에서 카테고리마다 고른 값을 알려 준다. 처음이면 모두 비어 있다.
        /// index와 count(카테고리 수)를 사용하며, 값 번호들(비웠으면 -1)을 반환한다.
        /// </summary>
        public static int[] PicksOf(int index, int count)
        {
            if (_picks.TryGetValue(index, out int[] picks)) return picks;
            picks = new int[count];
            for (int i = 0; i < count; i++) picks[i] = NONE;
            _picks[index] = picks;
            return picks;
        }

        /// <summary>
        /// 그 눈에서 고른 값이 바뀌어 다시 검색해야 한다고 기억한다.
        /// index를 사용하며, 검색한 눈을 바꾼다.
        /// </summary>
        public static void ClearSearched(int index) => _searched.Remove(index);

        /// <summary>
        /// 그 눈에서 고른 값으로 명단을 검색했는지 알려 준다.
        /// index를 사용하며, 검색했으면 true를 반환한다.
        /// </summary>
        public static bool IsSearched(int index) => _searched.Contains(index);

        /// <summary>
        /// 그 눈에서 고른 값으로 명단을 검색했다고 기억한다.
        /// index를 사용하며, 검색한 눈을 바꾼다.
        /// </summary>
        public static void MarkSearched(int index) => _searched.Add(index);

        /// <summary>
        /// 그 눈에서 읽어 터미널로 온 단서를 봤는지 알려 준다.
        /// index를 사용하며, 봤으면 true를 반환한다.
        /// </summary>
        public static bool AreReadingsSeen(int index) => _readingsSeen.Contains(index);

        /// <summary>
        /// 그 눈에서 읽어 터미널로 온 단서를 봤다고 기억한다.
        /// index를 사용하며, 단서를 본 눈을 바꾼다.
        /// </summary>
        public static void MarkReadingsSeen(int index) => _readingsSeen.Add(index);

        /// <summary>
        /// 이름을 맞히기 전에 그 눈의 죽기 전 기억을 끝까지 봤는지 알려 준다.
        /// index를 사용하며, 봤으면 true를 반환한다.
        /// </summary>
        public static bool IsMemorySeen(int index) => _memorySeen.Contains(index);

        /// <summary>
        /// 이름을 맞히기 전에 그 눈의 죽기 전 기억을 끝까지 봤다고 기억한다.
        /// index를 사용하며, 기억을 본 눈을 바꾼다.
        /// </summary>
        public static void MarkMemorySeen(int index) => _memorySeen.Add(index);

        /// <summary>
        /// 눈 속으로 들어간다고 기억한다.
        /// index를 사용하며, 들어간 눈을 바꾼다.
        /// </summary>
        public static void Enter(int index) => _entered = index;

        /// <summary>
        /// 미로 씬에 미로를 풀며 얻을 조각과 단서, 풀 미로들을 넘긴다.
        /// clues(씬 문구 key), fragments(판마다의 조각 플래그), mazes(차례로 풀 미로들), strokes(미로 대신 풀 한붓그리기들. 없으면 빈 목록), senses(둘 대신 모을 감각 조각. 없으면 null)를 사용하며, 넘긴 내용을 바꾼다.
        /// </summary>
        public static void CarryToMaze(string[] clues, string[] fragments, RingMazeStage[] mazes, IrisStrokeStage[] strokes, SenseSet senses)
        {
            CarriedSenses = senses;
            CarriedClues = clues;
            CarriedFragments = fragments;
            CarriedMazes = mazes;
            CarriedStrokes = strokes;
        }

        /// <summary>
        /// 눈 속에서 돌아왔으면 그 눈을 마친 것으로 적고 한 번만 알려 준다.
        /// index에 돌아온 눈 번호를 쓰고 들어간 눈을 비우며, 눈에서 돌아온 것이면 true를 반환한다.
        /// </summary>
        public static bool TakeReturned(out int index)
        {
            index = _entered;
            _entered = NONE;
            if (index == NONE) return false;
            _done.Add(index);
            return true;
        }
    }
}

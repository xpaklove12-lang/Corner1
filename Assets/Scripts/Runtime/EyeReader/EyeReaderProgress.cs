using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기에 놓인 기계눈 가운데 어떤 눈에 들어갔고 어떤 눈을 마쳤는지, 검색에 어떤 단서를 넣었고 누구의 눈이라고 적었는지를 씬이 바뀌어도 기억한다.
    /// </summary>
    public static class EyeReaderProgress
    {
        private const int NONE = -1;

        private static readonly HashSet<int> _done = new HashSet<int>();
        private static readonly Dictionary<int, string> _owners = new Dictionary<int, string>();
        // 눈마다 검색에 넣은 단서 번호
        private static readonly HashSet<(int eye, int clue)> _inserted = new HashSet<(int eye, int clue)>();
        private static int _entered = NONE;

        /// <summary>들어간 눈 번호. 들어간 눈이 없으면 -1이다</summary>
        public static int Entered => _entered;
        /// <summary>들어간 눈에서 나오던 마음의 소리. 씬 문구 key이고, 판독기를 거치지 않았으면 비어 있다</summary>
        public static string CarriedVoice { get; private set; } = "";
        /// <summary>들어간 눈의 단서들. 씬 문구 key이고, 판독기를 거치지 않았으면 비어 있다</summary>
        public static string[] CarriedClues { get; private set; } = new string[0];
        /// <summary>들어간 눈에서 판마다 얻는 조각 플래그. 조각이 정해지지 않은 눈이면 비어 있다</summary>
        public static string[] CarriedFragments { get; private set; } = new string[0];
        /// <summary>눈에 들어갈 때의 진행도 (0~1)</summary>
        public static float CarriedFrom { get; private set; }
        /// <summary>미로를 다 풀면 닿는 진행도 (0~1)</summary>
        public static float CarriedTo { get; private set; } = 1f;

        /// <summary>
        /// Play를 새로 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 마친 눈, 적은 이름, 넣은 단서, 들어간 눈과 미로에 넘긴 내용을 비운다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _done.Clear();
            _owners.Clear();
            _inserted.Clear();
            _entered = NONE;
            CarryToMaze("", new string[0], new string[0], 0f, 1f);
        }

        /// <summary>
        /// 새 게임을 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 마친 눈, 적은 이름, 넣은 단서, 들어간 눈을 비운다.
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
        /// 그 단서를 검색에 넣었는지 알려 준다.
        /// eye(눈 번호)와 clue(그 눈의 단서 번호)를 사용하며, 넣었으면 true를 반환한다.
        /// </summary>
        public static bool IsInserted(int eye, int clue) => _inserted.Contains((eye, clue));

        /// <summary>
        /// 그 단서를 검색에 넣는다.
        /// eye(눈 번호)와 clue(그 눈의 단서 번호)를 사용하며, 넣은 단서를 바꾼다.
        /// </summary>
        public static void InsertClue(int eye, int clue) => _inserted.Add((eye, clue));

        /// <summary>
        /// 눈 속으로 들어간다고 기억한다.
        /// index를 사용하며, 들어간 눈을 바꾼다.
        /// </summary>
        public static void Enter(int index) => _entered = index;

        /// <summary>
        /// 미로 씬의 기계에도 이어 보일 마음의 소리와 진행도, 미로를 풀며 얻을 조각과 단서를 넘긴다.
        /// voice와 clues(씬 문구 key), fragments(판마다의 조각 플래그), from(들어갈 때의 진행도), to(미로를 다 풀었을 때의 진행도)를 사용하며, 넘긴 내용을 바꾼다.
        /// </summary>
        public static void CarryToMaze(string voice, string[] clues, string[] fragments, float from, float to)
        {
            CarriedVoice = voice;
            CarriedClues = clues;
            CarriedFragments = fragments;
            CarriedFrom = from;
            CarriedTo = to;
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

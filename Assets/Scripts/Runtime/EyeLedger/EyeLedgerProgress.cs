using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 발견한 눈 기록부의 칸이 어디까지 채워졌는지 기억한다. 눈은 기록부 ID로 가리키며, 씬이 바뀌어도 이어 간다.
    /// 판독기에 놓였는지, 눈마다 눈 속에서 얻은 조각, 시신을 조사했는지, 주인을 맞혔는지와, 기록부를 마지막으로 연 뒤 새로 채워진 눈을 기억한다.
    /// </summary>
    public static class EyeLedgerProgress
    {
        private static readonly HashSet<string> _reading = new HashSet<string>();
        private static readonly HashSet<string> _fragments = new HashSet<string>();
        private static readonly Dictionary<string, List<string>> _found = new Dictionary<string, List<string>>();
        private static readonly HashSet<string> _bodies = new HashSet<string>();
        private static readonly HashSet<string> _approved = new HashSet<string>();
        private static readonly HashSet<string> _fresh = new HashSet<string>();

        /// <summary>칸이 바뀔 때마다 오르는 수. 기록부 창이 다시 쓸지 정하는 데 쓴다</summary>
        public static int Version { get; private set; }

        /// <summary>
        /// Play를 새로 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 판독기에 놓인 눈, 얻은 조각, 시신을 조사한 눈, 맞힌 눈, 새로 채워진 눈을 비운다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _reading.Clear();
            _fragments.Clear();
            _found.Clear();
            _bodies.Clear();
            _approved.Clear();
            _fresh.Clear();
            Version++;
        }

        /// <summary>
        /// 새 게임을 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 판독기에 놓인 눈, 얻은 조각, 시신을 조사한 눈, 맞힌 눈, 새로 채워진 눈을 비운다.
        /// </summary>
        public static void ResetForNewGame() => ResetStatics();

        /// <summary>
        /// 그 눈이 판독기에 놓인 적이 있는지 알려 준다.
        /// id(기록부 ID)를 사용하며, 놓인 적이 있으면 true를 반환한다.
        /// </summary>
        public static bool IsReading(string id) => _reading.Contains(id);

        /// <summary>
        /// 그 조각을 눈 속에서 얻었는지 알려 준다.
        /// fragment(조각 플래그)를 사용하며, 얻었으면 true를 반환한다.
        /// </summary>
        public static bool HasFragment(string fragment) => _fragments.Contains(fragment);

        /// <summary>
        /// 그 눈 속에서 얻은 조각들을 얻은 순서로 알려 준다.
        /// id를 사용하며, 조각 플래그들(없으면 빈 목록)을 반환한다.
        /// </summary>
        public static IReadOnlyList<string> FragmentsOf(string id) =>
            _found.TryGetValue(id, out List<string> found) ? found : (IReadOnlyList<string>)Array.Empty<string>();

        /// <summary>
        /// 그 눈 주인의 시신을 조사했는지 알려 준다.
        /// id를 사용하며, 조사했으면 true를 반환한다.
        /// </summary>
        public static bool HasBody(string id) => _bodies.Contains(id);

        /// <summary>
        /// 그 눈의 주인을 맞혔는지 알려 준다.
        /// id를 사용하며, 맞혔으면 true를 반환한다.
        /// </summary>
        public static bool IsApproved(string id) => _approved.Contains(id);

        /// <summary>
        /// 기록부를 마지막으로 연 뒤 그 눈의 칸이 새로 채워졌는지 알려 준다.
        /// id를 사용하며, 새로 채워졌으면 true를 반환한다.
        /// </summary>
        public static bool IsFresh(string id) => _fresh.Contains(id);

        /// <summary>
        /// 그 눈이 판독기에 놓였다고 기억한다. 처음이면 새로 채워진 눈으로 둔다.
        /// id를 사용하며, 놓인 눈과 새로 채워진 눈, Version을 바꾼다.
        /// </summary>
        public static void MarkReading(string id)
        {
            if (_reading.Add(id)) Touch(id);
        }

        /// <summary>
        /// 그 눈 속에서 얻은 조각을 기억한다. 새 조각이 있으면 새로 채워진 눈으로 둔다.
        /// id와 fragments(조각 플래그들)를 사용하며, 얻은 조각과 새로 채워진 눈, Version을 바꾼다.
        /// </summary>
        public static void AddFragments(string id, string[] fragments)
        {
            if (!_found.TryGetValue(id, out List<string> found)) _found[id] = found = new List<string>();
            bool added = false;
            foreach (string fragment in fragments)
            {
                if (found.Contains(fragment)) continue;
                found.Add(fragment);
                _fragments.Add(fragment);
                added = true;
            }
            if (added) Touch(id);
        }

        /// <summary>
        /// 그 눈 주인의 시신을 조사했다고 기억한다. 처음이면 새로 채워진 눈으로 둔다.
        /// id를 사용하며, 시신을 조사한 눈과 새로 채워진 눈, Version을 바꾼다.
        /// </summary>
        public static void AddBody(string id)
        {
            if (_bodies.Add(id)) Touch(id);
        }

        /// <summary>
        /// 그 눈의 주인을 맞혔다고 기억한다. 처음이면 새로 채워진 눈으로 둔다.
        /// id를 사용하며, 맞힌 눈과 새로 채워진 눈, Version을 바꾼다.
        /// </summary>
        public static void Approve(string id)
        {
            if (_approved.Add(id)) Touch(id);
        }

        /// <summary>
        /// 기록부를 열어 새로 채워진 칸을 보았다고 기억한다.
        /// 입력값은 없으며, 새로 채워진 눈을 비운다.
        /// </summary>
        public static void ClearFresh() => _fresh.Clear();

        /// <summary>
        /// 그 눈의 칸이 바뀌었다고 적는다.
        /// id를 사용하며, 새로 채워진 눈과 Version을 바꾼다.
        /// </summary>
        private static void Touch(string id)
        {
            _fresh.Add(id);
            Version++;
        }
    }
}

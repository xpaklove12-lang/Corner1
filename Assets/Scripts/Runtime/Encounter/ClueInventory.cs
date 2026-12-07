using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 단서 칸에 든 단서(주운 미로 파편과 조합으로 만든 구슬)를 관리한다.
    /// 단서의 이름, 글, 색, 쓴 단서, 조합 재료인지와 조각 크기를 알려 준다. 만남 묶음이 하나를 가지고, UI는 디렉터의 Inventory로 읽는다.
    /// </summary>
    public class ClueInventory
    {
        /// <summary>두 구슬을 조합할 때의 계기. 뒤에 두 단서 플래그를 +로 이어 붙인다(순서 상관없음)</summary>
        public const string TRIGGER_COMBINE = "combine:";

        private readonly Func<MemoryFragment[]> _fragments;
        private readonly Func<DialogueScript> _script;

        // 구슬 홈이나 조합에 써서 단서 칸에서 사라진 단서
        private readonly HashSet<string> _consumed = new HashSet<string>();
        // 조합으로 만든 구슬과 그 색
        private readonly List<string> _madeKeys = new List<string>();
        private readonly Dictionary<string, Color> _madeKeyColors = new Dictionary<string, Color>();
        // 단서별 조각 크기와 그 값을 계산한 대화. 대화가 바뀌면 다시 계산한다.
        private readonly Dictionary<string, float> _portionCache = new Dictionary<string, float>();
        private DialogueScript _portionScript;
        // 단서 칸에 보일 단서 목록과 플래그별 파편
        private readonly List<string> _clueList = new List<string>();
        private readonly Dictionary<string, MemoryFragment> _fragmentByFlag = new Dictionary<string, MemoryFragment>();

        /// <summary>단서 칸에 단서(주운 파편이나 조합한 구슬)가 새로 들어올 때. 단서 플래그를 넘긴다</summary>
        public event Action<string> ClueAdded;

        /// <summary>
        /// 단서 칸을 만든다.
        /// fragments(지금 손님의 미로 파편들을 주는 함수)와 script(지금 손님의 대화를 주는 함수)를 사용한다.
        /// </summary>
        public ClueInventory(Func<MemoryFragment[]> fragments, Func<DialogueScript> script)
        {
            _fragments = fragments;
            _script = script;
        }

        /// <summary>
        /// 단서 칸에 단서가 새로 들어왔다고 알린다.
        /// flag를 사용하며, ClueAdded를 부른다.
        /// </summary>
        public void NotifyAdded(string flag) => ClueAdded?.Invoke(flag);

        /// <summary>
        /// 쓴 단서와 조합한 구슬을 모두 지운다. 상담을 처음부터 다시 할 때 쓴다.
        /// 입력값은 없으며, 쓴 단서와 조합한 구슬 목록을 비운다.
        /// </summary>
        public void Clear()
        {
            _consumed.Clear();
            _madeKeys.Clear();
            _madeKeyColors.Clear();
        }

        /// <summary>
        /// 단서 칸에 보일 단서 플래그 목록을 만든다. 주운 미로 파편(씬 순서) 뒤에 조합으로 만든 구슬(만든 순서)이 오고, 쓴 단서는 뺀다.
        /// 파편들과 조합한 구슬, 쓴 단서를 사용하며, 다시 채운 목록을 반환하고 플래그별 파편을 다시 채운다.
        /// </summary>
        public IReadOnlyList<string> Clues()
        {
            _clueList.Clear();
            _fragmentByFlag.Clear();
            foreach (MemoryFragment f in _fragments())
            {
                _fragmentByFlag[f.Flag] = f;
                if (f.Collected && !_consumed.Contains(f.Flag)) _clueList.Add(f.Flag);
            }
            foreach (string k in _madeKeys)
                if (!_consumed.Contains(k)) _clueList.Add(k);
            return _clueList;
        }

        /// <summary>
        /// 단서 플래그의 미로 파편을 찾는다. 조합으로 만든 구슬이면 null이다.
        /// flag와 플래그별 파편(없으면 파편들)을 사용하며, 파편 또는 null을 반환한다.
        /// </summary>
        public MemoryFragment ClueFragment(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return null;
            if (_fragmentByFlag.TryGetValue(flag, out MemoryFragment f)) return f;
            foreach (MemoryFragment m in _fragments()) if (m.Flag == flag) return m;
            return null;
        }

        /// <summary>
        /// 단서의 이름을 가져온다. 파편이면 파편 이름, 조합한 구슬이면 Flags.csv의 title이다.
        /// flag를 사용하며, 이름을 반환한다.
        /// </summary>
        public string ClueTitle(string flag)
        {
            MemoryFragment f = ClueFragment(flag);
            return f != null ? f.Title : Flags.TitleOf(flag) ?? flag;
        }

        /// <summary>
        /// 단서의 설명 글을 가져온다. 파편이면 파편 글, 조합한 구슬이면 Flags.csv의 text다.
        /// flag를 사용하며, 설명 글을 반환한다.
        /// </summary>
        public string ClueText(string flag)
        {
            MemoryFragment f = ClueFragment(flag);
            return f != null ? f.Text : Flags.TextOf(flag) ?? "";
        }

        /// <summary>
        /// 단서 구슬의 색을 가져온다. 파편이면 미로 속 빛 색, 조합한 구슬이면 조합한 두 구슬 색을 섞은 색이다.
        /// flag를 사용하며, 색을 반환한다.
        /// </summary>
        public Color ClueColor(string flag)
        {
            MemoryFragment f = ClueFragment(flag);
            if (f != null) return f.Tint;
            return _madeKeyColors.TryGetValue(flag, out Color c) ? c : Color.white;
        }

        /// <summary>
        /// 단서 구슬의 색을 계산한다. 파편이나 이미 만든 구슬은 그 색이고, 아직 만들지 않은 구슬은 그 구슬을 만드는 조합 장면의 두 단서 색을 섞는다.
        /// flag와 depth(조합을 거슬러 올라간 횟수)를 사용하며, 색을 반환한다.
        /// </summary>
        public Color KeyColorOf(string flag, int depth = 0)
        {
            if (ClueFragment(flag) != null || _madeKeyColors.ContainsKey(flag) || depth > 8) return ClueColor(flag);
            DialogueScript s = _script();
            if (s == null) return Color.white;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_COMBINE) || !n.Choices.Exists(c => Array.IndexOf(c.Set, flag) >= 0)) continue;
                string[] pair = n.Trigger.Substring(TRIGGER_COMBINE.Length).Split('+');
                if (pair.Length == 2) return Color.Lerp(KeyColorOf(pair[0], depth + 1), KeyColorOf(pair[1], depth + 1), 0.5f);
            }
            return Color.white;
        }

        /// <summary>
        /// 단서를 구슬 홈이나 조합에 써서 단서 칸에서 사라졌는지 판단한다.
        /// flag를 사용하며, 쓴 단서면 true를 반환한다.
        /// </summary>
        public bool IsConsumed(string flag) => _consumed.Contains(flag);

        /// <summary>
        /// 단서를 써서 단서 칸에서 뺀다.
        /// flag를 사용하며, 쓴 단서 목록을 바꾼다.
        /// </summary>
        public void Consume(string flag) => _consumed.Add(flag);

        /// <summary>
        /// 이미 조합으로 만든 구슬인지 판단한다.
        /// flag를 사용하며, 만든 구슬이면 true를 반환한다.
        /// </summary>
        public bool IsMade(string flag) => _madeKeys.Contains(flag);

        /// <summary>
        /// 두 단서를 써서 만든 구슬을 단서 칸에 넣는다. 구슬 색은 두 단서 색을 섞은 색이다.
        /// made(만든 구슬 플래그), a와 b(쓴 두 단서)를 사용하며, 쓴 단서와 조합한 구슬 목록, 구슬 색을 바꾼다.
        /// </summary>
        public void AddCombined(string made, string a, string b)
        {
            _madeKeyColors[made] = Color.Lerp(ClueColor(a), ClueColor(b), 0.5f);
            _consumed.Add(a);
            _consumed.Add(b);
            _madeKeys.Add(made);
        }

        /// <summary>
        /// 단서가 다른 단서와 합쳐야 하는 반쪽 구슬인지 판단한다. 어떤 combine 계기 장면의 두 단서 중 하나면 반쪽이고, 아니면 처음부터 온전한 구슬이다.
        /// flag와 대화 장면을 사용하며, 조합 재료면 true를 반환한다.
        /// </summary>
        public bool NeedsCombining(string flag)
        {
            DialogueScript s = _script();
            if (s == null || string.IsNullOrEmpty(flag)) return false;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_COMBINE)) continue;
                if (Array.IndexOf(n.Trigger.Substring(TRIGGER_COMBINE.Length).Split('+'), flag) >= 0) return true;
            }
            return false;
        }

        /// <summary>
        /// 단서 구슬이 문 구슬 하나의 몇 분의 몇 조각인지 계산한다. combine 계기 장면을 따라 더는 재료가 아닌 구슬까지 올라가,
        /// 그 구슬과 이 단서에 든 바닥 단서 수의 비로 정한다.
        /// flag와 대화 장면을 사용하며, 조각 크기(0~1, 1이면 온전한 구슬)를 반환하고 계산값을 기억한다.
        /// </summary>
        public float CluePortion(string flag)
        {
            DialogueScript s = _script();
            if (s == null || string.IsNullOrEmpty(flag)) return 1f;
            if (_portionScript != s)
            {
                _portionCache.Clear();
                _portionScript = s;
            }
            if (_portionCache.TryGetValue(flag, out float portion)) return portion;
            string root = flag;
            // 데이터가 돌고 돌아도 멈추게 거슬러 오르는 횟수를 막는다.
            for (int depth = 0; depth < 64; depth++)
            {
                string made = CombineResultOf(s, root);
                if (made == null) break;
                root = made;
            }
            portion = root == flag ? 1f : Mathf.Clamp01((float)LeafClueCount(s, flag, 0) / LeafClueCount(s, root, 0));
            _portionCache[flag] = portion;
            return portion;
        }

        /// <summary>
        /// 조합으로 만든 구슬의 문장을 찾는다. 그 구슬을 만드는 combine 계기 장면의 맞는 답 글이다.
        /// made(만든 구슬 플래그)와 대화 장면을 사용하며, 맞는 답 글을 반환한다. 조합으로 만드는 구슬이 아니면 null이다.
        /// </summary>
        public string MadeText(string made)
        {
            DialogueScript s = _script();
            if (s == null || string.IsNullOrEmpty(made)) return null;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_COMBINE)) continue;
                DialogueScript.Choice c = n.Choices.Find(x => Array.IndexOf(x.Set, made) >= 0);
                if (c != null) return c.Text;
            }
            return null;
        }

        /// <summary>
        /// 단서를 재료로 쓰는 combine 계기 장면을 찾아 그 조합으로 만들어지는 구슬을 찾는다.
        /// s(대화 장면)와 flag를 사용하며, 만들어지는 구슬 플래그를 반환한다. 재료가 아니면 null이다.
        /// </summary>
        private static string CombineResultOf(DialogueScript s, string flag)
        {
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_COMBINE)) continue;
                if (Array.IndexOf(n.Trigger.Substring(TRIGGER_COMBINE.Length).Split('+'), flag) < 0) continue;
                foreach (DialogueScript.Choice c in n.Choices)
                    if (c.Set.Length > 0) return c.Set[0];
            }
            return null;
        }

        /// <summary>
        /// 구슬 하나에 든 바닥 단서(조합으로 만들지 않은 단서) 수를 센다. 조합으로 만드는 구슬이면 그 combine 계기 장면의 두 재료에 든 수를 더한다.
        /// s(대화 장면), flag, depth(거슬러 내려간 횟수)를 사용하며, 바닥 단서 수를 반환한다.
        /// </summary>
        private static int LeafClueCount(DialogueScript s, string flag, int depth)
        {
            if (depth > 64) return 1;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_COMBINE) || !n.Choices.Exists(c => Array.IndexOf(c.Set, flag) >= 0)) continue;
                string[] pair = n.Trigger.Substring(TRIGGER_COMBINE.Length).Split('+');
                if (pair.Length == 2) return LeafClueCount(s, pair[0], depth + 1) + LeafClueCount(s, pair[1], depth + 1);
            }
            return 1;
        }
    }
}

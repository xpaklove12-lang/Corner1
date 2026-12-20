using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 상담 기록의 상태. 만난 사람 순서, 이름을 아는 사람, 사람마다 쓴 글자 수, 실패로 끝난 상담 칸을 담는다.
    /// 씬을 넘어가도 남고, Play를 새로 시작하면 지운다.
    /// </summary>
    public static class HologramRecords
    {
        private static readonly List<HologramProfile> _met = new List<HologramProfile>();
        private static readonly Dictionary<HologramProfile, int> _written = new Dictionary<HologramProfile, int>();
        // 저장 누름으로 확정한 글자 수를 쓴 글자 수와 따로 둔다.
        private static readonly Dictionary<HologramProfile, int> _saved = new Dictionary<HologramProfile, int>();
        private static readonly Dictionary<HologramProfile, int> _consulted = new Dictionary<HologramProfile, int>();
        private static readonly Dictionary<(HologramProfile, int), string> _variants = new Dictionary<(HologramProfile, int), string>();
        private static readonly Dictionary<(HologramProfile, int), string> _notes = new Dictionary<(HologramProfile, int), string>();
        private static readonly HashSet<HologramProfile> _nameKnown = new HashSet<HologramProfile>();
        private static readonly List<string> _clueOrder = new List<string>();
        // 사람마다 실패로 끝난 상담 칸 번호
        private static readonly Dictionary<HologramProfile, HashSet<int>> _failedSlots = new Dictionary<HologramProfile, HashSet<int>>();

        /// <summary>상담 기록 상태 전체를 복사해 둔 것. 지금 씬을 처음부터 다시 할 때 되돌리는 데 쓴다.</summary>
        public class State
        {
            public List<HologramProfile> Met { get; } = new List<HologramProfile>(_met);
            public Dictionary<HologramProfile, int> Written { get; } = new Dictionary<HologramProfile, int>(_written);
            public Dictionary<HologramProfile, int> Saved { get; } = new Dictionary<HologramProfile, int>(_saved);
            public Dictionary<HologramProfile, int> Consulted { get; } = new Dictionary<HologramProfile, int>(_consulted);
            public HashSet<HologramProfile> NameKnown { get; } = new HashSet<HologramProfile>(_nameKnown);
            public List<string> ClueOrder { get; } = new List<string>(_clueOrder);
            public Dictionary<HologramProfile, HashSet<int>> FailedSlots { get; } = CopyFailed(_failedSlots);
            public Dictionary<(HologramProfile, int), string> Variants { get; } = new Dictionary<(HologramProfile, int), string>(_variants);
            public Dictionary<(HologramProfile, int), string> Notes { get; } = new Dictionary<(HologramProfile, int), string>(_notes);
        }

        /// <summary>만난 순서대로 놓인 사람들</summary>
        public static IReadOnlyList<HologramProfile> Met => _met;

        /// <summary>가장 최근에 만난 사람 (없으면 null)</summary>
        public static HologramProfile LastMet => _met.Count > 0 ? _met[_met.Count - 1] : null;

        /// <summary>
        /// Play를 새로 시작할 때 상태를 처음으로 돌린다.
        /// 입력값은 없으며, _met, _written, _saved, _consulted, _nameKnown을 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _met.Clear();
            _written.Clear();
            _saved.Clear();
            _consulted.Clear();
            _variants.Clear();
            _notes.Clear();
            _nameKnown.Clear();
            _clueOrder.Clear();
            _failedSlots.Clear();
        }

        /// <summary>
        /// 새 게임을 시작할 때 상담 기록 상태를 모두 지운다.
        /// 입력값은 없으며, 만난 사람, 쓴 줄, 저장, 상담 수, 이름, 단서 순서, 실패 칸을 비운다.
        /// </summary>
        public static void ResetForNewGame() => ResetStatics();

        /// <summary>
        /// 지금 상담 기록 상태 전체를 복사해 가져온다.
        /// 모든 상담 기록 상태를 사용하며, 복사한 상태를 반환한다.
        /// </summary>
        public static State Snapshot() => new State();

        /// <summary>
        /// 상담 기록 상태 전체를 복사해 둔 상태로 되돌린다.
        /// saved를 사용하며, 모든 상담 기록 상태를 바꾼다.
        /// </summary>
        public static void Restore(State saved)
        {
            _met.Clear();
            _met.AddRange(saved.Met);
            Refill(_written, saved.Written);
            Refill(_saved, saved.Saved);
            Refill(_consulted, saved.Consulted);
            _variants.Clear();
            foreach (var pair in saved.Variants) _variants.Add(pair.Key, pair.Value);
            _notes.Clear();
            foreach (var pair in saved.Notes) _notes.Add(pair.Key, pair.Value);
            _nameKnown.Clear();
            _nameKnown.UnionWith(saved.NameKnown);
            _clueOrder.Clear();
            _clueOrder.AddRange(saved.ClueOrder);
            _failedSlots.Clear();
            foreach (KeyValuePair<HologramProfile, HashSet<int>> pair in CopyFailed(saved.FailedSlots)) _failedSlots.Add(pair.Key, pair.Value);
        }

        /// <summary>
        /// 사람의 한 상담 칸을 실패로 끝난 상담으로 적는다.
        /// profile과 slot을 사용하며, _failedSlots를 바꾼다.
        /// </summary>
        public static void MarkFailed(HologramProfile profile, int slot)
        {
            if (profile == null) return;
            if (!_failedSlots.TryGetValue(profile, out HashSet<int> slots)) _failedSlots[profile] = slots = new HashSet<int>();
            slots.Add(slot);
        }

        /// <summary>
        /// 사람의 한 상담 칸이 실패로 끝났는지 가져온다.
        /// profile과 slot을 사용하며, 실패로 적혀 있으면 true를 반환한다.
        /// </summary>
        public static bool SlotFailed(HologramProfile profile, int slot)
        {
            return profile != null && _failedSlots.TryGetValue(profile, out HashSet<int> slots) && slots.Contains(slot);
        }

        /// <summary>
        /// 사람과의 상담이 한 번이라도 실패로 끝났는지 가져온다. 실패한 손님을 다시 부르지 못하게 할 때 쓴다.
        /// profile을 사용하며, 실패한 상담이 있으면 true를 반환한다.
        /// </summary>
        public static bool Failed(HologramProfile profile)
        {
            return profile != null && _failedSlots.TryGetValue(profile, out HashSet<int> slots) && slots.Count > 0;
        }

        /// <summary>
        /// 사전을 비우고 다른 사전의 값으로 채운다.
        /// target과 source를 사용하며, target을 바꾼다.
        /// </summary>
        private static void Refill(Dictionary<HologramProfile, int> target, Dictionary<HologramProfile, int> source)
        {
            target.Clear();
            foreach (KeyValuePair<HologramProfile, int> pair in source) target.Add(pair.Key, pair.Value);
        }

        /// <summary>
        /// 실패 칸 사전을 칸 번호 목록까지 새로 만들어 복사한다.
        /// source를 사용하며, 복사한 사전을 반환한다.
        /// </summary>
        private static Dictionary<HologramProfile, HashSet<int>> CopyFailed(Dictionary<HologramProfile, HashSet<int>> source)
        {
            var copy = new Dictionary<HologramProfile, HashSet<int>>();
            foreach (KeyValuePair<HologramProfile, HashSet<int>> pair in source) copy.Add(pair.Key, new HashSet<int>(pair.Value));
            return copy;
        }

        /// <summary>
        /// 사람을 만난 사람 목록에 넣는다. 이미 있으면 맨 뒤로 옮겨 가장 최근에 만난 사람으로 둔다.
        /// profile을 사용하며, _met을 바꾼다.
        /// </summary>
        public static void Meet(HologramProfile profile)
        {
            if (profile == null) return;
            _met.Remove(profile);
            _met.Add(profile);
        }

        /// <summary>
        /// 사람을 만난 적이 있는지 가져온다.
        /// profile과 _met을 사용하며, 만난 적이 있으면 true를 반환한다.
        /// </summary>
        public static bool HasMet(HologramProfile profile)
        {
            return profile != null && _met.Contains(profile);
        }

        /// <summary>
        /// 사람의 이름을 알게 된 것으로 적는다. 한 번 적으면 씬이 넘어가도 남는다.
        /// profile을 사용하며, _nameKnown을 바꾼다.
        /// </summary>
        public static void KnowName(HologramProfile profile)
        {
            if (profile != null) _nameKnown.Add(profile);
        }

        /// <summary>
        /// 사람의 이름을 아는지 가져온다.
        /// profile을 사용하며, 이름을 알면 true를 반환한다.
        /// </summary>
        public static bool NameKnown(HologramProfile profile)
        {
            return profile != null && _nameKnown.Contains(profile);
        }

        /// <summary>
        /// 사람의 기록을 몇 글자까지 썼는지 가져온다.
        /// profile을 사용하며, 쓴 글자 수(쓴 적 없으면 0)를 반환한다.
        /// </summary>
        public static int Written(HologramProfile profile)
        {
            return profile != null && _written.TryGetValue(profile, out int n) ? n : 0;
        }

        /// <summary>
        /// 사람의 기록을 몇 글자까지 썼는지 적는다.
        /// profile과 count를 사용하며, _written을 바꾼다.
        /// </summary>
        public static void SetWritten(HologramProfile profile, int count)
        {
            if (profile == null) return;
            _written[profile] = Mathf.Max(0, count);
        }

        /// <summary>
        /// 사람의 기록을 몇 글자까지 저장했는지 가져온다.
        /// profile을 사용하며, 저장한 글자 수(저장한 적 없으면 0)를 반환한다.
        /// </summary>
        public static int Saved(HologramProfile profile)
        {
            return profile != null && _saved.TryGetValue(profile, out int n) ? n : 0;
        }

        /// <summary>
        /// 지금까지 쓴 글자 수를 저장한 것으로 적는다.
        /// profile과 _written을 사용하며, _saved를 바꾼다.
        /// </summary>
        public static void Save(HologramProfile profile)
        {
            if (profile == null) return;
            _saved[profile] = Written(profile);
        }

        /// <summary>
        /// 사람과 상담을 몇 번 마쳤는지 가져온다. 마친 상담 수만큼 기록 판의 칸이 열린다.
        /// profile을 사용하며, 마친 상담 수(없으면 0)를 반환한다.
        /// </summary>
        public static int Consulted(HologramProfile profile)
        {
            return profile != null && _consulted.TryGetValue(profile, out int n) ? n : 0;
        }

        /// <summary>
        /// 구슬 플래그가 켜진 것을 본 순서로 적는다. 이미 적은 플래그는 그대로 둔다.
        /// id를 사용하며, _clueOrder를 바꾼다.
        /// </summary>
        public static void NoteClue(string id)
        {
            if (!string.IsNullOrEmpty(id) && !_clueOrder.Contains(id)) _clueOrder.Add(id);
        }

        /// <summary>
        /// 구슬 플래그가 몇 번째로 켜졌는지 가져온다.
        /// id와 _clueOrder를 사용하며, 순서(적지 않았으면 int.MaxValue)를 반환한다.
        /// </summary>
        public static int ClueRank(string id)
        {
            int index = _clueOrder.IndexOf(id);
            return index >= 0 ? index : int.MaxValue;
        }

        /// <summary>
        /// 사람 profile의 slot번째 상담을 마칠 때 정한 문구 키를 반환한다. 기본 기록은 null이다.
        /// </summary>
        public static string VariantOf(HologramProfile profile, int slot) =>
            _variants.TryGetValue((profile, slot), out string key) ? key : null;

        /// <summary>현재 상담의 profile과 선택한 문구 key로 이번 기록에 덧붙일 소견을 보관한다.</summary>
        public static void ChooseNote(HologramProfile profile, string key) =>
            _notes[(profile, Consulted(profile) - 1)] = key;

        /// <summary>profile의 slot에 남긴 소견을 현재 언어로 반환한다. 소견이 없으면 빈 문자열이다.</summary>
        public static string NoteOf(HologramProfile profile, int slot) =>
            _notes.TryGetValue((profile, slot), out string key) ? Strings.Get(key) : "";

        /// <summary>
        /// profile의 상담 수를 늘리고 완료 순간의 문구 키를 고정해 이후 선택이 이전 기록을 바꾸지 않게 한다.
        /// </summary>
        public static void AddConsultation(HologramProfile profile)
        {
            if (profile == null) return;
            int slot = Consulted(profile);
            if (!SlotFailed(profile, slot))
            {
                string key = profile.SelectVariant(slot);
                if (key != null) _variants[(profile, slot)] = key;
            }
            _consulted[profile] = slot + 1;
        }
    }
}

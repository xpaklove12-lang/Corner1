using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 눈 속 문장 만들기에서 만든 문장을 담아 두고, 상담 선택지 글의 {made:문장 id} 칸을 그 문장으로 채운다.
    /// 맞게 만든 문장과 틀리게 섞은 문장이 같은 칸을 쓰고, 어느 줄이 보일지는 플래그가 가른다.
    /// </summary>
    public static class MadeSentences
    {
        private const string SLOT_PREFIX = "{made:";
        private const string SLOT_SUFFIX = "}";

        private static readonly Dictionary<string, string> _texts = new Dictionary<string, string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => _texts.Clear();

        /// <summary>
        /// 만든 문장을 담는다.
        /// id(문장 id)와 text를 사용하며, _texts를 바꾼다.
        /// </summary>
        public static void Set(string id, string text) => _texts[id] = text;

        /// <summary>
        /// 담아 둔 문장을 지운다.
        /// id(문장 id)를 사용하며, _texts를 바꾼다.
        /// </summary>
        public static void Clear(string id) => _texts.Remove(id);

        /// <summary>
        /// 글이 만든 문장 칸인지 판단한다.
        /// text를 사용하며, {made:...} 꼴이면 true를 반환한다.
        /// </summary>
        public static bool IsSlot(string text) => !string.IsNullOrEmpty(text) && text.StartsWith(SLOT_PREFIX) && text.EndsWith(SLOT_SUFFIX);

        /// <summary>
        /// 만든 문장 칸을 담아 둔 문장으로 채운다. 칸이 아니면 그대로 두고, 담긴 문장이 없으면 잠긴 선택지 글을 쓴다.
        /// text와 _texts를 사용하며, 채운 글을 반환한다.
        /// </summary>
        public static string Fill(string text)
        {
            if (!IsSlot(text)) return text;
            string id = text.Substring(SLOT_PREFIX.Length, text.Length - SLOT_PREFIX.Length - SLOT_SUFFIX.Length);
            return _texts.TryGetValue(id, out string made) ? made : Strings.Get("ui.locked_choice");
        }
    }
}

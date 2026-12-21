using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>현재 상담에서 각인한 문장을 눈에서 상담실로 가져간다.</summary>
    internal static class ConsultationMemories
    {
        private static readonly List<string> _notes = new List<string>();

        internal static IReadOnlyList<string> Notes => _notes;

        /// <summary>플레이를 새로 시작하거나 첫 조각을 읽을 때 앞 상담에서 각인한 문장을 모두 비운다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Clear() => _notes.Clear();

        /// <summary>이번 판의 index에 각인한 문장 note를 남기고 이미 있으면 같은 칸에 갱신한다.</summary>
        internal static void Store(int index, string note)
        {
            if (index == _notes.Count) _notes.Add(note);
            else _notes[index] = note;
        }
    }
}

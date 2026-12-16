using System.Collections.Generic;

using UnityEditor;
using UnityEngine;

using FMODUnity;

namespace EyeMaze
{
    /// <summary>
    /// 연출 편집기 효과 상자 중 소리 상자에만 있는 칸을 그린다. 효과에 맞추기 목록, 하는 일 안내, 갈래마다 음악이 다를 때의 안내와
    /// 시간 줄에 보일 길이를 소리 길이에 맞추는 일이다. 편집기 창은 이 클래스를 불러 쓰기만 한다.
    /// </summary>
    public static class FxSoundBoxDrawer
    {
        private const string ARRAY_MARK = ".Array.data[";
        private const int SEEN_LIMIT = 256;

        // 상자마다 지난번에 본 소리. FMOD 소리 고르기 창은 편집기 창의 값 바뀜 확인을 거치지 않고 값을 넣어서 직접 비교한다.
        private static readonly Dictionary<FxSoundEffect, FMOD.GUID> _seenEvents = new Dictionary<FxSoundEffect, FMOD.GUID>();
        // 맞추던 효과가 지워져 맞추기를 끈 효과음 상자. 상자에 안내를 띄운다.
        private static readonly HashSet<FxSfx> _lostMatches = new HashSet<FxSfx>();

        /// <summary>
        /// 상자 위에 세기 그래프를 그릴지 본다. 소리 상자는 대사 동안 음악 줄이기만 세기 곡선을 쓴다.
        /// effect를 사용하며, 그릴 상자면 true를 반환한다.
        /// </summary>
        public static bool ShowsGraph(FxEffect effect)
        {
            return !(effect is FxSoundEffect sound) || sound.UsesEnvelope;
        }

        /// <summary>
        /// 소리 상자의 소리가 지난번에 본 것과 달라졌는지 본다. 처음 보는 상자는 바뀌지 않은 것으로 본다.
        /// sound를 사용하며, 바뀌었으면 true를 반환하고 본 소리를 기억한다.
        /// </summary>
        public static bool EventChanged(FxSoundEffect sound)
        {
            FMOD.GUID guid = EventOf(sound).Guid;
            bool seen = _seenEvents.TryGetValue(sound, out FMOD.GUID last);
            Remember(sound, guid);
            return seen && last != guid;
        }

        /// <summary>
        /// 시간 줄에 보일 상자 길이를 고른 소리의 길이(음악·환경음은 바뀌는 시간과 그 뒤 1초)에 맞춘다.
        /// sound와 FMOD 이벤트 목록의 소리 길이를 사용하며, 상자의 길이 값과 본 소리 기억을 바꾼다.
        /// </summary>
        public static void FitLength(FxSoundEffect sound)
        {
            EventReference eventRef = EventOf(sound);
            float seconds = 0f;
            if (!eventRef.IsNull)
            {
                EditorEventRef found = EventManager.EventFromGUID(eventRef.Guid);
                if (found != null) seconds = found.Length / 1000f;
            }
            sound.FitLength(seconds);
            Remember(sound, eventRef.Guid);
        }

        /// <summary>
        /// 상자를 지운 뒤, 지운 효과를 맞추던 효과음 상자의 맞추기를 끈다. 같은 이름표의 효과가 남아 있으면 그대로 둔다.
        /// effects(지운 뒤의 목록)와 removed(지운 효과)를 사용하며, 효과음 상자의 맞추기와 안내 목록을 바꾼다.
        /// </summary>
        public static void ForgetMatchesTo(IReadOnlyList<FxEffect> effects, FxEffect removed)
        {
            if (removed == null || string.IsNullOrEmpty(removed.Key)) return;
            foreach (FxEffect effect in effects)
            {
                if (effect != null && effect.Key == removed.Key) return;
            }
            foreach (FxEffect effect in effects)
            {
                if (!(effect is FxSfx sfx) || !sfx.MatchEffect || sfx.MatchKey != removed.Key) continue;
                sfx.ClearMatch();
                _lostMatches.Add(sfx);
            }
        }

        /// <summary>
        /// 소리 상자의 값 칸 아래에 붙는 칸을 그린다. 효과음은 맞출 효과 목록, 음악과 환경음은 하는 일 안내이고, 소리를 고르지 않았으면 알린다.
        /// element(사본 목록의 이 상자), sound, effects(같은 줄의 효과 목록), branchNotice(갈래 안내, 없으면 null)를 사용하며, 고른 값은 element에 넣는다.
        /// </summary>
        public static void DrawExtras(SerializedProperty element, FxSoundEffect sound, IReadOnlyList<FxEffect> effects, string branchNotice)
        {
            switch (sound)
            {
                case FxSfx sfx:
                    if (sfx.Event.IsNull) EditorGUILayout.HelpBox("낼 소리를 고른다.", MessageType.Warning);
                    DrawMatch(element, sfx, effects);
                    break;
                case FxMusic music:
                    if (music.Mode == FxMusicMode.Change && music.Event.IsNull) EditorGUILayout.HelpBox("바꿀 음악을 고른다.", MessageType.Warning);
                    Note(MusicNote(music.Mode));
                    if (music.Mode != FxMusicMode.Duck && branchNotice != null) EditorGUILayout.HelpBox(branchNotice, MessageType.Info);
                    break;
                case FxAmbience ambience:
                    if (ambience.Mode == FxAmbienceMode.Start && ambience.Event.IsNull) EditorGUILayout.HelpBox("깔 소리를 고른다.", MessageType.Warning);
                    if (ambience.Mode == FxAmbienceMode.Stop) Note(ambience.Event.IsNull ? "소리를 비워 두면 상자가 깐 환경음을 모두 끈다." : "이 소리를 코드가 깐 것까지 끈다.");
                    else Note("깐 소리는 다음 줄에도 이어진다.");
                    break;
            }
        }

        /// <summary>
        /// 효과음 상자의 "효과에 맞추기"가 켜져 있으면 맞출 효과를 같은 줄의 연출 효과 중에서 고르는 목록을 그린다.
        /// 아직 고르지 않았거나 고른 효과가 없으면 위에서 첫 효과를 고른다. 맞추던 효과가 지워져 맞추기를 껐으면 알린다.
        /// element, sfx, effects를 사용하며, 고른 효과의 이름표를 element의 맞출 효과 칸과 그 효과의 이름표 칸에 넣는다.
        /// </summary>
        private static void DrawMatch(SerializedProperty element, FxSfx sfx, IReadOnlyList<FxEffect> effects)
        {
            SerializedProperty match = element.FindPropertyRelative("_matchEffect");
            if (!match.boolValue)
            {
                if (_lostMatches.Contains(sfx)) EditorGUILayout.HelpBox("맞추던 효과가 지워져 \"효과에 맞추기\"를 껐다. 이 상자의 시작 시각에 한 번 난다.", MessageType.Info);
                return;
            }
            _lostMatches.Remove(sfx);

            List<int> candidates = new List<int>();
            for (int i = 0; i < effects.Count; i++)
            {
                FxEffect effect = effects[i];
                if (effect != null && effect != sfx && !(effect is FxSoundEffect) && !(effect is FxReset)) candidates.Add(i);
            }
            if (candidates.Count == 0)
            {
                EditorGUILayout.HelpBox("이 줄에 맞출 연출 효과가 없다. 연출 효과를 더하거나 맞추기를 끄면 시작 시각에 한 번 난다.", MessageType.Warning);
                return;
            }

            SerializedProperty key = element.FindPropertyRelative("_matchKey");
            int current = candidates.FindIndex(i => key.stringValue.Length > 0 && effects[i].Key == key.stringValue);
            if (current < 0)
            {
                current = 0;
                Match(element, key, effects, candidates[0]);
            }
            string[] labels = new string[candidates.Count];
            for (int c = 0; c < candidates.Count; c++) labels[c] = (candidates[c] + 1) + ". " + effects[candidates[c]].DisplayName;
            int picked = EditorGUILayout.Popup(new GUIContent("맞출 효과", "고른 효과가 시작하고 되풀이될 때마다 그 효과의 세기만큼 크게 난다"), current, labels);
            if (picked != current) Match(element, key, effects, candidates[picked]);
            Note("고른 효과가 시작하고 되풀이될 때마다 그 효과의 세기만큼 난다.");
        }

        /// <summary>
        /// index번째 효과를 맞출 효과로 정한다. 그 효과에 이름표가 없으면 새로 만든다.
        /// element, key(맞출 효과 칸), effects, index를 사용하며, 두 상자의 이름표 칸을 바꾸고 값이 바뀌었다고 알린다.
        /// </summary>
        private static void Match(SerializedProperty element, SerializedProperty key, IReadOnlyList<FxEffect> effects, int index)
        {
            string path = element.propertyPath;
            int mark = path.LastIndexOf(ARRAY_MARK, System.StringComparison.Ordinal);
            if (mark < 0) return;
            SerializedProperty target = element.serializedObject.FindProperty(path.Substring(0, mark)).GetArrayElementAtIndex(index);
            SerializedProperty targetKey = target.FindPropertyRelative("_key");
            if (targetKey.stringValue.Length == 0) targetKey.stringValue = effects[index].EnsureKey();
            key.stringValue = targetKey.stringValue;
            GUI.changed = true;
        }

        /// <summary>
        /// 음악 상자가 하는 일에 맞는 짧은 안내 글을 구한다.
        /// mode를 사용하며, 안내 글을 반환한다.
        /// </summary>
        private static string MusicNote(FxMusicMode mode)
        {
            switch (mode)
            {
                case FxMusicMode.Stop: return "코드가 깐 음악까지 바뀌는 시간 동안 줄여 끈다.";
                case FxMusicMode.Duck: return "이 줄이 떠 있는 동안 음악을 줄인 음량까지 낮췄다가, 다음 줄이 뜨면 되돌린다.";
                default: return "바꾼 음악은 다음 줄에도 이어진다. 뒤에 코드나 다른 상자가 음악을 걸면 나중에 건 쪽으로 바뀐다.";
            }
        }

        /// <summary>
        /// 작은 글씨로 안내 한 줄을 그린다.
        /// text를 사용하며, 상자 안에 글을 그린다.
        /// </summary>
        private static void Note(string text)
        {
            EditorGUILayout.LabelField(text, EditorStyles.wordWrappedMiniLabel);
        }

        /// <summary>
        /// 소리 상자가 고른 FMOD 이벤트를 구한다.
        /// sound를 사용하며, 이벤트를, 고를 칸이 없는 상자면 빈 값을 반환한다.
        /// </summary>
        private static EventReference EventOf(FxSoundEffect sound)
        {
            switch (sound)
            {
                case FxSfx sfx: return sfx.Event;
                case FxMusic music: return music.Event;
                case FxAmbience ambience: return ambience.Event;
                default: return default;
            }
        }

        /// <summary>
        /// 상자가 지금 고른 소리를 기억한다. 기억이 너무 많아지면 비우고 다시 센다.
        /// sound와 guid를 사용하며, 본 소리 기억을 바꾼다.
        /// </summary>
        private static void Remember(FxSoundEffect sound, FMOD.GUID guid)
        {
            if (_seenEvents.Count > SEEN_LIMIT && !_seenEvents.ContainsKey(sound)) _seenEvents.Clear();
            _seenEvents[sound] = guid;
        }
    }
}

using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using FMODUnity;

namespace EyeMaze
{
    /// <summary>
    /// 대사 파일에 적힌 순서로 앞 줄들의 음악·환경음 상자를 모아, 어떤 줄에 닿았을 때 깔려 있어야 할 소리를 구한다.
    /// "그 장면으로"가 건너뛴 줄의 소리를 되살리고, 선택지 갈래마다 음악이 다른지 편집기가 알리는 데 쓴다.
    /// </summary>
    public static class FxSoundHistory
    {
        private const string BRANCH_NOTICE = "갈래마다 음악이 달라 장면 가기에서는 아래쪽 갈래 음악을 깝니다. 합류한 뒤의 음악을 정하려면 합류 줄에 음악 상자를 두면 됩니다.";

        /// <summary>상자들이 음악에 한 일</summary>
        private enum MusicState
        {
            Untouched,
            Playing,
            StoppedAll,
            StoppedBox,
        }

        /// <summary>어떤 줄에 닿았을 때 깔려 있어야 할 음악과 환경음</summary>
        private class State
        {
            public MusicState Music = MusicState.Untouched;
            public EventReference MusicEvent;
            public float MusicVolume = 1f;
            public readonly List<FxAmbience> Ambience = new List<FxAmbience>();
            public readonly List<EventReference> Stopped = new List<EventReference>();
        }

        /// <summary>
        /// 지금 대화의 대사 파일에서 line보다 위에 적힌 줄들의 상자를 차례로 모아, 그 줄에 맞는 음악과 환경음을 깐다.
        /// line 자신의 상자는 이미 친 것만 센다. 막 뜬 줄의 상자는 멈춤을 풀면 연출 재생기가 정한 바뀌는 시간대로 친다.
        /// 앞 줄에 음악 상자가 없거나 Reset이 상자 소리를 껐으면 상자 음악을 끄고 코드가 깐 음악을 다시 들리게 한다.
        /// line(닿은 줄의 글), 지금 대화의 대사 파일과 장면, 연출 표, 연출 재생기의 재생 목록을 사용하며, 소리 재생기의 음악과 환경음을 바꾼다.
        /// </summary>
        public static void Restore(string line)
        {
            if (string.IsNullOrWhiteSpace(line) || !FxSceneJump.CurrentPlace(out string fileName, out string nodeId)) return;
            FxCueTable table = Resources.Load<FxCueTable>(FxCueTable.RESOURCE_PATH);
            if (table == null) return;
            string key = line.Trim();
            List<string> before = FxLineSource.LinesBefore(FxLineSource.Load(), fileName, nodeId, key);
            if (before == null) return;
            // 빨리 넘긴 앞 줄의 상자는 아래에서 한 번에 깔므로, 연출 재생기가 도착 뒤에 다시 치지 않게 한다.
            if (FxPlayer.HasInstance) FxPlayer.Instance.FinishPendingSounds(key);
            State state = new State();
            foreach (string earlier in before) Fold(state, table.Find(earlier)?.Effects, false);
            Fold(state, table.Find(key)?.Effects, true);
            Apply(state);
        }

        /// <summary>
        /// 답 줄에 음악을 바꾸거나 끄는 상자를 두었을 때, 같은 장면의 다른 선택지 답에서 끝에 정한 음악이 다르면 안내 글을 돌려준다.
        /// files, table, fileName, nodeId, line(고른 줄), draft(고른 줄의 편집 중인 효과)를 사용하며, 안내 글을, 알릴 것이 없으면 null을 반환한다.
        /// </summary>
        public static string BranchNotice(List<FxLineSource.LineFile> files, FxCueTable table, string fileName, string nodeId, string line, IReadOnlyList<FxEffect> draft)
        {
            if (files == null || string.IsNullOrEmpty(line)) return null;
            string mine = MusicOutcome(draft);
            if (mine == null) return null;
            FxLineSource.LineFile file = files.FirstOrDefault(f => f.Name == fileName);
            FxLineSource.LineGroup group = file?.Groups.FirstOrDefault(g => g.Id == nodeId);
            if (group == null || group.ChoicesFor(line).Count == 0) return null;

            // 선택지마다 그 답 줄들에서 마지막으로 정한 음악. 음악 상자가 없는 갈래는 빈 글이다.
            Dictionary<string, string> outcomes = new Dictionary<string, string>();
            foreach (string reply in group.Lines)
            {
                string outcome = reply == line ? mine : MusicOutcome(table != null ? table.Find(reply)?.Effects : null);
                foreach (string choice in group.ChoicesFor(reply))
                {
                    if (outcome != null) outcomes[choice] = outcome;
                    else if (!outcomes.ContainsKey(choice)) outcomes[choice] = "";
                }
            }
            return outcomes.Values.Distinct().Count() > 1 ? BRANCH_NOTICE : null;
        }

        /// <summary>
        /// 고른 줄보다 위에 적힌 줄들의 상자로 정해진, 그 줄이 뜰 때 깔려 있을 음악과 환경음을 한 줄 글로 만든다. 장면 가기가 되살리는 것과 같다.
        /// files, table, fileName, nodeId, line을 사용하며, 안내 글을, 그 파일이나 줄을 찾지 못하면 null을 반환한다.
        /// </summary>
        public static string BeforeLineNote(List<FxLineSource.LineFile> files, FxCueTable table, string fileName, string nodeId, string line)
        {
            if (files == null || table == null || string.IsNullOrWhiteSpace(line)) return null;
            List<string> before = FxLineSource.LinesBefore(files, fileName, nodeId, line.Trim());
            if (before == null) return null;
            State state = new State();
            foreach (string earlier in before) Fold(state, table.Find(earlier)?.Effects, false);

            string music;
            switch (state.Music)
            {
                case MusicState.Playing:
                    music = "음악 " + ShortName(state.MusicEvent) + (state.MusicVolume < 1f ? $"(음량 {state.MusicVolume:0.##})" : "");
                    break;
                case MusicState.StoppedAll: music = "음악 꺼짐"; break;
                default: music = "음악은 씬 기본"; break;
            }
            string ambience = state.Ambience.Count > 0
                ? "환경음 " + string.Join(", ", state.Ambience.Select(a => ShortName(a.Event)))
                : "상자 환경음 없음";
            if (state.Stopped.Count > 0) ambience += " · 끈 환경음 " + string.Join(", ", state.Stopped.Select(ShortName));
            return "이 줄 앞까지: " + music + " · " + ambience;
        }

        /// <summary>
        /// FMOD 이벤트 경로의 마지막 이름을 구한다. 이벤트 목록에 없으면 상자에 저장된 경로를 쓴다.
        /// eventRef를 사용하며, 짧은 이름을 반환한다.
        /// </summary>
        private static string ShortName(EventReference eventRef)
        {
            string path = EventManager.EventFromGUID(eventRef.Guid)?.Path ?? eventRef.Path;
            if (string.IsNullOrEmpty(path)) return "(이름 모름)";
            return path.Substring(path.LastIndexOf('/') + 1);
        }

        /// <summary>
        /// 한 줄의 효과 중 켜진 소리 상자와 소리를 끄는 Reset을 시작 시각 순서로 state에 더한다. 같은 시각이면 연출 재생기처럼 Reset을 먼저 센다.
        /// state, effects, skipPending(연출 재생기가 아직 치지 않은 상자는 빼는지)을 사용하며, state를 바꾼다.
        /// </summary>
        private static void Fold(State state, IReadOnlyList<FxEffect> effects, bool skipPending)
        {
            if (effects == null) return;
            IEnumerable<FxEffect> ordered = effects
                .Where(e => e != null && e.Enabled && !(skipPending && FxPlayer.HasInstance && FxPlayer.Instance.SoundPending(e)))
                .OrderBy(e => e.Start)
                .ThenBy(e => e is FxReset ? 0 : 1);
            foreach (FxEffect effect in ordered) Fold(state, effect);
        }

        /// <summary>
        /// 상자 하나가 음악과 환경음에 한 일을 state에 더한다.
        /// state와 effect를 사용하며, state를 바꾼다.
        /// </summary>
        private static void Fold(State state, FxEffect effect)
        {
            switch (effect)
            {
                case FxReset reset when reset.StopsSounds:
                    if (state.Music != MusicState.StoppedAll) state.Music = MusicState.StoppedBox;
                    state.Ambience.Clear();
                    break;
                case FxMusic change when change.Mode == FxMusicMode.Change && !change.Event.IsNull:
                    state.Music = MusicState.Playing;
                    state.MusicEvent = change.Event;
                    state.MusicVolume = change.Volume;
                    break;
                case FxMusic stop when stop.Mode == FxMusicMode.Stop:
                    state.Music = MusicState.StoppedAll;
                    break;
                case FxAmbience ambience:
                    if (ambience.Event.IsNull)
                    {
                        if (ambience.Mode == FxAmbienceMode.Stop) state.Ambience.Clear();
                        break;
                    }
                    state.Ambience.RemoveAll(a => SameEvent(a.Event, ambience.Event));
                    state.Stopped.RemoveAll(e => SameEvent(e, ambience.Event));
                    if (ambience.Mode == FxAmbienceMode.Start) state.Ambience.Add(ambience);
                    else state.Stopped.Add(ambience.Event);
                    break;
            }
        }

        /// <summary>
        /// 모은 상태대로 게임 쪽 음악과 환경음을 바로(잦아드는 시간 없이) 맞춘다. 편집기 멈춤 중이면 새로 깐 소리는 멈춘 채로 있다가 풀면 난다.
        /// 상자의 끄기로 소리만 꺼 둔 코드 소리는 먼저 되살린 뒤, 그 줄에서도 꺼져 있을 것만 다시 끈다.
        /// state를 사용하며, 소리 재생기의 음악과 환경음을 바꾼다.
        /// </summary>
        private static void Apply(State state)
        {
            GameSound.ReviveCodeLoops();
            if (state.Music == MusicState.Playing) GameSound.SetBoxMusic(state.MusicEvent, 0f, state.MusicVolume, null, false, 0f);
            else GameSound.StopMusic(0f, false, state.Music != MusicState.StoppedAll, 0f);
            foreach (EventReference stopped in state.Stopped) GameSound.StopAmbience(stopped, 0f, false, 0f);
            List<FMOD.GUID> keep = new List<FMOD.GUID>();
            foreach (FxAmbience ambience in state.Ambience)
            {
                GameSound.StartBoxAmbience(ambience.Event, 0f, ambience.Volume, ambience, false, 0f);
                keep.Add(ambience.Event.Guid);
            }
            GameSound.StopBoxAmbienceExcept(keep);
        }

        /// <summary>
        /// 효과 목록에서 마지막으로 음악을 바꾸거나 끄는 켜진 상자의 결과를 글로 만든다.
        /// effects를 사용하며, "바꿈:이벤트" 또는 "끔"을, 그런 상자가 없으면 null을 반환한다.
        /// </summary>
        private static string MusicOutcome(IReadOnlyList<FxEffect> effects)
        {
            if (effects == null) return null;
            string outcome = null;
            foreach (FxEffect effect in effects.Where(e => e != null && e.Enabled).OrderBy(e => e.Start))
            {
                if (!(effect is FxMusic music)) continue;
                if (music.Mode == FxMusicMode.Change && !music.Event.IsNull) outcome = "바꿈:" + music.Event.Guid;
                else if (music.Mode == FxMusicMode.Stop) outcome = "끔";
            }
            return outcome;
        }

        /// <summary>
        /// 두 FMOD 이벤트가 같은지 본다.
        /// a와 b를 사용하며, GUID가 같으면 true를 반환한다.
        /// </summary>
        private static bool SameEvent(EventReference a, EventReference b)
        {
            return a.Guid.Equals(b.Guid);
        }
    }
}

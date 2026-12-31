using System;
using System.Collections;
using System.Text;

using static EyeMaze.FoundationExit;

namespace EyeMaze
{
    /// <summary>식별한 괴이의 사진과 수칙에 직접 메모를 남기고 흰 복도에서 기록을 참조해 행동을 고른다.</summary>
    internal sealed class FoundationJournal
    {
        private static readonly string[] _records = { "gaze", "song", "film" };
        private readonly FoundationExit _page;
        private readonly FoundationJournalView _view;
        private readonly CaseDay[] _days;
        private readonly int _known;

        /// <summary>page와 view에 지금까지 판독한 days의 사진과 기록을 연결하고 열람 가능한 괴이 수를 정한다.</summary>
        internal FoundationJournal(FoundationExit page, FoundationJournalView view, CaseDay[] days)
        {
            _page = page;
            _view = view;
            _days = days;
            _known = Math.Min(_records.Length, days.Length);
        }

        /// <summary>현재 사건 day 이전에 판독한 수와 작성한 메모 수를 비교해 바탕 화면에서 열 수 있는 기록 수를 반환한다.</summary>
        internal static int Available(CaseDay day)
        {
            int previous = day.Number switch
            {
                "F-01" => 0,
                "F-02" => 1,
                "F-03" => 2,
                "F-04" => 3,
                _ => -1
            };
            return previous < 0 ? 0 : Math.Min(_records.Length, Math.Max(previous, CaseCalendar.NoteCount));
        }

        /// <summary>현재 사건 day까지 확인한 출몰 구역과 괴이별 특징, 행동, 개인 메모를 서식 없는 본문으로 반환한다.</summary>
        internal static string Summary(CaseDay day)
        {
            var body = new StringBuilder();
            for (int i = 0; i < Available(day); i++)
            {
                string key = _records[i];
                body.AppendLine($"{i + 1}   {Text(key + "Name")}   /   {Text(key + "Zone")}");
                body.AppendLine(Text(key + "Guide"));
                body.AppendLine(Text("myNote")).AppendLine(Note(i)).AppendLine();
            }
            return body.ToString().TrimEnd();
        }

        /// <summary>조사한 괴이 index의 도감 번호와 발견한 방 이름을 현재 언어로 반환한다.</summary>
        private string Location(int index) =>
            $"{index + 1}   {Text(_records[index] + "Name")}   /   {_days[index].Identity.SiteName.GetLocalizedString()}";

        /// <summary>지금까지 발견한 방과 괴이를 도면 번호 순으로 나열하고 마지막 조사 후 폐쇄 구간을 덧붙인다.</summary>
        private string Legend()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < _known; i++) sb.AppendLine(Location(i));
            if (_days.Length == 4) sb.AppendLine(Text("sealed"));
            return sb.ToString();
        }

        /// <summary>괴이 index의 개인 메모를 읽고 예전 저장에 메모가 없으면 빈 기록임을 알린다.</summary>
        private static string Note(int index)
        {
            string note = CaseCalendar.Note(index);
            return note.Length > 0 ? note : Text("emptyNote");
        }

        /// <summary>괴이 index의 마지막 사진을 열고 새 메모 또는 이전 메모를 수정한다. revision이면 취소할 수 있다.</summary>
        internal IEnumerator Write(int index, bool revision = false)
        {
            string key = _records[index];
            string draft = CaseCalendar.Note(index);
            string instructions = Text("writeHint");
            string[] actions = revision ? new[] { "saveNote", "copyGuide", "cancelEdit" } : new[] { "saveNote", "copyGuide" };
            while (true)
            {
                _view.ShowNote(_days[index].Frames[0].Photos[^1].Photo, draft, true);
                yield return _page.Ask("journalWrite", Text(key + "Zone") + "\n" + Text(key + "Protocol") + "\n\n" + instructions, actions);
                draft = _view.Draft;
                _view.Clear();
                if (_page.Choice == 2) yield break;
                if (_page.Choice == 1)
                {
                    draft = Text(key + "Guide");
                    instructions = Text("writeHint");
                    continue;
                }
                if (draft.Length == 0)
                {
                    instructions = Text("writeEmpty");
                    continue;
                }
                CaseCalendar.WriteNote(index, draft);
                yield break;
            }
        }

        /// <summary>펼칠 수 있는 기록을 나열하고 고른 사진과 개인 메모를 보여 준 뒤 같은 복도 상황으로 돌려보낸다.</summary>
        private IEnumerator Browse()
        {
            string[] entries = new string[_known + 1];
            for (int i = 0; i < _known; i++) entries[i] = _records[i] + "Name";
            entries[_known] = "backToHall";
            while (true)
            {
                _view.ShowGuide(_days);
                yield return _page.Ask("journalTitle", Legend() + "\n" + Text("journalIntro"), entries);
                _view.Clear();
                int index = _page.Choice;
                if (index == _known) yield break;
                string key = _records[index];
                _view.ShowNote(_days[index].Frames[0].Photos[^1].Photo, Note(index), false);
                yield return _page.Ask("journalTitle", Text(key + "Zone") + "\n" + Text(key + "Protocol") + "\n\n" + Text("myNote"),
                    "backToHall", "editNote", "journalIndex");
                _view.Clear();
                if (_page.Choice == 0) yield break;
                if (_page.Choice == 1) yield return Write(index, true);
            }
        }

        /// <summary>도감을 완성한 뒤 대피로로 출발하거나 신원 기록을 더 조사하도록 선택을 받는다.</summary>
        internal IEnumerator FinishFloor()
        {
            _view.ShowGuide(_days);
            yield return _page.Ask("guideReady", Legend() + "\n" + Text("guideComplete"), "leaveFloor", "readIdentity");
            _view.Clear();
        }

        /// <summary>다음 탐지기를 켜기 전에 방금 등록한 괴이의 위치와 우회 경로를 대조한다.</summary>
        internal IEnumerator NextLens()
        {
            yield return Route(_known - 1, false);
        }

        /// <summary>퇴실 인증을 받으러 가는 세 구간에서 수첩을 다시 참조할 수 있게 하고 마지막 인증기로 이동한다.</summary>
        internal IEnumerator Escape()
        {
            yield return Route(1, true);
            yield return Route(0, true);
            yield return Route(2, true);
        }

        /// <summary>구역 index에서 도감과 경로를 대조한다. final이면 지상 대피로를 사용하고 위험 구간에 들어갔을 때만 직접 대응한다.</summary>
        private IEnumerator Route(int index, bool final)
        {
            string key = _records[index];
            string path = key + (final ? "Exit" : "Hall");
            bool dangerFirst = final ? index == 1 : index != 1;
            while (true)
            {
                _view.ShowGuide(_days);
                string intro = final ? Text("leaveHint") : Legend() + "\n" + Text("sweepHint");
                yield return _page.Ask(final ? "escapeTitle" : "journalTitle", intro + "\n\n" + Text(key + "Fork"),
                    dangerFirst ? key + "Direct" : path + "Detour",
                    dangerFirst ? path + "Detour" : key + "Direct", "openJournal");
                _view.Clear();
                if (_page.Choice == 2)
                {
                    yield return Browse();
                    continue;
                }
                if (_page.Choice == (dangerFirst ? 0 : 1)) yield return Cross(index, final);
                else
                {
                    GameSound.Play(SoundCue.LookupDone);
                    yield return _page.Ask("passed", Text(key + "Avoided"), final ? "keepWalking" : "takeLens");
                }
                yield break;
            }
        }

        /// <summary>구간 index와 탈출 여부 final에 맞는 복도 장면을 표시한다. 기록 열람과 오답 뒤에는 같은 구간에서 다시 판단한다.</summary>
        private IEnumerator Cross(int index, bool final)
        {
            string key = _records[index] + (final ? "Exit" : "Hall");
            string prompt = Text(final ? "escapeHint" : "hallHint");
            // 복도에서 보이는 위험 신호만으로 행동을 고르도록 이름은 수첩에만 적는다.
            while (true)
            {
                _view.ShowPassage(index);
                yield return _page.Ask(final ? "escapeTitle" : "hallTitle", prompt + "\n\n" + Text(key),
                    key + "A", key + "B", key + "C", "openJournal");
                _view.Clear();
                if (_page.Choice == 3)
                {
                    yield return Browse();
                    continue;
                }
                int correct = final ? (index + 2) % 3 : (index + 1) % 3;
                if (_page.Choice == correct) break;
                GameSound.Play(SoundCue.LookupFail);
                prompt = Text("lostAgain") + "\n" + Text(_records[index] + "Warning");
            }
            GameSound.Play(SoundCue.LookupDone);
            yield return _page.Ask("passed", Text(key + "Safe"), final ? "keepWalking" : "takeLens");
        }
    }
}

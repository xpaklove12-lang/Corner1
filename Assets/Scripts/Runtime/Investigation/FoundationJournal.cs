using System;
using System.Collections;
using System.Text;

using static EyeMaze.FoundationExit;

namespace EyeMaze
{
    /// <summary>확정한 사인과 플레이어가 고른 행동을 수첩에 남기고 흰 복도에서 다시 확인한다.</summary>
    internal sealed class FoundationJournal
    {
        private const string NOTE_PREFIX = "foundation.exit.";
        private static readonly string[] _records = { "gaze", "song", "film" };
        private static readonly string[] _causes = { "arrest", "drowning", "compression" };
        private static readonly string[][] _choices =
        {
            new[] { "gazeNoteA", "gazeNoteB", "gazeNoteC" },
            new[] { "songNoteA", "songNoteB", "songNoteC" },
            new[] { "filmNoteA", "filmNoteB", "filmNoteC" }
        };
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

        /// <summary>사건 day까지 확인한 괴이의 관찰 기록과 개인 메모를 화면 위에서 열거나 닫는다.</summary>
        internal static void ToggleQuickView(CaseDay day)
        {
            string body = Available(day) == 0 ? Text("quickEmpty") : Summary(day);
            OptionsWindow.ToggleDocument(Text("quickTitle"), body, Text("quickNext"), Text("quickClose"));
        }

        /// <summary>현재 사건 day까지 확인한 출몰 구역과 괴이별 특징, 행동, 개인 메모를 서식 없는 본문으로 반환한다.</summary>
        internal static string Summary(CaseDay day)
        {
            var body = new StringBuilder();
            for (int i = 0; i < Available(day); i++)
            {
                string key = _records[i];
                body.AppendLine($"{i + 1}   {Text(key + "Name")}   /   {Text(key + "Zone")}");
                body.AppendLine($"{Text("death")}   /   {Text(_causes[i])}");
                body.AppendLine($"{Text("myNote")}   /   {Note(i)}").AppendLine();
            }

            body.AppendLine(Text("journalSources"));
            for (int i = 0; i < Available(day); i++)
                body.AppendLine(Source(_records[i] + "Evidence")).AppendLine();
            if (CaseCalendar.Departure == CaseCalendar.DepartureState.Identified)
            {
                body.AppendLine(Source("archiveWindow")).AppendLine();
                body.AppendLine(Source("transferWindow"));
            }
            return body.ToString().TrimEnd();
        }

        /// <summary>자료 key의 원문에서 굵은 글자 표시를 제거해 읽기 전용 수첩에 쓸 문장을 반환한다.</summary>
        private static string Source(string key) => Text(key).Replace("<b>", "").Replace("</b>", "");

        /// <summary>대피 중 확인한 위험 focus의 메모와 자료를 먼저 표시하고 다른 사건도 이어서 읽을 수 있는 수첩을 반환한다.</summary>
        internal static string EscapeNotes(int focus)
        {
            var body = new StringBuilder();
            int stairs = _records.Length;
            for (int slot = -1; slot <= stairs; slot++)
            {
                int index = slot == -1 ? focus : slot;
                if (index < 0 || (slot >= 0 && index == focus)) continue;
                bool fork = index == stairs;
                string key = fork ? "stairPhotos" : _records[index] + "Name";
                string color = index == focus ? "#006458" : "#10397E";
                body.AppendLine($"<color={color}><size=115%><b>{Text(key)}</b></size></color>");
                if (fork)
                {
                    body.AppendLine(Text("archiveWindow")).AppendLine(Text("transferWindow"));
                }
                else
                {
                    string note = Note(index).Replace("<", "＜");
                    body.AppendLine(Text(_records[index] + "Zone"));
                    body.AppendLine($"{Text("death")}   /   {Text(_causes[index])}");
                    body.AppendLine($"<mark=#FFDF6840><b>{Text("myNote")}</b>   {note}</mark>").AppendLine();
                    body.AppendLine(Text(_records[index] + "Evidence"));
                }
                body.AppendLine();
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

        /// <summary>괴이 index의 선택 문장을 현재 언어로 반환하고 예전 저장의 직접 쓴 메모는 그대로 돌려준다.</summary>
        private static string Note(int index)
        {
            string note = CaseCalendar.Note(index);
            if (note.Length == 0) return Text("emptyNote");
            foreach (string choice in _choices[index])
                if (note == NOTE_PREFIX + choice) return Text(choice);
            return note;
        }

        /// <summary>괴이 index의 행동 문장을 고르면 즉시 번역 키를 저장한다. revision이면 변경을 취소할 수 있다.</summary>
        internal IEnumerator Write(int index, bool revision = false)
        {
            string[] options = _choices[index];
            bool canKeep = revision || CaseCalendar.Note(index).Length > 0;
            string[] actions = canKeep
                ? new[] { options[0], options[1], options[2], revision ? "cancelEdit" : "keepNote" }
                : options;
            yield return _page.AskNotebook("journalWrite", () => NotePage(index, "writeHint", canKeep ? Note(index) : null), actions);
            _view.Clear();
            if (_page.Choice < options.Length)
            {
                CaseCalendar.WriteNote(index, NOTE_PREFIX + options[_page.Choice]);
                yield return _page.ShowNoteSaved(revision);
            }
        }

        /// <summary>괴이 index의 사진과 선택 문장 note를 표시하고 확정된 사인과 안내 hint를 현재 언어로 반환한다.</summary>
        private string NotePage(int index, string hint, string note)
        {
            string key = _records[index];
            var photo = _days[index].Frames[0].Photos[^1].Photo;
            if (note == null) _view.ShowPicture(photo);
            else _view.ShowNote(photo, note);
            return $"<b><color=#10397E>{Text(key + "Name")}</color></b>\n{Text(key + "Zone")}\n" +
                $"{Text("death")}   /   {Text(_causes[index])}\n\n{Text(hint)}";
        }

        /// <summary>펼칠 수 있는 기록을 나열하고 고른 사진과 개인 메모를 보여 준 뒤 같은 복도 상황으로 돌려보낸다.</summary>
        private IEnumerator Browse()
        {
            string[] entries = new string[_days.Length + 1];
            for (int i = 0; i < _known; i++) entries[i] = _records[i] + "Name";
            if (_days.Length > _known) entries[_known] = "stairPhotos";
            entries[^1] = "backToHall";
            while (true)
            {
                _view.ShowGuide(_days);
                yield return _page.AskNotebook("journalTitle", () => Text("journalIntro"), entries);
                _view.Clear();
                int index = _page.Choice;
                if (index == entries.Length - 1) yield break;
                if (index == _known)
                {
                    yield return CompareStairs();
                    if (_page.Choice == 0) yield break;
                    continue;
                }
                yield return _page.AskNotebook("journalTitle", () => NotePage(index, "myNote", Note(index)),
                    "backToHall", "editNote", "journalIndex");
                _view.Clear();
                if (_page.Choice == 0) yield break;
                if (_page.Choice == 1) yield return Write(index, true);
            }
        }

        /// <summary>수현의 창가와 도윤의 관찰창 사진을 번갈아 보여 주고 복도나 수첩으로 돌아갈 선택을 남긴다.</summary>
        private IEnumerator CompareStairs()
        {
            bool archive = true;
            do
            {
                CaseDay day = archive ? _days[^1] : _days[0];
                _view.ShowPicture(day.Frames[0].Photos[archive ? 1 : 0].Photo);
                yield return _page.AskNotebook("stairPhotos", () => Text(archive ? "archiveWindow" : "transferWindow"),
                    "backToHall", archive ? "showTransfer" : "showArchive", "journalIndex");
                _view.Clear();
                archive = !archive;
            } while (_page.Choice == 1);
        }

        /// <summary>사고 당시 위치를 도감에 기록한 뒤 비상 출입 기록으로 본인 확인을 시작한다.</summary>
        internal IEnumerator FinishFloor()
        {
            _view.ShowGuide(_days);
            yield return _page.Ask("guideReady", () => Legend() + "\n" + Text("guideComplete"), "readIdentity");
            _view.Clear();
        }

        /// <summary>4층부터 2층까지 층마다 한 괴이에 대응한다. 3층을 나설 때만 두 하행 계단 중 하나를 고른다.</summary>
        internal IEnumerator Escape()
        {
            yield return ScanLevel(4, 1);
            yield return Cross(1);
            yield return ScanLevel(3, 0);
            yield return Cross(0);
            yield return ChooseStairs();
            yield return ScanLevel(2, 2);
        }

        /// <summary>현재 층 floor의 센서 반응을 표시하고 사건 index의 마지막 시야를 대조하거나 수첩을 열 수 있게 한다.</summary>
        private IEnumerator ScanLevel(int floor, int index)
        {
            GameSound.Play(SoundCue.LookupStart);
            bool matched = false;
            string floorKey = "level" + floor;
            while (true)
            {
                if (matched)
                {
                    _view.ShowPicture(_days[index].Frames[0].Photos[^1].Photo);
                }
                else _view.ShowFloor(floor);
                yield return _page.Ask(floorKey, () => Text(floorKey + "Signal") +
                    (matched ? "\n\n" + Text(floorKey + "Match") : ""),
                    matched ? floorKey + "Enter" : "matchSignal", "openJournal");
                _view.Clear();
                if (_page.Choice == 1)
                {
                    yield return Browse();
                    continue;
                }
                if (matched) yield break;
                GameSound.Play(SoundCue.LookupDone);
                _page.FocusNotes(index);
                matched = true;
            }
        }

        /// <summary>3층에서 두 계단의 창가를 대조한다. 기록동으로 내려가면 같은 층에서 다시 선택한다.</summary>
        private IEnumerator ChooseStairs()
        {
            _page.FocusNotes(_records.Length);
            CaseDay stairs = _days[^1];
            while (true)
            {
                _view.ShowFloor(3);
                yield return _page.Ask("forkTitle", () => Text("forkClue"), "archiveSteps", "transferSteps", "openJournal");
                _view.Clear();
                if (_page.Choice == 1) yield break;
                if (_page.Choice == 2)
                {
                    yield return Browse();
                    continue;
                }
                GameSound.Play(SoundCue.LookupFail);
                _view.ShowPicture(stairs.Frames[0].Photos[0].Photo);
                yield return _page.Ask("forkTitle", () => Text("loopReturn"), "backToFork");
                _view.Clear();
            }
        }

        /// <summary>구간 index에 맞는 상황을 열고 수첩을 보거나 실패해도 같은 구간에서 다시 판단한다.</summary>
        private IEnumerator Cross(int index)
        {
            string key = _records[index] + "Exit";
            string error = null;
            _view.BeginPassage(index);
            while (true)
            {
                yield return _page.Ask("escapeTitle", () => _view.ShowPassage(error == null ? Text(key) :
                    Text("lostAgain") + "\n" + Text(error) + "\n" + Text(key)),
                    _view.Muted ? "speakerOn" : "speakerOff",
                    "changeGaze", "walkForward", "openJournal");
                switch (_page.Choice)
                {
                    case 0:
                        _view.ToggleSpeaker();
                        continue;
                    case 1:
                        _view.ToggleGaze();
                        continue;
                    case 3:
                        _view.Clear();
                        yield return Browse();
                        continue;
                }

                _view.Clear();
                if (_view.SafeToCross) break;
                GameSound.Play(SoundCue.LookupFail);
                error = _view.FailureKey;
            }
            GameSound.Play(SoundCue.LookupDone);
            yield return _page.Ask("passed", () => Text(key + "Safe"), "keepWalking");
        }
    }
}

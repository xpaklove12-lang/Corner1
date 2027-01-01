using System.Collections;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>기록 열람 창에서 사고 경위를 추리하고 본인 확인과 마지막 인증 방식 선택을 진행한다.</summary>
    internal sealed class FoundationExit
    {
        private const int NO_CHOICE = -1;
        private readonly TMP_Text _title;
        private readonly TMP_Text _body;
        private readonly Button[] _buttons;
        private readonly TMP_Text[] _labels;
        private readonly float[] _buttonY;
        private readonly FoundationJournalView _view;
        private readonly FoundationJournal _journal;
        private readonly FoundationExitTiming _timing;
        private readonly System.Action _showEscapeNotes;
        private int _first;
        private int _choice = NO_CHOICE;
        private float _promptMaxHeight;
        private bool _departing;
        private bool _browsing;

        internal int Choice => _choice;
        internal int NoteIndex { get; private set; } = -1;

        /// <summary>기록 창의 title, body와 단추 buttons, labels에 수첩 view, 판독한 days와 연출 시간 timing, 탈출 수첩 갱신 동작 showEscapeNotes를 연결한다.</summary>
        internal FoundationExit(TMP_Text title, TMP_Text body, Button[] buttons, TMP_Text[] labels,
            FoundationJournalView view, CaseDay[] days, FoundationExitTiming timing, System.Action showEscapeNotes)
        {
            _title = title;
            _body = body;
            _buttons = buttons;
            _labels = labels;
            _view = view;
            _timing = timing;
            _showEscapeNotes = showEscapeNotes;
            _journal = new FoundationJournal(this, view, days);
            _buttonY = System.Array.ConvertAll(buttons, button => ((RectTransform)button.transform).anchoredPosition.y);
        }

        /// <summary>사고 기록과 퇴실 문구 key를 현재 언어의 게임 표에서 읽어 반환한다.</summary>
        internal static string Text(string key) => new LocalizedString("Game", "foundation.exit." + key).GetLocalizedString();

        /// <summary>기록 창을 사용한 장면이 끝나면 복도 표시 재질을 해제한다.</summary>
        internal void Release() => _view.Release();

        /// <summary>신원을 확인한 사건 day의 근무 기록을 읽고 사망 경위서를 제출한 뒤 행동을 수첩에 기록한다.</summary>
        internal IEnumerator ReconstructIncident(CaseDay day)
        {
            var log = new CaseFile(day, CaseFile.MESSAGES, false);
            string[] pages = log.Body.Split("<page>", System.StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < pages.Length; i++)
            {
                int page = i;
                yield return Ask("dutyLog", () => log.Body.Split("<page>", System.StringSplitOptions.RemoveEmptyEntries)[page].Trim(),
                    page + 1 < pages.Length ? "nextPage" : "openReport");
            }

            var report = new StairReport(day, _title, _body, _buttons, _labels, _view);
            while (!report.Complete)
            {
                _first = 0;
                _choice = NO_CHOICE;
                report.Draw();
                string locale = Loc.Current;
                while (_choice == NO_CHOICE)
                {
                    yield return null;
                    if (locale != Loc.Current)
                    {
                        locale = Loc.Current;
                        report.Draw();
                    }
                    if (OptionsWindow.BlocksInput) continue;
                    if (GameInputManager.TryReadDigit(out int digit) && digit >= 1 && digit <= StairReport.BUTTON_COUNT)
                        Select(digit - 1);
                }
                EventSystem.current.SetSelectedGameObject(null);
                report.Pick(_choice);
            }
            report.Close();

            if (day.Number == "F-04")
                yield return Ask("caseAccepted", () => Text("caseConclusion"), "nextCase");
            else
                yield return _journal.Write(day.Number == "F-01" ? 0 : day.Number == "F-02" ? 1 : 2);
        }

        /// <summary>메모가 저장되면 탈출 중인 경우 왼쪽 수첩도 갱신하고 짧은 안내 후 기존 창을 복원한다.</summary>
        internal IEnumerator ShowNoteSaved(bool revision)
        {
            if (revision) _showEscapeNotes();
            RectTransform window = (RectTransform)_buttons[0].transform.parent;
            Vector2 size = window.rect.size;
            _title.text = Text("journalTitle");
            _body.text = Text("noteSaved");
            ResizeRecord(window, Mathf.Min(size.x, _timing.NotebookWidth), 148f);
            GameSound.Play(SoundCue.SurveyWrite);
            yield return new WaitForSecondsRealtime(_timing.NoticeSeconds);
            ResizeRecord(window, size.x, size.y);
        }

        /// <summary>마지막 기록 day와 조직도 chart에서 신원 선택을 마치고 단말 시각 time을 저장한 뒤 대피로로 이어 간다.</summary>
        internal IEnumerator Run(FoundationChart chart, CaseDay day, System.DateTime time)
        {
            yield return _journal.FinishFloor();
            yield return chart.Reveal(day);
            if (chart.Mismatch != null)
            {
                GameSound.Play(SoundCue.LookupFail);
                yield return Ask("identity", () => string.Format(Text("wrongName"), chart.ChosenName, Text(chart.Mismatch)), "title");
                yield break;
            }
            GameSound.Play(SoundCue.LookupDone);
            yield return Ask("personnel", () => Text("personnelRecord"), "openOutbox");
            yield return Ask("outbox", () => Text("warning"), "unlock");
            CaseCalendar.SaveDeparture(time);
            yield return Depart();
        }

        /// <summary>신원을 확인한 상태에서 층별 대피를 시작하고 정문 인증까지 진행한다.</summary>
        internal IEnumerator Depart()
        {
            _departing = true;
            _showEscapeNotes();
            yield return Ask("doorTitle", () => Text("doorReady"), "openDoor");
            GameSound.Play(SoundCue.DoorOpen);
            yield return _journal.Escape();
            yield return VerifyExit();
        }

        /// <summary>확인한 위험 index가 바뀔 때만 해당 메모와 근거를 왼쪽 수첩 맨 위로 올린다.</summary>
        internal void FocusNotes(int index)
        {
            if (NoteIndex == index) return;
            NoteIndex = index;
            _showEscapeNotes();
        }

        /// <summary>2층 카메라 차단에 성공하면 정문에서 지문과 이름을 말한 음성을 차례로 확인한 뒤 진행을 지운다.</summary>
        private IEnumerator VerifyExit()
        {
            yield return Prompt("verification", () => Text("identified") + "\n\n" + Text("captureCountdown"),
                _timing.CaptureSeconds, "liveCamera", "disableCamera");
            if (_choice != 1)
            {
                GameSound.Play(SoundCue.LookupFail);
                yield return Ask("exposure", () => Text("exposureEnd"), "title");
                yield break;
            }

            GameSound.Play(SoundCue.DeskClick);
            FocusNotes(-1);
            _view.ShowFloor(1);
            yield return Ask("level1", () => Text("level1Signal"), "scanFinger");
            _view.Clear();
            GameSound.Play(SoundCue.ScopeRingStep);
            yield return Ask("level1", () => Text("voicePrompt"), "speakName");
            GameSound.Play(SoundCue.LookupDone);
            CaseSave.Delete();
            yield return Ask("gateOpen", () => Text("escapeComplete"), "title");
        }

        /// <summary>파일 단추 slot을 현재 문항의 번호로 바꾼다. 키보드나 클릭으로 이미 고른 값은 덮어쓰지 않는다.</summary>
        internal void Select(int slot)
        {
            if (_choice != NO_CHOICE || !_buttons[slot].gameObject.activeSelf || !_buttons[slot].interactable) return;
            _choice = slot - _first;
        }

        /// <summary>heading과 내용 body 아래에 actions를 표시한다. 다음 프레임부터 클릭이나 숫자 키, 단일 동작은 Enter를 받아 선택 번호를 남긴다.</summary>
        internal IEnumerator Ask(string heading, System.Func<string> body, params string[] actions) =>
            Prompt(heading, body, 0f, actions);

        /// <summary>heading, body와 actions를 내용에 맞는 작은 수첩으로 열고 선택 뒤 원래 기록 창의 크기와 위치를 복원한다.</summary>
        internal IEnumerator AskNotebook(string heading, System.Func<string> body, params string[] actions)
        {
            RectTransform window = (RectTransform)_buttons[0].transform.parent;
            Vector2 originalSize = window.sizeDelta;
            Vector2 originalPosition = window.anchoredPosition;
            _browsing = true;
            ResizeRecord(window, Mathf.Min(window.rect.width, _timing.NotebookWidth), window.rect.height);
            try
            {
                yield return Ask(heading, body, actions);
            }
            finally
            {
                _browsing = false;
                window.sizeDelta = originalSize;
                window.anchoredPosition = originalPosition;
            }
        }

        /// <summary>현재 창 window의 중심을 유지하며 기록과 수첩의 너비 width와 높이 height를 조절한다.</summary>
        private static void ResizeRecord(RectTransform window, float width, float height)
        {
            Vector2 center = window.rect.center;
            window.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            window.anchoredPosition += Vector2.Scale(center - window.rect.center, window.localScale);
        }

        /// <summary>heading과 body에 actions를 표시한다. seconds가 양수면 남은 초를 갱신하고 만료 시 선택을 비운다.</summary>
        private IEnumerator Prompt(string heading, System.Func<string> body, float seconds, params string[] actions)
        {
            int remaining = Mathf.CeilToInt(seconds);
            _choice = NO_CHOICE;
            // 선택지를 연달아 클릭해도 다음 기록을 넘기지 않도록 마지막 줄은 진행 단추 전용으로 남긴다.
            bool single = actions.Length == 1;
            _first = _buttons.Length - (single ? 1 : actions.Length + 1);
            RectTransform window = (RectTransform)_buttons[0].transform.parent;
            _promptMaxHeight = window.rect.height;
            string locale = Loc.Current;
            RenderPrompt(heading, body(), remaining, actions);

            float timeLeft = seconds;
            bool paused = false;
            while (_choice == NO_CHOICE)
            {
                yield return null;
                if (locale != Loc.Current)
                {
                    locale = Loc.Current;
                    RenderPrompt(heading, body(), remaining, actions);
                }
                if (seconds > 0f)
                {
                    if (!Application.isFocused || OptionsWindow.BlocksInput)
                    {
                        paused = true;
                        _choice = NO_CHOICE;
                        continue;
                    }
                    if (!paused) timeLeft -= Time.unscaledDeltaTime;
                    paused = false;
                    int left = Mathf.CeilToInt(timeLeft);
                    if (left <= 0)
                    {
                        _choice = NO_CHOICE;
                        break;
                    }
                    if (left != remaining)
                    {
                        remaining = left;
                        _body.text = string.Format(body(), left);
                        GameSound.Play(SoundCue.ScopeRingPick);
                    }
                }
                if (OptionsWindow.BlocksInput) continue;
                _view.Animate();
                if (single && GameInputManager.TryConsumeConfirm()) Select(_first);
                else if (!single && GameInputManager.TryReadDigit(out int digit) && digit >= 1 && digit <= actions.Length)
                    Select(_first + digit - 1);
            }
            EventSystem.current.SetSelectedGameObject(null);
            for (int i = 0; i < actions.Length; i++) _buttons[_first + i].gameObject.SetActive(false);
            ResizeRecord(window, window.rect.width, _promptMaxHeight);
        }

        /// <summary>현재 언어의 heading과 body, 남은 시간 remaining 및 actions로 선택 화면을 다시 배치한다.</summary>
        private void RenderPrompt(string heading, string body, int remaining, string[] actions)
        {
            _title.text = Text(heading);
            _body.text = remaining > 0 ? string.Format(body, remaining) : body;
            for (int i = 0; i < actions.Length; i++)
            {
                int slot = _first + i;
                _buttons[slot].gameObject.SetActive(true);
                string key = actions.Length == 1 ? "Enter" : (i + 1).ToString();
                _labels[slot].text = $"<color=#10397E><b>[{key}]</b></color>    {Text(actions[i])}";
            }
            FitChoices(actions.Length);
        }

        /// <summary>본문과 사진 아래에 선택지 count개를 배치하고 마지막 단추에 맞춰 기록 창의 높이를 정한다.</summary>
        private void FitChoices(int count)
        {
            float minimum = _view.Arrange();
            RectTransform body = _body.rectTransform;
            RectTransform first = (RectTransform)_buttons[_first].transform;
            RectTransform window = (RectTransform)first.parent;
            float height = Mathf.Max(minimum, _body.GetPreferredValues(_body.text, body.rect.width, Mathf.Infinity).y);
            Vector3 bottom = body.TransformPoint(0f, body.rect.yMax - height, 0f);
            float top = window.InverseTransformPoint(bottom).y - window.rect.yMax - 16f;
            float shift = top - first.rect.yMax - _buttonY[_first];
            bool fixedPanel = _departing && !_browsing;
            if (fixedPanel)
            {
                // 대피 중에는 창과 조작부를 고정해 시선과 음량을 바꿔도 손을 옮길 필요가 없다.
                RectTransform end = (RectTransform)_buttons[^1].transform;
                shift = 26f - _promptMaxHeight - end.rect.yMin - _buttonY[^1];
            }
            for (int i = _first; i < _first + count; i++)
            {
                RectTransform row = (RectTransform)_buttons[i].transform;
                row.anchoredPosition = new Vector2(row.anchoredPosition.x, _buttonY[i] + shift);
            }
            if (fixedPanel) return;
            RectTransform last = (RectTransform)_buttons[_first + count - 1].transform;
            float needed = 26f - last.anchoredPosition.y - last.rect.yMin;
            ResizeRecord(window, window.rect.width, Mathf.Min(needed, _promptMaxHeight));
        }
    }
}

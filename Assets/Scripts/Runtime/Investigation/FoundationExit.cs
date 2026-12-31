using System.Collections;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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
        private int _first;
        private int _choice = NO_CHOICE;

        internal int Choice => _choice;

        /// <summary>기록 창의 title, body와 파일 단추 buttons, labels에 수첩 view와 판독한 days를 연결한다.</summary>
        internal FoundationExit(TMP_Text title, TMP_Text body, Button[] buttons, TMP_Text[] labels,
            FoundationJournalView view, CaseDay[] days)
        {
            _title = title;
            _body = body;
            _buttons = buttons;
            _labels = labels;
            _view = view;
            _journal = new FoundationJournal(this, view, days);
            _buttonY = System.Array.ConvertAll(buttons, button => ((RectTransform)button.transform).anchoredPosition.y);
        }

        /// <summary>사고 기록과 퇴실 문구 key를 현재 언어의 게임 표에서 읽어 반환한다.</summary>
        internal static string Text(string key) => new LocalizedString("Game", "foundation.exit." + key).GetLocalizedString();

        /// <summary>확정한 사건의 수첩으로 흰 복도를 통과해 다음 기록 렌즈를 회수한다.</summary>
        internal IEnumerator NextLens() => _journal.NextLens();

        /// <summary>기록 창을 사용한 장면이 끝나면 복도 표시 재질을 해제한다.</summary>
        internal void Release() => _view.Release();

        /// <summary>제목 heading과 단서 clues, 질문 question으로 문항을 연다. choices의 선택지에 오답 근거가 있으면 이를 표시하고 다시 묻는다.</summary>
        private IEnumerator Solve(string heading, string clues, string question, params (string label, string error)[] choices)
        {
            string[] labels = System.Array.ConvertAll(choices, item => item.label);
            string prompt = Text(question);
            while (true)
            {
                yield return Ask(heading, Text(clues) + "\n" + prompt, labels);
                string error = choices[_choice].error;
                if (error == null) break;
                GameSound.Play(SoundCue.LookupFail);
                prompt = Text(error);
            }
            GameSound.Play(SoundCue.LookupDone);
        }

        /// <summary>현장 단서 evidence와 재단 기록 records를 대조하고 괴이 index의 사진과 대응 수칙을 보며 메모를 남긴다.</summary>
        private IEnumerator IdentifyEntity(string evidence, int index, params (string label, string error)[] records)
        {
            yield return Solve("entity", evidence, "entityQuestion", records);
            yield return _journal.Write(index);
        }

        /// <summary>기록 렌즈 number의 괴이를 식별해 도감에 등록하고 폐쇄 계단에서는 고립된 이유를 밝힌다.</summary>
        internal IEnumerator ReconstructIncident(string number)
        {
            switch (number)
            {
                case "F-01":
                    yield return IdentifyEntity("gazeEvidence", 0,
                        ("glassEye", "noGlassEye"), ("watcher", null), ("railGhost", "noRailGhost"));
                    break;
                case "F-02":
                    yield return IdentifyEntity("songEvidence", 1,
                        ("singer", null), ("pumpBird", "noPumpBird"), ("echo", "noEcho"));
                    break;
                case "F-03":
                    yield return IdentifyEntity("filmEvidence", 2,
                        ("afterimage", "noAfterimage"), ("mirrorHand", "noMirrorHand"), ("handsBehind", null));
                    break;
                case "F-04":
                    // 기존 번역 키를 유지한다. 두 번째 선택지가 폐쇄 계단에 갇힌 뒤의 아사다.
                    yield return Solve("ceiling", "ceilingClues", "ceilingQuestion",
                        ("shelf", "noShelf"), ("inversion", null), ("lift", "noLift"));
                    break;
            }
        }

        /// <summary>마지막 기록 day를 도감에 반영하고 선택에 따라 조직도 chart의 신원 추리 또는 대피로로 이어 간다.</summary>
        internal IEnumerator Run(FoundationChart chart, CaseDay day)
        {
            yield return _journal.FinishFloor();
            if (_choice == 1)
            {
                yield return chart.Reveal(day);
                if (chart.Mismatch != null)
                {
                    GameSound.Play(SoundCue.LookupFail);
                    yield return Ask("identity", string.Format(Text("wrongName"), chart.ChosenName, Text(chart.Mismatch)), "title");
                    yield break;
                }
                GameSound.Play(SoundCue.LookupDone);
                yield return Ask("personnel", Text("personnelRecord"), "openOutbox");
                yield return Ask("outbox", Text("warning"), "recover");
                yield return Ask("incident", Text("rescue"), "next");
                yield return Ask("incident", Text("survivor"), "unlock");
            }
            yield return _journal.Escape();

            string prompt = Text("identified") + "\n\n" + Text("standby") + "\n\n" + Text("method");
            yield return Ask("verification", prompt, "liveCamera", "idRecord");

            bool filmed = _choice == 0;
            if (filmed) GameSound.Play(SoundCue.LookupFail);
            else CaseSave.Delete();
            yield return Ask(filmed ? "exposure" : "shelter", Text(filmed ? "exposureEnd" : "shelterEnd"), "title");
        }

        /// <summary>파일 단추 slot을 현재 문항의 번호로 바꾼다. 키보드나 클릭으로 이미 고른 값은 덮어쓰지 않는다.</summary>
        internal void Select(int slot)
        {
            if (_choice != NO_CHOICE || !_buttons[slot].gameObject.activeSelf) return;
            _choice = slot - _first;
        }

        /// <summary>heading과 내용 body 아래에 actions를 표시한다. 다음 프레임부터 클릭이나 숫자 키, 단일 동작은 Enter를 받아 선택 번호를 남긴다.</summary>
        internal IEnumerator Ask(string heading, string body, params string[] actions)
        {
            _title.text = Text(heading);
            _body.text = body;
            _choice = NO_CHOICE;
            // 선택지를 연달아 클릭해도 다음 기록을 넘기지 않도록 마지막 줄은 진행 단추 전용으로 남긴다.
            bool single = actions.Length == 1;
            _first = _buttons.Length - (single ? 1 : actions.Length + 1);
            for (int i = 0; i < actions.Length; i++)
            {
                int slot = _first + i;
                _buttons[slot].gameObject.SetActive(true);
                string key = single ? "Enter" : (i + 1).ToString();
                _labels[slot].text = _view.Editing ? Text(actions[i]) : $"[{key}]    {Text(actions[i])}";
            }
            FitChoices(actions.Length);

            while (_choice == NO_CHOICE)
            {
                yield return null;
                _view.Animate();
                if (_view.Editing)
                {
                    if (Keyboard.current?.ctrlKey.isPressed == true && GameInputManager.TryConsumeConfirm()) Select(_first);
                }
                else if (single && GameInputManager.TryConsumeConfirm()) Select(_first);
                else if (!single && GameInputManager.TryReadDigit(out int digit) && digit >= 1 && digit <= actions.Length)
                    Select(_first + digit - 1);
            }
            EventSystem.current.SetSelectedGameObject(null);
            for (int i = 0; i < actions.Length; i++) _buttons[_first + i].gameObject.SetActive(false);
        }

        /// <summary>현재 언어의 본문이 긴 경우 선택지 count개의 간격은 유지하며 마지막 줄 아래로 내린다.</summary>
        private void FitChoices(int count)
        {
            float minimum = _view.Arrange();
            RectTransform body = _body.rectTransform;
            RectTransform first = (RectTransform)_buttons[_first].transform;
            RectTransform window = (RectTransform)first.parent;
            float height = Mathf.Max(minimum, _body.GetPreferredValues(_body.text, body.rect.width, Mathf.Infinity).y);
            Vector3 bottom = body.TransformPoint(0f, body.rect.yMax - height, 0f);
            float top = window.InverseTransformPoint(bottom).y - window.rect.yMax - 16f;
            float shift = Mathf.Min(0f, top - first.rect.yMax - _buttonY[_first]);
            for (int i = _first; i < _first + count; i++)
            {
                RectTransform row = (RectTransform)_buttons[i].transform;
                row.anchoredPosition = new Vector2(row.anchoredPosition.x, _buttonY[i] + shift);
            }
        }
    }
}

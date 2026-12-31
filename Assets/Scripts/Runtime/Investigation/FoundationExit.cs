using System.Collections;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>기록 열람 창에서 사고 경위를 추리하고 본인 확인과 마지막 노크에 대한 선택을 진행한다.</summary>
    internal sealed class FoundationExit
    {
        private const int NO_CHOICE = -1;
        private readonly TMP_Text _title;
        private readonly TMP_Text _body;
        private readonly Button[] _buttons;
        private readonly TMP_Text[] _labels;
        private readonly float[] _buttonY;
        private int _first;
        private int _choice = NO_CHOICE;

        /// <summary>기록 창의 title과 body, 위에서 아래 순서의 파일 단추 buttons와 글 labels를 퇴실 신청서에 연결한다.</summary>
        internal FoundationExit(TMP_Text title, TMP_Text body, Button[] buttons, TMP_Text[] labels)
        {
            _title = title;
            _body = body;
            _buttons = buttons;
            _labels = labels;
            _buttonY = System.Array.ConvertAll(buttons, button => ((RectTransform)button.transform).anchoredPosition.y);
        }

        /// <summary>사고 기록과 퇴실 문구 key를 현재 언어의 게임 표에서 읽어 반환한다.</summary>
        private static string Text(string key) => new LocalizedString("Game", "foundation.exit." + key).GetLocalizedString();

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

        /// <summary>기록 렌즈 number에 따라 해당 시신의 사인을 묻고, 오답이면 증거를 다시 대조할 수 있게 한다.</summary>
        internal IEnumerator ReconstructIncident(string number)
        {
            switch (number)
            {
                case "F-01":
                    yield return Solve("restraint", "restraintClues", "restraintQuestion",
                        ("seat", "noSeat"), ("crush", "noCrush"), ("transfer", null));
                    break;
                case "F-02":
                    yield return Solve("moth", "mothClues", "mothQuestion",
                        ("fuse", "wrongFuse"), ("aging", null), ("dust", "wrongDust"));
                    break;
                case "F-03":
                    yield return Solve("bell", "bellClues", "bellQuestion",
                        ("resonance", null), ("intruder", "noEntry"), ("blast", "noBlast"));
                    break;
            }
        }

        /// <summary>조직도 chart에서 확정한 이름이 틀리면 사망 기록을 연다. 맞으면 발신함과 knockInterval 간격의 노크 뒤 응답에 따른 결말을 표시한다.</summary>
        internal IEnumerator Run(FoundationChart chart, float knockInterval)
        {
            if (chart.Mismatch != null)
            {
                GameSound.Play(SoundCue.LookupFail);
                yield return Ask("identity", string.Format(Text("wrongName"), chart.ChosenName, Text(chart.Mismatch)), "title");
                yield break;
            }
            GameSound.Play(SoundCue.LookupDone);
            yield return Ask("outbox", Text("warning"), "recover");
            yield return Ask("incident", Text("rescue"), "next");
            yield return Ask("incident", Text("survivor"), "unlock");

            _title.text = Text("door");
            _body.text = Text("unlocked");
            GameSound.Play(SoundCue.ScopeReset);
            GameSound.HushLoops(0f, knockInterval);
            for (int i = 0; i < 2; i++)
            {
                yield return Wait(knockInterval);
                GameSound.Play(SoundCue.ScopeRingStep);
                _body.text += (i == 0 ? "\n\n" : "  ") + Text("knock");
            }
            yield return Wait(knockInterval);
            yield return Ask("door", _body.text + "\n\n" + Text("listen"), "reply", "silence");

            bool replied = _choice == 0;
            if (replied) GameSound.Play(SoundCue.ScopeRingStep);
            if (!replied) CaseSave.Delete();
            yield return Ask(replied ? "echo" : "shelter", Text(replied ? "echoEnd" : "shelterEnd"), "title");
        }

        /// <summary>연출 시계로 seconds만큼 기다리는 동안 선택 단추를 열지 않는다.</summary>
        private static IEnumerator Wait(float seconds)
        {
            for (float elapsed = 0f; elapsed < seconds; elapsed += PauseClock.DeltaTime) yield return null;
        }

        /// <summary>파일 단추 slot을 현재 문항의 번호로 바꾼다. 키보드나 클릭으로 이미 고른 값은 덮어쓰지 않는다.</summary>
        internal void Select(int slot)
        {
            if (_choice != NO_CHOICE || !_buttons[slot].gameObject.activeSelf) return;
            _choice = slot - _first;
        }

        /// <summary>heading과 내용 body 아래에 actions를 표시한다. 다음 프레임부터 클릭이나 숫자 키, 단일 동작은 Enter를 받아 선택 번호를 남긴다.</summary>
        private IEnumerator Ask(string heading, string body, params string[] actions)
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
                _labels[slot].text = $"[{key}]    {Text(actions[i])}";
            }
            FitChoices(actions.Length);

            while (_choice == NO_CHOICE)
            {
                yield return null;
                if (single && GameInputManager.TryConsumeConfirm()) Select(_first);
                else if (!single && GameInputManager.TryReadDigit(out int digit) && digit >= 1 && digit <= actions.Length)
                    Select(_first + digit - 1);
            }
            EventSystem.current.SetSelectedGameObject(null);
            for (int i = 0; i < actions.Length; i++) _buttons[_first + i].gameObject.SetActive(false);
        }

        /// <summary>현재 언어의 본문이 긴 경우 선택지 count개의 간격은 유지하며 마지막 줄 아래로 내린다.</summary>
        private void FitChoices(int count)
        {
            RectTransform body = _body.rectTransform;
            RectTransform first = (RectTransform)_buttons[_first].transform;
            RectTransform window = (RectTransform)first.parent;
            float height = _body.GetPreferredValues(_body.text, body.rect.width, Mathf.Infinity).y;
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

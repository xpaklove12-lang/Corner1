using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>상담 중 얻은 기억을 조각별로 보관하고 질문을 고르기 전에 내용을 펼쳐 보여 준다.</summary>
    [Serializable]
    internal sealed class IrisMemoryReader
    {
        [Header("기억 조각 열람")]
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI[] _thoughts;
        [SerializeField] private TextMeshProUGUI _guide;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.32f;
        [SerializeField, Min(0f)] private float _lineInterval = 0.24f;
        [SerializeField] private IrisDeduction[] _deductions;
        [SerializeField] private IrisMemoryShelf _shelf;
        private readonly List<string[]> _collected = new List<string[]>();

        private IrisDeduction Current => _deductions[_collected.Count - 1];

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>script에서 이전 count판의 단서와 정답을 찾아 수집창과 이후 약품 제조에 쓰는 기억을 복원한다.</summary>
        internal void Restore(int count, DialogueScript script, IrisView view)
        {
            for (int i = 0; i < count; i++)
            {
                var memory = script.FindTrigger($"iris:{i + 1}");
                _collected.Add(memory.SituationLines.ConvertAll(DialogueUI.Unquote).ToArray());
                string answer = Current.Answer.Replace('\n', ' ');
                ConsultationMemories.Store(i, answer);
                if (count < _deductions.Length) _shelf.Restore(i, answer, view);
            }
        }
#endif

        /// <summary>이번 판의 lines를 열람 목록에 저장하고 total과 view로 단서를 표시한다. 맞힌 해석을 조각에 새겨 수집창으로 보낸다.</summary>
        internal IEnumerator Collect(List<string> lines, int total, IrisView view)
        {
            _collected.Add(lines.ConvertAll(DialogueUI.Unquote).ToArray());
            int latest = _collected.Count - 1;
            int index = latest;
            float elapsed = 0f;
            float duration = _thoughts.Length * _lineInterval + _fadeSeconds;
            Display(index, total);
            while (true)
            {
                Paint(elapsed);
                yield return null;
                if (ModalInput.Blocks(Modal.Clues | Modal.Encounter)) continue;
                elapsed += Time.unscaledDeltaTime;
                int step = latest > 0 ? BrowseStep() : 0;
                if (step != 0)
                {
                    index = (index + step + _collected.Count) % _collected.Count;
                    view.ShowCollected(index);
                    Display(index, total);
                    elapsed = duration;
                    GameSound.Play(SoundCue.RingSelect);
                }
                else if (Confirmed())
                {
                    if (elapsed >= duration) break;
                    elapsed = duration;
                }
            }

            yield return SortEvidence(view, index);
            _title.gameObject.SetActive(false);
            foreach (TextMeshProUGUI text in _thoughts) text.gameObject.SetActive(false);
            _guide.gameObject.SetActive(false);
            GameSound.Play(SoundCue.Advance);
        }

        /// <summary>index에 해당하는 조각의 생각을 꺼내고 total을 기준으로 조각 번호와 열람 안내를 갱신한다.</summary>
        private void Display(int index, int total)
        {
            string label = index == _collected.Count - 1 ? "달튼의 속마음" : "모은 기억 조각";
            _title.text = $"{Strings.Scene(label)}     {index + 1:00} / {total:00}";
            _title.gameObject.SetActive(true);
            for (int i = 0; i < _thoughts.Length; i++)
            {
                _thoughts[i].text = _collected[index][i];
                _thoughts[i].gameObject.SetActive(true);
            }
            _guide.text = (_collected.Count > 1 ? Strings.Scene("A D   조각 이동") + "       " : "")
                + Strings.Scene("Space   추리하기");
            _guide.gameObject.SetActive(true);
        }

        /// <summary>view와 현재 조각 index를 받아 진심에 대한 해석을 고르게 한다. 기억과 모순되는 선택은 해당 생각을 보여 주고 다시 고른다.</summary>
        private IEnumerator SortEvidence(IrisView view, int index)
        {
            int selected = 0;
            ShowOptions(view, selected);
            while (true)
            {
                yield return null;
                if (ModalInput.Blocks(Modal.Clues | Modal.Encounter)) continue;
                int step = BrowseStep();
                if (step != 0)
                {
                    index = Wrap(index + step);
                    yield return Review(view, index, -1);
                    ShowOptions(view, selected);
                    continue;
                }
                int vertical = SelectStep();
                if (vertical != 0)
                {
                    selected = (selected + vertical + _thoughts.Length) % _thoughts.Length;
                    ShowOptions(view, selected);
                    GameSound.Play(SoundCue.RingSelect);
                    continue;
                }
                int choice = Pick(selected);
                if (choice < 0) continue;
                selected = choice;
                if (Current.Fits(selected, out int fragment, out int line))
                {
                    foreach (TextMeshProUGUI text in _thoughts) text.gameObject.SetActive(false);
                    _guide.gameObject.SetActive(false);
                    _title.text = Strings.Scene("기억 조각 각인");
                    yield return _shelf.Inscribe(_collected.Count - 1, Current.Text(selected), view);
                    yield break;
                }
                GameSound.Play(SoundCue.OrbWrong);
                index = fragment;
                yield return Review(view, index, line);
                ShowOptions(view, selected);
            }
        }

        /// <summary>현재 조각 수를 기준으로 index가 처음과 끝을 순환하도록 보정해 반환한다.</summary>
        private int Wrap(int index) => (index + _collected.Count) % _collected.Count;

        /// <summary>숫자 키와 클릭한 줄로 고른 해석의 위치를 반환한다. 일반 확인은 selected를 쓰고 선택하지 않았으면 -1을 반환한다.</summary>
        private int Pick(int selected)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) return 0;
                if (kb.digit2Key.wasPressedThisFrame) return 1;
                if (kb.digit3Key.wasPressedThisFrame) return 2;
            }
            if (!Confirmed()) return -1;
            if (Mouse.current?.leftButton.wasPressedThisFrame != true) return selected;
            Vector2 point = Mouse.current.position.ReadValue();
            return Array.FindIndex(_thoughts, t =>
                RectTransformUtility.RectangleContainsScreenPoint(t.rectTransform, point, t.canvas.worldCamera));
        }

        /// <summary>view에 마지막 조각과 세 가지 해석을 놓고 선택한 selected 줄에 밑줄을 긋는다.</summary>
        private void ShowOptions(IrisView view, int selected)
        {
            view.ShowCollected(_collected.Count - 1);
            _title.text = Current.Question;
            for (int i = 0; i < _thoughts.Length; i++)
            {
                string text = $"{i + 1}.  {Current.Text(i)}";
                _thoughts[i].text = selected == i ? $"<u>{text}</u>" : text;
                _thoughts[i].canvasRenderer.SetAlpha(selected == i ? 1f : 0.68f);
            }
            _guide.text = Strings.Scene("A D  기억 보기     W S  선택     Space  결정");
        }

        /// <summary>view에 index 조각을 다시 띄운다. line이 지정되어 있으면 놓친 생각을 강조하고, 확인하면 해석 선택으로 돌아간다.</summary>
        private IEnumerator Review(IrisView view, int index, int line)
        {
            while (true)
            {
                view.ShowCollected(index);
                Display(index, _collected.Count);
                _title.text = line >= 0 ? Strings.Scene("이 말은 어떻게 설명하지?") : $"기억 조각    {index + 1:00} / {_collected.Count:00}";
                _guide.text = Strings.Scene("A D  조각 이동      Space  돌아가기");
                for (int i = 0; i < _thoughts.Length; i++)
                    _thoughts[i].canvasRenderer.SetAlpha(line < 0 || line == i ? 1f : 0.52f);
                int step;
                do
                {
                    yield return null;
                    step = 0;
                    if (ModalInput.Blocks(Modal.Clues | Modal.Encounter)) continue;
                    if (Confirmed()) yield break;
                    step = BrowseStep();
                } while (step == 0);
                index = Wrap(index + step);
                line = -1;
                GameSound.Play(SoundCue.RingSelect);
            }
        }

        /// <summary>위아래 키 또는 패드 입력을 읽어 고를 해석의 이동 방향을 반환한다.</summary>
        private static int SelectStep()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if (pad?.dpad.up.wasPressedThisFrame == true || (kb != null
                && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))) return -1;
            if (pad?.dpad.down.wasPressedThisFrame == true || (kb != null
                && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame))) return 1;
            return 0;
        }

        /// <summary>표시 후 지난 시간 elapsed로 제목과 각 생각, 안내의 투명도를 순서대로 높인다.</summary>
        private void Paint(float elapsed)
        {
            _title.canvasRenderer.SetAlpha(Mathf.SmoothStep(0f, 1f, elapsed / _fadeSeconds));
            for (int i = 0; i < _thoughts.Length; i++)
            {
                float t = (elapsed - (i + 1) * _lineInterval) / _fadeSeconds;
                _thoughts[i].canvasRenderer.SetAlpha(Mathf.SmoothStep(0f, 1f, t));
            }
            _guide.canvasRenderer.SetAlpha(_thoughts[_thoughts.Length - 1].canvasRenderer.GetAlpha());
        }

        /// <summary>좌우 키와 휠, 방향 패드를 읽어 이전 조각은 -1, 다음은 1, 입력이 없으면 0을 반환한다.</summary>
        private static int BrowseStep()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            float wheel = Mouse.current?.scroll.y.ReadValue() ?? 0f;
            if (wheel > 0f || pad?.dpad.left.wasPressedThisFrame == true
                || (kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame))) return -1;
            if (wheel < 0f || pad?.dpad.right.wasPressedThisFrame == true
                || (kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame))) return 1;
            return 0;
        }

        /// <summary>키보드, 패드와 화면 클릭에서 이번 프레임에 기억 읽기를 마치는 입력이 있었는지 반환한다.</summary>
        private static bool Confirmed()
        {
            Keyboard kb = Keyboard.current;
            return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                || Gamepad.current?.buttonSouth.wasPressedThisFrame == true || AdvanceClick.PressedThisFrame();
        }
    }
}

using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 기상 독백의 선택지를 읽고 기존 글 칸에 표시한다. 고른 장소는 이후 독백의 [choice]에 넣는다.
    /// </summary>
    public class OpeningChoices
    {
        private readonly Dictionary<int, List<string>> _options = new Dictionary<int, List<string>>();
        private readonly List<int> _starts = new List<int>();
        private readonly HashSet<int> _answered = new HashSet<int>();
        private List<string> _active;
        private string _prompt;
        private string _value = "";
        private int _line;
        private int _selected;

        public bool IsOpen => _active != null;

        /// <summary>
        /// CSV의 @wake 대사와 바로 앞 대사에 붙는 wake_choice 줄을 읽는다.
        /// asset을 사용하며, 독백 목록을 반환하고 줄별 선택지와 응답 상태를 초기화한다.
        /// </summary>
        public List<string> Read(TextAsset asset)
        {
            _options.Clear();
            Reset();
            var lines = new List<string>();
            var errors = new List<string>();
            foreach (Csv.Row row in Csv.Read(asset, errors))
            {
                if (row["id"] != EndingScript.Wake) continue;
                if (row[Csv.SECTION] == Csv.SECTION_LINE)
                {
                    string text = row["text"].Replace("\\n", "\n");
                    if (text.Length > 0) lines.AddRange(text.Split('\n'));
                }
                else if (row[Csv.SECTION] == "wake_choice")
                {
                    if (lines.Count == 0 || row["text"].Length == 0)
                    {
                        errors.Add($"{row.Line}행 기상 선택지 앞에 독백이 없거나 선택지 글이 비어 있다.");
                        continue;
                    }
                    int line = lines.Count - 1;
                    if (!_options.TryGetValue(line, out List<string> options))
                        _options[line] = options = new List<string>();
                    options.Add(row["text"]);
                }
            }
            foreach (string error in errors) Debug.LogError($"[기상 CSV] {asset.name}: {error}", asset);
            return lines;
        }

        /// <summary>
        /// 새 독백을 위해 선택 결과를 지운다. 입력값은 없으며, 응답 기록과 현재 선택을 초기화한다.
        /// </summary>
        public void Reset()
        {
            _answered.Clear();
            _active = null;
            _value = "";
            _selected = 0;
        }

        /// <summary>
        /// 해당 독백에 아직 답하지 않은 선택지가 있으면 연다.
        /// line, text, prompt를 사용하며, 선택지를 표시했으면 true를 반환한다.
        /// </summary>
        public bool Open(int line, Text text, string prompt)
        {
            if (_answered.Contains(line) || !_options.TryGetValue(line, out List<string> options)) return false;
            _active = options;
            _line = line;
            _prompt = Resolve(prompt);
            _selected = 0;
            Draw(text);
            return true;
        }

        /// <summary>
        /// 독백의 선택 결과 치환 문구를 채운다. text를 사용하며, 고른 장소를 넣은 문자열을 반환한다.
        /// </summary>
        public string Resolve(string text)
        {
            char last = _value.Length > 0 ? _value[_value.Length - 1] : '\0';
            bool consonant = last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
            return text.Replace("[choice]다", _value + (consonant ? "이다" : "다")).Replace("[choice]", _value);
        }

        /// <summary>
        /// 선택 중 숫자, 방향키, 확인 키, 패드와 글 칸 클릭을 처리한다.
        /// text와 현재 입력을 사용하며, 답을 확정했으면 true를 반환하고 선택 결과를 저장한다.
        /// </summary>
        public bool Poll(Text text)
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            for (int i = 0; i < _active.Count && i < 9; i++)
                if (kb != null && (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame
                    || kb[(Key)((int)Key.Numpad1 + i)].wasPressedThisFrame)) return Choose(i);
            int delta = 0;
            if ((kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame))
                || (pad != null && pad.dpad.up.wasPressedThisFrame)) delta = -1;
            if ((kb != null && (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame))
                || (pad != null && pad.dpad.down.wasPressedThisFrame)) delta = 1;
            if (delta != 0)
            {
                _selected = (_selected + delta + _active.Count) % _active.Count;
                Draw(text);
            }
            if ((kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame
                || kb.numpadEnterKey.wasPressedThisFrame)) || (pad != null && pad.buttonSouth.wasPressedThisFrame))
                return Choose(_selected);
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                int clicked = HitOption(text, mouse.position.ReadValue());
                if (clicked >= 0) return Choose(clicked);
            }
            return false;
        }

        /// <summary>
        /// 선택한 항목을 확정한다. index를 사용하며, 유효하면 장소와 응답 기록을 저장하고 true를 반환한다.
        /// </summary>
        public bool Choose(int index)
        {
            if (_active == null || index < 0 || index >= _active.Count) return false;
            _value = _active[index];
            _answered.Add(_line);
            _active = null;
            GameSound.Play(SoundCue.Advance);
            return true;
        }

        /// <summary>
        /// 기존 독백 글 칸에 질문과 번호가 붙은 선택지를 표시한다.
        /// text, 현재 선택지와 선택 위치를 사용하며, 글을 즉시 전부 보여 준다.
        /// </summary>
        private void Draw(Text text)
        {
            var content = new StringBuilder(_prompt).Append("\n\n");
            _starts.Clear();
            for (int i = 0; i < _active.Count; i++)
            {
                _starts.Add(content.Length);
                content.Append(i == _selected ? "> " : "  ").Append(i + 1).Append(". ").Append(_active[i]);
                if (i < _active.Count - 1) content.Append('\n');
            }
            Typewriter.SetText(text, content.ToString());
            Typewriter typer = text != null ? text.GetComponent<Typewriter>() : null;
            if (typer != null) typer.Complete();
        }

        /// <summary>
        /// 클릭한 글 줄이 어느 선택지에 속하는지 계산한다.
        /// text와 화면 위치를 사용하며, 선택지 밖이면 -1을 반환한다.
        /// </summary>
        private int HitOption(Text text, Vector2 screen)
        {
            if (text == null || !CameraAspectFit.InFrame(screen)) return -1;
            Canvas canvas = text.canvas;
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(text.rectTransform, screen, camera, out Vector2 local)
                || !text.rectTransform.rect.Contains(local)) return -1;
            IList<UILineInfo> lines = text.cachedTextGenerator.lines;
            float y = local.y * text.pixelsPerUnit;
            for (int i = 0; i < lines.Count; i++)
            {
                UILineInfo line = lines[i];
                if (y > line.topY || y < line.topY - line.height) continue;
                for (int option = _starts.Count - 1; option >= 0; option--)
                    if (line.startCharIdx >= _starts[option]) return option;
            }
            return -1;
        }
    }
}

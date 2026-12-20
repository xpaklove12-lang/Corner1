using System;
using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 기상 독백의 블록과 선택지를 읽고 기존 글 칸에 표시한다.
    /// 선택지에 goto가 있으면 해당 분기 대사창으로 이동하고, 분기 끝에 goto가 있으면 메인 독백 등으로 합류한다.
    /// 고른 장소는 이후 독백의 [choice]에 넣는다.
    /// </summary>
    public class OpeningChoices
    {
        private const int MAX_BLOCK_JUMPS = 256;

        private class WakeOption
        {
            public string Text = "";
            public string Goto = "";
        }

        private class WakeBlock
        {
            public string Id = "";
            public string Goto = "";
            public int MainStartLine = -1;
            public readonly List<string> Lines = new List<string>();
            public readonly List<SoundCue?> LineSounds = new List<SoundCue?>();
            public readonly List<WakeOption> Choices = new List<WakeOption>();
            public bool IsMain => EndingScript.IsWakeMainId(Id);
        }

        private readonly List<WakeBlock> _blocks = new List<WakeBlock>();
        private readonly Dictionary<string, int> _byId = new Dictionary<string, int>();
        private readonly HashSet<string> _branchTargets = new HashSet<string>();
        private readonly HashSet<int> _answeredBlocks = new HashSet<int>();
        private readonly List<int> _starts = new List<int>();
        private List<WakeOption> _active;
        private string _prompt = "";
        private string _value = "";
        private string _pendingGoto = "";
        private bool _justChose;
        private int _blockIndex = -1;
        private int _lineInBlock;
        private int _playedLineIndex;
        private int _jumpCount;
        private int _selected;

        public bool IsOpen => _active != null;
        public bool HasBlocks => _blocks.Count > 0;
        public bool HasCurrentLine => _blockIndex >= 0 && _blockIndex < _blocks.Count && _lineInBlock >= 0 && _lineInBlock < _blocks[_blockIndex].Lines.Count;
        public string CurrentLine => HasCurrentLine ? _blocks[_blockIndex].Lines[_lineInBlock] : "";
        public int PlayedLineIndex => _playedLineIndex;
        /// <summary>효과음 매칭용 메인 독백 기준 줄 번호. 분기 대사창 재생 중에는 -1이다.</summary>
        public int SoundLineIndex => HasCurrentLine && _blocks[_blockIndex].IsMain && _blocks[_blockIndex].MainStartLine >= 0
            ? _blocks[_blockIndex].MainStartLine + _lineInBlock
            : -1;
        /// <summary>CSV의 sound 열로 직접 효과음을 지정한 줄이 하나라도 있는지.</summary>
        public bool HasExplicitSounds { get; private set; }
        /// <summary>현재 줄에 CSV sound 열로 지정된 효과음. 없으면 null이다.</summary>
        public SoundCue? CurrentSoundCue => HasCurrentLine && _lineInBlock < _blocks[_blockIndex].LineSounds.Count
            ? _blocks[_blockIndex].LineSounds[_lineInBlock]
            : null;
        /// <summary>오프닝 흐름 끝에서 특정 장면(scene)으로 이어지도록 지정된 ID. 없으면 빈 값이다.</summary>
        public string TargetSceneId { get; private set; } = "";

        /// <summary>
        /// CSV의 오프닝 독백(@wake 및 @wake.이름) 블록과 바로 뒤따르는 wake_choice 줄을 읽는다.
        /// asset을 사용하며, 전체 독백 줄 목록을 반환하고 블록 흐름과 응답 상태를 초기화한다.
        /// </summary>
        public List<string> Read(TextAsset asset)
        {
            _blocks.Clear();
            _byId.Clear();
            _branchTargets.Clear();
            HasExplicitSounds = false;
            var allLines = new List<string>();
            var errors = new List<string>();
            WakeBlock current = null;
            int mainLineCount = 0;

            foreach (Csv.Row row in Csv.Read(asset, errors))
            {
                string id = row["id"];
                if (!EndingScript.IsWakeId(id)) continue;
                string section = row[Csv.SECTION];
                if (section == Csv.SECTION_LINE)
                {
                    string text = row["text"].Replace("\\n", "\n");
                    string go = row["goto"];
                    string soundName = row["sound"];
                    SoundCue? lineCue = null;
                    if (soundName.Length > 0)
                    {
                        if (Enum.TryParse(soundName, true, out SoundCue parsed))
                        {
                            lineCue = parsed;
                            HasExplicitSounds = true;
                        }
                        else
                        {
                            errors.Add($"{row.Line}행 모르는 sound 값 '{soundName}'.");
                        }
                    }
                    // 설정(goto)은 같은 블록의 첫 행에만 붙으므로, 뒤따르는 같은 ID의 빈 goto 행은 같은 블록에 이어 붙인다.
                    bool startNew = current == null || current.Id != id || current.Choices.Count > 0 || go.Length > 0;
                    if (startNew)
                    {
                        current = new WakeBlock { Id = id, Goto = go };
                        if (current.IsMain) current.MainStartLine = mainLineCount;
                        if (!_byId.ContainsKey(id)) _byId[id] = _blocks.Count;
                        _blocks.Add(current);
                    }
                    if (text.Length > 0 || lineCue.HasValue)
                    {
                        string[] parts = text.Split('\n');
                        for (int p = 0; p < parts.Length; p++)
                        {
                            current.Lines.Add(parts[p]);
                            current.LineSounds.Add(p == 0 ? lineCue : null);
                        }
                        allLines.AddRange(parts);
                        if (current.IsMain) mainLineCount += parts.Length;
                    }
                }
                else if (section == "wake_choice")
                {
                    if (id == EndingScript.UnlinkedWake) continue;
                    if (current == null || current.Lines.Count == 0 || row["text"].Length == 0)
                    {
                        errors.Add($"{row.Line}행 기상 선택지 앞에 독백이 없거나 선택지 글이 비어 있다.");
                        continue;
                    }
                    if (current.Id != id) continue;
                    string go = row["goto"];
                    current.Choices.Add(new WakeOption { Text = row["text"], Goto = go });
                    if (go.Length > 0 && go != EndingScript.EndGoto) _branchTargets.Add(go);
                }
            }
            foreach (string error in errors) Debug.LogError($"[기상 CSV] {asset.name}: {error}", asset);
            Reset();
            return allLines;
        }

        /// <summary>
        /// 새 독백을 위해 선택 결과와 블록 진행 위치를 처음으로 되돌린다.
        /// 입력값은 없으며, 응답 기록과 현재 블록·줄 위치를 초기화한다.
        /// </summary>
        public void Reset()
        {
            _answeredBlocks.Clear();
            _active = null;
            _value = "";
            _pendingGoto = "";
            TargetSceneId = "";
            _justChose = false;
            _selected = 0;
            _lineInBlock = 0;
            _playedLineIndex = 0;
            _jumpCount = 0;
            _blockIndex = FindStartBlock();
        }

        /// <summary>
        /// 현재 독백 줄이 블록의 마지막 줄이고 아직 답하지 않은 선택지가 있으면 선택지를 연다.
        /// text를 사용하며, 선택지를 표시했으면 true를 반환한다.
        /// </summary>
        public bool OpenCurrent(Text text)
        {
            if (!HasCurrentLine) return false;
            WakeBlock block = _blocks[_blockIndex];
            if (_lineInBlock != block.Lines.Count - 1 || block.Choices.Count == 0 || _answeredBlocks.Contains(_blockIndex)) return false;
            _active = block.Choices;
            PlayMetrics.ChoiceShown();
            _prompt = Resolve(block.Lines[_lineInBlock]);
            _selected = 0;
            Draw(text);
            return true;
        }

        /// <summary>
        /// 다음 독백 줄로 진행한다. 블록 끝에서는 선택지 goto, 블록 goto, 또는 다음 메인 블록으로 이동한다.
        /// 입력값은 없으며, 다음 줄이 있으면 true, 독백이 끝났으면 false를 반환한다.
        /// </summary>
        public bool AdvanceLine()
        {
            if (!HasCurrentLine) return false;
            WakeBlock block = _blocks[_blockIndex];
            if (_lineInBlock + 1 < block.Lines.Count)
            {
                _lineInBlock++;
                _playedLineIndex++;
                return true;
            }

            int next = ResolveNextBlock(block);
            _pendingGoto = "";
            _justChose = false;
            if (next < 0 || next >= _blocks.Count || _blocks[next].Lines.Count == 0 || ++_jumpCount > MAX_BLOCK_JUMPS)
            {
                _blockIndex = -1;
                return false;
            }
            _blockIndex = next;
            _lineInBlock = 0;
            _playedLineIndex++;
            return true;
        }

        /// <summary>
        /// 독백의 선택 결과 치환 문구를 채운다.
        /// text를 사용하며, 고른 장소를 넣은 문자열을 반환한다.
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
        /// 선택한 항목을 확정한다.
        /// index를 사용하며, 유효하면 선택 글과 이동 대상(goto), 응답 기록을 저장하고 true를 반환한다.
        /// </summary>
        public bool Choose(int index)
        {
            if (_active == null || index < 0 || index >= _active.Count) return false;
            PlayMetrics.ChoiceMade("opening", index, _active.Count);
            WakeOption chosen = _active[index];
            _value = chosen.Text;
            _pendingGoto = chosen.Goto;
            _justChose = true;
            _answeredBlocks.Add(_blockIndex);
            _active = null;
            GameSound.Play(SoundCue.Advance);
            return true;
        }

        /// <summary>
        /// 독백을 시작할 첫 블록을 찾는다. 대사가 있는 첫 메인 @wake 블록이 우선이다.
        /// 입력값은 없으며, 블록 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int FindStartBlock()
        {
            for (int i = 0; i < _blocks.Count; i++)
                if (_blocks[i].IsMain && _blocks[i].Lines.Count > 0) return i;
            for (int i = 0; i < _blocks.Count; i++)
                if (_blocks[i].Lines.Count > 0) return i;
            return -1;
        }

        /// <summary>
        /// 현재 블록이 끝났을 때 이어서 재생할 다음 블록 번호를 구한다.
        /// block을 사용하며, 다음 블록 번호 또는 종료(-1)를 반환한다.
        /// </summary>
        private int ResolveNextBlock(WakeBlock block)
        {
            if (_pendingGoto.Length > 0)
            {
                if (_pendingGoto == EndingScript.EndGoto) return -1;
                if (_byId.TryGetValue(_pendingGoto, out int target)) return target;
                if (!_pendingGoto.StartsWith("@")) TargetSceneId = _pendingGoto;
                return -1;
            }
            if (block.Goto.Length > 0)
            {
                if (block.Goto == EndingScript.EndGoto) return -1;
                if (_byId.TryGetValue(block.Goto, out int target)) return target;
                if (!block.Goto.StartsWith("@")) TargetSceneId = block.Goto;
                return -1;
            }
            // 분기 전용 블록(@wake.이름)은 goto가 비어 있으면 메인 글에 붙지 않고 독백을 끝낸다.
            if (!block.IsMain && !_justChose) return -1;
            for (int i = _blockIndex + 1; i < _blocks.Count; i++)
            {
                WakeBlock candidate = _blocks[i];
                if (candidate.Lines.Count == 0 || !candidate.IsMain) continue;
                if (_branchTargets.Contains(candidate.Id)) continue;
                return i;
            }
            return -1;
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
                content.Append(i == _selected ? "> " : "  ").Append(i + 1).Append(". ").Append(_active[i].Text);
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

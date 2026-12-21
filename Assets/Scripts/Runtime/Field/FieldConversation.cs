using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 필드 글 상자의 대화를 맡는다. 여러 줄을 Space로 한 줄씩 넘기고, 줄마다 말하는 사람과 얼굴이 다를 수 있으며, 보인 줄은 대화 기록에 남긴다.
    /// 글 상자를 그리는 일은 GameFlowUI가 한다.
    /// </summary>
    public class FieldConversation
    {
        // 말하는 사람이 없는 줄(주인공의 서술, 생각, 행동) 앞에 붙는 표시
        private const string NARRATION_PREFIX = "* ";

        private List<string> _lines;
        private string _speaker;
        private List<string> _speakers;
        private List<Sprite> _portraits;
        private int _index;
        private Action _done;

        /// <summary>글 상자가 떠 있는지</summary>
        public bool Showing { get; private set; }

        internal bool AtLastLine => Showing && _index == _lines.Count - 1;

        /// <summary>글 상자에 보일 글. 말하는 사람이 있으면 첫 줄이 이름이다</summary>
        public string Text { get; private set; } = "";

        /// <summary>글 상자에 보일 얼굴 (없으면 글만)</summary>
        public Sprite Portrait { get; private set; }

        /// <summary>지금 줄의 원래 글. 줄 앞 표시와 이름을 붙이기 전 글이다</summary>
        public string Line { get; private set; } = "";

        /// <summary>지금 줄을 말하는 사람의 원래 이름 (주인공 줄이면 빈 글)</summary>
        public string Speaker => _speaker ?? "";

        /// <summary>
        /// 여러 줄 대화를 연다. Space로 한 줄씩 넘기고, 마지막 줄 다음 Space에서 닫히며 done이 불린다.
        /// speaker, portrait, lines, done을 사용하며, 글 상자 상태와 얼굴, 대화 기록을 바꾼다.
        /// </summary>
        public void Show(string speaker, Sprite portrait, List<string> lines, Action done)
        {
            _lines = lines != null && lines.Count > 0 ? lines : new List<string> { "…" };
            _speaker = speaker;
            _speakers = null;
            _portraits = null;
            _index = 0;
            _done = done;
            Portrait = portrait;
            Showing = true;
            ShowLine();
        }

        /// <summary>
        /// 줄마다 말하는 사람과 얼굴이 다른 대화를 연다 (필드 대화 CSV용).
        /// speakers, portraits, lines(같은 길이), done을 사용하며, 글 상자 상태와 대화 기록을 바꾼다.
        /// </summary>
        public void ShowLines(List<string> speakers, List<Sprite> portraits, List<string> lines, Action done)
        {
            Show(speakers != null && speakers.Count > 0 ? speakers[0] : null,
                portraits != null && portraits.Count > 0 ? portraits[0] : null, lines, done);
            _speakers = speakers;
            _portraits = portraits;
            ShowLine();
        }

        /// <summary>
        /// 대화를 다음 줄로 넘기고, 마지막 줄이면 닫은 뒤 완료 콜백을 부른다.
        /// 입력값은 없으며, 줄 번호와 글 상자 상태를 바꾼다.
        /// </summary>
        public void Advance()
        {
            if (_lines != null && _index < _lines.Count - 1)
            {
                _index++;
                ShowLine();
                return;
            }
            Action done = _done;
            Close();
            done?.Invoke();
        }

        /// <summary>
        /// 글 상자를 닫는다.
        /// 입력값은 없으며, 글과 얼굴, 대화 상태를 비운다.
        /// </summary>
        public void Close()
        {
            Showing = false;
            Text = "";
            Line = "";
            _speaker = null;
            Portrait = null;
            _lines = null;
            _speakers = null;
            _portraits = null;
            _done = null;
        }

        /// <summary>
        /// 지금 대화 줄을 글 상자 글로 만들고 대화 기록에 남긴다. 화면에는 현재 언어 이름을 보이고, 기록과 얼굴은 원래 이름으로 둔다.
        /// 대화 줄, 줄 번호, 말하는 사람을 사용하며, 글과 얼굴, 대화 기록을 바꾼다. 같은 줄을 다시 보여줘도 기록에는 한 번만 남는다.
        /// </summary>
        private void ShowLine()
        {
            int i = Mathf.Clamp(_index, 0, _lines.Count - 1);
            string line = _lines[i];
            if (_speakers != null && i < _speakers.Count) _speaker = _speakers[i];
            bool player = _speaker == DialogueScript.PlayerSpeaker;
            if (player) _speaker = "상담사";
            if (_portraits != null && i < _portraits.Count) Portrait = _portraits[i];
            Line = line;
            // 말하는 사람이 없는 주인공 줄에만 줄 앞 표시를 붙임
            // 말하는 사람이 있는 줄은 대화 칸과 같게 큰따옴표 없이 보인다.
            Text = string.IsNullOrEmpty(_speaker) ? NARRATION_PREFIX + line : $"{Strings.Name(_speaker)}\n{DialogueUI.Unquote(line)}";
            DialogueLog.Add(_speaker, line, player, string.IsNullOrEmpty(_speaker) ? null : Portrait);
        }
    }
}

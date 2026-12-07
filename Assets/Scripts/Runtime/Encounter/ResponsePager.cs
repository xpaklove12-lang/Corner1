using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 여러 줄인 선택지 반응을 한 줄씩 넘기는 상태를 맡는다. 마지막 줄을 넘기면 미뤄 둔 장면 이동을 돌려준다.
    /// 대화 칸에 무엇을 띄울지와 장면 이동은 디렉터가 한다.
    /// </summary>
    public class ResponsePager
    {
        private readonly List<string> _lines = new List<string>();
        private int _index;
        private int _doneFrame = -1;
        private int _beganFrame = -1;

        /// <summary>넘길 줄이 남아 있는지(지금 줄 포함)</summary>
        public bool Active => _lines.Count > 0;

        /// <summary>마지막 줄을 넘긴 뒤 갈 곳. 없으면 null이다</summary>
        public string PendingGoto { get; private set; }

        /// <summary>보인 줄을 대화 기록에 남길지</summary>
        public bool LogLines { get; private set; } = true;

        /// <summary>마지막 줄을 보고 있는지</summary>
        public bool AtLastLine => Active && _index >= _lines.Count - 1;

        /// <summary>지금 보고 있는 줄의 번호(0부터). 문 앞 대화에서 줄의 종류를 순서로 가르는 데 쓴다</summary>
        public int Index => _index;

        /// <summary>마지막 줄을 막 넘긴 프레임인지. 그 누름이 다음 입력으로 새지 않게 한다</summary>
        public bool JustFinished => _doneFrame == Time.frameCount;

        /// <summary>첫 줄을 막 띄운 프레임인지. 선택지를 고른 누름이 첫 줄을 넘기지 않게 한다</summary>
        public bool JustBegan => _beganFrame == Time.frameCount;

        /// <summary>
        /// 넘길 줄을 정하고 첫 줄을 돌려준다.
        /// lines, gotoId(다 넘긴 뒤 갈 곳), logLines를 사용하며, 첫 줄을 반환하고 넘기기 상태를 바꾼다.
        /// </summary>
        public string Begin(IEnumerable<string> lines, string gotoId, bool logLines)
        {
            _lines.Clear();
            _lines.AddRange(lines);
            _index = 0;
            PendingGoto = gotoId;
            LogLines = logLines;
            _beganFrame = Time.frameCount;
            return _lines.Count > 0 ? _lines[0] : "";
        }

        /// <summary>
        /// 줄을 넘기지 않고 기록 여부만 정한다. 한 줄짜리 반응을 바로 보일 때 쓴다.
        /// logLines를 사용하며, 넘길 줄을 비우고 기록 여부를 바꾼다.
        /// </summary>
        public void SetLogOnly(bool logLines)
        {
            _lines.Clear();
            LogLines = logLines;
        }

        /// <summary>
        /// 다음 줄로 넘긴다.
        /// 입력값은 없으며, 다음 줄이 있으면 true와 그 줄을 돌려주고 줄 번호를 바꾼다. 마지막 줄이면 false다.
        /// </summary>
        public bool TryNext(out string line)
        {
            line = null;
            if (AtLastLine || !Active) return false;
            _index++;
            line = _lines[_index];
            return true;
        }

        /// <summary>
        /// 넘기기를 끝낸다. 끝낸 프레임을 기억한다.
        /// 입력값은 없으며, 미뤄 둔 갈 곳을 반환하고 넘기기 상태를 비운다.
        /// </summary>
        public string Finish()
        {
            string gotoId = PendingGoto;
            _lines.Clear();
            PendingGoto = null;
            _doneFrame = Time.frameCount;
            return gotoId;
        }

        /// <summary>
        /// 넘기기 상태를 비운다. 엔딩이나 리셋 때 쓴다.
        /// clearGoto(미뤄 둔 갈 곳도 지울지)를 사용하며, 넘기기 상태를 바꾼다.
        /// </summary>
        public void Clear(bool clearGoto)
        {
            _lines.Clear();
            if (clearGoto) PendingGoto = null;
        }
    }
}

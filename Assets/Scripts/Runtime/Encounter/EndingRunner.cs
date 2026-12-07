using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 엔딩 대사 줄을 만들고 한 줄씩 넘긴다. 디렉터가 하나를 가지고, 엔딩 모드에서 지금 줄을 대화 칸에 띄운다.
    /// </summary>
    public class EndingRunner
    {
        private List<string> _lines;
        private int _index;

        /// <summary>지금 엔딩의 줄이 있는지</summary>
        public bool HasLines => _lines != null;

        // 지금 엔딩 줄 번호(첫 줄이 0) 프로퍼티 추가
        public int Index => _index;

        /// <summary>마지막 줄을 보고 있는지</summary>
        public bool AtLastLine => _lines != null && _index >= _lines.Count - 1;

        /// <summary>지금 보일 엔딩 줄</summary>
        public string CurrentLine => _lines != null && _lines.Count > 0 ? _lines[Mathf.Clamp(_index, 0, _lines.Count - 1)] : "";

        /// <summary>
        /// 엔딩 줄을 새로 정하고 첫 줄로 돌아간다.
        /// lines를 사용하며, 줄 목록과 줄 번호를 바꾼다.
        /// </summary>
        public void Begin(List<string> lines)
        {
            _lines = lines;
            _index = 0;
        }

        /// <summary>
        /// 다음 줄로 넘긴다. 마지막 줄이면 넘기지 않는다.
        /// 입력값은 없으며, 넘겼으면 true를 반환하고 줄 번호를 바꾼다.
        /// </summary>
        public bool Next()
        {
            if (_lines == null || AtLastLine) return false;
            _index++;
            return true;
        }

        /// <summary>
        /// 엔딩 줄을 지운다. 상담을 처음부터 다시 할 때 쓴다.
        /// 입력값은 없으며, 줄 목록과 줄 번호를 비운다.
        /// </summary>
        public void Clear()
        {
            _lines = null;
            _index = 0;
        }

        /// <summary>
        /// 엔딩에서 보여줄 줄 목록을 만든다. 앞줄, 엔딩 대사, (책상 화면이고 이어지는 상담이 없으면) 엔딩 뒤 대사 순이다.
        /// e(엔딩), prefix(앞에 먼저 보여줄 글, 여러 줄 가능), withAfterLine(엔딩 뒤 대사를 붙일지), fallback(엔딩이 없을 때의 글)을 사용하며, 줄 목록을 반환한다.
        /// </summary>
        public static List<string> Build(EndingDef e, string prefix, bool withAfterLine, string fallback)
        {
            var list = new List<string>();
            // 직접 엔딩 선택지의 결과가 여러 줄이면 한 줄씩 넘긴다.
            if (!string.IsNullOrEmpty(prefix)) foreach (string l in prefix.Split('\n')) if (l.Length > 0) list.Add(l);
            if (e != null)
            {
                if (e.Lines != null) foreach (string l in e.Lines) if (!string.IsNullOrEmpty(l)) list.Add(l);
                if (withAfterLine && !string.IsNullOrEmpty(e.AfterLine)) list.Add(e.AfterLine);
            }
            else if (!string.IsNullOrEmpty(fallback)) list.Add(fallback);
            if (list.Count == 0) list.Add("…");
            return list;
        }
    }
}

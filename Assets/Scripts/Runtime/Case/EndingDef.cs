using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>
    /// 한 손님의 결말 하나. 케이스의 결말 목록에서 id로 찾는다.
    /// 대사(lines)를 한 줄씩 넘기고, 마지막 대사 뒤 필드로 돌아간다.
    /// </summary>
    [Serializable]
    public class EndingDef
    {
        [Header("결말")]
        [Tooltip("선택지에서 부르는 이름 (truth …)")]
        [SerializeField, FormerlySerializedAs("id")] private string _id = "ending";
        [Tooltip("엔딩 동안 상황 칸에 뜨는 문장")]
        [SerializeField, FormerlySerializedAs("situation"), TextArea(1, 2)] private string _situation;
        [SerializeField, FormerlySerializedAs("lines"), TextArea(1, 3)] private List<string> _lines = new List<string>();
        [Tooltip("필드로 돌아온 뒤 이 사람에게 말을 걸면 나오는 말")]
        [SerializeField, FormerlySerializedAs("afterLine"), TextArea(1, 3)] private string _afterLine;

        // 대사 파일에서 읽은 결말이면 글을 담은 문구 표 이름이다. 비면 Inspector에 적은 글을 쓴다.
        [NonSerialized] private string _table;
        [NonSerialized] private string _situationKey;
        [NonSerialized] private string _afterKey;
        [NonSerialized] private List<string> _lineKeys;

        public EndingDef() { }

        /// <summary>
        /// 대사 파일에서 읽은 결말을 만든다. 글은 문구 표에 두고 읽을 때마다 현재 언어로 가져온다. 대사 key는 AddLineKey로 더한다.
        /// id, table, situationKey, afterKey를 사용한다.
        /// </summary>
        public EndingDef(string id, string table, string situationKey, string afterKey)
        {
            _id = id;
            _table = table;
            _situationKey = situationKey;
            _afterKey = afterKey;
            _lineKeys = new List<string>();
        }

        public string Id => _id;
        public string Situation => _table != null ? LocText.Get(_table, _situationKey, "") : _situation;
        public string AfterLine => _table != null ? LocText.Get(_table, _afterKey, "") : _afterLine;
        /// <summary>대사 줄 수</summary>
        public int LineCount => _table != null ? _lineKeys.Count : _lines.Count;

        /// <summary>현재 언어의 대사 줄 목록. 대사 파일에서 읽은 결말이면 부를 때마다 새로 만든다.</summary>
        public List<string> Lines
        {
            get
            {
                if (_table == null) return _lines;
                var lines = new List<string>(_lineKeys.Count);
                foreach (string k in _lineKeys) lines.Add(LocText.Get(_table, k, ""));
                return lines;
            }
        }

        /// <summary>
        /// 대사 파일에서 읽은 결말에 대사 줄 key를 더한다.
        /// key를 사용하며, 대사 줄 key 목록을 바꾼다.
        /// </summary>
        public void AddLineKey(string key) => _lineKeys.Add(key);
    }
}

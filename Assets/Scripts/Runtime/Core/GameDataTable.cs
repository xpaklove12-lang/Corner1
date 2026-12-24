using System.Collections.Generic;
using System;

using UnityEngine.Localization;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>기존 대화 재생기가 쓰는 분기와 표시할 문구 참조를 보관한다.</summary>
    public sealed class GameDataTable : ScriptableObject
    {
        [Serializable]
        private sealed class Line
        {
            [SerializeField] private string _section;
            [SerializeField] private string _id;
            [SerializeField] private string _actor;
            [SerializeField] private string _goto;
            [SerializeField] private LocalizedString _text = new LocalizedString();

            /// <summary>현재 언어의 문구와 분기 값을 기존 재생기의 열 순서로 반환한다.</summary>
            public List<string> Cells() => new List<string>
            {
                _section ?? "", _id ?? "", _actor ?? "", _goto ?? "", _text.IsEmpty ? "" : _text.GetLocalizedString()
            };
        }

        [Header("대화")]
        [SerializeField] private Line[] _lines = Array.Empty<Line>();

        public string Name => name;
        public bool IsAssigned => _lines.Length > 0;

        /// <summary>저장된 대화 줄을 현재 언어로 읽어 기존 재생기에 전달할 행 목록을 반환한다.</summary>
        public List<Csv.Row> Read()
        {
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["section"] = 0, ["id"] = 1, ["actor"] = 2, ["goto"] = 3, ["text"] = 4
            };
            var result = new List<Csv.Row>();
            foreach (Line line in _lines) result.Add(new Csv.Row(columns, line.Cells(), result.Count + 2));
            return result;
        }
    }
}

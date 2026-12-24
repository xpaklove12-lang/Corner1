using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization.Tables;

namespace EyeMaze
{
    /// <summary>공통 표와 문서 이름으로 대사 흐름을 참조한다.</summary>
    [Serializable]
    public sealed class GameDataTable
    {
        [Header("Game 대사")]
        [SerializeField, InspectorName("Game Shared Data")] private SharedTableData _shared;
        [SerializeField, InspectorName("문서 이름")] private string _document = "Eye_Delivery";
        private List<Csv.Row> _preview;

        public SharedTableData Shared => _shared;
        public string Name => _document;
        public bool IsAssigned => _shared != null || _preview != null;

        /// <summary>공통 표와 문서 이름을 받아 대사 묶음을 지정한다.</summary>
        public GameDataTable(SharedTableData shared, string document)
        {
            _shared = shared;
            _document = document;
        }

#if UNITY_EDITOR
        /// <summary>문서 이름과 임시 행을 받아 검사에 쓸 표를 만든다.</summary>
        public GameDataTable(string document, List<Csv.Row> preview)
        {
            _document = document;
            _preview = preview;
        }
#endif

        /// <summary>문서의 공통 설정과 문구 키를 조합해 대사 파서용 행을 반환한다.</summary>
        public List<Csv.Row> Read()
        {
            if (_preview != null) return _preview;
            var source = DialogueMetadata.Rows(_shared, _document).ToList();
            var keys = new List<string> { "section", "id", "text" };
            keys.AddRange(source.SelectMany(row => row.Data.Keys).Distinct());
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < keys.Count; i++) columns[keys[i]] = i;
            var result = new List<Csv.Row>();
            foreach (var row in source)
            {
                var cells = new List<string> { row.Data.Section, row.Data.Id, "loc:" + row.Key };
                for (int i = 3; i < keys.Count; i++) cells.Add(row.Data.Get(keys[i]));
                result.Add(new Csv.Row(columns, cells, result.Count + 2));
            }
            return result;
        }
    }
}

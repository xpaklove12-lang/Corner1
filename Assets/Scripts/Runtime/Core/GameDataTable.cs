using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 기능 데이터의 열과 행을 Unity 자산에 보관한다.
    /// Columns와 Rows를 사용하며 CSV 파서가 읽을 수 있는 표 데이터를 제공한다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/게임 데이터 표", fileName = "GameDataTable")]
    public class GameDataTable : ScriptableObject
    {
        /// <summary>표의 한 행에 저장하는 칸들</summary>
        [Serializable]
        public class RowData
        {
            [SerializeField] private List<string> _cells = new List<string>();
            public IReadOnlyList<string> Cells => _cells;

            /// <summary>
            /// 행 칸을 복사해 저장한다.
            /// cells를 사용하며, _cells를 바꾼다.
            /// </summary>
            public void SetCells(IList<string> cells) => _cells = new List<string>(cells);
        }

        [Header("표")]
        [SerializeField] private List<string> _columns = new List<string>();
        [SerializeField] private List<RowData> _rows = new List<RowData>();

        public IReadOnlyList<string> Columns => _columns;
        public IReadOnlyList<RowData> Rows => _rows;

        /// <summary>
        /// 열과 행을 표에 복사한다.
        /// columns와 rows를 사용하며, 현재 표 데이터를 바꾼다.
        /// </summary>
        public void SetData(IList<string> columns, IList<IList<string>> rows)
        {
            _columns = new List<string>(columns);
            _rows = new List<RowData>(rows.Count);
            foreach (IList<string> cells in rows)
            {
                var row = new RowData();
                row.SetCells(cells);
                _rows.Add(row);
            }
        }
    }
}

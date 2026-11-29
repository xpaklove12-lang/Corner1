using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 미리 만들어 저장한 사각 폭발 미로 하나(레벨 하나). 벽(칸 사이 경계 열림), 층 문, 시작 칸, 단서 칸, 안전지대 칸을 갖는다.
    /// 사각 미로(BoomSquareMaze)가 Play를 시작할 때 이 값을 그대로 불러온다. 칸 좌표와 경계 번호는 사각 미로와 같다.
    /// 칸 수와 모양 키는 만들 때의 사각 미로 모양이며, 사각 미로 모양이 다르면 불러오지 않는다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/폭발 미로", fileName = "폭발 미로")]
    public class BoomMazeLayout : ScriptableObject
    {
        /// <summary>층 사이(또는 가장 안쪽 층과 동공 자리 사이)의 문 하나. 목록 순서가 층 순서다.</summary>
        [Serializable]
        public class GateEntry
        {
            [Tooltip("문 바깥쪽 칸 (열, 행)")]
            [SerializeField] private Vector2Int _cell;
            [Tooltip("문 바깥쪽 칸에서 안쪽으로 가는 방향")]
            [SerializeField] private Vector2Int _dir;

            public Vector2Int Cell { get => _cell; set => _cell = value; }
            public Vector2Int Dir { get => _dir; set => _dir = value; }
        }

        /// <summary>칸에 놓는 단서 하나</summary>
        [Serializable]
        public class ClueEntry
        {
            [Tooltip("단서(기억 파편)의 Flag ID")]
            [SerializeField] private string _flag = "";
            [Tooltip("놓을 층 (0 = 외각). 초안 만들기가 이 층에 놓는다")]
            [SerializeField, Min(0)] private int _layer;
            [Tooltip("놓인 칸 (열, 행)")]
            [SerializeField] private Vector2Int _cell;

            public string Flag => _flag;
            public int Layer => _layer;
            public Vector2Int Cell { get => _cell; set => _cell = value; }

            /// <summary>
            /// 단서 칸 하나를 만든다.
            /// flag, layer, cell을 사용하며, 새 단서 칸을 만든다.
            /// </summary>
            public ClueEntry(string flag, int layer, Vector2Int cell)
            {
                _flag = flag;
                _layer = layer;
                _cell = cell;
            }
        }

        [Header("모양")]
        [Tooltip("만들 때의 사각 미로 칸 수(가로 = 세로). 사각 미로와 다르면 불러오지 않는다")]
        [SerializeField] private int _columns;
        [Tooltip("만들 때의 사각 미로 모양 키(칸 크기, 반지름, 층 경계). 사각 미로와 다르면 불러오지 않는다")]
        [SerializeField] private int _shapeKey;

        [Header("벽")]
        [Tooltip("세로 경계(열 x의 왼쪽)가 열렸는지. x * 칸 수 + y 순서")]
        [SerializeField] private bool[] _openV = new bool[0];
        [Tooltip("가로 경계(행 y의 아래쪽)가 열렸는지. x * (칸 수 + 1) + y 순서")]
        [SerializeField] private bool[] _openH = new bool[0];

        [Header("문과 칸")]
        [Tooltip("층 문. 바깥 층 문부터 적는다")]
        [SerializeField] private List<GateEntry> _gates = new List<GateEntry>();
        [Tooltip("시선이 시작하는 칸")]
        [SerializeField] private Vector2Int _startCell;
        [Tooltip("칸에 놓을 단서")]
        [SerializeField] private List<ClueEntry> _clues = new List<ClueEntry>();
        [Tooltip("절대 터지지 않는 안전지대 칸")]
        [SerializeField] private List<Vector2Int> _safeCells = new List<Vector2Int>();

        public int Columns => _columns;
        public int ShapeKey => _shapeKey;
        public IReadOnlyList<GateEntry> Gates => _gates;
        public Vector2Int StartCell { get => _startCell; set => _startCell = value; }
        public List<ClueEntry> Clues => _clues;
        public IReadOnlyList<Vector2Int> SafeCells => _safeCells;

        /// <summary>
        /// 칸 수와 모양 키로 벽 목록을 새로 만든다. 모든 경계는 닫히고 문과 안전지대는 비워진다. 단서 목록(Flag ID와 층)은 남긴다.
        /// columns, shapeKey를 사용하며, 모양 값, 벽 목록, 문, 안전지대를 바꾼다.
        /// </summary>
        public void Reset(int columns, int shapeKey)
        {
            _columns = columns;
            _shapeKey = shapeKey;
            _openV = new bool[(columns + 1) * columns];
            _openH = new bool[columns * (columns + 1)];
            _gates.Clear();
            _safeCells.Clear();
        }

        /// <summary>
        /// 세로 경계가 열렸는지 판단한다.
        /// x(0 ~ 칸 수), y(행)를 사용하며, 열렸으면 true를 반환한다. 범위 밖이면 false다.
        /// </summary>
        public bool IsOpenV(int x, int y) => x >= 0 && y >= 0 && x <= _columns && y < _columns && _openV.Length > x * _columns + y && _openV[x * _columns + y];

        /// <summary>
        /// 가로 경계가 열렸는지 판단한다.
        /// x(열), y(0 ~ 칸 수)를 사용하며, 열렸으면 true를 반환한다. 범위 밖이면 false다.
        /// </summary>
        public bool IsOpenH(int x, int y) => x >= 0 && y >= 0 && x < _columns && y <= _columns && _openH.Length > x * (_columns + 1) + y && _openH[x * (_columns + 1) + y];

        /// <summary>
        /// 세로 경계를 열거나 닫는다.
        /// x, y, open을 사용하며, _openV를 바꾼다.
        /// </summary>
        public void SetOpenV(int x, int y, bool open) => _openV[x * _columns + y] = open;

        /// <summary>
        /// 가로 경계를 열거나 닫는다.
        /// x, y, open을 사용하며, _openH를 바꾼다.
        /// </summary>
        public void SetOpenH(int x, int y, bool open) => _openH[x * (_columns + 1) + y] = open;

        /// <summary>
        /// layer번째 층 문을 정한다. 목록이 모자라면 늘린다.
        /// layer, cell(문 바깥쪽 칸), dir(안쪽 방향)을 사용하며, _gates를 바꾼다.
        /// </summary>
        public void SetGate(int layer, Vector2Int cell, Vector2Int dir)
        {
            while (_gates.Count <= layer) _gates.Add(new GateEntry());
            _gates[layer].Cell = cell;
            _gates[layer].Dir = dir;
        }

        /// <summary>
        /// 문 목록을 count개로 줄인다.
        /// count를 사용하며, _gates를 바꾼다.
        /// </summary>
        public void TrimGates(int count)
        {
            if (_gates.Count > count) _gates.RemoveRange(count, _gates.Count - count);
        }

        /// <summary>
        /// 칸의 안전지대를 켜거나 끈다.
        /// cell, on을 사용하며, _safeCells를 바꾼다.
        /// </summary>
        public void SetSafe(Vector2Int cell, bool on)
        {
            bool has = _safeCells.Contains(cell);
            if (on && !has) _safeCells.Add(cell);
            else if (!on && has) _safeCells.Remove(cell);
        }
    }
}

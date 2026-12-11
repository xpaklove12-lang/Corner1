using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 눈 안의 육각 길 판이다. 가운데 동공이 문이고, 칸마다 길, 빈자리, 출발, 눈꺼풀, 기억 가운데 하나가 있다.
    /// 플레이어가 그리는 길은 칸마다 실을 하나씩 쓰고, 기억에 닿으면 그 기억이 실을 더 준다. 기억을 모두 지나야 문까지 이을 수 있다.
    /// 시선이 기억을 지날 때마다 그녀가 깜빡이고, 눈꺼풀 칸은 깜빡일 때마다 뜨고 감긴다. 상처 칸은 정해 둔 횟수만큼 깜빡이면 번져서 막힌다.
    /// 실패할 때마다 기억은 정해 둔 더 먼 자리로 물러난다.
    /// </summary>
    public class WallGuideBoard
    {
        public const int RADIUS = 3;
        public const int STAGES = 3;
        public const int MAX_MEMORIES = 3;

        public enum Kind { Void, Open, Start, Door, Lid, Wound }

        /// <summary>그린 길을 한 칸 더 잇지 못한 까닭</summary>
        public enum Refusal { None, NotNext, Void, Used, NoThread, DoorLocked }

        /// <summary>시선이 걸음을 멈춘 까닭</summary>
        public enum StopReason { Arrived, Blocked }

        /// <summary>시선이 들어서는 칸 하나. Read는 그 칸에서 읽는 기억(없으면 -1), Blinks는 들어설 때까지 깜빡인 횟수다.</summary>
        public struct Step
        {
            public int Cell;
            public int Read;
            public int Blinks;
        }

        /// <summary>그린 길을 따라 미리 계산한 걸음. 막혔으면 StopCell이 막은 눈꺼풀이나 상처 칸이다.</summary>
        public class Route
        {
            public readonly List<Step> Steps = new List<Step>();
            public StopReason Reason;
            public int StopCell = -1;
        }

        private static readonly Vector2Int[] DIRECTIONS =
        {
            new Vector2Int(1, 0), new Vector2Int(1, -1), new Vector2Int(0, -1),
            new Vector2Int(-1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1),
        };

        private readonly List<Vector2Int> _coords = new List<Vector2Int>();
        private readonly Dictionary<Vector2Int, int> _cellOf = new Dictionary<Vector2Int, int>();
        private readonly List<Kind> _kinds = new List<Kind>();
        private readonly List<bool> _lidOpenAtEven = new List<bool>();
        private readonly List<int> _woundAt = new List<int>();
        private readonly int[,] _memoryCells = new int[MAX_MEMORIES, STAGES];
        private int[] _gifts;
        private int _memoryCount;
        private int _thread;
        private int _stage;

        public int CellCount => _coords.Count;
        public int StartCell { get; private set; } = -1;
        public int DoorCell { get; private set; } = -1;
        public int MemoryCount => _memoryCount;
        public int Thread => _thread;
        /// <summary>기억이 물러난 단계. 0이 처음 자리, STAGES - 1이 가장 먼 자리다.</summary>
        public int Stage
        {
            get => _stage;
            set => _stage = Mathf.Clamp(value, 0, STAGES - 1);
        }

        /// <summary>
        /// 한 깊이의 판 설정을 읽어 판을 만든다. 칸 글줄은 위에서부터 4·5·6·7·6·5·4칸이고, 기억은 글자(A~C)와 물러난 단계(0~2)로 적는다.
        /// layout을 사용하며, 만든 판을 반환한다. 읽지 못하면 null을 반환하고 error에 까닭을 넣는다.
        /// </summary>
        public static WallGuideBoard Parse(WallGuideLayout layout, out string error)
        {
            var board = new WallGuideBoard();
            error = board.Read(layout);
            return error == null ? board : null;
        }

        /// <summary>
        /// 판 설정의 칸 글줄과 실을 읽어 칸, 출발, 문, 기억 자리를 채운다.
        /// layout을 사용하며, 판의 칸 목록과 기억 자리, 실을 바꾸고, 읽지 못한 까닭을 반환한다. 다 읽으면 null을 반환한다.
        /// </summary>
        private string Read(WallGuideLayout layout)
        {
            string[] rows = layout.Rows;
            if (rows == null || rows.Length != RADIUS * 2 + 1) return $"칸 글줄은 {RADIUS * 2 + 1}줄이어야 한다.";
            for (int m = 0; m < MAX_MEMORIES; m++)
            {
                for (int s = 0; s < STAGES; s++) _memoryCells[m, s] = -1;
            }
            for (int row = 0; row < rows.Length; row++)
            {
                int r = row - RADIUS;
                int qFrom = Mathf.Max(-RADIUS, -RADIUS - r);
                int qTo = Mathf.Min(RADIUS, RADIUS - r);
                string[] tokens = (rows[row] ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length != qTo - qFrom + 1) return $"{row + 1}째 줄은 {qTo - qFrom + 1}칸이어야 한다.";
                for (int i = 0; i < tokens.Length; i++)
                {
                    string problem = AddCell(new Vector2Int(qFrom + i, r), tokens[i]);
                    if (problem != null) return $"{row + 1}째 줄 '{tokens[i]}': {problem}";
                }
            }
            if (StartCell < 0) return "출발 자리(S)가 없다.";
            if (DoorCell < 0 || _coords[DoorCell] != Vector2Int.zero) return "문(D)은 가운데 칸 하나여야 한다.";
            for (int m = 0; m < _memoryCount; m++)
            {
                for (int s = 0; s < STAGES; s++)
                {
                    if (_memoryCells[m, s] < 0) return $"기억 {(char)('A' + m)}의 {s}단계 자리가 없다.";
                }
            }
            int[] gifts = layout.Gifts ?? new int[0];
            if (gifts.Length < _memoryCount) return $"기억 {_memoryCount}개에 줄 실이 {gifts.Length}개뿐이다.";
            _gifts = new int[_memoryCount];
            for (int m = 0; m < _memoryCount; m++) _gifts[m] = gifts[m];
            _thread = layout.Thread;
            return null;
        }

        /// <summary>
        /// 칸 하나를 판에 넣는다. coord(판 좌표)와 token(칸 글)을 사용하며, 칸 목록과 출발·문·기억 자리를 바꾸고, 잘못된 글이면 까닭을 반환한다.
        /// </summary>
        private string AddCell(Vector2Int coord, string token)
        {
            int cell = _coords.Count;
            _coords.Add(coord);
            _cellOf[coord] = cell;
            _lidOpenAtEven.Add(true);
            _woundAt.Add(0);
            Kind kind = Kind.Open;
            if (token == ".") kind = Kind.Void;
            else if (token == "S")
            {
                if (StartCell >= 0) return "출발 자리가 둘이다.";
                kind = Kind.Start;
                StartCell = cell;
            }
            else if (token == "D")
            {
                if (DoorCell >= 0) return "문이 둘이다.";
                kind = Kind.Door;
                DoorCell = cell;
            }
            else if (token == "E" || token == "e")
            {
                kind = Kind.Lid;
                _lidOpenAtEven[cell] = token == "E";
            }
            else if (token.Length == 1 && token[0] >= '1' && token[0] <= '9')
            {
                kind = Kind.Wound;
                _woundAt[cell] = token[0] - '0';
            }
            else if (token != "o")
            {
                // 기억 자리는 글자와 단계 두 글씩이고, 여러 기억의 다른 단계가 한 칸에 겹칠 수 있다.
                if (token.Length % 2 != 0) return "알 수 없는 칸 글이다.";
                for (int i = 0; i < token.Length; i += 2)
                {
                    int memory = token[i] - 'A';
                    int stage = token[i + 1] - '0';
                    if (memory < 0 || memory >= MAX_MEMORIES || stage < 0 || stage >= STAGES) return "알 수 없는 칸 글이다.";
                    if (_memoryCells[memory, stage] >= 0) return "같은 기억의 같은 단계 자리가 둘이다.";
                    _memoryCells[memory, stage] = cell;
                    _memoryCount = Mathf.Max(_memoryCount, memory + 1);
                }
            }
            _kinds.Add(kind);
            return null;
        }

        /// <summary>칸의 종류를 알려 준다. cell을 사용하며, 칸 종류를 반환한다.</summary>
        public Kind KindOf(int cell) => _kinds[cell];

        /// <summary>
        /// 칸 가운데를 판 단위 평면 좌표로 구한다. 이웃 칸 사이가 1이고 위쪽이 +y다.
        /// cell을 사용하며, 평면 좌표를 반환한다.
        /// </summary>
        public Vector2 Lattice(int cell)
        {
            Vector2Int c = _coords[cell];
            return new Vector2(c.x + c.y * 0.5f, -c.y * 0.8660254f);
        }

        /// <summary>
        /// 눈꺼풀 칸이 떠 있는지 알려 준다. cell과 blinks(지금까지 깜빡인 횟수)를 사용하며, 떠 있으면 true를 반환한다. 눈꺼풀 칸이 아니면 true다.
        /// </summary>
        public bool LidOpen(int cell, int blinks) => _kinds[cell] != Kind.Lid || _lidOpenAtEven[cell] == (blinks % 2 == 0);

        /// <summary>
        /// 상처 칸이 막히기까지 남은 깜빡임 수를 알려 준다. cell과 blinks를 사용하며, 남은 수를 반환한다. 이미 막혔으면 0, 상처 칸이 아니면 -1이다.
        /// </summary>
        public int WoundLeft(int cell, int blinks) => _kinds[cell] != Kind.Wound ? -1 : Mathf.Max(0, _woundAt[cell] - blinks);

        /// <summary>
        /// 시선이 지금 그 칸에 들어설 수 있는지 알려 준다. 감긴 눈꺼풀과 다 번진 상처는 막는다.
        /// cell과 blinks(지금까지 깜빡인 횟수)를 사용하며, 들어설 수 있으면 true를 반환한다.
        /// </summary>
        public bool Passable(int cell, int blinks) => LidOpen(cell, blinks) && WoundLeft(cell, blinks) != 0;

        /// <summary>기억이 길에 닿을 때 더 주는 실을 알려 준다. memory를 사용하며, 실 수를 반환한다.</summary>
        public int Gift(int memory) => _gifts[memory];

        /// <summary>기억이 놓인 칸을 알려 준다. memory와 stage(물러난 단계)를 사용하며, 칸 번호를 반환한다.</summary>
        public int MemoryCell(int memory, int stage) => _memoryCells[memory, stage];

        /// <summary>
        /// 지금 단계에서 그 칸에 놓인 기억을 찾는다. cell과 Stage를 사용하며, 기억 번호를 반환한다. 기억이 없으면 -1을 반환한다.
        /// </summary>
        public int MemoryAt(int cell)
        {
            for (int m = 0; m < _memoryCount; m++)
            {
                if (_memoryCells[m, _stage] == cell) return m;
            }
            return -1;
        }

        /// <summary>
        /// 두 칸이 바로 이웃인지 확인한다. a와 b를 사용하며, 이웃이면 true를 반환한다.
        /// </summary>
        public bool Adjacent(int a, int b)
        {
            Vector2Int d = _coords[b] - _coords[a];
            foreach (Vector2Int dir in DIRECTIONS)
            {
                if (d == dir) return true;
            }
            return false;
        }

        /// <summary>
        /// 이 칸과 이어질 수 있는 이웃 칸을 모두 찾는다. cell을 사용하며, 빈자리가 아닌 이웃 칸 목록을 반환한다.
        /// </summary>
        public List<int> Neighbors(int cell)
        {
            var list = new List<int>();
            foreach (Vector2Int dir in DIRECTIONS)
            {
                if (_cellOf.TryGetValue(_coords[cell] + dir, out int next) && _kinds[next] != Kind.Void) list.Add(next);
            }
            return list;
        }

        /// <summary>
        /// 그린 길 끝에서 남은 실을 센다. 지난 칸마다 하나씩 쓰고, 지난 기억마다 그 기억이 주는 실을 더한다.
        /// plan(출발 자리부터 그린 칸 목록)과 Stage를 사용하며, 남은 실을 반환한다.
        /// </summary>
        public int ThreadLeft(IReadOnlyList<int> plan)
        {
            int left = _thread;
            for (int i = 1; i < plan.Count; i++)
            {
                left--;
                int memory = MemoryAt(plan[i]);
                if (memory >= 0) left += _gifts[memory];
            }
            return left;
        }

        /// <summary>
        /// 그린 길이 지나는 기억 수를 센다. plan과 Stage를 사용하며, 기억 수를 반환한다.
        /// </summary>
        public int MemoriesOn(IReadOnlyList<int> plan)
        {
            int count = 0;
            for (int i = 1; i < plan.Count; i++)
            {
                if (MemoryAt(plan[i]) >= 0) count++;
            }
            return count;
        }

        /// <summary>
        /// 그린 길 끝에 칸 하나를 더 이을 수 있는지 확인한다. 이웃이어야 하고, 빈자리나 이미 지난 칸이 아니어야 하며, 실이 남아 있어야 한다.
        /// 문은 길이 기억을 모두 지났을 때만 이을 수 있다. plan, next, Stage를 사용하며, 잇지 못하는 까닭을 반환한다. 이을 수 있으면 Refusal.None이다.
        /// </summary>
        public Refusal CanExtend(IReadOnlyList<int> plan, int next)
        {
            int last = plan[plan.Count - 1];
            if (last == DoorCell || !Adjacent(last, next)) return Refusal.NotNext;
            if (_kinds[next] == Kind.Void) return Refusal.Void;
            for (int i = 0; i < plan.Count; i++)
            {
                if (plan[i] == next) return Refusal.Used;
            }
            if (ThreadLeft(plan) <= 0) return Refusal.NoThread;
            if (next == DoorCell && MemoriesOn(plan) < _memoryCount) return Refusal.DoorLocked;
            return Refusal.None;
        }

        /// <summary>
        /// 그린 길을 따라 시선이 걸을 걸음을 미리 계산한다. 기억을 지날 때마다 깜빡인 횟수가 늘고, 그 횟수에 감긴 눈꺼풀이나 다 번진 상처 칸에 들어서려 하면 그 앞에서 멈춘다.
        /// plan과 Stage를 사용하며, 걸음 목록과 멈춘 까닭을 담은 길을 반환한다.
        /// </summary>
        public Route Simulate(IReadOnlyList<int> plan)
        {
            var route = new Route { Reason = StopReason.Blocked };
            int blinks = 0;
            for (int i = 1; i < plan.Count; i++)
            {
                int cell = plan[i];
                if (!Passable(cell, blinks))
                {
                    route.StopCell = cell;
                    return route;
                }
                int memory = MemoryAt(cell);
                route.Steps.Add(new Step { Cell = cell, Read = memory, Blinks = blinks });
                if (memory >= 0) blinks++;
                if (cell == DoorCell)
                {
                    route.Reason = StopReason.Arrived;
                    return route;
                }
            }
            return route;
        }
    }
}

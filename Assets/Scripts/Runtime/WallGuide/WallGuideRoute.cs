using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 깊이 하나의 판을 미로에 잇는다. 판의 틈과 벽을 미로의 벽 오브젝트에, 판의 층을 미로의 층에 옮기고, 시선이 흘러갈 길을 미로의 칸으로 내준다.
    /// </summary>
    public class WallGuideRoute
    {
        private readonly IrisMaze _maze;
        private readonly int _firstRing;
        private readonly int _ringsPerBand;
        private readonly MazeLayer[] _layers;
        // 판의 자리마다 그 자리에 있는 미로의 벽
        private readonly Dictionary<WallGuideBoard.Edge, MazeWall> _walls = new Dictionary<WallGuideBoard.Edge, MazeWall>();
        private readonly List<WallGuideBoard.Edge> _flips = new List<WallGuideBoard.Edge>();
        private readonly List<Vector2Int> _boardPath = new List<Vector2Int>();
        private readonly List<Vector2Int> _path = new List<Vector2Int>();
        private readonly List<WallGuideBoard.Edge> _crossed = new List<WallGuideBoard.Edge>();
        private readonly List<WallGuideBoard.Edge> _blockers = new List<WallGuideBoard.Edge>();
        private readonly List<int> _reads = new List<int>();
        // 세운 벽과 낸 틈을 손댄 순서대로 적어 둔 목록
        private readonly List<WallGuideBoard.Edge> _handOrder = new List<WallGuideBoard.Edge>();
        // 눈을 꾹 감았다 뜰 때마다 얹힌 손길의 수
        private int _extra;
        private readonly List<Vector2Int> _cells = new List<Vector2Int>();
        private readonly List<bool> _needed = new List<bool>();
        // 미로가 벽을 새로 만들면 이 벽이 없어진다. 그때는 판을 다시 지어야 한다.
        private readonly MazeWall _probe;
        private int _flowVersion = -1;
        private int _appliedVersion = -1;
        private bool _reachesGate;
        private int _missed;

        public WallGuideBoard Board { get; }
        public WallGuideRule Rule { get; }
        public WallGuideBoardMaker.Report Report { get; }
        public int Depth { get; }
        public MazeGate Gate { get; }
        public IReadOnlyList<WallGuideBoard.Edge> Flips => _flips;
        public bool IsStale => _maze.Depth != Depth || _probe == null;
        /// <summary>눈을 꾹 감기 전까지 댈 수 있는 손길의 수. 손길을 세지 않는 규칙이면 -1이다.</summary>
        public int Budget { get; private set; } = -1;
        /// <summary>남은 손길의 수. 손길을 세지 않는 규칙이면 -1이다.</summary>
        public int TouchesLeft { get; private set; } = -1;
        public bool CanSpend => TouchesLeft != 0;
        public int WallsLeft => Rule.Walls - Board.Walls.Count;
        public int OpensLeft => Rule.Opens - Board.Opens.Count;

        public bool ReachesGate
        {
            get
            {
                Refresh();
                return _reachesGate;
            }
        }

        // 지금 길이 지나가지 않는, 아직 읽지 않은 기억의 수
        public int Missed
        {
            get
            {
                Refresh();
                return _missed;
            }
        }

        public IReadOnlyList<Vector2Int> Path
        {
            get
            {
                Refresh();
                return _path;
            }
        }

        public IReadOnlyList<WallGuideBoard.Edge> Crossed
        {
            get
            {
                Refresh();
                return _crossed;
            }
        }

        public IReadOnlyList<WallGuideBoard.Edge> Blockers
        {
            get
            {
                Refresh();
                return _blockers;
            }
        }

        // 길에서 기억의 칸에 닿는 걸음 번호
        public IReadOnlyList<int> Reads
        {
            get
            {
                Refresh();
                return _reads;
            }
        }

        /// <summary>
        /// 미로의 지금 깊이에 판을 지어 얹는다. 이 깊이의 층을 처음 자리로 돌린 뒤 규칙에 맞는 판을 만들고, 판이 흐트러뜨린 만큼 층을 돌린다.
        /// maze, start(시선이 출발하는 칸), fragments(이 만남의 파편), rule(이 깊이의 규칙)을 사용하며, 미로의 층 회전과 벽을 켜고 끄는 상태를 바꾼다.
        /// </summary>
        public WallGuideRoute(IrisMaze maze, Vector2Int start, IReadOnlyList<MemoryFragment> fragments, WallGuideRule rule)
        {
            _maze = maze;
            Rule = rule;
            Depth = maze.Depth;
            _firstRing = maze.DepthFirstRing;
            int lastRing = maze.DepthLastRing;
            _layers = maze.LayersInDepth;
            _ringsPerBand = maze.RingsPerLayer;
            foreach (MazeLayer layer in _layers) layer.Offset = 0;

            int firstLayer = maze.LayerOfRing(_firstRing);
            int gateSector = start.y;
            int gateBand = -1;
            foreach (MazeGate gate in maze.GetComponentsInChildren<MazeGate>(true))
            {
                if (gate.Ring != lastRing || !gate.gameObject.activeSelf) continue;
                Gate = gate;
                int owner = maze.ArcOwner(lastRing);
                // 마지막 깊이의 문은 가장 안쪽 층에 붙어 있어 그 층과 함께 돈다.
                bool inside = owner >= firstLayer && owner < firstLayer + _layers.Length;
                gateBand = inside ? owner - firstLayer : -1;
                gateSector = inside ? maze.Mod(gate.Sector) : maze.Mod(gate.Sector + maze.Offset(owner));
            }

            ReadFragments(fragments);
            Board = WallGuideBoardMaker.Make(lastRing - _firstRing + 1, maze.Sectors, _ringsPerBand, new Vector2Int(start.x - _firstRing, start.y),
                gateSector, gateBand, _cells, rule, maze.Seed * 31 + Depth, out WallGuideBoardMaker.Report report);
            Board.SetTargets(_cells, _needed);
            Report = report;
            Refill();

            foreach (MazeWall wall in maze.GetComponentsInChildren<MazeWall>(true))
            {
                bool arc = wall.WallKind == MazeWall.Kind.Arc;
                // 깊이의 바깥 테두리와 안쪽 문이 있는 경계는 판에 없으므로 그대로 둔다.
                if (wall.Ring < _firstRing || wall.Ring > (arc ? lastRing - 1 : lastRing)) continue;
                // 숨은 상처로 정해 둔 벽도 판의 배치를 따르게 보통 벽으로 돌린다.
                wall.CloseAtStage = -1;
                var edge = new WallGuideBoard.Edge(arc, wall.Ring - _firstRing, maze.Mod(wall.Sector));
                _walls[edge] = wall;
                _probe = wall;
                if (arc && Board.IsFlip(edge.Ring, edge.Sector)) _flips.Add(edge);
            }
            TurnLayers();
            Apply();
        }

        /// <summary>
        /// 층 하나를 돌린다. 규칙이 돌릴 수 없다고 한 층은 돌리지 않는다. 돌린 만큼 화면의 층은 잠깐 뒤처졌다가 따라온다.
        /// band와 delta(칸 수)를 사용하며, 판과 미로의 층 회전을 바꾸고 돌렸으면 true를 반환한다.
        /// </summary>
        public bool Turn(int band, int delta)
        {
            if (delta == 0 || band < 0 || band >= _layers.Length || !Rule.CanTurn(band)) return false;
            Board.AddTurn(band, delta);
            _layers[band].BlinkVisualDeg -= delta * _maze.SectorDeg;
            TurnLayers();
            return true;
        }

        /// <summary>
        /// 돌린 뒤 뒤처져 보이는 층을 제자리로 따라오게 한다.
        /// degrees(이번 프레임에 따라올 각도)를 사용하며, 층의 화면 표시 각도를 바꾼다.
        /// </summary>
        public void TickVisual(float degrees)
        {
            foreach (MazeLayer layer in _layers)
            {
                if (layer.BlinkVisualDeg != 0f) layer.BlinkVisualDeg = Mathf.MoveTowards(layer.BlinkVisualDeg, 0f, degrees);
            }
        }

        /// <summary>
        /// 손길 하나를 쓴다. 손길을 세지 않는 규칙이면 아무 일도 하지 않는다.
        /// 입력값은 없으며, TouchesLeft를 바꾼다.
        /// </summary>
        public void Spend()
        {
            if (TouchesLeft > 0) TouchesLeft--;
        }

        /// <summary>
        /// 지금 흐트러진 정도에 맞춰 손길을 다시 채운다. 제자리에서 벗어난 층의 수와 풀이에 드는 벽과 틈의 수에 규칙의 여유를 더한다.
        /// 판의 층 회전, Report, Rule을 사용하며, Budget과 TouchesLeft를 바꾼다.
        /// </summary>
        private void Refill()
        {
            if (!Rule.CountsTouches)
            {
                Budget = -1;
                TouchesLeft = -1;
                return;
            }
            int needed = Report.Walls.Count + Report.Opens.Count;
            for (int band = 0; band < Board.Bands; band++)
            {
                if (Rule.CanTurn(band) && Board.Turn(band) != 0) needed++;
            }
            Budget = needed + Rule.SpareTouches + _extra;
            TouchesLeft = Budget;
        }

        /// <summary>
        /// 층 하나만 또렷이 남기고 나머지 층의 벽을 옅게 한다.
        /// band(-1이면 모든 층을 또렷이 되돌린다)와 dimAlpha(옅게 한 층의 투명도)를 사용하며, 층마다 벽의 표시 투명도를 바꾼다.
        /// </summary>
        public void Spotlight(int band, float dimAlpha)
        {
            for (int i = 0; i < _layers.Length; i++) _layers[i].SetWallVisualAlpha(band < 0 || i == band ? 1f : dimAlpha);
        }

        /// <summary>
        /// 돌릴 수 있는 층을 무작위로 돌려 다시 흐트러뜨리고, 눈을 깜빡이기 전의 상태로 되돌린다. 세운 벽과 낸 틈을 치우고 손길을 조금 더 얹어 다시 채운다.
        /// random을 사용하며, 판과 미로의 층 회전, 깜빡인 횟수, 벽 상태, 남은 손길을 바꾼다.
        /// </summary>
        public void Shuffle(System.Random random)
        {
            Board.ClearHands();
            _handOrder.Clear();
            Board.Blinks = 0;
            // 다시 흐트러뜨린 판이 이미 풀려 있으면 몇 번까지 다시 돌린다.
            for (int tries = 0; tries < 20; tries++)
            {
                for (int band = 0; band < Board.Bands; band++)
                {
                    // 돌릴 수 있는 층은 모두 제자리에서 벗어나게 해, 다시 채우는 손길이 줄지 않게 한다.
                    if (Rule.CanTurn(band)) Board.SetTurn(band, 1 + random.Next(Board.Sectors - 1));
                }
                if (!Board.Flow(_boardPath) || Board.LastMissed > 0) break;
            }
            foreach (MazeLayer layer in _layers) layer.BlinkVisualDeg = 0f;
            _extra = Mathf.Min(_extra + Rule.ExtraPerSqueeze, Rule.MaxExtraTouches);
            Refill();
            TurnLayers();
            Apply();
        }

        /// <summary>
        /// 자리에 손을 댈 수 있는지 확인한다. 남은 손길이 있어야 하고, 세운 벽과 낸 틈은 치울 수 있으며, 열린 자리에는 남은 벽이, 막힌 자리에는 남은 틈이 있어야 한다.
        /// 깜빡일 때 뒤바뀌는 자리에는 손을 대지 못한다. edge를 사용하며, 손을 댈 수 있으면 true를 반환한다.
        /// </summary>
        public bool CanTouch(WallGuideBoard.Edge edge)
        {
            if (!CanSpend) return false;
            if (Board.HasHand(edge)) return true;
            if (edge.Arc && Board.IsFlip(edge.Ring, edge.Sector)) return false;
            return Board.IsOpenNow(edge) ? WallsLeft > 0 : OpensLeft > 0;
        }

        /// <summary>
        /// 자리에 손을 댄다. 세운 벽이나 낸 틈이면 치우고, 열린 자리이면 벽을 세우고, 막힌 자리이면 틈을 낸다.
        /// edge를 사용하며, 판과 미로의 벽 상태, 남은 손길을 바꾸고 손을 댔으면 true를 반환한다.
        /// </summary>
        public bool Touch(WallGuideBoard.Edge edge)
        {
            if (!CanTouch(edge)) return false;
            if (Board.RemoveHand(edge)) _handOrder.Remove(edge);
            else
            {
                if (Board.IsOpenNow(edge)) Board.PlaceWall(edge);
                else Board.PlaceOpen(edge);
                _handOrder.Add(edge);
            }
            Spend();
            Apply();
            return true;
        }

        /// <summary>
        /// 마지막으로 세운 벽이나 낸 틈 하나를 치운다. 치우는 것도 손길 하나로 센다.
        /// 손댄 순서 목록을 사용하며, 판과 미로의 벽 상태, 남은 손길을 바꾸고 치웠으면 true를 반환한다.
        /// </summary>
        public bool UndoHand()
        {
            if (_handOrder.Count == 0 || !CanSpend) return false;
            WallGuideBoard.Edge last = _handOrder[_handOrder.Count - 1];
            _handOrder.RemoveAt(_handOrder.Count - 1);
            Board.RemoveHand(last);
            Spend();
            Apply();
            return true;
        }

        /// <summary>
        /// 눈을 깜빡인 횟수를 정해 뒤바뀌는 자리를 그 횟수에 맞게 열고 닫는다.
        /// blinks를 사용하며, 판의 깜빡인 횟수와 미로의 벽 상태를 바꾼다.
        /// </summary>
        public void SetBlinks(int blinks)
        {
            Board.Blinks = blinks;
            Apply();
        }

        /// <summary>
        /// 파편을 읽은 상태를 판에 다시 옮긴다.
        /// fragments를 사용하며, 판의 기억 목록을 바꾼다.
        /// </summary>
        public void Retarget(IReadOnlyList<MemoryFragment> fragments)
        {
            ReadFragments(fragments);
            Board.SetTargets(_cells, _needed);
        }

        /// <summary>
        /// 자리 하나에 손을 댔을 때의 길을 계산한다. 판은 바꾸지 않는다.
        /// edge를 사용하며, path에 미로의 칸을 채우고 문에 닿으면 true를 반환한다.
        /// </summary>
        public bool Trial(WallGuideBoard.Edge edge, List<Vector2Int> path)
        {
            bool reaches = Board.FlowIfTouched(edge, _boardPath);
            ToMaze(_boardPath, path);
            return reaches;
        }

        /// <summary>
        /// 길에서 층 하나를 빠져나간 뒤의 칸을 잘라 낸다.
        /// path(미로의 칸)와 band(이 층의 마지막 고리까지 남긴다)를 사용하며, path를 바꾼다.
        /// </summary>
        public void CutAfterBand(List<Vector2Int> path, int band)
        {
            int lastRing = _firstRing + (Mathf.Clamp(band, 0, Board.Bands - 1) + 1) * _ringsPerBand - 1;
            for (int i = 0; i < path.Count; i++)
            {
                if (path[i].x <= lastRing) continue;
                path.RemoveRange(i, path.Count - i);
                return;
            }
        }

        /// <summary>
        /// 손을 댔을 때의 길에서, 지금의 길과 갈라진 뒤 처음으로 안쪽 고리에 떨어지는 칸까지만 남긴다. 손댄 자리 바로 다음에 일어나는 일만 보이게 한다.
        /// trial(손을 댔을 때의 길)과 지금의 길 Path를 사용하며, trial을 바꾼다.
        /// </summary>
        public void CutAfterFirstDrop(List<Vector2Int> trial)
        {
            IReadOnlyList<Vector2Int> current = Path;
            int split = 0;
            while (split < trial.Count && split < current.Count && trial[split] == current[split]) split++;
            if (split >= trial.Count) return;
            int ring = trial[Mathf.Max(0, split - 1)].x;
            for (int i = split; i < trial.Count; i++)
            {
                if (trial[i].x <= ring) continue;
                if (i + 1 < trial.Count) trial.RemoveRange(i + 1, trial.Count - i - 1);
                return;
            }
        }

        /// <summary>
        /// 미로 기준 반지름이 어느 층에 드는지 구한다.
        /// radius를 사용하며, 바깥부터 센 층 번호를 반환한다. 이 깊이의 고리 밖이면 -1을 반환한다.
        /// </summary>
        public int BandAt(float radius)
        {
            if (radius > _maze.RingOuter(_firstRing) || radius < _maze.RingInner(_firstRing + Board.Rings - 1)) return -1;
            return Mathf.Clamp((_maze.RingAt(radius) - _firstRing) / _ringsPerBand, 0, Board.Bands - 1);
        }

        /// <summary>
        /// 층의 바깥 반지름과 안쪽 반지름을 구한다.
        /// band를 사용하며, outer와 inner에 미로 기준 반지름을 채운다.
        /// </summary>
        public void BandRadii(int band, out float outer, out float inner)
        {
            outer = _maze.RingOuter(_firstRing + band * _ringsPerBand);
            inner = _maze.RingInner(Mathf.Min(_firstRing + (band + 1) * _ringsPerBand - 1, _firstRing + Board.Rings - 1));
        }

        /// <summary>
        /// 자리가 붙어 있는 층의 Transform을 구한다. 자리에 그리는 표시를 이 아래에 두면 층과 함께 돈다.
        /// edge를 사용하며, 층의 Transform을 반환한다.
        /// </summary>
        public Transform BandRoot(WallGuideBoard.Edge edge) => _layers[Mathf.Clamp(Board.BandOf(edge), 0, _layers.Length - 1)].transform;

        /// <summary>
        /// 자리 한가운데의 미로 기준 좌표를 계산한다. 층이 돌아간 만큼 옮긴 자리다.
        /// edge를 사용하며, 로컬 좌표를 반환한다.
        /// </summary>
        public Vector3 EdgeLocal(WallGuideBoard.Edge edge)
        {
            int ring = edge.Ring + _firstRing;
            int sector = Board.ToWorld(Board.BandOf(edge), edge.Sector);
            return edge.Arc
                ? Shapes.Polar(_maze.RingInner(ring), (sector + 0.5f) * _maze.SectorDeg)
                : Shapes.Polar(_maze.RingMid(ring), (sector + 1f) * _maze.SectorDeg);
        }

        /// <summary>
        /// 자리에 그을 선의 점들을 층 기준 좌표로 계산한다. 원호 자리는 inset만큼 안쪽으로 들여 그릴 수 있다.
        /// edge, arcPoints(원호를 나눌 점 수), inset(안쪽으로 들이는 거리)을 사용하며, 로컬 좌표 배열을 반환한다.
        /// </summary>
        public Vector3[] EdgePoints(WallGuideBoard.Edge edge, int arcPoints, float inset = 0f)
        {
            int ring = edge.Ring + _firstRing;
            float end = (edge.Sector + 1f) * _maze.SectorDeg;
            if (!edge.Arc) return new[] { Shapes.Polar(_maze.RingInner(ring), end), Shapes.Polar(_maze.RingOuter(ring), end) };
            var points = new Vector3[arcPoints];
            for (int i = 0; i < arcPoints; i++)
            {
                points[i] = Shapes.Polar(_maze.RingInner(ring) - inset, end - _maze.SectorDeg * (1f - i / (arcPoints - 1f)));
            }
            return points;
        }

        /// <summary>
        /// 이 깊이의 파편을 판에 넘길 칸과 읽지 않았는지 여부로 옮겨 적는다.
        /// fragments를 사용하며, _cells와 _needed를 바꾼다.
        /// </summary>
        private void ReadFragments(IReadOnlyList<MemoryFragment> fragments)
        {
            _cells.Clear();
            _needed.Clear();
            foreach (MemoryFragment fragment in fragments)
            {
                if (!_maze.InDepth(fragment.Ring)) continue;
                _cells.Add(new Vector2Int(fragment.Ring - _firstRing, _maze.Mod(fragment.Sector)));
                _needed.Add(!fragment.Collected);
            }
        }

        /// <summary>
        /// 판의 층이 돌아간 칸 수를 미로의 층에 옮긴다.
        /// 판의 층 회전을 사용하며, 미로 층의 회전량을 바꾼다.
        /// </summary>
        private void TurnLayers()
        {
            for (int band = 0; band < _layers.Length && band < Board.Bands; band++) _layers[band].Offset = Board.Turn(band);
        }

        /// <summary>
        /// 판의 틈과 벽대로 미로의 벽 오브젝트를 켜고 끈다.
        /// 판의 지금 상태를 사용하며, 벽 오브젝트의 활성 상태를 바꾼다.
        /// </summary>
        private void Apply()
        {
            if (_appliedVersion == Board.Version) return;
            _appliedVersion = Board.Version;
            foreach (KeyValuePair<WallGuideBoard.Edge, MazeWall> pair in _walls)
            {
                bool wall = !Board.IsOpenNow(pair.Key);
                if (pair.Value.gameObject.activeSelf != wall) pair.Value.gameObject.SetActive(wall);
            }
        }

        /// <summary>
        /// 판이 바뀌었으면 길을 다시 계산한다.
        /// 판의 흐름 계산을 사용하며, 길과 지나간 자리, 막은 자리, 기억을 읽는 걸음, 문에 닿는지를 바꾼다.
        /// </summary>
        private void Refresh()
        {
            if (_flowVersion == Board.Version) return;
            _reachesGate = Board.Flow(_boardPath, _crossed, _blockers, _reads);
            _missed = Board.LastMissed;
            ToMaze(_boardPath, _path);
            _flowVersion = Board.Version;
        }

        /// <summary>
        /// 판의 칸을 미로의 칸으로 옮긴다.
        /// boardPath를 사용하며, path에 미로의 고리 번호로 바꾼 칸을 채운다.
        /// </summary>
        private void ToMaze(List<Vector2Int> boardPath, List<Vector2Int> path)
        {
            path.Clear();
            foreach (Vector2Int cell in boardPath) path.Add(new Vector2Int(cell.x + _firstRing, cell.y));
        }
    }
}

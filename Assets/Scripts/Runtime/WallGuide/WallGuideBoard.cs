using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 깊이 하나의 판. 고리마다 안쪽 틈과 가로막는 벽을 두고, 시선이 스스로 흘러가는 길을 계산한다.
    /// 틈과 벽과 기억은 층에 붙어 있어 층을 돌리면 함께 돈다. 시선의 자리만 화면 기준이다.
    /// 시선은 틈을 만나면 안쪽 고리로 떨어지고, 틈이 없으면 가던 쪽으로 한 칸 가며, 벽에 막히면 돌아선다.
    /// </summary>
    public class WallGuideBoard
    {
        /// <summary>
        /// 판 위의 자리 하나. Arc이면 고리 Ring의 Sector 칸 안쪽 경계이고, 아니면 고리 Ring의 Sector 칸과 다음 칸 사이다. Sector는 층 기준 칸이다.
        /// </summary>
        public readonly struct Edge : IEquatable<Edge>
        {
            public readonly bool Arc;
            public readonly int Ring;
            public readonly int Sector;

            /// <summary>
            /// 자리 하나를 만든다.
            /// arc, ring, sector를 사용하며, 각 필드를 채운다.
            /// </summary>
            public Edge(bool arc, int ring, int sector)
            {
                Arc = arc;
                Ring = ring;
                Sector = sector;
            }

            /// <summary>
            /// 두 자리가 같은지 확인한다.
            /// other를 사용하며, 종류와 고리와 칸이 모두 같으면 true를 반환한다.
            /// </summary>
            public bool Equals(Edge other) => Arc == other.Arc && Ring == other.Ring && Sector == other.Sector;

            /// <summary>
            /// 다른 객체와 같은 자리인지 확인한다.
            /// obj를 사용하며, 같은 자리이면 true를 반환한다.
            /// </summary>
            public override bool Equals(object obj) => obj is Edge other && Equals(other);

            /// <summary>
            /// 자리를 목록의 열쇠로 쓸 값을 구한다.
            /// 종류와 고리와 칸을 사용하며, 해시 값을 반환한다.
            /// </summary>
            public override int GetHashCode() => HashCode.Combine(Arc, Ring, Sector);
        }

        private const int MAX_BLINKS = 8;

        private readonly bool[,] _gap;
        private readonly bool[,] _barrier;
        private readonly bool[,] _flip;
        private readonly int[,,] _seen;
        private readonly int[] _turn;
        private readonly List<Edge> _walls = new List<Edge>();
        private readonly List<Edge> _opens = new List<Edge>();
        private readonly List<Vector2Int> _targets = new List<Vector2Int>();
        private readonly List<bool> _read = new List<bool>();
        private readonly List<bool> _needed = new List<bool>();
        private int _stamp;
        private int _blinks;

        public int Rings { get; }
        public int Sectors { get; }
        public int RingsPerBand { get; }
        public int Bands { get; }
        // 시선이 출발하는 칸. 화면 기준이다.
        public Vector2Int Start { get; set; }
        public int StartDirection { get; set; } = 1;
        // 문이 있는 칸. GateBand가 0 이상이면 그 층 기준이고, 아니면 화면 기준이다.
        public int GateSector { get; set; }
        public int GateBand { get; set; } = -1;
        public int Version { get; private set; }
        public IReadOnlyList<Edge> Walls => _walls;
        public IReadOnlyList<Edge> Opens => _opens;
        public IReadOnlyList<Vector2Int> Targets => _targets;
        // 마지막으로 계산한 길이 지나가지 않은, 아직 읽지 않은 기억의 수
        public int LastMissed { get; private set; }

        // 지금까지 눈을 깜빡인 횟수. 홀수이면 뒤바뀌는 자리가 뒤집혀 있다.
        public int Blinks
        {
            get => _blinks;
            set
            {
                _blinks = value;
                Version++;
            }
        }

        public int GateWorld => GateBand < 0 ? GateSector : ToWorld(GateBand, GateSector);

        /// <summary>
        /// 틈도 벽도 없는 빈 판을 만든다.
        /// rings(고리 수), sectors(한 고리의 칸 수), ringsPerBand(한 층의 고리 수)를 사용하며, 판의 배열을 만든다.
        /// </summary>
        public WallGuideBoard(int rings, int sectors, int ringsPerBand)
        {
            Rings = rings;
            Sectors = sectors;
            RingsPerBand = Mathf.Max(1, ringsPerBand);
            Bands = Mathf.CeilToInt(rings / (float)RingsPerBand);
            _gap = new bool[rings, sectors];
            _barrier = new bool[rings, sectors];
            _flip = new bool[rings, sectors];
            _seen = new int[rings, sectors, 2];
            _turn = new int[Bands];
        }

        /// <summary>
        /// 칸 번호를 한 바퀴 안으로 접는다.
        /// sector를 사용하며, 0 이상 Sectors 미만의 칸 번호를 반환한다.
        /// </summary>
        public int Mod(int sector) => ((sector % Sectors) + Sectors) % Sectors;

        /// <summary>
        /// 고리가 속한 층을 구한다.
        /// ring을 사용하며, 층 번호를 반환한다.
        /// </summary>
        public int BandOfRing(int ring) => ring / RingsPerBand;

        /// <summary>
        /// 고리의 안쪽 경계가 속한 층을 구한다. 층 사이 경계는 안쪽 층에 붙어 있다.
        /// ring을 사용하며, 층 번호를 반환한다. 깊이의 마지막 경계는 Bands를 반환한다.
        /// </summary>
        public int BandOfArc(int ring) => (ring + 1) / RingsPerBand;

        /// <summary>
        /// 자리가 붙어 있는 층을 구한다.
        /// edge를 사용하며, 층 번호를 반환한다.
        /// </summary>
        public int BandOf(Edge edge) => edge.Arc ? BandOfArc(edge.Ring) : BandOfRing(edge.Ring);

        /// <summary>
        /// 층이 돌아간 칸 수를 구한다.
        /// band를 사용하며, 칸 수를 반환한다. 이 깊이 밖의 층이면 0을 반환한다.
        /// </summary>
        public int Turn(int band) => band >= 0 && band < Bands ? _turn[band] : 0;

        /// <summary>
        /// 층을 돌린다.
        /// band와 delta(더 돌릴 칸 수)를 사용하며, _turn과 Version을 바꾼다.
        /// </summary>
        public void AddTurn(int band, int delta)
        {
            if (band < 0 || band >= Bands || delta == 0) return;
            _turn[band] = Mod(_turn[band] + delta);
            Version++;
        }

        /// <summary>
        /// 층이 돌아간 칸 수를 정한다.
        /// band와 value(칸 수)를 사용하며, _turn과 Version을 바꾼다.
        /// </summary>
        public void SetTurn(int band, int value)
        {
            if (band < 0 || band >= Bands) return;
            _turn[band] = Mod(value);
            Version++;
        }

        /// <summary>
        /// 화면 기준 칸을 층 기준 칸으로 바꾼다.
        /// band와 world를 사용하며, 층 기준 칸을 반환한다.
        /// </summary>
        public int ToLocal(int band, int world) => Mod(world - Turn(band));

        /// <summary>
        /// 층 기준 칸을 화면 기준 칸으로 바꾼다.
        /// band와 local을 사용하며, 화면 기준 칸을 반환한다.
        /// </summary>
        public int ToWorld(int band, int local) => Mod(local + Turn(band));

        /// <summary>
        /// 고리의 한 칸 안쪽에 처음부터 있는 틈을 열거나 닫는다.
        /// ring, sector(층 기준), open을 사용하며, _gap과 Version을 바꾼다.
        /// </summary>
        public void SetGap(int ring, int sector, bool open)
        {
            _gap[ring, Mod(sector)] = open;
            Version++;
        }

        /// <summary>
        /// 고리의 한 칸과 다음 칸 사이에 처음부터 있는 벽을 세우거나 없앤다.
        /// ring, sector(층 기준), wall을 사용하며, _barrier와 Version을 바꾼다.
        /// </summary>
        public void SetBarrier(int ring, int sector, bool wall)
        {
            _barrier[ring, Mod(sector)] = wall;
            Version++;
        }

        /// <summary>
        /// 고리의 한 칸 안쪽 경계를 눈을 깜빡일 때마다 열림과 닫힘이 뒤바뀌는 자리로 정한다.
        /// ring, sector(층 기준), flip을 사용하며, _flip과 Version을 바꾼다.
        /// </summary>
        public void SetFlip(int ring, int sector, bool flip)
        {
            _flip[ring, Mod(sector)] = flip;
            Version++;
        }

        /// <summary>
        /// 처음부터 있는 틈인지 확인한다.
        /// ring과 sector(층 기준)를 사용하며, 틈이면 true를 반환한다.
        /// </summary>
        public bool IsBaseGap(int ring, int sector) => _gap[ring, Mod(sector)];

        /// <summary>
        /// 처음부터 있는 가로막는 벽인지 확인한다.
        /// ring과 sector(층 기준)를 사용하며, 벽이면 true를 반환한다.
        /// </summary>
        public bool IsBaseBarrier(int ring, int sector) => _barrier[ring, Mod(sector)];

        /// <summary>
        /// 눈을 깜빡일 때마다 뒤바뀌는 자리인지 확인한다.
        /// ring과 sector(층 기준)를 사용하며, 뒤바뀌는 자리이면 true를 반환한다.
        /// </summary>
        public bool IsFlip(int ring, int sector) => _flip[ring, Mod(sector)];

        /// <summary>
        /// 자리가 지금 지나갈 수 있게 열려 있는지 확인한다. 플레이어가 세운 벽과 낸 틈이 먼저이고, 그다음 깜빡임에 뒤바뀐 상태를 본다.
        /// edge와 blinks(눈을 깜빡인 횟수)를 사용하며, 열려 있으면 true를 반환한다.
        /// </summary>
        public bool IsOpen(Edge edge, int blinks)
        {
            if (_walls.Contains(edge)) return false;
            if (_opens.Contains(edge)) return true;
            if (!edge.Arc) return !_barrier[edge.Ring, edge.Sector];
            bool open = _gap[edge.Ring, edge.Sector];
            return _flip[edge.Ring, edge.Sector] && (blinks & 1) == 1 ? !open : open;
        }

        /// <summary>
        /// 자리가 지금 깜빡인 횟수에서 열려 있는지 확인한다.
        /// edge와 Blinks를 사용하며, 열려 있으면 true를 반환한다.
        /// </summary>
        public bool IsOpenNow(Edge edge) => IsOpen(edge, _blinks);

        /// <summary>
        /// 플레이어가 벽을 세웠거나 틈을 낸 자리인지 확인한다.
        /// edge를 사용하며, 손을 댄 자리이면 true를 반환한다.
        /// </summary>
        public bool HasHand(Edge edge) => _walls.Contains(edge) || _opens.Contains(edge);

        /// <summary>
        /// 열린 자리에 플레이어의 벽을 세운다. 이미 손댄 자리이면 세우지 않는다.
        /// edge를 사용하며, _walls와 Version을 바꾸고 세웠으면 true를 반환한다.
        /// </summary>
        public bool PlaceWall(Edge edge)
        {
            if (_walls.Contains(edge) || _opens.Contains(edge)) return false;
            _walls.Add(edge);
            Version++;
            return true;
        }

        /// <summary>
        /// 막힌 자리에 플레이어의 틈을 낸다. 이미 손댄 자리이면 내지 않는다.
        /// edge를 사용하며, _opens와 Version을 바꾸고 냈으면 true를 반환한다.
        /// </summary>
        public bool PlaceOpen(Edge edge)
        {
            if (_walls.Contains(edge) || _opens.Contains(edge)) return false;
            _opens.Add(edge);
            Version++;
            return true;
        }

        /// <summary>
        /// 플레이어가 세운 벽이나 낸 틈을 치운다.
        /// edge를 사용하며, _walls, _opens, Version을 바꾸고 치웠으면 true를 반환한다.
        /// </summary>
        public bool RemoveHand(Edge edge)
        {
            if (!_walls.Remove(edge) && !_opens.Remove(edge)) return false;
            Version++;
            return true;
        }

        /// <summary>
        /// 자리 하나에 손을 댔다고 치고 길을 계산한다. 세운 벽이나 낸 틈이 있으면 치운 것으로, 열린 자리이면 벽을 세운 것으로, 막힌 자리이면 틈을 낸 것으로 친다.
        /// edge를 사용하며, path에 그때의 길을 채우고 문에 닿으면 true를 반환한다. 판은 바꾸지 않는다.
        /// </summary>
        public bool FlowIfTouched(Edge edge, List<Vector2Int> path)
        {
            int wall = _walls.IndexOf(edge);
            int open = _opens.IndexOf(edge);
            bool wasOpen = IsOpen(edge, _blinks);
            if (wall >= 0) _walls.RemoveAt(wall);
            else if (open >= 0) _opens.RemoveAt(open);
            else if (wasOpen) _walls.Add(edge);
            else _opens.Add(edge);
            int missed = LastMissed;
            bool reached = Flow(path);
            LastMissed = missed;
            if (wall >= 0) _walls.Insert(wall, edge);
            else if (open >= 0) _opens.Insert(open, edge);
            else if (wasOpen) _walls.Remove(edge);
            else _opens.Remove(edge);
            return reached;
        }

        /// <summary>
        /// 플레이어가 세운 벽과 낸 틈을 모두 치운다.
        /// 입력값은 없으며, _walls, _opens, Version을 바꾼다.
        /// </summary>
        public void ClearHands()
        {
            if (_walls.Count == 0 && _opens.Count == 0) return;
            _walls.Clear();
            _opens.Clear();
            Version++;
        }

        /// <summary>
        /// 이 깊이에 있는 기억의 칸을 정한다. 시선이 기억의 칸을 지나면 눈을 깜빡이고, 아직 읽지 않은 기억은 모두 지나가야 한다.
        /// cells(고리와 층 기준 칸)와 needed(아직 읽지 않았는지)를 사용하며, _targets, _needed, Version을 바꾼다.
        /// </summary>
        public void SetTargets(IReadOnlyList<Vector2Int> cells, IReadOnlyList<bool> needed)
        {
            _targets.Clear();
            _read.Clear();
            _needed.Clear();
            for (int i = 0; i < cells.Count; i++)
            {
                _targets.Add(new Vector2Int(cells[i].x, Mod(cells[i].y)));
                _read.Add(false);
                _needed.Add(needed == null || needed[i]);
            }
            Version++;
        }

        /// <summary>
        /// 출발 칸에서 시선이 흘러가는 길을 계산한다. 기억을 읽을 때마다 눈을 한 번 깜빡인 것으로 치고 뒤바뀌는 자리를 뒤집는다.
        /// 판의 틈과 벽, 층이 돌아간 칸 수를 사용한다. path에는 화면 기준 칸을, crossed에는 지나간 열린 자리를, blockers에는 길을 막은 자리를,
        /// reads에는 기억을 읽은 걸음 번호를 차례로 채운다. 문이 있는 칸에 닿으면 true, 같은 곳을 맴돌거나 갇히면 false를 반환한다.
        /// </summary>
        public bool Flow(List<Vector2Int> path, List<Edge> crossed = null, List<Edge> blockers = null, List<int> reads = null)
        {
            bool reached = Run(path, crossed, blockers, reads);
            LastMissed = 0;
            for (int i = 0; i < _read.Count; i++)
            {
                if (_needed[i] && !_read[i]) LastMissed++;
            }
            return reached;
        }

        /// <summary>
        /// 시선이 흘러가는 길을 한 걸음씩 따라가며 목록을 채운다.
        /// 판의 상태를 사용하며, path, crossed, blockers, reads, _read를 채우고 문이 있는 칸에 닿으면 true를 반환한다.
        /// </summary>
        private bool Run(List<Vector2Int> path, List<Edge> crossed, List<Edge> blockers, List<int> reads)
        {
            path.Clear();
            crossed?.Clear();
            blockers?.Clear();
            reads?.Clear();
            for (int i = 0; i < _read.Count; i++) _read[i] = false;
            _stamp += MAX_BLINKS + 1;
            int ring = Start.x;
            int sector = Mod(Start.y);
            int direction = StartDirection;
            int blinks = _blinks;
            int gate = GateWorld;
            while (true)
            {
                path.Add(new Vector2Int(ring, sector));
                int local = ToLocal(BandOfRing(ring), sector);
                // 같은 칸에 기억이 여럿 있어도 빠짐없이 읽는다. 눈은 칸마다 한 번 깜빡인다.
                var here = new Vector2Int(ring, local);
                bool readHere = false;
                for (int i = 0; i < _targets.Count; i++)
                {
                    if (_read[i] || _targets[i] != here) continue;
                    _read[i] = true;
                    readHere = true;
                }
                if (readHere)
                {
                    blinks++;
                    reads?.Add(path.Count - 1);
                }
                if (ring == Rings - 1 && sector == gate) return true;

                // 같은 칸을 같은 쪽으로, 같은 깜빡임 횟수에서 다시 지나면 끝없이 맴도는 길이다.
                int mark = _stamp + Mathf.Min(blinks - _blinks, MAX_BLINKS);
                int side = direction > 0 ? 1 : 0;
                if (_seen[ring, sector, side] == mark) return false;
                _seen[ring, sector, side] = mark;

                if (ring < Rings - 1)
                {
                    var arc = new Edge(true, ring, ToLocal(BandOfArc(ring), sector));
                    if (IsOpen(arc, blinks))
                    {
                        crossed?.Add(arc);
                        ring++;
                        continue;
                    }
                    blockers?.Add(arc);
                }

                var ahead = new Edge(false, ring, direction > 0 ? local : Mod(local - 1));
                if (!IsOpen(ahead, blinks))
                {
                    blockers?.Add(ahead);
                    direction = -direction;
                    ahead = new Edge(false, ring, direction > 0 ? local : Mod(local - 1));
                    if (!IsOpen(ahead, blinks))
                    {
                        blockers?.Add(ahead);
                        return false;
                    }
                }
                crossed?.Add(ahead);
                sector = Mod(sector + direction);
            }
        }
    }
}

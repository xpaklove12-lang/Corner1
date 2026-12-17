using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>
    /// 홍채 한붓그리기의 규칙과 지금 그은 선. 갈림길을 번호로 다루고, 이웃한 길, 지나간 자리, 점을 다 지났는지를 안다.
    /// 반대편 선이 있는 스테이지에서는 중심을 사이에 둔 정반대 자리도 함께 지난 것으로 본다.
    /// 화면 자리와 입력은 모른다.
    /// </summary>
    public class IrisStrokeBoard
    {
        private readonly int _sectors;
        private readonly List<int>[] _links;
        private readonly HashSet<int> _points = new HashSet<int>();
        private readonly List<int> _path = new List<int>();

        /// <summary>중심을 사이에 둔 반대편에도 선이 생기는지</summary>
        public bool IsMirrored { get; }
        /// <summary>한 바퀴를 나누는 칸 수</summary>
        public int Sectors => _sectors;
        /// <summary>동공의 번호. 갈림길 번호 바로 다음이다.</summary>
        public int Pupil { get; }
        /// <summary>시작점의 번호</summary>
        public int Start { get; }
        /// <summary>시작점부터 지금까지 지나온 갈림길 번호</summary>
        public IReadOnlyList<int> Path => _path;
        /// <summary>모두 지나야 하는 점의 번호</summary>
        public IReadOnlyCollection<int> Points => _points;
        /// <summary>선 끝이 있는 갈림길 번호</summary>
        public int Head => _path[_path.Count - 1];
        /// <summary>선이 동공에 닿아 끝났는지</summary>
        public bool IsSolved => Head == Pupil;
        /// <summary>점을 모두 지나 동공이 열렸는지</summary>
        public bool IsPupilOpen
        {
            get
            {
                foreach (int point in _points)
                {
                    if (!IsDrawn(point)) return false;
                }
                return true;
            }
        }

        /// <summary>선 끝이 동공 입구 앞에 있는지. 동공이 열렸는지는 보지 않는다</summary>
        public bool CanReachPupil => _links[Head].Contains(Pupil);

        /// <summary>
        /// 스테이지 배치로 갈림길과 길을 잇고 시작점에 선을 둔다.
        /// stage를 사용하며, _links, _points, _path, Pupil, Start, IsMirrored를 정한다.
        /// </summary>
        public IrisStrokeBoard(IrisStrokeStage stage)
        {
            _sectors = stage.Sectors;
            IsMirrored = stage.Mirrored;
            Pupil = stage.Rings * stage.Sectors;
            Start = Index(0, stage.StartSector);
            _links = new List<int>[Pupil + 1];
            for (int i = 0; i < _links.Length; i++) _links[i] = new List<int>();

            for (int ring = 0; ring < stage.Rings; ring++)
            {
                for (int sector = 0; sector < stage.Sectors; sector++)
                {
                    if (!Contains(stage.BrokenArcs, ring, sector)) Link(Index(ring, sector), Index(ring, sector + 1));
                    if (ring + 1 < stage.Rings && !Contains(stage.BrokenSpokes, ring, sector)) Link(Index(ring, sector), Index(ring + 1, sector));
                }
            }
            foreach (int sector in stage.PupilEntrances) Link(Index(stage.Rings - 1, sector), Pupil);
            foreach (IrisStrokeSpot spot in stage.Points) _points.Add(Index(spot.Ring, spot.Sector));
            _path.Add(Start);
        }

        /// <summary>
        /// 번호가 놓인 층을 구한다.
        /// index를 사용하며, 층 번호를 반환한다. 동공은 가장 안쪽 층의 다음 번호가 된다.
        /// </summary>
        public int RingOf(int index) => index / _sectors;

        /// <summary>
        /// 번호가 놓인 칸을 구한다.
        /// index를 사용하며, 칸 번호를 반환한다.
        /// </summary>
        public int SectorOf(int index) => index % _sectors;

        /// <summary>
        /// 갈림길에서 길이 이어진 이웃을 찾는다.
        /// index를 사용하며, 이웃 번호 목록을 반환한다.
        /// </summary>
        public IReadOnlyList<int> Links(int index) => _links[index];

        /// <summary>
        /// 중심을 사이에 둔 정반대 갈림길을 구한다. 동공의 반대편은 동공이다.
        /// index를 사용하며, 반대편 번호를 반환한다.
        /// </summary>
        public int Opposite(int index) => index == Pupil ? Pupil : Index(RingOf(index), SectorOf(index) + _sectors / 2);

        /// <summary>
        /// 갈림길을 플레이어의 선이 이미 지났는지 확인한다.
        /// index와 _path를 사용하며, 지났으면 true를 반환한다.
        /// </summary>
        public bool IsOwn(int index) => _path.Contains(index);

        /// <summary>
        /// 갈림길을 플레이어의 선이나 반대편 선이 이미 지났는지 확인한다.
        /// index, _path, IsMirrored를 사용하며, 지났으면 true를 반환한다.
        /// </summary>
        public bool IsDrawn(int index) => IsOwn(index) || (IsMirrored && IsOwn(Opposite(index)));

        /// <summary>
        /// 선 끝의 이웃 갈림길로 선을 더 그을 수 있는지 확인한다. 어느 선이든 지나간 자리와 닫힌 동공으로는 갈 수 없고, 반대편 선이 따라올 길이 없어도 갈 수 없다.
        /// index, _path, IsPupilOpen을 사용하며, 갈 수 있으면 true를 반환한다.
        /// </summary>
        public bool CanEnter(int index)
        {
            if (IsDrawn(index) || (index == Pupil && !IsPupilOpen)) return false;
            return !IsMirrored || _links[Opposite(Head)].Contains(Opposite(index));
        }

        /// <summary>
        /// 선이 멈출 수 있는 자리인지 확인한다. 길이 꺾이거나 갈라지는 곳, 시작점, 동공이 그렇고, 곧게 지나가기만 하는 곳과 막다른 곳은 아니다.
        /// index와 _links를 사용하며, 멈출 수 있으면 true를 반환한다.
        /// </summary>
        public bool IsStop(int index)
        {
            if (index == Pupil || index == Start) return true;
            List<int> links = _links[index];
            return links.Count > 2 || (links.Count == 2 && Onward(links[0], index) != links[1]);
        }

        /// <summary>
        /// 선을 이웃 갈림길까지 긋는다.
        /// index를 사용하며, _path 끝에 더한다.
        /// </summary>
        public void Extend(int index) => _path.Add(index);

        /// <summary>
        /// 이미 지나온 갈림길까지 선을 지운다.
        /// index를 사용하며, _path에서 그 뒤를 모두 뺀다.
        /// </summary>
        public void CutTo(int index)
        {
            int at = _path.IndexOf(index);
            _path.RemoveRange(at + 1, _path.Count - at - 1);
        }

        /// <summary>
        /// 선 끝에서 방향을 바꾸지 않고 target까지 갈 수 있는 가장 짧은 길을 찾는다. 원을 따라 돌거나 안팎으로 곧게만 간다.
        /// target과 지금 선을 사용하며, 지날 갈림길을 steps에 차례로 담는다. 갈 수 없으면 steps는 빈다. 선은 바꾸지 않는다.
        /// </summary>
        public void FindStraight(int target, List<int> steps)
        {
            steps.Clear();
            int head = Head;
            int length = _path.Count;
            foreach (int first in _links[head])
            {
                int from = head;
                int to = first;
                // 가는 동안 지난 점과 자리도 규칙에 들어가므로 실제로 그어 보고 되돌린다.
                while (to >= 0 && CanEnter(to))
                {
                    Extend(to);
                    if (to == target) break;
                    int next = Onward(from, to);
                    from = to;
                    to = next;
                }
                int count = _path.Count - length;
                if (Head == target && (steps.Count == 0 || count < steps.Count))
                {
                    steps.Clear();
                    steps.AddRange(_path.GetRange(length, count));
                }
                _path.RemoveRange(length, count);
            }
        }

        /// <summary>
        /// 온 방향 그대로 다음 갈림길을 찾는다.
        /// 지나온 갈림길 from과 지금 갈림길 to를 사용하며, 다음 번호를 반환한다. 길이 끊겼거나 판 밖이면 -1을 반환한다.
        /// </summary>
        private int Onward(int from, int to)
        {
            if (to == Pupil) return -1;
            int ringStep = RingOf(to) - RingOf(from);
            int ring = RingOf(to) + ringStep;
            if (ring < 0) return -1;
            int sector = ringStep != 0 ? SectorOf(to) : SectorOf(to) + SectorOf(to) - SectorOf(from) + _sectors;
            int next = ring == RingOf(Pupil) ? Pupil : Index(ring, sector);
            return _links[to].Contains(next) ? next : -1;
        }

        /// <summary>
        /// 층과 칸을 번호로 바꾼다. 칸은 한 바퀴 안으로 감는다.
        /// ring, sector를 사용하며, 갈림길 번호를 반환한다.
        /// </summary>
        private int Index(int ring, int sector) => ring * _sectors + sector % _sectors;

        /// <summary>
        /// 두 갈림길 사이에 길을 놓는다.
        /// a, b를 사용하며, _links 양쪽에 서로를 더한다.
        /// </summary>
        private void Link(int a, int b)
        {
            _links[a].Add(b);
            _links[b].Add(a);
        }

        /// <summary>
        /// 자리 목록에 그 층과 칸이 있는지 확인한다.
        /// spots, ring, sector를 사용하며, 있으면 true를 반환한다.
        /// </summary>
        private static bool Contains(IrisStrokeSpot[] spots, int ring, int sector)
        {
            foreach (IrisStrokeSpot spot in spots)
            {
                if (spot.Ring == ring && spot.Sector == sector) return true;
            }
            return false;
        }
    }
}

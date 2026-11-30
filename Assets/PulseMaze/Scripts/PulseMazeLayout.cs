using System.Collections.Generic;

using UnityEngine;

using EyeMaze;

namespace PulseMaze
{
    /// <summary>미는 벽이 밀고 들어가는 방향. 원호 벽은 안쪽과 바깥쪽, 방사 벽은 반시계와 시계 방향으로 민다.</summary>
    internal enum PushSide { In, Out, Ccw, Cw }

    /// <summary>미로 속 플레이어 몸. 칸 단위 위치, 이번 물리 단계를 시작할 때의 위치, 반지름, 동공에 들어섰는지를 담는다.</summary>
    internal sealed class PlayerBody
    {
        public Vector2 Position { get; set; }
        public Vector2 Previous { get; set; }
        public float Radius { get; set; }
        public bool InPupil { get; set; }
    }

    /// <summary>고리 조각 하나. 반지름 R0~R1, 각도 A0~A1(라디안, 반시계)이다.</summary>
    internal readonly struct RingBand
    {
        public float R0 { get; }
        public float R1 { get; }
        public float A0 { get; }
        public float A1 { get; }

        /// <summary>
        /// 반지름과 각도 범위로 고리 조각을 만든다.
        /// r0, r1, a0, a1을 사용하며, 고리 조각의 범위를 채운다.
        /// </summary>
        public RingBand(float r0, float r1, float a0, float a1)
        {
            R0 = r0;
            R1 = r1;
            A0 = a0;
            A1 = a1;
        }
    }

    /// <summary>
    /// 홍채 미로(IrisMaze)가 만든 벽과 문 오브젝트를 벽 번호로 읽어 이동, 충돌, 길 보정, 미는 띠를 계산한다.
    /// 길이는 고리 폭을 1로 둔 칸 단위이고, 좌표는 미로 기준(동공 한가운데가 원점, 각도는 반시계)이다.
    /// 원호 벽 번호는 경계 b(0 = 홍채 바깥 테두리, 고리 수 = 동공 테두리)와 칸으로, 방사 벽 번호는 고리와 칸으로 정한다.
    /// 홍채 바깥 테두리는 그려진 벽이 없으므로 판정에만 있는 벽으로 다룬다.
    /// </summary>
    internal sealed class PulseMazeLayout
    {
        // 프로젝트 Physics2D 기본 접촉 여유(월드 단위)
        private const float CONTACT_OFFSET = 0.01f;
        private const float TAU = Mathf.PI * 2f;

        // 길 보정은 입력이 원의 안팎이나 둘레 방향에서 30도 안쪽일 때만 쓴다.
        private static readonly float ASSIST_DOT = Mathf.Cos(Mathf.PI / 6f);

        /// <summary>벽 자리 하나의 모양. 원호 벽은 반지름과 각도 범위, 방사 벽은 각도와 안팎 반지름을 쓴다.</summary>
        private readonly struct WallInfo
        {
            public bool Arc { get; }
            public int Boundary { get; }
            public int Ring { get; }
            public int Sector { get; }
            public float Radius { get; }
            public float A0 { get; }
            public float A1 { get; }
            public float Angle { get; }
            public float Rin { get; }
            public float Rout { get; }
            public Vector2 Mid { get; }

            /// <summary>
            /// 벽 자리 하나의 모양 값을 채운다.
            /// 원호 여부, 경계, 고리, 칸, 반지름, 각도, 안팎 반지름, 가운데 점을 사용하며, 모양 값을 채운다.
            /// </summary>
            public WallInfo(bool arc, int boundary, int ring, int sector, float radius, float a0, float a1, float angle, float rin, float rout, Vector2 mid)
            {
                Arc = arc;
                Boundary = boundary;
                Ring = ring;
                Sector = sector;
                Radius = radius;
                A0 = a0;
                A1 = a1;
                Angle = angle;
                Rin = rin;
                Rout = rout;
                Mid = mid;
            }
        }

        private readonly IrisMaze _maze;
        private readonly Person _person;
        private readonly List<int> _near = new List<int>();
        private MazeWall[] _walls = new MazeWall[0];
        private MazeGate[] _gates = new MazeGate[0];
        private bool[] _gateLocked = new bool[0];
        private WallInfo[] _infos = new WallInfo[0];

        public IrisMaze Maze => _maze;
        public int Rings { get; private set; }
        public int Sectors { get; private set; }
        public int ArcCount => (Rings + 1) * Sectors;
        public int WallCount => ArcCount + Rings * Sectors;
        /// <summary>홍채 바깥 반지름(칸)</summary>
        public float Outer { get; private set; }
        /// <summary>동공 테두리 반지름(칸)</summary>
        public float Inner { get; private set; }
        /// <summary>칸 하나의 각도(라디안)</summary>
        public float SectorAngle { get; private set; }
        /// <summary>벽 두께의 절반(칸)</summary>
        public float HalfWall { get; private set; }
        /// <summary>접촉 여유(칸)</summary>
        public float Skin { get; private set; }
        /// <summary>고리 폭(월드 단위). 칸 단위 길이에 곱하면 미로 기준 월드 길이가 된다.</summary>
        public float CellWorld { get; private set; }

        /// <summary>
        /// 홍채 미로와 문 조건을 볼 상대로 판정기를 만든다.
        /// maze, person을 사용하며, 연결만 저장한다. 벽은 Generate에서 읽는다.
        /// </summary>
        public PulseMazeLayout(IrisMaze maze, Person person)
        {
            _maze = maze;
            _person = person;
        }

        /// <summary>
        /// 홍채 미로의 기존 생성 코드로 벽을 새로 만들고, 만든 벽과 문을 벽 번호로 정리한다.
        /// seed와 미로의 고리, 칸, 반지름, 벽 굵기를 사용하며, 벽 목록, 문 목록, 벽 모양, 칸 단위 크기를 바꾼다.
        /// </summary>
        public void Generate(int seed)
        {
            _maze.Generate(seed);
            Rings = _maze.Rings;
            Sectors = _maze.Sectors;
            CellWorld = _maze.RingWidth;
            Outer = _maze.OuterRadius / CellWorld;
            Inner = _maze.InnerRadius / CellWorld;
            SectorAngle = TAU / Sectors;
            HalfWall = _maze.WallWidthNow / CellWorld * 0.5f;
            Skin = CONTACT_OFFSET / CellWorld;

            _walls = new MazeWall[WallCount];
            _gates = new MazeGate[WallCount];
            _gateLocked = new bool[WallCount];
            foreach (MazeWall w in _maze.GetComponentsInChildren<MazeWall>(true))
            {
                int id = w.WallKind == MazeWall.Kind.Arc ? ArcId(w.Ring + 1, w.Sector) : RadialId(w.Ring, w.Sector);
                _walls[id] = w;
            }
            foreach (MazeGate g in _maze.GetComponentsInChildren<MazeGate>(true))
                if (g.gameObject.activeSelf) _gates[ArcId(g.Ring + 1, g.Sector)] = g;

            _infos = new WallInfo[WallCount];
            for (int id = 0; id < WallCount; id++) _infos[id] = MakeInfo(id);
            RefreshGates();
        }

        /// <summary>
        /// 벽 번호의 모양 값을 계산한다.
        /// id와 칸 단위 크기를 사용하며, 벽 모양을 반환한다.
        /// </summary>
        private WallInfo MakeInfo(int id)
        {
            float d = SectorAngle;
            if (id < ArcCount)
            {
                int b = id / Sectors;
                int s = id % Sectors;
                float radius = Outer - b;
                float am = (s + 0.5f) * d;
                return new WallInfo(true, b, b - 1, s, radius, s * d, (s + 1) * d, 0f, 0f, 0f, new Vector2(Mathf.Cos(am), Mathf.Sin(am)) * radius);
            }
            int k = id - ArcCount;
            int r = k / Sectors;
            int sector = k % Sectors;
            float a = (sector + 1) * d;
            float rin = Outer - r - 1f;
            float rout = Outer - r;
            return new WallInfo(false, -1, r, sector, 0f, 0f, 0f, a, rin, rout, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ((rin + rout) * 0.5f));
        }

        /// <summary>
        /// 문마다 지금 상대의 상태로 지나갈 수 있는지 다시 읽는다. 잠긴 문은 벽처럼 막는다.
        /// _person과 문 오브젝트를 사용하며, _gateLocked를 바꾼다.
        /// </summary>
        public void RefreshGates()
        {
            for (int id = 0; id < _gates.Length; id++)
                _gateLocked[id] = _gates[id] != null && !_gates[id].CanPass(_person);
        }

        /// <summary>
        /// 칸 번호를 0 ~ 칸 수-1 범위로 감는다.
        /// s를 사용하며, 감긴 칸 번호를 반환한다.
        /// </summary>
        public int Mod(int s) => ((s % Sectors) + Sectors) % Sectors;

        /// <summary>
        /// 원호 벽 번호를 계산한다.
        /// 경계 b와 칸 s를 사용하며, 벽 번호를 반환한다.
        /// </summary>
        public int ArcId(int b, int s) => b * Sectors + Mod(s);

        /// <summary>
        /// 방사 벽 번호를 계산한다. 고리 r에서 칸 s와 s+1 사이의 벽이다.
        /// r과 s를 사용하며, 벽 번호를 반환한다.
        /// </summary>
        public int RadialId(int r, int s) => ArcCount + r * Sectors + Mod(s);

        /// <summary>
        /// 벽 번호가 원호 벽인지 판단한다.
        /// id를 사용하며, 원호 벽이면 true를 반환한다.
        /// </summary>
        public bool IsArc(int id) => id < ArcCount;

        /// <summary>
        /// 고리의 가운데 반지름을 계산한다.
        /// r을 사용하며, 칸 단위 반지름을 반환한다.
        /// </summary>
        public float RingMid(int r) => Outer - r - 0.5f;

        /// <summary>
        /// 반지름이 몇 번째 고리에 있는지 계산한다.
        /// rho(칸)를 사용하며, 고리 번호(0 = 가장 바깥)를 반환한다.
        /// </summary>
        public int RingAt(float rho) => Mathf.Clamp(Mathf.FloorToInt(Outer - rho), 0, Rings - 1);

        /// <summary>
        /// 점이 몇 번째 칸에 있는지 계산한다.
        /// p(칸, 미로 기준)를 사용하며, 칸 번호를 반환한다.
        /// </summary>
        public int SectorAt(Vector2 p) => Mod(Mathf.FloorToInt(WrapTau(Mathf.Atan2(p.y, p.x)) / SectorAngle));

        /// <summary>
        /// 칸 한가운데 점을 계산한다.
        /// ring, sector를 사용하며, 칸 단위 미로 기준 좌표를 반환한다.
        /// </summary>
        public Vector2 CellCenter(int ring, int sector)
        {
            float a = (sector + 0.5f) * SectorAngle;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * RingMid(ring);
        }

        /// <summary>
        /// 칸 단위 미로 기준 점을 월드 좌표로 바꾼다.
        /// p와 미로 Transform을 사용하며, 월드 좌표를 반환한다.
        /// </summary>
        public Vector3 ToWorld(Vector2 p) => _maze.transform.TransformPoint(p * CellWorld);

        /// <summary>
        /// 칸 (r, s)의 한쪽 벽 번호를 계산한다. In = 동공 쪽, Out = 바깥쪽, Ccw = 반시계 쪽, Cw = 시계 쪽이다.
        /// r, s, side를 사용하며, 벽 번호를 반환한다.
        /// </summary>
        public int Edge(int r, int s, PushSide side)
        {
            switch (side)
            {
                case PushSide.In: return ArcId(r + 1, s);
                case PushSide.Out: return ArcId(r, s);
                case PushSide.Ccw: return RadialId(r, s);
                default: return RadialId(r, s - 1);
            }
        }

        /// <summary>
        /// 벽 자리를 지날 수 없는지 판단한다. 바깥 테두리, 켜진 벽, 잠긴 문이 막는다.
        /// id, 벽 오브젝트의 활성 상태, _gateLocked를 사용하며, 막혀 있으면 true를 반환한다.
        /// </summary>
        public bool IsSolid(int id)
        {
            if (id < Sectors) return true;
            MazeWall w = _walls[id];
            if (w != null && w.gameObject.activeSelf) return true;
            return _gateLocked[id];
        }

        /// <summary>
        /// 벽 자리에 켜진 벽 오브젝트가 있는지 판단한다. 판정용 바깥 테두리와 문은 벽 오브젝트가 아니다.
        /// id와 벽 오브젝트의 활성 상태를 사용하며, 켜진 벽이 있으면 true를 반환한다.
        /// </summary>
        public bool HasWall(int id) => _walls[id] != null && _walls[id].gameObject.activeSelf;

        /// <summary>
        /// 벽 번호의 벽 오브젝트를 가져온다.
        /// id를 사용하며, MazeWall 또는 null을 반환한다.
        /// </summary>
        public MazeWall WallAt(int id) => _walls[id];

        /// <summary>
        /// 벽 오브젝트를 켜거나 끈다. 끄면 그 자리를 지나갈 수 있다.
        /// id, on을 사용하며, 벽 오브젝트의 활성 상태를 바꾼다.
        /// </summary>
        public void SetWall(int id, bool on)
        {
            MazeWall w = _walls[id];
            if (w != null && w.gameObject.activeSelf != on) w.gameObject.SetActive(on);
        }

        /// <summary>
        /// 벽이 바깥 테두리나 동공 테두리인지 판단한다.
        /// id를 사용하며, 테두리면 true를 반환한다.
        /// </summary>
        public bool IsBoundary(int id)
        {
            if (id >= ArcCount) return false;
            int b = id / Sectors;
            return b == 0 || b == Rings;
        }

        /// <summary>
        /// 벽 가운데 점을 가져온다.
        /// id를 사용하며, 칸 단위 미로 기준 좌표를 반환한다.
        /// </summary>
        public Vector2 WallMid(int id) => _infos[id].Mid;

        /// <summary>
        /// 원호 벽의 반지름을 가져온다.
        /// id를 사용하며, 칸 단위 반지름(방사 벽이면 0)을 반환한다.
        /// </summary>
        public float WallRadius(int id) => _infos[id].Radius;

        /// <summary>
        /// 원호 벽의 경계 번호를 가져온다.
        /// id를 사용하며, 경계 번호(방사 벽이면 -1)를 반환한다.
        /// </summary>
        public int WallBoundary(int id) => _infos[id].Boundary;

        /// <summary>
        /// 방사 벽의 각도를 가져온다.
        /// id를 사용하며, 라디안 각도(원호 벽이면 0)를 반환한다.
        /// </summary>
        public float WallAngle(int id) => _infos[id].Angle;

        /// <summary>
        /// 벽의 고리와 칸을 가져온다. 원호 벽은 경계 바로 바깥 고리, 방사 벽은 그 벽이 있는 고리다.
        /// id를 사용하며, ring과 sector를 내보낸다.
        /// </summary>
        public void WallCell(int id, out int ring, out int sector)
        {
            ring = _infos[id].Ring;
            sector = _infos[id].Sector;
        }

        /// <summary>
        /// 벽 가운데 선 위에서 점에 가장 가까운 점을 계산한다.
        /// id와 p를 사용하며, 칸 단위 미로 기준 좌표를 반환한다.
        /// </summary>
        public Vector2 Closest(int id, Vector2 p)
        {
            WallInfo w = _infos[id];
            if (w.Arc)
            {
                float rel = WrapTau(Mathf.Atan2(p.y, p.x) - w.A0);
                float a = rel <= SectorAngle ? w.A0 + rel : (rel - SectorAngle < TAU - rel ? w.A1 : w.A0);
                return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * w.Radius;
            }
            Vector2 dir = new Vector2(Mathf.Cos(w.Angle), Mathf.Sin(w.Angle));
            return ClosestOnSegment(p, dir * w.Rin, dir * w.Rout);
        }

        /// <summary>
        /// 벽 가운데 선과 점 사이의 거리를 계산한다.
        /// id와 p를 사용하며, 칸 단위 거리를 반환한다.
        /// </summary>
        public float Distance(int id, Vector2 p) => Vector2.Distance(p, Closest(id, p));

        /// <summary>
        /// 날아가는 조각의 모양을 벽 가운데 점 기준 꺾은선으로 만든다. 원호 벽은 9점, 방사 벽은 2점이다.
        /// id를 사용하며, 칸 단위 점 목록을 반환한다.
        /// </summary>
        public Vector2[] PiecePoints(int id)
        {
            WallInfo w = _infos[id];
            if (!w.Arc)
            {
                Vector2 dir = new Vector2(Mathf.Cos(w.Angle), Mathf.Sin(w.Angle));
                return new[] { dir * w.Rin - w.Mid, dir * w.Rout - w.Mid };
            }
            var points = new Vector2[9];
            for (int i = 0; i <= 8; i++)
            {
                float a = w.A0 + (w.A1 - w.A0) * i / 8f;
                points[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * w.Radius - w.Mid;
            }
            return points;
        }

        /// <summary>
        /// 점 둘레의 막힌 벽 자리를 모은다. 지금 고리와 양옆 고리, 지금 칸과 양옆 칸을 본다.
        /// p를 사용하며, near를 다시 채운다.
        /// </summary>
        private void NearWalls(Vector2 p, List<int> near)
        {
            near.Clear();
            int ring = Mathf.FloorToInt(Outer - p.magnitude);
            int sec = SectorAt(p);
            for (int b = Mathf.Max(0, ring - 1); b <= Mathf.Min(Rings, ring + 2); b++)
            {
                for (int ds = -1; ds <= 1; ds++)
                {
                    int id = ArcId(b, sec + ds);
                    if (IsSolid(id)) near.Add(id);
                }
            }
            for (int r = Mathf.Max(0, ring - 1); r <= Mathf.Min(Rings - 1, ring + 1); r++)
            {
                for (int ds = -2; ds <= 1; ds++)
                {
                    int id = RadialId(r, sec + ds);
                    if (IsSolid(id)) near.Add(id);
                }
            }
        }

        /// <summary>
        /// 화면 기준 입력을 미로 기준으로 바꾼 값으로 몸을 옮긴다. 길 보정 속도를 더한 뒤 몸 반지름의 절반씩 나눠 옮기며 벽에 밀려 미끄러진다.
        /// body, input(미로 기준 단위 벡터), speed(칸/초), assistReach(칸), dt를 사용하며, body의 위치와 동공 진입 상태를 바꾼다.
        /// </summary>
        public void Move(PlayerBody body, Vector2 input, float speed, float assistReach, float dt)
        {
            Vector2 target = input * speed;
            if (assistReach > 0f && TryAssist(body, input, speed, assistReach, dt, out Vector2 axis, out float lateral))
            {
                // 당기는 축의 입력 성분은 빼고 당김 속도로 바꾼다.
                float along = Vector2.Dot(target, axis);
                target += (lateral - along) * axis;
            }
            float distance = target.magnitude * dt;
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / (body.Radius * 0.5f)));
            for (int i = 0; i < steps; i++)
            {
                body.Position += target * (dt / steps);
                Resolve(body);
                KeepInPupil(body);
            }
            if (!body.InPupil && body.Position.magnitude < Inner - HalfWall - body.Radius) body.InPupil = true;
        }

        /// <summary>
        /// 길 보정을 계산한다. 원의 안팎이나 둘레 방향으로 곧게 누른 쪽이 막혀 있고, 가까운 입구가 당김 거리 안에 있으면 입구 쪽 옆 속도를 준다.
        /// 안팎으로 갈 때는 둘레 방향으로, 둘레로 갈 때는 안팎 방향으로 당긴다.
        /// body, input, speed, assistReach, dt를 사용하며, 보정이 있으면 true와 함께 당기는 축과 그 축의 속도를 내보낸다.
        /// </summary>
        private bool TryAssist(PlayerBody body, Vector2 input, float speed, float assistReach, float dt, out Vector2 axis, out float lateral)
        {
            axis = Vector2.zero;
            lateral = 0f;
            Vector2 p = body.Position;
            float il = input.magnitude;
            float rho = p.magnitude;
            if (il <= 0f || body.InPupil || rho < 1e-6f) return false;
            Vector2 u = p / rho;
            Vector2 t = new Vector2(-u.y, u.x);
            float ir = Vector2.Dot(input, u) / il;
            float it = Vector2.Dot(input, t) / il;
            int ring = RingAt(rho);
            int sec = SectorAt(p);
            float phi = Mathf.Atan2(p.y, p.x);
            float r = body.Radius;
            bool found = false;
            float bestDelta = 0f;

            if (Mathf.Abs(ir) >= ASSIST_DOT)
            {
                // 넘을 원호는 안쪽이면 지금 고리의 안쪽 경계, 바깥쪽이면 바깥 경계다. 홍채 테두리 밖으로는 나가지 않는다.
                int b = ir < 0f ? ring + 1 : ring;
                if (b == 0) return false;
                float rb = Outer - b;
                float band = SectorAngle * 0.5f * rb - HalfWall - r;
                if (band <= 0.01f) return false;
                if (!IsSolid(ArcId(b, sec)) && Mathf.Abs(WrapPi(phi - (sec + 0.5f) * SectorAngle) * rb) <= band) return false;
                for (int dk = -1; dk <= 1; dk++)
                {
                    int k = Mod(sec + dk);
                    if (IsSolid(ArcId(b, k))) continue;
                    if (dk != 0 && IsSolid(RadialId(ring, dk > 0 ? sec : sec - 1))) continue;
                    float off = WrapPi(phi - (k + 0.5f) * SectorAngle) * rb;
                    if (Mathf.Max(0f, Mathf.Abs(off) - band) > assistReach) continue;
                    float delta = (Mathf.Clamp(off, -band * 0.7f, band * 0.7f) - off) * rho / rb;
                    if (found && Mathf.Abs(delta) >= Mathf.Abs(bestDelta)) continue;
                    found = true;
                    bestDelta = delta;
                    axis = t;
                }
            }
            else if (Mathf.Abs(it) >= ASSIST_DOT)
            {
                // 넘을 방사 벽은 반시계면 지금 칸의 반시계 쪽, 시계면 시계 쪽이다.
                int e = it > 0f ? sec : sec - 1;
                float band = 0.5f - HalfWall - r;
                if (band <= 0.01f) return false;
                if (!IsSolid(RadialId(ring, e)) && Mathf.Abs(rho - RingMid(ring)) <= band) return false;
                for (int k = Mathf.Max(0, ring - 1); k <= Mathf.Min(Rings - 1, ring + 1); k++)
                {
                    if (IsSolid(RadialId(k, e))) continue;
                    if (k != ring && IsSolid(ArcId(k < ring ? ring : ring + 1, sec))) continue;
                    float off = rho - RingMid(k);
                    if (Mathf.Max(0f, Mathf.Abs(off) - band) > assistReach) continue;
                    float delta = Mathf.Clamp(off, -band * 0.7f, band * 0.7f) - off;
                    if (found && Mathf.Abs(delta) >= Mathf.Abs(bestDelta)) continue;
                    found = true;
                    bestDelta = delta;
                    axis = u;
                }
            }
            if (!found) return false;
            lateral = Mathf.Sign(bestDelta) * Mathf.Min(speed, Mathf.Abs(bestDelta) / dt);
            return true;
        }

        /// <summary>
        /// 몸이 벽 두께 안에 들어가 있으면 벽 밖으로 밀어낸다. 한 번 밀린 자리에서 다시 둘레 벽을 보며 네 번까지 되풀이한다.
        /// body와 둘레 막힌 벽을 사용하며, body의 위치를 바꾼다.
        /// </summary>
        public void Resolve(PlayerBody body)
        {
            float limit = body.Radius + HalfWall;
            for (int iteration = 0; iteration < 4; iteration++)
            {
                NearWalls(body.Position, _near);
                bool moved = false;
                foreach (int id in _near)
                {
                    Vector2 p = body.Position;
                    Vector2 q = Closest(id, p);
                    Vector2 delta = p - q;
                    float d = delta.magnitude;
                    if (d >= limit) continue;
                    Vector2 normal;
                    if (d > 1e-6f) normal = delta / d;
                    else
                    {
                        // 가운데 선 위에 정확히 올라서면 이번 단계 처음 자리 쪽으로 밀어낸다.
                        Vector2 back = body.Previous - q;
                        normal = back.sqrMagnitude > 1e-12f ? back.normalized : Vector2.up;
                    }
                    body.Position = p + normal * (limit - d);
                    moved = true;
                }
                if (!moved) break;
            }
        }

        /// <summary>
        /// 동공에 들어선 몸은 동공 밖으로 나가지 못하게 한다.
        /// body와 동공 반지름을 사용하며, body의 위치를 바꾼다.
        /// </summary>
        public void KeepInPupil(PlayerBody body)
        {
            if (!body.InPupil) return;
            Vector2 p = body.Position;
            float rho = p.magnitude;
            float limit = Inner - HalfWall - body.Radius;
            if (rho <= limit || rho < 1e-6f) return;
            body.Position = p / rho * limit;
        }

        /// <summary>
        /// 미는 벽이 지금 차지한 고리 조각을 계산한다. 원호 벽은 안팎으로 칸 깊이, 방사 벽은 둘레로 칸 각도만큼 들어온다.
        /// id, side, depth(칸 대비 밀려 나온 비율)를 사용하며, 고리 조각을 반환한다.
        /// </summary>
        public RingBand PushBand(int id, PushSide side, float depth)
        {
            WallInfo w = _infos[id];
            if (w.Arc)
            {
                float ha = HalfWall / w.Radius;
                float a0 = w.A0 + ha;
                float a1 = w.A1 - ha;
                return side == PushSide.In ? new RingBand(w.Radius - depth, w.Radius, a0, a1) : new RingBand(w.Radius, w.Radius + depth, a0, a1);
            }
            float r0 = w.Rin + HalfWall;
            float r1 = w.Rout - HalfWall;
            return side == PushSide.Ccw
                ? new RingBand(r0, r1, w.Angle, w.Angle + depth * SectorAngle)
                : new RingBand(r0, r1, w.Angle - depth * SectorAngle, w.Angle);
        }

        /// <summary>
        /// 점에 선 몸이 미는 벽이 쓸고 지나간 자리(벽 가운데 선부터 밀려 나온 끝까지)에 닿는지 판단한다.
        /// 벽 두께와 접촉 여유를 더해 재므로 벽에 붙어 선 몸은 밀기가 시작되는 순간부터 닿는다. 미는 쪽 반대편 점은 닿지 않는다.
        /// id, side, depth, p, radius를 사용하며, 닿으면 true를 반환한다.
        /// </summary>
        public bool PushTouches(int id, PushSide side, float depth, Vector2 p, float radius)
        {
            WallInfo w = _infos[id];
            if (w.Arc)
            {
                float rho = p.magnitude;
                if (side == PushSide.In ? rho >= w.Radius : rho <= w.Radius) return false;
            }
            else
            {
                float s = WrapPi(Mathf.Atan2(p.y, p.x) - w.Angle);
                if (side == PushSide.Ccw ? s <= 0f : s >= 0f) return false;
            }
            return BandDistance(p, PushBand(id, side, depth)) < radius + HalfWall + Skin;
        }

        /// <summary>
        /// 몸을 미는 벽 자리 밖, 벽 두께만큼 떨어진 곳에 붙여 세운다. 미는 면 앞에 있으면 미는 방향으로만 옮긴다.
        /// 원호 벽은 반지름 방향으로, 방사 벽은 동공 한가운데를 축으로 돌려 민다. 벽 길이 밖에서 면 옆 끝에만 닿아 있으면 그 끝에서 바깥쪽으로 민다.
        /// id, side, depth, body를 사용하며, body의 위치를 바꾸고 옮겼으면 true를 반환한다.
        /// </summary>
        public bool PushOut(int id, PushSide side, float depth, PlayerBody body)
        {
            WallInfo w = _infos[id];
            Vector2 p = body.Position;
            float clearance = body.Radius + HalfWall;
            float rho = p.magnitude;
            bool beside = w.Arc ? WrapTau(Mathf.Atan2(p.y, p.x) - w.A0) > SectorAngle : rho < w.Rin || rho > w.Rout;
            if (beside)
            {
                Vector2 q = BandClosest(p, PushBand(id, side, depth));
                Vector2 delta = p - q;
                float d = delta.magnitude;
                if (d >= clearance) return false;
                if (d > 1e-6f)
                {
                    body.Position = q + delta / d * clearance;
                    return true;
                }
            }
            if (w.Arc)
            {
                float target = side == PushSide.In ? w.Radius - depth - clearance : w.Radius + depth + clearance;
                if (side == PushSide.In ? rho <= target : rho >= target) return false;
                body.Position = p * (target / Mathf.Max(1e-6f, rho));
                return true;
            }
            // 밀린 끝 반직선에서 몸 반지름만큼 떨어지는 각도까지 돌린다. 반직선에서 떨어지면 고리 조각 전체에서도 떨어진다.
            float sign = side == PushSide.Ccw ? 1f : -1f;
            float need = depth * SectorAngle + Mathf.Asin(Mathf.Min(1f, clearance / Mathf.Max(1e-6f, rho)));
            if (sign * WrapPi(Mathf.Atan2(p.y, p.x) - w.Angle) >= need) return false;
            float a = w.Angle + sign * need;
            body.Position = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rho;
            return true;
        }

        /// <summary>
        /// 점과 고리 조각 사이의 가장 짧은 거리를 계산한다. 안에 있으면 0이다.
        /// p와 band를 사용하며, 칸 단위 거리를 반환한다.
        /// </summary>
        public static float BandDistance(Vector2 p, RingBand band)
        {
            float rho = p.magnitude;
            float rel = WrapTau(Mathf.Atan2(p.y, p.x) - band.A0);
            if (rel <= band.A1 - band.A0) return Mathf.Max(0f, Mathf.Max(band.R0 - rho, rho - band.R1));
            Vector2 d0 = new Vector2(Mathf.Cos(band.A0), Mathf.Sin(band.A0));
            Vector2 d1 = new Vector2(Mathf.Cos(band.A1), Mathf.Sin(band.A1));
            return Mathf.Min(SegmentDistance(p, d0 * band.R0, d0 * band.R1), SegmentDistance(p, d1 * band.R0, d1 * band.R1));
        }

        /// <summary>
        /// 고리 조각에서 점에 가장 가까운 점을 계산한다. 각도 범위 안이면 반지름만 줄이고, 밖이면 가까운 쪽 끝 선분 위 점이다.
        /// p와 band를 사용하며, 칸 단위 좌표를 반환한다.
        /// </summary>
        private static Vector2 BandClosest(Vector2 p, RingBand band)
        {
            float rho = p.magnitude;
            float rel = WrapTau(Mathf.Atan2(p.y, p.x) - band.A0);
            if (rel <= band.A1 - band.A0)
            {
                float a = band.A0 + rel;
                return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Clamp(rho, band.R0, band.R1);
            }
            Vector2 d0 = new Vector2(Mathf.Cos(band.A0), Mathf.Sin(band.A0));
            Vector2 d1 = new Vector2(Mathf.Cos(band.A1), Mathf.Sin(band.A1));
            Vector2 q0 = d0 * Mathf.Clamp(Vector2.Dot(p, d0), band.R0, band.R1);
            Vector2 q1 = d1 * Mathf.Clamp(Vector2.Dot(p, d1), band.R0, band.R1);
            return Vector2.Distance(p, q0) <= Vector2.Distance(p, q1) ? q0 : q1;
        }

        /// <summary>
        /// 점과 선분 사이의 가장 짧은 거리를 계산한다.
        /// p, a, b를 사용하며, 거리를 반환한다.
        /// </summary>
        public static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b) => Vector2.Distance(p, ClosestOnSegment(p, a, b));

        /// <summary>
        /// 선분 위에서 점에 가장 가까운 점을 계산한다.
        /// p, a, b를 사용하며, 가장 가까운 점을 반환한다.
        /// </summary>
        private static Vector2 ClosestOnSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 v = b - a;
            float l2 = v.sqrMagnitude;
            float t = l2 > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, v) / l2) : 0f;
            return a + v * t;
        }

        /// <summary>
        /// 각도를 0 ~ 2π 범위로 감는다.
        /// a(라디안)를 사용하며, 감긴 각도를 반환한다.
        /// </summary>
        public static float WrapTau(float a)
        {
            a %= TAU;
            return a < 0f ? a + TAU : a;
        }

        /// <summary>
        /// 각도를 -π ~ π 범위로 감는다.
        /// a(라디안)를 사용하며, 감긴 각도를 반환한다.
        /// </summary>
        public static float WrapPi(float a) => WrapTau(a + Mathf.PI) - Mathf.PI;
    }
}

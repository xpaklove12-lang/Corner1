using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 칸 단위 걸음이 시선 이동 컴포넌트에 묻고 알리는 것. EyeMazeMovement가 구현한다.
    /// </summary>
    public interface IGridStepHost
    {
        IGazeContext Context { get; }
        GridMoveSettings Settings { get; }

        /// <summary>화면 기준 벡터를 미로 기준 벡터로 바꾼다</summary>
        Vector2 ScreenToMaze(Vector2 screen);

        /// <summary>걸음으로 시선이 움직였다</summary>
        void OnStepMoved();

        /// <summary>걸음이 동공 한가운데(심연)에 닿았다</summary>
        void OnStepEnteredAbyss();

        /// <summary>지나갈 수 없는 잠긴 문에 막혔다</summary>
        void OnStepBlockedByGate(MazeGate gate);

        /// <summary>벽에 막혔다. 벽이 없을 수도 있다</summary>
        void OnStepHitWall(MazeWall wall);
    }

    /// <summary>
    /// 시선의 칸 단위 이동을 맡는다. 새로 누른 방향은 바로, 누르고 있는 방향은 잠깐 뒤부터 한 칸씩 가고, 걷는 동안 늘어나고 내려앉으며 찌그러진다.
    /// 벽이나 잠긴 문에 막히면 막힌 쪽으로 살짝 튕겼다 돌아온다.
    /// </summary>
    public class GridStepper
    {
        // 칸 단위 이동의 한 걸음 방향
        private enum GridStep { None, In, Out, Ccw, Cw }

        private readonly IGridStepHost _host;
        // 걸음 진행(음수면 멈춤), 출발과 도착 위치, 도착하면 심연에 들어가는지
        private float _stepT = -1f;
        private float _fromR;
        private float _fromA;
        private float _toR;
        private float _deltaA;
        private bool _toAbyss;
        // 이번 걸음이 누르고 있어 이어 가는 걸음인지, 막혀서 튕겼다 돌아오는 걸음인지
        private bool _chained;
        private bool _bounce;
        // 이번 걸음의 방향(미로 기준 단위 벡터)과 착지 찌그러짐 경과(음수면 없음)
        private Vector2 _moveDir = Vector2.right;
        private float _landT = -1f;
        // 누르고 있는 방향, 누른 시간, 새로 눌러 아직 한 칸 가지 않았는지
        private Vector2 _held;
        private float _holdT;
        private bool _pressPending;

        /// <summary>
        /// 걸음을 알릴 시선 이동 컴포넌트를 받아 만든다.
        /// host를 사용하며, 알릴 곳을 정한다.
        /// </summary>
        public GridStepper(IGridStepHost host) => _host = host;

        private GridMoveSettings Grid => _host.Settings;
        private IrisMaze Maze => _host.Context.Maze;
        private GazeCursor Cursor => _host.Context.Cursor;

        /// <summary>
        /// 걸음과 착지 찌그러짐을 멈춘다.
        /// 입력값은 없으며, 걸음 진행과 착지 경과를 바꾼다.
        /// </summary>
        public void Stop()
        {
            _stepT = -1f;
            _landT = -1f;
        }

        /// <summary>
        /// 칸 단위 이동을 한 프레임 처리한다. 진행 중인 걸음을 마저 하고, 새로 누른 방향은 바로, 누르고 있는 방향은 잠깐 뒤부터 이어서 한 칸씩 간다.
        /// input(화면 기준 방향), dt, 이동 설정의 이어 가기 시간을 사용하며, 누른 방향 기록과 걸음 상태, 시선 위치를 바꾼다.
        /// </summary>
        public void Steer(Vector2 input, float dt)
        {
            // 누르고 있는지는 칸 방향이 아니라 누른 키(화면 축)로 판단한다. 화면 기준에서는 같은 키라도 칸마다 걸음 방향이 바뀐다.
            Vector2 axis = InputAxis(input);
            if (axis != _held)
            {
                _held = axis;
                _holdT = 0f;
                _pressPending = axis != Vector2.zero;
            }
            else if (axis != Vector2.zero) _holdT += dt;

            TickLanding(dt);
            if (_stepT >= 0f && !AdvanceStep(dt)) return;
            if (axis == Vector2.zero || !_host.Context.Gazing || _host.Context.InAbyss) return;
            if (!_pressPending && _holdT < Grid.RepeatDelay) return;
            // 누르고 있어 이어 가는 걸음은 따로 정한 시간을 쓴다.
            _chained = !_pressPending;
            _pressPending = false;
            if (Grid.Control == GridControl.Ring) TryStep(RingDirection(axis), true);
            else StepTowardScreen(axis);
        }

        /// <summary>
        /// 진행 중인 한 칸 걸음을 dt만큼 옮긴다. 다 가면 걸음을 끝내고 착지 찌그러짐을 시작하며, 심연으로 가는 걸음이면 심연에 들어간다.
        /// 걷는 동안 시선이 움직이는 쪽으로 늘어나고, 튕기는 걸음은 막힌 쪽으로 살짝 갔다가 찌그러지며 돌아온다.
        /// dt, 이동 설정의 시간과 늘어남, 걸음의 출발·도착 위치와 종류를 사용하며, 시선 위치와 모양, 걸음 진행을 바꾸고, 걸음이 끝났으면 true를 반환한다.
        /// </summary>
        private bool AdvanceStep(float dt)
        {
            float seconds = Mathf.Max(0.01f, _bounce ? Grid.BumpSeconds : _chained ? Grid.ChainStepSeconds : Grid.StepSeconds);
            _stepT = Mathf.Min(1f, _stepT + dt / seconds);
            float t = Ease(_stepT);
            Cursor.Radius = Mathf.Max(0f, Mathf.Lerp(_fromR, _toR, t));
            Cursor.Angle = Mathf.Repeat(_fromA + _deltaA * t, 360f);
            // 걷는 동안은 가는 쪽으로 늘어나고, 벽에 튕길 때는 벽 쪽으로 납작해진다.
            float wave = Mathf.Sin(_stepT * Mathf.PI);
            Cursor.Stretch = _bounce ? Perp(_moveDir) * (Grid.Stretch * wave) : _moveDir * (Grid.Stretch * wave);
            _host.OnStepMoved();
            if (_stepT < 1f) return false;
            _stepT = -1f;
            Cursor.Stretch = Vector2.zero;
            if (_bounce) { _bounce = false; return true; }
            // 칸에 내려앉는 순간 가는 방향과 수직으로 살짝 찌그러졌다 돌아온다.
            _landT = 0f;
            if (_toAbyss && _host.Context.Gazing) _host.OnStepEnteredAbyss();
            return true;
        }

        /// <summary>
        /// 착지 찌그러짐을 한 프레임 진행한다. 내려앉은 직후 가는 방향과 수직으로 납작해졌다가 원래 모양으로 돌아온다.
        /// dt, 이동 설정의 착지 찌그러짐 세기와 시간, 마지막 걸음 방향을 사용하며, 착지 경과와 시선 모양을 바꾼다.
        /// </summary>
        private void TickLanding(float dt)
        {
            if (_landT < 0f || _stepT >= 0f) return;
            _landT += dt;
            float k = 1f - _landT / Mathf.Max(0.01f, Grid.LandSquashSeconds);
            if (k <= 0f)
            {
                _landT = -1f;
                Cursor.Stretch = Vector2.zero;
                return;
            }
            Cursor.Stretch = Perp(_moveDir) * (Grid.LandSquash * k * k);
        }

        /// <summary>
        /// 벡터를 90도 돌린다.
        /// v를 사용하며, 돌린 벡터를 반환한다.
        /// </summary>
        private static Vector2 Perp(Vector2 v) => new Vector2(-v.y, v.x);

        /// <summary>
        /// 걸음 진행(0~1)을 움직인 비율로 바꾼다. 튕김은 갔다가 돌아오고(끝에서 0), 심연으로 가는 걸음은 부드럽게 멈추며,
        /// 그 밖의 걸음은 빠르게 튀어 나가 칸 한가운데를 살짝 지나쳤다가 되돌아와 앉는다(ease-out-back).
        /// t, 튕김과 심연 여부, 이동 설정의 지나침 세기를 사용하며, 출발에서 도착까지 움직인 비율을 반환한다.
        /// </summary>
        private float Ease(float t)
        {
            if (_bounce) return Mathf.Sin(t * Mathf.PI) * (1f - 0.35f * t);
            // 심연은 동공 한가운데로 들어가므로 지나치면 반대편으로 넘어간다. 지나침 없이 멈춘다.
            if (_toAbyss) return t * t * t * (t * (t * 6f - 15f) + 10f);
            float c1 = Grid.Overshoot;
            float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        /// <summary>
        /// 입력을 위·아래·왼쪽·오른쪽 중 한 축으로 바꾼다. 두 축을 함께 누르면 더 크게 누른 축 하나만 쓴다.
        /// input(화면 기준)을 사용하며, 단위 축 벡터 또는 누르지 않았으면 0 벡터를 반환한다.
        /// </summary>
        private static Vector2 InputAxis(Vector2 input)
        {
            if (input.sqrMagnitude < 0.25f) return Vector2.zero;
            return Mathf.Abs(input.x) >= Mathf.Abs(input.y) ? new Vector2(Mathf.Sign(input.x), 0f) : new Vector2(0f, Mathf.Sign(input.y));
        }

        /// <summary>
        /// 원 기준으로 누른 축을 걸음 방향으로 바꾼다. 위 = 바깥쪽, 아래 = 안쪽(동공 쪽), 왼쪽 = 반시계, 오른쪽 = 시계다.
        /// axis를 사용하며, 걸음 방향을 반환한다.
        /// </summary>
        private static GridStep RingDirection(Vector2 axis)
        {
            if (axis.y > 0f) return GridStep.Out;
            if (axis.y < 0f) return GridStep.In;
            return axis.x < 0f ? GridStep.Ccw : GridStep.Cw;
        }

        /// <summary>
        /// 월드(화면) 좌표 기준으로 한 칸 간다. 지금 칸에서 옆 칸 한가운데로 가는 방향이 누른 방향과 가장 가까운 칸부터 해 보고,
        /// 막혔으면 이동 설정의 비껴 가기 기준 이상으로 비슷한 다음 칸으로 비껴 간다. 모두 막히면 가장 가까운 쪽 벽에 막힌 것으로 알린다.
        /// axis(화면 기준), 지금 칸, 미로 회전을 사용하며, 걸음 상태와 막혔을 때의 표시를 바꾼다.
        /// </summary>
        private void StepTowardScreen(Vector2 axis)
        {
            Vector2 m = _host.ScreenToMaze(axis);
            int ring = Cursor.Ring;
            int s = Cursor.Sector;
            Vector2 here = Maze.CellLocal(ring, s);
            GridStep best = GridStep.None;
            GridStep second = GridStep.None;
            float bestDot = -2f;
            float secondDot = -2f;
            foreach (GridStep dir in new[] { GridStep.In, GridStep.Out, GridStep.Ccw, GridStep.Cw })
            {
                if (dir == GridStep.Out && ring == 0) continue;
                float dot = Vector2.Dot(m, (NeighborCenter(ring, s, dir) - here).normalized);
                if (dot > bestDot) { second = best; secondDot = bestDot; best = dir; bestDot = dot; }
                else if (dot > secondDot) { second = dir; secondDot = dot; }
            }
            if (bestDot <= 0f) return;
            if (TryStep(best, false)) return;
            if (secondDot >= Grid.SlideMinDot && TryStep(second, false)) return;
            TryStep(best, true);
        }

        /// <summary>
        /// 옆 칸 한가운데의 미로 기준 좌표를 계산한다. 동공 바로 바깥 고리에서 안쪽은 동공 한가운데다.
        /// ring, s, dir을 사용하며, 미로 기준 좌표를 반환한다.
        /// </summary>
        private Vector2 NeighborCenter(int ring, int s, GridStep dir)
        {
            switch (dir)
            {
                case GridStep.In: return Maze.IsPupilRing(ring) ? Vector2.zero : (Vector2)Maze.CellLocal(ring + 1, s);
                case GridStep.Out: return Maze.CellLocal(ring - 1, s);
                case GridStep.Ccw: return Maze.CellLocal(ring, Maze.Mod(s + 1));
                default: return Maze.CellLocal(ring, Maze.Mod(s - 1));
            }
        }

        /// <summary>
        /// 지금 칸에서 dir 쪽 옆 칸으로 한 칸 걸음을 시작한다. 벽이나 잠긴 문에 막히면 가지 않고, report가 켜져 있으면 알리고 튕긴다.
        /// dir, report, 지금 칸, 미로의 벽과 문을 사용하며, 걸음의 출발·도착 위치와 진행을 바꾼다. 걸음을 시작했으면 true를 반환한다.
        /// </summary>
        private bool TryStep(GridStep dir, bool report)
        {
            int ring = Cursor.Ring;
            int s = Cursor.Sector;
            int toRing = ring;
            int toSector = s;
            bool open;
            MazeGate gate = null;
            MazeWall wall;
            _toAbyss = false;
            switch (dir)
            {
                case GridStep.In:
                    open = Maze.IsArcOpen(ring, s, out gate);
                    wall = Maze.ArcWallAt(ring, s);
                    if (Maze.IsPupilRing(ring)) _toAbyss = true;
                    else toRing = ring + 1;
                    break;
                case GridStep.Out:
                    // 가장 바깥 고리 밖으로는 나갈 수 없다.
                    if (ring == 0)
                    {
                        if (report) StartBounce(dir);
                        return false;
                    }
                    open = Maze.IsArcOpen(ring - 1, s, out gate);
                    wall = Maze.ArcWallAt(ring - 1, s);
                    toRing = ring - 1;
                    break;
                case GridStep.Ccw:
                    open = Maze.IsRadialOpen(ring, s);
                    wall = Maze.RadialWallAt(ring, s);
                    toSector = Maze.Mod(s + 1);
                    break;
                default:
                    open = Maze.IsRadialOpen(ring, Maze.Mod(s - 1));
                    wall = Maze.RadialWallAt(ring, Maze.Mod(s - 1));
                    toSector = Maze.Mod(s - 1);
                    break;
            }
            if (open && gate != null && !gate.CanPass(_host.Context.Person))
            {
                if (!report) return false;
                _host.OnStepBlockedByGate(gate);
                StartBounce(dir);
                return false;
            }
            if (!open)
            {
                if (!report) return false;
                // 막은 벽이 빛나고 시선은 벽에 부딪혔다 튕겨 나온다.
                _host.OnStepHitWall(wall);
                StartBounce(dir);
                return false;
            }

            _fromR = Cursor.Radius;
            _fromA = Cursor.Angle;
            _toR = _toAbyss ? 0f : Maze.RingMid(toRing);
            // 심연으로 들어갈 때는 각도를 그대로 두고 가운데로 곧장 간다.
            _deltaA = _toAbyss ? 0f : Mathf.DeltaAngle(_fromA, (toSector + 0.5f) * Maze.SectorDeg);
            _bounce = false;
            SetMoveDir();
            _landT = -1f;
            _stepT = 0f;
            return true;
        }

        /// <summary>
        /// 이번 걸음의 출발점에서 도착점으로 가는 방향을 미로 기준 단위 벡터로 정한다. 늘어남과 찌그러짐의 방향에 쓴다.
        /// 걸음의 출발·도착 반지름과 각도를 사용하며, 걸음 방향을 바꾼다.
        /// </summary>
        private void SetMoveDir()
        {
            Vector2 from = Shapes.Polar(_fromR, _fromA);
            Vector2 to = Shapes.Polar(_toR, _fromA + _deltaA);
            Vector2 d = to - from;
            if (d.sqrMagnitude > 1e-10f) _moveDir = d.normalized;
        }

        /// <summary>
        /// 막힌 쪽으로 살짝 밀렸다가 제자리로 돌아오는 튕김 걸음을 시작한다. 밀리는 거리는 칸 반 폭을 넘지 않아 칸을 벗어나지 않는다.
        /// dir(막힌 방향), 이동 설정의 튕김 거리, 지금 시선 위치를 사용하며, 걸음의 출발·도착 위치와 튕김, 진행을 바꾼다.
        /// </summary>
        private void StartBounce(GridStep dir)
        {
            float r = Cursor.Radius;
            float half = Maze.RingWidth * 0.45f;
            float distance = Mathf.Min(Grid.BumpDistance, half);
            _fromR = r;
            _fromA = Cursor.Angle;
            _toR = r;
            _deltaA = 0f;
            _toAbyss = false;
            switch (dir)
            {
                case GridStep.In: _toR = r - distance; break;
                case GridStep.Out: _toR = r + distance; break;
                case GridStep.Ccw: _deltaA = distance / Mathf.Max(0.2f, r) * Mathf.Rad2Deg; break;
                default: _deltaA = -distance / Mathf.Max(0.2f, r) * Mathf.Rad2Deg; break;
            }
            _bounce = true;
            SetMoveDir();
            _landT = -1f;
            _stepT = 0f;
        }
    }
}

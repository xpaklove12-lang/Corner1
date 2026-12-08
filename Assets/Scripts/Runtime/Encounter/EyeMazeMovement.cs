using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 만남 화면에서 시선(플레이어)이 미로 안을 움직이는 것을 맡는다.
    /// 자유 이동과 칸 단위 이동, 벽과 문에 막히는 판정, 벽에 부딪혔을 때의 밀려남과 초점 요동, 시선 색을 다룬다.
    /// </summary>
    public class EyeMazeMovement : MonoBehaviour, IGridStepHost
    {
        // 만남 상태. 디렉터가 Bind로 넘긴다.
        private IGazeContext _context;

        [Header("이동")]
        [Tooltip("초당 이동 거리")]
        [SerializeField] private float _moveSpeed = 1.6f;
        [Tooltip("클수록 즉각적으로 출발/정지")]
        [SerializeField] private float _acceleration = 10f;
        [Tooltip("벽과의 최소 간격")]
        [SerializeField] private float _wallMargin = 0.07f;
        [Tooltip("에디트 모드에서 버튼 한 번에 움직이는 거리")]
        [SerializeField] private float _editNudge = 0.2f;
        [Tooltip("켜면 통로 입구를 살짝 빗나가도 입구 쪽으로 비켜 들어가고, 벽에 비스듬히 밀면 벽을 따라 제 속도로 미끄러진다")]
        [SerializeField] private bool _cornerAssist;
        [Tooltip("입구 쪽으로 비켜 주는 거리. 시선이 칸 경계에서 이만큼 안에 있으면 옆 칸의 열린 입구로 비켜 간다")]
        [SerializeField, Min(0f)] private float _cornerAssistDistance = 0.12f;
        [Tooltip("벽을 따라 미끄러질 때, 입력 중 벽을 따라가는 성분이 이 비율 이상이면 제 속도로 미끄러진다")]
        [SerializeField, Range(0f, 1f)] private float _slideMinRatio = 0.2f;
        [Tooltip("칸 단위 이동 설정")]
        [SerializeField] private GridMoveSettings _grid = new GridMoveSettings();

        [Header("벽 부딪힘")]
        [Tooltip("켜면 벽이나 잠긴 문에 세게 부딪혔을 때 밀려남, 지지직 연출, 번쩍임이 일어난다. 끄면 기존처럼 멈추거나 미끄러지기만 한다")]
        [SerializeField] private bool _bumpEnabled;
        [Tooltip("반응하는 최소 벽 쪽 속도 (초당 거리). 이보다 느리게 닿거나 벽을 따라 미끄러지면 반응하지 않는다")]
        [SerializeField] private float _bumpMinSpeed = 0.8f;
        [Tooltip("벽에서 밀려나는 거리. 통로 폭(약 0.21)의 절반 이하를 권장한다")]
        [SerializeField] private float _knockbackDistance = 0.09f;
        [Tooltip("밀려나는 데 걸리는 시간(초). 이 동안 이동 입력을 받지 않는다")]
        [SerializeField] private float _knockbackSeconds = 0.18f;
        [Tooltip("한 번 부딪힌 뒤 다시 부딪힘으로 치기까지 기다리는 시간(초)")]
        [SerializeField] private float _bumpCooldown = 0.45f;
        [Tooltip("부딪혔을 때 미로가 지지직 흐려지는 시간(초)")]
        [SerializeField] private float _glitchSeconds = 0.3f;
        [Tooltip("미로 초점이 가장 크게 떨어지는 양. 0이면 지지직 연출이 없다")]
        [SerializeField, Range(0f, 1f)] private float _glitchStrength = 0.6f;
        [Tooltip("초당 초점이 튀는 횟수")]
        [SerializeField] private float _glitchRate = 20f;

        [Header("시선 색")]
        [SerializeField] private float _bumpFlash;
        [Tooltip("시선(플레이어) 색. 흑백 화면에서 눈에 띄도록 붉은색")]
        [SerializeField] private Color _cursorColor = new Color(1f, 0.25f, 0.25f, 1f);
        [Tooltip("벽에 부딪혔을 때 번쩍이는 색")]
        [SerializeField] private Color _bumpColor = Color.white;

        private Vector2 _velocity;
        // 이번 이동에서 막힌 축과 방향(+1 바깥쪽/반시계, -1 안쪽/시계, 0 막히지 않음)
        private int _hitRadial;
        private int _hitTangent;
        // 밀려나는 방향(x 바깥쪽, y 반시계), 경과 시간(음수면 밀려나지 않는 중), 남은 대기 시간
        private Vector2 _knockbackDir;
        private float _knockbackT = -1f;
        private float _bumpCooldownT;
        // 부딪혔을 때의 미로 초점 요동과 칸 단위 걸음
        private readonly MazeFocusGlitch _glitch = new MazeFocusGlitch();
        private GridStepper _stepper;

        /// <summary>벽에 부딪혀 밀려나는 중인지</summary>
        public bool IsKnockedBack => _knockbackT >= 0f;

        private GridMoveSettings Grid => _grid;
        private GridStepper Stepper => _stepper ??= new GridStepper(this);
        /// <summary>켜면 이동 입력을 받지 않고 바깥의 자동 걷기가 시선을 옮긴다. 심연에서는 입력을 받는다.</summary>
        public bool ExternalDrive { get; set; }
        /// <summary>시선이 움직였을 때</summary>
        public event Action Moved;
        /// <summary>지나갈 수 없는 잠긴 문에 막혔을 때. 막은 문을 넘긴다</summary>
        public event Action<MazeGate> GateBlocked;
        /// <summary>미로의 가장 안쪽을 지나 동공(심연)에 들어섰을 때</summary>
        public event Action EnteredAbyss;
        /// <summary>깊이 옵션을 켠 미로에서 다음 깊이가 있는 동공에 닿았다</summary>
        public event Action EnteredPupil;
        /// <summary>동공 한가운데의 가장 반짝이는 파편에 닿았을 때</summary>
        public event Action CoreTouched;
        private IrisMaze Maze => _context.Maze;
        private GazeCursor Cursor => _context.Cursor;
        private bool Gazing => _context.Gazing;

        // 칸 단위 걸음이 묻고 알리는 것
        IGazeContext IGridStepHost.Context => _context;
        GridMoveSettings IGridStepHost.Settings => _grid;

        /// <summary>
        /// 칸 단위 걸음이 누른 방향을 미로 기준으로 바꿀 때 쓴다.
        /// screen을 사용하며, 미로 기준 벡터를 반환한다.
        /// </summary>
        Vector2 IGridStepHost.ScreenToMaze(Vector2 screen) => ScreenToMaze(screen);

        /// <summary>
        /// 칸 단위 걸음으로 시선이 움직였다고 알린다.
        /// 입력값은 없으며, Moved를 알린다.
        /// </summary>
        void IGridStepHost.OnStepMoved() => Moved?.Invoke();

        /// <summary>
        /// 칸 단위 걸음이 잠긴 문에 막혔다고 알린다.
        /// gate를 사용하며, GateBlocked를 알린다.
        /// </summary>
        void IGridStepHost.OnStepBlockedByGate(MazeGate gate) => GateBlocked?.Invoke(gate);

        /// <summary>
        /// 칸 단위 걸음이 동공 한가운데에 닿으면 심연에 들어섰다고 알리고, 가운데에 도착했으므로 파편 닿음 판정을 바로 한다.
        /// 다음 깊이가 있는 동공이면 심연 대신 EnteredPupil만 알린다.
        /// 입력값은 없으며, EnteredAbyss나 EnteredPupil을 알리고 시선 위치와 파편 닿음을 바꾼다.
        /// </summary>
        void IGridStepHost.OnStepEnteredAbyss()
        {
            if (Maze.HasDeeperDepth) { EnteredPupil?.Invoke(); return; }
            EnteredAbyss?.Invoke();
            MoveInAbyss(Vector2.zero);
        }

        /// <summary>
        /// 칸 단위 걸음이 벽에 막히면 숨은 상처를 드러내고 막은 벽을 빛내며 시선을 번쩍인다.
        /// wall(없을 수 있음)과 이동 설정의 벽 빛남 값을 사용하며, 벽 빛남과 _bumpFlash를 바꾼다.
        /// </summary>
        void IGridStepHost.OnStepHitWall(MazeWall wall)
        {
            TouchScar(wall);
            if (wall != null) wall.Glow(Grid.WallGlowColor, Grid.WallGlowSeconds);
            _bumpFlash = Mathf.Max(_bumpFlash, 0.3f);
        }

        /// <summary>
        /// 이 컴포넌트가 읽을 만남 상태를 정한다. 디렉터가 켜질 때 부른다.
        /// context를 사용하며, _context를 바꾼다.
        /// </summary>
        public void Bind(IGazeContext context) => _context = context;

        /// <summary>
        /// 속도를 0으로 두어 시선을 바로 멈춘다. 걸음과 밀려남은 그대로 둔다.
        /// 입력값은 없으며, _velocity를 바꾼다.
        /// </summary>
        public void Halt()
        {
            _velocity = Vector2.zero;
        }

        /// <summary>
        /// 속도와 칸 단위 걸음, 착지 찌그러짐을 멈춘다. 들여다보기를 켜고 끌 때와 처음부터 다시 할 때 부른다.
        /// 입력값은 없으며, _velocity와 칸 단위 걸음 상태를 바꾼다.
        /// </summary>
        public void ResetSteps()
        {
            _velocity = Vector2.zero;
            Stepper.Stop();
        }

        /// <summary>
        /// 시선을 적어도 amount만큼 번쩍이게 한다.
        /// amount를 사용하며, _bumpFlash를 바꾼다.
        /// </summary>
        public void Flash(float amount)
        {
            _bumpFlash = Mathf.Max(_bumpFlash, amount);
        }

        /// <summary>
        /// 번쩍임 정도에 맞춰 시선 색을 정한다. playing이 꺼져 있으면(에디트 모드) 번쩍임을 지운다.
        /// playing, _cursorColor, _bumpColor, _bumpFlash를 사용하며, 시선 색과 _bumpFlash를 바꾼다.
        /// </summary>
        public void ApplyCursorColor(bool playing)
        {
            if (Cursor != null)
            {
                Color c = Color.Lerp(_cursorColor, _bumpColor, _bumpFlash);
                if (Cursor.Color != c) Cursor.Color = c;
            }
            if (!playing && _bumpFlash != 0f) _bumpFlash = 0f;
        }

        /// <summary>
        /// 시선의 번쩍임을 dt만큼 줄인다.
        /// dt를 사용하며, _bumpFlash를 바꾼다.
        /// </summary>
        public void TickFlash(float dt)
        {
            _bumpFlash = Mathf.MoveTowards(_bumpFlash, 0f, dt * 3f);
        }

        /// <summary>
        /// 벽에 부딪힌 뒤 밀려남, 대기 시간, 초점 요동을 한 프레임 진행한다.
        /// dt를 사용하며, 밀려남과 초점 요동 상태, 시선 위치, 미로 초점을 바꾼다.
        /// </summary>
        public void Tick(float dt)
        {
            TickKnockback(dt);
            _glitch.Tick(Maze, dt, _glitchSeconds, _glitchStrength, _glitchRate);
        }

        /// <summary>
        /// 입력 방향(화면 기준, -1~1)으로 가속/감속하며 시선을 움직인다.
        /// input, dt를 사용하며, _velocity와 시선 위치를 바꾼다.
        /// </summary>
        public void Steer(Vector2 input, float dt)
        {
            // 들여다보는 중이 아니거나 깜빡임, 문 연출, 대화 칸의 글, 열쇠 끼우기 중이면 이동 입력을 받지 않는다.
            if (_context.SteerBlocked) { _velocity = Vector2.zero; return; }
            if (ExternalDrive && !_context.InAbyss) { _velocity = Vector2.zero; return; }
            // 밀려나는 동안에는 이동 입력을 받지 않는다.
            if (_knockbackT >= 0f) { _velocity = Vector2.zero; return; }
            // 칸 단위 이동은 미로 안에서만 쓰고, 심연에서는 아래의 자유 이동을 쓴다.
            if (Grid.Enabled && !_context.InAbyss) { _velocity = Vector2.zero; Stepper.Steer(input, dt); return; }
            Vector2 target = Vector2.ClampMagnitude(input, 1f) * _moveSpeed;
            _velocity = Vector2.MoveTowards(_velocity, target, _acceleration * _moveSpeed * dt);
            if (_velocity.sqrMagnitude <= 1e-8f) return;

            // 화면 기준 이동량을 미로 기준으로 변환
            Vector2 mazeVelocity = ScreenToMaze(_velocity);
            _hitRadial = 0;
            _hitTangent = 0;
            MoveBy(mazeVelocity * dt);
            TryStartBump(mazeVelocity);
        }

        /// <summary>
        /// 이번 이동에서 막힌 축의 벽 쪽 속도가 충분하면 부딪힘을 시작한다. 막힌 축의 반대 방향을 밀려나는 방향으로 정한다.
        /// mazeVelocity(미로 기준 속도), _hitRadial, _hitTangent를 사용하며, _knockbackDir, _knockbackT, _bumpCooldownT, _velocity를 바꾼다.
        /// 부딪히면 _bumpFlash도 올린다. _bumpEnabled가 꺼져 있으면 아무것도 하지 않는다.
        /// </summary>
        private void TryStartBump(Vector2 mazeVelocity)
        {
            if (!_bumpEnabled) return;
            // 파편을 읽기 시작한 프레임에는 밀려남을 시작하지 않는다.
            if (!Gazing || _context.InAbyss || _context.IsReading) return;
            if (_bumpCooldownT > 0f || _knockbackT >= 0f) return;
            if (_hitRadial == 0 && _hitTangent == 0) return;

            float rad = Cursor.Angle * Mathf.Deg2Rad;
            var radialU = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            var tangentU = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad));
            Vector2 dir = Vector2.zero;

            // 벽을 따라 미끄러지거나 살짝 닿은 축은 거르고, 세게 막힌 축만 반대로 밀어낸다.
            if (_hitRadial != 0 && Mathf.Abs(Vector2.Dot(mazeVelocity, radialU)) >= _bumpMinSpeed) dir.x = -_hitRadial;
            if (_hitTangent != 0 && Mathf.Abs(Vector2.Dot(mazeVelocity, tangentU)) >= _bumpMinSpeed) dir.y = -_hitTangent;
            if (dir == Vector2.zero) return;

            _knockbackDir = dir.normalized;
            _knockbackT = 0f;
            _bumpCooldownT = _bumpCooldown;
            _velocity = Vector2.zero;

            // 일반 벽도 잠긴 문과 같이 시선을 번쩍이게 한다. 잠긴 문 문구는 GateBlocked가 이미 띄웠다.
            _bumpFlash = Mathf.Max(_bumpFlash, 0.6f);
            _glitch.Start(Maze, _glitchSeconds);
        }

        /// <summary>
        /// 밀려남을 즉시 멈추고 초점 요동을 끝낸다. 시선 거두기, 엔딩, 리셋, 깜빡임, 파편 읽기가 시작될 때 부른다.
        /// 입력값은 없으며, _knockbackT와 미로 초점을 바꾼다.
        /// </summary>
        public void StopBump()
        {
            _knockbackT = -1f;
            _glitch.Stop(Maze);
        }

        /// <summary>
        /// 대기 시간을 줄이고, 밀려나는 중이면 감속 곡선으로 이번 프레임 몫만큼 시선을 옮긴다.
        /// dt, _knockbackDistance, _knockbackSeconds를 사용하며, _bumpCooldownT, _knockbackT와 시선 위치를 바꾼다.
        /// </summary>
        private void TickKnockback(float dt)
        {
            if (_bumpCooldownT > 0f) _bumpCooldownT -= dt;
            if (_knockbackT < 0f) return;
            if (!Gazing || _context.InAbyss || Maze == null || Cursor == null) { _knockbackT = -1f; return; }

            // 처음엔 빠르고 끝은 느리게 밀리도록 ease-out 곡선의 증가분만큼 옮긴다.
            float duration = Mathf.Max(0.01f, _knockbackSeconds);
            float prev = 1f - (1f - _knockbackT / duration) * (1f - _knockbackT / duration);
            _knockbackT = Mathf.Min(_knockbackT + dt, duration);
            float next = 1f - (1f - _knockbackT / duration) * (1f - _knockbackT / duration);
            MoveKnockback(_knockbackDir * (_knockbackDistance * (next - prev)));
            if (_knockbackT >= duration) _knockbackT = -1f;
        }

        /// <summary>
        /// 밀려나는 이동량을 적용한다. 안쪽/바깥쪽은 지금 고리 띠 안으로 제한하고, 둘레 방향은 칸막이 벽 판정을 거친다.
        /// delta(x 바깥쪽, y 반시계 거리)를 사용하며, 시선의 반지름과 각도를 바꾼다.
        /// </summary>
        private void MoveKnockback(Vector2 delta)
        {
            float r = Cursor.Radius;
            float a = Cursor.Angle;

            // 고리 띠를 벗어나지 않으므로 원호를 넘거나 심연에 들어가지 않는다.
            int ring = Maze.RingAt(r);
            r = Mathf.Clamp(r + delta.x, Maze.RingInner(ring) + _wallMargin, Maze.RingOuter(ring) - _wallMargin);
            if (Mathf.Abs(delta.y) > 1e-6f) ResolveAngular(ref r, ref a, delta.y);

            Cursor.Radius = r;
            Cursor.Angle = Mathf.Repeat(a, 360f);
            Moved?.Invoke();
        }

        /// <summary>
        /// 들여다보는 중의 시선을 벽 판정 없이 칸 한가운데로 옮기고, 속도와 밀려남을 멈춘 뒤 시선을 번쩍인다.
        /// ring, sector(미로 기준)를 사용하며, 시선 위치, _velocity, _bumpFlash를 바꾼다. 들여다보는 중이 아니면 아무것도 하지 않는다.
        /// </summary>
        public void WarpGaze(int ring, int sector)
        {
            if (!Gazing || _context.InAbyss || Maze == null || Cursor == null) return;
            StopBump();
            _velocity = Vector2.zero;
            Stepper.Stop();
            Cursor.Stretch = Vector2.zero;
            Cursor.SnapTo(ring, sector);
            _bumpFlash = 1f;
            _glitch.Start(Maze, _glitchSeconds);
        }

        /// <summary>
        /// 시선을 벽 판정 없이 주어진 자리에 놓고 움직였다고 알린다. 자동 걷기가 쓴다.
        /// radius, angle을 사용하며, 시선 위치를 바꾸고 Moved를 알린다.
        /// </summary>
        public void Place(float radius, float angle)
        {
            Cursor.Radius = radius;
            Cursor.Angle = Mathf.Repeat(angle, 360f);
            Moved?.Invoke();
        }

        /// <summary>
        /// 에디트 모드 버튼용으로 화면 방향으로 editNudge만큼 움직인다.
        /// dir을 사용하며, 시선 위치를 바꾼다.
        /// </summary>
        public void Nudge(Vector2 dir)
        {
            if (!Gazing) return;
            // 화면 기준 이동량을 미로 기준으로 변환
            MoveBy(ScreenToMaze(dir.normalized * _editNudge));
        }

        /// <summary>
        /// 미로 기준 이동량만큼 시선을 옮긴다. 벽에 막히면 그 축만 막고 나머지 축으로 미끄러진다.
        /// delta를 사용하며, 시선의 반지름과 각도를 바꾼다.
        /// </summary>
        public void MoveBy(Vector2 delta)
        {
            if (Maze == null || Cursor == null) return;
            int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 0.04f));
            Vector2 step = delta / steps;
            for (int i = 0; i < steps && Gazing; i++)
            {
                float r = Cursor.Radius;
                float a = Cursor.Angle;
                if (_context.InAbyss) { MoveInAbyss(step); continue; }
                float rad = a * Mathf.Deg2Rad;
                var radialU = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                var tangentU = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad));
                float dr = Vector2.Dot(step, radialU);
                float dTan = Vector2.Dot(step, tangentU);
                float len = step.magnitude;
                // 이번 걸음에서 막힌 축만 따로 보고, 끝나면 이번 이동 전체의 기록에 합친다.
                int hitRadialBefore = _hitRadial;
                int hitTangentBefore = _hitTangent;
                _hitRadial = 0;
                _hitTangent = 0;

                // 통로 모서리에서 두 보정이 서로를 지우지 않도록 이번 걸음에서 더 큰 쪽 이동을 살린다.
                bool radialLead = Mathf.Abs(dr) >= Mathf.Abs(dTan);
                if (Mathf.Abs(dr) > 1e-6f) ResolveRadial(ref r, ref a, dr, radialLead ? 0f : dTan);
                if (!Gazing) return;
                bool radialBlocked = _hitRadial != 0;
                if (_cornerAssist && radialBlocked && !_context.InAbyss)
                {
                    // 주로 안쪽/바깥쪽으로 가려던 걸음이면 옆 칸 입구로 비켜 가고, 아니면 벽을 따라 제 속도로 미끄러진다.
                    bool rounded = Mathf.Abs(dr) > Mathf.Abs(dTan) && TryRoundCorner(r, ref a, dr, len);
                    if (!rounded && Mathf.Abs(dTan) >= _slideMinRatio * len) dTan = Mathf.Sign(dTan) * len;
                }
                // 안쪽/바깥쪽 이동이 더 큰 걸음이면 통로를 지나는 중인지 알 수 있게 그 이동량을 함께 넘긴다.
                if (!_context.InAbyss && Mathf.Abs(dTan) > 1e-6f) ResolveAngular(ref r, ref a, dTan, radialLead ? dr : 0f);
                // 둘레로 막혔으면 남은 걸음을 안쪽/바깥쪽 이동에 돌려 벽을 따라 제 속도로 미끄러진다.
                if (_cornerAssist && _hitTangent != 0 && !radialBlocked && !_context.InAbyss && Mathf.Abs(dr) >= _slideMinRatio * len)
                {
                    ResolveRadial(ref r, ref a, Mathf.Sign(dr) * (len - Mathf.Abs(dr)));
                    if (!Gazing) return;
                }

                if (_hitRadial == 0) _hitRadial = hitRadialBefore;
                if (_hitTangent == 0) _hitTangent = hitTangentBefore;
                Cursor.Radius = r;
                Cursor.Angle = Mathf.Repeat(a, 360f);
            }
            Moved?.Invoke();
        }

        /// <summary>
        /// 안쪽/바깥쪽 이동을 벽과 문에 맞춰 보정한다.
        /// r, a(참조), dr, sideStep(옆 이동이 더 큰 걸음의 반시계 이동량, 아니면 0)을 사용하며, 보정된 반지름과 각도를 r, a에 쓴다. 가장 안쪽을 지나면 심연에 들어간다.
        /// 벽이나 잠긴 문에 막히면 막힌 방향을 _hitRadial에 기록한다.
        /// </summary>
        private void ResolveRadial(ref float r, ref float a, float dr, float sideStep = 0f)
        {
            int ring = Maze.RingAt(r);
            int s = Maze.SectorAt(a);
            float m = _wallMargin;
            float outerB = Maze.RingOuter(ring);
            float innerB = Maze.RingInner(ring);
            float target = r + dr;

            if (dr > 0f)
            {
                // 바깥쪽으로 움직인다.
                if (target <= outerB - m) { r = target; return; }
                if (ring > 0 && CanCrossArc(ring - 1, s, ring - 1, r, ref a, sideStep)) { r = target; return; }
                // 막혀도 그 자리에 서지 않고 벽 앞 한계까지 다가간다.
                r = Mathf.Min(target, outerB - m);
                // 바깥쪽으로 가다 막혔음을 기록하고, 막은 벽이 숨은 상처면 드러낸다.
                _hitRadial = 1;
                if (ring > 0) TouchScar(Maze.ArcWallAt(ring - 1, s));
            }
            else
            {
                // 안쪽으로 움직인다.
                if (target >= innerB + m) { r = target; return; }
                if (CanCrossArc(ring, s, ring + 1, r, ref a, sideStep))
                {
                    r = target;
                    if (Maze.IsPupilRing(ring) && r < innerB)
                    {
                        if (Maze.HasDeeperDepth) EnteredPupil?.Invoke();
                        else EnteredAbyss?.Invoke();
                    }
                    return;
                }
                // 막혀도 그 자리에 서지 않고 벽 앞 한계까지 다가간다.
                r = Mathf.Max(target, innerB + m);
                // 안쪽으로 가다 막혔음을 기록하고, 막은 벽이 숨은 상처면 드러낸다.
                _hitRadial = -1;
                TouchScar(Maze.ArcWallAt(ring, s));
            }
        }

        /// <summary>
        /// 둘레 방향 이동을 칸막이 벽에 맞춰 보정한다.
        /// r, a(참조), dTan, dr(이번 걸음의 바깥쪽 이동량, 밀려날 때는 0)을 사용하며, 보정된 반지름과 각도를 r, a에 쓴다.
        /// 칸막이 벽에 막히면 막힌 방향을 _hitTangent에 기록한다.
        /// </summary>
        private void ResolveAngular(ref float r, ref float a, float dTan, float dr = 0f)
        {
            int ring = Maze.RingAt(r);
            int s = Maze.SectorAt(a);
            float d = Maze.SectorDeg;
            float m = _wallMargin;
            float rr = Mathf.Max(0.2f, r);
            float dDeg = dTan / rr * Mathf.Rad2Deg;
            float mDeg = m / rr * Mathf.Rad2Deg;
            float local = Mathf.Repeat(a, 360f) - s * d;
            float target = local + dDeg;

            if (dDeg > 0f)
            {
                // 반시계 방향으로 움직인다.
                if (target <= d - mDeg) { a += dDeg; return; }
                // 열린 칸막이를 넘을 때 통로 안이면 옆 칸 통로와 이동 방향에 맞춰 넘는다.
                if (Maze.IsRadialOpen(ring, s)) { CrossBoundary(ref r, ref a, ring, s, local, Maze.Mod(s + 1), s, dDeg, dr, d - mDeg); return; }
                a = s * d + Mathf.Max(local, d - mDeg);
                // 반시계 방향으로 가다 막혔음을 기록하고, 막은 벽이 숨은 상처면 드러낸다.
                _hitTangent = 1;
                TouchScar(Maze.RadialWallAt(ring, s));
            }
            else
            {
                // 시계 방향으로 움직인다.
                if (target >= mDeg) { a += dDeg; return; }
                // 열린 칸막이를 넘을 때 통로 안이면 옆 칸 통로와 이동 방향에 맞춰 넘는다.
                if (Maze.IsRadialOpen(ring, Maze.Mod(s - 1))) { CrossBoundary(ref r, ref a, ring, s, local, Maze.Mod(s - 1), Maze.Mod(s - 1), dDeg, dr, mDeg); return; }
                a = s * d + Mathf.Min(local, mDeg);
                // 시계 방향으로 가다 막혔음을 기록하고, 막은 벽이 숨은 상처면 드러낸다.
                _hitTangent = -1;
                TouchScar(Maze.RadialWallAt(ring, Maze.Mod(s - 1)));
            }
        }

        /// <summary>
        /// 시선을 막은 벽이 아직 찾지 못한 숨은 상처면 금이 번지듯 드러내고 시선을 번쩍인다. Play 중에만 한다.
        /// wall을 사용하며, 미로의 찾아낸 상처 기록과 _bumpFlash를 바꾼다.
        /// </summary>
        private void TouchScar(MazeWall wall)
        {
            if (!Application.isPlaying || wall == null) return;
            if (Maze.Discover(wall)) _bumpFlash = Mathf.Max(_bumpFlash, 0.5f);
        }

        /// <summary>
        /// 원호 통로를 지날 수 있는지 판단한다. 통로 가장자리에 걸쳐 있고 그쪽 모서리에 걸릴 벽 끝이 있으면 살짝 가운데로 끌어당긴다.
        /// 옆 이동이 더 큰 걸음인데 당기는 쪽이 그 반대면 넘지 않는다.
        /// arcRing, sector, toRing(넘어갈 고리), r, a(참조), sideStep(옆 이동이 더 큰 걸음의 반시계 이동량, 아니면 0)을 사용하며, 지날 수 있으면 true를 반환하고 a를 보정한다.
        /// </summary>
        private bool CanCrossArc(int arcRing, int sector, int toRing, float r, ref float a, float sideStep = 0f)
        {
            if (!Maze.IsArcOpen(arcRing, sector, out MazeGate gate)) return false;
            if (gate != null && !gate.CanPass(_context.Person)) { GateBlocked?.Invoke(gate); return false; }

            float d = Maze.SectorDeg;
            float mDeg = _wallMargin / Mathf.Max(0.2f, r) * Mathf.Rad2Deg;
            float local = Mathf.Repeat(a, 360f) - sector * d;
            int fromRing = Maze.RingAt(r);
            // 옆 칸 통로와 두 고리의 칸막이까지 뚫린 모서리에서는 당기지 않아 옆으로 가던 걸음을 지우지 않는다.
            bool pullCcw = local < mDeg && !IsCornerOpen(arcRing, Maze.Mod(sector - 1), Maze.Mod(sector - 1), fromRing, toRing);
            bool pullCw = !pullCcw && local > d - mDeg && !IsCornerOpen(arcRing, Maze.Mod(sector + 1), sector, fromRing, toRing);
            // 옆으로 가는 걸음이 더 큰데 당기면 그 걸음이 지워지므로, 통로를 넘지 않고 띠 끝에서 옆으로 가게 한다.
            if ((pullCcw && sideStep < 0f) || (pullCw && sideStep > 0f)) return false;
            if (pullCcw) a += mDeg - local;
            else if (pullCw) a -= local - (d - mDeg);
            return true;
        }

        /// <summary>
        /// 열린 칸막이를 넘어 옆 칸으로 간다. 고리 띠 안이면 그대로 넘는다. 통로 안이면 모서리가 다 뚫렸을 때 그대로 넘고,
        /// 막혔으면 통로를 지나는 중에는 반지름을 두고 각도만 칸 경계 여유에서 멈추며, 아니면 반지름을 띠로 올린 뒤 넘는다.
        /// r, a(참조), ring, s, local(칸 안 각도), next(옆 칸), boundary(칸막이 자리), dDeg, dr(이번 걸음의 바깥쪽 이동량), holdLocal(멈출 칸 안 각도)을 사용하며, r, a를 바꾼다.
        /// </summary>
        private void CrossBoundary(ref float r, ref float a, int ring, int s, float local, int next, int boundary, float dDeg, float dr, float holdLocal)
        {
            bool inner = r < Maze.RingInner(ring) + _wallMargin;
            bool outer = r > Maze.RingOuter(ring) - _wallMargin;
            if (inner || outer)
            {
                int arcRing = inner ? ring : ring - 1;
                int beyond = inner ? ring + 1 : ring - 1;
                if (IsCornerOpen(arcRing, next, boundary, ring, beyond)) { a += dDeg; return; }
                // 띠로 되돌리면 통로를 지나던 걸음이 지워져 제자리에 서므로, 통로 쪽으로 가는 중이면 옆 이동만 멈춘다.
                if ((inner && dr < 0f) || (outer && dr > 0f))
                {
                    a = s * Maze.SectorDeg + (dDeg > 0f ? Mathf.Max(local, holdLocal) : Mathf.Min(local, holdLocal));
                    return;
                }
            }
            KeepInBand(ref r, ring);
            a += dDeg;
        }

        /// <summary>
        /// 원호와 칸막이가 만나는 모서리가 다 뚫려 시선이 걸릴 벽 끝이 없는지 판단한다. 지금 깊이 밖의 고리는 막힌 것으로 본다.
        /// arcRing, sideSector(옆 칸), boundary(칸막이 자리), ringA, ringB(칸막이를 볼 두 고리)를 사용하며, 다 뚫렸으면 true를 반환한다.
        /// </summary>
        private bool IsCornerOpen(int arcRing, int sideSector, int boundary, int ringA, int ringB)
        {
            if (ringB < Maze.DepthFirstRing || ringB > Maze.DepthLastRing) return false;
            if (!Maze.IsArcOpen(arcRing, sideSector, out MazeGate gate)) return false;
            if (gate != null && !gate.CanPass(_context.Person)) return false;
            return Maze.IsRadialOpen(ringA, boundary) && Maze.IsRadialOpen(ringB, boundary);
        }

        /// <summary>
        /// 안쪽/바깥쪽으로 가다 막혔을 때, 칸 경계 가까이에 옆 칸의 열린 입구가 있으면 그쪽으로 비켜 간다. 가까운 경계부터 본다.
        /// r, a(참조), dr(막힌 방향), len(이번 걸음 길이), _cornerAssistDistance를 사용하며, 비켜 갔으면 true를 반환하고 a를 바꾼다.
        /// </summary>
        private bool TryRoundCorner(float r, ref float a, float dr, float len)
        {
            int ring = Maze.RingAt(r);
            int arcRing = dr > 0f ? ring - 1 : ring;
            if (arcRing < 0) return false;
            int s = Maze.SectorAt(a);
            float d = Maze.SectorDeg;
            float rr = Mathf.Max(0.2f, r);
            float local = Mathf.Repeat(a, 360f) - s * d;
            float toNext = (d - local) * Mathf.Deg2Rad * rr;
            float toPrev = local * Mathf.Deg2Rad * rr;
            if (toNext <= toPrev)
                return TryRoundTo(ring, arcRing, s, 1, toNext, rr, len, ref a) || TryRoundTo(ring, arcRing, s, -1, toPrev, rr, len, ref a);
            return TryRoundTo(ring, arcRing, s, -1, toPrev, rr, len, ref a) || TryRoundTo(ring, arcRing, s, 1, toNext, rr, len, ref a);
        }

        /// <summary>
        /// 옆 칸(side +1 반시계, -1 시계)의 입구가 열려 있고 그 사이 칸막이도 열려 있으면, 이번 걸음 길이만큼 그쪽으로 비켜 간다.
        /// ring, arcRing, s, side, dist(경계까지 거리), rr, len을 사용하며, 비켜 갔으면 true를 반환하고 a를 바꾼다.
        /// </summary>
        private bool TryRoundTo(int ring, int arcRing, int s, int side, float dist, float rr, float len, ref float a)
        {
            if (dist > _cornerAssistDistance) return false;
            int next = Maze.Mod(s + side);
            if (!Maze.IsRadialOpen(ring, side > 0 ? s : next)) return false;
            if (!Maze.IsArcOpen(arcRing, next, out MazeGate gate)) return false;
            if (gate != null && !gate.CanPass(_context.Person)) return false;
            // 경계를 넘어 벽 간격만큼 들어갈 때까지만 옮긴다.
            float move = Mathf.Min(len, dist + _wallMargin);
            a += side * move / rr * Mathf.Rad2Deg;
            return true;
        }

        /// <summary>
        /// 반지름을 고리 안쪽 띠 범위로 맞춘다.
        /// r(참조), ring을 사용하며, r을 보정한다.
        /// </summary>
        private void KeepInBand(ref float r, int ring)
        {
            float m = _wallMargin;
            r = Mathf.Clamp(r, Maze.RingInner(ring) + m, Maze.RingOuter(ring) - m);
        }

        /// <summary>
        /// 화면 기준 벡터를 지금 미로 회전을 뺀 미로 기준 벡터로 바꾼다.
        /// screen과 미로 Transform의 회전을 사용하며, 변환된 벡터를 반환한다.
        /// </summary>
        private Vector2 ScreenToMaze(Vector2 screen)
        {
            // 씬 기본 회전까지 반영하도록 Transform 기준으로 변환
            return Maze != null ? Maze.transform.InverseTransformDirection(screen) : screen;
        }

        /// <summary>
        /// 심연 안에서 벽 없이 움직인다. 동공 밖으로는 못 나가고, 한가운데 파편에 닿으면 마음이 들린다.
        /// step을 사용하며, 시선 위치를 바꾸고 닿으면 TouchCore를 부른다.
        /// </summary>
        private void MoveInAbyss(Vector2 step)
        {
            Vector2 p = (Vector2)Shapes.Polar(Cursor.Radius, Cursor.Angle) + step;
            float limit = Mathf.Max(0.1f, Maze.InnerRadius - _wallMargin);
            if (p.magnitude > limit) p = p.normalized * limit;
            Cursor.Radius = p.magnitude;
            if (p.sqrMagnitude > 1e-8f) Cursor.Angle = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, 360f);
            float touch = _context.Core != null ? _context.Core.TouchRadius : 0.22f;
            if (Cursor.Radius <= touch) CoreTouched?.Invoke();
        }
    }
}

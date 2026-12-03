using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 만남 화면에서 시선(플레이어)이 미로 안을 움직이는 것을 맡는다.
    /// 자유 이동과 칸 단위 이동, 벽과 문에 막히는 판정, 벽에 부딪혔을 때의 밀려남과 초점 요동, 시선 색을 다룬다.
    /// </summary>
    public class EyeMazeMovement : MonoBehaviour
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
        [Tooltip("칸 단위 이동 설정. 폭발 미로처럼 다른 곳이 설정을 넘겨주면 그쪽 값을 쓴다")]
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

        // 칸 단위 이동의 한 걸음 방향
        private enum GridStep { None, In, Out, Ccw, Cw }

        private Vector2 _velocity;
        // 이번 이동에서 막힌 축과 방향(+1 바깥쪽/반시계, -1 안쪽/시계, 0 막히지 않음)
        private int _hitRadial;
        private int _hitTangent;
        // 밀려나는 방향(x 바깥쪽, y 반시계), 경과 시간(음수면 밀려나지 않는 중), 남은 대기 시간
        private Vector2 _knockbackDir;
        private float _knockbackT = -1f;
        private float _bumpCooldownT;
        // 초점 요동 중인지, 남은 시간, 요동 전 초점, 다음 무작위 값까지 남은 시간, 지금 무작위 값
        private bool _glitching;
        private float _glitchT;
        private float _glitchBaseFocus = 1f;
        private float _glitchSampleT;
        private float _glitchNoise;
        // 칸 단위 이동: 걸음 진행(음수면 멈춤), 출발과 도착 위치, 도착하면 심연에 들어가는지
        private float _gridStepT = -1f;
        private float _gridFromR;
        private float _gridFromA;
        private float _gridToR;
        private float _gridDeltaA;
        private bool _gridToAbyss;
        // 사각 미로의 걸음은 반지름과 각도 대신 미로 기준 좌표로 곧게 옮긴다.
        private bool _gridLinear;
        private Vector2 _gridFromP;
        private Vector2 _gridToP;
        // 이번 걸음이 누르고 있어 이어 가는 걸음인지, 막혀서 튕겼다 돌아오는 걸음인지
        private bool _gridChained;
        private bool _gridBounce;
        // 이번 걸음의 방향(미로 기준 단위 벡터)과 착지 찌그러짐 경과(음수면 없음)
        private Vector2 _gridMoveDir = Vector2.right;
        private float _gridLandT = -1f;
        // 누르고 있는 방향, 누른 시간, 새로 눌러 아직 한 칸 가지 않았는지
        private Vector2 _gridHeld;
        private float _gridHoldT;
        private bool _gridPressPending;

        /// <summary>
        /// 값이 있으면 Inspector의 칸 단위 이동 설정 대신 쓴다. 폭발 미로처럼 이동 방식을 함께 들고 다니는 쪽이 넘겨주고, 비우면 Inspector 값으로 돌아간다.
        /// </summary>
        public GridMoveSettings GridOverride { get; set; }
        /// <summary>
        /// 값이 있으면 칸 단위 이동이 원형 미로의 고리와 칸 대신 이 사각 미로의 칸과 벽으로 움직인다. 폭발 미로가 넘겨주고, 비우면 원형 미로로 돌아간다.
        /// </summary>
        public BoomSquareMaze SquareGrid { get; set; }
        /// <summary>벽에 부딪혀 밀려나는 중인지</summary>
        public bool IsKnockedBack => _knockbackT >= 0f;

        private GridMoveSettings Grid => GridOverride ?? _grid;
        /// <summary>시선이 움직였을 때</summary>
        public event Action Moved;
        /// <summary>지나갈 수 없는 잠긴 문에 막혔을 때. 막은 문을 넘긴다</summary>
        public event Action<MazeGate> GateBlocked;
        /// <summary>미로의 가장 안쪽을 지나 동공(심연)에 들어섰을 때</summary>
        public event Action EnteredAbyss;
        /// <summary>동공 한가운데의 가장 반짝이는 파편에 닿았을 때</summary>
        public event Action CoreTouched;
        /// <summary>대화 칸에 띄울 안내 글이 생겼을 때. 글을 넘긴다</summary>
        public event Action<string> MessageRaised;
        private IrisMaze Maze => _context.Maze;
        private GazeCursor Cursor => _context.Cursor;
        private bool Gazing => _context.Gazing;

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
        /// 입력값은 없으며, _velocity, _gridStepT, _gridLandT를 바꾼다.
        /// </summary>
        public void ResetSteps()
        {
            _velocity = Vector2.zero;
            _gridStepT = -1f;
            _gridLandT = -1f;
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
            TickGlitch(dt);
        }

        /// <summary>
        /// 입력 방향(화면 기준, -1~1)으로 가속/감속하며 시선을 움직인다.
        /// input, dt를 사용하며, _velocity와 시선 위치를 바꾼다.
        /// </summary>
        public void Steer(Vector2 input, float dt)
        {
            // 들여다보는 중이 아니거나 깜빡임, 문 연출, 대화 칸의 글, 열쇠 끼우기 중이면 이동 입력을 받지 않는다.
            if (_context.SteerBlocked) { _velocity = Vector2.zero; return; }
            // 밀려나는 동안에는 이동 입력을 받지 않는다.
            if (_knockbackT >= 0f) { _velocity = Vector2.zero; return; }
            // 칸 단위 이동은 미로 안에서만 쓰고, 심연에서는 아래의 자유 이동을 쓴다.
            if (Grid.Enabled && !_context.InAbyss) { _velocity = Vector2.zero; SteerGrid(input, dt); return; }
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
            StartGlitch();
        }

        /// <summary>
        /// 미로 초점 요동을 시작한다. 이미 요동 중이면 남은 시간만 다시 채우고 처음 기준값을 유지한다.
        /// _glitchSeconds와 지금 미로 초점을 사용하며, _glitching, _glitchT, _glitchBaseFocus, _glitchSampleT를 바꾼다.
        /// </summary>
        private void StartGlitch()
        {
            if (Maze == null || _glitchSeconds <= 0f) return;
            if (!_glitching) _glitchBaseFocus = Maze.Focus;
            _glitching = true;
            _glitchT = _glitchSeconds;
            _glitchSampleT = 0f;
        }

        /// <summary>
        /// 요동 중이면 남은 비율과 무작위 값으로 미로 초점을 낮추고, 시간이 끝나면 기준값으로 되돌린다.
        /// dt, _glitchStrength, _glitchRate, _glitchBaseFocus를 사용하며, 미로 초점과 요동 상태를 바꾼다.
        /// </summary>
        private void TickGlitch(float dt)
        {
            if (!_glitching) return;
            _glitchT -= dt;
            if (_glitchT <= 0f) { StopGlitch(); return; }

            // 정해진 간격마다 새 무작위 값을 뽑아 초점이 불규칙하게 튀게 한다.
            _glitchSampleT -= dt;
            if (_glitchSampleT <= 0f)
            {
                _glitchNoise = UnityEngine.Random.value;
                _glitchSampleT = 1f / Mathf.Max(1f, _glitchRate);
            }
            float remain = _glitchT / Mathf.Max(0.01f, _glitchSeconds);
            Maze.Focus = Mathf.Clamp01(_glitchBaseFocus - _glitchStrength * remain * _glitchNoise);
        }

        /// <summary>
        /// 초점 요동을 끝내고 미로 초점을 요동 전 기준값으로 되돌린다.
        /// _glitchBaseFocus를 사용하며, 미로 초점과 _glitching, _glitchT를 바꾼다.
        /// </summary>
        private void StopGlitch()
        {
            if (!_glitching) return;
            _glitching = false;
            _glitchT = 0f;
            if (Maze != null) Maze.Focus = _glitchBaseFocus;
        }

        /// <summary>
        /// 밀려남을 즉시 멈추고 초점 요동을 끝낸다. 시선 거두기, 엔딩, 리셋, 깜빡임, 파편 읽기가 시작될 때 부른다.
        /// 입력값은 없으며, _knockbackT와 미로 초점을 바꾼다.
        /// </summary>
        public void StopBump()
        {
            _knockbackT = -1f;
            StopGlitch();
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
        /// 칸 단위 이동을 한 프레임 처리한다. 진행 중인 걸음을 마저 하고, 새로 누른 방향은 바로, 누르고 있는 방향은 잠깐 뒤부터 이어서 한 칸씩 간다.
        /// input(화면 기준 방향), dt, 이동 설정의 이어 가기 시간을 사용하며, 누른 방향 기록과 걸음 상태, 시선 위치를 바꾼다.
        /// </summary>
        private void SteerGrid(Vector2 input, float dt)
        {
            // 누르고 있는지는 칸 방향이 아니라 누른 키(화면 축)로 판단한다. 화면 기준에서는 같은 키라도 칸마다 걸음 방향이 바뀐다.
            Vector2 axis = InputAxis(input);
            if (axis != _gridHeld)
            {
                _gridHeld = axis;
                _gridHoldT = 0f;
                _gridPressPending = axis != Vector2.zero;
            }
            else if (axis != Vector2.zero) _gridHoldT += dt;

            TickGridLanding(dt);
            if (_gridStepT >= 0f && !AdvanceGridStep(dt)) return;
            if (axis == Vector2.zero || !Gazing || _context.InAbyss) return;
            if (!_gridPressPending && _gridHoldT < Grid.RepeatDelay) return;
            // 누르고 있어 이어 가는 걸음은 따로 정한 시간을 쓴다.
            _gridChained = !_gridPressPending;
            _gridPressPending = false;
            if (SquareGrid != null) StepSquare(axis);
            else if (Grid.Control == GridControl.Ring) TryGridStep(RingDirection(axis), true);
            else StepTowardScreen(axis);
        }

        /// <summary>
        /// 진행 중인 한 칸 걸음을 dt만큼 옮긴다. 다 가면 걸음을 끝내고 착지 찌그러짐을 시작하며, 심연으로 가는 걸음이면 심연에 들어가 가운데 파편에 닿는다.
        /// 걷는 동안 시선이 움직이는 쪽으로 늘어나고, 튕기는 걸음은 막힌 쪽으로 살짝 갔다가 찌그러지며 돌아온다.
        /// dt, 이동 설정의 시간과 늘어남, 걸음의 출발·도착 위치와 종류를 사용하며, 시선 위치와 모양, 걸음 진행을 바꾸고, 걸음이 끝났으면 true를 반환한다.
        /// </summary>
        private bool AdvanceGridStep(float dt)
        {
            float seconds = Mathf.Max(0.01f, _gridBounce ? Grid.BumpSeconds : _gridChained ? Grid.ChainStepSeconds : Grid.StepSeconds);
            _gridStepT = Mathf.Min(1f, _gridStepT + dt / seconds);
            float t = GridEase(_gridStepT);
            if (_gridLinear) SetCursorLocal(Vector2.LerpUnclamped(_gridFromP, _gridToP, t));
            else
            {
                Cursor.Radius = Mathf.Max(0f, Mathf.Lerp(_gridFromR, _gridToR, t));
                Cursor.Angle = Mathf.Repeat(_gridFromA + _gridDeltaA * t, 360f);
            }
            // 걷는 동안은 가는 쪽으로 늘어나고, 벽에 튕길 때는 벽 쪽으로 납작해진다.
            float wave = Mathf.Sin(_gridStepT * Mathf.PI);
            Cursor.Stretch = _gridBounce ? Perp(_gridMoveDir) * (Grid.Stretch * wave) : _gridMoveDir * (Grid.Stretch * wave);
            Moved?.Invoke();
            if (_gridStepT < 1f) return false;
            _gridStepT = -1f;
            Cursor.Stretch = Vector2.zero;
            if (_gridBounce) { _gridBounce = false; return true; }
            // 칸에 내려앉는 순간 가는 방향과 수직으로 살짝 찌그러졌다 돌아온다.
            _gridLandT = 0f;
            if (_gridToAbyss && Gazing)
            {
                EnteredAbyss?.Invoke();
                // 가운데에 도착했으므로 파편 닿음 판정을 바로 한다.
                MoveInAbyss(Vector2.zero);
            }
            return true;
        }

        /// <summary>
        /// 착지 찌그러짐을 한 프레임 진행한다. 내려앉은 직후 가는 방향과 수직으로 납작해졌다가 원래 모양으로 돌아온다.
        /// dt, 이동 설정의 착지 찌그러짐 세기와 시간, 마지막 걸음 방향을 사용하며, _gridLandT와 시선 모양을 바꾼다.
        /// </summary>
        private void TickGridLanding(float dt)
        {
            if (_gridLandT < 0f || _gridStepT >= 0f) return;
            _gridLandT += dt;
            float k = 1f - _gridLandT / Mathf.Max(0.01f, Grid.LandSquashSeconds);
            if (k <= 0f)
            {
                _gridLandT = -1f;
                Cursor.Stretch = Vector2.zero;
                return;
            }
            Cursor.Stretch = Perp(_gridMoveDir) * (Grid.LandSquash * k * k);
        }

        /// <summary>
        /// 벡터를 90도 돌린다.
        /// v를 사용하며, 돌린 벡터를 반환한다.
        /// </summary>
        private static Vector2 Perp(Vector2 v) => new Vector2(-v.y, v.x);

        /// <summary>
        /// 걸음 진행(0~1)을 움직인 비율로 바꾼다. 튕김은 갔다가 돌아오고(끝에서 0), 심연으로 가는 걸음은 부드럽게 멈추며,
        /// 그 밖의 걸음은 빠르게 튀어 나가 칸 한가운데를 살짝 지나쳤다가 되돌아와 앉는다(ease-out-back).
        /// t, _gridBounce, _gridToAbyss, 이동 설정의 지나침 세기를 사용하며, 출발에서 도착까지 움직인 비율을 반환한다.
        /// </summary>
        private float GridEase(float t)
        {
            if (_gridBounce) return Mathf.Sin(t * Mathf.PI) * (1f - 0.35f * t);
            // 심연은 동공 한가운데로 들어가므로 지나치면 반대편으로 넘어간다. 지나침 없이 멈춘다.
            if (_gridToAbyss) return t * t * t * (t * (t * 6f - 15f) + 10f);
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
            Vector2 m = ScreenToMaze(axis);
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
            if (TryGridStep(best, false)) return;
            if (secondDot >= Grid.SlideMinDot && TryGridStep(second, false)) return;
            TryGridStep(best, true);
        }

        /// <summary>
        /// 옆 칸 한가운데의 미로 기준 좌표를 계산한다. 가장 안쪽 고리에서 안쪽은 동공 한가운데다.
        /// ring, s, dir을 사용하며, 미로 기준 좌표를 반환한다.
        /// </summary>
        private Vector2 NeighborCenter(int ring, int s, GridStep dir)
        {
            switch (dir)
            {
                case GridStep.In: return ring == Maze.Rings - 1 ? Vector2.zero : (Vector2)Maze.CellLocal(ring + 1, s);
                case GridStep.Out: return Maze.CellLocal(ring - 1, s);
                case GridStep.Ccw: return Maze.CellLocal(ring, Maze.Mod(s + 1));
                default: return Maze.CellLocal(ring, Maze.Mod(s - 1));
            }
        }

        /// <summary>
        /// 지금 칸에서 dir 쪽 옆 칸으로 한 칸 걸음을 시작한다. 벽이나 잠긴 문에 막히면 가지 않고, report가 켜져 있으면 시선을 번쩍여 알린다.
        /// dir, report, 지금 칸, 미로의 벽과 문을 사용하며, 걸음의 출발·도착 위치와 _gridStepT, 막혔을 때의 문구와 _bumpFlash를 바꾼다. 걸음을 시작했으면 true를 반환한다.
        /// </summary>
        private bool TryGridStep(GridStep dir, bool report)
        {
            int ring = Cursor.Ring;
            int s = Cursor.Sector;
            int toRing = ring;
            int toSector = s;
            bool open;
            MazeGate gate = null;
            MazeWall wall;
            _gridToAbyss = false;
            switch (dir)
            {
                case GridStep.In:
                    open = Maze.IsArcOpen(ring, s, out gate);
                    wall = Maze.ArcWallAt(ring, s);
                    if (ring == Maze.Rings - 1) _gridToAbyss = true;
                    else toRing = ring + 1;
                    break;
                case GridStep.Out:
                    // 가장 바깥 고리 밖으로는 나갈 수 없다.
                    if (ring == 0)
                    {
                        if (report) StartGridBounce(dir);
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
            if (open && gate != null && !gate.CanPass(_context.Person))
            {
                if (!report) return false;
                GateBlocked?.Invoke(gate);
                StartGridBounce(dir);
                return false;
            }
            if (!open)
            {
                if (!report) return false;
                TouchScar(wall);
                // 막은 벽이 빛나고 시선은 벽에 부딪혔다 튕겨 나온다.
                if (wall != null) wall.Glow(Grid.WallGlowColor, Grid.WallGlowSeconds);
                _bumpFlash = Mathf.Max(_bumpFlash, 0.3f);
                StartGridBounce(dir);
                return false;
            }

            _gridFromR = Cursor.Radius;
            _gridFromA = Cursor.Angle;
            _gridToR = _gridToAbyss ? 0f : Maze.RingMid(toRing);
            // 심연으로 들어갈 때는 각도를 그대로 두고 가운데로 곧장 간다.
            _gridDeltaA = _gridToAbyss ? 0f : Mathf.DeltaAngle(_gridFromA, (toSector + 0.5f) * Maze.SectorDeg);
            _gridLinear = false;
            _gridBounce = false;
            SetGridMoveDir();
            _gridLandT = -1f;
            _gridStepT = 0f;
            return true;
        }

        /// <summary>
        /// 이번 걸음의 출발점에서 도착점으로 가는 방향을 미로 기준 단위 벡터로 정한다. 늘어남과 찌그러짐의 방향에 쓴다.
        /// 걸음의 출발·도착 반지름과 각도를 사용하며, _gridMoveDir을 바꾼다.
        /// </summary>
        private void SetGridMoveDir()
        {
            if (_gridLinear)
            {
                Vector2 dp = _gridToP - _gridFromP;
                if (dp.sqrMagnitude > 1e-10f) _gridMoveDir = dp.normalized;
                return;
            }
            Vector2 from = Shapes.Polar(_gridFromR, _gridFromA);
            Vector2 to = Shapes.Polar(_gridToR, _gridFromA + _gridDeltaA);
            Vector2 d = to - from;
            if (d.sqrMagnitude > 1e-10f) _gridMoveDir = d.normalized;
        }

        /// <summary>
        /// 막힌 쪽으로 살짝 밀렸다가 제자리로 돌아오는 튕김 걸음을 시작한다. 밀리는 거리는 칸 반 폭을 넘지 않아 칸을 벗어나지 않는다.
        /// dir(막힌 방향), 이동 설정의 튕김 거리, 지금 시선 위치를 사용하며, 걸음의 출발·도착 위치와 _gridBounce, _gridStepT를 바꾼다.
        /// </summary>
        private void StartGridBounce(GridStep dir)
        {
            float r = Cursor.Radius;
            float half = Maze.RingWidth * 0.45f;
            float distance = Mathf.Min(Grid.BumpDistance, half);
            _gridFromR = r;
            _gridFromA = Cursor.Angle;
            _gridToR = r;
            _gridDeltaA = 0f;
            _gridToAbyss = false;
            _gridLinear = false;
            switch (dir)
            {
                case GridStep.In: _gridToR = r - distance; break;
                case GridStep.Out: _gridToR = r + distance; break;
                case GridStep.Ccw: _gridDeltaA = distance / Mathf.Max(0.2f, r) * Mathf.Rad2Deg; break;
                default: _gridDeltaA = -distance / Mathf.Max(0.2f, r) * Mathf.Rad2Deg; break;
            }
            _gridBounce = true;
            SetGridMoveDir();
            _gridLandT = -1f;
            _gridStepT = 0f;
        }

        /// <summary>
        /// 사각 미로에서 화면 기준으로 한 칸 간다. W(위)는 화면 위, S(아래)는 화면 아래, A(왼쪽)는 화면 왼쪽, D(오른쪽)는 화면 오른쪽 칸이다.
        /// 막혔으면 막은 벽을 빛내고 튕기며, 닫힌 문이면 문 안내도 띄운다. 동공 자리로 들어서면 가운데 파편까지 곧장 간다.
        /// axis(화면 기준), 지금 시선 위치, 사각 미로의 벽과 문을 사용하며, 걸음 상태와 막혔을 때의 벽 빛남, _bumpFlash, 문구를 바꾼다.
        /// </summary>
        private void StepSquare(Vector2 axis)
        {
            Vector2Int cell = SquareGrid.CellAtMaze(Cursor.LocalPos);
            Vector2Int dir = SquareGrid.GridDirection(axis);
            if (!SquareGrid.IsOpen(cell, dir))
            {
                if (SquareGrid.IsClosedGate(cell, dir)) MessageRaised?.Invoke(SquareGrid.GateLockedMessage);
                SquareGrid.GlowWall(cell, dir, Grid.WallGlowColor, Grid.WallGlowSeconds);
                _bumpFlash = Mathf.Max(_bumpFlash, 0.3f);
                StartSquareBounce(dir);
                return;
            }
            _gridToAbyss = SquareGrid.LeadsToHole(cell, dir);
            _gridFromP = Cursor.LocalPos;
            // 동공 자리는 벽이 없으므로 가운데 파편이 있는 미로 한가운데로 곧장 간다.
            _gridToP = _gridToAbyss ? Vector2.zero : SquareGrid.CellCenterMaze(cell + dir);
            _gridLinear = true;
            _gridBounce = false;
            SetGridMoveDir();
            _gridLandT = -1f;
            _gridStepT = 0f;
        }

        /// <summary>
        /// 사각 미로에서 막힌 쪽으로 살짝 밀렸다가 제자리로 돌아오는 튕김 걸음을 시작한다. 밀리는 거리는 칸 반 폭을 넘지 않는다.
        /// dir(칸 방향), 이동 설정의 튕김 거리, 사각 미로의 칸 크기, 지금 시선 위치를 사용하며, 걸음의 출발·도착 위치와 _gridBounce, _gridStepT를 바꾼다.
        /// </summary>
        private void StartSquareBounce(Vector2Int dir)
        {
            float distance = Mathf.Min(Grid.BumpDistance, SquareGrid.CellSizeMaze() * 0.45f);
            _gridFromP = Cursor.LocalPos;
            _gridToP = _gridFromP + SquareGrid.DirectionMaze(dir) * distance;
            _gridToAbyss = false;
            _gridLinear = true;
            _gridBounce = true;
            SetGridMoveDir();
            _gridLandT = -1f;
            _gridStepT = 0f;
        }

        /// <summary>
        /// 시선을 미로 기준 좌표로 옮긴다. 시선은 반지름과 각도로 위치를 가지므로 좌표를 그 둘로 바꾼다.
        /// p(미로 기준 좌표)를 사용하며, 시선의 반지름과 각도를 바꾼다. 한가운데면 각도는 그대로 둔다.
        /// </summary>
        private void SetCursorLocal(Vector2 p)
        {
            Cursor.Radius = p.magnitude;
            if (p.sqrMagnitude > 1e-10f) Cursor.Angle = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, 360f);
        }

        /// <summary>
        /// 들여다보는 중의 시선을 벽 판정 없이 미로 기준 좌표로 옮기고, 걸음과 밀려남을 멈춘다. flash가 켜져 있으면 시선을 번쩍인다.
        /// mazeLocal, flash를 사용하며, 시선 위치, _velocity, 걸음 상태, _bumpFlash를 바꾼다. 들여다보는 중이 아니면 아무것도 하지 않는다.
        /// </summary>
        public void WarpGazeTo(Vector2 mazeLocal, bool flash)
        {
            if (!Gazing || _context.InAbyss || Maze == null || Cursor == null) return;
            StopBump();
            _velocity = Vector2.zero;
            _gridStepT = -1f;
            _gridLandT = -1f;
            Cursor.Stretch = Vector2.zero;
            SetCursorLocal(mazeLocal);
            if (!flash) return;
            _bumpFlash = 1f;
            StartGlitch();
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
            _gridStepT = -1f;
            _gridLandT = -1f;
            Cursor.Stretch = Vector2.zero;
            Cursor.SnapTo(ring, sector);
            _bumpFlash = 1f;
            StartGlitch();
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

                if (Mathf.Abs(dr) > 1e-6f) ResolveRadial(ref r, ref a, dr);
                if (!Gazing) return;
                bool radialBlocked = _hitRadial != 0;
                if (_cornerAssist && radialBlocked && !_context.InAbyss)
                {
                    // 주로 안쪽/바깥쪽으로 가려던 걸음이면 옆 칸 입구로 비켜 가고, 아니면 벽을 따라 제 속도로 미끄러진다.
                    bool rounded = Mathf.Abs(dr) > Mathf.Abs(dTan) && TryRoundCorner(r, ref a, dr, len);
                    if (!rounded && Mathf.Abs(dTan) >= _slideMinRatio * len) dTan = Mathf.Sign(dTan) * len;
                }
                if (!_context.InAbyss && Mathf.Abs(dTan) > 1e-6f) ResolveAngular(ref r, ref a, dTan);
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
        /// r, a(참조), dr을 사용하며, 보정된 반지름과 각도를 r, a에 쓴다. 가장 안쪽을 지나면 심연에 들어간다.
        /// 벽이나 잠긴 문에 막히면 막힌 방향을 _hitRadial에 기록한다.
        /// </summary>
        private void ResolveRadial(ref float r, ref float a, float dr)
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
                if (ring > 0 && CanCrossArc(ring - 1, s, r, ref a)) { r = target; return; }
                r = Mathf.Min(r, outerB - m);
                // 바깥쪽으로 가다 막혔음을 기록하고, 막은 벽이 숨은 상처면 드러낸다.
                _hitRadial = 1;
                if (ring > 0) TouchScar(Maze.ArcWallAt(ring - 1, s));
            }
            else
            {
                // 안쪽으로 움직인다.
                if (target >= innerB + m) { r = target; return; }
                if (CanCrossArc(ring, s, r, ref a))
                {
                    r = target;
                    if (ring == Maze.Rings - 1 && r < innerB) EnteredAbyss?.Invoke();
                    return;
                }
                r = Mathf.Max(r, innerB + m);
                // 안쪽으로 가다 막혔음을 기록하고, 막은 벽이 숨은 상처면 드러낸다.
                _hitRadial = -1;
                TouchScar(Maze.ArcWallAt(ring, s));
            }
        }

        /// <summary>
        /// 둘레 방향 이동을 칸막이 벽에 맞춰 보정한다.
        /// r, a(참조), dTan을 사용하며, 보정된 반지름과 각도를 r, a에 쓴다.
        /// 칸막이 벽에 막히면 막힌 방향을 _hitTangent에 기록한다.
        /// </summary>
        private void ResolveAngular(ref float r, ref float a, float dTan)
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
                if (Maze.IsRadialOpen(ring, s)) { KeepInBand(ref r, ring); a += dDeg; return; }
                a = s * d + Mathf.Max(local, d - mDeg);
                // 반시계 방향으로 가다 막혔음을 기록하고, 막은 벽이 숨은 상처면 드러낸다.
                _hitTangent = 1;
                TouchScar(Maze.RadialWallAt(ring, s));
            }
            else
            {
                // 시계 방향으로 움직인다.
                if (target >= mDeg) { a += dDeg; return; }
                if (Maze.IsRadialOpen(ring, Maze.Mod(s - 1))) { KeepInBand(ref r, ring); a += dDeg; return; }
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
        /// 원호 통로를 지날 수 있는지 판단한다. 통로 가장자리에 걸쳐 있으면 살짝 가운데로 끌어당긴다.
        /// arcRing, sector, r, a(참조)를 사용하며, 지날 수 있으면 true를 반환하고 a를 보정한다.
        /// </summary>
        private bool CanCrossArc(int arcRing, int sector, float r, ref float a)
        {
            if (!Maze.IsArcOpen(arcRing, sector, out MazeGate gate)) return false;
            if (gate != null && !gate.CanPass(_context.Person)) { GateBlocked?.Invoke(gate); return false; }

            float d = Maze.SectorDeg;
            float mDeg = _wallMargin / Mathf.Max(0.2f, r) * Mathf.Rad2Deg;
            float local = Mathf.Repeat(a, 360f) - sector * d;
            if (local < mDeg) a += mDeg - local;
            else if (local > d - mDeg) a -= local - (d - mDeg);
            return true;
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

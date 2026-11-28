using System;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 미로 실험 씬 전용 조작. 고른 눈의 시선을 방향키로 벽에 막히며 움직이고, 그 눈을 깜빡이게 한다.
    /// 대화, 부담감, 깜빡임 회전 같은 디렉터 기능은 쓰지 않는다.
    /// </summary>
    public class MazeTestController : MonoBehaviour
    {
        /// <summary>실험 씬에서 조작할 눈 하나의 연결.</summary>
        [Serializable]
        public class TestEye
        {
            [SerializeField] private EyeVisual _eye;
            [SerializeField] private IrisMaze _maze;
            [SerializeField] private GazeCursor _gaze;

            public EyeVisual Eye => _eye;
            public IrisMaze Maze => _maze;
            public GazeCursor Gaze => _gaze;

            /// <summary>
            /// 연결을 한 번에 정한다. 실험 씬을 만드는 에디터 메뉴에서 쓴다.
            /// eye, maze, gaze를 사용하며, 세 연결을 바꾼다.
            /// </summary>
            public void Setup(EyeVisual eye, IrisMaze maze, GazeCursor gaze)
            {
                _eye = eye;
                _maze = maze;
                _gaze = gaze;
            }
        }

        [Header("연결")]
        [SerializeField] private TestEye[] _eyes = new TestEye[0];
        [Tooltip("Play를 시작할 때 고를 눈의 번호 (0부터)")]
        [SerializeField, Min(0)] private int _startEye;

        [Header("이동")]
        [Tooltip("시선이 움직이는 빠르기 (초당 거리)")]
        [SerializeField] private float _moveSpeed = 1.6f;
        [Tooltip("시선이 벽에서 떨어져 있는 거리")]
        [SerializeField] private float _wallMargin = 0.08f;

        [Header("깜빡임")]
        [SerializeField] private float _closeTime = 0.12f;
        [SerializeField] private float _holdTime = 0.08f;
        [SerializeField] private float _openTime = 0.2f;

        private int _active;
        private float _blinkT = -1f;

        public TestEye[] Eyes { get => _eyes; set => _eyes = value; }
        public int StartEye { get => _startEye; set => _startEye = value; }

        void Start()
        {
            Select(Mathf.Min(_startEye, _eyes.Length - 1));
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (kb.tabKey.wasPressedThisFrame) Select((_active + 1) % _eyes.Length);
            if (kb.bKey.wasPressedThisFrame && _blinkT < 0f) _blinkT = 0f;
            TickBlink(Time.deltaTime);
            if (_blinkT >= 0f) return;

            Vector2 move = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
            if (move == Vector2.zero) return;

            TestEye eye = _eyes[_active];
            // 화면 방향을 미로 기준 방향으로 바꿔 움직인다.
            Vector3 local = Quaternion.Inverse(eye.Maze.transform.rotation) * (Vector3)(move.normalized * (_moveSpeed * Time.deltaTime));
            MoveBy(eye, local);
        }

        /// <summary>
        /// 조작할 눈을 고르고 그 눈의 시선 점만 보이게 한다. 깜빡이던 눈은 바로 뜨게 한다.
        /// index를 사용하며, _active와 각 시선의 Visible, 이전 눈의 Closed를 바꾼다.
        /// </summary>
        private void Select(int index)
        {
            if (_blinkT >= 0f) _eyes[_active].Eye.Closed = 0f;
            _blinkT = -1f;
            _active = index;
            for (int i = 0; i < _eyes.Length; i++) _eyes[i].Gaze.Visible = i == _active;
        }

        /// <summary>
        /// 고른 눈의 눈꺼풀을 닫았다가 연다.
        /// dt, _closeTime, _holdTime, _openTime을 사용하며, _blinkT와 고른 눈의 Closed를 바꾼다.
        /// </summary>
        private void TickBlink(float dt)
        {
            if (_blinkT < 0f) return;
            _blinkT += dt;
            float closed;
            if (_blinkT < _closeTime) closed = _blinkT / _closeTime;
            else if (_blinkT < _closeTime + _holdTime) closed = 1f;
            else closed = 1f - (_blinkT - _closeTime - _holdTime) / _openTime;
            if (closed <= 0f && _blinkT >= _closeTime + _holdTime)
            {
                closed = 0f;
                _blinkT = -1f;
            }
            _eyes[_active].Eye.Closed = closed;
        }

        /// <summary>
        /// 미로 기준 이동량만큼 시선을 옮긴다. 벽에 막히면 그 축만 막고 나머지 축으로 미끄러진다.
        /// eye와 delta(미로 기준)를 사용하며, 시선의 반지름과 각도를 바꾼다.
        /// </summary>
        private void MoveBy(TestEye eye, Vector2 delta)
        {
            GazeCursor gaze = eye.Gaze;
            int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 0.04f));
            Vector2 step = delta / steps;
            for (int i = 0; i < steps; i++)
            {
                float r = gaze.Radius;
                float a = gaze.Angle;
                // 동공 안에서는 칸이 없으므로 화면 좌표로 움직인다.
                if (r < eye.Maze.InnerRadius)
                {
                    MoveInPupil(eye.Maze, ref r, ref a, step);
                    gaze.Radius = r;
                    gaze.Angle = Mathf.Repeat(a, 360f);
                    continue;
                }
                float rad = a * Mathf.Deg2Rad;
                // 흰자 모양 미로에서는 화면에 늘어난 만큼 바깥쪽, 안쪽 이동량을 줄여 미로 좌표로 바꾼다.
                float stretch = r > eye.Maze.InnerRadius ? eye.Maze.Stretch(a) : 1f;
                float dr = Vector2.Dot(step, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad))) / stretch;
                float dTan = Vector2.Dot(step, new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad)));
                if (Mathf.Abs(dr) > 1e-6f) ResolveRadial(eye.Maze, ref r, ref a, dr);
                if (Mathf.Abs(dTan) > 1e-6f) ResolveAngular(eye.Maze, ref r, ref a, dTan);
                gaze.Radius = r;
                gaze.Angle = Mathf.Repeat(a, 360f);
            }
        }

        /// <summary>
        /// 안쪽, 바깥쪽 이동을 원호 벽과 문에 맞춰 보정한다. 가장 안쪽 원호가 열린 곳으로는 동공 안에 들어간다.
        /// maze, r, a(참조), dr을 사용하며, 보정된 반지름과 각도를 r, a에 쓴다.
        /// </summary>
        private void ResolveRadial(IrisMaze maze, ref float r, ref float a, float dr)
        {
            int ring = maze.RingAt(r);
            int s = maze.SectorAt(a);
            float outerB = maze.RingOuter(ring);
            float innerB = maze.RingInner(ring);
            float target = r + dr;
            if (dr > 0f)
            {
                if (target <= outerB - _wallMargin || (ring > 0 && CanCrossArc(maze, ring - 1, s, r, ref a))) r = target;
                else r = Mathf.Min(r, outerB - _wallMargin);
            }
            else
            {
                bool inner = CanCrossArc(maze, ring, s, r, ref a);
                if (target >= innerB + _wallMargin || inner) r = target;
                else r = Mathf.Max(r, innerB + _wallMargin);
            }
        }

        /// <summary>
        /// 동공 안에서 화면 좌표로 움직인다. 동공 가장자리를 넘을 때는 그 방향 칸의 가장 안쪽 원호가 열려 있을 때만 나간다.
        /// maze, r, a(참조), step(미로 기준 이동량)을 사용하며, 보정된 반지름과 각도를 r, a에 쓴다.
        /// </summary>
        private void MoveInPupil(IrisMaze maze, ref float r, ref float a, Vector2 step)
        {
            Vector2 p = (Vector2)Shapes.Polar(r, a) + step;
            float nextR = p.magnitude;
            float nextA = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
            float edge = maze.InnerRadius - _wallMargin;
            if (nextR > edge && !CanCrossArc(maze, maze.Rings - 1, maze.SectorAt(nextA), nextR, ref nextA))
                nextR = edge;
            r = nextR;
            a = nextA;
        }

        /// <summary>
        /// 둘레 방향 이동을 칸막이 벽에 맞춰 보정한다.
        /// maze, r, a(참조), dTan을 사용하며, 보정된 반지름과 각도를 r, a에 쓴다.
        /// </summary>
        private void ResolveAngular(IrisMaze maze, ref float r, ref float a, float dTan)
        {
            int ring = maze.RingAt(r);
            int s = maze.SectorAt(a);
            float d = maze.SectorDeg;
            // 둘레 이동은 화면에 보이는 반지름으로 각도를 계산한다.
            float rr = Mathf.Max(0.2f, maze.ToDisplay(r, a).magnitude);
            float dDeg = dTan / rr * Mathf.Rad2Deg;
            float mDeg = _wallMargin / rr * Mathf.Rad2Deg;
            float local = Mathf.Repeat(a, 360f) - s * d;
            float target = local + dDeg;
            bool open = dDeg > 0f ? maze.IsRadialOpen(ring, s) : maze.IsRadialOpen(ring, maze.Mod(s - 1));
            bool inside = dDeg > 0f ? target <= d - mDeg : target >= mDeg;
            if (inside || open)
            {
                // 칸막이를 넘어갈 때는 고리 띠 안으로 반지름을 맞춘다.
                if (!inside) r = Mathf.Clamp(r, maze.RingInner(ring) + _wallMargin, maze.RingOuter(ring) - _wallMargin);
                a += dDeg;
                return;
            }
            a = dDeg > 0f ? s * d + Mathf.Max(local, d - mDeg) : s * d + Mathf.Min(local, mDeg);
        }

        /// <summary>
        /// 원호 통로를 지날 수 있는지 판단한다. 통로 가장자리에 걸쳐 있으면 살짝 가운데로 끌어당긴다.
        /// maze, arcRing, sector, r, a(참조)를 사용하며, 지날 수 있으면 true를 반환하고 a를 보정한다.
        /// </summary>
        private bool CanCrossArc(IrisMaze maze, int arcRing, int sector, float r, ref float a)
        {
            if (!maze.IsArcOpen(arcRing, sector, out MazeGate gate)) return false;
            if (gate != null && !gate.CanPass(maze.Person)) return false;
            float d = maze.SectorDeg;
            float mDeg = _wallMargin / Mathf.Max(0.2f, r) * Mathf.Rad2Deg;
            float local = Mathf.Repeat(a, 360f) - sector * d;
            if (local < mDeg) a += mDeg - local;
            else if (local > d - mDeg) a -= local - (d - mDeg);
            return true;
        }
    }
}

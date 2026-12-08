using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 미끄러짐 미로의 플레이어 점. WASD(화면 기준 상하좌우)를 한 번 누르면 벽에 막힐 때까지 미끄러지고, 미끄러지는 동안에는 입력을 받지 않는다.
    /// 점은 칸 가운데가 아니라 부딪힌 벽에 붙어 멈추고, 닿는 순간 그 방향으로 살짝 찌그러진다.
    /// 출구로 빠지면 동공 한가운데로 빨려 들어가며 작아지고, 그 뒤로는 움직이지 않는다.
    /// 판의 자식에 두어 판과 같은 로컬 좌표를 쓴다.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SlidePlayer : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("움직일 판. 이 오브젝트는 판의 자식이어야 한다")]
        [SerializeField] private SlideBoard _board;

        [Header("움직임")]
        [Tooltip("미끄러지는 속도 (칸/초). 고리 한 칸과 칸 하나를 모두 한 칸으로 센다")]
        [SerializeField, Min(0.1f)] private float _slideSpeed = 14f;
        [Tooltip("미끄러짐의 가장 짧은 시간 (초). 아주 짧게 갈 때도 이만큼은 걸린다")]
        [SerializeField, Min(0.01f)] private float _minSlideTime = 0.06f;
        [Tooltip("미끄러지는 동안의 진행 곡선 (가로 시간 0~1, 세로 거리 0~1). 끝에서 느려지지 않아야 벽에 부딪히는 느낌이 난다")]
        [SerializeField] private AnimationCurve _slideCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0.6f), new Keyframe(1f, 1f, 1.4f, 0f));
        [Tooltip("멈췄을 때 점 가장자리와 벽 중심선 사이 거리 (로컬 단위). 벽 두께의 절반이면 벽에 딱 닿는다")]
        [SerializeField, Min(0f)] private float _wallGap = 0.03f;

        [Header("부딪힘")]
        [Tooltip("벽에 닿을 때 부딪힌 방향으로 찌그러지는 정도 (0 = 안 찌그러짐)")]
        [SerializeField, Range(0f, 0.6f)] private float _hitSquash = 0.3f;
        [Tooltip("찌그러졌다 돌아오는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float _hitTime = 0.14f;

        [Header("출구")]
        [Tooltip("동공 둘레에서 한가운데로 빨려 들어가는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float _exitTime = 0.6f;

        [Header("그림")]
        [Tooltip("점 지름 (고리 폭 대비)")]
        [SerializeField, Range(0.1f, 1f)] private float _dotSize = 0.5f;
        [SerializeField] private Color _color = Color.white;
        [Tooltip("원을 나누는 수")]
        [SerializeField, Range(8, 64)] private int _segments = 32;

        // 판 위의 칸 자리
        private int _ring;
        private int _sector;
        // 점이 실제로 놓인 자리(고리, 칸 번호 소수). 벽에 붙어 있어 칸 가운데와 다를 수 있다.
        private float _restRing;
        private float _restSector;
        // 미끄러지는 중인 출발과 도착 자리
        private bool _sliding;
        private float _fromRing;
        private float _fromSector;
        private float _toRing;
        private float _toSector;
        private float _slideAge;
        private float _slideDuration;
        private SlideBoard.Move _slideMove;
        // 부딪혀 찌그러지는 중인 경과 시간. 찌그러지지 않으면 음수다.
        private float _hitAge = -1f;
        // 출구로 빠지는 중인지와 다 빠졌는지
        private bool _exiting;
        private bool _finished;

        private float DotRadius => _board.RingWidth * _dotSize * 0.5f;

        void Start()
        {
            GetComponent<MeshFilter>().mesh = BuildDot();
            _ring = _board.StartRing;
            _sector = _board.Wrap(_board.StartSector);
            _restRing = _ring;
            _restSector = _sector;
            Place(_restRing, _restSector, 1f);
        }

        void Update()
        {
            if (_finished) return;
            if (_sliding)
            {
                TickSlide();
                return;
            }
            if (_hitAge >= 0f) TickHit();
            if (ReadMove(out SlideBoard.Move move)) BeginSlide(move);
        }

        /// <summary>
        /// 이번 프레임에 눌린 WASD 키를 화면 방향(W 위, S 아래, A 왼쪽, D 오른쪽)으로 읽고, 지금 칸에서 그 방향에 가장 가까운 미끄러짐 방향으로 바꾼다.
        /// Keyboard.current, _ring, _sector를 사용하며, 눌린 키가 있으면 move를 채우고 true를 반환한다.
        /// </summary>
        private bool ReadMove(out SlideBoard.Move move)
        {
            move = SlideBoard.Move.In;
            Keyboard keyboard = Keyboard.current;
            // 키보드가 연결되지 않은 기기에서는 입력을 받지 않는다.
            if (keyboard == null) return false;
            float screenDeg;
            if (keyboard.wKey.wasPressedThisFrame) screenDeg = 90f;
            else if (keyboard.sKey.wasPressedThisFrame) screenDeg = 270f;
            else if (keyboard.dKey.wasPressedThisFrame) screenDeg = 0f;
            else if (keyboard.aKey.wasPressedThisFrame) screenDeg = 180f;
            else return false;
            move = _board.MoveToward(_ring, _sector, screenDeg);
            return true;
        }

        /// <summary>
        /// 판에서 멈출 칸을 받아, 그 칸에서 부딪힌 벽에 붙는 자리까지 미끄러지기 시작한다.
        /// 칸이 바뀌지 않아도 같은 칸 안에서 그쪽 벽까지 가며, 이미 그 벽에 붙어 있으면 아무것도 하지 않는다.
        /// move, _ring, _sector와 지금 놓인 자리를 사용하며, 출발·도착 자리, 미끄러지는 시간, 칸 자리를 바꾼다.
        /// </summary>
        private void BeginSlide(SlideBoard.Move move)
        {
            _board.TrySlide(_ring, _sector, move, out int toRing, out int toSector, out bool exit);
            _fromRing = _restRing;
            _fromSector = _restSector;
            _toRing = _restRing;
            _toSector = _restSector;
            if (exit)
            {
                // 동공 한가운데(반지름 0)가 되는 고리 번호까지 미끄러진다.
                _toRing = _board.OuterRadius / _board.RingWidth - 0.5f;
            }
            else if (move == SlideBoard.Move.In || move == SlideBoard.Move.Out)
            {
                _toRing = toRing + Direction(move) * ContactOffset(_board.RingWidth);
                // 안쪽 고리는 칸이 좁으므로, 옆 칸막이에 붙어 있던 점이 도착 칸의 칸막이를 넘지 않게 옆으로 비켜난 정도를 줄인다.
                float arcAtEnd = _board.RingMid(_toRing) * _board.SectorDeg * Mathf.Deg2Rad;
                float limit = ContactOffset(arcAtEnd);
                _toSector = _sector + Mathf.Clamp(_restSector - _sector, -limit, limit);
            }
            else
            {
                float arc = _board.RingMid(_restRing) * _board.SectorDeg * Mathf.Deg2Rad;
                _toSector = _sector + SectorSteps(move, toSector) + Direction(move) * ContactOffset(arc);
            }
            float cells = Mathf.Abs(_toRing - _fromRing) + Mathf.Abs(_toSector - _fromSector);
            if (cells < 0.001f) return;
            _slideDuration = Mathf.Max(_minSlideTime, cells / _slideSpeed);
            if (exit) _slideDuration += _exitTime;
            _slideAge = 0f;
            _sliding = true;
            _exiting = exit;
            _slideMove = move;
            _hitAge = -1f;
            _ring = toRing;
            _sector = toSector;
        }

        /// <summary>
        /// 칸 가운데에서 벽에 붙는 자리까지의 거리를 칸 단위로 계산한다. 점이 칸보다 크면 0이다.
        /// cellLength(그 방향 칸 한 개의 길이)와 점 반지름, _wallGap을 사용하며, 0~0.5 값을 반환한다.
        /// </summary>
        private float ContactOffset(float cellLength)
        {
            return Mathf.Clamp(0.5f - (DotRadius + _wallGap) / Mathf.Max(0.0001f, cellLength), 0f, 0.5f);
        }

        /// <summary>
        /// 방향이 고리 번호나 칸 번호를 키우는지 줄이는지 알려 준다. 안쪽과 시계 방향이 키운다.
        /// move를 사용하며, 1 또는 -1을 반환한다.
        /// </summary>
        private static float Direction(SlideBoard.Move move)
        {
            return move == SlideBoard.Move.In || move == SlideBoard.Move.Clockwise ? 1f : -1f;
        }

        /// <summary>
        /// 칸 번호가 도는 방향으로 몇 칸 움직였는지 계산한다. 시계 방향은 양수, 반시계 방향은 음수다.
        /// move, toSector와 지금 칸 _sector를 사용하며, 움직인 칸 수를 반환한다.
        /// </summary>
        private int SectorSteps(SlideBoard.Move move, int toSector)
        {
            int forward = _board.Wrap(toSector - _sector);
            if (move == SlideBoard.Move.Clockwise) return forward;
            if (move == SlideBoard.Move.CounterClockwise) return forward == 0 ? 0 : forward - _board.Sectors;
            return 0;
        }

        /// <summary>
        /// 미끄러짐을 한 프레임 진행한다. 출구로 빠지는 중이면 동공 안에서 점이 작아지고, 끝나면 점을 숨긴다.
        /// 벽에 닿으면 놓인 자리를 기록하고 찌그러짐을 시작한다.
        /// _slideAge, _slideDuration, _slideCurve와 출발·도착 자리를 사용하며, 점의 위치와 크기, 미끄러짐 상태를 바꾼다.
        /// </summary>
        private void TickSlide()
        {
            _slideAge += Time.deltaTime;
            float t = Mathf.Clamp01(_slideAge / _slideDuration);
            float k = _slideCurve.Evaluate(t);
            float ring = Mathf.LerpUnclamped(_fromRing, _toRing, k);
            float sector = Mathf.LerpUnclamped(_fromSector, _toSector, k);
            float scale = 1f;
            if (_exiting)
            {
                // 동공 둘레를 넘으면 한가운데에 가까울수록 작아진다.
                float radius = _board.RingMid(ring);
                scale = Mathf.Clamp01(radius / Mathf.Max(0.0001f, _board.InnerRadius));
            }
            Place(ring, sector, scale);
            if (t < 1f) return;
            _sliding = false;
            if (_exiting)
            {
                _finished = true;
                GetComponent<MeshRenderer>().enabled = false;
                return;
            }
            _restRing = _toRing;
            // 칸 번호가 한쪽으로 계속 커지지 않게 판 위의 칸 번호 근처로 감는다.
            float deg = _board.SectorDeg;
            _restSector = _sector + Mathf.DeltaAngle(_sector * deg, _toSector * deg) / deg;
            _hitAge = 0f;
        }

        /// <summary>
        /// 벽에 닿은 뒤 찌그러졌다 돌아오는 것을 한 프레임 진행한다. 부딪힌 방향으로 납작해지고 옆으로 넓어진다.
        /// _hitAge, _hitTime, _hitSquash와 마지막 미끄러짐 방향을 사용하며, 점의 회전과 크기를 바꾸고 끝나면 _hitAge를 음수로 한다.
        /// </summary>
        private void TickHit()
        {
            _hitAge += Time.deltaTime;
            float t = Mathf.Clamp01(_hitAge / _hitTime);
            float squash = _hitSquash * Mathf.Sin(t * Mathf.PI);
            float outward = _board.LineAngle(_restSector + 0.5f);
            float angle = _slideMove == SlideBoard.Move.In || _slideMove == SlideBoard.Move.Out ? outward : outward + 90f;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            transform.localScale = new Vector3(1f - squash, 1f + squash * 0.5f, 1f);
            if (t >= 1f) _hitAge = -1f;
        }

        /// <summary>
        /// 점을 고리와 칸 번호(소수 가능)의 자리에 놓고 크기를 맞춘다.
        /// ring, sector, scale을 사용하며, transform의 로컬 위치, 회전, 크기를 바꾼다.
        /// </summary>
        private void Place(float ring, float sector, float scale)
        {
            transform.localPosition = _board.LocalPoint(ring, sector);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// 고리 폭에 맞춘 꽉 찬 원 메시를 만든다.
        /// _dotSize, _color, _segments와 판의 고리 폭을 사용하며, 새 메시를 반환한다.
        /// </summary>
        private Mesh BuildDot()
        {
            float radius = DotRadius;
            Vector3[] vertices = new Vector3[_segments + 1];
            Color[] colors = new Color[_segments + 1];
            int[] triangles = new int[_segments * 3];
            vertices[0] = Vector3.zero;
            colors[0] = _color;
            for (int i = 0; i < _segments; i++)
            {
                vertices[i + 1] = Shapes.Polar(radius, 360f * i / _segments);
                colors[i + 1] = _color;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = 1 + (i + 1) % _segments;
                triangles[i * 3 + 2] = 1 + i;
            }
            Mesh mesh = new Mesh { name = "미끄러짐 미로 점", vertices = vertices, colors = colors, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 빛 길 잇기 퍼즐. 원을 고리 네 층으로 나누고, 바깥 층의 발사체가 쏜 빛이 벽에 막히거나 거울에서 꺾이며 나아간다.
    /// 플레이어가 층을 골라 한 칸씩 돌린 뒤 발사 키로 빛을 쏘고, 쏜 빛이 가운데에 닿으면 풀린다. 층을 돌리면 쏜 빛은 사라진다.
    /// </summary>
    public class LightRingPuzzle : MonoBehaviour
    {
        [Header("모양")]
        [Tooltip("퍼즐 바깥 반지름 (이 오브젝트 기준 단위). 우클릭 메뉴 \"눈에 맞추기\"로 눈 미로 크기에 맞출 수 있다")]
        [SerializeField] private float _radius = 3f;
        [Tooltip("층 경계 반지름 비율. 바깥부터 안쪽 순서로 적는다. 층 수는 이 개수보다 하나 적고, 마지막 값 안쪽이 가운데다")]
        [SerializeField] private float[] _layerEdges = { 1f, 0.825f, 0.65f, 0.475f, 0.3f };
        [Tooltip("한 바퀴를 몇 칸으로 나눠 돌리는지. 모든 층이 같다")]
        [SerializeField, Range(4, 32)] private int _steps = 12;

        [Header("눈에 맞추기")]
        [Tooltip("우클릭 메뉴 \"눈에 맞추기\"를 실행할 때 위치와 크기를 가져올 눈 미로. 바깥 반지름이 퍼즐 바깥, 안쪽 반지름이 가운데 구멍이 된다")]
        [SerializeField] private IrisMaze _fitMaze;

        [Header("레벨")]
        [Tooltip("층마다 칸 내용과 경계 벽 (바깥 층부터). 글자 하나가 칸 하나이고 0번 칸은 오른쪽, 반시계로 늘어난다")]
        [SerializeField] private LightRingLayer[] _mazeLayers =
        {
            new LightRingLayer("E\\../../....", "...#....####", "############", "............"),
            new LightRingLayer("..\\../.../..", ".#..#......#", "#####.###.##", "............"),
            new LightRingLayer("...\\......./", ".##........#", "##########..", "............"),
            new LightRingLayer("...\\/./../..", ".....#####..", ".#...#..##.#", "######.###.."),
        };
        [Tooltip("발사체가 빛을 쏘는 방향")]
        [SerializeField] private LightDir _emitDirection = LightDir.CounterClockwise;
        [Tooltip("층마다 처음에 돌아가 있는 칸 수 (바깥 층부터, 반시계 +)")]
        [SerializeField] private int[] _startTurns = { 2, 1, 7, 2 };

        [Header("그림")]
        [Tooltip("발사체, 빛, 고른 층 표시에 쓰는 선 재질")]
        [SerializeField] private Material _lineMaterial;
        [Tooltip("벽과 거울에 쓰는 결 재질. 눈 미로의 벽 재질과 같은 것을 쓴다. 비우면 선 재질을 쓴다")]
        [SerializeField] private Material _wallMaterial;
        [Tooltip("벽과 거울의 결 그림 한 장이 벽 굵기의 몇 배 길이마다 반복되는지. 눈 미로와 같은 값을 쓴다")]
        [SerializeField, Min(0.1f)] private float _wallTextureLength = 8.6429f;
        [SerializeField] private float _wallWidth = 0.06f;
        [SerializeField] private Color _wallColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private Color _emitterColor = new Color(1f, 0.85f, 0.4f, 1f);
        [Tooltip("고른 층을 덮는 띠의 색")]
        [SerializeField] private Color _selectColor = new Color(1f, 1f, 1f, 0.06f);
        [SerializeField] private Color _beamColor = new Color(1f, 0.85f, 0.4f, 1f);
        [Tooltip("빛이 가운데에 닿았을 때 빛 선의 색")]
        [SerializeField] private Color _solvedColor = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private float _beamWidth = 0.05f;
        [Tooltip("발사체 원의 지름")]
        [SerializeField] private float _emitterSize = 0.22f;
        [Tooltip("고른 층 표시의 정렬 순서. 벽, 거울, 빛, 발사체는 이보다 1~4 위에 그린다. 눈동자(8~9)보다 위, 눈꺼풀(22)보다 아래로 둔다")]
        [SerializeField] private int _sortingOrder = 13;

        [Header("시간")]
        [Tooltip("한 칸 도는 데 걸리는 시간(초)")]
        [SerializeField] private float _turnSeconds = 0.15f;
        [Tooltip("쏜 빛이 1초에 나아가는 칸 수")]
        [SerializeField, Min(0.1f)] private float _beamCellsPerSecond = 20f;
        [Tooltip("빛이 가운데에 닿은 뒤 밝아지는 시간(초)")]
        [SerializeField] private float _glowSeconds = 0.6f;

        private readonly List<LightStep> _path = new List<LightStep>();
        private LightRingTracer _tracer;
        private LightRingView _view;
        private int[] _offsets;
        private float[] _visualDegs;
        private float[] _lagDegs;
        private int _selected;
        private LightEnd _end;
        private float _glow;
        private bool _fired;
        private float _shotCells;

        /// <summary>빛이 가운데에 닿아 퍼즐이 풀렸는지</summary>
        public bool IsSolved { get; private set; }

        private int LayerCount => _mazeLayers.Length;
        private float StepDeg => 360f / _steps;

        void OnValidate()
        {
            if (_layerEdges.Length != _mazeLayers.Length + 1)
                Debug.LogWarning($"[{name}] 층 경계 수({_layerEdges.Length})는 층 수({_mazeLayers.Length})보다 하나 많아야 한다.", this);
        }

        void Start()
        {
            _tracer = new LightRingTracer(_mazeLayers, _steps, _emitDirection);
            if (_tracer.EmitterCell < 0) Debug.LogWarning($"[{name}] 바깥 층에 발사체(E)가 없어 빛을 쏘지 않는다.", this);
            _offsets = new int[LayerCount];
            _visualDegs = new float[LayerCount];
            _lagDegs = new float[LayerCount];
            for (int l = 0; l < LayerCount; l++)
            {
                _offsets[l] = l < _startTurns.Length ? _startTurns[l] : 0;
                _visualDegs[l] = _offsets[l] * StepDeg;
            }
            _view = new LightRingView(transform);
            _view.Build(_tracer, BuildStyle());
            _view.SetLayerAngles(_visualDegs);
            RunTrace();
        }

        void Update()
        {
            if (!IsSolved) ReadInput();
            TurnVisuals(Time.deltaTime);
            AdvanceShot(Time.deltaTime);
            LightRingView.Style style = BuildStyle();
            _view.SetSelected(IsSolved ? -1 : _selected, style);
            if (IsSolved) _glow = Mathf.MoveTowards(_glow, 1f, Time.deltaTime / Mathf.Max(0.01f, _glowSeconds));
            // 쏜 빛은 나아간 칸까지만 그리고, 층이 도는 동안에는 칸마다 그 층과 함께 움직인다.
            int shownCells = _fired ? Mathf.FloorToInt(_shotCells) : 0;
            _view.DrawBeam(_path, _end, shownCells, _glow, _lagDegs, style);
        }

        void OnDestroy()
        {
            _view?.Destroy();
        }

        /// <summary>
        /// 층 고르기, 돌리기, 빛 쏘기 입력을 받는다. 돌리면 빛의 길을 다시 구하고 쏜 빛을 거두며, 발사 키(스페이스, 게임패드 아래 버튼)를 누르면 빛을 처음부터 쏜다.
        /// 키보드와 게임패드 입력을 사용하며, _selected, _offsets, _fired, _shotCells를 바꾼다.
        /// </summary>
        private void ReadInput()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool up = (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.up.wasPressedThisFrame);
            bool down = (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.down.wasPressedThisFrame);
            bool left = (kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.left.wasPressedThisFrame);
            bool right = (kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.right.wasPressedThisFrame);
            bool fire = (kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);

            // 0번이 바깥 층이라 위는 바깥, 아래는 안쪽으로 고른다.
            if (up) _selected = Mathf.Max(0, _selected - 1);
            if (down) _selected = Mathf.Min(LayerCount - 1, _selected + 1);
            if (left != right)
            {
                _offsets[_selected] += left ? 1 : -1;
                _fired = false;
                RunTrace();
            }
            if (fire)
            {
                _fired = true;
                _shotCells = 0f;
            }
        }

        /// <summary>
        /// 쏜 빛을 앞으로 나아가게 하고, 빛이 끝까지 가서 가운데에 닿았으면 풀린 상태로 둔다.
        /// dt, _beamCellsPerSecond, _path, _end를 사용하며, _shotCells와 IsSolved를 바꾼다.
        /// </summary>
        private void AdvanceShot(float dt)
        {
            if (!_fired) return;
            _shotCells = Mathf.Min(_path.Count, _shotCells + _beamCellsPerSecond * dt);
            if (_end == LightEnd.Center && _shotCells >= _path.Count) IsSolved = true;
        }

        /// <summary>
        /// 지금 돌린 칸 수로 빛이 지날 길을 구한다.
        /// _offsets를 사용하며, _path와 _end를 바꾼다.
        /// </summary>
        private void RunTrace()
        {
            for (int l = 0; l < LayerCount; l++) _offsets[l] = _tracer.Wrap(_offsets[l]);
            _end = _tracer.Trace(_offsets, _path);
        }

        /// <summary>
        /// 화면에 보이는 층 각도를 목표 칸 각도로 한 칸 시간에 맞춰 옮긴다. 한 바퀴를 넘어갈 때는 가까운 쪽으로 돈다.
        /// dt, _offsets, _turnSeconds를 사용하며, _visualDegs, 층마다 덜 돈 각도(_lagDegs), 층 자식의 회전을 바꾼다.
        /// </summary>
        private void TurnVisuals(float dt)
        {
            float speed = StepDeg / Mathf.Max(0.01f, _turnSeconds);
            for (int l = 0; l < LayerCount; l++)
            {
                float target = _visualDegs[l] + Mathf.DeltaAngle(_visualDegs[l], _offsets[l] * StepDeg);
                _visualDegs[l] = Mathf.MoveTowards(_visualDegs[l], target, speed * dt);
                _lagDegs[l] = _visualDegs[l] - target;
            }
            _view.SetLayerAngles(_visualDegs);
        }

        /// <summary>
        /// Inspector 값으로 그릴 값을 묶는다.
        /// 모양과 그림 설정을 사용하며, 그릴 값을 반환한다.
        /// </summary>
        private LightRingView.Style BuildStyle()
        {
            return new LightRingView.Style
            {
                Radius = _radius,
                LayerEdges = _layerEdges,
                Steps = _steps,
                LineMaterial = _lineMaterial,
                WallMaterial = _wallMaterial,
                WallTextureLength = _wallTextureLength,
                WallWidth = _wallWidth,
                WallColor = _wallColor,
                EmitterColor = _emitterColor,
                SelectColor = _selectColor,
                BeamColor = _beamColor,
                SolvedColor = _solvedColor,
                BeamWidth = _beamWidth,
                EmitterSize = _emitterSize,
                SortingOrder = _sortingOrder,
            };
        }

        /// <summary>
        /// 퍼즐을 눈 미로와 같은 자리, 같은 크기로 맞춘다. 미로의 바깥 반지름을 퍼즐 바깥으로, 안쪽 반지름을 가운데 구멍으로 쓰고 그 사이를 층 수로 고르게 나눈다.
        /// _fitMaze의 위치, 크기, 바깥과 안쪽 반지름을 사용하며, 이 오브젝트의 위치, _radius, _layerEdges를 바꾼다.
        /// </summary>
        [ContextMenu("눈에 맞추기")]
        public void FitToEye()
        {
            if (_fitMaze == null)
            {
                Debug.LogWarning($"[{name}] 맞출 눈 미로가 비어 있다.", this);
                return;
            }
#if UNITY_EDITOR
            UnityEditor.Undo.RecordObjects(new Object[] { this, transform }, "눈에 맞추기");
#endif
            transform.position = _fitMaze.transform.position;
            float scale = Mathf.Abs(_fitMaze.transform.lossyScale.x) / Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
            _radius = _fitMaze.OuterRadius * scale;
            float inner = _fitMaze.InnerRadius / Mathf.Max(0.0001f, _fitMaze.OuterRadius);
            _layerEdges = new float[_mazeLayers.Length + 1];
            for (int e = 0; e < _layerEdges.Length; e++) _layerEdges[e] = Mathf.Lerp(1f, inner, e / (float)_mazeLayers.Length);
        }

        /// <summary>
        /// 지금 레벨의 풀이 수와 처음 상태에서의 최소 회전 수를 콘솔에 적는다. 레벨을 만들 때 쓴다.
        /// _mazeLayers, _steps, _emitDirection, _startTurns를 사용하며, 상태는 바꾸지 않는다.
        /// </summary>
        [ContextMenu("풀이 확인")]
        public void CheckSolutions()
        {
            var tracer = new LightRingTracer(_mazeLayers, _steps, _emitDirection);
            var solver = new LightRingSolver(tracer, LayerCount, _steps);
            List<int[]> solutions = solver.FindSolutions();
            int[] start = new int[LayerCount];
            for (int l = 0; l < LayerCount; l++) start[l] = l < _startTurns.Length ? tracer.Wrap(_startTurns[l]) : 0;
            var path = new List<LightStep>();
            LightEnd startEnd = tracer.Trace(start, path);
            Debug.Log($"[{name}] 풀이 {solutions.Count}가지 (바깥 층 0칸 기준), 처음 상태에서 최소 {solver.MinTurns(start, solutions)}번, 처음 상태의 빛: {startEnd}", this);
        }
    }
}

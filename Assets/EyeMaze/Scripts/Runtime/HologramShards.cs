using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 홀로그램 창이 세로로 긴 조각으로 맺히고 흩어지는 연출을 조절한다.
    /// 창마다 조각 격자와 시간을 정해 셰이더 전역 값으로 넘기고, 창 안의 그림과 글(HologramShardMesh)이 연출 동안만 메시를 자르게 한다.
    /// 시간은 HologramUI가 Tick으로 넘긴다.
    /// </summary>
    public class HologramShards : MonoBehaviour
    {
        /// <summary>조각의 움직임. 값은 셰이더가 읽는 번호다. Sink는 Rise를 시간 거꾸로 돌린 것이고, 두 창 사이는 SpreadOut·GatherBack이 비워짐, SpreadBack·GatherIn이 채워짐이다</summary>
        public enum Motion
        {
            Rise = 1,
            Sink = 2,
            SpreadOut = 3,
            SpreadBack = 4,
            GatherIn = 5,
            GatherBack = 6,
        }

        /// <summary>조각 크기와 움직임의 세기</summary>
        public enum Strength
        {
            Weak,
            Medium,
            Strong,
        }

        /// <summary>한 세기의 조각 크기, 거리, 시간</summary>
        [Serializable]
        private class Preset
        {
            [Tooltip("조각 폭과 높이 (화면 px)")]
            [SerializeField] private Vector2 _cellSize = new Vector2(8f, 24f);
            [Tooltip("제자리보다 아래에서 출발하는 거리 최소, 최대 (화면 px)")]
            [SerializeField] private Vector2 _distance = new Vector2(32f, 96f);
            [Tooltip("조각 하나가 올라오는 시간 (초)")]
            [SerializeField] private float _shardSeconds = 0.12f;
            [Tooltip("아래 줄에서 위 줄까지 훑는 시간 (초)")]
            [SerializeField] private float _sweepSeconds = 0.22f;
            [Tooltip("열마다 시작이 어긋나는 시간 최대 (초)")]
            [SerializeField] private float _columnJitter = 0.05f;
            [Tooltip("조각마다 시작이 어긋나는 시간 최대 (초)")]
            [SerializeField] private float _shardJitter = 0.04f;

            public Vector2 CellSize => _cellSize;
            public Vector2 Distance => _distance;
            public float ShardSeconds => _shardSeconds;
            public float SweepSeconds => _sweepSeconds;
            public float ColumnJitter => _columnJitter;
            public float ShardJitter => _shardJitter;

            public Preset()
            {
            }

            public Preset(Vector2 cellSize, Vector2 distance, float shardSeconds, float sweepSeconds, float columnJitter, float shardJitter)
            {
                _cellSize = cellSize;
                _distance = distance;
                _shardSeconds = shardSeconds;
                _sweepSeconds = sweepSeconds;
                _columnJitter = columnJitter;
                _shardJitter = shardJitter;
            }
        }

        /// <summary>창 하나의 연출 상태</summary>
        private class WindowState
        {
            public List<HologramShardMesh> Meshes { get; } = new List<HologramShardMesh>();
            public bool Playing { get; set; }
            public Motion Motion { get; set; }
            public bool Backward { get; set; }
            public float Time { get; set; }
            public Vector2 Origin { get; set; }
            public Rect Bounds { get; set; }
            public Rect OtherBounds { get; set; }
            public Canvas Canvas { get; set; }
            public Vector2 Cell { get; set; } = Vector2.one;
            public int Rows { get; set; } = 1;
            public Vector4 Size { get; set; }
            public Vector4 Timing { get; set; }
            public Action Done { get; set; }

            public float Length => Timing.x + Timing.y + Timing.z + Timing.w;
        }

        /// <summary>작은 창 번호</summary>
        public const int SMALL = 0;

        /// <summary>큰 창 번호</summary>
        public const int BIG = 1;

        private static readonly int[] _stateIds = { Shader.PropertyToID("_HoloShardState0"), Shader.PropertyToID("_HoloShardState1") };
        private static readonly int[] _sizeIds = { Shader.PropertyToID("_HoloShardSize0"), Shader.PropertyToID("_HoloShardSize1") };
        private static readonly int[] _timingIds = { Shader.PropertyToID("_HoloShardTiming0"), Shader.PropertyToID("_HoloShardTiming1") };
        private static readonly int[] _spaceIds = { Shader.PropertyToID("_HoloShardSpace0"), Shader.PropertyToID("_HoloShardSpace1") };
        private static readonly int[] _originIds = { Shader.PropertyToID("_HoloShardOrigin0"), Shader.PropertyToID("_HoloShardOrigin1") };
        private static readonly int[] _fromIds = { Shader.PropertyToID("_HoloShardFrom0"), Shader.PropertyToID("_HoloShardFrom1") };
        private static readonly int[] _toIds = { Shader.PropertyToID("_HoloShardTo0"), Shader.PropertyToID("_HoloShardTo1") };
        private static readonly int[] _doorIds = { Shader.PropertyToID("_HoloShardDoor0"), Shader.PropertyToID("_HoloShardDoor1") };

        [Header("연결")]
        [Tooltip("작은 창 뿌리. 이 안의 그림과 글이 작은 창 조각이 된다")]
        [SerializeField] private RectTransform _smallRoot;
        [Tooltip("큰 창 뿌리. 이 안의 그림과 글이 큰 창 조각이 된다")]
        [SerializeField] private RectTransform _bigRoot;
        [Tooltip("기본 UI 재질을 쓰는 그림과 글이 연출 중에 쓸 셰이더 (EyeMaze/UI Hologram Shard)")]
        [SerializeField] private Shader _shardShader;

        [Header("세기")]
        [Tooltip("지금 쓰는 세기")]
        [SerializeField] private Strength _strength = Strength.Medium;
        [SerializeField] private Preset _weak = new Preset(new Vector2(12f, 36f), new Vector2(24f, 64f), 0.14f, 0.24f, 0.03f, 0.02f);
        [SerializeField] private Preset _medium = new Preset(new Vector2(8f, 24f), new Vector2(32f, 96f), 0.12f, 0.22f, 0.05f, 0.04f);
        [SerializeField] private Preset _strong = new Preset(new Vector2(6f, 18f), new Vector2(48f, 144f), 0.10f, 0.22f, 0.08f, 0.06f);
        [Tooltip("작은 창만 켜고 끌 때 아래 줄에서 위 줄까지 훑는 시간 (초). 줄이 적어 큰 창보다 짧게 한다")]
        [SerializeField] private float _smallSweepSeconds = 0.14f;

        [Header("펼치기와 접기")]
        [Tooltip("조각 하나가 제자리와 출입구(작은 창 왼쪽 위 모서리) 사이를 나는 시간 (초). 비워지는 창과 채워지는 창에 한 번씩 쓴다")]
        [SerializeField] private float _morphShardSeconds = 0.42f;
        [Tooltip("차례가 가장 빠른 조각부터 가장 늦은 조각까지 차례를 벌리는 시간 (초)")]
        [SerializeField] private float _morphSweepSeconds = 1.344f;
        [Tooltip("조각마다 시작이 어긋나는 최대 시간 (초)")]
        [SerializeField] private float _morphJitterSeconds = 0.168f;

        [Header("상태")]
        private readonly WindowState[] _windows = { new WindowState(), new WindowState() };
        private readonly Dictionary<Material, Material> _shardMaterials = new Dictionary<Material, Material>();
        private readonly List<HologramShardMesh> _found = new List<HologramShardMesh>();
        private readonly List<Graphic> _graphics = new List<Graphic>();
        private readonly Vector3[] _corners = new Vector3[4];
        private Shader _defaultShader;

        void Awake()
        {
            _defaultShader = Canvas.GetDefaultCanvasMaterial().shader;
            BindWindow(SMALL);
            BindWindow(BIG);
        }

        void OnDestroy()
        {
            foreach (Material material in _shardMaterials.Values) Destroy(material);
            _shardMaterials.Clear();
        }

        /// <summary>
        /// 창이 조각 연출 중인지 돌려준다.
        /// window(창 번호)를 사용하며, 연출 중이면 true를 반환한다.
        /// </summary>
        public bool IsPlaying(int window)
        {
            return _windows[window].Playing;
        }

        /// <summary>
        /// 창 안의 그림과 글이 지금 메시를 잘라야 하는지 돌려준다. 연출 중일 때만 자른다.
        /// window(창 번호)를 사용하며, 잘라야 하면 true를 반환한다.
        /// </summary>
        public bool IsSplitting(int window)
        {
            return _windows[window].Playing;
        }

        /// <summary>
        /// 월드 자리를 창 뿌리 자리로 바꾸는 행렬을 돌려준다. 조각 격자는 창 뿌리 자리에서 잡는다.
        /// window(창 번호)를 사용하며, 창 뿌리의 worldToLocalMatrix를 반환한다.
        /// </summary>
        public Matrix4x4 GridMatrix(int window)
        {
            return RootOf(window).worldToLocalMatrix;
        }

        /// <summary>
        /// 조각 격자의 왼쪽 아래 자리를 돌려준다.
        /// window(창 번호)를 사용하며, 창 뿌리 자리의 격자 시작점을 반환한다.
        /// </summary>
        public Vector2 GridOrigin(int window)
        {
            return _windows[window].Origin;
        }

        /// <summary>
        /// 조각 하나의 크기를 돌려준다.
        /// window(창 번호)를 사용하며, 창 뿌리 자리의 조각 폭과 높이를 반환한다.
        /// </summary>
        public Vector2 CellSize(int window)
        {
            return _windows[window].Cell;
        }

        /// <summary>
        /// 연출 동안 쓸 재질을 돌려준다. 기본 UI 재질이면 같은 설정의 조각 셰이더 재질을 만들어 돌려주고, 그 밖의 재질은 그대로 돌려준다.
        /// baseMaterial과 _shardShader를 사용하며, 만든 재질은 _shardMaterials에 둔다.
        /// </summary>
        public Material ShardMaterial(Material baseMaterial)
        {
            if (baseMaterial == null || baseMaterial.shader != _defaultShader) return baseMaterial;
            if (!_shardMaterials.TryGetValue(baseMaterial, out Material material))
            {
                material = new Material(_shardShader) { name = baseMaterial.name + " (조각)" };
                material.CopyPropertiesFromMaterial(baseMaterial);
                _shardMaterials[baseMaterial] = material;
            }
            return material;
        }

        /// <summary>
        /// 창의 조각 연출을 시작한다. 같은 창에서 연출 중이었으면 그 연출은 끝내고 새로 시작한다.
        /// window(창 번호), motion, delay(시작까지 기다리는 초), done(끝나면 부를 일)을 사용하며, 창의 연출 상태와 셰이더 전역 값을 바꾼다.
        /// </summary>
        public void Play(int window, Motion motion, float delay, Action done)
        {
            WindowState state = _windows[window];
            Preset preset = CurrentPreset;
            Rect bounds = BoundsOf(window);
            state.Bounds = bounds;
            state.OtherBounds = BoundsOf(1 - window);
            state.Cell = preset.CellSize;
            state.Origin = bounds.min;
            state.Rows = Mathf.Max(1, Mathf.CeilToInt(bounds.height / state.Cell.y));
            state.Size = new Vector4(state.Cell.x, state.Cell.y, preset.Distance.x, preset.Distance.y);
            state.Timing = TimingOf(window, motion);
            state.Motion = motion;
            state.Backward = false;
            state.Time = -delay;
            state.Done = done;
            state.Playing = true;
            Push(window);
            Refresh(window);
        }

        /// <summary>
        /// 연출 중인 움직임을 지금 모습에서 거꾸로 돌린다. 올라옴과 내려감은 서로 바꾸고, 두 창 사이 움직임은 거꾸로 재생 표시를 바꾼다. 시작을 기다리는 중이었으면 다음 프레임에 바로 끝난다.
        /// window(창 번호), done(끝나면 부를 일)을 사용하며, 연출 중이 아니면 아무것도 바꾸지 않고 false를 반환한다.
        /// </summary>
        public bool Reverse(int window, Action done)
        {
            WindowState state = _windows[window];
            if (!state.Playing) return false;
            // 접기는 펼치기를 거꾸로 돌린 것이 아니어서, 두 창 사이 움직임은 움직임을 그대로 두고 시간만 거꾸로 돌린다.
            if (IsMorph(state.Motion)) state.Backward = !state.Backward;
            else state.Motion = Opposite(state.Motion);
            state.Time = state.Length - state.Time;
            state.Done = done;
            Push(window);
            return true;
        }

        /// <summary>
        /// 창의 조각 연출을 바로 끝내고 원래 메시와 재질로 돌린다. 끝날 때 부를 일은 부르지 않는다.
        /// window(창 번호)를 사용하며, 창의 연출 상태를 비운다.
        /// </summary>
        public void Stop(int window)
        {
            WindowState state = _windows[window];
            if (!state.Playing) return;
            state.Playing = false;
            state.Done = null;
            Refresh(window);
        }

        /// <summary>
        /// 연출 시간을 흘린다. 끝난 연출은 끝날 때 부를 일을 먼저 부른 뒤 원래 메시와 재질로 돌린다.
        /// dt(멈추지 않는 시간의 프레임 간격)를 사용하며, 창마다 연출 시간과 셰이더 전역 값을 바꾼다.
        /// </summary>
        public void Tick(float dt)
        {
            for (int i = 0; i < _windows.Length; i++)
            {
                WindowState state = _windows[i];
                if (!state.Playing) continue;
                state.Time += dt;
                Push(i);
                if (state.Time < state.Length) continue;
                state.Playing = false;
                Action done = state.Done;
                state.Done = null;
                // 사라지는 연출은 창을 먼저 감춘 뒤 원래 메시로 돌려야 다 그려진 창이 한 장 비치지 않는다.
                done?.Invoke();
                Refresh(i);
            }
        }

        /// <summary>지금 세기의 값</summary>
        private Preset CurrentPreset => _strength == Strength.Weak ? _weak : _strength == Strength.Strong ? _strong : _medium;

        /// <summary>
        /// 움직임을 시간 거꾸로 돌린 움직임을 돌려준다.
        /// motion을 사용하며, 홀수 움직임과 바로 뒤 짝수 움직임을 서로 바꿔 반환한다.
        /// </summary>
        private static Motion Opposite(Motion motion)
        {
            int value = (int)motion;
            return (Motion)(value % 2 == 1 ? value + 1 : value - 1);
        }

        /// <summary>
        /// 움직임이 두 창 사이를 오가는 움직임인지 돌려준다.
        /// motion을 사용하며, 퍼짐이나 모임이면 true를 반환한다.
        /// </summary>
        private static bool IsMorph(Motion motion)
        {
            return motion != Motion.Rise && motion != Motion.Sink;
        }

        /// <summary>
        /// 창 번호의 뿌리를 돌려준다.
        /// window(창 번호)를 사용하며, _smallRoot 또는 _bigRoot를 반환한다.
        /// </summary>
        private RectTransform RootOf(int window)
        {
            return window == SMALL ? _smallRoot : _bigRoot;
        }

        /// <summary>
        /// 창 안의 조각 부품을 모아 이 창에 묶고, 창이 있는 캔버스들이 정점에 조각 자리를 실을 수 있게 한다.
        /// 조각 부품이 없는 그림이나 글이 있으면 경고를 남긴다.
        /// window(창 번호)를 사용하며, 창의 Meshes와 캔버스의 additionalShaderChannels를 바꾼다.
        /// </summary>
        private void BindWindow(int window)
        {
            RectTransform root = RootOf(window);
            WindowState state = _windows[window];
            root.GetComponentsInChildren(true, state.Meshes);
            foreach (HologramShardMesh mesh in state.Meshes) mesh.Bind(this, window);
            // 창 안 그림의 정점은 가장 가까운 캔버스 자리로 그려진다.
            state.Canvas = root.GetComponentInParent<Canvas>(true);
            foreach (Canvas canvas in root.GetComponentsInParent<Canvas>(true))
            {
                canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            }
            root.GetComponentsInChildren(true, _graphics);
            foreach (Graphic graphic in _graphics)
            {
                if (graphic.GetComponent<HologramShardMesh>() == null)
                {
                    Debug.LogWarning($"[HologramShards] {graphic.name}에 HologramShardMesh가 없어 조각 연출 없이 보인다.", graphic);
                }
            }
        }

        /// <summary>
        /// 창 안에서 지금 보이는 그림과 글이 차지하는 사각형을 창 뿌리 자리로 구한다. 조각 격자는 이 사각형의 왼쪽 아래에서 시작한다.
        /// window(창 번호)를 사용하며, 사각형을 반환한다. 보이는 것이 없으면 창 뿌리의 사각형을 반환한다.
        /// </summary>
        private Rect BoundsOf(int window)
        {
            RectTransform root = RootOf(window);
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            root.GetComponentsInChildren(false, _found);
            foreach (HologramShardMesh mesh in _found)
            {
                ((RectTransform)mesh.transform).GetWorldCorners(_corners);
                foreach (Vector3 corner in _corners)
                {
                    Vector2 p = toRoot.MultiplyPoint3x4(corner);
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
            }
            if (min.x > max.x) return root.rect;
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// 움직임의 시간 값을 구한다. 두 창 사이를 오갈 때는 두 창이 같은 값을 써서 비워지는 창의 조각이 출입구에 닿을 때 채워지는 창의 조각이 나온다.
        /// window(창 번호), motion, 지금 세기 값, 펼치기와 접기 값을 사용하며, (조각 하나, 훑기, 어긋남, 조각 어긋남) 초를 반환한다. 오갈 때는 넷째 값이 출입구에서 제자리까지 나는 시간이다.
        /// </summary>
        private Vector4 TimingOf(int window, Motion motion)
        {
            if (IsMorph(motion)) return new Vector4(_morphShardSeconds, _morphSweepSeconds, _morphJitterSeconds, _morphShardSeconds);
            Preset preset = CurrentPreset;
            float sweep = window == SMALL ? _smallSweepSeconds : preset.SweepSeconds;
            return new Vector4(preset.ShardSeconds, sweep, preset.ColumnJitter, preset.ShardJitter);
        }

        /// <summary>
        /// 창의 연출 값을 셰이더 전역 값으로 넘긴다. 두 창 사이를 오갈 때 쓰는 두 창의 사각형과 출입구는 창이 움직여도 맞도록 매번 캔버스 자리로 다시 구한다.
        /// window(창 번호)와 두 창의 연출 상태, 자리를 사용하며, 셰이더 전역 값을 바꾼다.
        /// </summary>
        private void Push(int window)
        {
            WindowState state = _windows[window];
            Shader.SetGlobalVector(_stateIds[window], new Vector4(state.Time, (int)state.Motion, state.Rows, state.Backward ? 1f : 0f));
            Shader.SetGlobalVector(_sizeIds[window], state.Size);
            Shader.SetGlobalVector(_timingIds[window], state.Timing);
            if (!IsMorph(state.Motion)) return;

            Matrix4x4 toCanvas = state.Canvas.transform.worldToLocalMatrix * RootOf(window).localToWorldMatrix;
            Matrix4x4 otherToCanvas = state.Canvas.transform.worldToLocalMatrix * RootOf(1 - window).localToWorldMatrix;
            Shader.SetGlobalVector(_spaceIds[window], new Vector4(toCanvas.m00, toCanvas.m11, toCanvas.m03, toCanvas.m13));
            Shader.SetGlobalVector(_originIds[window], state.Origin);
            Shader.SetGlobalVector(_fromIds[window], RectVector(toCanvas, state.Bounds));
            Shader.SetGlobalVector(_toIds[window], RectVector(otherToCanvas, state.OtherBounds));
            // 출입구는 광학 판 번짐 여백을 뺀 작은 창 뿌리 칸의 왼쪽 위 모서리다.
            Matrix4x4 smallToCanvas = window == SMALL ? toCanvas : otherToCanvas;
            Rect smallRect = _smallRoot.rect;
            Shader.SetGlobalVector(_doorIds[window], smallToCanvas.MultiplyPoint3x4(new Vector2(smallRect.xMin, smallRect.yMax)));
        }

        /// <summary>
        /// 사각형을 다른 자리로 옮겨 셰이더에 넘길 값으로 만든다.
        /// matrix(옮기는 행렬), rect를 사용하며, (왼쪽 아래 x, y, 폭, 높이)를 반환한다.
        /// </summary>
        private static Vector4 RectVector(Matrix4x4 matrix, Rect rect)
        {
            Vector2 a = matrix.MultiplyPoint3x4(rect.min);
            Vector2 b = matrix.MultiplyPoint3x4(rect.max);
            Vector2 min = Vector2.Min(a, b);
            Vector2 max = Vector2.Max(a, b);
            return new Vector4(min.x, min.y, max.x - min.x, max.y - min.y);
        }

        /// <summary>
        /// 창 안의 조각 부품 모두가 메시와 재질을 다시 만들게 한다.
        /// window(창 번호)를 사용하며, 창 안 그림과 글의 메시와 재질을 다시 그릴 대상으로 표시한다.
        /// </summary>
        private void Refresh(int window)
        {
            foreach (HologramShardMesh mesh in _windows[window].Meshes)
            {
                if (mesh != null) mesh.Refresh();
            }
        }
    }
}

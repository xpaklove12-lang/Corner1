using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>
    /// 홍채 = 원형 미로. 바깥 고리(0)에서 안쪽 고리로 들어가 동공(진심)에 닿으면 끝.
    /// 고리는 층(MazeLayer)으로 묶이고, 층 사이에는 문(MazeGate)이 하나씩 있다.
    /// 벽(MazeWall)은 전부 Hierarchy의 GameObject이며, 벽 오브젝트를 끄면 그 자리가 길이 된다.
    /// 좌표: ring(0 = 가장 바깥) / sector(0 ~ sectors-1, 반시계 방향).
    /// 벽, 문, 기억 조각의 sector는 자기 층 기준(로컬)이고, 시선 커서의 sector는 화면 기준(월드)이다.
    /// </summary>
    [ExecuteAlways]
    public class IrisMaze : MonoBehaviour
    {
        [Header("모양")]
        [SerializeField, FormerlySerializedAs("rings"), Range(2, 12)] private int _rings = 6;
        [SerializeField, FormerlySerializedAs("sectors"), Range(6, 32)] private int _sectors = 16;
        [SerializeField, FormerlySerializedAs("ringsPerLayer"), Range(1, 4)] private int _ringsPerLayer = 2;
        [SerializeField, FormerlySerializedAs("outerRadius")] private float _outerRadius = 3f;
        [SerializeField, FormerlySerializedAs("innerRadius")] private float _innerRadius = 0.9f;

        [Header("그리기")]
        [SerializeField, FormerlySerializedAs("lineMaterial")] private Material _lineMaterial;
        // 벽에만 쓰는 결 재질
        [Tooltip("미로 벽에만 쓰는 재질. 결 그림을 벽 길이 방향으로 반복해 입힌다. 연출 선은 선 재질을 쓴다")]
        [SerializeField] private Material _wallMaterial;
        // 벽 결 그림이 반복되는 길이
        [Tooltip("벽 결 그림 한 장이 벽 굵기의 몇 배 길이마다 반복되는지. 그림의 가로 ÷ 세로와 같게 두면 결이 늘어나거나 눌리지 않는다")]
        [SerializeField, Min(0.1f)] private float _wallTextureLength = 8.6429f;
        // 문 선에 쓰는 결 띠 재질
        [Tooltip("미로 문 선에 쓰는 재질. Play 중 결 띠 그림을 문 길이 방향으로 반복하고 양 끝에 끝 그림을 입히며, 밝은 마디만 문 색으로 물든다")]
        [SerializeField] private Material _gateMaterial;
        // 결 벽이 바탕색에 끝까지 녹게 하는 투명도 시작점
        [Tooltip("깊이 사이에서 결 벽이 바탕색에 녹을 때, 보이는 정도가 이 값 아래로 내려가면 투명도도 함께 줄인다. 결 그림은 바탕색에 곱해지면 바탕보다 어둡게 남기 때문이다")]
        [SerializeField, Range(0.01f, 1f)] private float _wallFadeAlphaBelow = 0.3f;
        [SerializeField, FormerlySerializedAs("wallWidth")] private float _wallWidth = 0.05f;
        [SerializeField, FormerlySerializedAs("wallColorBase")] private Color _wallColorBase = new Color(0.96f, 0.86f, 0.66f, 1f);
        [Tooltip("디렉터가 모드에 따라 바꾼다 (대화 중엔 흐리게, 들여다볼 땐 선명하게)")]
        [SerializeField, FormerlySerializedAs("wallAlpha"), Range(0f, 1f)] private float _wallAlpha = 1f;
        [Tooltip("초점. 0이면 벽이 굵고 흐릿하게, 1이면 선명하게")]
        [SerializeField, FormerlySerializedAs("focus"), Range(0f, 1f)] private float _focus = 1f;

        [Header("생성")]
        [SerializeField, FormerlySerializedAs("seed")] private int _seed = 7;
        [Tooltip("막다른 길을 줄이기 위해 추가로 뚫는 벽 비율")]
        [SerializeField, FormerlySerializedAs("loopChance"), Range(0f, 0.4f)] private float _loopChance = 0.08f;
        // 심연으로 가는 동공 입구를 빨간 문으로 그리는 색 추가
        [Tooltip("심연으로 가는 동공 입구(마지막 문)의 잠긴 색. 깊이 옵션을 켠 미로의 동공 입구는 이 색 대신 깊이 문 색을 쓴다")]
        [SerializeField] private Color _abyssGateColor = new Color(0.975f, 0.335f, 0.335f, 1f);
        [Tooltip("심연으로 가는 동공 입구의 잠긴 굵기 배율. 1이 다른 문과 같은 굵기")]
        [SerializeField, Range(0.3f, 1f)] private float _abyssGateWidthScale = 0.8f;
        // 동공 입구를 문 플래그로 열게 하며 동공 입구의 동공 크기 조건을 지움

        [Header("상처 무늬")]
        [Tooltip("드러난 상처(숨은 무늬 벽)의 색. 보통 벽과 구분되게 칠한다")]
        [SerializeField] private Color _hiddenWallColor = new Color(0.95f, 0.35f, 0.42f, 1f);
        [Tooltip("드러난 상처의 굵기 배율 (보통 벽 = 1)")]
        [SerializeField] private float _hiddenWallWidthScale = 1.6f;
        [Tooltip("상처가 드러나는 순간 밝게 번쩍였다가 가라앉는 시간(초)")]
        [SerializeField] private float _hiddenWallFlashSeconds = 1.2f;
        [Tooltip("상처가 다 드러났을 때 보통 벽의 밝기. 낮을수록 상처 무늬가 또렷하게 떠오른다")]
        [SerializeField, Range(0f, 1f)] private float _revealedNormalWallAlpha = 0.35f;
        [Tooltip("보통 벽이 어두워질 때 섞는 바탕색. 투명도 대신 이 색으로 섞어 벽이 만나는 곳이 겹쳐 밝아지지 않게 한다. 미로 바탕색에 맞춘다")]
        [SerializeField] private Color _wallDimColor = new Color(0.13f, 0.13f, 0.145f, 1f);
        [Tooltip("파편을 읽어 새 상처가 생길 때, 금 하나가 끝까지 번지는 시간(초)")]
        [SerializeField] private float _scarCarveSeconds = 0.5f;
        [Tooltip("새 상처가 동공 쪽부터 가장 바깥까지 번져 나가는 데 걸리는 시간(초)")]
        [SerializeField] private float _scarSpreadSeconds = 0.8f;
        [Tooltip("새겨진 상처가 다 그려진 뒤 보이는 채로 머무는 시간(초)")]
        [SerializeField] private float _scarGlimpseSeconds = 0.6f;
        [Tooltip("머문 뒤 상처가 다시 보이지 않게 가라앉는 시간(초)")]
        [SerializeField] private float _scarFadeSeconds = 0.8f;
        [Tooltip("부딪혀 찾아낸 상처가 금 가듯 그려지는 시간(초)")]
        [SerializeField] private float _scarDiscoverSeconds = 0.25f;

        [Header("문 먼지")]
        [Tooltip("열쇠로 연 문이 먼지가 되어 사라지는 장면의 길이(초)")]
        [SerializeField, Min(0.05f)] private float _dustSeconds = 1.4f;
        [Tooltip("먼지 알갱이의 색")]
        [SerializeField] private Color _dustColor = new Color(0.8f, 1f, 0.85f, 1f);
        [Tooltip("먼지 알갱이 수")]
        [SerializeField, Range(4, 200)] private int _dustCount = 80;
        [Tooltip("먼지가 흩어지는 속도")]
        [SerializeField, Min(0f)] private float _dustSpeed = 0.1f;
        [Tooltip("먼지가 아래로 가라앉는 정도(중력 배율)")]
        [SerializeField, Min(0f)] private float _dustFall = 0.015f;

        [Header("깊이")]
        [Tooltip("켜면 층 하나를 깊이 하나로 보고, 지금 깊이의 층만 미로 전체 크기로 보인다. 동공에 닿으면 다음 깊이로 파고든다")]
        [SerializeField] private bool _depthMode;
        [Tooltip("깊이 하나에 들어가는 층 수. 깊이 안의 층 사이는 잠기지 않은 통로이고, 잠긴 문은 깊이 경계에만 생긴다")]
        [SerializeField, Range(1, 4)] private int _layersPerDepth = 1;
        [Tooltip("깊이마다의 모양. 0번이 가장 바깥 깊이다. 칸이 없는 깊이는 위의 기본 벽 색과 굵기를 쓴다")]
        [SerializeField] private MazeDepthLook[] _depthLooks = new MazeDepthLook[0];
        [Tooltip("깊이 옵션을 켠 미로의 잠긴 문 색. 마지막 깊이의 동공 입구를 포함한 모든 깊이 문을 이 색으로 칠한다")]
        [SerializeField] private Color _depthGateColor = new Color(1f, 0.86f, 0.2f, 1f);
        [Tooltip("에디트 모드에서 볼 깊이. Play에는 쓰지 않는다")]
        [SerializeField, Min(0)] private int _editDepth;

        [Header("연결")]
        [SerializeField, FormerlySerializedAs("person")] private Person _person;

        // 층 문과 동공 입구를 여는 플래그 목록. 0번이 1층으로 들어가는 문이고, 층 문 수 번째 칸이 동공 입구다.
        [NonSerialized] private readonly List<string> _gateFlags = new List<string>();
        // 문 플래그가 빠졌다고 이미 알린 칸. 깜빡일 때마다 같은 경고를 반복하지 않는다.
        [NonSerialized] private readonly HashSet<int> _warnedGateFlags = new HashSet<int>();
        // 열쇠로 열어 먼지로 사라진 문의 고리. 벽을 다시 만들어 문 오브젝트가 바뀌어도 고리로 기억한다.
        [NonSerialized] private readonly HashSet<int> _dissolvedGateRings = new HashSet<int>();
        // 층 구조와 홍채 무늬, 정해 둔 구조 씨앗을 계획하는 곳
        [NonSerialized] private MazeLayerPlanner _planner;
        // 지금 복잡도 단계
        [NonSerialized] private int _complexityStage;
        [NonSerialized] private float _hiddenWallAlpha;
        // 지금 미로에 무늬 벽이 있는지
        [NonSerialized] private bool _hasPattern;
        // 부딪혀 찾아낸 상처 자리 (종류, 고리, 층 기준 칸). 층을 다시 만들어도 남는다.
        [NonSerialized] private readonly HashSet<(MazeWall.Kind, int, int)> _discovered = new HashSet<(MazeWall.Kind, int, int)>();
        // Play 중 지금 깊이와, 파고드는 동안 지금 깊이의 미로를 흐리게 하는 배율
        [NonSerialized] private int _depth;
        [NonSerialized] private float _depthFade = 1f;
        // 새 깊이에 들어오는 동안 눈 속 바탕색이 앞 깊이 색에서 새 깊이 색으로 바뀐 정도(1이면 다 바뀜)
        [NonSerialized] private float _depthArrive = 1f;
        // 디렉터가 넘긴 지금 상대의 핵심 감정 색(넘기기 전이면 null)
        [NonSerialized] private Color? _emotionTint;

        public int Rings => _rings;
        public int Sectors => _sectors;
        public float OuterRadius => _outerRadius;
        public float InnerRadius => _innerRadius;
        public int Seed => _seed;
        /// <summary>한 층이 담는 고리 수</summary>
        public int RingsPerLayer => _ringsPerLayer;
        /// <summary>막다른 길을 줄이기 위해 추가로 뚫는 벽 비율</summary>
        public float LoopChance => _loopChance;
        private MazeLayerPlanner Planner => _planner ??= new MazeLayerPlanner(this);
        public float WallAlpha { get => _wallAlpha; set => _wallAlpha = value; }
        public float Focus { get => _focus; set => _focus = value; }
        public Person Person => _person;
        /// <summary>켜져 있으면 조건과 상관없이 모든 층 문을 지나갈 수 있다. 테스트 씬에서 쓴다.</summary>
        public bool OpenAllGates { get; set; }
        /// <summary>무늬 장이 모두 막히기까지의 단계 수. 다음 Generate부터 무늬 장을 이 수만큼 나눠 막는다. 0이면 무늬를 쓰지 않는다.</summary>
        public int ComplexityStages { get => Planner.ComplexityStages; set => Planner.ComplexityStages = value; }
        /// <summary>지금 복잡도 단계. 이 단계 이하에서 막히는 무늬 벽이 켜져 있다.</summary>
        public int ComplexityStage => _complexityStage;
        /// <summary>무늬 벽(숨은 벽)의 표시 투명도(0~1). 판정에는 쓰지 않는다.</summary>
        public float HiddenWallAlpha { get => _hiddenWallAlpha; set => _hiddenWallAlpha = Mathf.Clamp01(value); }
        /// <summary>보통 벽에 곱하는 밝기. 무늬가 있으면 숨은 벽이 드러나는 만큼 어두워져 무늬가 떠오른다.</summary>
        public float NormalWallAlpha => _hasPattern ? Mathf.Lerp(1f, _revealedNormalWallAlpha, _hiddenWallAlpha) : 1f;
        /// <summary>보통 벽이 어두워질 때 섞는 바탕색</summary>
        public Color WallDimColor => DepthBackground ?? _wallDimColor;
        // 연출 오브젝트가 같은 선 재질을 쓰도록 공개
        public Material LineMaterial => _lineMaterial;
        /// <summary>미로 벽에만 쓰는 결 재질</summary>
        public Material WallMaterial => _wallMaterial;
        /// <summary>벽 결 그림 한 장이 벽 굵기의 몇 배 길이마다 반복되는지</summary>
        public float WallTextureLength => _wallTextureLength;
        public Material GateMaterial => _gateMaterial;

        // 결 벽이 바탕색에 녹을 때의 투명도 계산
        /// <summary>
        /// 결 벽이 바탕색에 녹는 동안 곱할 투명도를 계산한다. 거의 다 녹았을 때만 투명해져 바탕보다 어두운 자국이 남지 않는다.
        /// shown(0 = 다 녹음, 1 = 다 보임)과 _wallFadeAlphaBelow를 사용하며, 0~1 값을 반환한다.
        /// </summary>
        public float WallFadeAlpha(float shown) => Mathf.Clamp01(shown / _wallFadeAlphaBelow);
        /// <summary>열쇠로 연 문이 먼지가 되어 사라지는 장면의 길이(초)</summary>
        public float DustSeconds => _dustSeconds;
        /// <summary>문 먼지 알갱이의 색</summary>
        public Color DustColor => _dustColor;
        /// <summary>문 먼지 알갱이 수</summary>
        public int DustCount => _dustCount;
        /// <summary>문 먼지가 흩어지는 속도</summary>
        public float DustSpeed => _dustSpeed;
        /// <summary>문 먼지가 아래로 가라앉는 정도(중력 배율)</summary>
        public float DustFall => _dustFall;

        /// <summary>층 하나를 깊이 하나로 보여 주는지</summary>
        public bool DepthMode => _depthMode;
        /// <summary>지금 깊이(0 = 가장 바깥). 깊이 옵션이 꺼져 있으면 늘 0이다. 에디트 모드에서는 미리보기 깊이다.</summary>
        public int Depth
        {
            get => !_depthMode ? 0 : Mathf.Clamp(Application.isPlaying ? _depth : _editDepth, 0, DepthCount - 1);
            set => _depth = Mathf.Clamp(value, 0, DepthCount - 1);
        }
        /// <summary>층 문과 동공 입구를 합한 잠긴 문 수. 깊이 옵션을 켜면 깊이 경계의 문과 동공 입구를 센다.</summary>
        public int GateCount => _depthMode ? DepthCount : LayerCount;
        /// <summary>깊이 수. 깊이 옵션이 꺼져 있으면 1이다.</summary>
        public int DepthCount => _depthMode ? Mathf.CeilToInt(LayerCount / (float)_layersPerDepth) : 1;
        /// <summary>지금 깊이의 미로가 보이는 정도(0~1). 0이면 벽과 문이 바탕색에 녹아 보이지 않는다. 파고드는 장면이 바꾼다.</summary>
        public float DepthFade { get => _depthFade; set => _depthFade = Mathf.Clamp01(value); }
        /// <summary>새 깊이에 들어오는 동안 눈 속 바탕색이 새 깊이 색으로 바뀐 정도(0~1). 파고드는 장면이 바꾼다.</summary>
        public float DepthArrive { get => _depthArrive; set => _depthArrive = Mathf.Clamp01(value); }
        /// <summary>
        /// 지금 눈 속 바탕색. 깊이 옵션이 꺼져 있거나 깊이 모양이 없으면 null이다. 새 깊이에 들어오는 동안에는 앞 깊이 색에서 새 깊이 색으로 바뀌어 간다.
        /// </summary>
        public Color? DepthBackground
        {
            get
            {
                if (CurrentLook == null) return null;
                Color now = CurrentLook.BackgroundColor;
                int before = Depth - 1;
                if (_depthArrive >= 1f || before < 0 || before >= _depthLooks.Length) return now;
                return Color.Lerp(_depthLooks[before].BackgroundColor, now, _depthArrive);
            }
        }
        /// <summary>지금 깊이의 가장 바깥 고리. 깊이 옵션이 꺼져 있으면 0이다.</summary>
        public int DepthFirstRing => Depth * _layersPerDepth * _ringsPerLayer;
        /// <summary>지금 깊이의 가장 안쪽 고리. 깊이 옵션이 꺼져 있으면 마지막 고리다.</summary>
        public int DepthLastRing => _depthMode ? Mathf.Min(_rings - 1, DepthFirstRing + _layersPerDepth * _ringsPerLayer - 1) : _rings - 1;
        /// <summary>지금 깊이 안쪽에 파고들 깊이가 더 있는지</summary>
        public bool HasDeeperDepth => _depthMode && Depth < DepthCount - 1;
        /// <summary>지금 깊이의 모양. 깊이 옵션이 꺼져 있거나 칸이 없으면 null이다.</summary>
        public MazeDepthLook CurrentLook => _depthMode && Depth < _depthLooks.Length ? _depthLooks[Depth] : null;
        // 지금 깊이에 보이는 고리 수
        private int ShownRings => DepthLastRing - DepthFirstRing + 1;

        public float FocusAlpha => Mathf.Lerp(0.12f, 1f, _focus * _focus);
        public Color WallColor
        {
            get
            {
                Color c = CurrentLook != null ? WithEmotion(CurrentLook.WallColor, CurrentLook.EmotionAmount) : _wallColorBase;
                return new Color(c.r, c.g, c.b, c.a * _wallAlpha * FocusAlpha);
            }
        }
        /// <summary>지금 상대의 핵심 감정 색. 디렉터가 Play 중에 넘기며, 넘기기 전이면 null이다. 깊이 모양의 감정 색 세기만큼 벽 색에 섞인다.</summary>
        public Color? EmotionTint { get => _emotionTint; set => _emotionTint = value; }
        /// <summary>드러난 숨은 벽의 색. 보통 벽처럼 모드 투명도와 초점을 곱한다.</summary>
        public Color HiddenWallColor => new Color(_hiddenWallColor.r, _hiddenWallColor.g, _hiddenWallColor.b, _hiddenWallColor.a * _wallAlpha * FocusAlpha);
        public float HiddenWallWidthScale => _hiddenWallWidthScale;
        public float HiddenWallFlashSeconds => _hiddenWallFlashSeconds;
        public float ScarGlimpseSeconds => _scarGlimpseSeconds;
        public float ScarFadeSeconds => _scarFadeSeconds;
        public float WallWidthNow => _wallWidth * (1f + (1f - _focus) * 3f) * (CurrentLook != null ? CurrentLook.WallWidthScale : 1f);
        public int GeometryKey => HashCode.Combine(_rings, _sectors, _ringsPerLayer, _outerRadius, _innerRadius, _depthMode, Depth);

        /// <summary>고리 한 칸의 폭. 깊이 옵션이 켜져 있으면 지금 깊이의 고리가 안쪽 반지름부터 바깥 반지름까지 채우는 폭이다.</summary>
        public float RingWidth => (_outerRadius - _innerRadius) / ShownRings;
        public float SectorDeg => 360f / _sectors;
        public int LayerCount => Mathf.CeilToInt(_rings / (float)_ringsPerLayer);
        public MazeLayer[] Layers => GetComponentsInChildren<MazeLayer>(true).OrderBy(l => l.Index).ToArray();
        /// <summary>지금 깊이에 있는 층. 깊이 옵션이 꺼져 있으면 모든 층이다.</summary>
        public MazeLayer[] LayersInDepth => Layers.Where(l => DepthOfLayer(l.Index) == Depth).ToArray();

        void OnValidate() => EyeHooks.Repaint();

        // 좌표 계산

        /// <summary>
        /// 고리의 바깥 반지름을 계산한다.
        /// 고리 번호 r을 사용하며, 반지름을 반환한다.
        /// </summary>
        public float RingOuter(int r) => Mathf.Max(0f, _outerRadius - (r - DepthFirstRing) * RingWidth);

        /// <summary>
        /// 고리의 안쪽 반지름을 계산한다.
        /// 고리 번호 r을 사용하며, 반지름을 반환한다.
        /// </summary>
        public float RingInner(int r) => Mathf.Max(0f, _outerRadius - (r + 1 - DepthFirstRing) * RingWidth);

        /// <summary>
        /// 고리의 가운데 반지름을 계산한다.
        /// 고리 번호 r을 사용하며, 반지름을 반환한다.
        /// </summary>
        public float RingMid(int r) => Mathf.Max(0f, _outerRadius - (r + 0.5f - DepthFirstRing) * RingWidth);

        /// <summary>
        /// 고리가 몇 번째 층에 속하는지 계산한다.
        /// 고리 번호 r을 사용하며, 층 번호를 반환한다.
        /// </summary>
        public int LayerOfRing(int r) => Mathf.Clamp(r / _ringsPerLayer, 0, LayerCount - 1);

        /// <summary>
        /// 층이 몇 번째 깊이에 속하는지 계산한다. 깊이 옵션이 꺼져 있으면 늘 0이다.
        /// 층 번호 layer를 사용하며, 깊이 번호를 반환한다.
        /// </summary>
        public int DepthOfLayer(int layer) => _depthMode ? layer / _layersPerDepth : 0;

        /// <summary>
        /// 고리가 자기 층의 가장 안쪽 고리인지 판단한다.
        /// 고리 번호 r을 사용하며, 마지막 고리면 true를 반환한다.
        /// </summary>
        public bool IsLastRingOfLayer(int r) => r % _ringsPerLayer == _ringsPerLayer - 1 || r == _rings - 1;

        /// <summary>
        /// sector 번호를 0 ~ sectors-1 범위로 감는다.
        /// a를 사용하며, 감긴 sector 번호를 반환한다.
        /// </summary>
        public int Mod(int a) => ((a % _sectors) + _sectors) % _sectors;

        /// <summary>
        /// ring r의 안쪽 원호 벽이 어느 층에 속하는지 계산한다. 층 경계 원호는 안쪽 층 소속이다.
        /// 고리 번호 r을 사용하며, 층 번호를 반환한다.
        /// </summary>
        public int ArcOwner(int r)
        {
            if (r >= _rings - 1) return LayerOfRing(_rings - 1);
            return IsLastRingOfLayer(r) ? LayerOfRing(r) + 1 : LayerOfRing(r);
        }

        /// <summary>
        /// 칸 한가운데의 로컬 좌표를 계산한다.
        /// ring, sector를 사용하며, 미로 기준 로컬 좌표를 반환한다.
        /// </summary>
        public Vector3 CellLocal(int ring, int sector) => Shapes.Polar(RingMid(ring), (sector + 0.5f) * SectorDeg);

        /// <summary>
        /// 반지름이 몇 번째 고리에 있는지 계산한다.
        /// radius를 사용하며, 고리 번호(0 = 가장 바깥)를 반환한다.
        /// </summary>
        public int RingAt(float radius) => Mathf.Clamp(DepthFirstRing + Mathf.FloorToInt((_outerRadius - radius) / RingWidth), DepthFirstRing, _rings - 1);

        /// <summary>
        /// 고리가 지금 깊이에 있는지 판단한다. 깊이 옵션이 꺼져 있으면 늘 true다.
        /// 고리 번호 ring을 사용하며, 지금 깊이의 고리면 true를 반환한다.
        /// </summary>
        public bool InDepth(int ring) => ring >= DepthFirstRing && ring <= DepthLastRing;

        /// <summary>
        /// 고리가 지금 깊이의 가장 안쪽 고리라 안쪽으로 가면 동공인지 판단한다. 깊이 옵션이 꺼져 있으면 마지막 고리다.
        /// 고리 번호 ring을 사용하며, 동공 바로 바깥 고리면 true를 반환한다.
        /// </summary>
        public bool IsPupilRing(int ring) => ring == DepthLastRing;

        /// <summary>
        /// 그 고리의 벽, 문, 파편을 보일지 계산한다. 지금 깊이가 아닌 고리는 0이고, 원호는 지금 깊이의 바깥 테두리도 보인다.
        /// ring과 arc(원호 벽이나 문인지)를 사용하며, 깊이 옵션이 꺼져 있으면 1, 켜져 있으면 0 또는 1을 반환한다.
        /// </summary>
        public float RingVisibility(int ring, bool arc)
        {
            if (!_depthMode) return 1f;
            int outermost = arc ? DepthFirstRing - 1 : DepthFirstRing;
            return ring >= outermost && ring <= DepthLastRing ? 1f : 0f;
        }

        /// <summary>
        /// color에 감정 색을 amount에 감정 색의 투명도를 곱한 만큼 섞는다. 감정 색이 없거나 섞는 양이 0이면 color를 그대로 반환한다.
        /// color, amount(0~1)와 EmotionTint를 사용하며, 섞은 색(투명도는 color 그대로)을 반환한다.
        /// </summary>
        private Color WithEmotion(Color color, float amount)
        {
            if (_emotionTint is not Color tint || amount * tint.a <= 0f) return color;
            return Color.Lerp(color, new Color(tint.r, tint.g, tint.b, color.a), amount * tint.a);
        }

        /// <summary>
        /// 벽이나 문 색을 깊이가 보이는 정도만큼 눈 속 바탕색과 섞는다. 반투명하게 하지 않아 선 끝이 겹치는 곳이 밝게 보이지 않는다.
        /// color와 DepthFade, DepthBackground를 사용하며, 섞은 색(투명도는 그대로)을 반환한다. 깊이 옵션이 꺼져 있으면 그대로 반환한다.
        /// </summary>
        public Color FadeToBackground(Color color)
        {
            if (_depthFade >= 1f || DepthBackground is not Color bg) return color;
            return new Color(Mathf.Lerp(bg.r, color.r, _depthFade), Mathf.Lerp(bg.g, color.g, _depthFade), Mathf.Lerp(bg.b, color.b, _depthFade), color.a);
        }

        /// <summary>
        /// 각도가 화면 기준 몇 번째 sector에 있는지 계산한다.
        /// angleDeg를 사용하며, sector 번호를 반환한다.
        /// </summary>
        public int SectorAt(float angleDeg) => Mod(Mathf.FloorToInt(Mathf.Repeat(angleDeg, 360f) / SectorDeg));

        /// <summary>
        /// 층 번호로 층 오브젝트를 찾는다.
        /// index를 사용하며, 찾은 MazeLayer 또는 null을 반환한다.
        /// </summary>
        public MazeLayer GetLayer(int index)
        {
            foreach (MazeLayer l in GetComponentsInChildren<MazeLayer>(true)) if (l.Index == index) return l;
            return null;
        }

        /// <summary>
        /// 층의 현재 회전량을 가져온다.
        /// layer 번호를 사용하며, 칸 단위 회전량을 반환한다.
        /// </summary>
        public int Offset(int layer)
        {
            MazeLayer l = GetLayer(layer);
            return l != null ? l.Offset : 0;
        }

        // 길 찾기

        /// <summary>
        /// 종류와 위치로 벽을 찾는다.
        /// kind, ring, localSector를 사용하며, 찾은 MazeWall 또는 null을 반환한다.
        /// </summary>
        public MazeWall FindWall(MazeWall.Kind kind, int ring, int localSector)
        {
            foreach (MazeWall w in GetComponentsInChildren<MazeWall>(true))
                if (w.WallKind == kind && w.Ring == ring && w.Sector == localSector) return w;
            return null;
        }

        /// <summary>
        /// 위치로 켜져 있는 문을 찾는다.
        /// ring, localSector를 사용하며, 찾은 MazeGate 또는 null을 반환한다.
        /// </summary>
        public MazeGate FindGate(int ring, int localSector)
        {
            foreach (MazeGate g in GetComponentsInChildren<MazeGate>(true))
                if (g.Ring == ring && g.Sector == localSector && g.gameObject.activeSelf) return g;
            return null;
        }

        /// <summary>
        /// ring r 칸에서 안쪽(r+1)으로 갈 수 있는지 판단한다.
        /// r, worldSector를 사용하며, 열려 있으면 true를 반환하고 그 자리의 문을 gate로 돌려준다.
        /// </summary>
        public bool IsArcOpen(int r, int worldSector, out MazeGate gate)
        {
            // 지금 깊이의 바깥 테두리는 지나갈 수 없어 앞 깊이로 되돌아가지 못한다.
            if (r < DepthFirstRing) { gate = null; return false; }
            int owner = ArcOwner(r);
            int ls = Mod(worldSector - Offset(owner));
            gate = FindGate(r, ls);
            MazeWall w = FindWall(MazeWall.Kind.Arc, r, ls);
            return w == null || !w.gameObject.activeSelf;
        }

        /// <summary>
        /// ring r에서 worldBoundary 칸과 그 다음 칸 사이를 지날 수 있는지 판단한다.
        /// r, worldBoundary를 사용하며, 열려 있으면 true를 반환한다.
        /// </summary>
        public bool IsRadialOpen(int r, int worldBoundary)
        {
            int ls = Mod(worldBoundary - Offset(LayerOfRing(r)));
            MazeWall w = FindWall(MazeWall.Kind.Radial, r, ls);
            return w == null || !w.gameObject.activeSelf;
        }

        /// <summary>
        /// ring r 칸의 안쪽 원호 자리에 켜져 있는 벽을 찾는다.
        /// r, worldSector를 사용하며, 켜진 MazeWall 또는 null을 반환한다.
        /// </summary>
        public MazeWall ArcWallAt(int r, int worldSector)
        {
            MazeWall w = FindWall(MazeWall.Kind.Arc, r, Mod(worldSector - Offset(ArcOwner(r))));
            return w != null && w.gameObject.activeSelf ? w : null;
        }

        /// <summary>
        /// ring r에서 worldBoundary 칸과 그 다음 칸 사이에 켜져 있는 벽을 찾는다.
        /// r, worldBoundary를 사용하며, 켜진 MazeWall 또는 null을 반환한다.
        /// </summary>
        public MazeWall RadialWallAt(int r, int worldBoundary)
        {
            MazeWall w = FindWall(MazeWall.Kind.Radial, r, Mod(worldBoundary - Offset(LayerOfRing(r))));
            return w != null && w.gameObject.activeSelf ? w : null;
        }

        // 상처

        /// <summary>
        /// 시선이 부딪힌 숨은 상처를 찾아낸 것으로 기록하고, 금이 번지듯 드러낸다. 찾아낸 상처는 리셋 전까지 보인다.
        /// 층을 다시 만들어도 같은 자리의 상처가 다시 보이도록 자리로 기억한다.
        /// w를 사용하며, 새로 찾아냈으면 true를 반환하고 _discovered와 벽의 표시 상태를 바꾼다.
        /// </summary>
        public bool Discover(MazeWall w)
        {
            if (w == null || !w.IsHidden || w.Discovered) return false;
            _discovered.Add((w.WallKind, w.Ring, w.Sector));
            w.Discovered = true;
            w.Carve(0f, _scarDiscoverSeconds);
            w.Flash();
            return true;
        }

        /// <summary>
        /// 찾아낸 상처 기록을 모두 지우고 다시 숨긴다. 리셋할 때 쓴다.
        /// 입력값은 없으며, _discovered와 벽의 Discovered를 바꾼다.
        /// </summary>
        public void ClearDiscovered()
        {
            _discovered.Clear();
            foreach (MazeWall w in GetComponentsInChildren<MazeWall>(true)) w.Discovered = false;
        }

        /// <summary>
        /// 상처가 새겨질 때 동공에서 바깥으로 번져 나가도록, 벽 자리에 따라 새김을 늦출 시간을 계산한다.
        /// w의 고리와 _scarSpreadSeconds를 사용하며, 늦출 초를 반환한다.
        /// </summary>
        private float CarveDelay(MazeWall w)
        {
            float t = Mathf.InverseLerp(_innerRadius, _outerRadius, RingMid(w.Ring));
            return t * _scarSpreadSeconds;
        }

        // 생성

        /// <summary>
        /// 층 문과 동공 입구를 여는 플래그 목록을 정한다. 다음 Generate부터 문을 만들 때 넣는다.
        /// flags(0번이 1층으로 들어가는 문, 층 문 수 번째 칸이 동공 입구)를 사용하며, _gateFlags와 이미 알린 경고 기록을 바꾼다.
        /// </summary>
        public void SetGateFlags(IEnumerable<string> flags)
        {
            _gateFlags.Clear();
            _gateFlags.AddRange(flags);
            _warnedGateFlags.Clear();
        }

        /// <summary>
        /// 문 플래그 목록의 index번 칸을 가져온다. 칸이 없거나 비어 있으면 그 문은 닫힌 채로 남으므로 콘솔에 한 번 경고한다.
        /// index(0번이 1층 문, 층 문 수 번째가 동공 입구)와 gateName(경고에 쓸 문 이름)을 사용하며, 플래그 또는 빈 글을 반환하고 _warnedGateFlags를 바꾼다.
        /// </summary>
        private string GateFlagAt(int index, string gateName)
        {
            string flag = index < _gateFlags.Count ? _gateFlags[index] ?? "" : "";
            if (flag.Length > 0 || !_warnedGateFlags.Add(index)) return flag;
            Debug.LogWarning($"[미로 문] {gateName}의 문 플래그가 빠졌다 (상담의 문 플래그 {index}번 칸). 이 문은 닫힌 채로 남는다.", this);
            return flag;
        }

        /// <summary>
        /// 열쇠로 열어 먼지로 사라진 문을 기억한다. 벽을 다시 만들어 문 오브젝트가 바뀌어도 고리로 기억한다.
        /// 문이 있는 고리 ring을 사용하며, _dissolvedGateRings를 바꾼다.
        /// </summary>
        public void MarkGateDissolved(int ring) => _dissolvedGateRings.Add(ring);

        /// <summary>
        /// 그 고리의 문이 열쇠로 열려 먼지로 사라졌는지 판단한다.
        /// 문이 있는 고리 ring을 사용하며, 사라졌으면 true를 반환한다.
        /// </summary>
        public bool IsGateDissolved(int ring) => _dissolvedGateRings.Contains(ring);

        /// <summary>
        /// 사라진 문 기록을 지우고 흩어지던 먼지를 멈춘다. 만남을 처음부터 다시 시작할 때 부른다.
        /// 입력값은 없으며, _dissolvedGateRings와 문들의 먼지 상태를 바꾼다.
        /// </summary>
        public void ClearDissolvedGates()
        {
            _dissolvedGateRings.Clear();
            foreach (MazeGate gate in GetComponentsInChildren<MazeGate>(true)) gate.CancelDust();
        }

        /// <summary>
        /// 층마다 벽을 새로 만든다. 기억 조각과 층 설정은 그대로 둔다.
        /// newSeed를 사용하며, keepLayer(0 이상)를 주면 그 층의 벽은 그대로 두고 나머지 층만 새로 만든다.
        /// keepGateRing(0 이상)을 주면 그 고리에 생기는 문은 무작위 대신 keepGateSector 칸에 둔다.
        /// </summary>
        // 방금 연 문을 같은 자리에 두도록 문 고리와 칸을 받는 매개변수 추가
        public void Generate(int newSeed, int keepLayer = -1, int keepGateRing = -1, int keepGateSector = -1)
        {
            _seed = newSeed;
            // 깊이 옵션을 켠 미로는 깊이 하나를 한 미로로 만든다.
            if (_depthMode) { GenerateByDepth(keepLayer, keepGateRing, keepGateSector); return; }
            // 정해 둔 구조 중 방금 연 문 자리에 맞는 것이 없으면 그 층은 지금 구조를 그대로 둔다.
            int keepPooled = Planner.KeepsPooledLayer(keepLayer, keepGateRing, keepGateSector) ? Planner.PooledLayer : -1;
            foreach (MazeLayer layer in Layers)
            {
                if (layer.Index == keepLayer || layer.Index == keepPooled) continue;
                Transform old = layer.transform.Find(MazeLayer.WALL_CONTAINER_NAME);
                if (old != null)
                {
                    // Play 모드의 Destroy는 프레임 끝에 일어나므로, 같은 프레임의 벽 검사에 안 걸리게 먼저 떼어 낸다.
                    if (Application.isPlaying) { old.gameObject.SetActive(false); old.SetParent(null, false); }
                    EyeHooks.Destroy(old.gameObject);
                }
            }

            int sectorCount = _sectors;
            var warnings = new List<string>();
            // 다시 만들지 않고 남겨 둔 층의 무늬도 무늬로 친다.
            _hasPattern = (keepLayer >= 0 || keepPooled >= 0) && GetComponentsInChildren<MazeWall>(true).Any(w => w.IsHidden);
            foreach (MazeLayer layer in Layers)
            {
                int layerIndex = layer.Index;
                if (layerIndex == keepLayer || layerIndex == keepPooled) continue;
                int r0 = layerIndex * _ringsPerLayer;
                int r1 = Mathf.Min(_rings - 1, r0 + _ringsPerLayer - 1);
                if (r0 > _rings - 1) continue;

                // 벽 자리와 무늬, 뚫을 자리를 먼저 정한 뒤 그대로 짓는다. 정해 둔 구조 씨앗이 있는 층은 그중 하나로 정한다.
                MazeLayerPlanner.LayerPlan plan = Planner.Plan(layerIndex, r0, r1, keepGateRing, keepGateSector, warnings,
                    out List<(MazeWall.Kind, int, int)> keys, out Dictionary<(MazeWall.Kind, int, int), int> pattern);

                Transform container = new GameObject(MazeLayer.WALL_CONTAINER_NAME).transform;
                container.SetParent(layer.transform, false);

                var walls = new Dictionary<(MazeWall.Kind, int, int), MazeWall>();
                foreach ((MazeWall.Kind kind, int ring, int sector) k in keys) walls[k] = MakeWall(container, k.kind, k.ring, k.sector);
                foreach ((MazeWall.Kind, int, int) k in plan.Open) walls[k].gameObject.SetActive(false);
                // 무늬 벽은 정한 단계에서 막히는 숨은 벽이 된다.
                foreach (KeyValuePair<(MazeWall.Kind, int, int), int> p in pattern)
                {
                    walls[p.Key].CloseAtStage = p.Value;
                    // 다시 만든 층에서도 이미 찾아낸 상처는 보인다.
                    walls[p.Key].Discovered = _discovered.Contains(p.Key);
                }
                if (pattern.Count > 0) _hasPattern = true;

                // 바깥 층과의 경계는 이 층 소속이고 통로가 하나 있다. 깊이 옵션을 켠 미로에서는 깊이 경계에만 잠긴 문을 둔다.
                if (layerIndex > 0 && _depthMode && layerIndex % _layersPerDepth != 0)
                {
                    int rb = r0 - 1;
                    int gs = plan.Gate;
                    if (rb == keepGateRing) gs = keepGateSector;
                    for (int s = 0; s < sectorCount; s++)
                    {
                        MazeWall w = MakeWall(container, MazeWall.Kind.Arc, rb, s);
                        if (s == gs) w.gameObject.SetActive(false);
                    }
                }
                else if (layerIndex > 0)
                {
                    int rb = r0 - 1;
                    int gs = plan.Gate;
                    // 정해 준 문 고리면 무작위 순서는 그대로 두고 문 칸만 정해 준 칸으로 둠
                    if (rb == keepGateRing) gs = keepGateSector;
                    for (int s = 0; s < sectorCount; s++)
                    {
                        MazeWall w = MakeWall(container, MazeWall.Kind.Arc, rb, s);
                        if (s == gs) w.gameObject.SetActive(false);
                    }
                    // 깊이 옵션을 켠 미로에서는 깊이 경계마다 문 번호를 하나씩 센다.
                    int door = _depthMode ? layerIndex / _layersPerDepth : layerIndex;
                    string locked = door == 1
                        ? "단단히 닫힌 문이다. 은재가 조금 더 마음을 열어야 한다."
                        : "더 깊은 곳은 아직 잠겨 있다.";
                    // 신뢰 문을 없애며 층 문은 문 플래그로만 열고, 빈 칸이면 닫힌 문으로 두고 경고함
                    string flag = GateFlagAt(door - 1, $"{door}층 문");
                    MakeGate(container, rb, gs, flag.Length > 0 ? $"문 {door} (선택지로 열림)" : $"문 {door} (문 플래그 빠짐)",
                        locked, flag, door);
                }

                // 동공과의 경계는 마지막 층 소속이다.
                if (r1 == _rings - 1)
                {
                    int ps = plan.Pupil;
                    // 정해 준 문 고리면 동공 입구 칸도 정해 준 칸으로 둠
                    if (r1 == keepGateRing) ps = keepGateSector;
                    for (int s = 0; s < sectorCount; s++)
                    {
                        MazeWall w = MakeWall(container, MazeWall.Kind.Arc, r1, s);
                        if (s == ps) w.gameObject.SetActive(false);
                    }
                    // 동공 입구도 동공 크기 대신 문 플래그 목록의 마지막 칸(층 문 수 번째 칸)으로 열게 함
                    string pupilFlag = GateFlagAt(GateCount - 1, "동공 입구");
                    // 동공 입구는 심연으로 가는 빨간 문으로 그림
                    MazeGate pupilGate = MakeGate(container, r1, ps, pupilFlag.Length > 0 ? "동공 입구 (선택지로 열림)" : "동공 입구 (문 플래그 빠짐)",
                        "동공이 좁아져 있다. 은재는 아직 진심을 보여줄 준비가 되지 않았다.", pupilFlag, 0);
                    pupilGate.SetLockedColor(_abyssGateColor);
                    pupilGate.SetLockedWidthScale(_abyssGateWidthScale);
                }

                EyeHooks.Created(container.gameObject);
            }
            ApplyComplexity();
            Planner.ReportWarnings(warnings);
            EyeHooks.Repaint();
        }

        /// <summary>
        /// 만남 도중에 길을 바꾼다. 깊이 옵션을 켠 미로는 지금 깊이까지 모두 새로 만들되 문은 있던 칸에 두고, 그 밖의 미로는 keepLayer 층을 남기고 새로 만든다.
        /// newSeed, keepLayer, keepGateRing, keepGateSector(깊이 옵션이 꺼진 미로에서 제자리에 둘 문)를 사용하며, 미로의 벽과 문을 바꾼다.
        /// </summary>
        public void ChangeWalls(int newSeed, int keepLayer, int keepGateRing = -1, int keepGateSector = -1)
        {
            if (!_depthMode) { Generate(newSeed, keepLayer, keepGateRing, keepGateSector); return; }
            var gates = new Dictionary<int, int>();
            foreach (MazeGate gate in GetComponentsInChildren<MazeGate>(true)) gates[gate.Ring] = gate.Sector;
            _seed = newSeed;
            GenerateByDepth(-1, -1, -1, gates);
        }

        /// <summary>
        /// 깊이 옵션을 켠 미로의 벽을 깊이마다 한 미로로 새로 만든다. 길이 층을 넘나들고, 동공 쪽 문은 그 깊이의 입구에서 길로 가장 먼 칸에 둔다.
        /// 앞 깊이의 가장 먼 칸이 다음 깊이의 입구 문 칸이 된다. 잠긴 문은 깊이 경계와 동공 입구에만 있다.
        /// keepLayer(0 이상이면 그 층이 있는 깊이는 그대로 둔다), keepGateRing과 keepGateSector(그 고리의 문은 그 칸에 둔다)를 사용하며,
        /// fixedGates(고리별 문 칸)를 주면 그 고리의 문은 모두 그 칸에 둔다.
        /// 다시 만드는 깊이의 층 벽 묶음, 문, 무늬 벽, _hasPattern을 바꾼다.
        /// </summary>
        private void GenerateByDepth(int keepLayer, int keepGateRing, int keepGateSector, Dictionary<int, int> fixedGates = null)
        {
            int keepDepth = keepLayer >= 0 ? DepthOfLayer(keepLayer) : -1;
            var containers = new Dictionary<int, Transform>();
            foreach (MazeLayer layer in Layers)
            {
                if (DepthOfLayer(layer.Index) == keepDepth) continue;
                Transform old = layer.transform.Find(MazeLayer.WALL_CONTAINER_NAME);
                if (old != null)
                {
                    // Play 모드의 Destroy는 프레임 끝에 일어나므로, 같은 프레임의 벽 검사에 안 걸리게 먼저 떼어 낸다.
                    if (Application.isPlaying) { old.gameObject.SetActive(false); old.SetParent(null, false); }
                    EyeHooks.Destroy(old.gameObject);
                }
                Transform container = new GameObject(MazeLayer.WALL_CONTAINER_NAME).transform;
                container.SetParent(layer.transform, false);
                containers[layer.Index] = container;
            }

            var warnings = new List<string>();
            _hasPattern = keepDepth >= 0 && GetComponentsInChildren<MazeWall>(true).Any(w => w.IsHidden);
            var rng = new System.Random(_seed * 17 + 3);
            int farFromAbove = -1;
            int ringsPerDepth = _layersPerDepth * _ringsPerLayer;
            for (int depth = 0; depth < DepthCount; depth++)
            {
                int r0 = depth * ringsPerDepth;
                int r1 = Mathf.Min(_rings - 1, r0 + ringsPerDepth - 1);
                if (depth == keepDepth) { farFromAbove = -1; continue; }
                // 다음 깊이의 입구는 앞 깊이에서 가장 먼 칸이다. 앞 깊이를 그대로 두었으면 무작위로 둔다.
                int entrance = depth == 0 ? -1 : r0 - 1 == keepGateRing ? keepGateSector : farFromAbove >= 0 ? farFromAbove : rng.Next(_sectors);
                if (fixedGates != null && fixedGates.TryGetValue(r0 - 1, out int fixedEntrance)) entrance = fixedEntrance;
                MazeLayerPlanner.LayerPlan plan = Planner.PlanDepth(depth, r0, r1, entrance, warnings,
                    out List<(MazeWall.Kind, int, int)> keys, out Dictionary<(MazeWall.Kind, int, int), int> pattern);
                bool last = r1 == _rings - 1;
                if (last && r1 == keepGateRing) plan.Pupil = keepGateSector;
                if (last && fixedGates != null && fixedGates.TryGetValue(r1, out int fixedPupil)) plan.Pupil = fixedPupil;
                farFromAbove = plan.Pupil;

                foreach ((MazeWall.Kind kind, int ring, int sector) k in keys)
                {
                    int owner = k.kind == MazeWall.Kind.Arc ? ArcOwner(k.ring) : LayerOfRing(k.ring);
                    if (!containers.TryGetValue(owner, out Transform container)) continue;
                    MazeWall w = MakeWall(container, k.kind, k.ring, k.sector);
                    if (plan.Open.Contains(k)) w.gameObject.SetActive(false);
                    if (!pattern.TryGetValue(k, out int stage)) continue;
                    w.CloseAtStage = stage;
                    w.Discovered = _discovered.Contains(k);
                }
                if (pattern.Count > 0) _hasPattern = true;

                // 앞 깊이와의 경계는 이 깊이의 첫 층 소속이고, 입구 칸에 잠긴 문이 하나 있다.
                if (depth > 0 && containers.TryGetValue(ArcOwner(r0 - 1), out Transform entry))
                {
                    for (int s = 0; s < _sectors; s++)
                    {
                        MazeWall w = MakeWall(entry, MazeWall.Kind.Arc, r0 - 1, s);
                        if (s == entrance) w.gameObject.SetActive(false);
                    }
                    string locked = depth == 1
                        ? "단단히 닫힌 문이다. 은재가 조금 더 마음을 열어야 한다."
                        : "더 깊은 곳은 아직 잠겨 있다.";
                    string flag = GateFlagAt(depth - 1, $"{depth}층 문");
                    MazeGate gate = MakeGate(entry, r0 - 1, entrance, flag.Length > 0 ? $"문 {depth} (선택지로 열림)" : $"문 {depth} (문 플래그 빠짐)",
                        locked, flag, depth);
                    gate.SetLockedColor(_depthGateColor);
                }

                // 마지막 깊이의 동공과의 경계는 마지막 층 소속이고, 가장 먼 칸에 동공 입구가 있다. 굵기와 색은 다른 깊이의 문과 같다.
                if (last && containers.TryGetValue(LayerOfRing(r1), out Transform core))
                {
                    for (int s = 0; s < _sectors; s++)
                    {
                        MazeWall w = MakeWall(core, MazeWall.Kind.Arc, r1, s);
                        if (s == plan.Pupil) w.gameObject.SetActive(false);
                    }
                    string pupilFlag = GateFlagAt(GateCount - 1, "동공 입구");
                    MazeGate pupilGate = MakeGate(core, r1, plan.Pupil, pupilFlag.Length > 0 ? "동공 입구 (선택지로 열림)" : "동공 입구 (문 플래그 빠짐)",
                        "동공이 좁아져 있다. 은재는 아직 진심을 보여줄 준비가 되지 않았다.", pupilFlag, 0);
                    // 벽이 상대의 미로 색으로 물들면 빨간 문이 벽에 묻힐 수 있어 동공 입구도 깊이 문 색으로 칠한다.
                    pupilGate.SetLockedColor(_depthGateColor);
                }
            }
            foreach (Transform container in containers.Values) EyeHooks.Created(container.gameObject);
            ApplyComplexity();
            Planner.ReportWarnings(warnings);
            EyeHooks.Repaint();
        }

        /// <summary>
        /// 홍채 무늬 장 목록을 정한다. 다음 Generate부터 무늬 벽으로 쓴다.
        /// sheets를 사용하며, 층 계획의 무늬 장 목록을 바꾼다.
        /// </summary>
        public void SetPatternSheets(IEnumerable<IrisPatternSheet> sheets) => Planner.SetPatternSheets(sheets);

        /// <summary>
        /// 복잡도 단계를 바꾸고, 그 단계 이하에서 막히는 무늬 벽을 켠다.
        /// stage를 사용하며, _complexityStage와 무늬 벽의 활성 상태를 바꾼다.
        /// </summary>
        public void SetComplexityStage(int stage)
        {
            _complexityStage = Mathf.Max(0, stage);
            ApplyComplexity();
        }

        /// <summary>
        /// 무늬 벽마다 지금 단계에서 막혀 있어야 하는지 보고 켜거나 끈다. 처음부터 있던 벽은 건드리지 않는다.
        /// _complexityStage와 벽의 CloseAtStage를 사용하며, 무늬 벽의 활성 상태를 바꾼다.
        /// </summary>
        private void ApplyComplexity()
        {
            foreach (MazeWall w in GetComponentsInChildren<MazeWall>(true))
            {
                if (!w.IsHidden) continue;
                bool closed = _complexityStage >= w.CloseAtStage;
                if (w.gameObject.activeSelf == closed) continue;
                w.gameObject.SetActive(closed);
                // 새로 생긴 상처는 동공에서 바깥으로 금이 번지듯 새겨지고, 잠깐 보였다가 가라앉는다.
                if (closed && Application.isPlaying) w.Carve(CarveDelay(w), _scarCarveSeconds);
            }
        }

        /// <summary>
        /// 지금 막혀 있는 숨은 벽을 모두 번쩍이게 한다. 의심이 풀려 숨은 벽이 드러나는 순간에 쓴다.
        /// 입력값은 없으며, 켜진 숨은 벽의 번쩍임 시작 시각을 바꾼다.
        /// </summary>
        public void FlashHiddenWalls()
        {
            foreach (MazeWall w in GetComponentsInChildren<MazeWall>(false))
                if (w.IsHidden) w.Flash();
        }

        /// <summary>
        /// 정해 둔 구조 씨앗 목록을 그 층에 쓰게 한다. 그 층을 새로 만들 때마다 목록 중 지금 설정에서도 순서를 지키는 것 하나로만 만든다.
        /// layer, seeds(비우면 무작위), orderedCells(지켜야 할 파편 칸 순서), abyssGateAfter를 사용하며, 층 계획의 씨앗 목록과 순서 칸을 바꾼다.
        /// </summary>
        public void SetLayerSeedPool(int layer, IReadOnlyList<int> seeds, IReadOnlyList<Vector2Int> orderedCells, int abyssGateAfter)
            => Planner.SetSeedPool(layer, seeds, orderedCells, abyssGateAfter);

        /// <summary>
        /// 층 구조 씨앗 firstSeed부터 tries개를 시험해, 입구에서 orderedCells 순서대로만 닿을 수 있는 구조를 모은다. 편집기 메뉴에서 쓴다.
        /// layer, orderedCells, abyssGateAfter, firstSeed, tries를 사용하며, 맞는 씨앗과 그 구조의 입구 칸 목록을 반환한다.
        /// </summary>
        public List<(int seed, int gate)> FindOrderedLayerSeeds(int layer, IReadOnlyList<Vector2Int> orderedCells, int abyssGateAfter, int firstSeed, int tries)
            => Planner.FindOrderedSeeds(layer, orderedCells, abyssGateAfter, firstSeed, tries);

        /// <summary>
        /// 벽 오브젝트 하나를 만든다.
        /// parent, kind, r, s를 사용하며, 만든 MazeWall을 반환한다.
        /// </summary>
        private MazeWall MakeWall(Transform parent, MazeWall.Kind kind, int r, int s)
        {
            var go = new GameObject($"{(kind == MazeWall.Kind.Arc ? "원호" : "방사")} r{r}-s{s}");
            go.transform.SetParent(parent, false);
            MazeWall w = go.AddComponent<MazeWall>();
            w.Setup(kind, r, s, Shapes.Ensure(go, _lineMaterial, 2));
            return w;
        }

        /// <summary>
        /// 문 오브젝트 하나를 만든다.
        /// parent, r, s, 이름, 잠김 문구, 여는 플래그, 문 번호(0 = 동공 입구)를 사용하며, 만든 MazeGate를 반환한다.
        /// </summary>
        private MazeGate MakeGate(Transform parent, int r, int s, string gateName, string lockedMessage, string requiredFlag, int order)
        {
            var go = new GameObject(gateName);
            go.transform.SetParent(parent, false);
            MazeGate g = go.AddComponent<MazeGate>();
            g.Setup(r, s, lockedMessage, Shapes.Ensure(go, _lineMaterial, 4), requiredFlag, order);
            return g;
        }
    }
}

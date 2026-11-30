using System;
using System.Collections.Generic;

using UnityEngine;

using EyeMaze;

namespace PulseMaze
{
    /// <summary>위협이 지금 어떻게 돌아야 하는지. 평소, 반응 패턴 중, 멈춤 중 하나다.</summary>
    internal enum ThreatMode { Explore, Reaction, Paused }

    /// <summary>
    /// 박동 미로의 위협. 박동마다 플레이어 근처 벽이 떨다가 칸 안쪽으로 밀었다 돌아가고, 몇 박마다 한 범위의 벽이 파도타기처럼 차례로 밀며,
    /// 첫 단서 반응 뒤에는 근처 벽이 붉게 떨다가 떨어져 날아오고 빠진 자리는 잠시 뒤 다시 막힌다.
    /// 벽은 홍채 미로가 만든 벽 오브젝트를 그대로 쓰고, 떨림과 밀림은 그 벽의 Transform과 빛남(Glow)으로만 보인다.
    /// 벽이 같은 프레임에 빛남을 다 받은 채 그려지도록 벽(MazeWall)의 Update보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PulseMazeThreats : MonoBehaviour
    {
        // 미는 벽의 빛남은 매 프레임 다시 걸므로, 한 프레임보다 짧게 두어 벽이 돌아온 다음 프레임에 바로 사라지게 한다.
        private const float PUSH_GLOW_SECONDS = 0.01f;

        private static readonly PushSide[] WAVE_DIRECTIONS = { PushSide.In, PushSide.Out, PushSide.Cw, PushSide.Ccw };

        /// <summary>미는 벽 하나. 예고 중이면 떨고, 밀기가 시작되면 Extent만큼 칸 안으로 나와 있다.</summary>
        private sealed class Push
        {
            public int Wall { get; }
            public int Ring { get; }
            public int Sector { get; }
            public PushSide Side { get; }
            public bool IsWave { get; }
            public bool Warning { get; set; }
            public float Start { get; set; }
            public float Extent { get; set; }

            /// <summary>
            /// 미는 벽 하나를 만든다.
            /// wall, ring, sector(밀고 들어갈 칸), side, isWave, warning, start를 사용하며, 상태를 채운다.
            /// </summary>
            public Push(int wall, int ring, int sector, PushSide side, bool isWave, bool warning, float start)
            {
                Wall = wall;
                Ring = ring;
                Sector = sector;
                Side = side;
                IsWave = isWave;
                Warning = warning;
                Start = start;
            }
        }

        /// <summary>파도 한 번. 범위, 나아가는 방향, 줄마다 밀 벽, 경고와 쓸기 진행 상태를 담는다.</summary>
        private sealed class Wave
        {
            public PushSide Direction { get; }
            public int FirstRing { get; }
            public int LastRing { get; }
            public int StartSector { get; }
            public int SectorCount { get; }
            public HashSet<int> Sectors { get; }
            public List<List<Push>> Lines { get; }
            public HashSet<int> Walls { get; }
            public bool IsReaction { get; }
            public bool Sweeping { get; set; }
            public int Beats { get; set; }
            public int EndBeat { get; set; }
            public float SweepStart { get; set; }
            public float LineStep { get; set; }
            public int NextLine { get; set; }

            /// <summary>
            /// 파도 한 번을 만든다.
            /// direction, firstRing, lastRing, startSector(감기 전 첫 칸 번호), sectors, lines, walls, isReaction을 사용하며, 상태를 채운다.
            /// </summary>
            public Wave(PushSide direction, int firstRing, int lastRing, int startSector, HashSet<int> sectors, List<List<Push>> lines, HashSet<int> walls, bool isReaction)
            {
                Direction = direction;
                FirstRing = firstRing;
                LastRing = lastRing;
                StartSector = startSector;
                SectorCount = sectors.Count;
                Sectors = sectors;
                Lines = lines;
                Walls = walls;
                IsReaction = isReaction;
            }
        }

        /// <summary>날아오는 벽 하나. 예고 중이면 제자리에서 떨고, 날아오르면 조각 그림이 곧게 날아간다.</summary>
        private sealed class Flight
        {
            public int Wall { get; }
            public Vector2[] Points { get; }
            public bool Flying { get; set; }
            public float Time { get; set; }
            public Vector2 Position { get; set; }
            public Vector2 Velocity { get; set; }
            // 벽에서 떨어져 가시로 모양이 바뀌는 중인지, 가시 끝이 가리키는 방향, 가운데 기준 밑동과 끝 점, 밑동과 끝의 반폭(칸), 가시 선
            public bool Forming { get; set; }
            public Vector2 Aim { get; set; }
            public Vector2[] Shape { get; } = new Vector2[2];
            public float BaseHalf { get; set; }
            public float TipHalf { get; set; }
            public LineRenderer Line { get; set; }
            public Transform Pivot { get; set; }

            /// <summary>
            /// 예고 중인 날아오는 벽을 만든다.
            /// wall, points(벽 가운데 기준 조각 모양), position(벽 가운데)을 사용하며, 상태를 채운다.
            /// </summary>
            public Flight(int wall, Vector2[] points, Vector2 position)
            {
                Wall = wall;
                Points = points;
                Position = position;
            }
        }

        /// <summary>날아간 벽 자리. 남은 시간이 지나고 플레이어가 멀리 있으면 다시 막힌다.</summary>
        private sealed class Gap
        {
            public int Wall { get; }
            public float Left { get; set; }

            /// <summary>
            /// 다시 막힐 벽 자리를 만든다.
            /// wall, left(초)를 사용하며, 상태를 채운다.
            /// </summary>
            public Gap(int wall, float left)
            {
                Wall = wall;
                Left = left;
            }
        }

        /// <summary>시험 페이지와 같은 32비트 난수(mulberry32). 같은 씨앗이면 같은 수열을 낸다.</summary>
        private sealed class SeededRandom
        {
            private uint _state;

            /// <summary>
            /// 씨앗으로 난수를 만든다.
            /// seed를 사용하며, 내부 상태를 정한다.
            /// </summary>
            public SeededRandom(uint seed)
            {
                _state = seed;
            }

            /// <summary>
            /// 다음 난수를 낸다.
            /// 내부 상태를 사용하며, 0 이상 1 미만 값을 반환하고 상태를 바꾼다.
            /// </summary>
            public float Next()
            {
                unchecked
                {
                    _state += 0x6D2B79F5u;
                    uint t = (_state ^ (_state >> 15)) * (1u | _state);
                    t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                    return (float)((t ^ (t >> 14)) / 4294967296.0);
                }
            }
        }

        [Header("연결")]
        [Tooltip("날아가는 조각을 둘 부모. 홍채 미로 밖(눈 아래)에 둔다")]
        [SerializeField] private Transform _flightParent;
        private PulseMazeLayout _layout;
        private Func<int, int, bool> _isProtected;
        private SeededRandom _random;
        private int _seed;
        private float _beatInterval = 1f;

        [Header("미는 벽")]
        [Tooltip("한 박에 미는 벽 수")]
        [SerializeField, Min(0)] private int _pushPerBeat = 5;
        [Tooltip("박동 전 벽이 떨며 예고하는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _pushWarning = 0.45f;
        [Tooltip("벽이 밀었다 돌아가는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _pushDuration = 0.28f;
        [Tooltip("밀고 들어오는 깊이 (칸 깊이 대비)")]
        [SerializeField, Range(0.1f, 0.5f)] private float _pushDepth = 0.45f;
        [Tooltip("벽 가운데가 플레이어에게서 이 거리(칸) 안인 벽만 민다")]
        [SerializeField, Min(0.5f)] private float _pushReach = 2.6f;
        private readonly List<Push> _pushes = new List<Push>();
        private readonly List<Push> _started = new List<Push>();
        private readonly List<Push> _candidates = new List<Push>();
        private readonly HashSet<long> _usedCells = new HashSet<long>();
        // 미는 벽 후보를 시선 점과의 거리, 같은 거리일 때의 순서와 함께 담는다.
        private readonly List<(float distance, float order, Push push)> _rankedPushes = new List<(float distance, float order, Push push)>();
        private int _beatIndex;
        private float _time;

        [Header("파도타기 벽")]
        [Tooltip("앞 파도가 끝나고 다음 파도가 시작되기까지의 박 수")]
        [SerializeField, Min(1)] private int _waveRestBeats = 6;
        [Tooltip("파도 범위의 고리 수 (플레이어 고리를 가운데 둔다)")]
        [SerializeField, Min(1)] private int _waveRings = 5;
        [Tooltip("파도 범위의 칸 수 (플레이어 칸을 가운데 둔다)")]
        [SerializeField, Min(1)] private int _waveSectors = 5;
        [Tooltip("파도가 경고한 뒤 밀기 시작하기까지의 박 수")]
        [SerializeField, Min(1)] private int _waveWarningBeats = 2;
        [Tooltip("파도 줄 사이 시간의 기준(초). 마지막 줄이 박동에 돌아가도록 늘어난다")]
        [SerializeField, Min(0.01f)] private float _waveLineInterval = 0.15f;
        [Tooltip("반응 패턴 파도 범위의 고리 수")]
        [SerializeField, Min(1)] private int _reactionRings = 7;
        [Tooltip("반응 패턴 파도 범위의 칸 수")]
        [SerializeField, Min(1)] private int _reactionSectors = 9;
        [Tooltip("반응 패턴 파도 한 번의 최대 박 수(경고 박 포함). 넘을 만큼 길면 줄 사이를 좁혀 이 안에 끝낸다")]
        [SerializeField, Min(2)] private int _reactionMaxBeats = 6;
        private Wave _wave;
        private int _beatsSinceWave;
        private bool _reactionPending;
        private bool _waveCompleted;

        [Header("날아오는 벽")]
        [Tooltip("새 벽을 고르는 간격(초). x = 가장 짧게, y = 가장 길게")]
        [SerializeField] private Vector2 _flightInterval = new Vector2(1.2f, 1.8f);
        [Tooltip("날아오는 벽이 처음 켜진 뒤 첫 벽을 고르기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _flightFirstDelay = 0.8f;
        [Tooltip("고를 벽의 가운데와 플레이어 사이 거리(칸). x = 가장 가깝게, y = 가장 멀게")]
        [SerializeField] private Vector2 _flightDistance = new Vector2(1.2f, 3.2f);
        [Tooltip("벽이 붉게 떨며 예고하는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _flightWarning = 0.6f;
        [Tooltip("가시가 날아가는 빠르기(칸/초)")]
        [SerializeField, Min(0.1f)] private float _flightSpeed = 3f;
        [Tooltip("벽이 떨어진 뒤 가시로 모양이 바뀌는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _spikeFormSeconds = 0.3f;
        [Tooltip("가시 길이(칸)")]
        [SerializeField, Min(0.1f)] private float _spikeLength = 1.8f;
        [Tooltip("가시 밑동 폭(칸)")]
        [SerializeField, Min(0.05f)] private float _spikeWidth = 0.7f;
        [Tooltip("조각이 이 거리(칸)만큼 홍채 밖으로 나가면 사라진다")]
        [SerializeField, Min(0f)] private float _flightExitMargin = 2f;
        [Tooltip("벽이 빠진 자리가 다시 막히기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _gapSeconds = 3f;
        [Tooltip("플레이어가 빠진 자리에서 이 거리(칸) 안에 있으면 떠날 때까지 기다렸다 막는다")]
        [SerializeField, Min(0f)] private float _gapClearance = 1f;
        private readonly List<Flight> _flights = new List<Flight>();
        // 가시 선의 월드 좌표를 그릴 때 다시 쓰는 배열
        private readonly Vector3[] _spikePoints = new Vector3[2];
        private readonly List<Gap> _gaps = new List<Gap>();
        private float _flightTimer;
        private bool _flightsBlocked;

        [Header("그림")]
        [Tooltip("벽이 떨 때 흔들리는 거리(월드)")]
        [SerializeField, Min(0f)] private float _trembleDistance = 0.04f;
        [Tooltip("미는 벽이 떨 때와 밀고 들어와 있는 동안 물드는 색")]
        [SerializeField] private Color _pushWarningColor = new Color(1f, 0.42f, 0.34f, 1f);
        [Tooltip("날아올 벽이 떨 때 물드는 색")]
        [SerializeField] private Color _flightWarningColor = new Color(1f, 0.25f, 0.31f, 1f);
        [Tooltip("파도 경고의 화살표와 처음 밀 줄의 벽, 밀고 들어와 있는 파도 벽이 물드는 색. 미는 벽 예고 색과 달라야 한다")]
        [SerializeField] private Color _waveWarningColor = new Color(0.8f, 0.54f, 1f, 1f);
        [Tooltip("파도 경고 범위(고리 조각)를 칠하는 선. 홍채 미로 아래에 둔다")]
        [SerializeField] private LineRenderer _waveRange;
        [Tooltip("파도가 나아갈 방향을 보이는 화살표 몸통 선. 홍채 미로 아래에 둔다")]
        [SerializeField] private LineRenderer _waveArrow;
        [Tooltip("파도 화살표 머리 선. 홍채 미로 아래에 둔다")]
        [SerializeField] private LineRenderer _waveArrowHead;
        [Tooltip("파도 경고 범위를 칠하는 투명도")]
        [SerializeField, Range(0f, 1f)] private float _waveRangeAlpha = 0.22f;
        [Tooltip("파도 화살표 굵기(월드)")]
        [SerializeField, Min(0.01f)] private float _waveArrowWidth = 0.08f;
        [Tooltip("파도 화살표 머리 길이(칸)")]
        [SerializeField, Min(0.05f)] private float _waveArrowHeadLength = 1.3f;
        [Tooltip("파도 화살표 머리가 몸통에서 벌어지는 각도(도)")]
        [SerializeField, Range(10f, 80f)] private float _waveArrowHeadAngle = 35f;
        [Tooltip("파도 화살표 양 끝을 범위 가장자리에서 띄우는 거리(칸)")]
        [SerializeField, Min(0f)] private float _waveArrowInset = 0.35f;
        [Tooltip("범위와 화살표의 그리기 순서. 범위는 벽 아래, 화살표는 벽 위 시선 점 아래에 둔다")]
        [SerializeField] private Vector2Int _waveSortingOrder = new Vector2Int(3, 11);
        [Tooltip("떨림이 끝난 뒤 빛남이 가라앉는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _glowFadeSeconds = 0.15f;
        private readonly HashSet<int> _movedWalls = new HashSet<int>();
        private readonly HashSet<int> _busyWalls = new HashSet<int>();

        void OnValidate()
        {
            // 반응 한 번의 최대 박 수는 경고 박보다 적어도 한 박 길어야 쓸기 박이 남는다.
            _reactionMaxBeats = Mathf.Max(_reactionMaxBeats, _waveWarningBeats + 1);
        }

        void Update()
        {
            // 벽이 그려지기 전에 빛남을 걸어야 떨림과 밀림 동안 빛남 색이 옅어지지 않는다.
            if (_layout != null) ApplyLook();
        }

        /// <summary>
        /// 미로 판정기와 씨앗, 박동 간격, 위협이 쉬는 칸 판단을 연결하고 처음 상태로 둔다.
        /// layout, seed, beatSeconds(파도 줄 간격을 맞출 박동 간격), isProtected(고리, 칸)를 사용하며, 난수, 박동 번호, 위협 목록을 바꾼다.
        /// </summary>
        internal void Initialize(PulseMazeLayout layout, int seed, float beatSeconds, Func<int, int, bool> isProtected)
        {
            _layout = layout;
            _seed = seed;
            _beatInterval = Mathf.Max(0.1f, beatSeconds);
            _isProtected = isProtected;
            _random = new SeededRandom(unchecked((uint)(seed * 7919 + 13)));
            _beatIndex = 0;
            _beatsSinceWave = 0;
            _time = 0f;
            _flightTimer = _flightFirstDelay;
            ClearActive();
        }

        /// <summary>
        /// 물리 단계 하나만큼 위협을 진행한다. 박동 전 예고할 벽을 고르고, 박동에 밀기와 파도를 넘기며, 밀기 띠에 닿은 몸을 밀어낸다.
        /// 평소에는 날아오는 벽과 빠진 자리 복구도 진행한다. 반응 중에는 반응 파도만 돌고, 멈춤 중에는 아무것도 하지 않는다.
        /// dt, beat(이번 단계에 박동이 있었는지), sinceBeat(박동 뒤 지난 초), untilBeat(다음 박동까지 남은 초), body, mode,
        /// flightsOn(날아오는 벽을 쓸지), waveBlocked(새 파도를 막을지)를 사용하며, 위협 상태와 body 위치를 바꾸고 맞았으면 true를 반환한다.
        /// </summary>
        internal bool Tick(float dt, bool beat, float sinceBeat, float untilBeat, PlayerBody body, ThreatMode mode, bool flightsOn, bool waveBlocked)
        {
            if (mode == ThreatMode.Paused) return false;
            _time += dt;
            bool explore = mode == ThreatMode.Explore;
            Wave waveBefore = _wave;

            // 파도가 끝나는 박동에는 미는 벽을 밀지 않으므로 그 박동으로 이어지는 예고도 내지 않는다.
            bool waveEndNext = _wave != null && _wave.Sweeping && _beatIndex >= _wave.EndBeat;
            if (explore && !waveEndNext && !HasPushWarning() && untilBeat <= _pushWarning) SelectPushes(body.Position);

            _started.Clear();
            if (beat)
            {
                float beatTime = _time - sinceBeat;
                // 파도가 끝난 박동이면 남은 예고를 지운다.
                if (AdvanceWave(beatTime, body.Position, mode, waveBlocked)) _pushes.RemoveAll(p => p.Warning);
                foreach (Push p in _pushes)
                {
                    if (!p.Warning) continue;
                    p.Warning = false;
                    p.Start = beatTime;
                    _started.Add(p);
                }
                _beatIndex++;
            }
            LaunchWaveLines();
            UpdateExtents();
            bool hit = PushContact(body);

            if (explore)
            {
                // 이번 단계를 파도 속에서 시작했으면 이번 단계에 파도가 끝나도 새 벽을 날리지 않는다.
                hit |= UpdateFlights(dt, body, flightsOn && !_flightsBlocked && waveBefore == null && _wave == null);
                // 파도가 벽을 고른 단계에는 벽을 다시 세우지 않아 파도가 고른 벽과 미로가 어긋나지 않게 한다.
                if (_wave == null || _wave == waveBefore) RestoreGaps(dt, body.Position);
            }
            return hit;
        }

        /// <summary>
        /// 반응 패턴을 준비한다. 예고 중인 미는 벽과 날아오는 벽, 날고 있는 조각과 평소 파도를 지우고, 다음 박동에 큰 범위의 반응 파도를 경고한다.
        /// 입력값은 없으며, 위협 목록과 반응 대기 상태를 바꾼다.
        /// </summary>
        internal void BeginReaction()
        {
            ClearActive();
            _reactionPending = true;
            _waveCompleted = false;
        }

        /// <summary>
        /// 반응 파도가 끝났다는 알림을 한 번 꺼낸다.
        /// 입력값은 없으며, 끝났으면 true를 반환하고 알림을 지운다.
        /// </summary>
        internal bool TakeWaveCompletion()
        {
            bool done = _waveCompleted;
            _waveCompleted = false;
            return done;
        }

        /// <summary>
        /// 밀고 있거나 예고 중인 벽, 파도, 날아오는 벽과 조각을 모두 지운다. 빠진 벽 자리는 그대로 둔다.
        /// 입력값은 없으며, 위협 목록, 반응 대기, 벽 그림을 바꾼다.
        /// </summary>
        internal void ClearActive()
        {
            _pushes.Clear();
            _wave = null;
            _reactionPending = false;
            foreach (Flight f in _flights) DestroyPiece(f);
            _flights.Clear();
            ResetMovedWalls();
        }

        /// <summary>
        /// 시험용으로 날아오는 벽을 막거나 다시 쓴다. 막는 순간 예고 중이거나 날고 있던 벽과 예고의 붉은 빛은 지우고, 이미 빠진 벽 자리는 원래대로 시간이 지나면 막힌다.
        /// blocked를 사용하며, 날아오는 벽 막힘 상태와 날아오는 벽 목록을 바꾼다.
        /// </summary>
        internal void SetFlightsBlocked(bool blocked)
        {
            _flightsBlocked = blocked;
            if (!blocked) return;
            foreach (Flight f in _flights)
            {
                // 예고 중이던 벽의 붉은 빛도 다음 프레임에 바로 사라지게 한다.
                MazeWall wall = f.Flying || f.Forming ? null : _layout.WallAt(f.Wall);
                if (wall != null) wall.Glow(_flightWarningColor, PUSH_GLOW_SECONDS);
                DestroyPiece(f);
            }
            _flights.Clear();
        }

        /// <summary>
        /// 날아가 빠진 벽 자리를 모두 다시 막는다. 막히는 벽에 몸이 걸쳐 있으면 몸 가운데가 있는 쪽(더 많이 걸친 칸)으로 옮긴다.
        /// body와 빠진 자리 목록을 사용하며, 벽 오브젝트의 활성 상태, 빠진 자리 목록, body 위치를 바꾼다.
        /// </summary>
        internal void CloseAllGaps(PlayerBody body)
        {
            foreach (Gap g in _gaps) CloseGap(g, body);
            _gaps.Clear();
            _layout.Resolve(body);
        }

        /// <summary>
        /// 날아가 빠진 벽 자리 중 벽 오브젝트가 layer 층에 있는 것만 다시 막는다. 막히는 벽에 몸이 걸쳐 있으면 CloseAllGaps처럼 비켜 세운다.
        /// layer와 body를 사용하며, 빠진 자리 목록, 벽 활성 상태, 몸의 위치를 바꾼다.
        /// </summary>
        internal void CloseGapsInLayer(MazeLayer layer, PlayerBody body)
        {
            int before = _gaps.Count;
            for (int i = _gaps.Count - 1; i >= 0; i--)
            {
                MazeWall wall = _layout.WallAt(_gaps[i].Wall);
                if (wall == null || wall.GetComponentInParent<MazeLayer>(true) != layer) continue;
                CloseGap(_gaps[i], body);
                _gaps.RemoveAt(i);
            }
            if (_gaps.Count != before) _layout.Resolve(body);
        }

        /// <summary>
        /// 빠진 벽 자리 하나를 다시 막고, 막힌 벽에 몸이 걸쳐 있으면 벽에서 몸 반지름만큼 떨어진 쪽으로 옮긴다.
        /// g와 body를 사용하며, 벽 활성 상태와 몸의 위치를 바꾼다.
        /// </summary>
        private void CloseGap(Gap g, PlayerBody body)
        {
            _layout.SetWall(g.Wall, true);
            Vector2 p = body.Position;
            Vector2 q = _layout.Closest(g.Wall, p);
            Vector2 delta = p - q;
            float d = delta.magnitude;
            float clearance = body.Radius + _layout.HalfWall;
            if (d >= clearance) return;
            Vector2 normal = d > 1e-6f ? delta / d : (body.Previous - q).normalized;
            body.Position = q + normal * clearance;
        }

        /// <summary>
        /// 예고 중인 미는 벽만 지운다. 세이브 포인트로 옮겨진 직후에 쓴다.
        /// 입력값은 없으며, 미는 벽 목록을 바꾼다.
        /// </summary>
        internal void ClearPushWarnings()
        {
            _pushes.RemoveAll(p => p.Warning && !p.IsWave);
        }

        /// <summary>
        /// 예고 중인 미는 벽이 있는지 판단한다.
        /// _pushes를 사용하며, 있으면 true를 반환한다.
        /// </summary>
        private bool HasPushWarning()
        {
            foreach (Push p in _pushes) if (p.Warning) return true;
            return false;
        }

        /// <summary>
        /// 칸이 지금 도는 파도 범위 안인지 판단한다.
        /// ring, sector, _wave를 사용하며, 안이면 true를 반환한다.
        /// </summary>
        private bool InWave(int ring, int sector) => _wave != null && ring >= _wave.FirstRing && ring <= _wave.LastRing && _wave.Sectors.Contains(sector);

        /// <summary>
        /// 고리와 칸을 집합 키 하나로 묶는다.
        /// ring, sector를 사용하며, 키를 반환한다.
        /// </summary>
        private static long CellKey(int ring, int sector) => ((long)ring << 32) | (uint)sector;

        /// <summary>
        /// 플레이어가 있는 층으로 밀고 들어오는 벽 중 플레이어에게 가까운 순서로 정해진 수만큼 예고할 벽을 고른다. 한 칸에는 한 벽만 밀어 늘 비켜 설 자리를 남긴다.
        /// 벽은 플레이어가 있는 쪽 칸으로 민다. 다른 층으로 미는 벽, 파도 범위 안 칸, 파도가 쓰는 벽, 위협이 쉬는 칸, 날아오는 벽은 고르지 않는다.
        /// player, _pushReach, _pushPerBeat, 씨앗과 박동 번호를 사용하며, 미는 벽 목록에 예고를 더한다.
        /// </summary>
        private void SelectPushes(Vector2 player)
        {
            _candidates.Clear();
            CollectBusyFlights();
            float rho = player.magnitude;
            float phi = Mathf.Atan2(player.y, player.x);
            // 층 사이 문 위에 걸쳐 있어도 몸 가운데가 있는 고리의 층 하나로 판정한다.
            int playerLayer = _layout.Maze.LayerOfRing(_layout.RingAt(rho));
            for (int id = 0; id < _layout.WallCount; id++)
            {
                if (!_layout.HasWall(id) || _busyWalls.Contains(id)) continue;
                if (_wave != null && _wave.Walls.Contains(id)) continue;
                if (Vector2.Distance(player, _layout.WallMid(id)) > _pushReach) continue;
                int ring;
                int sector;
                PushSide side;
                if (_layout.IsArc(id))
                {
                    int b = _layout.WallBoundary(id);
                    _layout.WallCell(id, out _, out sector);
                    bool outside = rho > _layout.WallRadius(id);
                    ring = outside ? b - 1 : b;
                    side = outside ? PushSide.Out : PushSide.In;
                    if (ring < 0 || ring >= _layout.Rings)
                    {
                        ring = outside ? b : b - 1;
                        side = outside ? PushSide.In : PushSide.Out;
                    }
                }
                else
                {
                    _layout.WallCell(id, out ring, out int s);
                    bool ccwSide = PulseMazeLayout.WrapPi(phi - _layout.WallAngle(id)) > 0f;
                    sector = ccwSide ? _layout.Mod(s + 1) : s;
                    side = ccwSide ? PushSide.Ccw : PushSide.Cw;
                }
                // 다른 층으로 미는 벽은 플레이어가 그 칸에 갈 수 없어 연출뿐이므로 고르지 않는다.
                if (_layout.Maze.LayerOfRing(ring) != playerLayer) continue;
                if (InWave(ring, sector) || _isProtected(ring, sector)) continue;
                _candidates.Add(new Push(id, ring, sector, side, false, true, 0f));
            }
            // 가까운 순서로 고르고, 거리가 같으면 정해진 씨앗 순서를 따른다.
            var order = new SeededRandom(unchecked((uint)(_seed * 1009 + _beatIndex * 7919 + 1)));
            _rankedPushes.Clear();
            foreach (Push c in _candidates) _rankedPushes.Add((Vector2.Distance(player, _layout.WallMid(c.Wall)), order.Next(), c));
            _rankedPushes.Sort((a, b) => a.distance != b.distance ? a.distance.CompareTo(b.distance) : a.order.CompareTo(b.order));
            _usedCells.Clear();
            int added = 0;
            foreach ((float _, float _, Push c) in _rankedPushes)
            {
                if (added >= _pushPerBeat) break;
                if (!_usedCells.Add(CellKey(c.Ring, c.Sector))) continue;
                added++;
                _pushes.Add(c);
            }
        }

        /// <summary>
        /// 날아오는 벽으로 예고 중이거나 고른 벽을 모은다. 미는 벽과 겹치지 않게 할 때 쓴다.
        /// _flights를 사용하며, _busyWalls를 다시 채운다.
        /// </summary>
        private void CollectBusyFlights()
        {
            _busyWalls.Clear();
            foreach (Flight f in _flights) _busyWalls.Add(f.Wall);
        }

        /// <summary>
        /// 박동마다 파도를 진행한다. 경고 중이면 지난 박을 세어 쓸기로 넘기고, 쓸기 중이면 끝나는 박동에서 파도를 끝낸다.
        /// 파도가 없으면 반응 중에는 기다리던 반응 파도를, 평소에는 쉰 박을 세어 새 파도를 연다.
        /// beatTime, player, mode, waveBlocked를 사용하며, 파도 상태를 바꾸고 이 박동에서 파도가 끝났으면 true를 반환한다.
        /// </summary>
        private bool AdvanceWave(float beatTime, Vector2 player, ThreatMode mode, bool waveBlocked)
        {
            Wave w = _wave;
            if (w != null)
            {
                w.Beats++;
                if (!w.Sweeping && w.Beats >= _waveWarningBeats)
                {
                    // 첫 줄이 밀기 시작해 마지막 줄이 다 돌아갈 때까지를 박 단위로 올려 잡고, 줄 사이 시간을 고르게 늘린다.
                    int gaps = Mathf.Max(1, w.Lines.Count - 1);
                    int sweepBeats = Mathf.Max(1, Mathf.CeilToInt(((w.Lines.Count - 1) * _waveLineInterval + _pushDuration) / _beatInterval - 1e-4f));
                    // 반응 한 번은 경고를 포함해 최대 박 수 안에 끝낸다. 줄 사이 시간은 아래에서 쓸기 박 수로 다시 나누므로 함께 좁아진다.
                    if (w.IsReaction) sweepBeats = Mathf.Min(sweepBeats, Mathf.Max(1, _reactionMaxBeats - _waveWarningBeats));
                    w.EndBeat = _beatIndex + sweepBeats;
                    w.Sweeping = true;
                    w.SweepStart = beatTime;
                    w.LineStep = Mathf.Max(0f, sweepBeats * _beatInterval - _pushDuration) / gaps;
                }
                else if (w.Sweeping && _beatIndex >= w.EndBeat)
                {
                    // 마지막 줄이 다 돌아간 박동에서 파도가 끝나고, 쉰 박을 이 박동부터 다시 센다.
                    _pushes.RemoveAll(p => p.IsWave);
                    _wave = null;
                    _beatsSinceWave = 0;
                    if (w.IsReaction) _waveCompleted = true;
                    return true;
                }
                return false;
            }
            if (mode == ThreatMode.Reaction)
            {
                if (!_reactionPending) return false;
                _reactionPending = false;
                StartWave(player, _reactionRings, _reactionSectors, true);
                return false;
            }
            _beatsSinceWave++;
            if (!waveBlocked && _beatsSinceWave >= _waveRestBeats) StartWave(player, _waveRings, _waveSectors, false);
            return false;
        }

        /// <summary>
        /// 플레이어 칸을 가운데 둔 범위와 나아가는 방향을 정하고, 범위의 칸마다 파도가 들어오는 쪽 벽을 줄로 묶는다.
        /// 평소 파도의 범위가 단서 공간에 걸리면 플레이어 칸을 품는 다른 범위 중 가장 가까운 것으로 옮기고, 그런 범위가 없으면 시작하지 않는다.
        /// 범위가 미로 끝에 붙으면 안팎 방향은 플레이어에게서 먼 쪽 끝에서 출발하도록 뒤집고, 범위를 옮겼으면 시계와 반시계 방향도 같게 뒤집는다.
        /// 들어오는 쪽이 열린 칸과 위협이 쉬는 칸은 밀지 않는다. 범위 안 미는 벽 예고와 날아오는 벽 예고는 지운다.
        /// player, sizeRings, sizeSectors, isReaction을 사용하며, 파도와 위협 목록을 바꾸고 파도를 시작했으면 true를 반환한다.
        /// </summary>
        private bool StartWave(Vector2 player, int sizeRings, int sizeSectors, bool isReaction)
        {
            int rings = Mathf.Min(sizeRings, _layout.Rings);
            int sectors = Mathf.Min(sizeSectors, _layout.Sectors);
            int pr = _layout.RingAt(player.magnitude);
            int ps = _layout.SectorAt(player);
            int q0 = Mathf.Clamp(pr - (rings - 1) / 2, 0, _layout.Rings - rings);
            int k0 = -((sectors - 1) / 2);
            int centerQ0 = q0;
            int centerK0 = k0;
            // 평소 파도는 경고 범위와 실제로 밀리는 칸이 같도록 단서 공간에 걸리지 않는 범위만 쓴다.
            if (!isReaction && !FindClearRange(pr, ps, rings, sectors, ref q0, ref k0)) return false;
            bool moved = q0 != centerQ0 || k0 != centerK0;
            int q1 = q0 + rings - 1;
            var secs = new List<int>();
            for (int j = 0; j < sectors; j++) secs.Add(_layout.Mod(ps + k0 + j));
            var secSet = new HashSet<int>(secs);
            PushSide dir = WAVE_DIRECTIONS[Mathf.Min(3, Mathf.FloorToInt(_random.Next() * 4f))];
            // 범위가 미로 끝에 붙어 플레이어가 가운데가 아니면, 안팎 방향은 플레이어에게서 먼 쪽 끝에서 출발하도록 뒤집는다.
            if (dir == PushSide.In && pr - q0 < q1 - pr) dir = PushSide.Out;
            else if (dir == PushSide.Out && q1 - pr < pr - q0) dir = PushSide.In;
            // 단서 공간을 피해 범위를 옮겼으면, 시계와 반시계 방향도 플레이어에게서 먼 쪽 끝에서 출발하게 한다.
            else if (moved && dir == PushSide.Ccw && -k0 < sectors - 1 + k0) dir = PushSide.Cw;
            else if (moved && dir == PushSide.Cw && sectors - 1 + k0 < -k0) dir = PushSide.Ccw;

            // 범위 안 칸으로 들어올 미는 벽 예고와 예고 중인 날아오는 벽을 지운다. 이미 밀거나 날고 있는 것은 끝까지 간다.
            _pushes.RemoveAll(p => p.Warning && p.Ring >= q0 && p.Ring <= q1 && secSet.Contains(p.Sector));
            _flights.RemoveAll(f => !f.Flying && !f.Forming);
            var busy = new HashSet<int>();
            foreach (Push p in _pushes) busy.Add(p.Wall);
            var mine = new HashSet<int>();
            PushSide from = Opposite(dir);
            var ringOrder = new List<int>();
            for (int r = q0; r <= q1; r++) ringOrder.Add(r);
            if (dir == PushSide.Out) ringOrder.Reverse();
            var secOrder = new List<int>(secs);
            if (dir == PushSide.Cw) secOrder.Reverse();
            bool radialTravel = dir == PushSide.In || dir == PushSide.Out;
            var lines = new List<List<Push>>();
            foreach (int a in radialTravel ? ringOrder : secOrder)
            {
                var line = new List<Push>();
                foreach (int b in radialTravel ? secOrder : ringOrder)
                {
                    int r = radialTravel ? a : b;
                    int sc = radialTravel ? b : a;
                    // 반응은 단서 자리에서 시작하므로 단서 둘레를 빼면 가만히 서서 피할 수 있다. 반응 파도는 빼지 않는다.
                    if (!isReaction && _isProtected(r, sc)) continue;
                    int id = _layout.Edge(r, sc, from);
                    if (!_layout.HasWall(id) || !busy.Add(id)) continue;
                    mine.Add(id);
                    line.Add(new Push(id, r, sc, dir, true, false, 0f));
                }
                lines.Add(line);
            }
            _wave = new Wave(dir, q0, q1, ps + k0, secSet, lines, mine, isReaction);
            return true;
        }

        /// <summary>
        /// 플레이어 칸을 품는 범위 중 단서 공간에 걸리지 않고 지금 범위에 가장 가까운 것을 찾는다.
        /// pr, ps(플레이어 고리와 칸), rings, sectors(범위 크기), q0(시작 고리), k0(플레이어 칸에서 시작 칸까지의 차이)를 사용하며,
        /// 찾으면 q0와 k0를 그 범위로 바꾸고 true를, 없으면 false를 반환한다.
        /// </summary>
        private bool FindClearRange(int pr, int ps, int rings, int sectors, ref int q0, ref int k0)
        {
            if (RangeIsClear(q0, ps + k0, rings, sectors)) return true;
            int bestScore = int.MaxValue;
            int bestQ0 = q0;
            int bestK0 = k0;
            int qMin = Mathf.Max(0, pr - rings + 1);
            int qMax = Mathf.Min(pr, _layout.Rings - rings);
            for (int q = qMin; q <= qMax; q++)
            {
                for (int k = -(sectors - 1); k <= 0; k++)
                {
                    int score = Mathf.Abs(q - q0) + Mathf.Abs(k - k0);
                    if (score >= bestScore || !RangeIsClear(q, ps + k, rings, sectors)) continue;
                    bestScore = score;
                    bestQ0 = q;
                    bestK0 = k;
                }
            }
            if (bestScore == int.MaxValue) return false;
            q0 = bestQ0;
            k0 = bestK0;
            return true;
        }

        /// <summary>
        /// 시작 고리 q0와 시작 칸 s0에서 고리 rings개, 칸 sectors개만큼의 범위가 모두 단서 공간 밖인지 확인한다.
        /// q0, s0, rings, sectors와 단서 공간 판정을 사용하며, 모두 밖이면 true를 반환한다.
        /// </summary>
        private bool RangeIsClear(int q0, int s0, int rings, int sectors)
        {
            for (int r = q0; r < q0 + rings; r++)
            {
                for (int j = 0; j < sectors; j++)
                {
                    if (_isProtected(r, _layout.Mod(s0 + j))) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 반대 방향을 계산한다.
        /// side를 사용하며, 반대쪽 방향을 반환한다.
        /// </summary>
        private static PushSide Opposite(PushSide side)
        {
            switch (side)
            {
                case PushSide.In: return PushSide.Out;
                case PushSide.Out: return PushSide.In;
                case PushSide.Ccw: return PushSide.Cw;
                default: return PushSide.Ccw;
            }
        }

        /// <summary>
        /// 쓸기 중인 파도에서 차례가 된 줄의 벽을 미는 벽 목록과 이번 단계 시작 목록에 넣는다.
        /// _wave와 지금 시각을 사용하며, _pushes, _started, 파도의 다음 줄 번호를 바꾼다.
        /// </summary>
        private void LaunchWaveLines()
        {
            Wave w = _wave;
            if (w == null || !w.Sweeping) return;
            while (w.NextLine < w.Lines.Count && _time >= w.SweepStart + w.NextLine * w.LineStep)
            {
                float start = w.SweepStart + w.NextLine * w.LineStep;
                foreach (Push c in w.Lines[w.NextLine])
                {
                    if (!_layout.HasWall(c.Wall)) continue;
                    c.Start = start;
                    _pushes.Add(c);
                    _started.Add(c);
                }
                w.NextLine++;
            }
        }

        /// <summary>
        /// 밀고 있는 벽마다 밀려 나온 정도를 계산하고, 다 돌아간 벽은 지운다.
        /// 지금 시각, _pushDuration을 사용하며, 미는 벽의 Extent와 목록을 바꾼다.
        /// </summary>
        private void UpdateExtents()
        {
            for (int i = _pushes.Count - 1; i >= 0; i--)
            {
                Push p = _pushes[i];
                if (p.Warning) continue;
                float u = (_time - p.Start) / _pushDuration;
                if (u >= 1f)
                {
                    _pushes.RemoveAt(i);
                    continue;
                }
                p.Extent = Mathf.Sin(Mathf.PI * Mathf.Max(0f, u));
            }
        }

        /// <summary>
        /// 미는 벽 자리에 몸이 닿았는지 보고, 닿았으면 미는 방향으로 밀어낸다. 이번 단계에 밀기가 시작된 벽은 이동 전 자리에서도 닿았는지 본다.
        /// 밀어낸 뒤 벽 충돌을 다시 풀고, 그 결과가 다시 미는 벽 자리에 들어가면 한 번 더 민다. 마지막은 늘 벽 충돌 풀기로 끝난다.
        /// body, _pushes, _started를 사용하며, body 위치를 바꾸고 닿았으면 true를 반환한다.
        /// </summary>
        private bool PushContact(PlayerBody body)
        {
            bool hit = false;
            foreach (Push p in _started)
            {
                if (!_layout.PushTouches(p.Wall, p.Side, _pushDepth * p.Extent, body.Previous, body.Radius)) continue;
                hit = true;
                break;
            }
            for (int iteration = 0; iteration < 8; iteration++)
            {
                bool moved = false;
                foreach (Push p in _pushes)
                {
                    if (p.Warning) continue;
                    float depth = _pushDepth * p.Extent;
                    if (!_layout.PushTouches(p.Wall, p.Side, depth, body.Position, body.Radius)) continue;
                    hit = true;
                    if (_layout.PushOut(p.Wall, p.Side, depth, body)) moved = true;
                }
                if (!moved) break;
                _layout.Resolve(body);
                _layout.KeepInPupil(body);
            }
            return hit;
        }

        /// <summary>
        /// 날아오는 벽을 진행한다. 켜져 있으면 정해진 간격마다 근처 벽 하나를 골라 예고하고, 예고가 끝나면 벽을 빼고 그 자리에서 가시로 모양을 바꾼 뒤
        /// 가시 끝이 가리키는 쪽으로 돌지 않고 곧게 날린다. 날고 있는 가시가 몸에 닿으면 맞음으로 친다.
        /// dt, body, spawn(새 벽을 고를지)을 사용하며, 날아오는 벽 목록, 벽 활성 상태, 빠진 자리 목록을 바꾸고 맞았으면 true를 반환한다.
        /// </summary>
        private bool UpdateFlights(float dt, PlayerBody body, bool spawn)
        {
            if (spawn)
            {
                _flightTimer -= dt;
                if (_flightTimer <= 0f)
                {
                    SpawnFlight(body.Position);
                    _flightTimer = Mathf.Lerp(_flightInterval.x, _flightInterval.y, _random.Next());
                }
            }
            bool hit = false;
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                Flight f = _flights[i];
                f.Time += dt;
                if (!f.Flying && !f.Forming)
                {
                    if (!_layout.HasWall(f.Wall))
                    {
                        _flights.RemoveAt(i);
                        continue;
                    }
                    if (f.Time >= _flightWarning) Detach(f, body.Position);
                    continue;
                }
                if (f.Forming)
                {
                    MorphSpike(f, Mathf.SmoothStep(0f, 1f, f.Time / _spikeFormSeconds));
                    if (f.Time < _spikeFormSeconds) continue;
                    f.Forming = false;
                    f.Flying = true;
                    f.Time = 0f;
                    f.Velocity = f.Aim * _flightSpeed;
                    continue;
                }
                f.Position += f.Velocity * dt;
                if (PieceDistance(f, body.Position) < body.Radius) hit = true;
                if (f.Position.magnitude <= _layout.Outer + _flightExitMargin) continue;
                DestroyPiece(f);
                _flights.RemoveAt(i);
            }
            return hit;
        }

        /// <summary>
        /// 날릴 벽을 고른다. 테두리가 아닌 켜진 벽 중 플레이어에게서 정해진 거리 안의 벽에서 같은 확률로 뽑는다. 미는 중인 벽은 고르지 않는다.
        /// player와 _flightDistance를 사용하며, 날아오는 벽 목록에 예고를 더한다.
        /// </summary>
        private void SpawnFlight(Vector2 player)
        {
            CollectBusyFlights();
            foreach (Push p in _pushes) _busyWalls.Add(p.Wall);
            var candidates = new List<int>();
            for (int id = 0; id < _layout.WallCount; id++)
            {
                if (!_layout.HasWall(id) || _layout.IsBoundary(id) || _busyWalls.Contains(id)) continue;
                float d = Vector2.Distance(player, _layout.WallMid(id));
                if (d >= _flightDistance.x && d <= _flightDistance.y) candidates.Add(id);
            }
            if (candidates.Count == 0) return;
            int wall = candidates[Mathf.Min(candidates.Count - 1, Mathf.FloorToInt(_random.Next() * candidates.Count))];
            _flights.Add(new Flight(wall, _layout.PiecePoints(wall), _layout.WallMid(wall)));
        }

        /// <summary>
        /// 예고가 끝난 벽을 빼고 그 자리에 가시 선을 만든다. 가시 끝이 가리킬 방향은 이 순간 플레이어가 있는 쪽으로 정한다. 빠진 자리는 정해진 시간 뒤 다시 막힌다.
        /// f와 player를 사용하며, 벽 활성 상태, 빠진 자리 목록, 가시의 방향·모양·그림 오브젝트와 진행 상태를 바꾼다.
        /// </summary>
        private void Detach(Flight f, Vector2 player)
        {
            MazeWall wall = _layout.WallAt(f.Wall);
            f.Pivot = MakeSpike(wall.GetComponentInChildren<LineRenderer>(true));
            f.Line = f.Pivot.GetComponent<LineRenderer>();
            ResetWall(f.Wall);
            _layout.SetWall(f.Wall, false);
            _gaps.Add(new Gap(f.Wall, _gapSeconds));
            Vector2 toward = player - f.Position;
            f.Aim = toward.sqrMagnitude > 1e-8f ? toward.normalized : Vector2.up;
            f.Forming = true;
            f.Time = 0f;
            MorphSpike(f, 0f);
        }

        /// <summary>
        /// 가시 모양을 벽 모양과 가시 모양 사이 t만큼으로 정한다. 벽의 뒤쪽 끝은 가시 밑동으로, 앞쪽 끝은 가시 끝으로 옮기고, 끝으로 갈수록 가늘어지게 반폭을 줄인다.
        /// f(벽 모양 점, 가시 방향)와 t(0 = 벽, 1 = 가시), 가시 길이와 폭, 벽 반폭을 사용하며, 가시의 밑동·끝 점과 반폭을 바꾼다.
        /// </summary>
        private void MorphSpike(Flight f, float t)
        {
            Vector2 a = f.Points[0];
            Vector2 b = f.Points[f.Points.Length - 1];
            // 가시 방향으로 더 앞에 있는 벽 끝이 가시 끝이 된다.
            if (Vector2.Dot(a, f.Aim) > Vector2.Dot(b, f.Aim)) (a, b) = (b, a);
            f.Shape[0] = Vector2.Lerp(a, -f.Aim * (_spikeLength * 0.35f), t);
            f.Shape[1] = Vector2.Lerp(b, f.Aim * (_spikeLength * 0.65f), t);
            f.BaseHalf = Mathf.Lerp(_layout.HalfWall, _spikeWidth * 0.5f, t);
            f.TipHalf = Mathf.Lerp(_layout.HalfWall, 0f, t);
        }

        /// <summary>
        /// 가시 선 오브젝트를 만든다. 밑동에서 끝으로 가늘어지는 선 하나로 그리고, 떨어진 벽 선의 재질과 그리기 순서를 따르며 날아오는 벽 예고 색으로 칠한다. 점은 월드 좌표로 그린다.
        /// source(떨어진 벽의 선)와 _flightWarningColor를 사용하며, 가시 오브젝트 Transform을 반환한다.
        /// </summary>
        private Transform MakeSpike(LineRenderer source)
        {
            var go = new GameObject("가시");
            go.transform.SetParent(_flightParent, false);
            LineRenderer line = Shapes.Ensure(go, source.sharedMaterial, 0);
            line.useWorldSpace = true;
            line.loop = false;
            line.positionCount = _spikePoints.Length;
            line.widthMultiplier = 1f;
            line.sortingOrder = source.sortingOrder + 1;
            Shapes.SetColor(line, _flightWarningColor);
            return go.transform;
        }

        /// <summary>
        /// 날아가는 조각 그림을 지운다.
        /// f를 사용하며, 조각 회전축 오브젝트를 지운다.
        /// </summary>
        private static void DestroyPiece(Flight f)
        {
            if (f.Pivot != null) Destroy(f.Pivot.gameObject);
            f.Pivot = null;
        }

        /// <summary>
        /// 날아가는 가시의 겉면과 점 사이의 거리를 계산한다. 밑동에서 끝까지 가늘어지는 폭을 뺀다.
        /// f와 p를 사용하며, 칸 단위 거리를 반환한다(겹치면 0보다 작다).
        /// </summary>
        private static float PieceDistance(Flight f, Vector2 p)
        {
            Vector2 a = f.Position + f.Shape[0];
            Vector2 ab = f.Shape[1] - f.Shape[0];
            float t = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t) - Mathf.Lerp(f.BaseHalf, f.TipHalf, t);
        }

        /// <summary>
        /// 빠진 벽 자리를 다시 세운다. 시간이 다 됐어도 플레이어가 그 자리 가까이 있으면 떠날 때까지 기다린다.
        /// dt, player, _gapClearance를 사용하며, 빠진 자리 목록과 벽 활성 상태를 바꾼다.
        /// </summary>
        private void RestoreGaps(float dt, Vector2 player)
        {
            for (int i = _gaps.Count - 1; i >= 0; i--)
            {
                Gap g = _gaps[i];
                g.Left -= dt;
                if (g.Left > 0f || _layout.Distance(g.Wall, player) <= _gapClearance) continue;
                _layout.SetWall(g.Wall, true);
                _gaps.RemoveAt(i);
            }
        }

        /// <summary>
        /// 위협을 그림에 반영한다. 지난 프레임에 움직인 벽을 제자리로 돌린 뒤, 예고 중인 벽은 떨리며 물들고, 밀고 있는 벽은 물든 채 칸 안으로 나오고,
        /// 파도 경고는 범위를 칠하고 방향 화살표를 그리며, 범위의 벽이 함께 떨고 처음 밀 줄은 굵게 물든다. 날아가는 조각은 위치와 회전을 옮긴다.
        /// 위협 목록과 그림 설정을 사용하며, 벽 오브젝트의 Transform과 빛남, 조각 Transform을 바꾼다.
        /// </summary>
        private void ApplyLook()
        {
            ResetMovedWalls();
            foreach (Push p in _pushes)
            {
                MazeWall wall = _layout.WallAt(p.Wall);
                if (wall == null) continue;
                if (p.Warning)
                {
                    Tremble(p.Wall, wall);
                    wall.Glow(_pushWarningColor, PUSH_GLOW_SECONDS);
                    continue;
                }
                // 밀고 들어와 있는 동안에도 물든 채 굵게 보이고, 파도 벽은 파도 색으로 물든다.
                wall.Glow(p.IsWave ? _waveWarningColor : _pushWarningColor, PUSH_GLOW_SECONDS);
                Displace(p, wall);
            }
            bool warning = _wave != null && !_wave.Sweeping;
            SetWaveMarksVisible(warning);
            if (warning)
            {
                DrawWaveMarks(_wave);
                int first = _wave.Lines.FindIndex(line => line.Count > 0);
                for (int i = 0; i < _wave.Lines.Count; i++)
                {
                    foreach (Push c in _wave.Lines[i])
                    {
                        MazeWall wall = _layout.WallAt(c.Wall);
                        if (wall == null || !wall.gameObject.activeSelf) continue;
                        Tremble(c.Wall, wall);
                        // 범위의 벽은 모두 함께 떨고, 파도가 출발하는 먼 쪽 끝의 처음 밀 줄만 굵게 물들어 더 강하게 보인다.
                        if (i == first) wall.Glow(_waveWarningColor, _glowFadeSeconds);
                    }
                }
            }
            foreach (Flight f in _flights)
            {
                if (!f.Flying && !f.Forming)
                {
                    MazeWall wall = _layout.WallAt(f.Wall);
                    if (wall == null) continue;
                    Tremble(f.Wall, wall);
                    wall.Glow(_flightWarningColor, _glowFadeSeconds);
                    continue;
                }
                if (f.Line == null) continue;
                for (int k = 0; k < _spikePoints.Length; k++) _spikePoints[k] = _layout.ToWorld(f.Position + f.Shape[k]);
                f.Line.SetPositions(_spikePoints);
                f.Line.startWidth = f.BaseHalf * 2f * _layout.CellWorld;
                f.Line.endWidth = f.TipHalf * 2f * _layout.CellWorld;
            }
        }

        /// <summary>
        /// 파도 경고 범위와 방향 화살표를 켜거나 끈다.
        /// visible을 사용하며, 범위와 화살표 선의 표시 상태를 바꾼다.
        /// </summary>
        private void SetWaveMarksVisible(bool visible)
        {
            if (_waveRange.enabled != visible) _waveRange.enabled = visible;
            if (_waveArrow.enabled != visible) _waveArrow.enabled = visible;
            if (_waveArrowHead.enabled != visible) _waveArrowHead.enabled = visible;
        }

        /// <summary>
        /// 파도 경고 범위를 고리 조각으로 칠하고, 파도가 출발하는 먼 쪽 끝에서 플레이어 쪽으로 나아가는 방향 화살표를 그린다.
        /// 안팎 방향은 범위 가운데 각도를 지나는 반지름 화살표, 시계와 반시계 방향은 범위 가운데 고리를 따라가는 원호 화살표다.
        /// w와 화살표 설정을 사용하며, 범위와 화살표 선의 점, 굵기, 색을 바꾼다.
        /// </summary>
        private void DrawWaveMarks(Wave w)
        {
            float cell = _layout.CellWorld;
            float sectorDeg = _layout.SectorAngle * Mathf.Rad2Deg;
            float rOut = (_layout.Outer - w.FirstRing) * cell;
            float rIn = (_layout.Outer - w.LastRing - 1) * cell;
            float rMid = (rOut + rIn) * 0.5f;
            float a0 = w.StartSector * sectorDeg;
            float a1 = a0 + w.SectorCount * sectorDeg;
            int segments = Mathf.Max(4, w.SectorCount * 4);

            Shapes.SetArc(_waveRange, rMid, a0, a1, segments);
            _waveRange.numCapVertices = 0;
            _waveRange.widthMultiplier = rOut - rIn;
            Shapes.SetColor(_waveRange, new Color(_waveWarningColor.r, _waveWarningColor.g, _waveWarningColor.b, _waveWarningColor.a * _waveRangeAlpha));
            _waveRange.sortingOrder = _waveSortingOrder.x;

            float inset = _waveArrowInset * cell;
            Vector3 tip;
            Vector3 dir;
            if (w.Direction == PushSide.In || w.Direction == PushSide.Out)
            {
                float am = (a0 + a1) * 0.5f;
                bool inward = w.Direction == PushSide.In;
                float from = inward ? rOut - inset : rIn + inset;
                float to = inward ? rIn + inset : rOut - inset;
                Vector3 tail = Shapes.Polar(from, am);
                tip = Shapes.Polar(to, am);
                Shapes.SetPoints(_waveArrow, new[] { tail, tip }, false);
                dir = (tip - tail).normalized;
            }
            else
            {
                float insetDeg = inset / Mathf.Max(0.01f, rMid) * Mathf.Rad2Deg;
                bool ccw = w.Direction == PushSide.Ccw;
                float from = ccw ? a0 + insetDeg : a1 - insetDeg;
                float to = ccw ? a1 - insetDeg : a0 + insetDeg;
                Shapes.SetArc(_waveArrow, rMid, from, to, segments);
                tip = Shapes.Polar(rMid, to);
                float rad = to * Mathf.Deg2Rad;
                dir = new Vector3(-Mathf.Sin(rad), Mathf.Cos(rad), 0f) * (ccw ? 1f : -1f);
            }
            float head = _waveArrowHeadLength * cell;
            Vector3 left = Quaternion.Euler(0f, 0f, _waveArrowHeadAngle) * -dir * head;
            Vector3 right = Quaternion.Euler(0f, 0f, -_waveArrowHeadAngle) * -dir * head;
            Shapes.SetPoints(_waveArrowHead, new[] { tip + left, tip, tip + right }, false);
            foreach (LineRenderer line in new[] { _waveArrow, _waveArrowHead })
            {
                line.widthMultiplier = _waveArrowWidth;
                Shapes.SetColor(line, _waveWarningColor);
                line.sortingOrder = _waveSortingOrder.y;
            }
        }

        /// <summary>
        /// 벽을 제자리 둘레로 조금 흔든다.
        /// id, wall, _trembleDistance를 사용하며, 벽 Transform 위치와 움직인 벽 목록을 바꾼다.
        /// </summary>
        private void Tremble(int id, MazeWall wall)
        {
            wall.transform.localPosition = (Vector3)(UnityEngine.Random.insideUnitCircle * _trembleDistance);
            _movedWalls.Add(id);
        }

        /// <summary>
        /// 밀고 있는 벽을 칸 안으로 옮겨 그린다. 원호 벽은 동공 한가운데를 기준으로 크기를 바꿔 반지름을, 방사 벽은 동공 한가운데를 축으로 돌려 각도를 옮긴다.
        /// p, wall, _pushDepth를 사용하며, 벽 Transform의 크기와 회전, 움직인 벽 목록을 바꾼다.
        /// </summary>
        private void Displace(Push p, MazeWall wall)
        {
            float depth = _pushDepth * p.Extent;
            if (_layout.IsArc(p.Wall))
            {
                float radius = _layout.WallRadius(p.Wall);
                float scale = (radius + (p.Side == PushSide.In ? -depth : depth)) / radius;
                wall.transform.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                float degrees = depth * _layout.SectorAngle * Mathf.Rad2Deg * (p.Side == PushSide.Ccw ? 1f : -1f);
                wall.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
            }
            _movedWalls.Add(p.Wall);
        }

        /// <summary>
        /// 움직였던 벽을 모두 제자리로 돌린다.
        /// _movedWalls를 사용하며, 벽 Transform과 움직인 벽 목록을 바꾼다.
        /// </summary>
        private void ResetMovedWalls()
        {
            if (_layout == null) return;
            foreach (int id in _movedWalls) ResetWallTransform(_layout.WallAt(id));
            _movedWalls.Clear();
        }

        /// <summary>
        /// 벽 하나를 제자리로 돌리고 움직인 벽 목록에서 뺀다.
        /// id를 사용하며, 벽 Transform과 움직인 벽 목록을 바꾼다.
        /// </summary>
        private void ResetWall(int id)
        {
            ResetWallTransform(_layout.WallAt(id));
            _movedWalls.Remove(id);
        }

        /// <summary>
        /// 벽 Transform을 처음 자리(위치 0, 회전 없음, 크기 1)로 돌린다.
        /// wall을 사용하며, 벽 Transform을 바꾼다.
        /// </summary>
        private static void ResetWallTransform(MazeWall wall)
        {
            if (wall == null) return;
            Transform t = wall.transform;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
        }
    }
}

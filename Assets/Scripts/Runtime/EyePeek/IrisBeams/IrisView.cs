using System.Collections;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>원래 미로의 회전선과 노드에 광선, 고정 표적, 고리별 가림막을 배치한다.</summary>
    public sealed class IrisView : MonoBehaviour
    {
        private const int DEFLECTOR_CAP_VERTICES = 32;

        [Header("미로 반지름에 대한 비율")]
        [SerializeField, Range(0.25f, 0.65f)] private float _inner = 0.43f;
        [SerializeField, Range(0.55f, 0.8f)] private float _outer = 0.68f;
        [SerializeField, Range(0.81f, 1f)] private float _goal = 0.91f;
        [SerializeField, Min(0.1f)] private float _emitterScale = 1.22f;
        [SerializeField, Min(0f)] private float _emitterRadius = 0.18f;
        [SerializeField, Range(0.05f, 0.45f)] private float _goalHalfWidth = 0.28f;
        [SerializeField, Min(0.1f)] private float _blockWidth = 2.2f;
        [SerializeField, Min(0.1f)] private float _goalWidth = 3.4f;
        [SerializeField, Min(0.05f)] private float _deflectorRadius = 0.24f;

        [Header("기존 미로의 경로와 선택 색")]
        [SerializeField] private Color _connected;
        [SerializeField] private Color _miss;
        [SerializeField] private Color _idle;
        [SerializeField, Min(0.01f)] private float _width;
        [SerializeField] private int _order;

        [Header("광선 번짐")]
        [SerializeField] private Material _glowMaterial;
        [SerializeField, Range(1f, 6f)] private float _glowWidth = 3.6f;
        [SerializeField, Range(0f, 1f)] private float _glowOpacity = 0.32f;

        [Header("눈물과 갈라진 빛")]
        [SerializeField, Min(0.05f)] private float _prismRadius = 0.205f;
        [SerializeField, Min(0.1f)] private float _wavePeriod = 2.2f;
        [SerializeField, Range(0f, 0.28f)] private float _waveHeight = 0.16f;
        [SerializeField] private Color _water = new Color(0.32f, 0.72f, 1f, 1f);
        [SerializeField] private Color _violet = new Color(0.75f, 0.57f, 1f, 1f);
        [SerializeField, InspectorName("눈물과 굴절 노드 확대")] private IrisPrismFocus _prismFocus = new IrisPrismFocus();

        [Header("기억 조각과 동공 전환")]
        [Tooltip("표적 끝에서 동공으로 감겨 들어가는 정도")]
        [SerializeField, Range(0.15f, 0.72f)] private float _curl = 0.54f;
        [SerializeField, Min(0.01f)] private float _threadWidth = 0.043f;
        [SerializeField] private IrisEyePull _eyePull = new IrisEyePull();
        [SerializeField] private Material _memoryLight;
        [SerializeField, Min(0.05f)] private float _gemRadius = 0.65f;
        [Tooltip("대화 중 선택지 위로 띄울 조각 높이. 홍채 반경의 비율이다.")]
        [SerializeField, Range(0f, 0.6f)] private float _talkGemLift = 0.32f;
        [Tooltip("마지막에 조각을 배치할 반경을 홍채 반경의 비율로 정한다.")]
        [SerializeField, Range(0.35f, 0.8f)] private float _collectionRadius = 0.56f;

        [Header("감정 파동과 굴절 벽 등장 (초)")]
        [SerializeField, Min(0.1f)] private float _pulseSeconds = 0.92f;
        [SerializeField, Min(0f)] private float _stillSeconds = 0.32f;
        [SerializeField, Min(0.1f)] private float _focusSeconds = 0.86f;
        [SerializeField, Min(0.1f)] private float _echoSeconds = 0.4f;

        private readonly List<LineRenderer> _blocks = new List<LineRenderer>();
        private readonly Dictionary<int, IrisMemoryGem> _gems = new Dictionary<int, IrisMemoryGem>();
        private Transform _drawing;
        private IrisPassage _passage;
        private IrisSurge _surge;
        private IrisPrism _prism;
        private IrisMemoryGem _reward;
        private LineRenderer[] _rays;
        private LineRenderer[] _glows;
        private LineRenderer[] _targets;
        private Transform _paths;
        private PupilSeal _seal;
        private Camera _camera;

        internal RingMaze Maze { get; private set; }
        internal bool DeflectorVisible { get; private set; }
        internal float GoalRadius => Maze.MazeOuterRadius * _goal;
        private float Degrees => 360f / Maze.Layout.Sectors;

        /// <summary>기존 미로 maze와 동공 seal을 받아 그림과 드래그에 쓸 월드 좌표계를 연결한다.</summary>
        internal void Bind(RingMaze maze, PupilSeal seal)
        {
            Maze = maze;
            _seal = seal;
            _camera = Camera.main;
        }

        /// <summary>stage의 시작 배치와 가림막 반폭 halfWidth를 읽어 원래 미로의 노드와 선을 배치한다.</summary>
        internal void Prepare(IrisBeamStage stage, float halfWidth)
        {
            int count = stage.Layout.RingCount;
            var radii = new float[count];
            for (int ring = 0; ring < count; ring++)
                radii[ring] = Maze.MazeOuterRadius * Mathf.Lerp(_outer, _inner, ring / (float)(count - 1));

            _drawing = Maze.DrawLayout(stage.Layout, radii);
            _paths = new GameObject("광선과 표적").transform;
            _paths.SetParent(_drawing, false);
            _paths.gameObject.SetActive(false);
            Maze.SelectedRing = 0;
            if (_seal != null) _seal.Show();
            int sources = stage.Layout.NodeCount;
            int lines = sources + (stage.HasPrism ? IrisPrism.BRANCHES : 0);
            _rays = new LineRenderer[lines];
            _glows = new LineRenderer[lines];
            _blocks.Clear();
            _targets = new LineRenderer[stage.Goals.Length];
            for (int i = 0; i < sources; i++)
                Maze.NodeView(i).transform.localScale = Vector3.one * _emitterScale;
            for (int i = 0; i < lines; i++)
            {
                _rays[i] = CreateLine(i < sources ? "빛" : "갈라진 빛", _width, _order);
                if (_glowMaterial != null && _glowOpacity > 0f)
                {
                    _glows[i] = CreateLine("빛 번짐", _width * _glowWidth, _order);
                    _glows[i].sharedMaterial = _glowMaterial;
                    _glows[i].numCapVertices = 0;
                }
            }
            for (int i = 0; i < count; i++)
            {
                foreach (int wall in stage.Layout.Ring(i).Walls)
                {
                    LineRenderer block = CreateArc("가림막", radii[i], wall, halfWidth, _blockWidth);
                    Shapes.SetColor(block, _idle);
                    AttachBlock(block, i);
                }
            }
            DeflectorVisible = false;
            for (int i = 0; i < _targets.Length; i++)
                _targets[i] = CreateArc("표적", GoalRadius, stage.Goals[i], _goalHalfWidth, _goalWidth);
            _prism = stage.HasPrism ? new IrisPrism(this, _prismRadius, _water) : null;
        }

        /// <summary>눈물에 쓸 이름 name, 굵기 width, 상대 순서 layer를 받아 기존 선이나 번짐 재질로 그릴 획을 반환한다.</summary>
        internal LineRenderer PrismStroke(string name, float width, int layer, bool glow = false)
        {
            LineRenderer line = CreateLine(name, width, _order + layer);
            if (glow && _glowMaterial != null) line.sharedMaterial = _glowMaterial;
            return line;
        }

        /// <summary>벽의 선 block을 ring에 붙여 함께 회전시키고 빛이 나타날 때까지 감춘다.</summary>
        private void AttachBlock(LineRenderer block, int ring)
        {
            block.transform.SetParent(Maze.RingRoot(ring), false);
            block.enabled = _paths.gameObject.activeSelf;
            _blocks.Add(block);
        }

        /// <summary>stage의 고리에 굴절 벽을 붙이고 광선 판정을 켠다.</summary>
        internal void CreateDeflector(IrisBeamStage stage)
        {
            DeflectorVisible = true;
            var (wall, exit) = stage.Deflector(Maze, 0f, GoalRadius);
            Vector2 outward = wall.normalized * _deflectorRadius;
            Vector2 forward = (exit - wall).normalized * _deflectorRadius;
            Vector2 side = Vector2.Perpendicular(forward);
            LineRenderer rim = CreateLine("굴절 벽 테두리", _deflectorRadius * 2f, _order + 2);
            rim.numCapVertices = DEFLECTOR_CAP_VERTICES;
            Shapes.SetBlob(rim, rim.widthMultiplier);
            rim.transform.localPosition = wall;
            Shapes.SetColor(rim, _idle);
            AttachBlock(rim, stage.DeflectorRing);

            LineRenderer face = CreateLine("굴절 벽 바탕", _deflectorRadius * 1.78f, _order + 3);
            face.numCapVertices = DEFLECTOR_CAP_VERTICES;
            Shapes.SetBlob(face, face.widthMultiplier);
            face.transform.localPosition = wall;
            Shapes.SetColor(face, Color.black);
            AttachBlock(face, stage.DeflectorRing);

            Vector2 corner = wall - (outward + forward) * 0.17f;
            Vector2 tip = corner + forward * 0.8f;
            LineRenderer arrow = CreateLine("빛이 꺾이는 방향", _deflectorRadius * 0.2f, _order + 4);
            arrow.positionCount = 3;
            arrow.SetPosition(0, corner + outward * 0.87f);
            arrow.SetPosition(1, corner);
            arrow.SetPosition(2, tip);
            Shapes.SetColor(arrow, Color.white);
            AttachBlock(arrow, stage.DeflectorRing);

            LineRenderer head = CreateLine("화살촉", arrow.widthMultiplier, _order + 4);
            head.positionCount = 3;
            head.SetPosition(0, tip - forward * 0.34f + side * 0.34f);
            head.SetPosition(1, tip);
            head.SetPosition(2, tip - forward * 0.34f - side * 0.34f);
            Shapes.SetColor(head, Color.white);
            AttachBlock(head, stage.DeflectorRing);
        }

        /// <summary>현재 판의 노드 위치 point를 월드 좌표로 옮겨 대화창 위에 확대해 보여 준다.</summary>
        internal IEnumerator FocusNode(Vector2 point) => _prismFocus.Approach(_camera, _drawing.TransformPoint(point));

        /// <summary>마지막 독백을 넘긴 뒤 확대 전의 카메라 위치와 크기로 돌아간다.</summary>
        internal IEnumerator LeaveNode() => _prismFocus.Return();

        /// <summary>현재 판의 선과 번짐 재질, 색을 사용해 홍채 안에서만 움직이는 파동을 만든다.</summary>
        private IrisSurge CreateSurge()
        {
            LineRenderer main = CreateLine("감정 파동", _width * 0.58f, _order + 5);
            LineRenderer echo = CreateLine("파동의 여운", _width * 0.25f, _order + 5);
            LineRenderer glow = CreateLine("파동 번짐", _width * _glowWidth, _order + 4);
            if (_glowMaterial != null) glow.sharedMaterial = _glowMaterial;
            return new IrisSurge(main, echo, glow, _miss, _idle, _glowOpacity);
        }

        /// <summary>달튼의 고백에서 설정 시간 동안 동공으로부터 두 번 파동을 내보낸 뒤 정리한다.</summary>
        internal IEnumerator Pulse()
        {
            IrisSurge pulse = CreateSurge();
            for (float t = 0f; t < 1f; t += Time.deltaTime / _pulseSeconds)
            {
                pulse.Pulse(t, GoalRadius);
                yield return null;
            }
            pulse.Clear();
        }

        /// <summary>stage의 기본 배치를 잠시 보여 준 뒤 실제 굴절 벽 위치로 파동을 모아 출현 직전 상태를 남긴다.</summary>
        internal IEnumerator FocusSurge(IrisBeamStage stage)
        {
            yield return new WaitForSeconds(_stillSeconds);
            var (point, _) = stage.Deflector(Maze, Maze.ShownTurn(stage.DeflectorRing), GoalRadius);
            _surge = CreateSurge();
            for (float t = 0f; t < 1f; t += Time.deltaTime / _focusSeconds)
            {
                _surge.Focus(t, GoalRadius, point, _deflectorRadius);
                yield return null;
            }
            _surge.Focus(1f, GoalRadius, point, _deflectorRadius);
        }

        /// <summary>굴절이 시작되면 남은 파동을 벽의 반경에서 바깥으로 퍼뜨린 뒤 정리한다.</summary>
        internal IEnumerator Dissipate()
        {
            if (_seal != null) _seal.Twitch();
            for (float t = 0f; t < 1f; t += Time.deltaTime / _echoSeconds)
            {
                _surge.Dissipate(t, _deflectorRadius);
                yield return null;
            }
            _surge.Clear();
            _surge = null;
        }

        /// <summary>title과 폭 width, 순서 order를 사용해 원래 경로 재질로 그린 월드 선을 반환한다.</summary>
        private LineRenderer CreateLine(string title, float width, int order)
        {
            var path = new GameObject(title);
            path.transform.SetParent(_paths, false);
            LineRenderer line = Shapes.Ensure(path, Maze.LineMaterial, 6);
            line.sortingOrder = order;
            line.widthMultiplier = width;
            line.positionCount = 2;
            return line;
        }

        /// <summary>이름 title과 반지름 radius, 칸 sector, 반폭 halfWidth, 굵기 배율 width로 짧은 원호를 만들어 반환한다.</summary>
        private LineRenderer CreateArc(string title, float radius, int sector, float halfWidth, float width)
        {
            LineRenderer arc = CreateLine(title, Maze.WallWidth * width, _order + 1);
            float angle = 90f - (sector + 0.5f) * Degrees;
            Shapes.SetArc(arc, radius, angle - halfWidth * Degrees, angle + halfWidth * Degrees, 12);
            return arc;
        }

        /// <summary>ring의 경로 path를 그리고 표적 연결 여부에 따라 색을 바꾼다.</summary>
        internal void DrawRay(int ring, IrisBeamPath path)
        {
            Color color = path.Split ? Color.white : path.Target >= 0 ? _connected : _miss;
            Vector2 start = path.Origin - path.Origin.normalized * (_emitterRadius * _emitterScale);
            DrawLine(ring, start, path, color);
        }

        /// <summary>출현률 reveal에 따라 point의 수면을 움직이고 입사 여부 split에 맞춰 갈래와 번짐을 함께 켜거나 끈다.</summary>
        internal void DrawPrism(Vector2 point, float reveal, bool split)
        {
            _prism.Draw(point, reveal, split, Time.time * 2f * Mathf.PI / _wavePeriod, _waveHeight);
            for (int i = 1; i < _rays.Length; i++)
            {
                _rays[i].enabled = split;
                if (_glows[i] != null) _glows[i].enabled = split;
            }
        }

        /// <summary>반시계 쪽부터 센 branch에 대응하는 표적과 빛의 짝 색을 반환한다.</summary>
        private Color Spectrum(int branch) => branch == 0 ? _water : branch == 1 ? _connected : _violet;

        /// <summary>눈물에서 시작하는 갈래 branch를 실제 경로 path의 끝까지 그리고 맞는 표적에 닿으면 밝힌다.</summary>
        internal void DrawBranch(int branch, IrisBeamPath path)
        {
            Color color = Spectrum(branch);
            if (path.Target < 0) color.a *= 0.68f;
            DrawLine(branch + 1, path.Origin, path, color);
        }

        /// <summary>index의 광선과 번짐에 시작점 start, 경로 path와 색 color를 반영한다.</summary>
        private void DrawLine(int index, Vector2 start, IrisBeamPath path, Color color)
        {
            SetPath(_rays[index], start, path, color);
            if (_glows[index] == null) return;
            color.a *= _glowOpacity;
            SetPath(_glows[index], start, path, color);
        }

        /// <summary>ray의 선을 start부터 path의 꺾인 지점과 끝점까지 연결하고 color를 입힌다.</summary>
        private static void SetPath(LineRenderer ray, Vector2 start, IrisBeamPath path, Color color)
        {
            ray.positionCount = path.Bend.HasValue ? 3 : 2;
            ray.SetPosition(0, start);
            if (path.Bend.HasValue) ray.SetPosition(1, path.Bend.Value);
            ray.SetPosition(ray.positionCount - 1, path.End);
            Shapes.SetColor(ray, color);
        }

        /// <summary>가림막을 켜고 lit에 따라 표적을 밝힌다. 눈물 판에서는 갈래마다 짝이 되는 색을 유지한다.</summary>
        internal void LightTargets(bool[] lit)
        {
            if (!_paths.gameObject.activeSelf)
            {
                _paths.gameObject.SetActive(true);
                foreach (LineRenderer line in _blocks) line.enabled = true;
            }
            Color off = _miss;
            off.a = _idle.a;
            for (int i = 0; i < _targets.Length; i++)
            {
                Color color = lit[i] ? _connected : off;
                if (_prism != null)
                {
                    color = Spectrum(i);
                    if (lit[i]) color = Color.Lerp(color, Color.white, 0.36f);
                    else color.a *= 0.65f;
                }
                Shapes.SetColor(_targets[i], color);
            }
        }

        /// <summary>현재 판의 점등된 표적과 동공 반경을 읽어 전환을 준비하고 고리 선택을 해제한다.</summary>
        internal void StartPassage()
        {
            Maze.SelectedRing = -1;
            float radius = _seal != null ? _seal.WorldRadius / Mathf.Abs(Maze.transform.lossyScale.x) : Maze.PupilRadius;
            _passage = new IrisPassage(Maze, _drawing, _targets, radius, _connected, _glowMaterial, _order, _curl, _threadWidth);
        }

        /// <summary>전환 진행률 t에 맞춰 표적이 풀리는 구간과 눈이 휘었다 돌아오는 모습을 그린다.</summary>
        internal void Pull(float t)
        {
            _passage.Pull(t);
            _eyePull.Draw(t);
        }

        /// <summary>푼 판 stage에 해당하는 결정 모형을 한 번만 저장한다. 마지막 판 final은 수집 결과가 열릴 때 봉인을 깬다.</summary>
        internal void Collect(int stage, bool final)
        {
            if (_seal != null) _seal.Empty();
            if (!final) GameSound.Play(SoundCue.PupilBreak);
            if (!_gems.TryGetValue(stage, out _reward))
            {
                _reward = new IrisMemoryGem(stage, Maze.transform, _memoryLight, _order + 8);
                _gems.Add(stage, _reward);
            }
        }

        /// <summary>진행률 t에 맞춰 결정이 맺혔다 사라지며, talking이면 선택지 위로 서서히 띄운다.</summary>
        internal void ShowGem(float t, bool talking)
        {
            _passage.Charge(t);
            if (_reward == null) return;
            float rise = Mathf.SmoothStep(0f, 1f, t / 0.32f);
            float sink = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 1f, t));
            float lift = talking ? Mathf.SmoothStep(0f, _talkGemLift, 1f - Mathf.Abs(t * 2f - 1f)) : 0f;
            _reward.Place(Vector3.up * (lift * Maze.MazeOuterRadius), _gemRadius * rise * (1f - sink), t);
        }

        /// <summary>각인한 조각의 화면 중심 center와 크기 pixels를 구해 재질을 반환하고 다음 판을 열 때 중앙에 다시 나타나지 않게 한다.</summary>
        internal Material TransferGem(out Vector2 center, out float pixels)
        {
            Material light = _reward.Transfer(_camera, out center, out pixels);
            _reward = null;
            return light;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>건너뛴 index판의 조각을 열람용 목록에 등록하고 수집창에서 쓸 재질을 반환한다.</summary>
        internal Material RestoreGem(int index)
        {
            var gem = new IrisMemoryGem(index, Maze.transform, _memoryLight, _order + 8);
            _gems.Add(index, gem);
            return gem.Transfer(_camera, out _, out _);
        }
#endif

        /// <summary>모아 둔 보석 중 index에 해당하는 한 개만 조각을 읽는 위치에 표시한다.</summary>
        internal void ShowCollected(int index)
        {
            Vector3 point = Vector3.up * (_talkGemLift * Maze.MazeOuterRadius);
            foreach (var pair in _gems)
                pair.Value.Place(point, pair.Key == index ? _gemRadius : 0f, 0.5f);
        }

        /// <summary>마지막 판 final이면 기억 구슬을 열고, 나머지는 새 판의 그림을 작게 감춰 동공에서 출발하게 한다.</summary>
        internal void StartOpening(bool final)
        {
            if (!final) _passage.PrepareNext(_drawing);
            else if (_seal != null)
            {
                _seal.Show();
                _seal.Break();
            }
        }

        /// <summary>확장 진행률 t로 동공을 열고 새 고리 또는 마지막 판 final의 보유 조각을 배치한다.</summary>
        internal void Expand(float t, bool final)
        {
            _passage.Expand(t);
            if (final)
            {
                float spread = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.94f, t));
                foreach (var pair in _gems)
                {
                    float angle = 90f - pair.Key * (360f / _gems.Count) - 28f * (1f - spread);
                    Vector3 point = Shapes.Polar(Maze.MazeOuterRadius * _collectionRadius * spread, angle);
                    pair.Value.Place(point, _gemRadius * 0.79f * spread, spread * 0.5f);
                }
            }
            if (t >= 1f) _passage = null;
        }

        /// <summary>처음부터 다시 시작할 때 수집한 조각의 그림을 해제하고 보유 목록을 비운다.</summary>
        internal void ClearGems()
        {
            foreach (IrisMemoryGem gem in _gems.Values) gem.Release();
            _gems.Clear();
            _reward = null;
        }

        void OnDisable()
        {
            _prismFocus.Restore();
            _eyePull.Restore();
        }

        void OnDestroy() => ClearGems();

        /// <summary>화면의 pointer를 미로 중심 기준 로컬 위치로 변환해 반환한다.</summary>
        internal Vector2 BoardPoint(Vector2 pointer)
        {
            Ray ray = _camera.ScreenPointToRay(pointer);
            var plane = new Plane(Maze.transform.forward, Maze.transform.position);
            return plane.Raycast(ray, out float depth) ? Maze.transform.InverseTransformPoint(ray.GetPoint(depth)) : Vector2.zero;
        }

        /// <summary>누른 반지름 radius에 가장 가까운 고리가 있으면 번호를 ring에 담고 true를 반환한다.</summary>
        internal bool TryRing(float radius, out int ring)
        {
            ring = -1;
            float best = _emitterRadius * _emitterScale * 1.5f;
            for (int i = 0; i < Maze.Layout.RingCount; i++)
            {
                float distance = Mathf.Abs(radius - Maze.RingMidRadius(i));
                if (distance > best) continue;
                best = distance;
                ring = i;
            }
            return ring >= 0;
        }
    }
}

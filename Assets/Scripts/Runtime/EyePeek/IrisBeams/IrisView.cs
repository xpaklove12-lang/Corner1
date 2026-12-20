using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>원래 미로의 회전선과 노드에 광선, 고정 표적, 고리별 가림막을 배치한다.</summary>
    public sealed class IrisView : MonoBehaviour
    {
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

        private readonly List<LineRenderer> _blocks = new List<LineRenderer>();
        private LineRenderer[] _rays;
        private LineRenderer[] _glows;
        private LineRenderer[] _targets;
        private Transform _paths;
        private PupilSeal _seal;
        private Camera _camera;

        internal RingMaze Maze { get; private set; }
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
            if (_paths != null) Destroy(_paths.gameObject);
            _paths = new GameObject("광선과 표적").transform;
            _paths.SetParent(Maze.transform, false);
            _paths.gameObject.SetActive(false);
            int count = stage.Layout.RingCount;
            var radii = new float[count];
            for (int ring = 0; ring < count; ring++)
                radii[ring] = Maze.MazeOuterRadius * Mathf.Lerp(_outer, _inner, ring / (float)(count - 1));

            Maze.DrawLayout(stage.Layout, radii);
            Maze.SelectedRing = 0;
            if (_seal != null) _seal.Show();
            _rays = new LineRenderer[count];
            _glows = new LineRenderer[count];
            _blocks.Clear();
            _targets = new LineRenderer[stage.Goals.Length];
            for (int i = 0; i < count; i++)
            {
                Maze.NodeView(i).transform.localScale = Vector3.one * _emitterScale;
                _rays[i] = CreateLine("빛", _width, _order);
                if (_glowMaterial != null && _glowOpacity > 0f)
                {
                    _glows[i] = CreateLine("빛 번짐", _width * _glowWidth, _order);
                    _glows[i].sharedMaterial = _glowMaterial;
                    _glows[i].numCapVertices = 0;
                }
                foreach (int wall in stage.Layout.Ring(i).Walls)
                {
                    LineRenderer block = CreateArc("가림막", radii[i], wall, halfWidth, _blockWidth);
                    Shapes.SetColor(block, _idle);
                    AttachBlock(block, i);
                }
            }
            if (stage.HasDeflector) CreateDeflector(stage);
            for (int i = 0; i < _targets.Length; i++)
                _targets[i] = CreateArc("표적", GoalRadius, stage.Goals[i], _goalHalfWidth, _goalWidth);
        }

        /// <summary>벽의 선 block을 ring에 붙여 함께 회전시키고 빛이 나타날 때까지 감춘다.</summary>
        private void AttachBlock(LineRenderer block, int ring)
        {
            block.transform.SetParent(Maze.NodeView(ring).transform.parent, false);
            block.enabled = false;
            _blocks.Add(block);
        }

        /// <summary>stage의 실제 입사 방향과 출구 방향으로 꺾인 화살표를 그려 굴절 벽 고리에 붙인다.</summary>
        private void CreateDeflector(IrisBeamStage stage)
        {
            var (wall, exit) = stage.Deflector(Maze, 0f, GoalRadius);
            Vector2 outward = wall.normalized * _deflectorRadius;
            Vector2 forward = (exit - wall).normalized * _deflectorRadius;
            Vector2 side = Vector2.Perpendicular(forward);
            LineRenderer rim = CreateLine("굴절 벽 테두리", _deflectorRadius * 2f, _order + 2);
            Shapes.SetBlob(rim, rim.widthMultiplier);
            rim.transform.localPosition = wall;
            Shapes.SetColor(rim, _idle);
            AttachBlock(rim, stage.DeflectorRing);

            LineRenderer face = CreateLine("굴절 벽 바탕", _deflectorRadius * 1.78f, _order + 3);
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

        /// <summary>ring의 빛을 path에 기록된 굴절점과 종점까지 그린 뒤 연결 여부에 따라 색을 바꾼다.</summary>
        internal void DrawRay(int ring, IrisBeamPath path)
        {
            Color color = path.Target >= 0 ? _connected : _miss;
            Vector2 start = path.Origin - path.Origin.normalized * (_emitterRadius * _emitterScale);
            SetPath(_rays[ring], start, path, color);
            if (_glows[ring] == null) return;
            color.a *= _glowOpacity;
            SetPath(_glows[ring], start, path, color);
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

        /// <summary>진입 후 처음에는 경로와 막힘을 함께 보이고 lit의 각 표적에 실제 연결 색을 입힌다.</summary>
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
                Shapes.SetColor(_targets[i], lit[i] ? _connected : off);
        }

        /// <summary>연결이 완료되면 고리 선택을 풀고 기존 동공의 봉인 해제 연출을 시작한다.</summary>
        internal void OpenPupil()
        {
            Maze.SelectedRing = -1;
            if (_seal != null) _seal.Break();
        }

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

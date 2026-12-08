using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>눈 미로의 비어 있는 벽 자리를 클릭해 정해진 수만큼 벽을 세운다.</summary>
    public class WallGuidePlacer : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private IrisMaze _maze;
        [SerializeField] private Camera _camera;

        [Header("벽")]
        [SerializeField, Min(0)] private int _maxWalls = 3;
        [Tooltip("세운 벽을 원래 벽과 구분하는 색")]
        [SerializeField] private Color _wallColor = new Color(0.4f, 0.8f, 1f, 1f);

        [Tooltip("마우스를 올린 자리에 미리 보이는 벽 색")]
        [SerializeField] private Color _ghostColor = new Color(0.4f, 0.8f, 1f, 0.45f);
        [Tooltip("길이 완전히 막혀 세울 수 없는 자리의 미리보기 색")]
        [SerializeField] private Color _blockedGhostColor = new Color(1f, 0.3f, 0.3f, 0.45f);

        private LineRenderer _ghost;
        // 가리키는 벽이 바뀔 때만 길이 남는지 다시 본다.
        private MazeWall _hovered;
        private int _placingFrame = -1;

        private readonly List<MazeWall> _placed = new List<MazeWall>();

        public int WallCount => _placed.Count;
        /// <summary>가리키는 자리에 벽을 세우면 갈 길. 가리키는 자리가 없거나 길이 막히면 null이다.</summary>
        public List<Vector2Int> HoverPath { get; private set; }

        void Awake()
        {
            var ghost = new GameObject("벽 미리보기");
            ghost.transform.SetParent(_maze.transform, false);
            _ghost = Shapes.Ensure(ghost, _maze.LineMaterial, 3);
            _ghost.enabled = false;
        }

        void LateUpdate()
        {
            // 출발했거나 입력이 막혀 벽을 세울 수 없는 프레임에는 미리보기를 감춘다.
            if (_placingFrame != Time.frameCount)
            {
                _ghost.enabled = false;
                _hovered = null;
                HoverPath = null;
            }

            // 빛남을 매 프레임 다시 걸어 세운 벽의 색을 유지한다.
            foreach (MazeWall wall in _placed)
            {
                if (wall != null) wall.Glow(_wallColor, 1f);
            }
        }

        /// <summary>
        /// 마우스가 가리키는 빈 자리에 벽 미리보기를 보이고, 클릭하면 벽을 세운다. walker에서 안쪽 문 앞까지 길이 남을 때만 세운다.
        /// route와 walker 칸을 사용하며, 미로의 벽과 _placed를 바꾼다.
        /// </summary>
        public void TickPlacing(WallGuideRoute route, Vector2Int walker)
        {
            _placingFrame = Time.frameCount;
            MazeWall wall = _placed.Count < _maxWalls ? FindEmptyWall() : null;
            if (wall == null)
            {
                _ghost.enabled = false;
                _hovered = null;
                HoverPath = null;
                return;
            }

            if (wall != _hovered)
            {
                _hovered = wall;
                wall.gameObject.SetActive(true);
                HoverPath = route.FindShortestPath(walker);
                wall.gameObject.SetActive(false);
                DrawGhost(wall);
            }

            if (HoverPath == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

            wall.gameObject.SetActive(true);
            _placed.Add(wall);
            _ghost.enabled = false;
            HoverPath = null;
        }

        /// <summary>wall이 놓일 모양으로 미리보기 선을 그린다. 세울 수 있는지에 따라 색을 바꾼다.</summary>
        private void DrawGhost(MazeWall wall)
        {
            bool arc = wall.WallKind == MazeWall.Kind.Arc;
            int owner = arc ? _maze.ArcOwner(wall.Ring) : _maze.LayerOfRing(wall.Ring);
            int sector = _maze.Mod(wall.Sector + _maze.Offset(owner));
            float end = (sector + 1) * _maze.SectorDeg;

            Vector3[] points;
            if (arc)
            {
                points = new Vector3[9];
                for (int i = 0; i < points.Length; i++)
                {
                    float angle = end - _maze.SectorDeg * (1f - i / (points.Length - 1f));
                    points[i] = Shapes.Polar(_maze.RingInner(wall.Ring), angle);
                }
            }
            else
            {
                points = new Vector3[] { Shapes.Polar(_maze.RingInner(wall.Ring), end), Shapes.Polar(_maze.RingOuter(wall.Ring), end) };
            }

            Shapes.SetPoints(_ghost, points, false);
            Shapes.SetColor(_ghost, HoverPath != null ? _ghostColor : _blockedGhostColor);
            _ghost.widthMultiplier = _maze.WallWidthNow;
            _ghost.enabled = true;
        }

        /// <summary>세운 벽을 모두 없앤다.</summary>
        public void ClearWalls()
        {
            foreach (MazeWall wall in _placed)
            {
                if (wall != null) wall.gameObject.SetActive(false);
            }
            _placed.Clear();
        }

        /// <summary>마우스에서 가장 가까운 벽 자리가 비어 있으면 그 벽을, 아니면 null을 반환한다.</summary>
        private MazeWall FindEmptyWall()
        {
            Vector2 frame = CameraAspectFit.ScreenToFrame01(Mouse.current.position.ReadValue());
            Ray ray = _camera.ViewportPointToRay(frame);
            var plane = new Plane(_maze.transform.forward, _maze.transform.position);
            if (!plane.Raycast(ray, out float distance)) return null;

            Vector3 local = _maze.transform.InverseTransformPoint(ray.GetPoint(distance));
            float radius = new Vector2(local.x, local.y).magnitude;
            if (radius > _maze.OuterRadius || radius < _maze.InnerRadius) return null;

            float angle = Mathf.Repeat(Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg, 360f);
            int ring = _maze.RingAt(radius);
            int sector = _maze.SectorAt(angle);
            float inCell = angle - sector * _maze.SectorDeg;

            // 칸의 네 변 중 누른 자리에서 가장 가까운 변을 고른다.
            float toOuter = _maze.RingOuter(ring) - radius;
            float toInner = radius - _maze.RingInner(ring);
            float toNext = (_maze.SectorDeg - inCell) * Mathf.Deg2Rad * radius;
            float toPrevious = inCell * Mathf.Deg2Rad * radius;
            float nearest = Mathf.Min(toOuter, toInner, toNext, toPrevious);

            MazeWall.Kind kind = MazeWall.Kind.Radial;
            int wallRing = ring;
            int boundary = nearest == toNext ? sector : _maze.Mod(sector - 1);
            if (nearest == toOuter || nearest == toInner)
            {
                kind = MazeWall.Kind.Arc;
                wallRing = nearest == toOuter ? ring - 1 : ring;
                boundary = sector;
                // 깊이의 바깥 테두리와 안쪽 문 자리에는 세우지 않는다.
                if (!_maze.InDepth(wallRing) || !_maze.InDepth(wallRing + 1)) return null;
            }

            int owner = kind == MazeWall.Kind.Arc ? _maze.ArcOwner(wallRing) : _maze.LayerOfRing(wallRing);
            MazeWall wall = _maze.FindWall(kind, wallRing, _maze.Mod(boundary - _maze.Offset(owner)));
            // 숨은 상처 자리는 미로가 켜고 끄므로 쓰지 않는다.
            return wall != null && !wall.gameObject.activeSelf && !wall.IsHidden ? wall : null;
        }
    }
}

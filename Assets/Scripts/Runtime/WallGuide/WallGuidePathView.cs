using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 시선이 흘러갈 길을 미로 위에 선으로 그리고, 그 길 위의 자리를 계산한다.
    /// 도는 쪽에 따라 고리 가운데에서 조금 바깥이나 안쪽으로 비켜 그려, 돌아서는 자리에서 가는 선과 오는 선이 겹치지 않게 한다.
    /// </summary>
    public class WallGuidePathView
    {
        private const int POINTS_PER_STEP = 4;
        // 빛 점이 길 끝에 닿은 뒤 처음으로 돌아가기 전에 쉬는 길이(칸)
        private const float BEAD_REST = 6f;

        private readonly IrisMaze _maze;
        private readonly LineRenderer _line;
        // 고리 가운데에서 비켜 그리는 거리(고리 너비의 배수)
        private readonly float _lane;
        private readonly List<Vector3> _points = new List<Vector3>();
        // 길의 모든 점과, 그 가운데 지금까지 드러난 점의 수. 다 드러났으면 점의 수와 같다.
        private Vector3[] _all = new Vector3[0];
        private float _revealed;
        // 걸음마다 그 걸음의 끝까지 그리는 데 드는 점의 수와, 지금까지 다 드러난 걸음의 수
        private readonly List<int> _stepEnds = new List<int>();
        private int _revealedSteps;
        // 시선이 지나와 지운 길의 끝. 이 점부터 남은 길을 그린다.
        private int _hiddenFrom;
        // 길을 따라 흐르며 시선이 어떻게 갈지 보여 주는 빛 점과, 그 점이 따라가는 길
        private readonly LineRenderer _bead;
        private readonly List<Vector2Int> _beadPath = new List<Vector2Int>();
        private int[] _beadDirections;
        private float _beadAt;
        // 길이 지나가는 기억의 칸에 두르는 고리
        private readonly List<LineRenderer> _glows = new List<LineRenderer>();

        /// <summary>
        /// 길 선 하나를 미로 아래에 만든다. maze와 비켜 그리는 거리 lane(고리 너비의 배수)을 사용하며, 꺼진 상태의 선을 만든다.
        /// </summary>
        public WallGuidePathView(IrisMaze maze, float lane)
        {
            _maze = maze;
            _lane = lane;
            var view = new GameObject("가는 길");
            view.transform.SetParent(maze.transform, false);
            _line = Shapes.Ensure(view, maze.LineMaterial, 5);
            _line.enabled = false;
            var bead = new GameObject("길을 따라 흐르는 빛");
            bead.transform.SetParent(maze.transform, false);
            _bead = Shapes.Ensure(bead, maze.LineMaterial, 6);
            _bead.enabled = false;
        }

        /// <summary>
        /// path의 걸음마다 도는 쪽을 구한다. 옆으로 가는 걸음은 칸 번호가 커지면 1, 작아지면 -1이고, 안쪽으로 드는 걸음은 그 앞 걸음의 쪽을 잇는다.
        /// path(미로의 칸), 고리 하나의 칸 수 sectors, 출발할 때 도는 쪽 startDirection을 사용하며, 걸음 수만큼의 배열을 반환한다.
        /// </summary>
        public static int[] Directions(IReadOnlyList<Vector2Int> path, int sectors, int startDirection)
        {
            var directions = new int[Mathf.Max(0, path.Count - 1)];
            int direction = startDirection;
            for (int i = 0; i < directions.Length; i++)
            {
                if (path[i].x == path[i + 1].x) direction = (path[i + 1].y - path[i].y + sectors) % sectors == 1 ? 1 : -1;
                directions[i] = direction;
            }
            return directions;
        }

        /// <summary>
        /// path의 step번째 걸음을 progress(0~1)만큼 간 자리를 계산한다.
        /// path, directions, step, progress를 사용하며, 미로 기준 반지름 radius와 각도 angle을 돌려준다.
        /// </summary>
        public void Sample(IReadOnlyList<Vector2Int> path, int[] directions, int step, float progress, out float radius, out float angle)
        {
            Vector2Int from = path[step];
            Vector2Int to = path[step + 1];
            radius = Mathf.Lerp(_maze.RingMid(from.x), _maze.RingMid(to.x), progress) + directions[step] * _lane * _maze.RingWidth;
            angle = Mathf.LerpAngle((from.y + 0.5f) * _maze.SectorDeg, (to.y + 0.5f) * _maze.SectorDeg, progress);
        }

        /// <summary>
        /// 칸 목록 path를 잇는 선을 그린다. 같은 고리를 옆으로 가는 구간은 둥글게 잇는다.
        /// path(미로의 칸), 출발할 때 도는 쪽 startDirection, color, width, reveal(출발 칸부터 차례로 드러낼지)을 사용하며, 선의 모양과 표시 상태를 바꾼다.
        /// </summary>
        public void Show(IReadOnlyList<Vector2Int> path, int startDirection, Color color, float width, bool reveal = false)
        {
            int[] directions = Directions(path, _maze.Sectors, startDirection);
            _beadPath.Clear();
            _beadPath.AddRange(path);
            _beadDirections = directions;
            _beadAt = 0f;
            _points.Clear();
            _stepEnds.Clear();
            _revealedSteps = 0;
            _hiddenFrom = 0;
            for (int i = 0; i < directions.Length; i++)
            {
                // 도는 쪽이 바뀌는 자리에서는 걸음의 첫 점이 앞 걸음의 끝 점과 달라 두 선을 잇는 짧은 선이 생긴다.
                for (int n = i == 0 || directions[i] != directions[i - 1] ? 0 : 1; n <= POINTS_PER_STEP; n++)
                {
                    Sample(path, directions, i, n / (float)POINTS_PER_STEP, out float radius, out float angle);
                    _points.Add(Shapes.Polar(radius, angle));
                }
                _stepEnds.Add(_points.Count);
            }

            _line.enabled = _points.Count > 1;
            if (!_line.enabled) return;

            _all = _points.ToArray();
            Shapes.SetPoints(_line, _all, false);
            Shapes.SetColor(_line, color);
            _line.widthMultiplier = width;
            // reveal이면 출발 칸의 짧은 선만 남기고, TickReveal이 나머지를 차례로 드러낸다.
            _revealed = reveal ? 2f : _all.Length;
            if (reveal) _line.positionCount = 2;
        }

        /// <summary>길이 아직 다 드러나지 않았는지</summary>
        public bool Revealing => _line.enabled && _revealed < _all.Length;

        /// <summary>지금까지 끝까지 드러난 걸음의 수. 걸음마다 점의 수가 달라 걸음의 끝 점이 보인 뒤에만 센다.</summary>
        public int RevealedSteps
        {
            get
            {
                int shown = Mathf.FloorToInt(_revealed);
                while (_revealedSteps < _stepEnds.Count && _stepEnds[_revealedSteps] <= shown) _revealedSteps++;
                return _revealedSteps;
            }
        }

        /// <summary>
        /// 출발 칸부터 길을 조금 더 드러낸다.
        /// steps(이번 프레임에 드러낼 걸음 수)를 사용하며, 선에 보이는 점의 수와 _revealed를 바꾼다.
        /// </summary>
        public void TickReveal(float steps)
        {
            if (!Revealing) return;
            _revealed = Mathf.Min(_all.Length, _revealed + steps * POINTS_PER_STEP);
            _line.positionCount = Mathf.Max(2, Mathf.FloorToInt(_revealed));
            _line.SetPositions(_all);
        }

        /// <summary>
        /// 길에서 시선이 이미 지나온 만큼을 지워 남은 길만 보이게 한다.
        /// step(시선이 걷고 있는 걸음)과 progress(그 걸음을 간 정도, 0~1)를 사용하며, 선에 보이는 점과 _hiddenFrom을 바꾼다.
        /// </summary>
        public void HideBefore(int step, float progress)
        {
            if (!_line.enabled || _stepEnds.Count == 0) return;
            step = Mathf.Clamp(step, 0, _stepEnds.Count - 1);
            // 걸음의 첫 점은 앞 걸음의 끝 점과 같으므로 앞 걸음의 끝 점부터 센다.
            int start = step == 0 ? 0 : _stepEnds[step - 1] - 1;
            int end = _stepEnds[step] - 1;
            int from = Mathf.Min(start + Mathf.FloorToInt((end - start) * Mathf.Clamp01(progress)), _all.Length - 1);
            if (from == _hiddenFrom) return;
            _hiddenFrom = from;
            int count = _all.Length - from;
            _line.positionCount = count;
            for (int i = 0; i < count; i++) _line.SetPosition(i, _all[from + i]);
        }

        /// <summary>
        /// 그려 둔 길의 색과 굵기만 바꾼다.
        /// color와 width를 사용하며, 선의 색과 굵기를 바꾼다.
        /// </summary>
        public void Tint(Color color, float width)
        {
            Shapes.SetColor(_line, color);
            _line.widthMultiplier = width;
        }

        /// <summary>
        /// 길이 지나가는 기억의 칸마다 고리를 둘러 이 길로 읽게 될 기억을 알린다.
        /// path, reads(기억의 칸에 닿는 걸음 번호), color, width를 사용하며, 고리 선들의 자리와 색을 바꾼다.
        /// </summary>
        public void ShowReads(IReadOnlyList<Vector2Int> path, IReadOnlyList<int> reads, Color color, float width)
        {
            while (_glows.Count < reads.Count)
            {
                var holder = new GameObject("길이 지나가는 기억");
                holder.transform.SetParent(_maze.transform, false);
                LineRenderer glow = Shapes.Ensure(holder, _maze.LineMaterial, 0);
                _glows.Add(glow);
            }
            for (int i = 0; i < _glows.Count; i++)
            {
                _glows[i].enabled = i < reads.Count;
                if (i >= reads.Count) continue;
                Vector2Int cell = path[reads[i]];
                _glows[i].transform.localPosition = _maze.CellLocal(cell.x, cell.y);
                Shapes.SetCircle(_glows[i], _maze.RingWidth * 0.46f, 24);
                Shapes.SetColor(_glows[i], color);
                _glows[i].widthMultiplier = width;
            }
        }

        /// <summary>
        /// 기억의 칸에 두른 고리를 모두 감춘다.
        /// 입력값은 없으며, 고리 선들의 표시 상태를 바꾼다.
        /// </summary>
        public void HideReads()
        {
            foreach (LineRenderer glow in _glows) glow.enabled = false;
        }

        /// <summary>
        /// 마지막으로 그린 길을 따라 빛 점을 흘려보낸다. 끝에 닿으면 잠깐 쉬었다가 처음부터 다시 흐른다.
        /// cells(이번 프레임에 나아갈 칸 수), color, diameter를 사용하며, 빛 점의 자리와 색, _beadAt을 바꾼다.
        /// </summary>
        public void TickBead(float cells, Color color, float diameter)
        {
            if (_beadPath.Count < 2 || !_line.enabled)
            {
                _bead.enabled = false;
                return;
            }
            float span = _beadPath.Count - 1;
            _beadAt += cells;
            if (_beadAt > span + BEAD_REST) _beadAt = 0f;
            _bead.enabled = _beadAt < span;
            if (!_bead.enabled) return;
            int step = Mathf.FloorToInt(_beadAt);
            Sample(_beadPath, _beadDirections, step, _beadAt - step, out float radius, out float angle);
            _bead.transform.localPosition = Shapes.Polar(radius, angle);
            Shapes.SetBlob(_bead, diameter);
            Shapes.SetColor(_bead, color);
        }

        /// <summary>
        /// 길을 따라 흐르는 빛 점을 감춘다.
        /// 입력값은 없으며, 빛 점의 표시 상태를 바꾼다.
        /// </summary>
        public void HideBead() => _bead.enabled = false;

        /// <summary>선을 감춘다.</summary>
        public void Hide() => _line.enabled = false;
    }
}

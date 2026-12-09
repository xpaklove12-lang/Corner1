using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 빛 길 잇기 퍼즐을 눈 미로처럼 그린다. 칸 경계의 원호 벽과 반지름 벽, 칸 안의 거울을 결 재질의 가는 선으로 긋고, 발사체, 고른 층 표시, 빛을 씬에 저장하지 않는 숨은 LineRenderer로 만든다.
    /// 층마다 숨은 자식을 두고 그 층의 벽과 거울을 그 아래에 그려, 자식을 돌리면 층이 돈다. 그릴 값은 퍼즐 컴포넌트가 Style로 넘긴다.
    /// </summary>
    public class LightRingView
    {
        private const int CIRCLE_SEGMENTS = 96;
        private const float ARC_STEP_DEG = 3f;

        /// <summary>그릴 때 쓰는 값</summary>
        public struct Style
        {
            public float Radius;
            public float[] LayerEdges;
            public int Steps;
            public Material LineMaterial;
            public Material WallMaterial;
            public float WallTextureLength;
            public float WallWidth;
            public Color WallColor;
            public Color EmitterColor;
            public Color SelectColor;
            public Color BeamColor;
            public Color SolvedColor;
            public float BeamWidth;
            public float EmitterSize;
            public int SortingOrder;
        }

        private readonly Transform _owner;
        private readonly List<Transform> _layerRoots = new List<Transform>();
        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly List<Vector3> _beamPoints = new List<Vector3>();
        private LineRenderer _select;
        private LineRenderer _beam;
        // 지금 더하는 빛 점이 속한 층이 아직 덜 돈 각도. 층이 도는 동안 빛 조각이 그 층과 함께 움직인다.
        private float _pointLagDeg;

        /// <summary>
        /// 퍼즐 오브젝트를 받아 만든다. 선 오브젝트는 그 아래에 만든다.
        /// owner(퍼즐 Transform)를 사용하며, 선을 붙일 곳을 정한다.
        /// </summary>
        public LightRingView(Transform owner) => _owner = owner;

        /// <summary>
        /// 고른 층 표시, 층마다 벽과 거울과 발사체, 빛 선을 모두 새로 만든다. 이미 만든 것은 지운다.
        /// tracer(칸 내용과 벽)와 s(그릴 값)를 사용하며, 숨은 자식 오브젝트를 만든다.
        /// </summary>
        public void Build(LightRingTracer tracer, in Style s)
        {
            Destroy();
            int layers = s.LayerEdges.Length - 1;

            _select = CreateLine("고른 층", _owner, s.LineMaterial, s.SortingOrder, 0);
            Shapes.SetColor(_select, s.SelectColor);

            for (int l = 0; l < layers; l++)
            {
                var root = new GameObject("층 " + l) { hideFlags = HideFlags.HideAndDontSave };
                root.transform.SetParent(_owner, false);
                _layerRoots.Add(root.transform);
                _objects.Add(root);
                for (int c = 0; c < s.Steps; c++) BuildCell(root.transform, tracer, l, c, s);
            }

            _beam = CreateLine("빛", _owner, s.LineMaterial, s.SortingOrder + 3, 4);
            _beam.widthMultiplier = s.BeamWidth;
            _beam.enabled = false;
        }

        /// <summary>
        /// 칸 하나의 경계 벽(시계 쪽 반지름 벽, 바깥과 안쪽 원호 벽)과 칸 안의 거울이나 발사체를 그 층 자식 아래에 그린다.
        /// root(층 자식), tracer, layer, cell(그 층 기준 칸 번호), s를 사용하며, 선 오브젝트를 만든다.
        /// </summary>
        private void BuildCell(Transform root, LightRingTracer tracer, int layer, int cell, in Style s)
        {
            float rOut = s.LayerEdges[layer] * s.Radius;
            float rIn = s.LayerEdges[layer + 1] * s.Radius;
            float stepDeg = 360f / s.Steps;
            float a0 = cell * stepDeg;
            float a1 = a0 + stepDeg;
            int arcSegments = Mathf.Max(2, Mathf.CeilToInt(stepDeg / ARC_STEP_DEG));

            if (tracer.HasSideWall(layer, cell))
                SetWall(CreateWall("반지름 벽", root, s), new[] { Shapes.Polar(rOut, a0), Shapes.Polar(rIn, a0) }, s);
            if (tracer.HasOuterWall(layer, cell))
                SetWall(CreateWall("바깥 원호 벽", root, s), ArcPoints(rOut, a0, a1, arcSegments), s);
            if (tracer.HasInnerWall(layer, cell) && rIn > 0f)
                SetWall(CreateWall("안쪽 원호 벽", root, s), ArcPoints(rIn, a0, a1, arcSegments), s);

            char content = tracer.LocalCell(layer, cell);
            if (content == LightRingTracer.MIRROR_INWARD || content == LightRingTracer.MIRROR_OUTWARD)
            {
                // 거울은 따로 칠하지 않고 다른 벽과 같은 재질, 색, 굵기로 그린다.
                SetWall(CreateWall("거울", root, s), MirrorPoints(content == LightRingTracer.MIRROR_INWARD, rIn, rOut, a0, a1, arcSegments), s);
            }
            else if (content == LightRingTracer.EMITTER)
            {
                LineRenderer emitter = CreateLine("발사체", root, s.LineMaterial, s.SortingOrder + 4, 8);
                emitter.transform.localPosition = Shapes.Polar((rOut + rIn) * 0.5f, (a0 + a1) * 0.5f);
                Shapes.SetBlob(emitter, s.EmitterSize);
                Shapes.SetColor(emitter, s.EmitterColor);
            }
        }

        /// <summary>
        /// 벽 선 하나를 만든다. 눈 미로의 벽처럼 결 그림을 벽 굵기에 맞춘 길이로 반복해 입힌다.
        /// name, root(층 자식), s를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer CreateWall(string name, Transform root, in Style s)
        {
            LineRenderer wall = CreateLine(name, root, s.WallMaterial != null ? s.WallMaterial : s.LineMaterial, s.SortingOrder + 1, 2);
            wall.textureMode = LineTextureMode.Tile;
            wall.textureScale = new Vector2(1f / (Mathf.Max(0.0001f, s.WallWidth) * s.WallTextureLength), 1f);
            return wall;
        }

        /// <summary>
        /// 벽 선의 점, 굵기, 색을 정한다.
        /// wall, points, s를 사용하며, wall의 점 목록과 굵기와 색을 바꾼다.
        /// </summary>
        private static void SetWall(LineRenderer wall, Vector3[] points, in Style s)
        {
            Shapes.SetPoints(wall, points, false);
            wall.widthMultiplier = s.WallWidth;
            Shapes.SetColor(wall, s.WallColor);
        }

        /// <summary>
        /// 거울 벽의 점들을 구한다. 거울은 칸 가운데를 지나며 고리 방향과 45도를 이루는 곧은 선이고, 두 끝은 처음 닿는 칸 경계(원호나 반지름 경계)에서 멈춘다.
        /// 끝에서는 그 경계를 따라 칸 모서리까지 벽이 이어진다. 안쪽으로 꺾는 거울은 시계 쪽 안 모서리와 반시계 쪽 바깥 모서리를, 바깥쪽으로 꺾는 거울은 시계 쪽 바깥 모서리와 반시계 쪽 안 모서리를 잇는다.
        /// 빛은 칸 가운데에서 꺾이므로 이어 붙인 벽 쪽은 지나지 않는다.
        /// inward(안쪽으로 꺾는 거울인지), rIn, rOut, a0, a1(칸의 시계 쪽과 반시계 쪽 각도), arcSegments를 사용하며, 점 배열을 반환한다.
        /// </summary>
        private static Vector3[] MirrorPoints(bool inward, float rIn, float rOut, float a0, float a1, int arcSegments)
        {
            float rMid = (rIn + rOut) * 0.5f;
            Vector3 center = Shapes.Polar(rMid, (a0 + a1) * 0.5f);
            Vector3 radial = center / rMid;
            Vector3 tangent = new Vector3(-radial.y, radial.x, 0f);
            // dir는 반시계 쪽으로 가는 방향이다. 안쪽으로 꺾는 거울은 반시계로 갈수록 바깥으로, 바깥쪽으로 꺾는 거울은 안으로 기운다.
            Vector3 dir = (tangent + (inward ? radial : -radial)).normalized;

            var points = new List<Vector3>();
            AddMirrorEnd(points, center, -dir, inward ? rIn : rOut, a0, a1 - a0, arcSegments, true);
            AddMirrorEnd(points, center, dir, inward ? rOut : rIn, a1, a1 - a0, arcSegments, false);
            return points.ToArray();
        }

        /// <summary>
        /// 거울 한쪽 끝과 그 끝에서 칸 모서리까지 이어지는 벽의 점을 더한다. 거울 선이 칸 옆 반지름 경계에 먼저 닿으면 그 경계를 따라, 아니면 원호 경계를 따라 모서리까지 간다.
        /// points, center(칸 가운데), dir(이 끝으로 가는 방향), rEdge(이 끝 쪽 원호 반지름), aSide(이 끝 쪽 모서리 각도), cellDeg, arcSegments, fromCorner(모서리에서 끝으로 가는 순서인지)를 사용하며, points에 점을 더한다.
        /// </summary>
        private static void AddMirrorEnd(List<Vector3> points, Vector3 center, Vector3 dir, float rEdge, float aSide, float cellDeg, int arcSegments, bool fromCorner)
        {
            Vector3 corner = Shapes.Polar(rEdge, aSide);
            Vector3 arcHit = LineCircle(center, dir, rEdge);
            // 칸 가운데 각도는 모서리 각도에서 구해 한 바퀴를 넘는 칸에서도 같은 범위의 각도로 비교한다.
            float centerDeg = aSide + (fromCorner ? cellDeg : -cellDeg) * 0.5f;
            float hitDeg = centerDeg + Mathf.DeltaAngle(centerDeg, Mathf.Atan2(arcHit.y, arcHit.x) * Mathf.Rad2Deg);
            bool pastSide = fromCorner ? hitDeg < aSide : hitDeg > aSide;

            var piece = new List<Vector3>();
            if (pastSide)
            {
                // 원호에 닿기 전에 칸 옆 경계를 넘으므로, 옆 경계와 만나는 점에서 멈추고 그 경계를 따라 모서리로 곧게 잇는다.
                Vector3 side = Shapes.Polar(1f, aSide);
                float t = -(side.x * center.y - side.y * center.x) / (side.x * dir.y - side.y * dir.x);
                piece.Add(corner);
                piece.Add(center + dir * t);
            }
            else
            {
                int count = Mathf.Max(1, Mathf.CeilToInt(arcSegments * Mathf.Abs(hitDeg - aSide) / cellDeg));
                for (int i = 0; i <= count; i++) piece.Add(Shapes.Polar(rEdge, Mathf.Lerp(aSide, hitDeg, i / (float)count)));
            }
            if (!fromCorner) piece.Reverse();
            points.AddRange(piece);
        }

        /// <summary>
        /// 점에서 dir 방향으로 간 직선이 원과 처음 만나는 점을 구한다. 만나지 않으면 원에 가장 가까운 점을 쓴다.
        /// point, dir(단위 벡터), r(원 반지름)을 사용하며, 만나는 점을 반환한다.
        /// </summary>
        private static Vector3 LineCircle(Vector3 point, Vector3 dir, float r)
        {
            float b = Vector3.Dot(point, dir);
            float disc = b * b - (point.sqrMagnitude - r * r);
            float t = -b;
            if (disc >= 0f)
            {
                float near = -b - Mathf.Sqrt(disc);
                t = near > 0f ? near : -b + Mathf.Sqrt(disc);
            }
            return point + dir * t;
        }

        /// <summary>
        /// 원호 위의 점들을 구한다.
        /// r, a0, a1(도), segments를 사용하며, 점 배열을 반환한다.
        /// </summary>
        private static Vector3[] ArcPoints(float r, float a0, float a1, int segments)
        {
            var points = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++) points[i] = Shapes.Polar(r, Mathf.Lerp(a0, a1, i / (float)segments));
            return points;
        }

        /// <summary>
        /// 층 자식을 화면 각도만큼 돌린다.
        /// degs(층마다 반시계 각도)를 사용하며, 층 자식의 회전을 바꾼다.
        /// </summary>
        public void SetLayerAngles(float[] degs)
        {
            for (int l = 0; l < _layerRoots.Count && l < degs.Length; l++)
                _layerRoots[l].localRotation = Quaternion.Euler(0f, 0f, degs[l]);
        }

        /// <summary>
        /// 고른 층을 옅은 띠로 덮는다. 고른 층이 없으면 끈다.
        /// layer(고른 층, 없으면 -1)와 s를 사용하며, 고른 층 표시의 모양과 표시 상태를 바꾼다.
        /// </summary>
        public void SetSelected(int layer, in Style s)
        {
            _select.enabled = layer >= 0;
            if (layer < 0) return;
            float rOut = s.LayerEdges[layer] * s.Radius;
            float rIn = s.LayerEdges[layer + 1] * s.Radius;
            Shapes.SetCircle(_select, (rOut + rIn) * 0.5f, CIRCLE_SEGMENTS);
            _select.widthMultiplier = rOut - rIn;
        }

        /// <summary>
        /// 빛이 지나간 칸을 따라 빛 선을 그린다. 고리를 따라 갈 때는 원호, 안팎으로 갈 때는 직선이다. 벽에 막히면 그 경계에서 끝난다.
        /// 층이 도는 동안에는 각 칸의 빛 조각을 그 층이 아직 덜 돈 각도만큼 돌려 그 층의 벽, 거울과 함께 움직이게 한다.
        /// path(지나간 칸), end(끝난 까닭), shownCells(앞에서부터 그릴 칸 수), glow(풀린 빛의 밝기 0~1), lagDegs(층마다 덜 돈 각도), s를 사용하며, 빛 선의 점, 색, 표시 상태를 바꾼다.
        /// </summary>
        public void DrawBeam(List<LightStep> path, LightEnd end, int shownCells, float glow, float[] lagDegs, in Style s)
        {
            _beamPoints.Clear();
            int count = Mathf.Min(path.Count, shownCells);
            for (int i = 0; i < count; i++)
            {
                LightStep step = path[i];
                _pointLagDeg = step.Ring < lagDegs.Length ? lagDegs[step.Ring] : 0f;
                // 발사체 칸은 가운데에서 시작하고, 다른 칸은 들어온 쪽 가장자리에서 가운데를 지나 나가는 쪽 가장자리로 간다.
                if (i > 0) AddHalf(step, Opposite(step.In), true, s);
                else AddPoint(CellPoint(step.Ring, step.Sector, null, s));
                AddHalf(step, step.Out, false, s);
            }
            // 끝 표시(가운데, 바깥으로 나감)는 빛이 끝까지 갔을 때만 더한다.
            if (path.Count > 0 && count == path.Count)
            {
                LightStep last = path[path.Count - 1];
                if (end == LightEnd.Center) AddPoint(Vector3.zero);
                else if (end == LightEnd.Escaped) AddPoint(Shapes.Polar(s.LayerEdges[0] * s.Radius * 1.08f, SectorCenterDeg(last.Sector, s)));
            }
            _beam.positionCount = _beamPoints.Count;
            for (int i = 0; i < _beamPoints.Count; i++) _beam.SetPosition(i, _beamPoints[i]);
            Shapes.SetColor(_beam, Color.Lerp(s.BeamColor, s.SolvedColor, glow));
            _beam.widthMultiplier = s.BeamWidth * (1f + glow * 0.6f);
            _beam.enabled = _beamPoints.Count > 1;
        }

        /// <summary>
        /// 칸의 가운데와 한쪽 가장자리 사이의 빛 길을 점으로 더한다.
        /// step(칸), side(가장자리 방향), toCenter(가장자리에서 가운데로 가는지), s를 사용하며, 빛 선의 점 목록을 바꾼다.
        /// </summary>
        private void AddHalf(LightStep step, LightDir side, bool toCenter, in Style s)
        {
            float stepDeg = 360f / s.Steps;
            float center = SectorCenterDeg(step.Sector, s);
            if (side == LightDir.Inward || side == LightDir.Outward)
            {
                AddPoint(CellPoint(step.Ring, step.Sector, toCenter ? side : (LightDir?)null, s));
                AddPoint(CellPoint(step.Ring, step.Sector, toCenter ? (LightDir?)null : side, s));
                return;
            }
            float rMid = RingMid(step.Ring, s);
            float edge = side == LightDir.CounterClockwise ? center + stepDeg * 0.5f : center - stepDeg * 0.5f;
            float from = toCenter ? edge : center;
            float to = toCenter ? center : edge;
            int count = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to - from) / ARC_STEP_DEG));
            for (int i = 0; i <= count; i++) AddPoint(Shapes.Polar(rMid, Mathf.Lerp(from, to, i / (float)count)));
        }

        /// <summary>
        /// 빛 선에 점을 더한다. 그 점이 속한 층이 덜 돈 만큼 돌려 넣고, 바로 앞 점과 겹치면 더하지 않아 길이 0인 마디가 생기지 않게 한다.
        /// point와 _pointLagDeg를 사용하며, 빛 선의 점 목록을 바꾼다.
        /// </summary>
        private void AddPoint(Vector3 point)
        {
            point = Quaternion.Euler(0f, 0f, _pointLagDeg) * point;
            if (_beamPoints.Count > 0 && (_beamPoints[_beamPoints.Count - 1] - point).sqrMagnitude < 1e-8f) return;
            _beamPoints.Add(point);
        }

        /// <summary>
        /// 칸의 가운데나 한쪽 가장자리 점을 구한다.
        /// ring, sector, side(가장자리 방향, null이면 가운데), s를 사용하며, 퍼즐 기준 좌표를 반환한다.
        /// </summary>
        private static Vector3 CellPoint(int ring, int sector, LightDir? side, in Style s)
        {
            float stepDeg = 360f / s.Steps;
            float center = SectorCenterDeg(sector, s);
            switch (side)
            {
                case LightDir.Inward: return Shapes.Polar(s.LayerEdges[ring + 1] * s.Radius, center);
                case LightDir.Outward: return Shapes.Polar(s.LayerEdges[ring] * s.Radius, center);
                case LightDir.Clockwise: return Shapes.Polar(RingMid(ring, s), center - stepDeg * 0.5f);
                case LightDir.CounterClockwise: return Shapes.Polar(RingMid(ring, s), center + stepDeg * 0.5f);
                default: return Shapes.Polar(RingMid(ring, s), center);
            }
        }

        /// <summary>
        /// 칸 가운데의 각도를 구한다.
        /// sector와 s의 칸 수를 사용하며, 반시계 각도(도)를 반환한다.
        /// </summary>
        private static float SectorCenterDeg(int sector, in Style s) => (sector + 0.5f) * 360f / s.Steps;

        /// <summary>
        /// 층 가운데 반지름을 구한다.
        /// ring과 s를 사용하며, 반지름을 반환한다.
        /// </summary>
        private static float RingMid(int ring, in Style s) => (s.LayerEdges[ring] + s.LayerEdges[ring + 1]) * 0.5f * s.Radius;

        /// <summary>
        /// 반대 방향을 구한다.
        /// dir를 사용하며, 반대 방향을 반환한다.
        /// </summary>
        private static LightDir Opposite(LightDir dir)
        {
            switch (dir)
            {
                case LightDir.Clockwise: return LightDir.CounterClockwise;
                case LightDir.CounterClockwise: return LightDir.Clockwise;
                case LightDir.Inward: return LightDir.Outward;
                default: return LightDir.Inward;
            }
        }

        /// <summary>
        /// 저장하지 않는 숨은 자식 오브젝트에 LineRenderer를 만든다.
        /// name, parent, material, order(정렬 순서), caps(둥근 끝 꼭짓점 수)를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer CreateLine(string name, Transform parent, Material material, int order, int caps)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(parent, false);
            _objects.Add(go);
            LineRenderer lr = Shapes.Ensure(go, material, caps);
            lr.sortingOrder = order;
            return lr;
        }

        /// <summary>
        /// 만들어 둔 선 오브젝트를 모두 지운다.
        /// 입력값은 없으며, 숨은 자식 오브젝트와 목록을 비운다.
        /// </summary>
        public void Destroy()
        {
            foreach (GameObject go in _objects) if (go != null) Object.Destroy(go);
            _objects.Clear();
            _layerRoots.Clear();
            _select = null;
            _beam = null;
        }
    }
}

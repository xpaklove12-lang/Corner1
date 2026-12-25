using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>증거 사진 위의 한 이미지에 고리와 빛 경로를 그린다.</summary>
    public sealed class IrisOverlay : BaseMeshEffect, IPointerClickHandler, IScrollHandler
    {
        private const float WALL_WIDTH = 0.044f;
        private const float BEND_RADIUS = 0.24f / 3f;

        private static readonly Color Ink = new Color(0.055f, 0.05f, 0.045f);
        private static readonly Color Idle = new Color(0.97f, 0.93f, 0.85f, 0.86f);
        private static readonly Color Connected = new Color(0.45f, 0.94f, 0.89f);
        private static readonly Color Miss = new Color(1f, 0.28f, 0.26f, 0.9f);
        private static readonly Color Cyan = new Color(0.32f, 0.72f, 1f);
        private static readonly Color Violet = new Color(0.75f, 0.57f, 1f);

        [Header("관측 영역")]
        [SerializeField] private EvidencePuzzle _puzzle;
        [SerializeField, Range(.1f, 1f)] private float _maxWidthFraction = 1f;

        [Header("삼각 유리 프리즘")]
        [SerializeField, Range(0.05f, 0.12f)] private float _prismRadius = 0.092f;

        [Header("색깔 렌즈")]
        [Tooltip("유리구슬 모양 렌즈의 반지름")]
        [SerializeField, Min(0.01f)] private float _marbleRadius = 0.064f;

        [Header("전자 광선")]
        [SerializeField, Range(0.003f, 0.016f)] private float _beamWidth = 0.005f;
        [SerializeField, Min(0.1f)] private float _pulseSpeed = 0.34f;
        [SerializeField, Range(0f, 0.14f)] private float _contactRadius = 0.061f;
        [SerializeField, Range(0f, 1f)] private float _beamIntensity = 0.67f;
        private float _nextPulse;

        private IrisDial _dial;
        private VertexHelper _mesh;
        private float _scale;

        /// <summary>현재 표시 영역과 최대 가로 비율에서 홍채, 광선, 드래그에 함께 쓸 반지름을 구한다.</summary>
        internal float Radius
        {
            get
            {
                Rect bounds = graphic.rectTransform.rect;
                return Mathf.Min(bounds.width * _maxWidthFraction, bounds.height) * .5f;
            }
        }

        /// <summary>dial의 최신 선택, 경로, 표적 상태로 그림을 다시 요청한다.</summary>
        internal void Show(IrisDial dial)
        {
            _dial = dial;
            graphic.SetVerticesDirty();
        }

        /// <summary>장비에 연결된 렌즈만 클릭 위치 data를 현재 판독에 전달한다.</summary>
        public void OnPointerClick(PointerEventData data)
        {
            if (_puzzle && _puzzle.isActiveAndEnabled) _puzzle.OnPointerClick(data);
        }

        /// <summary>월드 렌즈에서 받은 휠 방향 data로 현재 고리를 돌린다.</summary>
        public void OnScroll(PointerEventData data)
        {
            if (_puzzle && _puzzle.isActiveAndEnabled) _puzzle.OnScroll(data);
        }

        void Update()
        {
            if (_dial == null || Time.unscaledTime < _nextPulse || graphic.canvas == null) return;
            _nextPulse = Time.unscaledTime + 1f / 30f;
            graphic.SetVerticesDirty();
        }

        /// <summary>현재 판의 고리와 광선 경로로 전달받은 mesh의 정점과 삼각형을 갱신한다.</summary>
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            mesh.Clear();
            if (_dial == null) return;
            _mesh = mesh;
            _scale = Radius;
            IrisBeamStage stage = _dial.Stage;
            RingMazeLayout layout = stage.Layout;
            for (int i = 0; i < layout.RingCount; i++)
            {
                float radius = _dial.RingMidRadius(i);
                bool selected = i == _dial.Selected;
                if (selected) Arc(radius, 0, 360, 0.125f, new Color(0.23f, 0.76f, 0.73f, 0.095f));
                Arc(radius, 0, 360, selected ? 0.009f : 0.004f,
                    selected ? Connected : new Color(0.74f, 0.71f, 0.66f, 0.48f));
                foreach (int wall in layout.Ring(i).Walls)
                {
                    float angle = (wall + _dial.ShownTurn(i) + 0.5f) * _dial.Step;
                    float width = _dial.Step * _dial.HalfWidth;
                    RoundedArc(radius, angle - width, width * 2, WALL_WIDTH, Idle);
                }
            }
            for (int i = 0; i < stage.Goals.Length; i++)
            {
                float angle = (stage.Goals[i] + 0.5f) * _dial.Step;
                Color hue = _dial.Lit[i] ? Connected : new Color(Miss.r, Miss.g, Miss.b, Idle.a);
                if (stage.HasPrism)
                {
                    hue = Spectrum(i);
                    if (_dial.Lit[i]) hue = Color.Lerp(hue, Color.white, 0.36f);
                    else hue.a *= 0.65f;
                }
                else if (stage.GoalColor(i) != IrisColor.White)
                {
                    hue = IrisHue.Of(stage.GoalColor(i));
                    hue = _dial.Lit[i] ? Color.Lerp(hue, Color.white, 0.08f) : Color.Lerp(hue, Ink, 0.5f);
                }
                float span = _dial.Step * _dial.GoalSpan;
                RoundedArc(IrisDial.GOAL, angle - span / 2, span, WALL_WIDTH * 1.36f, hue);
            }
            // 물들지 않은 빛은 다른 판처럼 빗나감과 연결됨을 색으로 알린다.
            foreach (IrisBeamPiece piece in _dial.Pieces)
            {
                Color hue = piece.Color != IrisColor.White ? IrisHue.Of(piece.Color) : piece.Connected ? Connected : Miss;
                Beam(piece.From, piece.To, hue);
                for (int i = 0; i < _dial.RayCount; i++)
                    if (piece.To == _dial.Rays[i].End && (piece.Connected || piece.To.sqrMagnitude < IrisDial.GOAL * IrisDial.GOAL - 0.001f))
                        Contact(piece.To, hue);
            }
            for (int i = 0; i < _dial.RayCount && !stage.UsesColor; i++)
            {
                IrisBeamPath ray = _dial.Rays[i];
                bool branch = stage.HasPrism && i > 0;
                Color hue = branch ? Spectrum(i - 1) : ray.Split ? Color.white : ray.Target >= 0 ? Connected : Miss;
                if (branch && ray.Target < 0) hue.a *= 0.68f;
                Vector2 start = branch ? ray.Origin : ray.Origin - ray.Origin.normalized * IrisDial.EMITTER_RADIUS;
                if (ray.Bend.HasValue) Beam(start, ray.Bend.Value, hue);
                Beam(ray.Bend ?? start, ray.End, hue);
                if (!ray.Split && (ray.Target >= 0 || ray.End.sqrMagnitude < IrisDial.GOAL * IrisDial.GOAL - 0.001f))
                    Contact(ray.End, hue);
            }
            for (int i = 0; i < layout.NodeCount; i++)
                Emitter(_dial.Rays[i].Origin, i == _dial.Selected);
            if (stage.UsesColor)
                foreach (IrisLens lens in stage.Lenses)
                    Marble(stage.Direction(lens.Sector + _dial.ShownTurn(lens.Ring)) * _dial.RingMidRadius(lens.Ring), lens.Color);
            if (stage.HasPrism) Prism(stage.PrismPoint(_dial), _dial.Rays[0].Split);
            if (stage.HasDeflector)
            {
                var (wall, exit) = stage.Deflector(_dial, _dial.ShownTurn(stage.DeflectorRing), IrisDial.GOAL);
                Disc(wall, BEND_RADIUS, Idle);
                Disc(wall, BEND_RADIUS * 0.89f, Ink);
                Arrow(wall, (exit - wall).normalized, BEND_RADIUS, Color.white);
                for (int i = 0; i < _dial.RayCount; i++)
                {
                    IrisBeamPath ray = _dial.Rays[i];
                    // 빛은 원의 중심에서 꺾이므로 들어온 쪽 테두리에 닿은 자리를 밝힌다.
                    if (ray.Bend.HasValue) Contact(wall + (ray.Origin - wall).normalized * BEND_RADIUS, Connected);
                }
            }
            _mesh = null;
        }

        /// <summary>갈래 번호 index에 맞는 하늘색, 민트색, 보라색을 반환한다.</summary>
        private static Color Spectrum(int index) => index == 0 ? Cyan : index == 1 ? Connected : Violet;

        /// <summary>양 끝 a와 b의 경로에 hue 색의 잔광과 진행 방향으로 흐르는 가는 광선을 그린다.</summary>
        private void Beam(Vector2 a, Vector2 b, Color hue)
        {
            Vector2 path = b - a;
            float length = path.magnitude;
            if (length < 0.0001f) return;
            Vector2 normal = Vector2.Perpendicular(path) / length;
            int count = Mathf.Max(4, Mathf.CeilToInt(length * 44f));
            float time = Time.unscaledTime * _pulseSpeed;
            float waveFront = Mathf.Repeat(time + a.x * 0.31f + a.y * 0.17f, 1.34f) - 0.17f;
            Color clear = new Color(hue.r, hue.g, hue.b, 0f);
            for (int i = 0; i <= count; i++)
            {
                float t = (float)i / count;
                float offset = (t - waveFront) * 8f;
                float surge = Mathf.Exp(-offset * offset);
                float ripple = Mathf.Sin(t * length * 26f - time * 8f);
                float envelope = 4f * t * (1f - t);
                Vector2 center = a + path * t + normal * (ripple * envelope * _beamWidth * 0.18f);
                Vector2 core = normal * (_beamWidth * (0.45f + surge * 0.11f));
                Vector2 glow = normal * (_beamWidth * (4.25f + surge * 0.65f));
                Color hot = Color.Lerp(hue, Color.white, 0.3f + surge * 0.26f);
                hot.a *= _beamIntensity * (0.88f + surge * 0.12f);
                Color bloom = hue;
                bloom.a *= _beamIntensity * (0.28f + surge * 0.11f);
                int n = _mesh.currentVertCount;
                _mesh.AddVert((center + glow) * _scale, clear, Vector2.zero);
                _mesh.AddVert((center + core * 3.4f) * _scale, bloom, Vector2.zero);
                _mesh.AddVert((center + core) * _scale, hot, Vector2.zero);
                _mesh.AddVert((center - core) * _scale, hot, Vector2.zero);
                _mesh.AddVert((center - core * 3.4f) * _scale, bloom, Vector2.zero);
                _mesh.AddVert((center - glow) * _scale, clear, Vector2.zero);
                if (i == 0) continue;
                for (int j = n; j < n + 5; j++)
                {
                    _mesh.AddTriangle(j - 6, j, j + 1);
                    _mesh.AddTriangle(j - 6, j + 1, j - 5);
                }
            }
        }

        /// <summary>광선이 닿은 point에서 hue 색이 벽의 접선을 따라 일렁이고 가장자리로 사라지게 한다.</summary>
        private void Contact(Vector2 point, Color hue)
        {
            if (_contactRadius <= 0f) return;
            Vector2 tangent = Vector2.Perpendicular(point.normalized);
            float phase = Time.unscaledTime * _pulseSpeed * 5f + point.x * 8f + point.y * 14f;
            float pulse = 0.84f + Mathf.Sin(phase) * 0.1f + Mathf.Sin(phase * 2.3f) * 0.06f;
            float size = _contactRadius * pulse;
            Color light = Color.Lerp(hue, Color.white, 0.22f);
            Halo(point, tangent, size, size * 0.82f, hue);
            Halo(point, tangent, size * 1.6f, size * 0.18f, light);
            Halo(point, tangent, size * 0.38f, size * 0.38f, Color.white);
            Vector2 offset = tangent * (size * 0.53f * Mathf.Sin(phase * 0.8f));
            Halo(point + offset, tangent, size * 0.34f, size * 0.17f, light);
        }

        /// <summary>center를 중심으로 접선 axis와 두 반경에 맞춰 색상 hue가 희미해지는 타원을 추가한다.</summary>
        private void Halo(Vector2 center, Vector2 axis, float width, float height, Color hue)
        {
            const int SEGMENTS = 20;
            int n = _mesh.currentVertCount;
            hue.a *= _beamIntensity;
            _mesh.AddVert(center * _scale, hue, Vector2.zero);
            hue.a = 0f;
            Vector2 normal = Vector2.Perpendicular(axis);
            for (int i = 0; i <= SEGMENTS; i++)
            {
                float angle = -2f * Mathf.PI * i / SEGMENTS;
                Vector2 pos = center + axis * (width * Mathf.Cos(angle)) + normal * (height * Mathf.Sin(angle));
                _mesh.AddVert(pos * _scale, hue, Vector2.zero);
                if (i > 0) _mesh.AddTriangle(n, n + i, n + i + 1);
            }
        }

        /// <summary>radius와 각도 범위 안에서 양 끝을 둥글게 다듬은 벽이나 표적을 color로 그린다.</summary>
        private void RoundedArc(float radius, float start, float span, float width, Color color)
        {
            float cap = Mathf.Min(width * 0.5f, radius * span * Mathf.Deg2Rad * 0.42f);
            float inset = cap / radius * Mathf.Rad2Deg;
            Arc(radius, start + inset, span - 2f * inset, cap * 2f, color);
            Cap(radius, start + inset, cap, -1f, color);
            Cap(radius, start + span - inset, cap, 1f, color);
        }

        /// <summary>radius 고리의 angle에서 direction 방향을 향해 반경 size와 색상 color로 반원 끝을 그린다.</summary>
        private void Cap(float radius, float angle, float size, float direction, Color color)
        {
            Vector2 normal = Shapes.Polar(1f, 90f - angle);
            Vector2 center = normal * radius;
            Vector2 tangent = -Vector2.Perpendicular(normal) * direction;
            int n = _mesh.currentVertCount;
            _mesh.AddVert(center * _scale, color, Vector2.zero);
            for (int i = 0; i <= 12; i++)
            {
                float theta = Mathf.PI * i / 12f;
                Vector2 offset = normal * Mathf.Cos(theta) + tangent * Mathf.Sin(theta);
                _mesh.AddVert((center + size * offset) * _scale, color, Vector2.zero);
                if (i > 0) _mesh.AddTriangle(n, n + i, n + i + 1);
            }
        }

        /// <summary>point에 선택 상태 selected에 맞는 원형 발사점과 동공을 향한 꺾쇠를 그린다.</summary>
        private void Emitter(Vector2 point, bool selected)
        {
            const float RADIUS = IrisDial.EMITTER_RADIUS;
            Disc(point, RADIUS, Ink);
            Disc(point, RADIUS * 0.82f, selected ? Connected : Idle);
            Vector2 direction = -point.normalized;
            Vector2 side = Vector2.Perpendicular(direction) * (RADIUS * 0.4f);
            Vector2 tip = point + direction * (RADIUS * 0.3f);
            Line(point - direction * 0.012f + side, tip, 0.014f, Ink);
            Line(point - direction * 0.012f - side, tip, 0.014f, Ink);
        }

        /// <summary>center를 기준으로 방향 direction과 반경 radius에 맞춰 굴절 화살표를 color로 그린다.</summary>
        private void Arrow(Vector2 center, Vector2 direction, float radius, Color color)
        {
            Vector2 end = center + direction * (radius * 0.65f);
            Vector2 side = Vector2.Perpendicular(direction) * (radius * 0.38f);
            Vector2 tail = end - direction * (radius * 0.45f);
            Line(center - direction * (radius * 0.58f), end, radius * 0.2f, color);
            Line(tail + side, end, radius * 0.18f, color);
            Line(tail - side, end, radius * 0.18f, color);
        }

        /// <summary>center에 빛나는 테두리와 옅은 단색 속, 짧은 반짝임 하나로 된 color 색 구슬을 그린다. 반짝임은 늘 화면 왼쪽 위에 있다.</summary>
        private void Marble(Vector2 center, IrisColor color)
        {
            Color hue = IrisHue.Of(color);
            Disc(center, _marbleRadius, new Color(hue.r, hue.g, hue.b, 0.28f));
            Ring(center, _marbleRadius * 0.9f, _marbleRadius * 0.2f, 0f, 360f, hue);
            Ring(center, _marbleRadius * 0.56f, _marbleRadius * 0.17f, 105f, 60f, Idle);
        }

        /// <summary>center에서 반지름 radius만큼 떨어져 각도 start부터 span만큼 도는 너비 width의 띠를 color로 그린다.</summary>
        private void Ring(Vector2 center, float radius, float width, float start, float span, Color color)
        {
            const float STEP = 9f;
            int count = Mathf.CeilToInt(span / STEP);
            int first = _mesh.currentVertCount;
            Color32 tint = color;
            for (int i = 0; i <= count; i++)
            {
                Vector2 direction = Shapes.Polar(1f, start + span * i / count);
                _mesh.AddVert((center + direction * (radius + width * 0.5f)) * _scale, tint, Vector2.zero);
                _mesh.AddVert((center + direction * (radius - width * 0.5f)) * _scale, tint, Vector2.zero);
                if (i == 0) continue;
                int n = first + i * 2;
                _mesh.AddTriangle(n - 2, n + 1, n);
                _mesh.AddTriangle(n - 2, n - 1, n + 1);
            }
        }

        /// <summary>point에 삼각 유리 프리즘을 그리고 split이 참이면 입사점과 모서리를 밝힌다.</summary>
        private void Prism(Vector2 point, bool split)
        {
            float radius = _prismRadius;
            Vector2 top = point + new Vector2(-0.1f, 0.96f) * radius;
            Vector2 left = point + new Vector2(-0.99f, -0.6f) * radius;
            Vector2 right = point + new Vector2(0.79f, -0.6f) * radius;
            Vector2 depth = new Vector2(0.3f, 0.18f) * radius;
            Color rim = split ? Color.white : new Color(0.7f, 0.96f, 1f);
            Color core = split ? Color.white : new Color(0.08f, 0.3f, 0.45f, 0.88f);
            Color blue = new Color(0.06f, 0.15f, 0.36f, 0.94f);
            Color glass = new Color(0.24f, 0.72f, 0.82f, 0.85f);

            Facet(top, top + depth, right + depth, rim, Cyan, Violet);
            Facet(top, right + depth, right, rim, Violet, blue);
            Facet(top, right, point, glass, Violet, core);
            Facet(right, left, point, blue, Cyan, core);
            Facet(left, top, point, blue, Connected, core);

            float width = radius * 0.11f;
            Line(top, top + depth, width, rim);
            Line(top + depth, right + depth, width, Cyan);
            Line(right + depth, right, width, Violet);
            Line(left, top, width, rim);
            Line(top, right, width, rim);
            Line(right, left, width, rim);
            Disc(top, width * 0.5f, rim);
            Disc(left, width * 0.5f, rim);
            Disc(right, width * 0.5f, rim);
            Line(Vector2.Lerp(left, point, 0.32f), Vector2.Lerp(top, point, 0.32f), width * 0.55f, rim);
        }

        /// <summary>세 꼭짓점 a, b, c와 각 색상을 받아 유리의 한 면을 메시에 추가한다.</summary>
        private void Facet(Vector2 a, Vector2 b, Vector2 c, Color colorA, Color colorB, Color colorC)
        {
            int index = _mesh.currentVertCount;
            _mesh.AddVert(a * _scale, colorA, Vector2.zero);
            _mesh.AddVert(b * _scale, colorB, Vector2.zero);
            _mesh.AddVert(c * _scale, colorC, Vector2.zero);
            _mesh.AddTriangle(index, index + 1, index + 2);
        }

        /// <summary>중심 point와 반지름 radius, 색상 color를 사용해 메시 위에 원판을 채운다.</summary>
        private void Disc(Vector2 point, float radius, Color color)
        {
            int center = _mesh.currentVertCount;
            Color32 tint = color;
            _mesh.AddVert(point * _scale, tint, Vector2.zero);
            for (int i = 0; i <= 40; i++)
            {
                _mesh.AddVert((point + (Vector2)Shapes.Polar(radius, -9f * i)) * _scale, tint, Vector2.zero);
                if (i > 0) _mesh.AddTriangle(center, center + i, center + i + 1);
            }
        }

        /// <summary>반지름 radius에서 시작각 start와 범위 span을 따라 너비 width, 색상 color의 원호를 그린다.</summary>
        private void Arc(float radius, float start, float span, float width, Color color)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(span / 3f));
            Color32 tint = color;
            for (int i = 0; i <= count; i++)
            {
                float angle = 90f - start - span * i / count;
                Vector3 direction = Shapes.Polar(_scale, angle);
                int index = _mesh.currentVertCount;
                _mesh.AddVert(direction * (radius + width * 0.5f), tint, Vector2.zero);
                _mesh.AddVert(direction * (radius - width * 0.5f), tint, Vector2.zero);
                if (i == 0) continue;
                _mesh.AddTriangle(index - 2, index, index + 1);
                _mesh.AddTriangle(index - 2, index + 1, index - 1);
            }
        }

        /// <summary>양 끝 a, b와 너비 width, 색상 color를 사용해 선분을 메시에 추가한다.</summary>
        private void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 half = Vector2.Perpendicular(b - a).normalized * (width * 0.5f);
            int i = _mesh.currentVertCount;
            Color32 tint = color;
            _mesh.AddVert((a + half) * _scale, tint, Vector2.zero);
            _mesh.AddVert((b + half) * _scale, tint, Vector2.zero);
            _mesh.AddVert((b - half) * _scale, tint, Vector2.zero);
            _mesh.AddVert((a - half) * _scale, tint, Vector2.zero);
            _mesh.AddTriangle(i, i + 1, i + 2);
            _mesh.AddTriangle(i, i + 2, i + 3);
        }
    }
}

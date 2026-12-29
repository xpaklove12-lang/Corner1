using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>판의 고리와 광선, 장치를 메시로 그린다. 게임의 렌즈와 편집 창이 같은 그림을 쓴다.</summary>
    internal sealed class IrisPainter
    {
        private const float WALL_WIDTH = 0.044f;
        private const float BEND_RADIUS = 0.24f / 3f;
        // 민트색과 제 색이 섞이는 앞머리의 길이
        private const float SPREAD_SOFT = 0.12f;

        private static readonly Color Ink = new Color(0.055f, 0.05f, 0.045f);
        internal static readonly Color Idle = new Color(0.97f, 0.93f, 0.85f, 0.86f);
        internal static readonly Color Mint = new Color(0.45f, 0.94f, 0.89f);
        private static readonly Color Cyan = new Color(0.32f, 0.72f, 1f);
        private static readonly Color Violet = new Color(0.75f, 0.57f, 1f);

        private VertexHelper _mesh;
        private float _scale;
        private float _time;
        // 민트색이 표적에서 발사점까지 번진 정도
        private float _spread;

        internal float PrismRadius { get; set; } = 0.092f;
        internal float MarbleRadius { get; set; } = 0.064f;
        internal float CoreRadius { get; set; } = 0.095f;
        internal float BeamWidth { get; set; } = 0.005f;
        internal float PulseSpeed { get; set; } = 0.34f;
        internal float ContactRadius { get; set; } = 0.061f;
        internal float BeamIntensity { get; set; } = 0.67f;
        /// <summary>표적에 닿지 않은 빛의 진하기. 닿은 빛을 1로 본다.</summary>
        internal float MissIntensity { get; set; } = 0.75f;
        /// <summary>표적에 닿은 빛의 굵기. 닿지 않은 빛을 1로 본다.</summary>
        internal float HitWidth { get; set; } = 1.8f;
        /// <summary>판이 풀린 뒤 표적에서 발사점까지 민트색이 번지는 시간(초)</summary>
        internal float MintSeconds { get; set; } = 0.45f;

        /// <summary>그림을 더할 mesh와 눈의 반지름 scale, 광선이 일렁이는 시각 time을 정한다. 다른 그리기보다 먼저 부른다.</summary>
        internal void Begin(VertexHelper mesh, float scale, float time)
        {
            _mesh = mesh;
            _scale = scale;
            _time = time;
        }

        /// <summary>paint가 더한 그림만 투명도에 alpha를 곱해 옅게 한다.</summary>
        internal void Fade(float alpha, System.Action paint)
        {
            int first = _mesh.currentVertCount;
            paint();
            var vertex = new UIVertex();
            for (int i = first; i < _mesh.currentVertCount; i++)
            {
                _mesh.PopulateUIVertex(ref vertex, i);
                vertex.color.a = (byte)(vertex.color.a * alpha);
                _mesh.SetUIVertex(vertex, i);
            }
        }

        /// <summary>dial의 고리, 벽, 표적, 광선, 장치를 모두 그린다. 고른 고리는 selected이고 없으면 -1이다.</summary>
        internal void Draw(IrisDial dial, int selected)
        {
            IrisBeamStage stage = dial.Stage;
            RingMazeLayout layout = stage.Layout;
            _spread = Mathf.Clamp01(dial.SolvedAge / MintSeconds);
            for (int i = 0; i < layout.RingCount; i++)
            {
                float radius = dial.RingMidRadius(i);
                bool chosen = i == selected;
                if (chosen) Arc(radius, 0, 360, 0.125f, new Color(0.23f, 0.76f, 0.73f, 0.095f));
                Arc(radius, 0, 360, chosen ? 0.009f : 0.004f,
                    chosen ? Mint : new Color(0.74f, 0.71f, 0.66f, 0.48f));
                foreach (int wall in layout.Ring(i).Walls)
                    Wall(radius, (wall + dial.ShownTurn(i) + 0.5f) * dial.Step, dial.Step * dial.HalfWidth * 2f);
            }
            for (int i = 0; i < stage.Goals.Length; i++)
            {
                Goal((stage.Goals[i] + 0.5f) * dial.Step, dial.Step * dial.GoalSpan, GoalHue(stage, i, dial.Lit[i]));
            }
            float total = 0f;
            for (int p = 0; p < dial.Pieces.Count; p++)
            {
                IrisBeamPiece piece = dial.Pieces[p];
                Color hue = IrisHue.Of(piece.Color);
                Vector2 edge = LensEdge(dial, piece, out IrisColor entered);
                float left = LengthAfter(dial.Pieces, p);
                // 빛의 첫 토막에서 그 빛의 전체 길이를 정한다.
                if (p == 0 || piece.From != dial.Pieces[p - 1].To) total = piece.Connected ? left + Vector2.Distance(piece.From, piece.To) : 0f;
                Beam(piece.From, edge, hue, piece.Connected, left + Vector2.Distance(edge, piece.To), total);
                Beam(edge, piece.To, IrisHue.Of(entered), piece.Connected, left, total);
                for (int i = 0; i < dial.RayCount; i++)
                    if (piece.To == dial.Rays[i].End && (piece.Connected || piece.To.sqrMagnitude < IrisDial.GOAL * IrisDial.GOAL - 0.001f))
                        Contact(piece.To, Color.Lerp(hue, Mint, Minted(left, total)), piece.Connected);
            }
            for (int i = 0; i < dial.RayCount && !stage.UsesColor; i++)
            {
                IrisBeamPath ray = dial.Rays[i];
                bool branch = stage.HasPrism && i > 0;
                bool lit = ray.Split || ray.Target >= 0;
                Color hue = branch ? Spectrum(i - 1) : ray.Split ? Color.white : IrisHue.Of(IrisColor.White);
                Vector2 ahead = ray.Origin.normalized * IrisDial.EMITTER_RADIUS;
                Vector2 start = branch ? ray.Origin : stage.ShootsOutward(layout.Node(stage.HasPrism ? 0 : i).Ring) ? ray.Origin + ahead : ray.Origin - ahead;
                float after = ray.Bend.HasValue ? Vector2.Distance(ray.Bend.Value, ray.End) : 0f;
                float length = ray.Target >= 0 ? after + Vector2.Distance(start, ray.Bend ?? ray.End) : 0f;
                if (ray.Bend.HasValue) Beam(start, ray.Bend.Value, hue, lit, after, length);
                Beam(ray.Bend ?? start, ray.End, hue, lit, 0f, length);
                if (!ray.Split && (ray.Target >= 0 || ray.End.sqrMagnitude < IrisDial.GOAL * IrisDial.GOAL - 0.001f))
                    Contact(ray.End, Color.Lerp(hue, Mint, Minted(0f, length)), lit);
            }
            for (int i = 0; i < layout.NodeCount; i++)
            {
                int ring = layout.Node(i).Ring;
                Emitter(dial.Rays[i].Origin, ring == selected, stage.ShootsOutward(ring));
            }
            if (stage.UsesColor)
                foreach (IrisLens lens in stage.Lenses)
                    Marble(stage.Direction(lens.Sector + dial.ShownTurn(lens.Ring)) * dial.RingMidRadius(lens.Ring), lens.Color, lens.Outer);
            if (stage.UsesColor && stage.CoreColor != IrisColor.White) Core(stage.CoreColor, stage.CoreOther, 90f - stage.CoreSector * dial.Step);
            if (stage.HasPrism) Prism(stage.PrismPoint(dial), dial.Rays[0].Split);
            if (stage.HasDeflector)
            {
                var (wall, exit) = stage.Deflector(dial, dial.ShownTurn(stage.DeflectorRing), IrisDial.GOAL);
                Deflector(wall, (exit - wall).normalized);
                for (int i = 0; i < dial.RayCount; i++)
                {
                    IrisBeamPath ray = dial.Rays[i];
                    // 빛은 원의 중심에서 꺾이므로 들어온 쪽 테두리에 닿은 자리를 밝힌다.
                    if (!ray.Bend.HasValue) continue;
                    bool lit = ray.Target >= 0;
                    Color hue = stage.HasPrism && i > 0 ? Spectrum(i - 1) : IrisHue.Of(IrisColor.White);
                    foreach (IrisBeamPiece piece in dial.Pieces)
                        if (piece.To == ray.Bend.Value) hue = IrisHue.Of(piece.Color);
                    float after = Vector2.Distance(ray.Bend.Value, ray.End);
                    hue = Color.Lerp(hue, Mint, Minted(after, lit ? after + Vector2.Distance(ray.Origin, ray.Bend.Value) : 0f));
                    Contact(wall + (ray.Origin - wall).normalized * BEND_RADIUS, hue, lit);
                }
            }
        }

        /// <summary>반지름 radius의 고리에서 각도 angle을 가운데로 span도 길이의 벽을 그린다.</summary>
        internal void Wall(float radius, float angle, float span) => RoundedArc(radius, angle - span / 2f, span, WALL_WIDTH, Idle);

        /// <summary>테두리에서 각도 angle을 가운데로 span도 길이의 표적을 hue 색으로 그린다.</summary>
        internal void Goal(float angle, float span, Color hue) => RoundedArc(IrisDial.GOAL, angle - span / 2f, span, WALL_WIDTH * 1.36f, hue);

        /// <summary>표적까지 left만큼 남은 자리가 민트색으로 바뀐 정도를 0에서 1로 반환한다. 빛의 전체 길이 total과 번진 정도 _spread를 사용하고, total이 0이면 바뀌지 않는 빛이다.</summary>
        private float Minted(float left, float total)
        {
            if (total <= 0f || _spread <= 0f) return 0f;
            return Mathf.Clamp01((_spread * (total + SPREAD_SOFT) - left) / SPREAD_SOFT);
        }

        /// <summary>pieces에서 start번 토막이 끝난 뒤 같은 빛이 표적까지 더 가는 길이를 반환한다.</summary>
        private static float LengthAfter(List<IrisBeamPiece> pieces, int start)
        {
            float length = 0f;
            for (int i = start + 1; i < pieces.Count && pieces[i].From == pieces[i - 1].To; i++)
                length += Vector2.Distance(pieces[i].From, pieces[i].To);
            return length;
        }

        /// <summary>stage의 index번 표적이 받는 빛의 화면 색을 켜졌는지와 상관없이 반환한다.</summary>
        internal static Color GoalTint(IrisBeamStage stage, int index) => stage.HasPrism ? Spectrum(index) : IrisHue.Of(stage.GoalColor(index));

        /// <summary>stage의 index번 표적이 켜졌는지 lit에 맞는 화면 색을 반환한다. 켜지면 제 색으로 밝아지고, 판이 풀려 _spread가 커지면 색과 상관없이 민트색으로 바뀐다.</summary>
        private Color GoalHue(IrisBeamStage stage, int index, bool lit)
        {
            Color hue = GoalTint(stage, index);
            // 가운데 갈래는 꺼져 있을 때도 민트색이라 켜진 표적을 더 희게 밝힌다.
            if (lit) return Color.Lerp(Color.Lerp(hue, Mint, Minted(0f, 1f)), Color.white, stage.HasPrism ? 0.36f : 0.16f);
            if (!stage.HasPrism) return Color.Lerp(hue, Ink, 0.55f);
            hue.a *= 0.65f;
            return hue;
        }

        /// <summary>center에 빛이 나가는 방향 direction을 가리키는 굴절 화살표를 그린다.</summary>
        internal void Deflector(Vector2 center, Vector2 direction)
        {
            Disc(center, BEND_RADIUS, Idle);
            Disc(center, BEND_RADIUS * 0.89f, Ink);
            Arrow(center, direction, BEND_RADIUS, Color.white);
        }

        /// <summary>갈래 번호 index에 맞는 하늘색, 민트색, 보라색을 반환한다.</summary>
        internal static Color Spectrum(int index) => index == 0 ? Cyan : index == 1 ? Mint : Violet;

        /// <summary>빛의 토막 piece가 구슬에서 끝나면 구슬에 들어서는 점을 반환하고, 들어서며 물드는 색을 entered에 담는다. 반반 구슬이면 먼저 지나는 반의 색이다. 아니면 토막의 끝을 반환한다.</summary>
        private Vector2 LensEdge(IrisDial dial, IrisBeamPiece piece, out IrisColor entered)
        {
            IrisBeamStage stage = dial.Stage;
            Vector2 direction = (piece.To - piece.From).normalized;
            entered = IrisColor.White;
            // 표적까지 닿는 마지막 토막은 구슬에서 끝나지 않는다.
            if (stage.CoreColor != IrisColor.White && piece.To.magnitude < 0.001f)
            {
                entered = stage.CoreDye(-direction);
                return EdgeOf(piece, direction, Vector2.zero, CoreRadius);
            }
            foreach (IrisLens lens in stage.Lenses)
            {
                Vector2 center = stage.Direction(lens.Sector + dial.ShownTurn(lens.Ring)) * dial.RingMidRadius(lens.Ring);
                if (Vector2.Distance(piece.To, center) > MarbleRadius) continue;
                // 바깥으로 나가는 빛은 눈 가운데 쪽 반으로 들어선다.
                entered = lens.Dye(Vector2.Dot(piece.To, direction) < 0f);
                return EdgeOf(piece, direction, center, MarbleRadius);
            }
            return piece.To;
        }

        /// <summary>토막 piece가 direction으로 가다 center를 가운데로 한 반지름 radius의 원에 들어서는 점을 반환한다. 이미 안에 있으면 토막의 시작이다.</summary>
        private static Vector2 EdgeOf(IrisBeamPiece piece, Vector2 direction, Vector2 center, float radius)
        {
            float along = Vector2.Dot(center - piece.From, direction);
            float aside = (piece.From + direction * along - center).sqrMagnitude;
            float inside = Mathf.Sqrt(Mathf.Max(0f, radius * radius - aside));
            return piece.From + direction * Mathf.Clamp(along - inside, 0f, Vector2.Distance(piece.From, piece.To));
        }

        /// <summary>양 끝 a와 b의 경로에 own 색의 잔광과 진행 방향으로 흐르는 가는 광선을 그린다. 표적에 닿았는지 lit가 참이면 굵고 밝게, 아니면 어둡게 그린다. b에서 표적까지 남은 길이 left와 빛의 전체 길이 total로 민트색이 번진 자리를 정한다.</summary>
        private void Beam(Vector2 a, Vector2 b, Color own, bool lit, float left, float total)
        {
            float beamWidth = lit ? BeamWidth * HitWidth : BeamWidth;
            float intensity = lit ? BeamIntensity : BeamIntensity * MissIntensity;
            float whiteness = lit ? 0.28f : 0.1f;
            Vector2 path = b - a;
            float length = path.magnitude;
            if (length < 0.0001f) return;
            Vector2 normal = Vector2.Perpendicular(path) / length;
            int count = Mathf.Max(4, Mathf.CeilToInt(length * 44f));
            float time = _time * PulseSpeed;
            float waveFront = Mathf.Repeat(time + a.x * 0.31f + a.y * 0.17f, 1.34f) - 0.17f;
            for (int i = 0; i <= count; i++)
            {
                float t = (float)i / count;
                Color hue = Color.Lerp(own, Mint, Minted(left + length * (1f - t), total));
                Color clear = new Color(hue.r, hue.g, hue.b, 0f);
                float offset = (t - waveFront) * 8f;
                float surge = Mathf.Exp(-offset * offset);
                float ripple = Mathf.Sin(t * length * 26f - time * 8f);
                float envelope = 4f * t * (1f - t);
                Vector2 center = a + path * t + normal * (ripple * envelope * beamWidth * 0.18f);
                Vector2 core = normal * (beamWidth * (0.45f + surge * 0.11f));
                Vector2 glow = normal * (beamWidth * (4.25f + surge * 0.65f));
                Color hot = Color.Lerp(hue, Color.white, whiteness + surge * 0.26f);
                hot.a *= intensity * (0.88f + surge * 0.12f);
                Color bloom = hue;
                bloom.a *= intensity * (0.28f + surge * 0.11f);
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

        /// <summary>광선이 닿은 point에서 hue 색이 벽의 접선을 따라 일렁이고 가장자리로 사라지게 한다. 표적에 닿은 빛이 아니어서 lit가 거짓이면 어둡게 그린다.</summary>
        private void Contact(Vector2 point, Color hue, bool lit)
        {
            if (ContactRadius <= 0f) return;
            Color spark = Color.white;
            if (!lit)
            {
                hue.a *= MissIntensity;
                spark.a *= MissIntensity;
            }
            Vector2 tangent = Vector2.Perpendicular(point.normalized);
            float phase = _time * PulseSpeed * 5f + point.x * 8f + point.y * 14f;
            float pulse = 0.84f + Mathf.Sin(phase) * 0.1f + Mathf.Sin(phase * 2.3f) * 0.06f;
            float size = ContactRadius * pulse;
            Color light = Color.Lerp(hue, Color.white, 0.22f);
            Halo(point, tangent, size, size * 0.82f, hue);
            Halo(point, tangent, size * 1.6f, size * 0.18f, light);
            Halo(point, tangent, size * 0.38f, size * 0.38f, spark);
            Vector2 offset = tangent * (size * 0.53f * Mathf.Sin(phase * 0.8f));
            Halo(point + offset, tangent, size * 0.34f, size * 0.17f, light);
        }

        /// <summary>center를 중심으로 접선 axis와 두 반경에 맞춰 색상 hue가 희미해지는 타원을 추가한다.</summary>
        private void Halo(Vector2 center, Vector2 axis, float width, float height, Color hue)
        {
            const int SEGMENTS = 20;
            int n = _mesh.currentVertCount;
            hue.a *= BeamIntensity;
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
        internal void RoundedArc(float radius, float start, float span, float width, Color color)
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

        /// <summary>point에 선택 상태 selected에 맞는 원형 발사점과 꺾쇠를 그린다. 꺾쇠는 outward가 참이면 바깥, 거짓이면 동공을 향한다.</summary>
        internal void Emitter(Vector2 point, bool selected, bool outward)
        {
            const float RADIUS = IrisDial.EMITTER_RADIUS;
            Disc(point, RADIUS, Ink);
            Disc(point, RADIUS * 0.82f, selected ? Mint : Idle);
            Vector2 direction = outward ? point.normalized : -point.normalized;
            Vector2 side = Vector2.Perpendicular(direction) * (RADIUS * 0.4f);
            Vector2 tip = point + direction * (RADIUS * 0.3f);
            Line(point - direction * 0.012f + side, tip, 0.014f, Ink);
            Line(point - direction * 0.012f - side, tip, 0.014f, Ink);
        }

        /// <summary>center를 지나 direction을 가리키는 화살표를 반경 radius 안에 color로 그린다. 뾰족한 끝이 빛이 나가는 테두리 바로 앞에 닿는다.</summary>
        private void Arrow(Vector2 center, Vector2 direction, float radius, Color color)
        {
            Vector2 tip = center + direction * (radius * 0.8f);
            Vector2 neck = center + direction * (radius * 0.12f);
            Vector2 side = Vector2.Perpendicular(direction) * (radius * 0.42f);
            Line(center - direction * (radius * 0.66f), neck, radius * 0.2f, color);
            int i = _mesh.currentVertCount;
            Color32 tint = color;
            _mesh.AddVert((neck + side) * _scale, tint, Vector2.zero);
            _mesh.AddVert(tip * _scale, tint, Vector2.zero);
            _mesh.AddVert((neck - side) * _scale, tint, Vector2.zero);
            _mesh.AddTriangle(i, i + 1, i + 2);
        }

        /// <summary>center에 빛나는 테두리와 옅은 단색 속, 짧은 반짝임 하나로 된 color 색 구슬을 그린다. outer가 White가 아니면 눈 가운데 쪽 반만 color이고 바깥쪽 반은 outer다. 반짝임은 늘 화면 왼쪽 위에 있다.</summary>
        internal void Marble(Vector2 center, IrisColor color, IrisColor outer)
        {
            if (outer != IrisColor.White)
            {
                float side = Mathf.Atan2(center.y, center.x) * Mathf.Rad2Deg - 90f;
                MarbleBody(center, MarbleRadius, outer, side, 180f);
                MarbleBody(center, MarbleRadius, color, side + 180f, 180f);
            }
            else MarbleBody(center, MarbleRadius, color, 0f, 360f);
            MarbleShine(center, MarbleRadius);
        }

        /// <summary>눈 가운데에 color 색 구슬을 그린다. other가 White가 아니면 color 쪽 반을 각도 start에서 시계 방향으로 두고 나머지 반을 other로 그린다.</summary>
        internal void Core(IrisColor color, IrisColor other, float start)
        {
            bool half = other != IrisColor.White;
            MarbleBody(Vector2.zero, CoreRadius, color, start - 180f, 180f);
            MarbleBody(Vector2.zero, CoreRadius, half ? other : color, start, 180f);
            MarbleShine(Vector2.zero, CoreRadius);
        }

        /// <summary>center에 놓인 반지름 radius의 구슬 왼쪽 위에 짧은 반짝임을 그린다.</summary>
        private void MarbleShine(Vector2 center, float radius) => Ring(center, radius * 0.56f, MarbleRadius * 0.17f, 105f, 60f, Idle);

        /// <summary>center에 놓인 반지름 radius의 구슬에서 각도 start부터 span만큼의 속과 테두리를 color 색으로 그린다. 테두리 너비는 모든 구슬이 같다.</summary>
        private void MarbleBody(Vector2 center, float radius, IrisColor color, float start, float span)
        {
            Color hue = IrisHue.Of(color);
            float rim = MarbleRadius * 0.2f;
            Ring(center, radius * 0.5f, radius, start, span, new Color(hue.r, hue.g, hue.b, 0.28f));
            Ring(center, radius - rim * 0.5f, rim, start, span, hue);
        }

        /// <summary>center에서 반지름 radius만큼 떨어져 각도 start부터 span만큼 도는 너비 width의 띠를 color로 그린다.</summary>
        internal void Ring(Vector2 center, float radius, float width, float start, float span, Color color)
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
        internal void Prism(Vector2 point, bool split)
        {
            float radius = PrismRadius;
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
            Facet(left, top, point, blue, Mint, core);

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
        internal void Disc(Vector2 point, float radius, Color color)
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
        internal void Arc(float radius, float start, float span, float width, Color color)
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
        internal void Line(Vector2 a, Vector2 b, float width, Color color)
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

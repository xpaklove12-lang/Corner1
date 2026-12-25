using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>편집 창 안에 판의 고리와 빛을 그리고 마우스 위치를 고리와 칸으로 바꾼다.</summary>
    internal sealed class IrisPuzzleCanvas
    {
        private const float MARGIN = 1.06f;
        private static readonly Color Back = new Color(0.09f, 0.085f, 0.08f);
        private static readonly Color Grid = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color RingLine = new Color(0.74f, 0.71f, 0.66f, 0.45f);
        private static readonly Color Piece = new Color(0.97f, 0.93f, 0.85f);
        private static readonly Color Lit = new Color(0.45f, 0.94f, 0.89f);
        private static readonly Color Miss = new Color(1f, 0.28f, 0.26f);
        private static readonly Color Cyan = new Color(0.32f, 0.72f, 1f);
        private static readonly Color Violet = new Color(0.75f, 0.57f, 1f);
        private static readonly Color Hover = new Color(1f, 1f, 1f, 0.16f);

        private readonly Vector3[] _quad = new Vector3[4];
        private Vector2 _center;
        private float _scale;

        /// <summary>눈을 그릴 자리 rect를 정한다. 그리기와 마우스 위치 계산이 이 값을 함께 쓴다.</summary>
        internal void Fit(Rect rect)
        {
            _center = rect.center;
            _scale = Mathf.Min(rect.width, rect.height) * 0.5f / MARGIN;
        }

        /// <summary>창 위치 mouse를 눈의 반지름을 1로 본 좌표로 바꿔 반환한다. 위쪽이 양수다.</summary>
        internal Vector2 ToBoard(Vector2 mouse) => new Vector2(mouse.x - _center.x, _center.y - mouse.y) / _scale;

        /// <summary>눈 좌표 point가 놓인 화면 기준 칸을 sectors칸 가운데에서 반환한다.</summary>
        internal static int SectorAt(Vector2 point, int sectors)
        {
            float angle = Mathf.Repeat(Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg, 360f);
            return Mathf.FloorToInt(angle * sectors / 360f) % sectors;
        }

        /// <summary>dial의 판을 rect에 그린다. 고른 고리는 selected, 고른 표적은 goal이며 없으면 -1이다.</summary>
        internal void Draw(Rect rect, IrisDial dial, int selected, int goal)
        {
            EditorGUI.DrawRect(rect, Back);
            IrisBeamStage stage = dial.Stage;
            RingMazeLayout layout = stage.Layout;
            Handles.color = Grid;
            for (int i = 0; i < layout.Sectors; i++)
            {
                Vector2 edge = Shapes.Polar(1f, 90f - i * dial.Step);
                Handles.DrawLine(ToWindow(edge * 0.33f), ToWindow(edge));
            }
            for (int i = 0; i < layout.RingCount; i++)
            {
                float radius = dial.RingMidRadius(i);
                Handles.color = i == selected ? Lit : RingLine;
                Handles.DrawWireDisc(_center, Vector3.forward, radius * _scale, i == selected ? 2.5f : 1f);
                foreach (int wall in layout.Ring(i).Walls)
                    Arc(radius, wall + dial.ShownTurn(i), dial.HalfWidth * 2f, 0.045f, Piece, dial.Step);
            }
            for (int i = 0; i < stage.Goals.Length; i++)
            {
                Color color = stage.HasPrism ? Spectrum(i) : dial.Lit[i] ? Lit : Miss;
                bool colored = stage.UsesColor && stage.GoalColor(i) != IrisColor.White;
                if (colored) color = IrisHue.Of(stage.GoalColor(i));
                if (!dial.Lit[i]) color.a = colored ? 0.45f : 0.6f;
                Arc(IrisDial.GOAL, stage.Goals[i], dial.GoalSpan, 0.06f, color, dial.Step);
                if (i == goal) Arc(IrisDial.GOAL + 0.055f, stage.Goals[i], dial.GoalSpan, 0.012f, Color.white, dial.Step);
            }
            DrawRays(dial);
            for (int i = 0; i < layout.NodeCount; i++) DrawEmitter(dial.Stage.Direction(layout.Node(i).Sector + dial.ShownTurn(i)) * dial.RingMidRadius(i));
            if (stage.UsesColor)
                foreach (IrisLens lens in stage.Lenses)
                {
                    Color color = IrisHue.Of(lens.Color);
                    Vector2 center = stage.Direction(lens.Sector + dial.ShownTurn(lens.Ring)) * dial.RingMidRadius(lens.Ring);
                    Disc(center, 0.064f, color);
                    Disc(center, 0.052f, Color.Lerp(color, Back, 0.45f));
                    Disc(center + new Vector2(-0.02f, 0.026f), 0.011f, Color.white);
                }
            if (stage.HasPrism) DrawPrism(stage.PrismPoint(dial));
            if (stage.HasDeflector) DrawDeflector(dial);
        }

        /// <summary>마우스가 놓인 칸 sector를 반지름 radius에서 밝힌다.</summary>
        internal void DrawHover(IrisDial dial, float radius, int sector) => Arc(radius, sector, 1f, 0.11f, Hover, dial.Step);

        /// <summary>dial이 계산한 빛의 길을 표적에 닿은 상태에 맞는 색으로 그린다.</summary>
        private void DrawRays(IrisDial dial)
        {
            if (dial.Stage.UsesColor)
            {
                foreach (IrisBeamPiece piece in dial.Pieces)
                {
                    Handles.color = piece.Color != IrisColor.White ? IrisHue.Of(piece.Color) : piece.Connected ? Lit : Miss;
                    Handles.DrawAAPolyLine(3f, ToWindow(piece.From), ToWindow(piece.To));
                }
                return;
            }
            bool prism = dial.Stage.HasPrism;
            for (int i = 0; i < dial.RayCount; i++)
            {
                IrisBeamPath ray = dial.Rays[i];
                // 프리즘 판은 첫 빛 다음에 갈라진 세 색의 빛이 차례로 들어 있다.
                bool branch = prism && i > 0;
                Color color = branch ? Spectrum(i - 1) : ray.Split ? Color.white : ray.Target >= 0 ? Lit : Miss;
                Handles.color = color;
                Vector3 end = ToWindow(ray.End);
                if (ray.Bend.HasValue) Handles.DrawAAPolyLine(3f, ToWindow(ray.Origin), ToWindow(ray.Bend.Value), end);
                else Handles.DrawAAPolyLine(3f, ToWindow(ray.Origin), end);
                if (!ray.Split) Handles.DrawSolidDisc(end, Vector3.forward, 4f);
            }
        }

        /// <summary>point에 발사점과 눈의 가운데를 향한 짧은 선을 그린다.</summary>
        private void DrawEmitter(Vector2 point)
        {
            float radius = IrisDial.EMITTER_RADIUS;
            Disc(point, radius, Back);
            Disc(point, radius * 0.82f, Piece);
            Handles.color = Back;
            Handles.DrawAAPolyLine(4f, ToWindow(point), ToWindow(point - point.normalized * radius * 0.8f));
        }

        /// <summary>point에 프리즘을 삼각형으로 그린다.</summary>
        private void DrawPrism(Vector2 point)
        {
            Handles.color = new Color(0.45f, 0.8f, 0.95f);
            Handles.DrawAAConvexPolygon(
                ToWindow(point + new Vector2(0f, 0.09f)),
                ToWindow(point + new Vector2(0.08f, -0.055f)),
                ToWindow(point + new Vector2(-0.08f, -0.055f)));
        }

        /// <summary>dial의 회전을 반영한 자리에 화살표와 빛이 나가는 방향을 그린다.</summary>
        private void DrawDeflector(IrisDial dial)
        {
            var (wall, exit) = dial.Stage.Deflector(dial, dial.ShownTurn(dial.Stage.DeflectorRing), IrisDial.GOAL);
            Vector2 direction = (exit - wall).normalized;
            Vector2 side = Vector2.Perpendicular(direction) * 0.03f;
            Vector2 tip = wall + direction * 0.055f;
            Disc(wall, 0.08f, Piece);
            Disc(wall, 0.071f, Back);
            Handles.color = Color.white;
            Handles.DrawAAPolyLine(4f, ToWindow(wall - direction * 0.05f), ToWindow(tip));
            Handles.DrawAAPolyLine(4f, ToWindow(tip - direction * 0.035f + side), ToWindow(tip), ToWindow(tip - direction * 0.035f - side));
        }

        /// <summary>눈 좌표 point를 중심으로 반지름 radius의 원을 color로 채운다.</summary>
        private void Disc(Vector2 point, float radius, Color color)
        {
            Handles.color = color;
            Handles.DrawSolidDisc(ToWindow(point), Vector3.forward, radius * _scale);
        }

        /// <summary>반지름 radius에서 칸 sector의 가운데를 중심으로 span칸 길이의 굵은 호를 그린다. step은 한 칸의 각도다.</summary>
        private void Arc(float radius, float sector, float span, float width, Color color, float step)
        {
            int segments = Mathf.Max(1, Mathf.CeilToInt(span * step / 3f));
            float start = 90f - (sector + 0.5f - span * 0.5f) * step;
            for (int i = 0; i < segments; i++)
            {
                float from = start - span * step * i / segments;
                float to = start - span * step * (i + 1) / segments;
                _quad[0] = ToWindow(Shapes.Polar(radius - width * 0.5f, from));
                _quad[1] = ToWindow(Shapes.Polar(radius + width * 0.5f, from));
                _quad[2] = ToWindow(Shapes.Polar(radius + width * 0.5f, to));
                _quad[3] = ToWindow(Shapes.Polar(radius - width * 0.5f, to));
                Handles.color = Color.white;
                Handles.DrawSolidRectangleWithOutline(_quad, color, Color.clear);
            }
        }

        /// <summary>눈 좌표 point를 창 위치로 바꿔 반환한다.</summary>
        private Vector3 ToWindow(Vector2 point) => new Vector3(_center.x + point.x * _scale, _center.y - point.y * _scale);

        /// <summary>프리즘에서 갈라진 순서 index의 빛과 표적 색을 반환한다.</summary>
        private static Color Spectrum(int index) => index == 0 ? Cyan : index == 1 ? Lit : Violet;
    }
}

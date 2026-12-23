using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>증거 사진 위의 한 이미지에 고리와 빛 경로를 그린다.</summary>
    public sealed class IrisOverlay : BaseMeshEffect
    {
        private static readonly Color32 Ink = new Color32(5, 17, 26, 255);
        private static readonly Color32 Cyan = new Color32(80, 224, 255, 255);
        private static readonly Color32 Gold = new Color32(255, 212, 86, 255);
        private static readonly Color32 Violet = new Color32(230, 145, 255, 255);

        [Header("관측 영역")]
        [Tooltip("홍채가 차지할 수 있는 최대 가로 비율. 좁은 화면에서 양옆 안내와 겹치지 않게 한다.")]
        [SerializeField, Range(.1f, 1f)] private float _maxWidthFraction = 1f;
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

        /// <summary>기존 이미지의 mesh를 고리와 판정 경로로 교체한다.</summary>
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            mesh.Clear();
            if (_dial == null) return;
            _mesh = mesh;
            _scale = Radius;
            IrisBeamStage stage = _dial.Stage;
            RingMazeLayout layout = stage.Layout;
            Arc(IrisDial.GOAL, 0, 360, 0.006f, new Color32(171, 222, 235, 154));
            for (int i = 0; i < layout.RingCount; i++)
            {
                float radius = _dial.RingMidRadius(i);
                bool selected = i == _dial.Selected;
                Arc(radius, 0, 360, 0.063f, new Color32(0, 13, 23, 155));
                Arc(radius, 0, 360, selected ? 0.012f : 0.006f, selected ? Gold : Cyan);
                for (int s = 0; s < layout.Sectors; s++)
                {
                    Vector2 tick = stage.Direction(s + _dial.ShownTurn(i));
                    Line(tick * (radius - 0.016f), tick * (radius + 0.016f), 0.007f, Color.white);
                }
                foreach (int wall in layout.Ring(i).Walls)
                {
                    float angle = (wall + _dial.ShownTurn(i) + 0.5f) * _dial.Step;
                    float width = _dial.Step * IrisDial.HALF_WIDTH;
                    Arc(radius, angle - width, width * 2, 0.062f, Ink);
                    Arc(radius, angle - width, width * 2, 0.04f, new Color32(251, 99, 87, 255));
                }
            }

            for (int i = 0; i < _dial.RayCount; i++)
            {
                IrisBeamPath ray = _dial.Rays[i];
                bool branch = stage.HasPrism && i > 0;
                Color hue = branch ? Spectrum(i - 1) : ray.Target >= 0 ? Cyan : Color.white;
                if (ray.Bend.HasValue) Beam(ray.Origin, ray.Bend.Value, hue);
                Beam(ray.Bend ?? ray.Origin, ray.End, hue);
                if (!branch) Diamond(ray.Origin, hue);
            }
            for (int i = 0; i < stage.Goals.Length; i++)
            {
                float angle = (stage.Goals[i] + 0.5f) * _dial.Step;
                Color hue = stage.HasPrism ? Spectrum(i) : Cyan;
                float span = _dial.Step * 0.56f;
                Arc(IrisDial.GOAL, angle - span / 2, span, 0.069f, hue);
                Arc(IrisDial.GOAL, angle - span / 2, span, 0.036f, _dial.Lit[i] ? Color.white : Ink);
            }
            if (stage.HasPrism) Diamond(stage.PrismPoint(_dial), Cyan);
            if (stage.HasDeflector)
            {
                var (wall, exit) = stage.Deflector(_dial, _dial.ShownTurn(stage.DeflectorRing), IrisDial.GOAL);
                Diamond(wall, Violet);
                Vector2 dir = (exit - wall).normalized;
                Vector2 side = Vector2.Perpendicular(dir) * 0.03f;
                Vector2 tip = wall + dir * 0.11f;
                Line(wall, tip, 0.016f, Violet);
                Line(tip, tip - dir * 0.04f + side, 0.016f, Violet);
                Line(tip, tip - dir * 0.04f - side, 0.016f, Violet);
            }
            _mesh = null;
        }

        /// <summary>분광 갈래 index에 대응하는 표적 색을 반환한다.</summary>
        private static Color32 Spectrum(int index) => index == 0 ? Cyan : index == 1 ? Gold : Violet;

        /// <summary>시작점 a와 끝점 b 사이에 색상 hue의 빛과 번짐을 겹쳐 그린다.</summary>
        private void Beam(Vector2 a, Vector2 b, Color hue)
        {
            Line(a, b, 0.04f, new Color(hue.r, hue.g, hue.b, 0.18f));
            Line(a, b, 0.012f, hue);
        }

        /// <summary>point 둘레에 색상 hue의 발사점 또는 광학 소자를 표시한다.</summary>
        private void Diamond(Vector2 point, Color hue)
        {
            Vector2 offset = new Vector2(0.031f, 0.031f);
            Line(point - offset, point + offset, 0.088f, Ink);
            Line(point - offset * 0.74f, point + offset * 0.74f, 0.065f, hue);
        }

        /// <summary>radius 반지름에서 start부터 span도까지 지정한 굵기와 색의 호를 추가한다.</summary>
        private void Arc(float radius, float start, float span, float width, Color color)
        {
            int count = Mathf.CeilToInt(span / 3f);
            for (int i = 0; i < count; i++)
            {
                float angle = 90f - start - span * i / count;
                Line(Shapes.Polar(radius, angle), Shapes.Polar(radius, angle - span / count), width, color);
            }
        }

        /// <summary>정규화한 두 점 a, b와 굵기 width로 color 사각형을 메시 버퍼에 넣는다.</summary>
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

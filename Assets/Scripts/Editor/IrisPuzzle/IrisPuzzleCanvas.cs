using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>편집 창 안에 게임의 렌즈와 같은 그림을 그리고 마우스 위치를 고리와 칸으로 바꾼다.</summary>
    internal sealed class IrisPuzzleCanvas
    {
        private const float MARGIN = 1.04f;
        private const float ICON_SPAN = 30f;
        private const float ICON_RADIUS = 0.68f;
        private const float GLOW = 0.24f;
        private const int SAMPLES = 8;
        private const string IRIS_PATH = "Assets/Arts/Investigation/Specimen.mat";
        private static readonly Color Back = new Color(0.03f, 0.032f, 0.038f);
        private static readonly Color Lens = new Color(0.012f, 0.014f, 0.016f);
        private static readonly Color IrisTint = new Color(0.55f, 0.67f, 0.68f);
        private static readonly Color Grid = new Color(1f, 1f, 1f, 0.03f);
        private static readonly Color Mark = new Color(1f, 1f, 1f, 0.85f);
        private static readonly Color Refused = new Color(1f, 0.28f, 0.26f, 0.45f);

        private readonly IrisPainter _painter = new IrisPainter();
        private readonly Dictionary<(IrisPuzzlePiece, IrisColor, IrisColor), RenderTexture> _icons = new Dictionary<(IrisPuzzlePiece, IrisColor, IrisColor), RenderTexture>();
        private readonly List<Color> _colors = new List<Color>();
        private RenderTexture _view;
        private Mesh _mesh;
        private Material _flat;
        private Material _light;
        private Rect _rect;
        private Vector2 _center;
        private float _scale;

        /// <summary>눈을 그릴 자리 rect를 정하고 아래쪽 bottom만큼은 눈이 닿지 않게 비운다. 그리기와 마우스 위치 계산이 이 값을 함께 쓴다.</summary>
        internal void Fit(Rect rect, float bottom)
        {
            _rect = rect;
            _center = rect.center + Vector2.down * bottom * 0.5f;
            _scale = Mathf.Max(1f, Mathf.Min(rect.width, rect.height - bottom) * 0.5f / MARGIN);
        }

        /// <summary>창 위치 mouse를 눈의 반지름을 1로 본 좌표로 바꿔 반환한다. 위쪽이 양수다.</summary>
        internal Vector2 ToBoard(Vector2 mouse) => new Vector2(mouse.x - _center.x, _center.y - mouse.y) / _scale;

        /// <summary>눈 좌표 point가 놓인 화면 기준 칸을 sectors칸 가운데에서 반환한다.</summary>
        internal static int SectorAt(Vector2 point, int sectors)
        {
            float angle = Mathf.Repeat(Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg, 360f);
            return Mathf.FloorToInt(angle * sectors / 360f) % sectors;
        }

        /// <summary>그림에 쓴 텍스처와 재질을 지운다. 창이 꺼질 때 부른다.</summary>
        internal void Release()
        {
            foreach (RenderTexture icon in _icons.Values) Object.DestroyImmediate(icon);
            _icons.Clear();
            Object.DestroyImmediate(_view);
            Object.DestroyImmediate(_mesh);
            Object.DestroyImmediate(_flat);
            Object.DestroyImmediate(_light);
        }

        /// <summary>dial의 판을 정해 둔 자리에 그린다. 빛나는 고리는 ring이고 없으면 -1이며, grid가 참이면 칸을 나누는 선을 그린다. 그 위에 overlay가 더한 그림을 얹는다.</summary>
        internal void Draw(IrisDial dial, int ring, bool grid, System.Action overlay)
        {
            Vector2 half = _rect.size * 0.5f / _scale;
            int width = Mathf.Max(1, Mathf.RoundToInt(_rect.width * EditorGUIUtility.pixelsPerPoint));
            int height = Mathf.Max(1, Mathf.RoundToInt(_rect.height * EditorGUIUtility.pixelsPerPoint));
            if (_view == null || _view.width != width || _view.height != height)
            {
                Object.DestroyImmediate(_view);
                _view = NewTexture(width, height);
            }
            Vector2 middle = new Vector2(_rect.center.x - _center.x, _center.y - _rect.center.y) / _scale;
            Render(_view, middle, half, Back, true, () =>
            {
                if (grid)
                    for (int i = 0; i < dial.Stage.Layout.Sectors; i++)
                    {
                        Vector2 edge = Shapes.Polar(1f, 90f - i * dial.Step);
                        _painter.Line(edge * 0.33f, edge * 0.985f, 0.0035f, Grid);
                    }
                _painter.Draw(dial, ring);
                overlay();
            });
            Glow(_view);
            GUI.DrawTexture(_rect, _view, ScaleMode.StretchToFill, false);
        }

        /// <summary>종류 piece와 색 color, 반반 구슬의 바깥쪽 색 outer에 맞는 장치를 도구 단추에 쓸 작은 그림으로 반환한다.</summary>
        internal Texture Icon(IrisPuzzlePiece piece, IrisColor color, IrisColor outer)
        {
            if (_icons.TryGetValue((piece, color, outer), out RenderTexture icon) && icon != null && icon.IsCreated()) return icon;
            Object.DestroyImmediate(icon);
            icon = NewTexture(96, 96);
            bool goal = piece == IrisPuzzlePiece.Goal;
            Color hue = color == IrisColor.White ? new Color(1f, 0.28f, 0.26f) : IrisHue.Of(color);
            Vector2 center = Vector2.up * (goal ? IrisDial.GOAL : ICON_RADIUS);
            float reach = goal ? 0.16f : piece == IrisPuzzlePiece.Wall ? 0.125f : 0.105f;
            Render(icon, center, Vector2.one * reach, Color.clear, false,
                () => Piece(piece, color, outer, center, 0f, ICON_SPAN * (goal ? 0.56f : 0.5f), hue, Vector2.right));
            _icons[(piece, color, outer)] = icon;
            return icon;
        }

        /// <summary>놓일 장치를 반지름 radius의 화면 칸 sector에 반투명하게 그린다. color와 outer는 구슬, hue는 표적, direction은 화살표와 발사점이 빛을 보내는 방향이다.</summary>
        internal void Ghost(IrisDial dial, IrisPuzzlePiece piece, IrisColor color, IrisColor outer, float radius, float sector, Color hue, Vector2 direction)
        {
            float angle = (sector + 0.5f) * dial.Step;
            float span = dial.Step * (piece == IrisPuzzlePiece.Goal ? dial.GoalSpan : dial.HalfWidth * 2f);
            _painter.Fade(0.5f, () => Piece(piece, color, outer, Shapes.Polar(radius, 90f - angle), angle, span, hue, direction));
        }

        /// <summary>눈 가운데에 놓일 색 color와 나머지 반의 색 other의 구슬을 dial의 판에 정한 방향으로 반투명하게 그린다.</summary>
        internal void GhostCore(IrisDial dial, IrisColor color, IrisColor other) =>
            _painter.Fade(0.5f, () => _painter.Core(color, other, 90f - dial.Stage.CoreSector * dial.Step));

        /// <summary>고른 가운데 구슬에 흰 테두리를 두른다.</summary>
        internal void SelectCore() => _painter.Ring(Vector2.zero, _painter.CoreRadius + 0.026f, 0.008f, 0f, 360f, Mark);

        /// <summary>눈 좌표 point가 가운데 구슬을 놓는 자리인지 반환한다.</summary>
        internal bool OnCore(Vector2 point) => point.magnitude < _painter.CoreRadius * 1.5f;

        /// <summary>놓을 수 없는 화면 칸 sector를 반지름 radius에서 빨갛게 칠한다.</summary>
        internal void Refuse(IrisDial dial, float radius, float sector) =>
            _painter.RoundedArc(radius, sector * dial.Step, dial.Step, 0.13f, Refused);

        /// <summary>반지름 radius의 화면 칸 sector에 있는 고른 장치에 흰 테두리를 두른다. 벽과 표적은 위아래 선, 나머지는 원이다.</summary>
        internal void Select(IrisDial dial, IrisPuzzlePiece piece, float radius, float sector)
        {
            const float LINE = 0.008f;
            float angle = (sector + 0.5f) * dial.Step;
            if (piece != IrisPuzzlePiece.Wall && piece != IrisPuzzlePiece.Goal)
            {
                _painter.Ring(Shapes.Polar(radius, 90f - angle), 0.09f, LINE, 0f, 360f, Mark);
                return;
            }
            bool goal = piece == IrisPuzzlePiece.Goal;
            float reach = goal ? 0.048f : 0.038f;
            float span = dial.Step * (goal ? dial.GoalSpan : dial.HalfWidth * 2f);
            _painter.Arc(radius - reach, angle - span / 2f, span, LINE, Mark);
            _painter.Arc(radius + reach, angle - span / 2f, span, LINE, Mark);
        }

        /// <summary>종류 piece의 장치 하나를 center에 그린다. outer는 반반 구슬의 바깥쪽 색, angle과 span은 벽과 표적의 각도와 길이다.</summary>
        private void Piece(IrisPuzzlePiece piece, IrisColor color, IrisColor outer, Vector2 center, float angle, float span, Color hue, Vector2 direction)
        {
            switch (piece)
            {
                case IrisPuzzlePiece.Wall: _painter.Wall(center.magnitude, angle, span); break;
                case IrisPuzzlePiece.Goal: _painter.Goal(angle, span, hue); break;
                case IrisPuzzlePiece.Emitter: _painter.Emitter(center, false, Vector2.Dot(center, direction) > 0f); break;
                case IrisPuzzlePiece.Deflector: _painter.Deflector(center, direction); break;
                case IrisPuzzlePiece.Lens: _painter.Marble(center, color, outer); break;
            }
        }

        /// <summary>눈 좌표 center를 가운데로 절반 크기 half만큼을 target에 그린다. iris가 참이면 홍채를 먼저 깔고 paint가 더한 그림을 얹는다.</summary>
        private void Render(RenderTexture target, Vector2 center, Vector2 half, Color back, bool iris, System.Action paint)
        {
            if (_mesh == null) _mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            if (_flat == null)
            {
                _flat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
                _flat.SetInt("_Cull", 0);
                _flat.SetInt("_ZWrite", 0);
                _flat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
                // 투명한 바탕의 아이콘이 가장자리에서 어두워지지 않게 투명도는 따로 쌓는다.
                _flat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _flat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            GL.PushMatrix();
            GL.Clear(true, true, back.linear);
            GL.LoadProjectionMatrix(Matrix4x4.Ortho(center.x - half.x, center.x + half.x, center.y - half.y, center.y + half.y, -1f, 1f));
            GL.modelview = Matrix4x4.identity;
            if (iris)
            {
                Paint(() => _painter.Disc(Vector2.zero, 1f, Lens));
                DrawIris();
            }
            Paint(paint);
            GL.PopMatrix();
            RenderTexture.active = before;
        }

        /// <summary>paint가 더한 그림을 메시로 만들어 지금 그리는 곳에 올린다.</summary>
        private void Paint(System.Action paint)
        {
            using (var mesh = new VertexHelper())
            {
                _painter.Begin(mesh, 1f, 0f);
                paint();
                mesh.FillMesh(_mesh);
            }
            // 게임의 캔버스처럼 색을 선형으로 바꿔 섞어야 밝기와 번짐이 같다.
            _mesh.GetColors(_colors);
            for (int i = 0; i < _colors.Count; i++) _colors[i] = _colors[i].linear;
            _mesh.SetColors(_colors);
            _flat.SetPass(0);
            Graphics.DrawMeshNow(_mesh, Matrix4x4.identity);
        }

        /// <summary>게임이 쓰는 홍채 재질을 반지름 1의 자리에 그린다.</summary>
        private static void DrawIris()
        {
            var iris = AssetDatabase.LoadAssetAtPath<Material>(IRIS_PATH);
            if (iris == null || !iris.SetPass(0)) return;
            Quad(IrisTint.linear, -1f, 1f);
        }

        /// <summary>target의 밝은 자리를 흐리게 줄여 다시 더해 빛이 은은하게 번지게 한다.</summary>
        private void Glow(RenderTexture target)
        {
            if (_light == null) _light = new Material(Shader.Find("Mobile/Particles/Additive")) { hideFlags = HideFlags.HideAndDontSave };
            RenderTexture before = RenderTexture.active;
            RenderTexture source = target;
            var steps = new RenderTexture[4];
            for (int i = 0; i < steps.Length; i++)
            {
                steps[i] = RenderTexture.GetTemporary(Mathf.Max(1, source.width / 2), Mathf.Max(1, source.height / 2), 0, target.descriptor.graphicsFormat);
                steps[i].filterMode = FilterMode.Bilinear;
                Graphics.Blit(source, steps[i]);
                source = steps[i];
            }
            RenderTexture.active = target;
            GL.PushMatrix();
            GL.LoadProjectionMatrix(Matrix4x4.Ortho(-1f, 1f, -1f, 1f, -1f, 1f));
            GL.modelview = Matrix4x4.identity;
            for (int i = 1; i < steps.Length; i++)
            {
                _light.mainTexture = steps[i];
                _light.SetPass(0);
                Quad(new Color(1f, 1f, 1f, GLOW / i), -1f, 1f);
            }
            GL.PopMatrix();
            RenderTexture.active = before;
            foreach (RenderTexture step in steps) RenderTexture.ReleaseTemporary(step);
        }

        /// <summary>low부터 high까지의 정사각형을 color로 그린다. 텍스처는 전체를 편다.</summary>
        private static void Quad(Color color, float low, float high)
        {
            GL.Begin(GL.QUADS);
            GL.Color(color);
            GL.TexCoord2(0f, 0f);
            GL.Vertex3(low, low, 0f);
            GL.TexCoord2(0f, 1f);
            GL.Vertex3(low, high, 0f);
            GL.TexCoord2(1f, 1f);
            GL.Vertex3(high, high, 0f);
            GL.TexCoord2(1f, 0f);
            GL.Vertex3(high, low, 0f);
            GL.End();
        }

        /// <summary>가장자리가 부드러운 width x height 크기의 그림판을 만들어 반환한다.</summary>
        private static RenderTexture NewTexture(int width, int height) =>
            new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = SAMPLES, hideFlags = HideFlags.HideAndDontSave };
    }
}

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>책상 물체의 투영 결과를 클릭 판정, 반사광과 행동 안내에 함께 사용한다.</summary>
    public sealed class DeskHint : MaskableGraphic
    {
        [Header("3D 외형과 반사광")]
        [SerializeField] private Shader _shader;
        private float _glintStrength;
        private float _glintWidth;
        private Color _glintColor;
        private float _width;
        private Color _tint;
        private readonly DeskSilhouette _shape = new();
        private Material _effect;
        private Camera _viewer;
        private MeshFilter[] _parts;
        private int _count;

        [Header("행동 안내")]
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Color _backing = new Color(.035f, .075f, .08f, .94f);
        [SerializeField, Min(0)] private float _gap = 14f;
        private LocalizedString _action;
        private string _locale;
        private Rect _plate;

        protected override void OnDestroy()
        {
            _shape.Release();
            if (_effect) Destroy(_effect);
            base.OnDestroy();
        }

        /// <summary>viewer에서 보이는 parts를 투영한다. close가 참이면 첫 렌즈만 사용하고 point가 내부인지 반환한다.</summary>
        internal bool Hit(Camera viewer, Vector2 point, MeshFilter[] parts, bool close = false)
        {
            _viewer = viewer;
            _parts = parts;
            _count = close ? 1 : parts.Length;
            _shape.Project(viewer, parts, _count);
            return _shape.Contains(point);
        }

        /// <summary>안내와 문구를 함께 숨기고 다음 표시에서 문구를 갱신하게 한다.</summary>
        internal void Hide()
        {
            enabled = false;
            _label.enabled = false;
            _action = null;
        }

        /// <summary>반사광 강도와 폭, 색상 및 외곽선 두께와 색상, 불투명도 배율을 받아 이번 프레임의 강조 설정을 저장한다.</summary>
        internal void SetStyle(float strength, float glintWidth, Color glintColor, float width, Color tint, float opacity)
        {
            _glintStrength = strength;
            _glintWidth = glintWidth;
            _glintColor = glintColor;
            _width = width;
            _tint = tint;
            _tint.a *= opacity;
        }

        /// <summary>행동 action과 반사광 진행률 sweep으로 메시를 강조하고 projection에 맞춰 안내 또는 대체 문구 fallback을 표시한다.</summary>
        internal void Show(LocalizedString action, string fallback, float sweep, DeskProjection projection)
        {
            Rect uv = _shape.Bounds;
            if (!_shape.Mask || (action == null && (_glintStrength <= 0f || sweep >= 1f)) || !uv.Overlaps(new Rect(0, 0, 1, 1)))
            {
                Hide();
                return;
            }
            if (!_effect)
            {
                if (!_shader) _shader = Shader.Find("Investigation/DeskHint");
                if (!_shader) return;
                _effect = new Material(_shader);
            }
            enabled = action != null;
            Rect area = rectTransform.rect;
            Rect bounds = Rect.MinMaxRect(Mathf.Max(0, uv.xMin), Mathf.Max(0, uv.yMin),
                Mathf.Min(1, uv.xMax), Mathf.Min(1, uv.yMax));
            float stripe = Mathf.Max(.005f, bounds.width * .13f);
            float width = action == null ? 2f : _width;
            _effect.SetVector("_Edge", new Vector4(width / area.width, width / area.height, stripe * _glintWidth, _glintStrength));
            _effect.SetFloat("_Sweep", action != null ? -2f : Mathf.Lerp(bounds.xMin - bounds.yMax * .28f - stripe,
                bounds.xMax - bounds.yMin * .28f + stripe, sweep));
            _effect.mainTexture = _shape.Mask;
            _effect.SetColor("_GlintColor", _glintColor);
            _effect.SetColor("_Tint", _tint);
            if (action == null || _width > 0f) DrawParts();
            _label.enabled = action != null;
            if (action != null)
            {
                if (_action != action || _locale != Loc.Current)
                {
                    _locale = Loc.Current;
                    var table = LocalizationSettings.StringDatabase.GetTable(action.TableReference);
                    string text = table?.GetEntryFromReference(action.TableEntryReference)?.Value;
                    _label.text = string.IsNullOrWhiteSpace(text) ? fallback : text;
                }
                bounds = projection.DisplayBounds(bounds);
                Vector2 half = new Vector2(_label.preferredWidth * .5f + 18f, _label.rectTransform.rect.height * .5f);
                float x = Mathf.Clamp(area.xMin + area.width * bounds.center.x, area.xMin + half.x + _gap, area.xMax - half.x - _gap);
                float y = area.yMin + area.height * bounds.yMin - half.y - _gap;
                if (y - half.y < area.yMin) y = Mathf.Min(area.yMin + area.height * bounds.yMax + half.y + _gap, area.yMax - half.y - _gap);
                Vector2 center = new Vector2(x, y);
                _label.rectTransform.anchoredPosition = center;
                _plate = new Rect(center - half, half * 2f);
            }
            _action = action;
            SetVerticesDirty();
        }

        /// <summary>현재 카메라와 부품별 월드 행렬을 사용해 후처리 전에 실제 메시 표면에 강조 재질을 그린다.</summary>
        private void DrawParts()
        {
            var settings = new RenderParams(_effect) { camera = _viewer };
            for (int i = 0; i < _count; i++)
            {
                MeshFilter part = _parts[i];
                settings.layer = part.gameObject.layer;
                settings.worldBounds = part.GetComponent<MeshRenderer>().bounds;
                Mesh mesh = part.sharedMesh;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    Graphics.RenderMesh(settings, mesh, sub, part.transform.localToWorldMatrix);
            }
        }

        /// <summary>화면 캔버스의 mesh에 행동 문구 배경만 그린다.</summary>
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_action == null) return;
            mesh.AddVert(_plate.min, _backing, Vector2.zero);
            mesh.AddVert(new Vector2(_plate.xMin, _plate.yMax), _backing, Vector2.zero);
            mesh.AddVert(_plate.max, _backing, Vector2.zero);
            mesh.AddVert(new Vector2(_plate.xMax, _plate.yMin), _backing, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }
    }
}

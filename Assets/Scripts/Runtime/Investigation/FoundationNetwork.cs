using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>인물 단추의 경계와 지정한 경유점을 잇는 조직 내 보고선과 부서 간 인계선을 그린다.</summary>
    [AddComponentMenu("EyeMaze/Foundation Network")]
    public sealed class FoundationNetwork : BaseMeshEffect
    {
        [Serializable]
        private sealed class Link
        {
            [SerializeField] private RectTransform _from;
            [SerializeField] private RectTransform _to;
            [SerializeField] private bool _handover;
            [SerializeField] private Vector2[] _via;

            internal RectTransform From => _from;
            internal RectTransform To => _to;
            internal bool Handover => _handover;
            internal Vector2[] Via => _via;
        }

        [Header("업무 관계")]
        [SerializeField] private Link[] _links = Array.Empty<Link>();
        [SerializeField] private Color _reportColor = new Color32(44, 65, 104, 255);
        [SerializeField] private Color _handoverColor = new Color32(177, 57, 35, 255);
        [SerializeField, Min(1f)] private float _lineWidth = 1.5f;
        [SerializeField, Min(2f)] private float _arrowSize = 6f;
        private RectTransform _focus;

        /// <summary>인물 단추 focus를 지나는 선을 강조하며 대상이 없으면 전체 관계를 표시한다.</summary>
        internal void Focus(RectTransform focus)
        {
            if (_focus == focus) return;
            _focus = focus;
            graphic.SetVerticesDirty();
        }

        /// <summary>기존 이미지의 mesh를 연결선과 화살표로 교체해 인물 아래에 그린다.</summary>
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            mesh.Clear();
            foreach (Link link in _links)
            {
                if (link.From == null || link.To == null) continue;
                bool active = _focus != null && (link.From == _focus || link.To == _focus);
                Color color = link.Handover ? _handoverColor : _reportColor;
                color.a *= active ? 1f : _focus == null ? .78f : .19f;
                float width = active ? _lineWidth * 1.8f : _lineWidth;
                Rect from = BoundsOf(link.From);
                Rect to = BoundsOf(link.To);
                Vector2 point = from.center;
                foreach (Vector2 corner in link.Via)
                {
                    Vector2 bend = graphic.rectTransform.rect.min + new Vector2(corner.x, graphic.rectTransform.rect.height - corner.y);
                    Segment(mesh, point, bend, color, width);
                    point = bend;
                }
                Vector2 delta = to.center - point;
                if (delta.sqrMagnitude < .01f) continue;
                Vector2 direction = delta.normalized;
                float distance = Mathf.Min(to.width / Mathf.Max(.001f, Mathf.Abs(direction.x)),
                    to.height / Mathf.Max(.001f, Mathf.Abs(direction.y))) * .5f;
                Vector2 tip = to.center - direction * distance;
                Vector2 tail = tip - direction * _arrowSize;
                Segment(mesh, point, tail, color, width);
                Vector2 wing = new Vector2(-direction.y, direction.x) * (_arrowSize * .62f);
                int start = mesh.currentVertCount;
                mesh.AddVert(tip, color, Vector2.zero);
                mesh.AddVert(tail - wing, color, Vector2.zero);
                mesh.AddVert(tail + wing, color, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
            }
        }

        /// <summary>인물 단추 node의 두 모서리를 선을 그리는 이미지의 좌표로 변환한 사각형을 반환한다.</summary>
        private Rect BoundsOf(RectTransform node)
        {
            RectTransform map = graphic.rectTransform;
            Vector2 min = map.InverseTransformPoint(node.TransformPoint(node.rect.min));
            Vector2 max = map.InverseTransformPoint(node.TransformPoint(node.rect.max));
            return new Rect(min, max - min);
        }

        /// <summary>두 점 a, b를 잇는 폭 width, 색 color의 선분을 mesh에 더한다.</summary>
        private static void Segment(VertexHelper mesh, Vector2 a, Vector2 b, Color color, float width)
        {
            Vector2 axis = b - a;
            Vector2 side = new Vector2(-axis.y, axis.x).normalized * (width * .5f);
            int start = mesh.currentVertCount;
            mesh.AddVert(a - side, color, Vector2.zero);
            mesh.AddVert(a + side, color, Vector2.zero);
            mesh.AddVert(b + side, color, Vector2.zero);
            mesh.AddVert(b - side, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}

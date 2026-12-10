using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 날아가는 빛이 남기는 꼬리. 넘겨받은 점들을 이어 앞쪽은 굵고 진하게, 뒤쪽은 가늘고 옅게 그린다.
    /// 점은 이 그림의 RectTransform 안 좌표이고, 그림의 색이 꼬리의 색이다.
    /// </summary>
    public class LightTrailGraphic : MaskableGraphic
    {
        [Tooltip("앞쪽 끝의 굵기에 곱하는 배율. 굵기는 날아가는 빛의 크기로 넘겨받는다")]
        [SerializeField, Min(0f)] private float _thickness = 0.8f;

        private readonly List<Vector2> _points = new List<Vector2>();
        private readonly List<float> _fades = new List<float>();
        private float _width;

        /// <summary>
        /// 꼬리의 점들을 바꾼다. fades는 점마다 옅어진 정도(0이면 앞쪽 끝처럼 진함, 1이면 사라짐)다.
        /// points, fades, width(앞쪽 끝의 기준 굵기, 캔버스 단위)를 사용하며, 그릴 점과 굵기를 바꾸고 다시 그리게 한다.
        /// </summary>
        public void SetPoints(IReadOnlyList<Vector2> points, IReadOnlyList<float> fades, float width)
        {
            _points.Clear();
            _fades.Clear();
            for (int i = 0; i < points.Count; i++)
            {
                _points.Add(points[i]);
                _fades.Add(fades[i]);
            }
            _width = width;
            SetVerticesDirty();
        }

        /// <summary>
        /// 점들을 이어 굵기와 진하기가 줄어드는 띠를 만든다.
        /// vh, 넘겨받은 점과 옅어진 정도, 굵기, 색을 사용하며, vh에 꼭짓점과 삼각형을 채운다.
        /// </summary>
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_points.Count < 2) return;
            for (int i = 0; i < _points.Count; i++)
            {
                Vector2 prev = _points[Mathf.Max(0, i - 1)];
                Vector2 next = _points[Mathf.Min(_points.Count - 1, i + 1)];
                Vector2 dir = next - prev;
                Vector2 normal = dir.sqrMagnitude > 0.0001f ? new Vector2(-dir.y, dir.x).normalized : Vector2.up;
                float keep = 1f - Mathf.Clamp01(_fades[i]);
                float half = _width * _thickness * keep * 0.5f;
                Color32 c = color;
                c.a = (byte)(c.a * keep * keep);
                vh.AddVert(_points[i] + normal * half, c, Vector4.zero);
                vh.AddVert(_points[i] - normal * half, c, Vector4.zero);
                if (i == 0) continue;
                int v = i * 2;
                vh.AddTriangle(v - 2, v - 1, v);
                vh.AddTriangle(v - 1, v + 1, v);
            }
        }
    }
}

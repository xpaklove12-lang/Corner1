using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 동공 둘레로 번지는 빛의 모양. 가운데에서 바깥으로 부드럽게 옅어지는 원을 그린다.
    /// </summary>
    [Serializable]
    public class IrisStrokeHalo
    {
        private const int CIRCLE_SEGMENTS = 72;
        private const int RINGS = 10;

        [SerializeField] private Color _color = new Color(0.86f, 0.93f, 1f, 1f);
        [Tooltip("점을 하나도 얻지 않았을 때와 모두 얻었을 때 동공 가장자리에서의 세기")]
        [SerializeField] private Vector2 _strength = new Vector2(0.05f, 0.15f);
        [Tooltip("점을 하나도 얻지 않았을 때와 모두 얻었을 때 빛이 닿는 반지름 (동공 반지름에 대한 배율)")]
        [SerializeField] private Vector2 _reach = new Vector2(1.35f, 2f);

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();

        /// <summary>
        /// 빛의 모양을 mesh에 담는다.
        /// 동공 반지름 radius, 점을 얻은 정도 charge(0~1), 두근거리는 세기 beat, 전체가 보이는 정도 amount(0~1)를 사용하며, mesh의 모양과 색을 바꾼다.
        /// </summary>
        public void Draw(Mesh mesh, float radius, float charge, float beat, float amount)
        {
            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();
            float outer = radius * (Mathf.Lerp(_reach.x, _reach.y, charge) + 0.3f * beat);
            float strength = Mathf.Min(1f, Mathf.Lerp(_strength.x, _strength.y, charge) * (1f + beat) + 0.06f * beat) * amount;
            for (int ring = 0; ring <= RINGS; ring++)
            {
                float u = ring / (float)RINGS;
                Color color = _color.linear;
                color.a *= strength * (1f - u) * (1f - u);
                for (int i = 0; i <= CIRCLE_SEGMENTS; i++)
                {
                    _vertices.Add(Shapes.Polar(Mathf.Lerp(radius, outer, u), 360f * i / CIRCLE_SEGMENTS));
                    _colors.Add(color);
                    if (ring == 0 || i == 0) continue;
                    int at = _vertices.Count - 1;
                    int under = at - CIRCLE_SEGMENTS - 1;
                    AddTriangle(under - 1, at - 1, at);
                    AddTriangle(under - 1, at, under);
                }
            }
            mesh.Clear();
            mesh.SetVertices(_vertices);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_triangles, 0);
        }

        /// <summary>
        /// 세 꼭짓점으로 삼각형을 채운다.
        /// 꼭짓점 번호 a, b, c를 사용하며, _triangles에 더한다.
        /// </summary>
        private void AddTriangle(int a, int b, int c)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
        }
    }
}

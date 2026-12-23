using System;
using System.Collections.Generic;

using UnityEngine;

using Object = UnityEngine.Object;

namespace EyeMaze
{
    /// <summary>
    /// 완성된 선 둘레로 번지는 빛. 선에서 멀어질수록 부드럽게 옅어지고, 막 지나간 자리일수록 밝다.
    /// 매 프레임 Begin을 부르고 빛나는 길을 Add로 더한 뒤 End를 부른다.
    /// </summary>
    [Serializable]
    public class IrisStrokeGlow
    {
        private const int BANDS = 8;
        private const int ROUND_SEGMENTS = 24;

        [Tooltip("겹쳐도 진해지지 않는 빛 재질 (StrokeGlow)")]
        [SerializeField] private Material _material;
        [Tooltip("번지는 빛의 색")]
        [SerializeField] private Color _color = new Color(1f, 0.85f, 0.58f, 1f);
        [Tooltip("선의 가운데에서 빛이 닿는 거리")]
        [SerializeField, Min(0.01f)] private float _reach = 0.36f;
        [Tooltip("식은 자리와 막 지나간 자리의 세기")]
        [SerializeField] private Vector2 _strength = new Vector2(0.35f, 0.75f);

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();
        private Mesh _mesh;

        /// <summary>
        /// 빛을 그릴 오브젝트를 만든다. 이미 만들었으면 그대로 쓴다.
        /// 부모 parent와 Sorting Order인 order를 사용하며, _mesh를 정한다.
        /// </summary>
        public void Prepare(Transform parent, int order)
        {
            if (_mesh != null) return;
            var go = new GameObject("선의 빛");
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            _mesh = new Mesh { name = "선의 빛" };
            _mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.sortingOrder = order;
        }

        /// <summary>
        /// 이번 프레임의 빛을 새로 모으기 시작한다.
        /// 입력값은 없으며, 모아 둔 모양을 비운다.
        /// </summary>
        public void Begin()
        {
            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();
        }

        /// <summary>
        /// 선 하나를 따라 번지는 빛을 더한다.
        /// 선의 점 line과 시작과 끝의 뜨거운 정도 fromHeat, toHeat(0~1)를 사용하며, 모양을 더한다.
        /// </summary>
        public void Add(LineRenderer line, float fromHeat, float toHeat)
        {
            int last = line.positionCount - 1;
            for (int i = 0; i <= last; i++)
            {
                // 앞뒤 점을 잇는 방향에 맞춰 띠의 옆을 정해야 둥근 길의 바깥쪽이 벌어지지 않는다.
                Vector3 along = (line.GetPosition(Mathf.Min(i + 1, last)) - line.GetPosition(Mathf.Max(i - 1, 0))).normalized;
                AddSection(line.GetPosition(i), new Vector3(-along.y, along.x, 0f) * _reach, Mathf.Lerp(fromHeat, toHeat, (float)i / last), i > 0);
            }
            AddRound(line.GetPosition(0), fromHeat);
            AddRound(line.GetPosition(last), toHeat);
        }

        /// <summary>
        /// 모은 빛을 그림에 넣는다.
        /// 모아 둔 모양을 사용하며, _mesh를 바꾼다.
        /// </summary>
        public void End()
        {
            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
        }

        /// <summary>
        /// 빛을 비운다. 그림이 깨질 때 부른다.
        /// 입력값은 없으며, _mesh를 비운다.
        /// </summary>
        public void Clear() => _mesh.Clear();

        /// <summary>
        /// 빛을 그리던 모양을 지운다. 씬을 떠날 때 부른다.
        /// 입력값은 없으며, _mesh를 없앤다.
        /// </summary>
        public void Release() => Object.Destroy(_mesh);

        /// <summary>
        /// 선을 가로지르는 줄 하나를 더하고 바로 앞 줄과 잇는다. 양옆으로 갈수록 옅다.
        /// 자리 center, 빛이 닿는 옆 방향 side, 뜨거운 정도 heat, 앞 줄과 이을지 isJoined를 사용하며, 모양을 더한다.
        /// </summary>
        private void AddSection(Vector3 center, Vector3 side, float heat, bool isJoined)
        {
            int width = 2 * BANDS + 1;
            for (int band = -BANDS; band <= BANDS; band++)
            {
                float u = band / (float)BANDS;
                AddVertex(center + side * u, Mathf.Abs(u), heat);
                if (!isJoined || band == -BANDS) continue;
                int at = _vertices.Count - 1;
                AddTriangles(at - 1, at, at - width - 1, at - width);
            }
        }

        /// <summary>
        /// 길이 시작하거나 꺾이는 자리를 둥글게 채우는 빛을 더한다.
        /// 자리 center와 뜨거운 정도 heat를 사용하며, 모양을 더한다.
        /// </summary>
        private void AddRound(Vector3 center, float heat)
        {
            for (int i = 0; i <= ROUND_SEGMENTS; i++)
            {
                Vector3 direction = Shapes.Polar(_reach, 360f * i / ROUND_SEGMENTS);
                for (int band = 0; band <= BANDS; band++)
                {
                    float u = band / (float)BANDS;
                    AddVertex(center + direction * u, u, heat);
                    if (i == 0 || band == 0) continue;
                    int at = _vertices.Count - 1;
                    AddTriangles(at - 1, at, at - BANDS - 2, at - BANDS - 1);
                }
            }
        }

        /// <summary>
        /// 꼭짓점 하나를 더한다. 선에서 멀수록 옅고, 뜨거울수록 밝다.
        /// 자리 position, 선에서 떨어진 정도 distance(0~1), 뜨거운 정도 heat를 사용하며, 꼭짓점과 색을 더한다.
        /// </summary>
        private void AddVertex(Vector3 position, float distance, float heat)
        {
            Color color = _color.linear;
            float fade = 1f - distance;
            color.a = _color.a * Mathf.Lerp(_strength.x, _strength.y, heat) * fade * fade * fade;
            _vertices.Add(position);
            _colors.Add(color);
        }

        /// <summary>
        /// 마주 보는 두 변으로 사각형을 채운다.
        /// 한 변의 꼭짓점 a, b와 다른 변의 c, d를 사용하며, 삼각형 두 개를 더한다.
        /// </summary>
        private void AddTriangles(int a, int b, int c, int d)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
            _triangles.Add(c);
            _triangles.Add(b);
            _triangles.Add(d);
        }
    }
}

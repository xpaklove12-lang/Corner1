using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 그림 눈의 위 속눈썹. 위 눈꺼풀 가장자리에 뿌리를 두고 함께 내려오며,
    /// 눈이 감길수록 앞으로 누웠다가 다 감기면 감은 선 아래로 늘어진다.
    /// Play 중에 세로 띠 메시를 한 번 만들고, 눈꺼풀이 움직일 때 정점만 옮긴다.
    /// </summary>
    public class EyeLashLayer : MonoBehaviour
    {
        private static readonly Color MESH_COLOR = Color.white;

        [Header("연결")]
        [SerializeField] private EyeVisual _eye;
        [Tooltip("속눈썹 그림 재질")]
        [SerializeField] private Material _material;

        [Header("자리")]
        [Tooltip("뜬 눈에서 속눈썹 그림이 놓이는 사각형. 눈 로컬 단위이고 x·y는 왼쪽 아래 모서리다")]
        [SerializeField] private Rect _rect = new Rect(-5f, 0f, 10f, 4f);
        [Tooltip("그리는 순서. 눈꺼풀 덮개보다 위여야 감긴 눈 아래로 늘어진 가닥이 보인다")]
        [SerializeField] private int _sortingOrder = 22;

        [Header("움직임")]
        [Tooltip("다 감겼을 때 감은 선 아래로 늘어진 길이. 뜬 눈의 길이에 곱한다")]
        [SerializeField, Range(0f, 1f)] private float _hangLength = 0.7f;

        [NonSerialized] private Mesh _mesh;
        [NonSerialized] private Vector3[] _vertices;
        [NonSerialized] private float[] _columnX;
        [NonSerialized] private int _drawnCount = -1;

        void Start()
        {
            CreateMesh();
        }

        void LateUpdate()
        {
            // 덮개가 다시 그려졌을 때 그 덮개가 쓴 값으로 맞춘다. 닫힘 값을 직접 읽으면 덮개를 그린 뒤 바뀐 값에 한 프레임 앞서 나간다.
            int count = _eye.LidDrawCount;
            if (count == _drawnCount) return;
            _drawnCount = count;
            Deform(_eye.CoverClosed, _eye.CoverUpperRatio);
        }

        /// <summary>
        /// 속눈썹 그림을 세로 띠로 나눈 메시와 그릴 오브젝트를 만든다.
        /// _rect, _material, _sortingOrder와 눈꺼풀 덮개의 열 자리를 사용하며, _mesh·_vertices·_columnX를 채운다.
        /// </summary>
        private void CreateMesh()
        {
            // 덮개와 같은 열 자리에 정점을 두어야 뿌리가 덮개 가장자리 위에 그대로 놓인다.
            float width = _eye.ScleraWidth;
            int lidColumns = _eye.LidColumns;
            var xs = new List<float> { _rect.xMin };
            for (int i = 0; i < lidColumns; i++)
            {
                float x = -width * 0.5f + width * i / (lidColumns - 1f);
                if (x > _rect.xMin && x < _rect.xMax) xs.Add(x);
            }
            xs.Add(_rect.xMax);
            _columnX = xs.ToArray();

            int count = _columnX.Length;
            _vertices = new Vector3[count * 2];
            var uvs = new Vector2[count * 2];
            var colors = new Color[count * 2];
            var triangles = new int[(count - 1) * 6];
            for (int i = 0; i < count; i++)
            {
                float u = (_columnX[i] - _rect.xMin) / _rect.width;
                _vertices[i * 2] = new Vector3(_columnX[i], _rect.yMin, 0f);
                _vertices[i * 2 + 1] = new Vector3(_columnX[i], _rect.yMax, 0f);
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
                colors[i * 2] = MESH_COLOR;
                colors[i * 2 + 1] = MESH_COLOR;
                if (i == count - 1) continue;
                int n = i * 6;
                int v = i * 2;
                triangles[n] = v;
                triangles[n + 1] = v + 1;
                triangles[n + 2] = v + 3;
                triangles[n + 3] = v;
                triangles[n + 4] = v + 3;
                triangles[n + 5] = v + 2;
            }

            _mesh = new Mesh { name = "위 속눈썹", vertices = _vertices, uv = uvs, colors = colors, triangles = triangles };
            var lashes = new GameObject("위 속눈썹");
            lashes.transform.SetParent(_eye.transform, false);
            lashes.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var meshRenderer = lashes.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.sortingOrder = _sortingOrder;
        }

        /// <summary>
        /// 눈꺼풀 닫힘에 맞춰 속눈썹 정점을 옮긴다. 뿌리는 지금 위 눈꺼풀 높이에 두고, 가닥은 뿌리를 기준으로 세로 배율을 준다.
        /// closed(0~1), ratio(위 눈꺼풀 높이 배율), _hangLength, _rect를 사용하며, _mesh의 정점을 바꾼다.
        /// </summary>
        private void Deform(float closed, float ratio)
        {
            // 뜬 눈에서 1, 다 감기면 -_hangLength가 되어 가닥이 앞으로 누웠다가 아래로 늘어진다.
            float lean = 1f - (1f + _hangLength) * closed;
            float width = _eye.ScleraWidth;
            for (int i = 0; i < _columnX.Length; i++)
            {
                float t = (_columnX[i] + width * 0.5f) / width;
                float openHeight = _eye.OpenUpperLidHeight(t);
                float root = openHeight * ratio;
                _vertices[i * 2].y = root + lean * (_rect.yMin - openHeight);
                _vertices[i * 2 + 1].y = root + lean * (_rect.yMax - openHeight);
            }
            _mesh.vertices = _vertices;
            _mesh.RecalculateBounds();
        }
    }
}

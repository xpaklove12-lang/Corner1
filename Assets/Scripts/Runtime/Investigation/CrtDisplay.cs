using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>모니터 원본 메시의 유리 삼각형에 단말 화면을 출력하고 양쪽 좌표를 변환한다.</summary>
    public sealed class CrtDisplay : MonoBehaviour
    {
        [Header("모니터 유리")]
        [SerializeField] private MeshFilter _monitor;
        [SerializeField] private MeshRenderer _housing;
        [SerializeField] private Shader _displayShader;
        [SerializeField] private Rect _glassAtlas;
        private Mesh _original;
        private Mesh _mesh;
        private Material _material;
        private Vector3[] _vertices;
        private Vector2[] _uv;
        private List<int> _glass = new List<int>();

        [Header("바탕 화면 출력")]
        [SerializeField] private Camera _viewer;
        [SerializeField] private Camera _capture;
        [SerializeField, Range(1, 8)] private int _pixelsPerUnit = 5;
        private RenderTexture _texture;

        void Awake()
        {
            Rect rect = ((RectTransform)transform).rect;
            _texture = new RenderTexture(Mathf.RoundToInt(rect.width * _pixelsPerUnit),
                Mathf.RoundToInt(rect.height * _pixelsPerUnit), 24)
            {
                name = "CRT Desktop",
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = true,
                autoGenerateMips = true,
                filterMode = FilterMode.Trilinear
            };
            _material = new Material(_displayShader) { mainTexture = _texture };
            BindGlass();
            _capture.targetTexture = _texture;
            _capture.enabled = true;
        }

        /// <summary>모델에서 지정한 아틀라스 안의 유리 면만 분리해 출력 재질을 연결하고 입력용 정점과 UV를 보관한다.</summary>
        private void BindGlass()
        {
            _original = _monitor.sharedMesh;
            _mesh = Instantiate(_original);
            _vertices = _mesh.vertices;
            _uv = _mesh.uv;
            int[] indices = _mesh.triangles;
            List<int> body = new List<int>(indices.Length);
            for (int i = 0; i < indices.Length; i += 3)
            {
                bool glass = _glassAtlas.Contains(_uv[indices[i]]) &&
                    _glassAtlas.Contains(_uv[indices[i + 1]]) && _glassAtlas.Contains(_uv[indices[i + 2]]);
                List<int> part = glass ? _glass : body;
                part.Add(indices[i]);
                part.Add(indices[i + 1]);
                part.Add(indices[i + 2]);
            }

            // 원본 아틀라스에서는 유리의 위쪽이 U축의 작은 값에 있다.
            Vector2 min = _uv[_glass[0]];
            Vector2 max = min;
            foreach (int index in _glass)
            {
                min = Vector2.Min(min, _uv[index]);
                max = Vector2.Max(max, _uv[index]);
            }
            Rect bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            foreach (int index in new HashSet<int>(_glass))
            {
                Vector2 point = Rect.PointToNormalized(bounds, _uv[index]);
                _uv[index] = new Vector2(point.y, 1f - point.x);
            }
            _mesh.uv = _uv;
            _mesh.subMeshCount = 2;
            _mesh.SetTriangles(body, 0);
            _mesh.SetTriangles(_glass, 1);
            _monitor.sharedMesh = _mesh;
            _housing.sharedMaterials = new[] { _housing.sharedMaterial, _material };
        }

        /// <summary>수사관 화면의 위치 screen에서 유리와 만나는 점을 찾아 단말 픽셀 pixel과 적중 여부를 반환한다.</summary>
        internal bool TryPixel(Vector2 screen, out Vector2 pixel)
        {
            Ray ray = _viewer.ScreenPointToRay(screen);
            Matrix4x4 local = _monitor.transform.worldToLocalMatrix;
            Vector3 origin = local.MultiplyPoint3x4(ray.origin);
            Vector3 direction = local.MultiplyVector(ray.direction);
            for (int i = 0; i < _glass.Count; i += 3)
            {
                int a = _glass[i];
                int b = _glass[i + 1];
                int c = _glass[i + 2];
                Vector3 normal = Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]);
                float divisor = Vector3.Dot(normal, direction);
                if (divisor >= 0f) continue;
                float distance = Vector3.Dot(normal, _vertices[a] - origin) / divisor;
                if (distance < 0f) continue;
                Vector3 hit = origin + direction * distance;
                if (!Weights(hit, _vertices[a], _vertices[b], _vertices[c], out Vector3 w)) continue;
                Vector2 uv = _uv[a] * w.x + _uv[b] * w.y + _uv[c] * w.z;
                pixel = _capture.ViewportToScreenPoint(uv);
                return true;
            }
            pixel = default;
            return false;
        }

        /// <summary>단말의 월드 위치 point를 유리 위에 투영해 수사관 카메라에서 보이는 사진 도착점을 반환한다.</summary>
        internal Vector2 ScreenPoint(Vector3 point)
        {
            Vector2 uv = _capture.WorldToViewportPoint(point);
            uv = new Vector2(Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y));
            for (int i = 0; i < _glass.Count; i += 3)
            {
                int a = _glass[i];
                int b = _glass[i + 1];
                int c = _glass[i + 2];
                if (!Weights(uv, _uv[a], _uv[b], _uv[c], out Vector3 w)) continue;
                Vector3 local = _vertices[a] * w.x + _vertices[b] * w.y + _vertices[c] * w.z;
                return _viewer.WorldToScreenPoint(_monitor.transform.TransformPoint(local));
            }
            return _viewer.WorldToScreenPoint(_monitor.transform.TransformPoint(_vertices[_glass[0]]));
        }

        /// <summary>삼각형 a, b, c에 대한 점 p의 보간 가중치 w를 구하고 안쪽인지 반환한다.</summary>
        private static bool Weights(Vector2 p, Vector2 a, Vector2 b, Vector2 c, out Vector3 w)
        {
            Vector2 u = b - a;
            Vector2 v = c - a;
            Vector2 d = p - a;
            float det = u.x * v.y - u.y * v.x;
            float y = (d.x * v.y - d.y * v.x) / det;
            float z = (u.x * d.y - u.y * d.x) / det;
            w = new Vector3(1f - y - z, y, z);
            return w.x >= -0.00001f && w.y >= -0.00001f && w.z >= -0.00001f;
        }

        void OnDestroy()
        {
            if (_capture)
            {
                _capture.enabled = false;
                _capture.targetTexture = null;
            }
            if (_monitor) _monitor.sharedMesh = _original;
            if (_housing) _housing.sharedMaterials = new[] { _housing.sharedMaterial };
            Destroy(_mesh);
            Destroy(_material);
            Destroy(_texture);
        }
    }
}

using UnityEngine;

namespace EyeMaze
{
    /// <summary>모니터의 유리 재질과 같은 삼각형을 사용해 화면과 단말 좌표를 변환한다.</summary>
    public sealed class CrtDisplay : MonoBehaviour
    {
        [Header("모니터 유리")]
        [SerializeField] private MeshFilter _monitor;
        [SerializeField, Min(0)] private int _glassSubmesh = 1;
        private Vector3[] _vertices;
        private Vector2[] _uv;
        private int[] _glass;

        [Header("바탕 화면 출력")]
        [SerializeField] private Camera _viewer;
        [SerializeField] private Camera _capture;

        internal MeshFilter Monitor => _monitor;

        void Awake()
        {
            Mesh mesh = _monitor.sharedMesh;
            _vertices = mesh.vertices;
            _uv = mesh.uv;
            _glass = mesh.GetTriangles(_glassSubmesh);
        }

        /// <summary>수사관 화면의 위치 screen에서 유리와 만나는 점을 찾아 단말 픽셀 pixel과 적중 여부를 반환한다.</summary>
        internal bool TryPixel(Vector2 screen, out Vector2 pixel)
        {
            Ray ray = _viewer.ScreenPointToRay(screen);
            Matrix4x4 local = _monitor.transform.worldToLocalMatrix;
            Vector3 origin = local.MultiplyPoint3x4(ray.origin);
            Vector3 direction = local.MultiplyVector(ray.direction);
            for (int i = 0; i < _glass.Length; i += 3)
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
            for (int i = 0; i < _glass.Length; i += 3)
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
    }
}

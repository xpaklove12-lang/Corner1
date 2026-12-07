using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 심장부에 들어설 때 미로의 벽과 문을 조각내 바깥으로 흩뿌려 없애고, 대면이 끝나면 다시 보이게 한다.
    /// 원래 오브젝트는 그대로 두고 그리기만 끈 뒤 조각을 따로 만들어 움직인다.
    /// </summary>
    public class HeartWallBreak : MonoBehaviour
    {
        private class Piece
        {
            public LineRenderer Line;
            public Vector3 Velocity;
            public float Spin;
            public Color Color;
        }

        [Header("부서짐")]
        [Tooltip("조각이 흩어져 사라지기까지의 시간(초)")]
        [SerializeField] private float _seconds = 1.2f;
        [Tooltip("조각이 바깥으로 튀는 속도")]
        [SerializeField] private float _speed = 1.6f;
        [Tooltip("조각이 아래로 떨어지는 가속도")]
        [SerializeField] private float _gravity = 2.5f;
        [Tooltip("조각이 도는 가장 빠른 각속도")]
        [SerializeField] private float _spinDeg = 220f;
        [Tooltip("벽 한 줄을 나누는 조각 수")]
        [SerializeField, Min(1)] private int _piecesPerWall = 3;

        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly List<Renderer> _hidden = new List<Renderer>();
        private Transform _root;
        private float _t;

        /// <summary>조각이 아직 흩어지는 중인지</summary>
        public bool IsPlaying => _pieces.Count > 0;

        void Update()
        {
            if (_pieces.Count == 0) return;
            float dt = Time.deltaTime;
            _t += dt;
            float fade = 1f - Mathf.Clamp01(_t / _seconds);
            foreach (Piece p in _pieces)
            {
                p.Velocity += Vector3.down * (_gravity * dt);
                p.Line.transform.localPosition += p.Velocity * dt;
                p.Line.transform.Rotate(0f, 0f, p.Spin * dt);
                Color c = p.Color;
                c.a *= fade;
                Shapes.SetColor(p.Line, c);
            }
            if (fade <= 0f) ClearPieces();
        }

        /// <summary>
        /// 미로의 벽, 문, 파편 그림을 끄고, 보이던 선을 조각내 흩뿌리기 시작한다.
        /// maze를 사용하며, 그림의 그리기 여부를 바꾸고 조각 오브젝트를 만든다.
        /// </summary>
        public void Break(IrisMaze maze)
        {
            Restore();
            _t = 0f;
            _root = new GameObject("부서진 벽").transform;
            _root.SetParent(maze.transform, false);
            foreach (MazeLayer layer in maze.Layers)
            {
                foreach (Renderer r in layer.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is LineRenderer line && line.enabled && line.gameObject.activeInHierarchy) Shatter(line);
                    r.forceRenderingOff = true;
                    _hidden.Add(r);
                }
            }
        }

        /// <summary>
        /// 남은 조각을 지우고 꺼 둔 미로 그림을 다시 켠다.
        /// 입력값은 없으며, 조각 목록과 그림의 그리기 여부를 바꾼다.
        /// </summary>
        public void Restore()
        {
            ClearPieces();
            foreach (Renderer r in _hidden)
                if (r != null) r.forceRenderingOff = false;
            _hidden.Clear();
        }

        /// <summary>
        /// 조각 오브젝트를 모두 지운다.
        /// 입력값은 없으며, 조각 목록과 조각을 담은 오브젝트를 없앤다.
        /// </summary>
        private void ClearPieces()
        {
            _pieces.Clear();
            if (_root != null) Destroy(_root.gameObject);
            _root = null;
        }

        /// <summary>
        /// 선 하나를 같은 재질과 굵기의 조각 여러 개로 나눈다.
        /// source를 사용하며, 조각을 만들어 목록에 더한다.
        /// </summary>
        private void Shatter(LineRenderer source)
        {
            if (source.positionCount < 2 || source.startColor.a <= 0.01f) return;
            var points = new Vector3[source.positionCount];
            source.GetPositions(points);
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 world = source.useWorldSpace ? points[i] : source.transform.TransformPoint(points[i]);
                points[i] = _root.InverseTransformPoint(world);
            }
            for (int k = 0; k < _piecesPerWall; k++)
            {
                Vector3 a = PointAt(points, k / (float)_piecesPerWall);
                Vector3 b = PointAt(points, (k + 1) / (float)_piecesPerWall);
                Vector3 mid = (a + b) * 0.5f;
                var go = new GameObject("벽 조각");
                go.transform.SetParent(_root, false);
                go.transform.localPosition = mid;
                LineRenderer line = Shapes.Ensure(go, source.sharedMaterial, 0);
                Shapes.SetPoints(line, new[] { a - mid, b - mid }, false);
                line.widthMultiplier = source.widthMultiplier;
                line.sortingOrder = source.sortingOrder;
                Shapes.SetColor(line, source.startColor);
                _pieces.Add(new Piece
                {
                    Line = line,
                    Velocity = (mid.normalized + (Vector3)(Random.insideUnitCircle * 0.6f)) * (_speed * Random.Range(0.4f, 1f)),
                    Spin = Random.Range(-_spinDeg, _spinDeg),
                    Color = source.startColor,
                });
            }
        }

        /// <summary>
        /// 꺾은선 위의 한 점을 구한다.
        /// points와 ratio(0~1, 점 순서 기준 위치)를 사용하며, 그 위치의 좌표를 반환한다.
        /// </summary>
        private static Vector3 PointAt(Vector3[] points, float ratio)
        {
            float at = ratio * (points.Length - 1);
            int i = Mathf.Min(points.Length - 2, Mathf.FloorToInt(at));
            return Vector3.Lerp(points[i], points[i + 1], at - i);
        }
    }
}

using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// UI 도형의 모양을 따라 틈을 두고 가는 외곽선을 두른다. 도형을 둘레 방향으로 밀어 선, 틈, 도형 순서로 겹쳐 그린다.
    /// </summary>
    public class OrbOutline : BaseMeshEffect
    {
        private const int DIRECTIONS = 16;
        // 선 바깥 가장자리를 부드럽게 보이게 하는 옅은 겹의 두께와 진하기
        private const float SOFT_WIDTH = 0.8f;
        private const float SOFT_ALPHA = 0.35f;

        [Header("외곽선")]
        [SerializeField] private Color _color = new Color(1f, 0.84f, 0.42f, 1f);
        [Tooltip("틈의 색. 뒤의 어둠과 맞춘다")]
        [SerializeField] private Color _gapColor = Color.black;
        [Tooltip("도형과 선 사이 틈(도형 로컬 단위)")]
        [SerializeField, Min(0f)] private float _gap = 2.5f;
        [Tooltip("선 굵기(도형 로컬 단위)")]
        [SerializeField, Min(0f)] private float _width = 2f;

        // UI 메시 하나가 가질 수 있는 꼭짓점 수
        private const int MAX_VERTICES = 65000;
        private const int RINGS = 3;

        private readonly List<UIVertex> _source = new List<UIVertex>();
        // 겹친 자리를 합친 꼭짓점과 삼각형 번호. 겹은 한 색이라 자리만 있으면 된다.
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<int> _triangles = new List<int>();
        private readonly Dictionary<Vector3, int> _indexOf = new Dictionary<Vector3, int>();

        /// <summary>
        /// 도형의 삼각형 앞에 외곽선과 틈의 겹을 더한다.
        /// vh와 색, 틈, 굵기 설정값을 사용하며, vh의 삼각형을 바꾼다.
        /// </summary>
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            _source.Clear();
            vh.GetUIVertexStream(_source);
            Weld();
            if (_points.Count == 0) return;

            // 모양이 복잡해 꼭짓점 한도를 넘으면 두르는 방향 수를 줄인다.
            int directions = Mathf.Min(DIRECTIONS, (MAX_VERTICES - _source.Count) / (_points.Count * RINGS));
            vh.Clear();
            Color soft = _color;
            soft.a *= SOFT_ALPHA;
            AddRing(vh, soft, _gap + _width + SOFT_WIDTH, directions);
            AddRing(vh, _color, _gap + _width, directions);
            AddRing(vh, _gapColor, _gap, directions);
            for (int i = 0; i < _source.Count; i += 3)
            {
                int first = vh.currentVertCount;
                for (int k = 0; k < 3; k++) vh.AddVert(_source[i + k]);
                vh.AddTriangle(first, first + 1, first + 2);
            }
        }

        /// <summary>
        /// 같은 자리의 꼭짓점을 하나로 합친다.
        /// _source를 사용하며, _points와 _triangles를 채운다.
        /// </summary>
        private void Weld()
        {
            _points.Clear();
            _triangles.Clear();
            _indexOf.Clear();
            foreach (UIVertex v in _source)
            {
                if (!_indexOf.TryGetValue(v.position, out int index))
                {
                    index = _points.Count;
                    _points.Add(v.position);
                    _indexOf.Add(v.position, index);
                }
                _triangles.Add(index);
            }
        }

        /// <summary>
        /// 도형을 둘레 방향으로 distance만큼 민 복사본을 한 색으로 더한다.
        /// color, distance, directions와 _points, _triangles를 사용하며, vh에 꼭짓점과 삼각형을 더한다.
        /// </summary>
        private void AddRing(VertexHelper vh, Color color, float distance, int directions)
        {
            Color32 tint = color;
            for (int d = 0; d < directions; d++)
            {
                float angle = Mathf.PI * 2f * d / directions;
                Vector3 shift = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                int first = vh.currentVertCount;
                foreach (Vector3 point in _points) vh.AddVert(point + shift, tint, Vector2.zero);
                for (int i = 0; i < _triangles.Count; i += 3)
                    vh.AddTriangle(first + _triangles[i], first + _triangles[i + 1], first + _triangles[i + 2]);
            }
        }
    }
}

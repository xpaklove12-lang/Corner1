using UnityEngine;

using EyeMaze;

namespace PulseMaze
{
    /// <summary>
    /// 시선 점이 먼지처럼 흩어지는 조각을 그린다. 시선 점과 같은 재질의 작은 둥근 점을 미리 만들어 두고,
    /// 터뜨리면 시선 점 자리에서 사방으로 퍼지며 옅어진다.
    /// </summary>
    public class PulseCursorDust : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("조각이 재질과 그리기 순서를 따라 할 시선 점의 선")]
        [SerializeField] private LineRenderer _source;

        [Header("먼지")]
        [Tooltip("흩어지는 조각 수")]
        [SerializeField, Min(1)] private int _pieces = 7;
        [Tooltip("조각 하나의 지름(Unity 단위). 시선 점 지름은 0.15다")]
        [SerializeField, Min(0.001f)] private float _pieceDiameter = 0.05f;
        [Tooltip("조각이 퍼지는 가장 먼 거리(Unity 단위)")]
        [SerializeField, Min(0f)] private float _spread = 0.3f;
        [Tooltip("조각이 다 퍼지고 사라지기까지의 시간(초)")]
        [SerializeField, Min(0.05f)] private float _seconds = 0.5f;
        private readonly System.Random _random = new System.Random(5);
        private LineRenderer[] _lines = new LineRenderer[0];
        private Vector3[] _offsets = new Vector3[0];
        private Vector3 _origin;
        private Color _color;
        private float _elapsed = -1f;

        void Awake()
        {
            _lines = new LineRenderer[_pieces];
            _offsets = new Vector3[_pieces];
            for (int i = 0; i < _pieces; i++)
            {
                GameObject piece = new GameObject($"먼지 {i}");
                piece.transform.SetParent(transform, false);
                LineRenderer line = Shapes.Ensure(piece, _source.sharedMaterial, _source.numCapVertices);
                line.sortingLayerID = _source.sortingLayerID;
                line.sortingOrder = _source.sortingOrder;
                Shapes.SetBlob(line, _pieceDiameter);
                line.enabled = false;
                _lines[i] = line;
            }
        }

        void Update()
        {
            if (_elapsed < 0f) return;
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _seconds);
            // 처음에 빠르게 퍼지고 끝으로 갈수록 느려지며, 그동안 점점 옅어진다.
            float reach = 1f - (1f - t) * (1f - t);
            Color color = _color;
            color.a *= 1f - t;
            for (int i = 0; i < _lines.Length; i++)
            {
                _lines[i].transform.position = _origin + _offsets[i] * reach;
                Shapes.SetColor(_lines[i], color);
                _lines[i].enabled = t < 1f;
            }
            if (t >= 1f) _elapsed = -1f;
        }

        /// <summary>
        /// 시선 점 자리에서 조각을 사방으로 터뜨린다. 조각마다 방향과 퍼지는 거리를 조금씩 다르게 고른다.
        /// worldPosition(시선 점의 월드 위치)과 color(그 순간 시선 점의 색)를 사용하며, 조각의 출발점, 퍼질 자리, 색, 진행 시간을 바꾼다.
        /// </summary>
        public void Burst(Vector3 worldPosition, Color color)
        {
            _origin = worldPosition;
            _color = color;
            _elapsed = 0f;
            for (int i = 0; i < _lines.Length; i++)
            {
                // 조각 방향이 한쪽으로 몰리지 않도록 고르게 나눈 각도에 흔들림만 더한다.
                float angle = (i + (float)_random.NextDouble() * 0.8f) / _lines.Length * Mathf.PI * 2f;
                float distance = _spread * Mathf.Lerp(0.45f, 1f, (float)_random.NextDouble());
                _offsets[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * distance;
                _lines[i].transform.position = worldPosition;
            }
        }
    }
}

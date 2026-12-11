using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로 노드 하나의 그림. 노드 프리팹의 뿌리에 붙어 속 채움, 테두리, 끊긴 테두리, 방향 꺾쇠 선을 묶는다.
    /// 링 미로는 칸마다 이 프리팹을 놓고 Setup으로 날아갈 방향과 사라지는 노드인지만 정한다. 모양, 색, 두께는 프리팹에서 고친다.
    /// 모양 값을 바꾼 뒤에는 컴포넌트 메뉴의 "모양 다시 그리기"로 선을 다시 만든다. Play 중에는 다시 그리지 않는다.
    /// </summary>
    public class RingNodeView : MonoBehaviour
    {
        private const int ROUND_SEGMENTS = 20;
        private const int DASH_POINTS = 6;

        [Header("연결")]
        [Tooltip("떨림 같은 흔들림을 줄 때 움직이는 묶음. 노드 그림은 모두 이 아래에 있다")]
        [SerializeField] private Transform _body;
        [SerializeField] private LineRenderer _fill;
        [Tooltip("보통 노드의 이어진 테두리")]
        [SerializeField] private LineRenderer _outline;
        [Tooltip("사라지는 노드의 끊긴 테두리 토막들을 묶는 오브젝트")]
        [SerializeField] private Transform _dashes;
        [Tooltip("날아갈 방향을 가리키는 꺾쇠를 묶는 오브젝트. 꺾쇠는 이 오브젝트의 +X를 가리키게 그리고, Setup이 이 오브젝트를 돌린다")]
        [SerializeField] private Transform _pointer;

        [Header("모양 (다시 그리기 전용)")]
        [Tooltip("켜면 원, 끄면 네모로 그린다")]
        [SerializeField] private bool _round = true;
        [SerializeField, Min(0.01f)] private float _radius = 0.17f;
        [SerializeField, Min(0.005f)] private float _strokeWidth = 0.05f;
        [SerializeField] private Color _color = new Color(0.45f, 0.85f, 1f, 1f);
        [SerializeField] private Material _material;
        [Tooltip("속 채움의 Sorting Order. 테두리와 꺾쇠는 하나 위에 그린다")]
        [SerializeField] private int _sortingOrder = 6;
        [Tooltip("속을 채우는 진하기 (색 알파에 대한 비율). 0이면 속을 그리지 않는다")]
        [SerializeField, Range(0f, 1f)] private float _fillAlpha = 0.22f;
        [Tooltip("사라지는 노드의 끊긴 테두리 토막 수")]
        [SerializeField, Range(3, 32)] private int _dashCount = 15;
        [Tooltip("토막 하나가 자기 몫 중 보이는 비율. 나머지가 틈이다")]
        [SerializeField, Range(0.1f, 0.9f)] private float _dashFill = 0.6f;
        [Tooltip("토막 두께 (테두리 두께에 대한 비율)")]
        [SerializeField, Range(0.2f, 1f)] private float _dashWidthRatio = 0.55f;
        [Tooltip("꺾쇠 길이 (반지름에 대한 비율)")]
        [SerializeField, Range(0.1f, 1.6f)] private float _pointerLength = 0.9f;
        [Tooltip("꺾쇠 날개가 벌어진 폭 (반지름에 대한 비율)")]
        [SerializeField, Range(0.1f, 1.5f)] private float _pointerWidth = 0.8f;
        [Tooltip("꺾쇠 선 두께 (테두리 두께에 대한 비율)")]
        [SerializeField, Range(0.2f, 2f)] private float _pointerStroke = 0.8f;

        /// <summary>속 채움 선. 속을 그리지 않으면 null</summary>
        public LineRenderer Fill => _fill != null && _fill.enabled ? _fill : null;

        /// <summary>
        /// 날아갈 방향과 사라지는 노드인지에 맞춰 그림을 고른다. 사라지는 노드는 끊긴 테두리를, 보통 노드는 이어진 테두리를 보이고 꺾쇠를 방향으로 돌린다.
        /// 부모 기준 방향 direction과 oneShot을 사용하며, 테두리와 끊긴 테두리가 보이는지, _pointer의 회전을 바꾼다.
        /// </summary>
        public void Setup(Vector3 direction, bool oneShot)
        {
            _outline.gameObject.SetActive(!oneShot);
            _dashes.gameObject.SetActive(oneShot);
            _pointer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// 노드 그림을 흔든다. offset만큼 그림 묶음을 옮긴다.
        /// offset을 사용하며, _body의 로컬 위치를 바꾼다.
        /// </summary>
        public void SetShake(Vector3 offset)
        {
            _body.localPosition = offset;
        }

        /// <summary>
        /// 이 노드의 선을 모두 모은다. 지금 꺼져 있는 테두리 쪽 선도 넣는다.
        /// 입력값은 없으며, 선 목록을 반환한다.
        /// </summary>
        public List<LineRenderer> AllLines()
        {
            return new List<LineRenderer>(GetComponentsInChildren<LineRenderer>(true));
        }

        /// <summary>
        /// 층을 고를 때 굵게 그릴 선(테두리, 토막, 꺾쇠)을 모은다. 속 채움은 넣지 않는다.
        /// 입력값은 없으며, 선 목록을 반환한다.
        /// </summary>
        public List<LineRenderer> StrokeLines()
        {
            List<LineRenderer> lines = AllLines();
            lines.Remove(_fill);
            return lines;
        }

        /// <summary>
        /// 모양 값으로 노드 그림의 선을 다시 만든다. 필요한 자식이 없으면 만들고, 토막 수에 맞게 토막을 더하거나 지운다.
        /// 모양 헤더의 값을 사용하며, 연결 헤더의 자식들과 선의 점, 색, 두께, 정렬 순서를 바꾼다.
        /// </summary>
        [ContextMenu("모양 다시 그리기")]
        public void Redraw()
        {
            if (Application.isPlaying) return;
            _body = Child(transform, "모양");
            _fill = Line(_body, "속");
            _outline = Line(_body, "테두리");
            _dashes = Child(_body, "끊긴 테두리");
            _pointer = Child(_body, "방향");

            // 네모는 원과 비슷한 크기로 보이게 반 변을 반지름보다 조금 작게 둔다.
            float half = _radius * 0.88f;
            Vector3[] points = _round ? CirclePoints(_radius) : SquarePoints(half);

            DrawFill(half);
            _outline.sortingOrder = _sortingOrder + 1;
            _outline.widthMultiplier = _strokeWidth;
            Shapes.SetPoints(_outline, points, true);
            Shapes.SetColor(_outline, _color);
            DrawDashes(points);
            DrawPointer();
        }

        /// <summary>
        /// 속 채움을 그린다. 원은 아주 짧은 선에 둥근 끝을 달아 꽉 찬 원으로, 네모는 변 길이만큼 굵은 선분으로 그린다.
        /// 네모 반 변 half와 _radius, _strokeWidth, _fillAlpha, _color를 사용하며, _fill을 바꾼다.
        /// </summary>
        private void DrawFill(float half)
        {
            _fill.enabled = _fillAlpha > 0f;
            _fill.sortingOrder = _sortingOrder;
            _fill.numCornerVertices = 0;
            if (_round)
            {
                _fill.numCapVertices = 10;
                Shapes.SetPoints(_fill, new[] { Vector3.zero, new Vector3(0f, 0.001f, 0f) }, false);
                _fill.widthMultiplier = (_radius - _strokeWidth * 0.5f) * 2f;
            }
            else
            {
                // 굵은 선분은 미로 평면 위에서 펴야 네모가 비틀리지 않는다.
                _fill.numCapVertices = 0;
                _fill.alignment = LineAlignment.TransformZ;
                float inner = half - _strokeWidth * 0.5f;
                Shapes.SetPoints(_fill, new[] { new Vector3(-inner, 0f, 0f), new Vector3(inner, 0f, 0f) }, false);
                _fill.widthMultiplier = inner * 2f;
            }
            Color color = _color;
            color.a *= _fillAlpha;
            Shapes.SetColor(_fill, color);
        }

        /// <summary>
        /// 끊긴 테두리 토막들을 그린다. 토막은 선 끝을 둥글리지 않아 많아도 짧은 선으로 보이고, 두께는 테두리보다 가늘다.
        /// 테두리 점 points와 _dashCount, _dashFill, _dashWidthRatio를 사용하며, _dashes 아래 토막 선을 만들거나 지우고 바꾼다.
        /// </summary>
        private void DrawDashes(Vector3[] points)
        {
            for (int i = _dashes.childCount - 1; i >= _dashCount; i--) DestroyImmediate(_dashes.GetChild(i).gameObject);
            float perimeter = Perimeter(points);
            float share = 1f / _dashCount;
            for (int d = 0; d < _dashCount; d++)
            {
                LineRenderer dash = Line(_dashes, $"토막 {d}");
                dash.numCapVertices = 0;
                dash.sortingOrder = _sortingOrder + 1;
                dash.widthMultiplier = _strokeWidth * _dashWidthRatio;
                Vector3[] dashPoints = new Vector3[DASH_POINTS];
                for (int k = 0; k < DASH_POINTS; k++) dashPoints[k] = PolygonPoint(points, perimeter, d * share + share * _dashFill * k / (DASH_POINTS - 1));
                Shapes.SetPoints(dash, dashPoints, false);
                Shapes.SetColor(dash, _color);
            }
        }

        /// <summary>
        /// 방향 꺾쇠를 +X를 가리키게 그린다. 날개 끝의 둥근 선 끝 때문에 뒤로 치우쳐 보이지 않게, 끝과 날개 끝의 한가운데보다 선 두께의 절반만큼 앞으로 당긴다.
        /// _radius, _pointerLength, _pointerWidth, _pointerStroke, _strokeWidth, _color를 사용하며, _pointer 아래 꺾쇠 선을 바꾼다.
        /// </summary>
        private void DrawPointer()
        {
            LineRenderer chevron = Line(_pointer, "꺾쇠");
            float length = _radius * _pointerLength;
            float stroke = _strokeWidth * _pointerStroke;
            float back = length * 0.5f;
            float spread = _radius * _pointerWidth * 0.5f;
            Vector3 tip = new Vector3(back * 0.5f + stroke * 0.5f, 0f, 0f);
            chevron.numCornerVertices = 4;
            chevron.alignment = LineAlignment.TransformZ;
            chevron.sortingOrder = _sortingOrder + 1;
            chevron.widthMultiplier = stroke;
            Shapes.SetPoints(chevron, new[] { tip + new Vector3(-back, spread, 0f), tip, tip + new Vector3(-back, -spread, 0f) }, false);
            Shapes.SetColor(chevron, _color);
        }

        /// <summary>
        /// 이름에 맞는 자식을 찾고, 없으면 만든다.
        /// parent와 childName을 사용하며, 자식 Transform을 반환한다.
        /// </summary>
        private static Transform Child(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child != null) return child;
            child = new GameObject(childName).transform;
            child.SetParent(parent, false);
            return child;
        }

        /// <summary>
        /// 이름에 맞는 자식에 노드 선 설정을 한 LineRenderer를 붙여 반환한다.
        /// parent, lineName, _material, _strokeWidth를 사용하며, 설정된 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer Line(Transform parent, string lineName)
        {
            LineRenderer line = Shapes.Ensure(Child(parent, lineName).gameObject, _material, 4);
            line.widthMultiplier = _strokeWidth;
            return line;
        }

        /// <summary>
        /// 원 둘레 점들을 구한다.
        /// radius를 사용하며, 원점 중심의 점들을 반환한다.
        /// </summary>
        private static Vector3[] CirclePoints(float radius)
        {
            Vector3[] points = new Vector3[ROUND_SEGMENTS];
            for (int i = 0; i < ROUND_SEGMENTS; i++) points[i] = Shapes.Polar(radius, 360f * i / ROUND_SEGMENTS);
            return points;
        }

        /// <summary>
        /// 축에 맞춘 네모의 네 꼭짓점을 구한다.
        /// 반 변 half를 사용하며, 원점 중심의 꼭짓점들을 반환한다.
        /// </summary>
        private static Vector3[] SquarePoints(float half)
        {
            return new[]
            {
                new Vector3(half, half, 0f),
                new Vector3(-half, half, 0f),
                new Vector3(-half, -half, 0f),
                new Vector3(half, -half, 0f),
            };
        }

        /// <summary>
        /// 닫힌 다각형의 둘레 길이를 구한다.
        /// 꼭짓점 points를 사용하며, 둘레 길이를 반환한다.
        /// </summary>
        private static float Perimeter(Vector3[] points)
        {
            float length = 0f;
            for (int i = 0; i < points.Length; i++) length += Vector3.Distance(points[i], points[(i + 1) % points.Length]);
            return length;
        }

        /// <summary>
        /// 닫힌 다각형 둘레를 따라 t만큼 간 점을 구한다. 실제 길이로 나눠 변 길이가 달라도 고르게 간다.
        /// 꼭짓점 points, 둘레 길이 perimeter, 둘레 비율 t(0~1)를 사용하며, 점을 반환한다.
        /// </summary>
        private static Vector3 PolygonPoint(Vector3[] points, float perimeter, float t)
        {
            float left = Mathf.Repeat(t, 1f) * perimeter;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[(i + 1) % points.Length];
                float edge = Vector3.Distance(a, b);
                if (left <= edge || i == points.Length - 1) return Vector3.Lerp(a, b, edge > 0f ? Mathf.Clamp01(left / edge) : 0f);
                left -= edge;
            }
            return points[0];
        }
    }
}

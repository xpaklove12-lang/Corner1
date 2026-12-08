using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 원형 미로를 위 눈꺼풀 아래 보이는 모양으로 눌러 그린다. 길과 문 판정은 원형 좌표 그대로 둔다.
    /// 이 컴포넌트가 미로에 붙어 있는 씬에서만 적용된다.
    /// </summary>
    public class MazeEyeShape : MonoBehaviour
    {
        private const int SEARCH_STEPS = 16;

        [Header("연결")]
        [SerializeField] private EyeVisual _eye;

        [Header("모양")]
        [Tooltip("미로 바깥 테두리와 위 눈꺼풀 사이의 여백(눈 로컬 단위)")]
        [SerializeField, Min(0f)] private float _lidMargin = 0.15f;

        /// <summary>
        /// 눈 기준 좌표를 눈꺼풀 아래로 들어오도록 반지름 방향으로 줄인다. 안쪽 반지름 안의 점은 그대로 둔다.
        /// point, inner, outer를 사용하며, 눌러 옮긴 좌표를 반환한다.
        /// </summary>
        public Vector3 Press(Vector3 point, float inner, float outer)
        {
            float radius = new Vector2(point.x, point.y).magnitude;
            if (radius <= inner) return point;
            Vector2 direction = new Vector2(point.x, point.y) / radius;
            float limit = Limit(direction, inner, outer);
            float pressed = inner + (radius - inner) * (limit - inner) / (outer - inner);
            return new Vector3(direction.x * pressed, direction.y * pressed, point.z);
        }

        /// <summary>
        /// 그 방향에서 미로가 눈꺼풀에 닿지 않는 가장 큰 반지름을 찾는다.
        /// direction, inner, outer와 위 눈꺼풀 윤곽을 사용하며, 반지름을 반환한다.
        /// </summary>
        private float Limit(Vector2 direction, float inner, float outer)
        {
            if (IsUnderLid(direction * outer)) return outer;
            float low = inner;
            float high = outer;
            for (int i = 0; i < SEARCH_STEPS; i++)
            {
                float middle = (low + high) * 0.5f;
                if (IsUnderLid(direction * middle)) low = middle;
                else high = middle;
            }
            return low;
        }

        /// <summary>
        /// 점이 여백을 둔 위 눈꺼풀보다 아래에 있는지 판단한다.
        /// point와 _lidMargin을 사용하며, 아래에 있으면 true를 반환한다.
        /// </summary>
        private bool IsUnderLid(Vector2 point)
        {
            float t = point.x / _eye.ScleraWidth + 0.5f;
            return point.y <= _eye.OpenUpperLidHeight(t) - _lidMargin;
        }
    }
}

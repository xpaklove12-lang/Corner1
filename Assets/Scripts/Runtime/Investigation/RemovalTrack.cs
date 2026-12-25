using UnityEngine;

namespace EyeMaze
{
    /// <summary>수사기록철 장면에서 겉장의 사건 번호 칸이 장마다 화면 어디에 놓이는지 담은 데이터.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/수사기록철 번호 칸", fileName = "RemovalTrack")]
    public sealed class RemovalTrack : ScriptableObject
    {
        private const int CORNERS = 4;

        [Tooltip("장마다 네 개씩, 칸의 왼쪽 위부터 시계 방향으로 적은 모서리 자리. 화면의 왼쪽 위가 (0, 0), 오른쪽 아래가 (1, 1)이다")]
        [SerializeField] private Vector2[] _corners = new Vector2[0];

        /// <summary>
        /// 화면의 자리를 번호 칸 안의 자리로 바꾸는 행렬을 만든다.
        /// frame번째 장의 _corners를 사용하며, 화면 (x, y, 0, 1)을 곱하고 w로 나누면 칸의 왼쪽 위가 (0, 0), 오른쪽 아래가 (1, 1)인 값을 반환한다.
        /// </summary>
        internal Matrix4x4 ToCell(int frame)
        {
            int start = frame * CORNERS;
            Vector2 a = _corners[start];
            Vector2 b = _corners[start + 1];
            Vector2 c = _corners[start + 2];
            Vector2 d = _corners[start + 3];
            Vector2 right = b - c;
            Vector2 down = d - c;
            Vector2 skew = a - b + c - d;
            float area = right.x * down.y - down.x * right.y;
            float g = (skew.x * down.y - down.x * skew.y) / area;
            float h = (right.x * skew.y - skew.x * right.y) / area;

            // 칸에서 화면으로 가는 원근 변환을 세운 뒤 뒤집는다.
            Matrix4x4 toScreen = Matrix4x4.identity;
            toScreen.SetRow(0, new Vector4(b.x - a.x + g * b.x, d.x - a.x + h * d.x, 0f, a.x));
            toScreen.SetRow(1, new Vector4(b.y - a.y + g * b.y, d.y - a.y + h * d.y, 0f, a.y));
            toScreen.SetRow(3, new Vector4(g, h, 0f, 1f));
            return toScreen.inverse;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    public class SkipIndicator : MaskableGraphic
    {
        private const int SEGMENTS = 96;
        private float _progress;

        /// <summary>건너뛰기 시작 시 채움 비율을 비우고 안내를 표시한다.</summary>
        internal void Show()
        {
            _progress = 0f;
            gameObject.SetActive(true);
            SetVerticesDirty();
        }

        /// <summary>경과 시간과 목표 시간으로 채움 비율을 갱신하고 건너뛰기 여부를 반환한다.</summary>
        internal bool ReadHold(float dt, float seconds)
        {
            float next = GameInputManager.SkipHeld ? Mathf.Min(1f, _progress + dt / seconds) : 0f;
            if (_progress != next)
            {
                _progress = next;
                SetVerticesDirty();
            }
            return _progress >= 1f;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            Vector2 center = new Vector2(rect.center.x, rect.yMax - rect.width * 0.4f);
            float unit = rect.width / 100f;
            Color32 dark = new Color32(8, 10, 13, 210);
            DrawArc(vh, center, 0, 39 * unit, 1, dark);
            DrawArc(vh, center, 31 * unit, 35 * unit, 1, new Color32(116, 119, 122, 255));
            DrawArc(vh, center, 31 * unit, 35 * unit, _progress, color);

            int start = vh.currentVertCount;
            vh.AddVert(center + new Vector2(-12, 14) * unit, color, Vector2.zero);
            vh.AddVert(center + new Vector2(8, 0) * unit, color, Vector2.zero);
            vh.AddVert(center + new Vector2(-12, -14) * unit, color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            DrawBox(vh, center + Vector2.right * (11 * unit), new Vector2(5, 28) * unit, color);
            DrawBox(vh, new Vector2(rect.center.x, rect.yMin + 16), new Vector2(rect.width, 32), dark);
        }

        /// <summary>중심과 안팎 반지름, 비율, 색으로 위에서 시계 방향으로 도는 원호를 메시로 추가한다.</summary>
        private static void DrawArc(VertexHelper vh, Vector2 center, float inner, float outer, float fraction, Color32 tint)
        {
            int count = Mathf.CeilToInt(SEGMENTS * fraction);
            for (int i = 0; i <= count; i++)
            {
                float angle = Mathf.Min((float)i / SEGMENTS, fraction) * 2f * Mathf.PI;
                Vector2 direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                int index = vh.currentVertCount;
                vh.AddVert(center + direction * inner, tint, Vector2.zero);
                vh.AddVert(center + direction * outer, tint, Vector2.zero);
                if (i == 0) continue;
                vh.AddTriangle(index - 2, index - 1, index + 1);
                vh.AddTriangle(index - 2, index + 1, index);
            }
        }

        /// <summary>중심, 크기, 색을 사용해 아이콘의 세로선이나 키 배경을 메시로 추가한다.</summary>
        private static void DrawBox(VertexHelper vh, Vector2 center, Vector2 size, Color32 tint)
        {
            Vector2 min = center - size * 0.5f;
            Vector2 max = center + size * 0.5f;
            int index = vh.currentVertCount;
            vh.AddVert(min, tint, Vector2.zero);
            vh.AddVert(new Vector2(min.x, max.y), tint, Vector2.zero);
            vh.AddVert(max, tint, Vector2.zero);
            vh.AddVert(new Vector2(max.x, min.y), tint, Vector2.zero);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index, index + 2, index + 3);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 추출하는 목소리의 파형. 가운데 줄에서 위아래로 뻗는 막대들로 그린다.
    /// 잡음이 많으면 막대마다 제멋대로 튀고, 잡음이 걷히면 가운데가 부푼 말소리 모양이 된다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class VoiceWave : MaskableGraphic
    {
        [Header("모양")]
        [Tooltip("막대의 수")]
        [SerializeField, Min(2)] private int _bars = 34;
        [Tooltip("막대 한 칸 가운데 막대가 차지하는 비율")]
        [SerializeField, Range(0.05f, 1f)] private float _barWidth = 0.45f;
        [Tooltip("소리가 없을 때 남는 줄의 높이")]
        [SerializeField, Min(0.5f)] private float _flatHeight = 2f;
        [Tooltip("말소리 물결이 흐르는 빠르기")]
        [SerializeField, Min(0f)] private float _flowSpeed = 9f;
        [Tooltip("잡음이 1초에 바뀌는 횟수")]
        [SerializeField, Min(1f)] private float _noiseRate = 24f;

        private float _level;
        private float _noise;

        /// <summary>
        /// 파형의 크기와 잡음 정도를 정하고 다시 그린다.
        /// level(0이면 평평함, 1이면 가득 참)과 noise(0이면 말소리, 1이면 잡음)를 사용하며, _level과 _noise를 바꾼다.
        /// </summary>
        public void Show(float level, float noise)
        {
            _level = level;
            _noise = noise;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float step = rect.width / _bars;
            float half = step * _barWidth * 0.5f;
            for (int i = 0; i < _bars; i++)
            {
                float x = rect.xMin + step * (i + 0.5f);
                float height = Mathf.Lerp(_flatHeight, rect.height, BarLevel(i) * _level) * 0.5f;
                int at = vh.currentVertCount;
                vh.AddVert(new Vector3(x - half, rect.center.y - height), color, Vector2.zero);
                vh.AddVert(new Vector3(x - half, rect.center.y + height), color, Vector2.zero);
                vh.AddVert(new Vector3(x + half, rect.center.y + height), color, Vector2.zero);
                vh.AddVert(new Vector3(x + half, rect.center.y - height), color, Vector2.zero);
                vh.AddTriangle(at, at + 1, at + 2);
                vh.AddTriangle(at, at + 2, at + 3);
            }
        }

        /// <summary>
        /// 막대 하나의 높이 비율을 구한다.
        /// index(막대 번호), 시간, _noise를 사용하며, 비율(0~1)을 반환한다.
        /// </summary>
        private float BarLevel(int index)
        {
            float along = index / (_bars - 1f);
            float time = Time.time * _flowSpeed;
            float voice = Mathf.Sin(along * Mathf.PI) * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(along * 11f - time) * Mathf.Cos(along * 5f + time * 0.6f)));
            // 시간을 잘게 끊어 막대가 흐르지 않고 튀게 한다.
            float hiss = Mathf.PerlinNoise(index * 7.3f, Mathf.Floor(Time.time * _noiseRate) * 3.7f);
            return Mathf.Lerp(voice, hiss * hiss, _noise);
        }
    }
}

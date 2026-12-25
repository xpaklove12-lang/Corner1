using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>수사기록철을 가져가는 장면을 한 장씩 보이고, 겉장의 빈 칸에 사건 번호를 먹으로 얹는다.</summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class RemovalScreen : MonoBehaviour
    {
        // 숫자 그림에 왼쪽부터 놓인 글자들과 글자마다 차지하는 폭(픽셀)
        private const string GLYPHS = "0123456789-";
        private const int GLYPH_WIDTH = 110;
        // 번호 칸의 크기와 첫 글자가 놓이는 자리(픽셀)
        private const int CELL_WIDTH = 870;
        private const int CELL_HEIGHT = 300;
        private const int CELL_START = 94;

        private static readonly int FRAME = Shader.PropertyToID("_Frame");
        private static readonly int NUMBER = Shader.PropertyToID("_Number");
        private static readonly int TO_CELL = Shader.PropertyToID("_ToCell");

        [Header("그림")]
        [Tooltip("그림판 한 줄에 놓인 장 수")]
        [SerializeField, Min(1)] private int _columns = 16;
        [Tooltip("그림판에 든 장 수")]
        [SerializeField, Min(1)] private int _frameCount = 191;
        [Tooltip("한 장의 가로세로 픽셀 수")]
        [SerializeField] private Vector2Int _frameSize = new Vector2Int(480, 270);

        [Header("사건 번호")]
        [Tooltip("0부터 9까지와 붙임표를 같은 폭으로 이어 놓은 그림. 읽기 허용을 켜 둔다")]
        [SerializeField] private Texture2D _digits;
        [Tooltip("글자마다 다음 글자까지의 거리(픽셀). 숫자 그림의 순서와 같다")]
        [SerializeField] private int[] _advances = { 98, 86, 98, 98, 98, 98, 98, 98, 98, 98, 98 };
        [Tooltip("장마다 번호 칸이 놓이는 자리")]
        [SerializeField] private RemovalTrack _track;

        private RawImage _image;
        private Material _material;
        private Texture2D _number;

        /// <summary>장면의 장 수</summary>
        internal int FrameCount => _frameCount;

        void Awake()
        {
            _image = GetComponent<RawImage>();
            _material = new Material(_image.material);
            _image.material = _material;
            _number = new Texture2D(CELL_WIDTH, CELL_HEIGHT, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp };
            _material.SetTexture(NUMBER, _number);
            _image.enabled = false;
        }

        void OnDestroy()
        {
            Destroy(_material);
            Destroy(_number);
        }

        /// <summary>
        /// 겉장에 얹을 사건 번호를 준비한다. 숫자 그림에 없는 글자와 칸을 넘는 글자는 그리지 않는다.
        /// number와 _digits, _advances를 사용하며, _number의 그림을 바꾼다.
        /// </summary>
        internal void Write(string number)
        {
            Color32[] source = _digits.GetPixels32();
            Color32[] cell = new Color32[CELL_WIDTH * CELL_HEIGHT];
            int left = CELL_START;
            foreach (char letter in number)
            {
                int glyph = GLYPHS.IndexOf(letter);
                if (glyph < 0) continue;
                if (left + GLYPH_WIDTH > CELL_WIDTH) break;
                for (int y = 0; y < CELL_HEIGHT; y++)
                    for (int x = 0; x < GLYPH_WIDTH; x++)
                    {
                        // 이웃한 글자의 여백이 겹치므로 더 진한 쪽을 남긴다.
                        byte ink = source[y * _digits.width + glyph * GLYPH_WIDTH + x].r;
                        int at = y * CELL_WIDTH + left + x;
                        if (ink > cell[at].r) cell[at].r = ink;
                    }
                left += _advances[glyph];
            }
            _number.SetPixels32(cell);
            _number.Apply(false);
        }

        /// <summary>
        /// 장면의 frame번째 장을 light의 밝기로 보인다. light는 0이면 검고 1이면 그림 그대로다.
        /// _columns, _frameSize, _track을 사용하며, 재질이 읽는 그림의 자리와 번호 칸의 자리를 바꾼다.
        /// </summary>
        internal void Show(int frame, float light)
        {
            float w = (float)_frameSize.x / _image.texture.width;
            float h = (float)_frameSize.y / _image.texture.height;
            // 그림의 v는 아래에서 위로 늘므로 위 줄부터 읽게 뒤집는다.
            _material.SetVector(FRAME, new Vector4(frame % _columns * w, 1f - (frame / _columns + 1) * h, w, h));
            _material.SetMatrix(TO_CELL, _track.ToCell(frame));
            _image.color = new Color(light, light, light, 1f);
            _image.enabled = true;
        }

        /// <summary>장면을 화면에서 감춘다. _image의 표시를 끈다.</summary>
        internal void Hide() => _image.enabled = false;
    }
}

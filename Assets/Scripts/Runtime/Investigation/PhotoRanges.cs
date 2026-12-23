using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>사진 단서별로 설정된 지도 범위를 겹쳐 점무늬와 공통 영역을 표시한다.</summary>
    public sealed class PhotoRanges : MonoBehaviour
    {
        private enum Shape { Circle, Band, Fan }

        [Serializable]
        private sealed class Region
        {
            [SerializeField] private Shape _shape;
            [SerializeField] private Vector2 _origin;
            [SerializeField] private Vector2 _end;
            [SerializeField, Min(1f)] private float _radius;
            [SerializeField, Range(1f, 180f)] private float _spread;

            /// <summary>지도 왼쪽 위 기준 point가 원, 선분 주변의 띠 또는 부채꼴 안에 있으면 참을 반환한다.</summary>
            internal bool Contains(Vector2 point)
            {
                Vector2 offset = point - _origin;
                Vector2 axis = _end - _origin;
                if (_shape == Shape.Band)
                    offset -= axis * Mathf.Clamp01(Vector2.Dot(offset, axis) / Mathf.Max(1f, axis.sqrMagnitude));
                if (offset.sqrMagnitude > _radius * _radius) return false;
                return _shape != Shape.Fan || Vector2.Angle(axis, offset) <= _spread * .5f;
            }
        }

        [Header("사진 순서별 범위")]
        [SerializeField] private RawImage _overlay;
        [SerializeField] private Vector2Int _resolution = new Vector2Int(216, 162);
        [SerializeField] private Region[] _regions;
        [SerializeField] private Region[] _alternatives;
        [Tooltip("사진 순서별 색. 범위의 선과 안쪽에 쓴다")]
        [SerializeField] private Color32[] _colors;
        [Tooltip("범위 안쪽을 칠하는 진하기")]
        [SerializeField, Range(0f, 1f)] private float _fillOpacity = 0.3f;
        [SerializeField] private Color32 _intersection;
        private Texture2D _texture;
        private Color32[] _pixels;
        private int[] _coverage;

        [Header("관할 구역")]
        [SerializeField] private Vector2Int _blocks = new Vector2Int(12, 9);
        [SerializeField] private RawImage _preview;
        private int[] _totals;
        private int _active = -1;
        private int _variants;
        private bool _peaksHidden;

        internal int Registered { get; private set; }
        internal int Maximum { get; private set; }

        /// <summary>검토 창의 해상도와 구역 수에 맞는 공용 지도 텍스처와 계산 버퍼를 준비한다.</summary>
        private void Initialize()
        {
            _texture = new Texture2D(_resolution.x, _resolution.y, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Point;
            _texture.wrapMode = TextureWrapMode.Clamp;
            _pixels = new Color32[_resolution.x * _resolution.y];
            _coverage = new int[_pixels.Length];
            _totals = new int[_blocks.x * _blocks.y];
            _preview.texture = _overlay.texture = _texture;
        }

        void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }

        /// <summary>사진 번호 index에 대응하는 촬영 지점과 선택한 시설 자료에 따라 사용할 범위를 반환한다.</summary>
        private Region RegionFor(int index) => (_variants & (1 << index)) == 0 ? _regions[index] : _alternatives[index];

        /// <summary>등록한 사진 mask와 대조 자료 variants를 모아 모든 구역의 점수를 계산하고 두 지도에 표시한다.</summary>
        internal void Draw(int mask, int variants)
        {
            if (_texture == null) Initialize();
            if (_active == mask && _variants == variants) return;
            _active = mask;
            _variants = variants;
            Vector2 size = _overlay.rectTransform.rect.size;
            Registered = 0;
            Array.Clear(_totals, 0, _totals.Length);
            for (int i = 0; i < _regions.Length; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                Registered++;
                Region region = RegionFor(i);
                for (int b = 0; b < _totals.Length; b++)
                {
                    Vector2 center = new Vector2((b % _blocks.x + .5f) * size.x / _blocks.x,
                        (b / _blocks.x + .5f) * size.y / _blocks.y);
                    if (region.Contains(center)) _totals[b]++;
                }
            }
            Maximum = Mathf.Max(_totals);
            Paint(size);
        }

        /// <summary>최다 중첩 구역의 빨간 표시를 숨길지 hidden으로 정하고 두 지도를 다시 그린다.</summary>
        internal void HidePeaks(bool hidden)
        {
            if (_peaksHidden == hidden) return;
            _peaksHidden = hidden;
            if (_texture != null) Paint(_overlay.rectTransform.rect.size);
        }

        /// <summary>지도 크기 size를 기준으로 각 사진의 경계와 안쪽 색, 최다 중첩 구역을 그린다.</summary>
        private void Paint(Vector2 size)
        {
            int width = _resolution.x;
            int height = _resolution.y;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Vector2 point = new Vector2((x + .5f) * size.x / width, (y + .5f) * size.y / height);
                int bits = 0;
                for (int i = 0; i < _regions.Length; i++)
                    if ((_active & (1 << i)) != 0 && RegionFor(i).Contains(point)) bits |= 1 << i;
                _coverage[y * width + x] = bits;
            }
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                int bits = _coverage[i];
                int bx = x * _blocks.x / width;
                int by = y * _blocks.y / height;
                int count = _totals[by * _blocks.x + bx];
                bool leading = !_peaksHidden && Maximum > 1 && count == Maximum;
                bool edge = x > 0 && bits != _coverage[i - 1] || y > 0 && bits != _coverage[i - width];
                int stepX = width / _blocks.x;
                int stepY = height / _blocks.y;
                bool border = x % stepX == 0 || y % stepY == 0 || x % stepX == stepX - 1 || y % stepY == stepY - 1;
                Color32 color = leading ? _intersection : FillOf(bits);
                if (leading) color.a = (byte)(border ? 255 : (x + y) % 3 == 0 ? 230 : 92);
                else if (bits != 0 && edge)
                {
                    int diff = bits ^ _coverage[i - (x > 0 && bits != _coverage[i - 1] ? 1 : width)];
                    int source = 0;
                    while ((diff & 1) == 0) { source++; diff >>= 1; }
                    color = _colors[source % _colors.Length];
                    color.a = 189;
                }
                _pixels[(height - 1 - y) * width + x] = color;
            }
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        /// <summary>한 점을 덮은 사진들 bits의 색을 옅게 겹쳐 칠한 색을 반환한다. 덮은 사진이 없으면 투명하다.</summary>
        private Color FillOf(int bits)
        {
            Color fill = Color.clear;
            for (int i = 0; bits != 0; i++, bits >>= 1)
            {
                if ((bits & 1) == 0) continue;
                float opacity = _fillOpacity + fill.a * (1f - _fillOpacity);
                if (opacity <= 0f) continue;
                Color mixed = Color.Lerp(fill, _colors[i % _colors.Length], _fillOpacity / opacity);
                mixed.a = opacity;
                fill = mixed;
            }
            return fill;
        }
    }
}

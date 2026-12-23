using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 터미널의 지도 그림. 길과 강 위에 켠 단서의 범위, 단서의 출처(종탑, 철길, 공장), 장소의 번호 딱지를 도트로 그린다.
    /// 단서마다 무늬가 다르고, 목록의 단서 앞에도 같은 무늬를 보인다. 무엇을 켜고 골랐는지는 지도 쪽이 정한다.
    /// </summary>
    public class CrowMapPicture : MonoBehaviour
    {
        private const int NONE = -1;
        private const int PATTERN_COUNT = 3;
        // 가로줄 무늬의 줄 간격. 목록의 무늬 칸은 작아서 더 좁게 그어야 여러 줄로 보인다.
        private const int MAP_LINE_GAP = 3;
        private const int SWATCH_LINE_GAP = 2;
        // 번호 딱지의 가운데에서 바깥 칸까지의 칸 수. 숫자가 한 자리일 때의 가로와 세로다.
        private const int TAG_HALF_WIDTH = 3;
        private const int TAG_HALF_HEIGHT = 4;

        // 장소 번호를 찍는 3x5 숫자. 숫자마다 다섯 줄을 위에서부터 세 비트(왼쪽이 높은 비트)로 적는다.
        private static readonly int[][] DigitRows =
        {
            new[] { 7, 5, 5, 5, 7 }, new[] { 2, 6, 2, 2, 7 }, new[] { 7, 1, 7, 4, 7 }, new[] { 7, 1, 7, 1, 7 }, new[] { 5, 5, 7, 1, 1 },
            new[] { 7, 4, 7, 1, 7 }, new[] { 7, 4, 7, 5, 7 }, new[] { 7, 1, 2, 2, 2 }, new[] { 7, 5, 7, 5, 7 }, new[] { 7, 5, 7, 1, 7 },
        };

        // 소리가 퍼지는 종탑
        private static readonly string[] TowerRows =
        {
            "....#....",
            "...###...",
            "....#....",
            "...###...",
            "..#####..",
            ".#######.",
            ".#.....#.",
            ".#..#..#.",
            ".#.###.#.",
            ".#.###.#.",
            ".#.....#.",
            ".#######.",
            "#########",
        };

        // 냄새가 시작되는 공장
        private static readonly string[] FactoryRows =
        {
            ".....##..##..",
            "...##..##....",
            ".............",
            "..##.........",
            "..##.........",
            "..##..#..#..#",
            "..##.##.##.##",
            "#############",
            "##..#..#..#.#",
            "#############",
            "#############",
        };

        [Header("그림")]
        [Tooltip("지도 그림 칸")]
        [SerializeField] private RawImage _map;
        [Tooltip("지도 그림의 한 변 도트 수")]
        [SerializeField, Min(16)] private int _mapPixels = 120;
        [Tooltip("목록의 단서 앞에 놓는 무늬 칸. 단서 순서대로 쓴다")]
        [SerializeField] private RawImage[] _swatches = new RawImage[0];
        [Tooltip("무늬 칸의 한 변 도트 수. 칸의 크기를 이 수로 나눈 것이 한 도트다")]
        [SerializeField, Min(5)] private int _swatchPixels = 7;

        [Header("바탕")]
        [SerializeField] private Color _groundColor = Color.black;
        [Tooltip("점선으로 그리는 길")]
        [SerializeField] private Color _streetColor = new Color(0.26f, 0.26f, 0.26f);
        [Tooltip("강의 바탕")]
        [SerializeField] private Color _riverColor = new Color(0.12f, 0.12f, 0.12f);
        [Tooltip("강의 물결과 강둑")]
        [SerializeField] private Color _waveColor = new Color(0.36f, 0.36f, 0.36f);

        [Header("단서")]
        [Tooltip("켠 단서 범위의 무늬")]
        [SerializeField] private Color _rangeColor = new Color(0.45f, 0.45f, 0.45f);
        [Tooltip("켠 단서 범위의 테두리")]
        [SerializeField] private Color _rangeEdgeColor = new Color(0.72f, 0.72f, 0.72f);
        [Tooltip("켠 단서의 범위가 모두 겹치는 곳")]
        [SerializeField] private Color _overlapColor = new Color(0.72f, 0.855f, 0.925f);
        [Tooltip("단서의 출처(종탑, 철길, 공장)")]
        [SerializeField] private Color _landmarkColor = new Color(0.55f, 0.55f, 0.55f);
        [Tooltip("단서를 켜거나 가리켰을 때의 출처")]
        [SerializeField] private Color _litLandmarkColor = Color.white;
        [Tooltip("켜지 않은 단서의 목록 무늬")]
        [SerializeField] private Color _swatchColor = new Color(0.55f, 0.55f, 0.55f);
        [Tooltip("켠 단서의 목록 무늬 바탕")]
        [SerializeField] private Color _litSwatchColor = Color.white;

        [Header("장소")]
        [Tooltip("장소 번호 딱지")]
        [SerializeField] private Color _placeColor = Color.white;
        [Tooltip("수사관이 다녀와 아무것도 없던 장소의 딱지")]
        [SerializeField] private Color _checkedColor = new Color(0.5f, 0.5f, 0.5f);
        [Tooltip("가리킨 장소의 테두리")]
        [SerializeField] private Color _hoverColor = Color.white;
        [Tooltip("고른 장소의 테두리")]
        [SerializeField] private Color _selectColor = new Color(0.72f, 0.855f, 0.925f);
        [Tooltip("고른 장소의 테두리가 켜지고 꺼지는 간격(초)")]
        [SerializeField, Min(0.05f)] private float _blinkSeconds = 0.4f;

        private Texture2D _texture;
        private Texture2D[] _swatchTextures;
        private Color32[] _pixels;
        private CrowCase _case;
        private bool[] _shownClues;
        private bool[] _checked;
        private bool _hasClues;
        private int _selectedPlace = NONE;
        private int _hoveredPlace = NONE;
        private int _hoveredClue = NONE;
        private bool _blinks;
        private bool _ringOn = true;
        private float _timer;

        void Awake()
        {
            _texture = NewTexture(_mapPixels);
            _pixels = new Color32[_mapPixels * _mapPixels];
            _map.texture = _texture;
            _swatchTextures = new Texture2D[_swatches.Length];
            for (int i = 0; i < _swatches.Length; i++) _swatches[i].texture = _swatchTextures[i] = NewTexture(_swatchPixels);
        }

        void OnDestroy()
        {
            Destroy(_texture);
            foreach (Texture2D texture in _swatchTextures) Destroy(texture);
        }

        void Update()
        {
            if (!_blinks) return;
            _timer += Time.deltaTime;
            if (_timer < _blinkSeconds) return;
            _timer = 0f;
            _ringOn = !_ringOn;
            PaintMap();
        }

        /// <summary>
        /// 지도와 목록의 단서 무늬를 지금 상태로 다시 그린다. 고른 장소가 바뀌면 깜빡임을 켜진 때부터 다시 시작한다.
        /// crowCase, hasClues(단서가 왔는지), shownClues(켠 단서), checkedPlaces(다녀온 장소), selectedPlace, blinks(고른 테두리가 깜빡일지)를 사용하며, 지도와 무늬 그림을 바꾼다.
        /// </summary>
        public void Paint(CrowCase crowCase, bool hasClues, bool[] shownClues, bool[] checkedPlaces, int selectedPlace, bool blinks)
        {
            if (selectedPlace != _selectedPlace || !blinks)
            {
                _ringOn = true;
                _timer = 0f;
            }
            _case = crowCase;
            _hasClues = hasClues;
            _shownClues = shownClues;
            _checked = checkedPlaces;
            _selectedPlace = selectedPlace;
            _blinks = blinks && hasClues && selectedPlace != NONE;
            PaintMap();
            for (int i = 0; i < _swatches.Length; i++)
            {
                _swatches[i].enabled = hasClues && i < crowCase.Clues.Length;
                if (_swatches[i].enabled) PaintSwatch(i);
            }
        }

        /// <summary>
        /// 목록에서 가리킨 장소와 단서를 정한다. 다음에 그릴 때 장소는 테두리가 생기고 단서의 출처는 밝아진다.
        /// place, clue(번호, 없으면 -1)를 사용하며, _hoveredPlace와 _hoveredClue를 바꾼다.
        /// </summary>
        public void SetHover(int place, int clue)
        {
            _hoveredPlace = place;
            _hoveredClue = clue;
        }

        /// <summary>
        /// 목록에서 단서 하나의 무늬 칸을 놓는다. 무늬 칸이 모자라면 건너뛴다.
        /// clue(단서 번호), world(칸 가운데의 월드 위치)를 사용하며, 무늬 칸의 위치를 바꾼다.
        /// </summary>
        public void PlaceSwatch(int clue, Vector3 world)
        {
            if (clue < _swatches.Length) _swatches[clue].rectTransform.position = world;
        }

        /// <summary>
        /// 도트가 번지지 않는 빈 그림을 만든다.
        /// size(한 변 도트 수)를 사용하며, 새 그림을 반환한다.
        /// </summary>
        private static Texture2D NewTexture(int size) =>
            new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        /// <summary>
        /// 지도를 그린다. 땅과 범위 위에 단서의 출처, 장소의 딱지, 가리키거나 고른 테두리를 차례로 얹는다.
        /// 사건과 켠 단서, 다녀온 장소, 고르거나 가리킨 것을 사용하며, _pixels와 지도 그림을 바꾼다.
        /// </summary>
        private void PaintMap()
        {
            int shown = 0;
            foreach (bool on in _shownClues) if (on) shown++;
            for (int y = 0; y < _mapPixels; y++)
                for (int x = 0; x < _mapPixels; x++) _pixels[y * _mapPixels + x] = GroundAt(x, y, shown);

            for (int i = 0; i < _case.Clues.Length; i++)
                DrawLandmark(_case.Clues[i], _shownClues[i] || i == _hoveredClue ? _litLandmarkColor : _landmarkColor);
            if (_hasClues)
            {
                for (int i = 0; i < _case.Places.Length; i++) DrawTag(i);
                // 테두리는 이웃한 딱지에 가리지 않게 맨 나중에 두른다.
                if (_hoveredPlace != NONE && _hoveredPlace != _selectedPlace) DrawRing(_hoveredPlace, 1, _hoverColor);
                if (_selectedPlace != NONE && _ringOn) DrawRing(_selectedPlace, 2, _selectColor);
            }
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        /// <summary>
        /// 지도 한 도트의 바탕색을 구한다. 강과 길 위에 켠 단서의 무늬와 테두리를 얹고, 켠 단서가 둘 이상이면 모두 겹친 곳을 따로 칠한다.
        /// x, y(도트 자리), shown(켠 단서 수)과 사건의 단서를 사용하며, 도트 색을 반환한다.
        /// </summary>
        private Color GroundAt(int x, int y, int shown)
        {
            Color color = TerrainAt(x, y);
            if (shown == 0) return color;

            int inside = 0;
            bool pattern = false;
            bool edge = false;
            for (int i = 0; i < _shownClues.Length; i++)
            {
                if (!_shownClues[i] || !IsInside(i, x, y)) continue;
                inside++;
                pattern |= IsPattern(i, x, y, MAP_LINE_GAP);
                // 이웃 도트 하나라도 범위 밖이면 테두리다.
                edge |= !IsInside(i, x + 1, y) || !IsInside(i, x - 1, y) || !IsInside(i, x, y + 1) || !IsInside(i, x, y - 1);
            }
            if (inside == 0) return color;
            if (inside == shown && shown > 1) return edge || ((x + y) & 1) == 0 ? _overlapColor : _groundColor;
            if (edge) return _rangeEdgeColor;
            return pattern ? _rangeColor : color;
        }

        /// <summary>
        /// 단서가 없을 때의 땅 색을 구한다. 강은 물결과 강둑이 있고, 길은 한 칸씩 띄운 점선이다.
        /// x, y(도트 자리)와 바탕 색을 사용하며, 도트 색을 반환한다.
        /// </summary>
        private Color TerrainAt(int x, int y)
        {
            Vector2 uv = ToMap(x, y);
            float river = 0.32f + 0.08f * Mathf.Sin(uv.x * 7f) + 0.04f * Mathf.Sin(uv.x * 17f + 1f);
            float fromBank = 0.035f - Mathf.Abs(uv.y - river);
            if (fromBank > 0f)
            {
                if (fromBank < 1f / _mapPixels) return _waveColor;
                // 물결은 강을 따라 흐르게 강 가운데에서 잰 높이로 찍는다.
                int row = Mathf.RoundToInt((uv.y - river) * _mapPixels);
                int phase = (x + row * 4 + 64) % 8;
                bool wave = row % 2 == 0 && phase < 3;
                return wave ? _waveColor : _riverColor;
            }
            bool street = x % 20 == 10 && (y & 1) == 0 || y % 17 == 6 && (x / 20) % 3 != 1 && (x & 1) == 0;
            return street ? _streetColor : _groundColor;
        }

        /// <summary>
        /// 단서 범위의 무늬가 찍히는 도트인지 구한다. 첫째 단서는 점, 둘째는 가로줄, 셋째는 빗금이고 넷째부터 되풀이한다.
        /// clue(단서 번호), x, y(도트 자리), lineGap(가로줄의 간격)을 사용하며, 찍히면 true를 반환한다.
        /// </summary>
        private static bool IsPattern(int clue, int x, int y, int lineGap)
        {
            switch (clue % PATTERN_COUNT)
            {
                case 0: return (x & 1) == 0 && (y & 1) == 0;
                case 1: return y % lineGap == 0;
                default: return (x + y) % 3 == 0;
            }
        }

        /// <summary>
        /// 지도의 한 도트가 단서의 범위 안인지 구한다.
        /// clue(단서 번호), x, y(도트 자리)와 사건을 사용하며, 안이면 true를 반환한다.
        /// </summary>
        private bool IsInside(int clue, int x, int y) => _case.Clues[clue].Contains(ToMap(x, y));

        /// <summary>
        /// 목록의 단서 무늬 칸을 그린다. 켜지 않은 단서는 어두운 바탕에 무늬를, 켠 단서는 밝은 바탕에 무늬를 뒤집어 그린다.
        /// clue(단서 번호), _shownClues와 무늬 색을 사용하며, 그 칸의 그림을 바꾼다.
        /// </summary>
        private void PaintSwatch(int clue)
        {
            bool on = _shownClues[clue];
            Texture2D texture = _swatchTextures[clue];
            int last = _swatchPixels - 1;
            for (int y = 0; y <= last; y++)
                for (int x = 0; x <= last; x++)
                {
                    bool border = x == 0 || y == 0 || x == last || y == last;
                    bool ink = border || IsPattern(clue, x, y, SWATCH_LINE_GAP) != on;
                    texture.SetPixel(x, y, ink ? on ? _litSwatchColor : _swatchColor : _groundColor);
                }
            texture.Apply(false);
        }

        /// <summary>
        /// 단서 범위의 출처를 지도에 그린다. 원은 종탑, 띠는 길을 따라가는 철길, 부채꼴은 공장이다.
        /// clue(단서), color를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void DrawLandmark(MapClue clue, Color color)
        {
            switch (clue.Shape)
            {
                case ClueShape.Band:
                    DrawRails(clue.Path, color);
                    break;
                case ClueShape.Fan:
                    DrawSprite(FactoryRows, ToPixel(clue.Center) + clue.IconOffset, color);
                    break;
                default:
                    DrawSprite(TowerRows, ToPixel(clue.Center) + clue.IconOffset, color);
                    break;
            }
        }

        /// <summary>
        /// 길을 따라 두 줄 철길과 침목을 그린다. 아래의 무늬와 섞이지 않게 철길 폭만큼 바탕을 먼저 비운다.
        /// path(지도 위 점들, 0~1), color를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void DrawRails(Vector2[] path, Color color)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int walked = 0;
                for (int i = 1; i < path.Length; i++)
                {
                    Vector2 from = path[i - 1] * (_mapPixels - 1);
                    Vector2 to = path[i] * (_mapPixels - 1);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y))));
                    // 가로로 뻗은 길은 위아래로, 세로로 뻗은 길은 좌우로 폭을 벌려야 줄에 빈 도트가 생기지 않는다.
                    Vector2Int side = Mathf.Abs(to.x - from.x) >= Mathf.Abs(to.y - from.y) ? Vector2Int.up : Vector2Int.right;
                    for (int step = 0; step < steps; step++, walked++)
                    {
                        Vector2Int at = Vector2Int.RoundToInt(Vector2.Lerp(from, to, (float)step / steps));
                        bool tie = walked % 4 == 0;
                        for (int d = -3; d <= 3; d++)
                        {
                            bool rail = d == 1 || d == -1 || tie && Mathf.Abs(d) <= 2;
                            if (pass == 0) SetPixel(at + side * d, _groundColor);
                            else if (rail) SetPixel(at + side * d, color);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 글자로 적은 그림을 찍는다. 아래의 무늬와 섞이지 않게 그림 둘레 한 칸을 바탕색으로 먼저 비운다.
        /// rows(위에서부터의 줄, #이 찍히는 칸), center(가운데 도트), color를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void DrawSprite(string[] rows, Vector2Int center, Color color)
        {
            Vector2Int corner = center + new Vector2Int(-rows[0].Length / 2, rows.Length / 2);
            for (int pass = 0; pass < 2; pass++)
                for (int row = 0; row < rows.Length; row++)
                    for (int x = 0; x < rows[row].Length; x++)
                    {
                        if (rows[row][x] != '#') continue;
                        Vector2Int at = corner + new Vector2Int(x, -row);
                        if (pass == 0) FillBox(at, 1, 1, _groundColor);
                        else SetPixel(at, color);
                    }
        }

        /// <summary>
        /// 장소 하나의 번호 딱지를 그린다. 밝은 네모에 어두운 숫자이고, 다녀온 장소는 어두운 네모에 흐린 숫자다.
        /// place(장소 번호), _checked와 장소 색을 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void DrawTag(int place)
        {
            Vector2Int at = ToPixel(_case.Places[place].Position);
            int half = TagHalfWidth(place);
            bool wasChecked = _checked[place];
            Color color = wasChecked ? _checkedColor : _placeColor;
            FillBox(at, half + 1, TAG_HALF_HEIGHT + 1, _groundColor);
            FillBox(at, half, TAG_HALF_HEIGHT, color);
            if (wasChecked) FillBox(at, half - 1, TAG_HALF_HEIGHT - 1, _groundColor);
            DrawNumber(at + new Vector2Int(2 - half, -2), place + 1, wasChecked ? color : _groundColor);
        }

        /// <summary>
        /// 장소의 번호 딱지 둘레에 한 칸 띄워 테두리를 두른다.
        /// place(장소 번호), thickness(테두리 두께 칸 수), color를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void DrawRing(int place, int thickness, Color color)
        {
            Vector2Int at = ToPixel(_case.Places[place].Position);
            int inX = TagHalfWidth(place) + 1;
            int inY = TAG_HALF_HEIGHT + 1;
            for (int dy = -inY - thickness; dy <= inY + thickness; dy++)
                for (int dx = -inX - thickness; dx <= inX + thickness; dx++)
                    if (Mathf.Abs(dx) > inX || Mathf.Abs(dy) > inY) SetPixel(at + new Vector2Int(dx, dy), color);
        }

        /// <summary>
        /// 번호의 자릿수에 맞는 딱지의 반쪽 너비를 구한다.
        /// place(장소 번호)를 사용하며, 가운데에서 바깥 칸까지의 칸 수를 반환한다.
        /// </summary>
        private static int TagHalfWidth(int place) => TAG_HALF_WIDTH + ((place + 1).ToString().Length - 1) * 2;

        /// <summary>
        /// 3x5 숫자로 수를 찍는다. 숫자 사이는 한 칸 띄운다.
        /// at(첫 숫자의 왼쪽 아래 도트), number, color, DigitRows를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void DrawNumber(Vector2Int at, int number, Color color)
        {
            string digits = number.ToString();
            for (int d = 0; d < digits.Length; d++)
            {
                int[] rows = DigitRows[digits[d] - '0'];
                for (int row = 0; row < rows.Length; row++)
                    for (int bit = 0; bit < 3; bit++)
                        // 그림의 y는 아래에서 위로 늘므로 위 줄을 가장 높은 도트에 둔다.
                        if ((rows[row] & (4 >> bit)) != 0) SetPixel(at + new Vector2Int(d * 4 + bit, 4 - row), color);
            }
        }

        /// <summary>
        /// 가운데에서 정한 칸만큼 뻗은 네모를 칠한다.
        /// at, halfX, halfY(가운데에서 바깥 칸까지의 칸 수), color를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void FillBox(Vector2Int at, int halfX, int halfY, Color color)
        {
            for (int dy = -halfY; dy <= halfY; dy++)
                for (int dx = -halfX; dx <= halfX; dx++) SetPixel(at + new Vector2Int(dx, dy), color);
        }

        /// <summary>
        /// 도트 자리를 지도 위 자리(0~1)로 바꾼다. 도트의 가운데를 잰다.
        /// x, y(도트 자리)와 _mapPixels를 사용하며, 지도 위 자리를 반환한다.
        /// </summary>
        private Vector2 ToMap(int x, int y) => new Vector2((x + 0.5f) / _mapPixels, (y + 0.5f) / _mapPixels);

        /// <summary>
        /// 지도 위 자리(0~1)를 도트 자리로 바꾼다.
        /// position과 _mapPixels를 사용하며, 도트 자리를 반환한다.
        /// </summary>
        private Vector2Int ToPixel(Vector2 position) => new Vector2Int(
            Mathf.Clamp(Mathf.RoundToInt(position.x * (_mapPixels - 1)), 0, _mapPixels - 1),
            Mathf.Clamp(Mathf.RoundToInt(position.y * (_mapPixels - 1)), 0, _mapPixels - 1));

        /// <summary>
        /// 지도 안의 도트 하나를 칠한다. 지도 밖이면 건너뛴다.
        /// at(도트 자리), color, _mapPixels를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void SetPixel(Vector2Int at, Color color)
        {
            if (at.x < 0 || at.y < 0 || at.x >= _mapPixels || at.y >= _mapPixels) return;
            _pixels[at.y * _mapPixels + at.x] = color;
        }
    }
}

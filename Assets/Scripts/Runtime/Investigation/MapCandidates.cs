using System;
using System.Collections.Generic;

using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>사진마다 있을 만한 범위를 관할도에 흩어 칠한 뒤 앞 사진과 겹치지 않는 곳을 지워 좁히고, 끝까지 남은 곳에 꽂은 후보 가운데 하나를 고르게 한다.</summary>
    public sealed class MapCandidates : MonoBehaviour
    {
        private const int NONE = -1;
        // 지우는 시간 가운데 조각 하나의 색이 바뀌어 있는 비율
        private const float ERASE_FLASH = 0.2f;

        /// <summary>후보 하나를 보여 주는 시설 기록 줄</summary>
        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private Button _row;
            [SerializeField] private GameObject _rowMark;
            [SerializeField] private TMP_Text _name;
            [SerializeField] private TMP_Text _record;
            [SerializeField] private TMP_Text _state;

            /// <summary>number번째 후보의 문구 key와 구역 block, 선택 여부 chosen, 수색 여부 searched, 조작 가능 여부 usable을 표시한다.</summary>
            internal void Show(int number, LocalizedString key, LocalizedString record, string block, LocalizedString searchedLabel, bool chosen, bool searched, bool usable)
            {
                _name.text = number + "   " + key.GetLocalizedString();
                _record.text = record.GetLocalizedString();
                _state.text = searched ? searchedLabel.GetLocalizedString() : block;
                _name.color = _record.color = _state.color = chosen ? Color.white : Color.black;
                _rowMark.SetActive(chosen);
                _row.interactable = usable && !searched;
            }
        }

        /// <summary>한 구역을 가리키는 큰 지도와 작은 지도의 핀</summary>
        [Serializable]
        private sealed class Pin
        {
            [Tooltip("관할도 구역. 예: B7")]
            [SerializeField] private string _block;
            [SerializeField] private MapPin _large;
            [SerializeField] private MapPin _small;

            internal string Block => _block;

            /// <summary>두 지도의 핀을 상태 state와 번호 number로 바꾼다. usable이 참이면 큰 지도의 핀을 누를 수 있다.</summary>
            internal void Show(MapPin.State state, string number, bool usable)
            {
                _large.Show(state, number, usable);
                _small.Show(state, number, false);
            }
        }

        /// <summary>눈 하나의 범위와 검색 진행, 고르거나 수색한 후보</summary>
        private sealed class Board
        {
            // 사진마다 점 하나가 범위의 테두리에서 들어온 깊이와 칠하는 차례, 지우는 차례.
            internal float[][] Depths { get; set; }
            internal float[][] Orders { get; set; }
            internal float[][] Erases { get; set; }
            internal float Elapsed { get; set; }
            internal bool Searching { get; set; }
            internal bool Final { get; set; }
            internal int Pick { get; set; } = NONE;
            internal HashSet<int> Searched { get; } = new HashSet<int>();
        }

        [Header("후보")]
        [SerializeField] private LocalizedString _searchedLabel;
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private GameObject _panel;
        [Tooltip("사건의 후보와 같은 순서")]
        [SerializeField] private Entry[] _entries;
        [Tooltip("후보가 있는 구역마다 하나씩")]
        [SerializeField] private Pin[] _pins;

        [Header("지도 표시")]
        [SerializeField] private RawImage _overlay;
        [SerializeField] private RawImage _preview;
        [Tooltip("관할도의 열과 행 수")]
        [SerializeField] private Vector2Int _blocks = new Vector2Int(12, 9);
        [Tooltip("시신을 찾은 구역의 색")]
        [SerializeField] private Color32 _siteColor = new Color32(232, 32, 32, 200);

        [Tooltip("범위를 그리는 구역 한 칸의 점 수")]
        [SerializeField, Range(4, 36)] private int _dotsPerBlock = 24;
        [Tooltip("두 사진의 범위가 겹쳐 남는 곳의 색")]
        [SerializeField] private Color32 _overlapColor = new Color32(0, 150, 255, 180);
        [Tooltip("한 사진의 범위에만 든 곳의 색")]
        [SerializeField] private Color32 _outsideColor = new Color32(0, 150, 255, 75);
        [Tooltip("겹치지 않아 지워지는 순간의 색")]
        [SerializeField] private Color32 _eraseColor = new Color32(90, 90, 105, 170);
        [Tooltip("범위의 테두리 색")]
        [SerializeField] private Color32 _edgeColor = new Color32(0, 90, 220, 255);
        [Tooltip("테두리의 두께. 구역 한 칸이 1이다")]
        [SerializeField, Min(0f)] private float _edgeWidth = 0.08f;

        [Header("검색 연출")]
        [Tooltip("큰 지도에서 검색하는 동안 보이는 진행 막대")]
        [SerializeField] private GameObject _progressBar;
        [SerializeField] private Image _progressFill;
        [Tooltip("사진 한 장의 범위를 모두 칠하는 시간")]
        [SerializeField, Min(0.1f)] private float _sweepSeconds = 1.4f;
        [Tooltip("앞 사진과 겹치지 않는 범위를 모두 지우는 시간. 첫 사진에는 지울 것이 없다")]
        [SerializeField, Min(0.1f)] private float _eraseSeconds = 1f;
        [Tooltip("범위를 다 칠한 뒤와 다 지운 뒤에 멈추는 시간")]
        [SerializeField, Min(0f)] private float _holdSeconds = 0.4f;
        [Tooltip("핀을 하나 꽂고 다음 핀을 꽂기까지의 시간")]
        [SerializeField, Min(0.01f)] private float _pinSeconds = 0.25f;
        private Texture2D _texture;
        private Color32[] _dots;
        private readonly CaseStates<Board> _boards = new CaseStates<Board>();

        internal event Action Changed;

        private IdentityCase Case => _calendar.Current.Identity;
        private Board Now => _boards.Of(_calendar.Current);
        internal bool Picked => Now.Pick != NONE;
        internal string Block => Picked ? Case.BlockOf(Now.Pick) : null;
        internal bool Searching => Now.Searching;
        internal bool Final => Now.Final;
        internal int Count => Case.CandidateCount;
        internal float Progress => Mathf.Clamp01(Now.Elapsed / (RangesEnd + Count * _pinSeconds));
        /// <summary>지금 범위를 칠하거나 지우는 사진의 번호. 범위를 모두 좁혀 핀을 꽂는 중이면 사진 수와 같다.</summary>
        internal int Photo
        {
            get
            {
                int photo = 0;
                while (photo < Case.RangeCount && Now.Elapsed >= StartOf(photo + 1)) photo++;
                return photo;
            }
        }
        private float RangesEnd => StartOf(Case.RangeCount);

        /// <summary>검색을 시작하고 사진 번호 photo의 범위를 칠하기까지의 시간을 반환한다. 첫 사진은 지우는 시간이 없다.</summary>
        private float StartOf(int photo) => photo == 0 ? 0f
            : photo * (_sweepSeconds + _holdSeconds) + (photo - 1) * (_eraseSeconds + _holdSeconds);

        /// <summary>두 지도에 함께 쓰는 텍스처를 준비한다. 지도 화면이 꺼져 있어도 처음 쓸 때 한 번 실행된다.</summary>
        private void Initialize()
        {
            Vector2Int size = _blocks * _dotsPerBlock;
            _dots = new Color32[size.x * size.y];
            _texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Bilinear;
            _texture.wrapMode = TextureWrapMode.Clamp;
            _overlay.texture = _preview.texture = _texture;
        }

        /// <summary>관할도의 점마다 지금 보는 사건의 사진별 범위의 깊이와 차례를 재어 board에 둔다.</summary>
        private void Measure(Board board)
        {
            board.Depths = new float[Case.RangeCount][];
            board.Orders = new float[Case.RangeCount][];
            board.Erases = new float[Case.RangeCount][];
            for (int photo = 0; photo < Case.RangeCount; photo++)
            {
                float[] depths = board.Depths[photo] = new float[_dots.Length];
                float[] orders = board.Orders[photo] = new float[_dots.Length];
                float[] erases = board.Erases[photo] = new float[_dots.Length];
                for (int dot = 0; dot < _dots.Length; dot++)
                    depths[dot] = Case.RangeDepth(photo, PointOf(dot), out orders[dot], out erases[dot]);
            }
        }

        void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }

        /// <summary>index번째 후보를 고른다. 이미 고른 후보이면 해제한다.</summary>
        public void Choose(int index)
        {
            if (Now.Searched.Contains(index)) return;
            Now.Pick = Now.Pick == index ? NONE : index;
            Changed?.Invoke();
        }

        /// <summary>고른 후보를 수색한 곳으로 남기고 선택을 풀어 해당 핀과 목록에 수색 표시를 남긴다.</summary>
        internal void MarkSearched()
        {
            Now.Searched.Add(Now.Pick);
            Now.Pick = NONE;
        }

        /// <summary>고른 후보를 해제한다. restart가 참이면 수색한 기록도 지운다.</summary>
        internal void Clear(bool restart)
        {
            Now.Pick = NONE;
            if (restart) Now.Searched.Clear();
        }

        /// <summary>첫 사진의 범위부터 칠하기 시작한다.</summary>
        internal void Search()
        {
            Now.Elapsed = 0f;
            Now.Searching = true;
        }

        /// <summary>검색 시간을 seconds만큼 진행한다. 범위를 모두 칠하고 마지막 핀까지 꽂아 검색을 마치면 참을 반환한다.</summary>
        internal bool Advance(float seconds)
        {
            Now.Elapsed += seconds;
            if (Progress < 1f) return false;
            Now.Searching = false;
            Now.Final = true;
            return true;
        }

        /// <summary>지금까지 칠한 범위와 꽂은 핀을 두 지도에 그리고 진행 막대를 채운다. 시설 기록을 보일지는 listed, 고를 수 있는지는 usable로 정한다. site가 있으면 시신을 찾은 곳만 칠한다.</summary>
        internal void Show(bool listed, bool usable, string site)
        {
            if (_texture == null) Initialize();
            if (Now.Depths == null) Measure(Now);
            _panel.SetActive(listed);
            // 사진 보기에서는 그 자리에 작은 지도가 있으므로 큰 지도가 열려 있을 때만 막대를 보인다.
            _progressBar.SetActive(Searching && isActiveAndEnabled);
            _progressFill.fillAmount = Progress;
            for (int i = 0; i < _entries.Length; i++)
                _entries[i].Show(i + 1, Case.CandidateKey(i), Case.CandidateRecord(i), Case.BlockOf(i), _searchedLabel, Now.Pick == i, Now.Searched.Contains(i), usable);
            foreach (Pin pin in _pins) ShowPin(pin, usable && Final, site);
            Paint(site);
        }

        /// <summary>핀 pin의 구역이 이미 꽂은 후보인지, 골랐거나 수색했는지에 맞춰 핀을 바꾼다. site가 있으면 그 구역의 핀만 또렷하게 남긴다.</summary>
        private void ShowPin(Pin pin, bool usable, string site)
        {
            int candidate = _entries.Length - 1;
            while (candidate >= 0 && Case.BlockOf(candidate) != pin.Block) candidate--;
            // 핀은 범위를 모두 칠한 순간부터 후보 번호 순서로 하나씩 꽂힌다.
            bool placed = candidate >= 0 && (Final || (Searching && Now.Elapsed >= RangesEnd + candidate * _pinSeconds));
            MapPin.State state = MapPin.State.Found;
            if (!placed) state = MapPin.State.Hidden;
            else if (site != null) state = pin.Block == site ? MapPin.State.Found : MapPin.State.Faded;
            else if (Now.Pick == candidate) state = MapPin.State.Picked;
            else if (Now.Searched.Contains(candidate)) state = MapPin.State.Searched;
            pin.Show(state, placed ? (candidate + 1).ToString() : "", usable);
        }

        /// <summary>텍스처의 점 번호 dot을 관할도의 왼쪽 위가 0이고 구역 한 칸이 1인 자리로 바꿔 반환한다.</summary>
        private Vector2 PointOf(int dot)
        {
            int width = _blocks.x * _dotsPerBlock;
            // 텍스처는 아래 줄부터 저장하므로 위아래를 뒤집는다.
            return new Vector2((dot % width + 0.5f) / _dotsPerBlock, _blocks.y - (dot / width + 0.5f) / _dotsPerBlock);
        }

        /// <summary>점마다 범위가 겹친 정도에 맞는 색을 두 지도에 칠한다. 구역 이름 site가 있으면 그 구역만 칠하고 나머지는 비운다.</summary>
        private void Paint(string site)
        {
            int count = Final ? Case.RangeCount : Searching ? Photo : 0;
            float time = Now.Elapsed - StartOf(count);
            float sweep = time / _sweepSeconds;
            float erase = count == 0 ? 0f : (time - _sweepSeconds - _holdSeconds) / _eraseSeconds;
            Board board = Now;
            for (int dot = 0; dot < _dots.Length; dot++)
            {
                if (site == null) _dots[dot] = RangeColor(board, dot, count, sweep, erase);
                else
                {
                    Vector2 point = PointOf(dot);
                    bool inside = (int)point.x == site[0] - 'A' && (int)point.y == site[1] - '1';
                    _dots[dot] = inside ? _siteColor : (Color32)Color.clear;
                }
            }
            _texture.SetPixels32(_dots);
            _texture.Apply(false);
        }

        /// <summary>범위 board에서 점 dot의 색을 반환한다. 앞 사진 count장을 거쳐 남은 곳에, sweep만큼 칠하고 erase만큼 지운 다음 사진의 범위를 겹친다. 진행률은 0에서 1까지이고, 양쪽에 다 든 곳만 지워지지 않는다.</summary>
        private Color32 RangeColor(Board board, int dot, int count, float sweep, float erase)
        {
            if (!board.Searching && !board.Final) return Color.clear;
            float kept = float.MaxValue;
            for (int photo = 0; photo < count; photo++) kept = Mathf.Min(kept, board.Depths[photo][dot]);
            bool before = count > 0 && kept >= 0f;
            if (count == Case.RangeCount) return !before ? (Color32)Color.clear : kept < _edgeWidth ? _edgeColor : _overlapColor;
            float depth = board.Depths[count][dot];
            bool now = depth >= 0f && board.Orders[count][dot] <= sweep;
            if (!before && !now) return Color.clear;
            if (before && now) return Mathf.Min(kept, depth) < _edgeWidth ? _edgeColor : _overlapColor;
            if (erase > 0f)
            {
                // 조각마다 차례가 오면 잠깐 색이 바뀌었다가 사라진다.
                float left = board.Erases[now ? count : 0][dot] * (1f - ERASE_FLASH) + ERASE_FLASH - erase;
                if (left <= 0f) return Color.clear;
                if (left <= ERASE_FLASH) return _eraseColor;
            }
            return (now ? depth : kept) < _edgeWidth ? _edgeColor : _outsideColor;
        }
    }
}

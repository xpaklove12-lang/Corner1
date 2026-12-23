using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>받은 사진과 맞는 구역을 관할도에서 하나씩 검색해 핀으로 추려내고, 마지막 후보의 시설 기록 가운데 하나를 고르게 한다.</summary>
    public sealed class MapCandidates : MonoBehaviour
    {
        private const int NONE = -1;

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
            internal void Show(int number, string key, string block, bool chosen, bool searched, bool usable)
            {
                _name.text = number + "   " + Strings.Get(key);
                _record.text = Strings.Get(key + ".record");
                _state.text = searched ? Strings.Get("case.searched") : block;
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

        [Header("후보")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private GameObject _panel;
        [Tooltip("사건의 후보와 같은 순서")]
        [SerializeField] private Entry[] _entries;
        [Tooltip("사진과 맞을 수 있는 구역마다 하나씩")]
        [SerializeField] private Pin[] _pins;

        [Header("지도 표시")]
        [SerializeField] private RawImage _overlay;
        [SerializeField] private RawImage _preview;
        [Tooltip("관할도의 열과 행 수")]
        [SerializeField] private Vector2Int _blocks = new Vector2Int(12, 9);
        [Tooltip("시신을 찾은 구역의 색")]
        [SerializeField] private Color32 _siteColor = new Color32(232, 32, 32, 200);

        [Header("검색 연출")]
        [Tooltip("남은 구역을 모두 살피는 시간")]
        [SerializeField, Min(0.1f)] private float _searchSeconds = 2.4f;
        [Tooltip("지금 살피는 구역의 색")]
        [SerializeField] private Color32 _checkColor = new Color32(0, 70, 220, 210);
        private Texture2D _texture;
        private bool[] _open;
        private int[] _order;
        private int _checked;
        private int _photos;
        private bool _last;
        private float _elapsed;
        private bool[] _searched;
        private int _pick = NONE;

        internal event Action Changed;

        private IdentityCase Case => _calendar.Today.Identity;
        internal bool Picked => _pick != NONE;
        internal string Block => Picked ? Case.BlockOf(_pick) : null;
        internal int Remaining { get; private set; }
        internal bool Searching { get; private set; }
        internal int Searched { get; private set; }
        internal bool Final { get; private set; }
        internal float Progress => Mathf.Clamp01(_elapsed / _searchSeconds);

        /// <summary>구역 하나가 한 점인 지도 텍스처와 빈 수색 기록을 준비한다. 지도 화면이 꺼져 있어도 처음 쓸 때 한 번 실행된다.</summary>
        private void Initialize()
        {
            _searched = new bool[_entries.Length];
            _open = new bool[_blocks.x * _blocks.y];
            _texture = new Texture2D(_blocks.x, _blocks.y, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Point;
            _texture.wrapMode = TextureWrapMode.Clamp;
            _overlay.texture = _preview.texture = _texture;
        }

        void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }

        /// <summary>index번째 후보를 고른다. 이미 고른 후보이면 해제한다.</summary>
        public void Choose(int index)
        {
            _pick = _pick == index ? NONE : index;
            Changed?.Invoke();
        }

        /// <summary>고른 후보를 수색한 곳으로 남겨 다시 고르지 못하게 한다.</summary>
        internal void MarkSearched() => _searched[_pick] = true;

        /// <summary>고른 후보를 해제한다. restart가 참이면 수색한 기록도 지운다.</summary>
        internal void Clear(bool restart)
        {
            _pick = NONE;
            if (restart) Array.Clear(_searched, 0, _searched.Length);
        }

        /// <summary>첫 검색에서는 모든 구역을, 그 뒤로는 핀이 꽂힌 구역을 섞은 순서로 살피기 시작한다. 받은 사진 수 photos로 견주고, 마지막 사진이면 last가 참이다.</summary>
        internal void Search(int photos, bool last)
        {
            _photos = photos;
            _last = last;
            _checked = 0;
            _elapsed = 0f;
            _order = new int[Searched == 0 ? _open.Length : Remaining];
            int count = 0;
            for (int block = 0; block < _open.Length; block++)
                if (Searched == 0 || _open[block]) _order[count++] = block;
            for (int i = count - 1; i > 0; i--)
            {
                int other = UnityEngine.Random.Range(0, i + 1);
                (_order[i], _order[other]) = (_order[other], _order[i]);
            }
            Searching = true;
        }

        /// <summary>검색 시간을 seconds만큼 진행해 그동안 살핀 구역 가운데 사진과 맞는 곳만 후보로 남긴다. 검색을 마치면 참을 반환한다.</summary>
        internal bool Advance(float seconds)
        {
            _elapsed += seconds;
            int reach = Mathf.Min(_order.Length, Mathf.CeilToInt(_order.Length * _elapsed / _searchSeconds));
            for (; _checked < reach; _checked++)
            {
                int block = _order[_checked];
                bool match = Case.Matches(NameOf(block), _photos, _last);
                if (match == _open[block]) continue;
                _open[block] = match;
                Remaining += match ? 1 : -1;
            }
            if (_elapsed < _searchSeconds) return false;
            Searching = false;
            Searched = _photos;
            Final = _last;
            return true;
        }

        /// <summary>지금까지 추린 구역에 핀을 꽂고, 마지막 검색을 마쳤으면 핀에 후보의 번호를 적는다. 시설 기록을 보일지는 listed, 고를 수 있는지는 usable로 정한다. site가 있으면 시신을 찾은 곳으로 칠한다.</summary>
        internal void Show(bool listed, bool usable, string site)
        {
            if (_texture == null) Initialize();
            _panel.SetActive(listed);
            for (int i = 0; i < _entries.Length; i++)
                _entries[i].Show(i + 1, Case.CandidateKey(i), Case.BlockOf(i), _pick == i, _searched[i], usable);
            foreach (Pin pin in _pins) ShowPin(pin, usable && Final, site);
            Paint(site);
        }

        /// <summary>핀 pin의 구역이 후보인지, 골랐거나 수색했는지에 맞춰 핀을 바꾼다. site가 있으면 그 구역의 핀만 또렷하게 남긴다.</summary>
        private void ShowPin(Pin pin, bool usable, string site)
        {
            int candidate = _entries.Length - 1;
            while (candidate >= 0 && Case.BlockOf(candidate) != pin.Block) candidate--;
            MapPin.State state = MapPin.State.Found;
            if (!_open[(pin.Block[1] - '1') * _blocks.x + pin.Block[0] - 'A']) state = MapPin.State.Hidden;
            else if (site != null) state = pin.Block == site ? MapPin.State.Found : MapPin.State.Faded;
            else if (candidate >= 0 && _pick == candidate) state = MapPin.State.Picked;
            else if (candidate >= 0 && _searched[candidate]) state = MapPin.State.Searched;
            pin.Show(state, Final ? (candidate + 1).ToString() : "", usable);
        }

        /// <summary>왼쪽 위에서부터 센 구역 번호 block의 이름을 반환한다.</summary>
        private string NameOf(int block) => $"{(char)('A' + block % _blocks.x)}{block / _blocks.x + 1}";

        /// <summary>검색 중이면 지금 살피는 구역을, 구역 이름 site가 있으면 그곳을 칠하고 나머지는 비운다.</summary>
        private void Paint(string site)
        {
            int current = Searching && _checked > 0 ? _order[_checked - 1] : NONE;
            for (int block = 0; block < _open.Length; block++)
            {
                Color32 color = block == current ? _checkColor : (Color32)Color.clear;
                if (NameOf(block) == site) color = _siteColor;
                _texture.SetPixel(block % _blocks.x, _blocks.y - 1 - block / _blocks.x, color);
            }
            _texture.Apply(false);
        }
    }
}

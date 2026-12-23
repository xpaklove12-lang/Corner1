using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>카테고리마다 고른 조건에 맞지 않는 구역을 관할도에서 어둡게 덮는다.</summary>
    public sealed class MapConditions : MonoBehaviour
    {
        private const int NONE = -1;

        /// <summary>조건 단추 하나의 글과 선택 표시</summary>
        [Serializable]
        private sealed class Option
        {
            [SerializeField] private string _key;
            [SerializeField] private Button _button;
            [SerializeField] private TMP_Text _text;
            [SerializeField] private GameObject _mark;

            /// <summary>선택 여부 chosen과 조작 가능 여부 usable을 단추에 표시한다.</summary>
            internal void Show(bool chosen, bool usable)
            {
                _text.text = Strings.Get(_key);
                _text.color = chosen ? Color.white : Color.black;
                _mark.SetActive(chosen);
                _button.interactable = usable;
            }
        }

        /// <summary>한 번에 하나만 고르는 조건 묶음과 구역마다의 값</summary>
        [Serializable]
        private sealed class Category
        {
            [SerializeField] private Option[] _options;
            [Tooltip("1행부터 한 줄씩. 글자 하나가 A열부터의 구역이고, 숫자는 그 구역에 맞는 조건의 순서(0부터)다")]
            [SerializeField] private string[] _districts;

            internal Option[] Options => _options;

            /// <summary>열 column, 행 row의 구역에 맞는 조건의 순서를 반환한다.</summary>
            internal int ValueAt(int column, int row) => _districts[row][column] - '0';
        }

        [Header("조건")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private Category[] _categories;

        [Header("지도 표시")]
        [SerializeField] private RawImage _overlay;
        [SerializeField] private RawImage _preview;
        [Tooltip("관할도의 열과 행 수")]
        [SerializeField] private Vector2Int _blocks = new Vector2Int(12, 9);
        [Tooltip("조건에 맞지 않는 구역을 덮는 색")]
        [SerializeField] private Color32 _shade = new Color32(18, 26, 44, 170);
        [Tooltip("시신을 찾은 구역의 색")]
        [SerializeField] private Color32 _siteColor = new Color32(232, 32, 32, 200);
        private Texture2D _texture;
        private int[] _picks;

        internal event Action Changed;

        internal int Count => _categories.Length;
        internal int Chosen { get; private set; }
        internal int Remaining { get; private set; }
        internal bool Complete => Chosen == Count;

        /// <summary>구역 하나가 한 점인 지도 텍스처와 빈 선택을 준비한다. 지도 화면이 꺼져 있어도 처음 쓸 때 한 번 실행된다.</summary>
        private void Initialize()
        {
            _picks = new int[_categories.Length];
            Array.Fill(_picks, NONE);
            _texture = new Texture2D(_blocks.x, _blocks.y, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Point;
            _texture.wrapMode = TextureWrapMode.Clamp;
            _overlay.texture = _preview.texture = _texture;
        }

        void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }

        /// <summary>모든 카테고리의 조건을 이어 센 순서 index의 조건을 고른다. 이미 고른 조건이면 해제한다.</summary>
        public void Choose(int index)
        {
            int category = 0;
            while (index >= _categories[category].Options.Length) index -= _categories[category++].Options.Length;
            _picks[category] = _picks[category] == index ? NONE : index;
            Changed?.Invoke();
        }

        /// <summary>조건 칸을 보일지 visible, 고칠 수 있는지 usable로 정하고 지도를 다시 칠한다. site가 있으면 그 구역을 시신을 찾은 곳으로 표시한다.</summary>
        internal void Show(bool visible, bool usable, string site)
        {
            if (_texture == null) Initialize();
            _panel.SetActive(visible);
            Chosen = 0;
            for (int i = 0; i < _categories.Length; i++)
            {
                if (_picks[i] != NONE) Chosen++;
                Option[] options = _categories[i].Options;
                for (int option = 0; option < options.Length; option++) options[option].Show(_picks[i] == option, usable);
            }
            Paint(site);
        }

        /// <summary>고른 조건에 모두 맞는 구역만 밝게 남기고 그 수를 Remaining에 저장한다. 구역 이름 site가 있으면 따로 칠한다.</summary>
        private void Paint(string site)
        {
            Remaining = 0;
            for (int row = 0; row < _blocks.y; row++)
            for (int column = 0; column < _blocks.x; column++)
            {
                bool open = true;
                for (int i = 0; i < _categories.Length; i++)
                    open &= _picks[i] == NONE || _categories[i].ValueAt(column, row) == _picks[i];
                if (open) Remaining++;
                bool found = site != null && column == site[0] - 'A' && row == site[1] - '1';
                _texture.SetPixel(column, _blocks.y - 1 - row, found ? _siteColor : open ? Color.clear : _shade);
            }
            _texture.Apply(false);
        }
    }
}

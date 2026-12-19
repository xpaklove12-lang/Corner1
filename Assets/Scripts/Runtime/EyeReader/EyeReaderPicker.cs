using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 명단 창 맨 위의 카테고리 칸들. 칸을 누르면 고를 수 있는 값이 아래로 펼쳐지고, 맨 위의 값을 고르면 그 카테고리를 비운다.
    /// 무엇을 골랐는지는 기억하지 않고, 고른 값을 명단 화면에 알려 준다.
    /// </summary>
    public class EyeReaderPicker : MonoBehaviour
    {
        private const int NONE = -1;

        /// <summary>카테고리 한 칸. 위에 카테고리 이름, 아래에 고른 값이 나온다</summary>
        [Serializable]
        private class Cell
        {
            [Tooltip("누를 수 있는 영역이자 칸의 바탕")]
            [SerializeField] private Image _back;
            [SerializeField] private TMP_Text _label;
            [SerializeField] private TMP_Text _value;

            public Image Back => _back;
            public TMP_Text Label => _label;
            public TMP_Text Value => _value;
        }

        /// <summary>펼친 목록의 한 줄</summary>
        [Serializable]
        private class Option
        {
            [Tooltip("누를 수 있는 영역이자 줄의 바탕")]
            [SerializeField] private Image _back;
            [SerializeField] private TMP_Text _text;

            public Image Back => _back;
            public TMP_Text Text => _text;
        }

        [Header("연결")]
        [Tooltip("카테고리와 고를 수 있는 값을 읽는 실종자 명단")]
        [SerializeField] private PassengerManifest _manifest;
        [Tooltip("카테고리 칸. 실종자 명단의 카테고리 순서대로 둔다")]
        [SerializeField] private Cell[] _cells = new Cell[0];
        [Tooltip("누른 칸 아래에 펼쳐지는 목록의 바탕. 다른 글보다 앞에 그려야 한다")]
        [SerializeField] private RectTransform _list;
        [Tooltip("목록의 줄. 값이 가장 많은 카테고리의 값 수보다 하나 많아야 한다")]
        [SerializeField] private Option[] _options = new Option[0];

        [Header("문구")]
        [Tooltip("카테고리를 비워 둘 때의 글")]
        [SerializeField, SceneText] private string _unpickedLabel;

        [Header("색")]
        [SerializeField] private Color _ink = new Color(0.86f, 0.89f, 0.9f);
        [Tooltip("비워 둔 칸의 글자색")]
        [SerializeField] private Color _unpickedInk = new Color(0.86f, 0.89f, 0.9f, 0.4f);
        [Tooltip("검색에 들어가며 빛나는 칸의 글자색")]
        [SerializeField] private Color _glowInk = new Color(0.04f, 0.04f, 0.04f);
        [SerializeField] private Color _idleBack = new Color(1f, 1f, 1f, 0.08f);
        [SerializeField] private Color _hoverBack = new Color(1f, 1f, 1f, 0.22f);
        [Tooltip("목록을 펼친 칸과, 목록에서 지금 골라 둔 값의 바탕")]
        [SerializeField] private Color _openBack = new Color(1f, 1f, 1f, 0.32f);
        [Tooltip("검색에 들어가며 빛나는 칸의 바탕")]
        [SerializeField] private Color _glowBack = new Color(0.9f, 0.93f, 0.94f);
        [Tooltip("기계에 눈이 없어 값을 고를 수 없을 때 칸 전체를 흐리게 하는 비율. 1이면 흐려지지 않는다")]
        [SerializeField, Range(0f, 1f)] private float _lockedAlpha = 0.45f;

        // 목록을 펼친 카테고리 번호. 닫혀 있으면 -1이다.
        private int _open = NONE;

        /// <summary>목록이 펼쳐져 있는지</summary>
        public bool IsOpen => _open != NONE;

        /// <summary>
        /// 칸의 이름과 고른 값을 현재 언어로 쓴다.
        /// picks(카테고리마다 고른 값 번호, 비웠으면 -1)를 사용하며, 칸과 펼친 목록의 글을 바꾼다.
        /// </summary>
        public void Show(int[] picks)
        {
            for (int i = 0; i < _cells.Length; i++)
            {
                PassengerManifest.Category category = _manifest.Categories[i];
                _cells[i].Label.text = Strings.Scene(category.Label);
                _cells[i].Value.text = Strings.Scene(picks[i] == NONE ? _unpickedLabel : category.Options[picks[i]]);
            }
            WriteList();
        }

        /// <summary>
        /// 펼친 목록을 닫는다.
        /// 입력값은 없으며, _open과 목록의 표시 여부를 바꾼다.
        /// </summary>
        public void Close()
        {
            _open = NONE;
            _list.gameObject.SetActive(false);
        }

        /// <summary>
        /// 누른 것을 읽어 목록을 펼치거나 닫고, 목록에서 값을 골랐으면 알려 준다.
        /// ray(마우스 광선)를 사용하며, category와 option(비우기를 골랐으면 -1)에 고른 것을 쓰고 골랐으면 true를 반환한다.
        /// </summary>
        public bool Press(Ray ray, out int category, out int option)
        {
            category = _open;
            int line = OptionAt(ray);
            option = line - 1;
            if (line != NONE)
            {
                Close();
                return true;
            }
            int cell = CellAt(ray);
            bool opens = cell != NONE && cell != _open;
            if (opens || IsOpen) GameSound.Play(SoundCue.Select);
            if (opens)
            {
                _open = cell;
                WriteList();
            }
            else Close();
            return false;
        }

        /// <summary>
        /// 칸과 목록의 색을 칠한다. 값을 고를 수 없으면 칸을 흐리게 한다.
        /// picks, locked(고를 수 없는지), ray(가리킬 수 없을 때는 null), glow(값을 고른 칸이 검색에 들어가며 빛나는지)를 사용하며, 칸과 줄의 바탕색과 글자색을 바꾼다.
        /// </summary>
        public void Paint(int[] picks, bool locked, Ray? ray, bool glow)
        {
            int line = ray.HasValue ? OptionAt(ray.Value) : NONE;
            int cell = ray.HasValue && line == NONE ? CellAt(ray.Value) : NONE;
            Color dim = new Color(1f, 1f, 1f, locked ? _lockedAlpha : 1f);
            for (int i = 0; i < _cells.Length; i++)
            {
                bool glows = glow && picks[i] != NONE;
                _cells[i].Back.color = dim * (glows ? _glowBack : i == _open ? _openBack : i == cell ? _hoverBack : _idleBack);
                _cells[i].Label.color = dim * (glows ? _glowInk : _unpickedInk);
                _cells[i].Value.color = dim * (glows ? _glowInk : picks[i] == NONE ? _unpickedInk : _ink);
            }
            if (!IsOpen) return;
            for (int i = 0; i < _options.Length; i++)
                _options[i].Back.color = i == line ? _hoverBack : i == picks[_open] + 1 ? _openBack : Color.clear;
        }

        /// <summary>
        /// 카테고리 칸이 놓인 자리를 다른 오브젝트의 좌표로 구한다.
        /// category(카테고리 번호)와 space(좌표의 기준)를 사용하며, 네모를 반환한다.
        /// </summary>
        public Rect AreaOf(int category, Transform space)
        {
            RectTransform cell = _cells[category].Back.rectTransform;
            Vector2 min = space.InverseTransformPoint(cell.TransformPoint(cell.rect.min));
            Vector2 max = space.InverseTransformPoint(cell.TransformPoint(cell.rect.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// 펼친 카테고리의 값들을 누른 칸 바로 아래에 쓴다. 닫혀 있으면 목록을 숨긴다.
        /// _open과 명단의 카테고리를 사용하며, 목록의 자리와 크기, 줄의 글과 표시 여부를 바꾼다.
        /// </summary>
        private void WriteList()
        {
            _list.gameObject.SetActive(IsOpen);
            if (!IsOpen) return;
            string[] values = _manifest.Categories[_open].Options;
            for (int i = 0; i < _options.Length; i++)
            {
                bool used = i <= values.Length;
                _options[i].Back.gameObject.SetActive(used);
                if (used) _options[i].Text.text = Strings.Scene(i == 0 ? _unpickedLabel : values[i - 1]);
            }
            RectTransform cell = _cells[_open].Back.rectTransform;
            _list.anchoredPosition = cell.anchoredPosition + Vector2.down * cell.rect.height;
            _list.sizeDelta = new Vector2(cell.rect.width, _options[0].Back.rectTransform.rect.height * (values.Length + 1));
        }

        /// <summary>
        /// 마우스가 가리킨 카테고리 칸을 찾는다. 펼친 목록에 가려진 칸은 찾지 않는다.
        /// ray를 사용하며, 카테고리 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int CellAt(Ray ray)
        {
            if (IsOpen && EyeReaderScreen.Hits(_list, ray)) return NONE;
            for (int i = 0; i < _cells.Length; i++)
                if (EyeReaderScreen.Hits(_cells[i].Back.rectTransform, ray)) return i;
            return NONE;
        }

        /// <summary>
        /// 마우스가 가리킨 목록의 줄을 찾는다.
        /// ray를 사용하며, 줄 번호(닫혀 있거나 없으면 -1)를 반환한다.
        /// </summary>
        private int OptionAt(Ray ray)
        {
            if (!IsOpen) return NONE;
            for (int i = 0; i <= _manifest.Categories[_open].Options.Length; i++)
                if (EyeReaderScreen.Hits(_options[i].Back.rectTransform, ray)) return i;
            return NONE;
        }
    }
}

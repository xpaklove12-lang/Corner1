using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>사건 하나의 시신에서 나온 물건을 골라 앞뒷면을 크게 보는 컴퓨터 창.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class BelongingsWindow : MonoBehaviour
    {
        /// <summary>물건 하나의 축소 그림과 이름, 선택 테두리</summary>
        [Serializable]
        private sealed class Slot
        {
            [SerializeField] private GameObject _root;
            [SerializeField] private RawImage _picture;
            [SerializeField] private AspectRatioFitter _fit;
            [SerializeField] private TMP_Text _name;
            [SerializeField] private Image _border;

            /// <summary>물건이 없는 칸을 숨긴다.</summary>
            internal void Hide() => _root.SetActive(false);

            /// <summary>그림 picture와 이름 name을 칸에 넣고 테두리를 border로 칠한다.</summary>
            internal void Show(Texture picture, string name, Color border)
            {
                _root.SetActive(true);
                _picture.texture = picture;
                _fit.aspectRatio = (float)picture.width / picture.height;
                _name.text = name;
                _border.color = border;
            }
        }

        [Header("현지화 문구")]
        [Tooltip("창 제목. {0}에 작업 표시줄의 짧은 이름이 들어간다")]
        [SerializeField] private LocalizedString _textBelongingsTitle;
        [SerializeField] private LocalizedString _textBelongingsFront;
        [SerializeField] private LocalizedString _textBelongingsBack;

        [Header("물건 고르기")]
        [SerializeField] private RectTransform _content;
        [Tooltip("물건이 하나일 때 큰 그림과 설명에 돌려줄 선택 칸의 폭. 0이면 접지 않는다.")]
        [SerializeField, Min(0f)] private float _singleItemExpansion;
        [Tooltip("위에서부터 물건 순서대로 놓은 칸")]
        [SerializeField] private Slot[] _slots;
        [SerializeField] private Color _pickedBorder = new Color32(0, 44, 149, 255);
        [SerializeField] private Color _plainBorder = new Color32(165, 170, 177, 255);

        [Header("큰 그림")]
        [SerializeField] private RawImage _picture;
        [SerializeField] private AspectRatioFitter _fit;

        [Header("글과 단추")]
        [Tooltip("창 제목. 눈이 여럿인 날에는 어느 사건의 소지품인지 번호가 붙는다")]
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _note;
        [SerializeField] private TMP_Text _flipLabel;

        private CaseFile _file;
        private int _picked;
        private bool _back;
        private bool _listHidden;

        internal RawImage Picture => _picture;
        internal CaseDay Case => _file.Case;
        internal string ShortName => _file.ShortName;
        internal DesktopWindow Window => GetComponent<DesktopWindow>();

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        /// <summary>파일 file이 속한 사건의 소지품을 보여 준다. 다른 사건으로 바뀌면 첫 물건의 앞면부터 보여 준다.</summary>
        internal void Show(CaseFile file)
        {
            if (Case == file.Case) return;
            _file = file;
            bool hide = _singleItemExpansion > 0f && Case.Belongings.Length == 1;
            if (_listHidden != hide)
            {
                _content.offsetMin += Vector2.right * (hide ? -_singleItemExpansion : _singleItemExpansion);
                _listHidden = hide;
            }
            Pick(0);
        }

        /// <summary>칸 번호 index의 물건을 골라 앞면을 보여 준다.</summary>
        public void Pick(int index)
        {
            _picked = index;
            _back = false;
            Refresh();
        }

        /// <summary>고른 물건을 뒤집어 반대쪽 면을 보여 준다.</summary>
        public void Flip()
        {
            _back = !_back;
            Refresh();
        }

        /// <summary>고른 물건과 보는 면에 맞춰 칸, 큰 그림, 글과 단추를 갱신한다.</summary>
        private void Refresh()
        {
            CaseDay.Belonging[] items = Case.Belongings;
            _title.text = _textBelongingsTitle.GetLocalizedString(ShortName);
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_listHidden && i < items.Length) _slots[i].Show(PicturePrinter.Of(items[i].Picture(false)), items[i].Name.GetLocalizedString(), i == _picked ? _pickedBorder : _plainBorder);
                else _slots[i].Hide();
            }
            CaseDay.Belonging item = items[_picked];
            // 그림에 적힌 글자는 지금 언어로 얹은 것을 받는다
            Texture picture = PicturePrinter.Of(item.Picture(_back));
            _picture.texture = picture;
            _fit.aspectRatio = (float)picture.width / picture.height;
            _name.text = item.Name.GetLocalizedString();
            _note.text = (_back ? item.BackNote : item.FrontNote).GetLocalizedString();
            _flipLabel.text = (_back ? _textBelongingsFront : _textBelongingsBack).GetLocalizedString();
        }
    }
}

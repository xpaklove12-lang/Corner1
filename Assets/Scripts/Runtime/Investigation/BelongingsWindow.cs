using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>사건 하나의 시신에서 나온 물건을 골라 앞뒷면을 크게 보고, 눈 사진과 견줘 눈의 주인을 밝히는 컴퓨터 창.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class BelongingsWindow : MonoBehaviour, IDropHandler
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
        [Tooltip("눈 사진과 견줄 수 있는 날의 안내")]
        [SerializeField] private LocalizedString _textTwinGuide;
        [SerializeField] private LocalizedString _textTwinWrong;
        [SerializeField] private LocalizedString _textTwinSame;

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

        [Header("눈 사진과 견주기")]
        [SerializeField] private EyePhotoWindow _folder;
        [SerializeField] private IdentityWindow _identity;
        [Tooltip("견주는 날에 눈 사진 폴더와 겹치지 않게 여는 창의 영역. 바탕 화면 가운데가 0이고 왼쪽 아래 좌표와 크기를 적는다")]
        [SerializeField] private Rect _twinFrame = new Rect(-476f, -276.5f, 590f, 585f);
        [Tooltip("견주는 날에 사용자가 바꾼 창 크기를 저장하는 이름")]
        [SerializeField] private string _twinFrameName = "유품 견주기";
        [Tooltip("큰 그림 위의 안내 띠. 견줄 물건이 있는 날에만 나온다")]
        [SerializeField] private GameObject _twinBar;
        [SerializeField] private TMP_Text _twinNote;
        [Tooltip("맞혔을 때 큰 그림을 덮고 두 물건을 나란히 보이는 묶음")]
        [SerializeField] private GameObject _twinView;
        [SerializeField] private RawImage _twinEye;
        [SerializeField] private RawImage _twinItem;
        [Tooltip("같은 물건이라고 알린 뒤 눈의 주인을 적을 때까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _nameSeconds = 1.6f;
        [Tooltip("눈의 주인을 적은 뒤 신원 기록표가 뜰 때까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _confirmSeconds = 2f;
        private bool _matched;
        private bool _named;
        private float _untilNext;
        private LocalizedString _twinMessage;

        private CaseFile _file;
        private int _picked;
        private bool _back;
        private bool _listHidden;

        internal CaseDay Case => _file.Case;
        internal string ShortName => _file.ShortName;
        internal DesktopWindow Window => GetComponent<DesktopWindow>();

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            if (!_matched || _untilNext <= 0f) return;
            _untilNext -= PauseClock.DeltaTime;
            if (_untilNext > 0f) return;
            if (_named)
            {
                _identity.ConfirmByBelonging();
                return;
            }
            _named = true;
            _untilNext = _confirmSeconds;
            GameSound.Play(SoundCue.SurveyWrite);
            Refresh();
        }

        /// <summary>
        /// 눈 사진 폴더에서 끌어다 놓은 사진을 지금 고른 물건과 견준다.
        /// 포인터 data가 끌고 온 사진을 사용하며, 같은 물건이 찍힌 사진이면 _matched를 켜고 아니면 안내를 바꾼다.
        /// </summary>
        public void OnDrop(PointerEventData data)
        {
            if (_matched || !Case.NamedByBelonging || data.pointerDrag == null || !data.pointerDrag.TryGetComponent(out EyePhotoFile file)) return;
            _matched = Case.Belongings[_picked].Twin.Accepts(_folder.All[file.Photo].Shot.Photo);
            _twinMessage = _matched ? null : _textTwinWrong;
            if (_matched)
            {
                _back = false;
                _untilNext = _nameSeconds;
            }
            GameSound.Play(_matched ? SoundCue.LookupDone : SoundCue.LookupFail);
            Refresh();
        }

        /// <summary>파일 file이 속한 사건의 소지품을 보여 준다. 다른 사건으로 바뀌면 첫 물건의 앞면부터 보여 준다.</summary>
        internal void Show(CaseFile file)
        {
            if (Case == file.Case) return;
            _file = file;
            if (Case.NamedByBelonging) Window.Reshape(_twinFrame, _twinFrameName);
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
            _twinMessage = null;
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
            ShowTwin(item);
        }

        /// <summary>
        /// 견주기 안내와 결과를 표시한다. 고른 물건 item의 눈 사진 자리와 그림 자리를 사용한다.
        /// 맞혔으면 두 물건을 나란히 보이고 같은 물건이라는 말과 눈의 주인을 차례로 적는다.
        /// </summary>
        private void ShowTwin(CaseDay.Belonging item)
        {
            // 맞힌 뒤에는 그 물건의 앞면에만 나란히 놓은 모습을 남긴다.
            bool compared = _matched && item.Twin.Exists && !_back;
            _twinBar.SetActive(Case.NamedByBelonging && (!_matched || compared));
            _twinView.SetActive(compared);
            if (!compared)
            {
                _twinNote.text = (_twinMessage ?? _textTwinGuide).GetLocalizedString();
                return;
            }
            CaseDay.Twin twin = item.Twin;
            _twinEye.texture = PicturePrinter.Of(twin.EyePhoto);
            // 눈 사진 재질은 색을 보여 줄 자리와 배율로 읽는다.
            _twinEye.color = new Color(twin.EyeCenter.x, twin.EyeCenter.y, 1f / twin.EyeZoom, 1f);
            _twinItem.texture = PicturePrinter.Of(item.Picture(false));
            _twinItem.uvRect = twin.Spot;
            string same = _textTwinSame.GetLocalizedString();
            _twinNote.text = _named ? same + "\n" + Case.Identity.OwnerNote.GetLocalizedString(Case.Identity.OwnerName) : same;
        }
    }
}

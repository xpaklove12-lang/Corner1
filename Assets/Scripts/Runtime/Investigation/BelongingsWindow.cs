using System;

using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>사건 하나의 시신에서 나온 물건을 골라 앞뒷면을 크게 보는 컴퓨터 창.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class BelongingsWindow : MonoBehaviour, IBeginDragHandler, IDragHandler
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
        [SerializeField] private LocalizedString _textBelongingsFront;
        [SerializeField] private LocalizedString _textBelongingsBack;
        [SerializeField] private LocalizedString _textFit;
        [SerializeField] private LocalizedString _textZoom;

        [Header("물건 고르기")]
        [Tooltip("위에서부터 물건 순서대로 놓은 칸")]
        [SerializeField] private Slot[] _slots;
        [SerializeField] private Color _pickedBorder = new Color32(0, 44, 149, 255);
        [SerializeField] private Color _plainBorder = new Color32(165, 170, 177, 255);

        [Header("큰 그림")]
        [Tooltip("그림이 넘치면 잘리는 틀")]
        [SerializeField] private RectTransform _frame;
        [Tooltip("확대하고 끌 때 움직이는 묶음. 큰 그림을 담는다")]
        [SerializeField] private RectTransform _mover;
        [SerializeField] private RawImage _picture;
        [SerializeField] private AspectRatioFitter _fit;
        [SerializeField, Min(1f)] private float _zoom = 2f;

        [Header("글과 단추")]
        [Tooltip("창 제목. 눈이 여럿인 날에는 어느 사건의 소지품인지 번호가 붙는다")]
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _note;
        [SerializeField] private TMP_Text _flipLabel;
        [SerializeField] private TMP_Text _zoomLabel;

        private CaseFile _file;
        private int _picked;
        private bool _back;
        private bool _zoomed;
        private bool _dragging;
        private Vector2 _grab;

        internal CaseDay Case => _file.Case;
        internal DesktopWindow Window => GetComponent<DesktopWindow>();

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        public void OnBeginDrag(PointerEventData data)
        {
            Vector2 pressed = data.pointerPressRaycast.screenPosition;
            _dragging = _zoomed && data.button == PointerEventData.InputButton.Left
                && RectTransformUtility.RectangleContainsScreenPoint(_frame, pressed, data.pressEventCamera);
            if (!_dragging) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_frame, pressed, data.pressEventCamera, out Vector2 start);
            _grab = _mover.anchoredPosition - start;
        }

        public void OnDrag(PointerEventData data)
        {
            if (!_dragging || !CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_frame, pixel, data.pressEventCamera, out Vector2 point)) return;
            // 확대한 그림이 틀보다 큰 만큼만 움직인다.
            Vector2 room = Vector2.Max(Vector2.zero, (_picture.rectTransform.rect.size * _zoom - _frame.rect.size) * .5f);
            Vector2 moved = point + _grab;
            _mover.anchoredPosition = new Vector2(Mathf.Clamp(moved.x, -room.x, room.x), Mathf.Clamp(moved.y, -room.y, room.y));
        }

        /// <summary>파일 file이 속한 사건의 소지품을 보여 준다. 다른 사건으로 바뀌면 첫 물건의 앞면부터 보여 준다.</summary>
        internal void Show(CaseFile file)
        {
            if (Case == file.Case) return;
            _file = file;
            Pick(0);
        }

        /// <summary>칸 번호 index의 물건을 골라 앞면을 기본 크기로 보여 준다.</summary>
        public void Pick(int index)
        {
            _picked = index;
            _back = false;
            _zoomed = false;
            Refresh();
        }

        /// <summary>고른 물건을 뒤집어 반대쪽 면을 기본 크기로 보여 준다.</summary>
        public void Flip()
        {
            _back = !_back;
            _zoomed = false;
            Refresh();
        }

        /// <summary>큰 그림을 확대하거나 기본 크기로 되돌린다.</summary>
        public void ToggleZoom()
        {
            _zoomed = !_zoomed;
            Refresh();
        }

        /// <summary>고른 물건과 보는 면, 확대 여부에 맞춰 칸, 큰 그림, 글과 단추를 갱신한다.</summary>
        private void Refresh()
        {
            CaseDay.Belonging[] items = Case.Belongings;
            _title.text = _file.ShortName;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (i < items.Length) _slots[i].Show(items[i].Picture(false), items[i].Name.GetLocalizedString(), i == _picked ? _pickedBorder : _plainBorder);
                else _slots[i].Hide();
            }
            CaseDay.Belonging item = items[_picked];
            Texture picture = item.Picture(_back);
            _picture.texture = picture;
            _fit.aspectRatio = (float)picture.width / picture.height;
            _mover.localScale = Vector3.one * (_zoomed ? _zoom : 1f);
            _mover.anchoredPosition = Vector2.zero;
            _name.text = item.Name.GetLocalizedString();
            _note.text = (_back ? item.BackNote : item.FrontNote).GetLocalizedString();
            _flipLabel.text = (_back ? _textBelongingsFront : _textBelongingsBack).GetLocalizedString();
            _zoomLabel.text = (_zoomed ? _textFit : _textZoom).GetLocalizedString();
        }
    }
}

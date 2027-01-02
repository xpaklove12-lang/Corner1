using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>눈 사진 폴더에 놓인 사진 한 장. 누른 것을 폴더에 알리고, 끌면 원본은 두고 복사본이 마우스를 따라간다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class EyePhotoFile : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("사진")]
        [SerializeField] private RawImage _picture;
        [Tooltip("끄는 동안 마우스를 따라가는 사진. 폴더의 모든 사진이 함께 쓴다")]
        [SerializeField] private RawImage _copy;
        private bool _dragging;

        internal event Action<EyePhotoFile> Clicked;

        /// <summary>폴더의 사진 목록에서 이 사진의 번호</summary>
        internal int Photo { get; private set; }
        /// <summary>지금 보이는 눈 사진. 단서 그림을 보이면 null이다</summary>
        internal CaseDay.Shot Shot { get; private set; }

        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() => Clicked?.Invoke(this));
        }

        void OnDisable() => Finish();

        /// <summary>눈 사진 shot을 판독 사진과 같은 자리와 배율로 보이고 shot과 목록의 번호 photo를 저장한다.</summary>
        internal void Show(CaseDay.Shot shot, int photo)
        {
            Photo = photo;
            Shot = shot;
            shot.Print(_picture);
        }

        /// <summary>눈 사진 shot에서 얻은 단서 그림을 보이고 목록의 번호 photo를 저장한다. 눈 사진과 구별되게 Shot은 비운다.</summary>
        internal void ShowClue(CaseDay.Shot shot, int photo)
        {
            Photo = photo;
            Shot = null;
            shot.PrintClue(_picture);
        }

        /// <summary>shown에 따라 자리는 그대로 둔 채 그림만 보이거나 숨긴다.</summary>
        internal void Reveal(bool shown) => _picture.enabled = shown;

        /// <summary>복사본을 맨 앞에 꺼내 포인터 data를 따라가게 한다. 놓을 때 누른 것으로 치지 않게 클릭을 취소한다.</summary>
        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            data.eligibleForClick = false;
            CrtPointer.BeginDrag(data);
            _dragging = true;
            _copy.texture = _picture.texture;
            _copy.color = _picture.color;
            _copy.transform.SetAsLastSibling();
            _copy.gameObject.SetActive(true);
            OnDrag(data);
        }

        /// <summary>복사본의 가운데를 포인터 data의 자리로 옮긴다.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (!_dragging || !CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            RectTransform area = (RectTransform)_copy.transform.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, pixel, data.pressEventCamera, out Vector2 point))
                _copy.rectTransform.localPosition = point;
        }

        /// <summary>끌기가 끝나면 복사본을 치운다. 칸에 넣는 일은 포인터 data를 받은 검색 창이 한다.</summary>
        public void OnEndDrag(PointerEventData data) => Finish();

        /// <summary>끄는 중이었으면 복사본을 숨기고 _dragging을 끈다.</summary>
        private void Finish()
        {
            if (!_dragging) return;
            _dragging = false;
            _copy.gameObject.SetActive(false);
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>소지품 창에 놓인 물건 하나. 대화 상대가 증거를 기다리는 동안 끌면 복사본이 마우스를 따라간다.</summary>
    public sealed class BelongingItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("물건")]
        [SerializeField] private BelongingsWindow _window;
        [SerializeField] private RawImage _picture;
        [Tooltip("물건 칸의 번호. 첫 칸이 1이고, 0이면 크게 보고 있는 물건이다")]
        [SerializeField, Min(0)] private int _slot;

        [Header("끌기")]
        [Tooltip("소지품을 받을 메신저")]
        [SerializeField] private CaseMessenger _messenger;
        [Tooltip("끄는 동안 마우스를 따라가는 그림. 모든 물건이 함께 쓴다")]
        [SerializeField] private RawImage _copy;

        /// <summary>소지품 목록에서 이 물건의 번호</summary>
        internal int Index => _slot == 0 ? _window.Picked : _slot - 1;
        /// <summary>지금 이 물건을 끄는 중인지</summary>
        internal bool Dragging { get; private set; }

        void OnDisable() => Finish();

        /// <summary>상대가 증거를 기다리면 복사본을 물건 그림의 비율로 맨 앞에 꺼내 포인터 data를 따라가게 한다. 놓을 때 누른 것으로 치지 않게 클릭을 취소한다.</summary>
        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || !_messenger.AsksProof) return;
            data.eligibleForClick = false;
            CrtPointer.BeginDrag(data);
            Dragging = true;
            Texture picture = _picture.texture;
            _copy.texture = picture;
            _copy.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _copy.rectTransform.rect.height * picture.width / picture.height);
            _copy.transform.SetAsLastSibling();
            _copy.gameObject.SetActive(true);
            OnDrag(data);
        }

        /// <summary>복사본의 가운데를 포인터 data의 자리로 옮긴다.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (!Dragging || !CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            RectTransform area = (RectTransform)_copy.transform.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, pixel, data.pressEventCamera, out Vector2 point))
                _copy.rectTransform.localPosition = point;
        }

        /// <summary>끌기가 끝나면 복사본을 치운다. 내는 일은 포인터 data를 받은 메신저가 한다.</summary>
        public void OnEndDrag(PointerEventData data) => Finish();

        /// <summary>끄는 중이었으면 복사본을 숨기고 Dragging을 끈다.</summary>
        private void Finish()
        {
            if (!Dragging) return;
            Dragging = false;
            _copy.gameObject.SetActive(false);
        }
    }
}

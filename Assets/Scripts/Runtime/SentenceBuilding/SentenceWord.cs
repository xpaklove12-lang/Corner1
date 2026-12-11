using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 기억 속을 떠다니는 단어 하나. 끄는 동안 마우스를 따라가고, 놓으면 아래에 무엇이 있었는지 알린다.
    /// 다른 단어와 만나 문장이 될지 튕길지는 판이 정한다.
    /// </summary>
    public class SentenceWord : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("연결")]
        [Tooltip("단어 글")]
        [SerializeField] private Text _label;
        [Tooltip("끄는 동안 클릭을 통과시켜 아래 단어를 찾게 한다")]
        [SerializeField] private CanvasGroup _group;

        [Header("크기")]
        [Tooltip("글 양옆 여백(픽셀). 잡을 수 있는 범위도 이만큼 넓어진다")]
        [SerializeField] private float _padding = 18f;

        private RectTransform _rect;
        private Vector2 _grabOffset;

        public RectTransform Rect => _rect;
        public string Text => _label.text;
        public Vector2 Velocity { get; set; }
        public bool Dragging { get; private set; }
        public bool Draggable { get; set; } = true;
        public event Action<SentenceWord, GameObject> Dropped;

        void Awake()
        {
            _rect = (RectTransform)transform;
        }

        void IBeginDragHandler.OnBeginDrag(PointerEventData eventData)
        {
            Dragging = Draggable;
            if (!Dragging) return;
            _group.blocksRaycasts = false;
            transform.SetAsLastSibling();
            _grabOffset = _rect.anchoredPosition - PointerInParent(eventData);
        }

        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            if (!Dragging) return;
            _rect.anchoredPosition = PointerInParent(eventData) + _grabOffset;
        }

        void IEndDragHandler.OnEndDrag(PointerEventData eventData)
        {
            if (!Dragging) return;
            Dragging = false;
            _group.blocksRaycasts = true;
            Dropped?.Invoke(this, eventData.pointerCurrentRaycast.gameObject);
        }

        /// <summary>
        /// 마우스 자리를 부모 안의 자리로 바꾼다.
        /// eventData의 화면 자리를 사용하며, 부모 기준 자리를 반환한다.
        /// </summary>
        private Vector2 PointerInParent(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)_rect.parent, eventData.position, eventData.pressEventCamera, out Vector2 local);
            return local;
        }

        /// <summary>
        /// 단어를 보이고 글을 바꾼 뒤 너비를 글에 맞춘다.
        /// text와 _padding을 사용하며, 활성 상태와 글, 너비를 바꾼다.
        /// </summary>
        public void Setup(string text)
        {
            gameObject.SetActive(true);
            _label.text = text;
            _rect.sizeDelta = new Vector2(_label.preferredWidth + _padding * 2f, _rect.sizeDelta.y);
        }
    }
}

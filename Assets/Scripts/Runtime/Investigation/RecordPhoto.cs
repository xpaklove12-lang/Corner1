using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>안구 기록 창과 경찰 자료 검색 창에서 끌어 칸에 넣는 눈 사진이나 단서 그림 한 장. 누르거나 놓은 것을 창에 알리고 자리는 창이 정한다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class RecordPhoto : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("사진")]
        [SerializeField] private RawImage _picture;
        private RectTransform _rect;
        private RectTransform _area;
        private Vector2 _home;
        private Vector2 _homeSize;
        private Vector2 _offset;
        private bool _dragging;

        /// <summary>사진을 누르고 끌 수 있는지. 끄면 그 자리에 붙은 그림으로만 보인다.</summary>
        internal bool Movable
        {
            set => enabled = GetComponent<Button>().enabled = value;
        }

        internal event Action<RecordPhoto> Clicked;
        internal event Action<RecordPhoto> Dropped;

        void Awake()
        {
            _rect = (RectTransform)transform;
            _area = (RectTransform)_rect.parent;
            _home = _rect.anchoredPosition;
            _homeSize = _rect.sizeDelta;
            GetComponent<Button>().onClick.AddListener(() => Clicked?.Invoke(this));
        }

        void OnDisable() => _dragging = false;

        /// <summary>눈 사진 shot을 판독 사진과 같은 자리와 배율로 보인다.</summary>
        internal void Show(CaseDay.Shot shot)
        {
            _picture.texture = PicturePrinter.Of(shot.Photo);
            // 사진 재질은 색을 보여 줄 자리와 배율로 읽는다.
            _picture.color = new Color(shot.Center.x, shot.Center.y, 1f / shot.Zoom, 1f);
        }

        /// <summary>눈 사진 shot 대신 거기서 얻은 단서 그림을 보인다.</summary>
        internal void ShowClue(CaseDay.Shot shot) => shot.PrintClue(_picture);

        /// <summary>사진을 칸 slot에 맞춰 넣는다. slot이 없으면 처음 자리와 크기로 돌려놓는다.</summary>
        internal void Place(RectTransform slot)
        {
            _rect.anchoredPosition = slot ? slot.anchoredPosition : _home;
            _rect.sizeDelta = slot ? slot.sizeDelta : _homeSize;
        }

        /// <summary>사진의 가운데가 칸 slot 위에 있는지 반환한다.</summary>
        internal bool IsOver(RectTransform slot)
        {
            Vector2 gap = _rect.anchoredPosition - slot.anchoredPosition;
            return Mathf.Abs(gap.x) <= slot.sizeDelta.x * 0.5f && Mathf.Abs(gap.y) <= slot.sizeDelta.y * 0.5f;
        }

        /// <summary>누른 위치 data와 사진 사이의 거리를 저장하고 사진을 맨 앞에 놓는다. 놓을 때 누른 것으로 치지 않게 클릭을 취소한다.</summary>
        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            data.eligibleForClick = false;
            CrtPointer.BeginDrag(data);
            _dragging = true;
            _offset = _rect.anchoredPosition - PointOf(data.pointerPressRaycast.screenPosition, data);
            transform.SetAsLastSibling();
            OnDrag(data);
        }

        /// <summary>포인터 data를 따라 사진을 옮기고 창의 가장자리에서 멈춘다.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (!_dragging || !CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            Vector2 point = PointOf(pixel, data) + _offset;
            Vector2 half = _rect.sizeDelta * 0.5f;
            _rect.anchoredPosition = new Vector2(
                Mathf.Clamp(point.x, half.x, _area.rect.width - half.x),
                Mathf.Clamp(point.y, half.y - _area.rect.height, -half.y));
        }

        /// <summary>끌던 사진을 놓고 창에 알린다.</summary>
        public void OnEndDrag(PointerEventData data)
        {
            if (!_dragging) return;
            _dragging = false;
            Dropped?.Invoke(this);
        }

        /// <summary>화면 좌표 screen을 사진이 놓인 영역의 좌표로 바꿔 반환한다. 카메라는 data의 것을 쓴다.</summary>
        private Vector2 PointOf(Vector2 screen, PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, screen, data.pressEventCamera, out Vector2 point);
            return point;
        }
    }
}

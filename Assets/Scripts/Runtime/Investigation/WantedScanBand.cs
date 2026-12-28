using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>어두운 사진을 누르거나 끄는 자리로 스캔 띠를 옮기고, 띠 안에만 같은 구도의 밝힌 사진을 보인다. 어두운 사진에 붙인다.</summary>
    public sealed class WantedScanBand : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        [Header("스캔 띠")]
        [Tooltip("띠 안에 밝힌 사진을 그리는 칸. 어두운 사진의 자식으로 둔다")]
        [SerializeField] private RawImage _band;
        [Tooltip("스캔할 때 띠에 쓰는 재질. 사진을 가공하는 동안에는 다른 재질로 바뀐다")]
        [SerializeField] private Material _scanMaterial;
        [Tooltip("사진 높이에 대한 띠의 높이")]
        [SerializeField, Range(0.05f, 1f)] private float _height = 0.2f;
        [Tooltip("처음 띠를 놓는 자리. 0이면 사진의 맨 아래, 1이면 맨 위")]
        [SerializeField, Range(0f, 1f)] private float _start = 1f;

        private RectTransform Area => (RectTransform)transform;

        /// <summary>띠에 보일 밝힌 사진 photo와 확대할 자리 view를 정하고 스캔할 때의 재질로 되돌린다.</summary>
        internal void Show(Texture photo, Color view)
        {
            _band.gameObject.SetActive(true);
            _band.material = _scanMaterial;
            _band.texture = photo;
            _band.color = view;
        }

        /// <summary>사진의 맨 위부터 amount(0~1)만큼을 띠로 덮어 재질 material로 가공한 사진 photo를 보인다. view는 확대할 자리이고, amount가 0이면 띠를 숨긴다.</summary>
        internal void Reveal(Texture photo, Color view, Material material, float amount)
        {
            _band.gameObject.SetActive(amount > 0f);
            _band.texture = photo;
            _band.color = view;
            _band.material = material;
            Cover(1f - amount, amount);
        }

        /// <summary>띠를 처음 자리로 되돌린다.</summary>
        internal void ResetPlace() => Place(_start);

        /// <summary>포인터 data가 왼쪽 단추로 누른 자리로 띠를 옮긴다.</summary>
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) Follow(data.pointerPressRaycast.screenPosition, data.pressEventCamera);
        }

        /// <summary>누른 채 움직이는 포인터 data를 띠가 따라가게 한다. 사진 밖으로 나가면 가장자리에서 멈춘다.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            if (CrtRaycaster.DragPoint(data, out Vector2 pixel)) Follow(pixel, data.pressEventCamera);
        }

        /// <summary>카메라 camera로 본 화면 위치 point의 높이에 띠의 가운데를 맞춘다.</summary>
        private void Follow(Vector2 point, Camera camera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, point, camera, out Vector2 local)) return;
            Place(Mathf.InverseLerp(Area.rect.yMin, Area.rect.yMax, local.y));
        }

        /// <summary>띠의 가운데를 사진 높이의 비율 middle에 놓는다. 띠는 사진 밖으로 나가지 않는다.</summary>
        private void Place(float middle)
        {
            Cover(Mathf.Clamp(middle - _height * 0.5f, 0f, 1f - _height), _height);
        }

        /// <summary>사진 높이의 비율로 bottom부터 height만큼을 띠로 덮고, 그 자리와 겹치는 사진의 부분을 보인다.</summary>
        private void Cover(float bottom, float height)
        {
            RectTransform band = _band.rectTransform;
            band.anchorMin = new Vector2(0f, bottom);
            band.anchorMax = new Vector2(1f, bottom + height);
            band.offsetMin = band.offsetMax = Vector2.zero;
            // 사진과 같은 좌표를 써야 두 사진의 도트가 어긋나지 않는다.
            _band.uvRect = new Rect(0f, bottom, 1f, height);
        }
    }
}

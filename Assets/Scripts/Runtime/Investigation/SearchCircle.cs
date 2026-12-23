using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>수사 지도를 누른 자리에 원을 놓아 수사팀이 수색할 범위를 정한다.</summary>
    public sealed class SearchCircle : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler, IPointerClickHandler
    {
        [Header("수색 범위")]
        [Tooltip("지도 전체를 덮고 누르는 입력을 받는 칸")]
        [SerializeField] private Graphic _surface;
        [Tooltip("수색 범위를 보여 주는 원. 폭이 수색 범위의 지름이다")]
        [SerializeField] private RawImage _circle;
        [Tooltip("관할도의 열과 행 수")]
        [SerializeField] private Vector2Int _blocks = new Vector2Int(12, 9);

        [Header("원의 모양")]
        [Tooltip("원의 지름을 나누는 픽셀 수")]
        [SerializeField, Min(8)] private int _pixels = 36;
        [SerializeField, Min(1)] private int _thickness = 2;
        [SerializeField] private Color32 _line = new Color32(0, 44, 149, 255);
        [SerializeField] private Color32 _fill = new Color32(0, 44, 149, 48);
        private Texture2D _texture;

        internal event Action Changed;

        internal bool Placed { get; private set; }

        internal string Block
        {
            get
            {
                Rect map = _surface.rectTransform.rect;
                Vector2 position = Rect.PointToNormalized(map, _circle.rectTransform.localPosition);
                int column = Mathf.Min((int)(position.x * _blocks.x), _blocks.x - 1);
                int row = Mathf.Min((int)((1f - position.y) * _blocks.y), _blocks.y - 1);
                return $"{(char)('A' + column)}{row + 1}";
            }
        }

        void Awake()
        {
            _texture = new Texture2D(_pixels, _pixels, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Point;
            _texture.wrapMode = TextureWrapMode.Clamp;
            float radius = _pixels * 0.5f;
            for (int y = 0; y < _pixels; y++)
            for (int x = 0; x < _pixels; x++)
            {
                float distance = new Vector2(x + 0.5f - radius, y + 0.5f - radius).magnitude;
                _texture.SetPixel(x, y, distance > radius ? Color.clear : distance > radius - _thickness ? _line : _fill);
            }
            _texture.Apply(false);
            _circle.texture = _texture;
        }

        void OnDestroy()
        {
            Destroy(_texture);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (Placed) return;
            Follow(eventData);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!Placed) _circle.enabled = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Follow(eventData);
            Placed = true;
            Changed?.Invoke();
        }

        /// <summary>지도를 눌러 원을 놓을 수 있는지를 aiming으로 정한다. 놓아 둔 원은 그대로 보인다.</summary>
        internal void SetAiming(bool aiming)
        {
            _surface.raycastTarget = aiming;
            if (!Placed && !aiming) _circle.enabled = false;
        }

        /// <summary>놓아 둔 원을 지운다.</summary>
        internal void Clear()
        {
            Placed = false;
            _circle.enabled = false;
        }

        /// <summary>구역 이름 block의 중심이 원 안에 들면 참을 반환한다.</summary>
        internal bool Covers(string block)
        {
            Vector2 position = new Vector2((block[0] - 'A' + 0.5f) / _blocks.x, 1f - (block[1] - '1' + 0.5f) / _blocks.y);
            Vector2 center = Rect.NormalizedToPoint(_surface.rectTransform.rect, position);
            float radius = _circle.rectTransform.rect.width * 0.5f;
            return ((Vector2)_circle.rectTransform.localPosition - center).sqrMagnitude <= radius * radius;
        }

        /// <summary>포인터 eventData의 위치로 원의 중심을 옮기고 원을 보여 준다.</summary>
        private void Follow(PointerEventData eventData)
        {
            Camera eventCamera = _surface.canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _surface.canvas.rootCanvas.worldCamera;
            RectTransform map = _surface.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(map, eventData.position, eventCamera, out Vector2 point)) return;
            _circle.rectTransform.localPosition = Rect.NormalizedToPoint(map.rect, Rect.PointToNormalized(map.rect, point));
            _circle.enabled = true;
        }
    }
}

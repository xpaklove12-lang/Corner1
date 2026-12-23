using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>단말 캔버스를 검사할 때만 유리의 픽셀 좌표를 사용한다.</summary>
    public sealed class CrtRaycaster : GraphicRaycaster
    {
        private CrtDisplay _display;

        protected override void Awake()
        {
            base.Awake();
            _display = GetComponent<CrtDisplay>();
        }

        /// <summary>포인터 data가 가리키는 유리 안에서만 그래픽을 검사하고 hits에 결과를 추가한다.</summary>
        public override void Raycast(PointerEventData data, List<RaycastResult> hits)
        {
            Vector2 original = data.position;
            if (!_display.TryPixel(original, out Vector2 pixel)) return;
            try
            {
                data.position = pixel;
                base.Raycast(data, hits);
            }
            finally
            {
                data.position = original;
            }
        }

        /// <summary>드래그 이벤트 data의 현재 위치를 단말 픽셀로 바꾸고 유리 안에 있는지 반환한다.</summary>
        internal static bool DragPoint(PointerEventData data, out Vector2 pixel)
        {
            pixel = data.position;
            return !(data.pointerPressRaycast.module is CrtRaycaster crt) ||
                crt._display.TryPixel(data.position, out pixel);
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    public sealed class CrtScrollRect : ScrollRect
    {
        /// <summary>누른 위치 data를 단말 픽셀로 변환해 대화 목록의 드래그 기준점을 저장한다.</summary>
        public override void OnBeginDrag(PointerEventData data)
        {
            Vector2 original = data.position;
            data.position = data.pointerPressRaycast.screenPosition;
            base.OnBeginDrag(data);
            data.position = original;
        }

        /// <summary>포인터 data가 유리 위를 움직이는 동안 단말 좌표로 스크롤 위치를 갱신한다.</summary>
        public override void OnDrag(PointerEventData data)
        {
            if (!CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            Vector2 original = data.position;
            data.position = pixel;
            base.OnDrag(data);
            data.position = original;
        }
    }
}

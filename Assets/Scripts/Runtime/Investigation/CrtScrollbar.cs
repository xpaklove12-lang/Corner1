using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    public sealed class CrtScrollbar : Scrollbar
    {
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

using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>곡면 모니터 안에서 누르고 끌 수 있는 조절 막대</summary>
    public sealed class CrtSlider : Slider
    {
        /// <summary>막대를 놓았을 때 알린다.</summary>
        internal event Action Released;

        /// <summary>누른 포인터 data를 단말 좌표로 바꿔 손잡이를 그 자리로 옮긴다.</summary>
        public override void OnPointerDown(PointerEventData data)
        {
            Vector2 original = data.position;
            data.position = data.pointerPressRaycast.screenPosition;
            base.OnPointerDown(data);
            data.position = original;
        }

        /// <summary>끄는 포인터 data를 단말 좌표로 바꿔 손잡이를 옮긴다.</summary>
        public override void OnDrag(PointerEventData data)
        {
            if (!CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            Vector2 original = data.position;
            data.position = pixel;
            base.OnDrag(data);
            data.position = original;
        }

        /// <summary>포인터 data의 왼쪽 단추를 놓으면 조절이 끝났음을 알린다.</summary>
        public override void OnPointerUp(PointerEventData data)
        {
            base.OnPointerUp(data);
            if (data.button == PointerEventData.InputButton.Left) Released?.Invoke();
        }
    }
}

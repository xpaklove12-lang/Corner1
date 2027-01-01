using System;

using UnityEngine;
using UnityEngine.EventSystems;

namespace EyeMaze
{
    /// <summary>크게 본 기사의 사진. 찾는 것이 아닌 곳을 누르면 누른 자리를 알린다.</summary>
    public sealed class NewsPhoto : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>누른 자리의 월드 좌표를 알린다.</summary>
        internal event Action<Vector3> Missed;

        /// <summary>포인터 data로 누른 자리를 월드 좌표로 바꿔 Missed로 알린다.</summary>
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)transform,
                data.pointerPressRaycast.screenPosition, data.pressEventCamera, out Vector3 point)) Missed?.Invoke(point);
        }
    }
}

using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 글을 넘기는 마우스 클릭을 가려낸다. 버튼처럼 누를 수 있는 UI 위의 클릭과 게임 화면 밖의 클릭은 뺀다.
    /// </summary>
    public static class AdvanceClick
    {
        private static readonly List<RaycastResult> _hits = new List<RaycastResult>();

        /// <summary>
        /// 이번 프레임에 글을 넘기는 왼쪽 클릭이 있었는지 확인한다.
        /// 마우스 위치와 EventSystem의 레이캐스트를 사용하며, 넘기기 클릭이면 true를 반환한다.
        /// </summary>
        public static bool PressedThisFrame()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return false;
            Vector2 position = mouse.position.ReadValue();
            return CameraAspectFit.InFrame(position) && !OverSelectable(position);
        }

        /// <summary>
        /// 화면의 position 자리 맨 위에 누를 수 있는 UI가 있는지 확인한다.
        /// position을 사용하며, 있으면 true를 반환한다.
        /// </summary>
        private static bool OverSelectable(Vector2 position)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            _hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = position }, _hits);
            return _hits.Count > 0 && _hits[0].gameObject.GetComponentInParent<Selectable>() != null;
        }
    }
}

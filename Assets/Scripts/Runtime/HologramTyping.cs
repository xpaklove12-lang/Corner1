using System.Collections.Generic;

using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 상담 기록 홀로그램에서 기록을 쓰는 입력을 읽는다. 새로 누른 키, 버튼이 아닌 곳의 클릭, 패드 A는 한 번에 정한 글자 수를 쓰고, 누르고 있으면 천천히 이어 쓴다.
    /// 글자를 실제로 쓰는 일은 홀로그램 창이 한다.
    /// </summary>
    public class HologramTyping
    {
        private float _holdTimer;
        private float _holdCarry;
        private bool _mouseTyping;

        /// <summary>
        /// 누름 상태를 처음으로 되돌린다. 창을 열 때 쓴다.
        /// 입력값은 없으며, 누른 시간, 이어 쓸 글자, 마우스로 쓰는 중인지를 바꾼다.
        /// </summary>
        public void Reset()
        {
            _holdTimer = 0f;
            _holdCarry = 0f;
            _mouseTyping = false;
        }

        /// <summary>
        /// 이번 프레임의 쓰기 입력을 읽는다. 새로 누르면 바로 쓸 글자 수를 돌려주고, 누르고 있으면 기다린 뒤 이어 쓸 글자를 모은다.
        /// dt, kb, pad, mouse, click(쓰기로 치는 마우스 클릭인지), charsPerPress, holdDelay, holdCharsPerSecond를 사용하며,
        /// 바로 쓸 글자 수(없으면 0)를 반환하고 누른 시간, 이어 쓸 글자, 마우스로 쓰는 중인지를 바꾼다.
        /// </summary>
        public int Read(float dt, Keyboard kb, Gamepad pad, Mouse mouse, bool click, int charsPerPress, float holdDelay, float holdCharsPerSecond)
        {
            bool press = false;
            if (kb != null)
            {
                foreach (KeyControl key in kb.allKeys)
                {
                    if (key == null || !key.wasPressedThisFrame || !TypingKey(key.keyCode)) continue;
                    press = true;
                    break;
                }
            }
            if (click)
            {
                press = true;
                _mouseTyping = true;
            }
            if (pad != null && pad.buttonSouth.wasPressedThisFrame) press = true;
            if (press)
            {
                _holdTimer = 0f;
                _holdCarry = 0f;
                return charsPerPress;
            }

            bool holding = false;
            if (kb != null)
            {
                foreach (KeyControl key in kb.allKeys)
                {
                    if (key == null || !key.isPressed || !TypingKey(key.keyCode)) continue;
                    holding = true;
                    break;
                }
            }
            if (mouse == null || !mouse.leftButton.isPressed) _mouseTyping = false;
            holding |= _mouseTyping || (pad != null && pad.buttonSouth.isPressed);
            if (!holding)
            {
                _holdTimer = 0f;
                _holdCarry = 0f;
                return 0;
            }
            _holdTimer += dt;
            if (_holdTimer < holdDelay) return 0;
            _holdCarry += holdCharsPerSecond * dt;
            return 0;
        }

        /// <summary>
        /// 누르고 있어 모인 글자가 하나 이상이면 하나를 꺼낸다.
        /// 이어 쓸 글자를 사용하며, 꺼냈으면 true를 반환하고 이어 쓸 글자를 줄인다.
        /// </summary>
        public bool TakeHeldChar()
        {
            if (_holdCarry < 1f) return false;
            _holdCarry -= 1f;
            return true;
        }

        /// <summary>
        /// 키가 쓰기로 치는 키인지 확인한다. 닫는 키, 사람 고르는 키, 보조 키는 치지 않는다.
        /// key를 사용하며, 쓰기로 치면 true를 반환한다.
        /// </summary>
        private static bool TypingKey(Key key)
        {
            switch (key)
            {
                case Key.Escape:
                case Key.LeftArrow:
                case Key.RightArrow:
                case Key.LeftCtrl:
                case Key.RightCtrl:
                case Key.LeftAlt:
                case Key.RightAlt:
                case Key.LeftShift:
                case Key.RightShift:
                case Key.LeftMeta:
                case Key.RightMeta:
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>
        /// 마우스가 창 안의 버튼(사람 칸) 위에 있는지 확인한다. 버튼을 누른 클릭은 쓰기로 치지 않는다.
        /// mouse와 EventSystem을 사용하며, 버튼 위면 true를 반환한다.
        /// </summary>
        public static bool PointerOnButton(Mouse mouse)
        {
            EventSystem system = EventSystem.current;
            if (system == null) return false;
            var data = new PointerEventData(system) { position = mouse.position.ReadValue() };
            var hits = new List<RaycastResult>();
            system.RaycastAll(data, hits);
            foreach (RaycastResult hit in hits)
                if (hit.gameObject.GetComponentInParent<Selectable>() != null) return true;
            return false;
        }
    }
}

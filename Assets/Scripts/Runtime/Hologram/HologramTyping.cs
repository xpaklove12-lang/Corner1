using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace EyeMaze
{
    /// <summary>
    /// 상담 기록을 쓰는 입력을 읽는다. 새로 누른 키와 사람 칸이 아닌 곳의 클릭은 한 번에 정한 글자 수를 쓰고,
    /// 누르고 있으면 천천히 이어 쓴다.
    /// </summary>
    public class HologramTyping
    {
        private readonly int _charsPerPress;
        private readonly float _holdDelay;
        private readonly float _holdCharsPerSecond;

        private float _holdTimer;
        private float _holdCarry;
        private bool _mouseTyping;

        /// <summary>
        /// 쓰기 속도 설정을 받아 만든다.
        /// charsPerPress, holdDelay, holdCharsPerSecond를 사용하며, 같은 값을 필드에 담는다.
        /// </summary>
        public HologramTyping(int charsPerPress, float holdDelay, float holdCharsPerSecond)
        {
            _charsPerPress = charsPerPress;
            _holdDelay = holdDelay;
            _holdCharsPerSecond = holdCharsPerSecond;
        }

        /// <summary>
        /// 누름 상태를 처음으로 되돌린다. 창을 열 때 쓴다.
        /// 입력값은 없으며, 누름 시간과 마우스 쓰기 상태를 바꾼다.
        /// </summary>
        public void Reset()
        {
            _holdTimer = 0f;
            _holdCarry = 0f;
            _mouseTyping = false;
        }

        /// <summary>
        /// 이번 프레임의 쓰기 입력을 읽어 기록을 더 쓴다.
        /// profile, dt, 키보드, 마우스, overTab(마우스가 사람 칸 위인지)을 사용하며, 쓴 글자 수와 누름 시간을 바꾼다.
        /// </summary>
        public void Read(HologramProfile profile, float dt, bool overTab)
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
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
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !overTab)
            {
                press = true;
                _mouseTyping = true;
            }
            if (press)
            {
                HologramRecordText.Type(profile, _charsPerPress);
                _holdTimer = 0f;
                _holdCarry = 0f;
                return;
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
            holding |= _mouseTyping;
            if (!holding)
            {
                _holdTimer = 0f;
                _holdCarry = 0f;
                return;
            }
            _holdTimer += dt;
            if (_holdTimer < _holdDelay) return;
            _holdCarry += _holdCharsPerSecond * dt;
            while (_holdCarry >= 1f && !HologramRecordText.Complete(profile))
            {
                _holdCarry -= 1f;
                HologramRecordText.Type(profile, 1);
            }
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
    }
}

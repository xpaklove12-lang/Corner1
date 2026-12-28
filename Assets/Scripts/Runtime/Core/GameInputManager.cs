using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>타이틀, 인트로와 수사실에서 사용하는 키보드와 패드 단축키를 읽는다.</summary>
    internal static class GameInputManager
    {
        private const Key BACK = Key.Escape;
        private const Key TURN_LEFT = Key.A;
        private const Key TURN_RIGHT = Key.D;

        private static int _confirmedFrame = -1;

        internal static bool EscapePressed => Pressed(BACK);
        internal static bool BackPressed => EscapePressed || Gamepad.current?.buttonEast.wasPressedThisFrame == true;
        internal static bool SkipHeld => Held(BACK) ||
            Gamepad.current?.buttonEast.isPressed == true;

        internal static bool SkipHintPressed => Keyboard.current?.anyKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonSouth.wasPressedThisFrame == true || Gamepad.current?.startButton.wasPressedThisFrame == true;

        internal static bool TogglePhotosPressed => Pressed(Key.Tab);
        internal static bool ToggleComparisonPressed => Pressed(Key.F3);
        // 화면 보호기는 키보드의 아무 키나 받는다.
        internal static bool AnyKeyPressed => Keyboard.current?.anyKey.wasPressedThisFrame == true;
        internal static bool PreviousRecordPressed => Pressed(Key.A) || Pressed(Key.LeftArrow);
        internal static bool NextRecordPressed => Pressed(Key.D) || Pressed(Key.RightArrow);
        internal static bool PreviousChatPressed => Pressed(Key.LeftArrow);

        internal static bool ErasePressed => Pressed(Key.Backspace);
        internal static bool EraseHeld => Held(Key.Backspace);
        internal static bool ResetPlatePressed => Pressed(Key.R);
        internal static bool TurnKeysHeld => Held(TURN_LEFT) || Held(TURN_RIGHT);
        internal static bool SelectInnerPressed => Pressed(Key.W) || Pressed(Key.UpArrow);
        internal static bool SelectOuterPressed => Pressed(Key.S) || Pressed(Key.DownArrow);
        internal static bool TurnLeft => Active(TURN_LEFT) || Active(Key.LeftArrow);
        internal static bool TurnRight => Active(TURN_RIGHT) || Active(Key.RightArrow);

#if UNITY_EDITOR
        internal static bool CompletePlatePressed => Pressed(Key.F1);
#endif

        /// <summary>현재 키보드에서 key를 이번 프레임에 눌렀는지 반환한다.</summary>
        private static bool Pressed(Key key) => Keyboard.current?[key].wasPressedThisFrame == true;

        /// <summary>현재 키보드에서 key를 계속 누르고 있는지 반환한다.</summary>
        private static bool Held(Key key) => Keyboard.current?[key].isPressed == true;

        /// <summary>회전 키 key를 누르고 있거나 이번 프레임 안에 눌렀다 뗐으면 참을 반환한다.</summary>
        private static bool Active(Key key) => Held(key) || Pressed(key);

        /// <summary>렌즈 진입에 쓰는 확인 입력을 소비하거나 왼쪽 회전 키를 처음 눌렀으면 참을 반환한다.</summary>
        internal static bool TryEnterScope() => TryConsumeConfirm() || Pressed(TURN_LEFT);

        /// <summary>현재 키보드의 두 Enter 중 하나가 눌린 첫 요청에만 참을 반환하고 처리한 프레임을 저장한다.</summary>
        internal static bool TryConsumeConfirm()
        {
            if (_confirmedFrame == Time.frameCount) return false;
            if (!Pressed(Key.Enter) && !Pressed(Key.NumpadEnter)) return false;
            _confirmedFrame = Time.frameCount;
            return true;
        }

        /// <summary>
        /// 이번 프레임에 누른 숫자 키를 읽는다.
        /// 윗줄과 숫자패드를 사용하며, digit에 0에서 9 사이의 숫자를 넣고 눌렀으면 true를 반환한다.
        /// </summary>
        internal static bool TryReadDigit(out int digit)
        {
            for (digit = 0; digit <= 9; digit++)
            {
                // 윗줄 숫자 키는 1부터 9 다음에 0이 놓인다.
                Key row = digit == 0 ? Key.Digit0 : Key.Digit1 + (digit - 1);
                if (Pressed(row) || Pressed(Key.Numpad0 + digit)) return true;
            }
            return false;
        }

        /// <summary>제목 화면의 선택 항목에 기본 UI 제출이 받지 않는 숫자패드 Enter를 한 번 전달한다.</summary>
        internal static void SubmitTitleSelection()
        {
            // 기본 UI 모듈이 일반 Enter와 패드 제출을 처리한다.
            if (!TryConsumeConfirm() || Pressed(Key.Enter)) return;
            EventSystem events = EventSystem.current;
            GameObject selected = events.currentSelectedGameObject;
            if (selected != null)
                ExecuteEvents.Execute(selected, new BaseEventData(events), ExecuteEvents.submitHandler);
        }
    }
}

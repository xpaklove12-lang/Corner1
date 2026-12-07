using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 상담실 대화 칸을 Enter로 잠시 내리고 다시 올리는 상태를 맡는다. 내려가 있는 동안 다른 입력은 대화를 진행하지 않는다.
    /// </summary>
    public static class DialogueHide
    {
        /// <summary>상담실 대화 칸이 떠 있어 Enter가 내리기와 올리기에만 쓰이는지</summary>
        public static bool OwnsEnter { get; private set; }

        /// <summary>대화 칸이 내려가 있는지</summary>
        public static bool IsHidden { get; private set; }

        /// <summary>이번 프레임의 버튼 누름이 Enter로 들어온 것이라 선택으로 치면 안 되는지</summary>
        public static bool SubmitIsHide
        {
            get
            {
                Keyboard kb = Keyboard.current;
                return OwnsEnter && kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            }
        }

        /// <summary>
        /// 대화 칸 상태를 한 프레임 진행한다. 내릴 때는 찍히던 글을 모두 보여, 다시 올렸을 때 직전 대사가 다 나와 있게 한다.
        /// deskDialogue(상담실 대화 칸이 떠 있는지), canToggle(지금 Enter를 받을 수 있는지)을 사용하며, OwnsEnter와 IsHidden을 바꾼다.
        /// </summary>
        public static void Tick(bool deskDialogue, bool canToggle)
        {
            OwnsEnter = deskDialogue;
            if (!deskDialogue)
            {
                IsHidden = false;
                return;
            }
            Keyboard kb = Keyboard.current;
            if (!canToggle || kb == null || !(kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) return;
            IsHidden = !IsHidden;
            if (IsHidden) Typewriter.SkipAll();
            GameSound.Play(IsHidden ? SoundCue.PanelClose : SoundCue.PanelOpen);
        }

        /// <summary>
        /// 대화 칸을 쓰지 않게 되거나 Play를 새로 시작할 때 상태를 비운다.
        /// 입력값은 없으며, OwnsEnter와 IsHidden을 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            OwnsEnter = false;
            IsHidden = false;
        }
    }
}

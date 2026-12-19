using UnityEngine.InputSystem;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 만남 화면의 키 입력을 받아 각 클래스에 넘긴다. 숫자키로 대화 고르기와 R로 다시 시작이다.
    /// 결과 줄과 엔딩 줄 넘기기는 GameFlow가 받는다.
    /// </summary>
    public class EncounterInput
    {
        private readonly EncounterContext _ctx;

        /// <summary>
        /// 입력을 넘길 묶음을 받아 만든다.
        /// ctx를 사용하며, 넘길 대상을 정한다.
        /// </summary>
        public EncounterInput(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;

        /// <summary>
        /// 만남 화면의 키 입력을 처리한다. 대화 칸을 내린 동안에는 받지 않는다.
        /// 입력값은 없으며, 대화 선택과 처음부터를 실행한다.
        /// </summary>
        public void Handle()
        {
            Keyboard kb = Keyboard.current;
            if (DialogueHide.IsHidden || kb == null) return;
            if (kb.rKey.wasPressedThisFrame) _ctx.ResetAll();
            // 결과 줄을 넘기는 동안 숫자는 받지 않는다. 공통 선택지의 번호가 바뀌므로 모든 숫자키를 같은 처리로 보낸다.
            if (S.Mode != Mode.Talk || _ctx.Dialogue.TalkKeysBlocked) return;
            if (kb.digit1Key.wasPressedThisFrame) _ctx.Dialogue.PressChoice(0);
            else if (kb.digit2Key.wasPressedThisFrame) _ctx.Dialogue.PressChoice(1);
            else if (kb.digit3Key.wasPressedThisFrame) _ctx.Dialogue.PressChoice(2);
            else if (kb.digit4Key.wasPressedThisFrame) _ctx.Dialogue.PressChoice(3);
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 만남 화면의 키 입력을 받아 각 클래스에 넘긴다. 시선 이동, 파편 글 넘기기, 대화 고르기, 미로 중 대화 칸 넘기기, R로 다시 시작이다.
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
        /// 만남 화면의 키 입력을 처리한다. 파편을 읽는 중에는 넘기기 입력만 받고, 층 맞추기 퍼즐 중에는 리셋과 글 넘기기만 받는다.
        /// dt를 사용하며, 시선 이동과 대화 선택, 대화 칸 넘기기, 처음부터를 실행한다.
        /// </summary>
        public void Handle(float dt)
        {
            Vector2 move = Vector2.zero;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            EyeMazeMovement movement = _ctx.Movement;
            // 대화 칸을 내린 동안에는 선택과 넘기기 키를 받지 않음
            if (DialogueHide.IsHidden) return;
            if (S.Reading)
            {
                // 찍히는 중의 Space는 GameFlow가 글자를 다 보여주는 데 쓰고, 다 찍힌 뒤의 입력으로 계속한다.
                bool next = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                            || (pad != null && pad.buttonSouth.wasPressedThisFrame)
                            || AdvanceClick.PressedThisFrame();
                if (next && S.ReadT > 0.3f && !Typewriter.AnyTyping && !S.TypingPrev && !Typewriter.SkippedThisFrame)
                {
                    // 파편 글을 넘기는 순간 넘김 소리를 낸다.
                    GameSound.Play(SoundCue.Advance);
                    _ctx.Fragments.FinishReading();
                }
                if (movement != null) movement.Steer(Vector2.zero, dt);
                return;
            }
            // 층 맞추기 퍼즐의 조작은 퍼즐이 받고, 여기서는 리셋과 다 맞춘 뒤의 파편 글, 혼잣말 넘기기만 받는다.
            // 혼잣말 대신 선택지가 있는 파편 장면이 열리면 대화 입력은 아래에서 평소처럼 받는다.
            if (_ctx.Fragments.IsPuzzleOpen && S.Mode == Mode.Gaze)
            {
                if (kb != null && kb.rKey.wasPressedThisFrame) RestartByKey();
                bool skipLine = (kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame) || AdvanceClick.PressedThisFrame();
                if (_ctx.Fragments.PuzzleReading && skipLine && _ctx.Judge.MessageHoldsMaze) SkipText();
                if (movement != null) movement.Steer(Vector2.zero, dt);
                return;
            }
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;

                // 결과 줄을 넘기는 동안 숫자는 받지 않는다. 공통 선택지의 번호가 바뀌므로 모든 숫자키를 같은 처리로 보낸다.
                if (kb.rKey.wasPressedThisFrame) RestartByKey();
                if (S.Mode == Mode.Talk && !_ctx.Dialogue.TalkKeysBlocked)
                {
                    if (kb.digit1Key.wasPressedThisFrame) _ctx.Dialogue.PressChoice(0);
                    else if (kb.digit2Key.wasPressedThisFrame) _ctx.Dialogue.PressChoice(1);
                    else if (kb.digit3Key.wasPressedThisFrame) _ctx.Dialogue.PressChoice(2);
                    else if (kb.digit4Key.wasPressedThisFrame) _ctx.Dialogue.PressChoice(3);
                }
            }
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f) move += stick;
            }
            // 미로 중 대화 칸의 글은 Space(패드 A)나 클릭으로 넘긴다. 미로 대화의 마지막 반응 줄을 넘긴 프레임의 누름으로는 넘기지 않는다.
            bool skip = (kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame) || AdvanceClick.PressedThisFrame();
            if (skip && _ctx.Judge.MessageHoldsMaze && !_ctx.Dialogue.TalkKeysBlocked) SkipText();
            if (movement != null) movement.Steer(move, dt);
        }

        /// <summary>
        /// 대화 칸의 글을 넘긴다. 글이 찍히는 중이면 먼저 다 보여 준다.
        /// 입력값은 없으며, 글자 찍힘 또는 대화 칸 글과 조사 글 차례를 바꾼다.
        /// </summary>
        private void SkipText()
        {
            if (Typewriter.AnyTyping) Typewriter.SkipAll();
            // 같은 누름으로 방금 다 보여 준 글은 넘기지 않는다.
            else if (!S.TypingPrev && !Typewriter.SkippedThisFrame)
            {
                // 다 찍힌 대화 칸 글을 넘기는 순간 넘김 소리를 낸다.
                GameSound.Play(SoundCue.Advance);
                _ctx.Messages.Skip();
            }
        }

        /// <summary>
        /// R 키로 만남을 다시 시작한다. 미로 안에서 누르면 책상 화면이어도 인사로 돌아가지 않고 미로 출발 칸에서 바로 다시 시작한다.
        /// 지금 미로 스테이지인지를 사용하며, 만남 전체와 RestartToMaze를 바꾼다.
        /// </summary>
        private void RestartByKey()
        {
            S.RestartToMaze = S.MazeStage;
            _ctx.ResetAll();
            S.RestartToMaze = false;
        }
    }
}

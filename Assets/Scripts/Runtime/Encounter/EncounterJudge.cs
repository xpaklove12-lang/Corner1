using UnityEngine;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 만남의 상황 판단을 한곳에서 한다. 움직여도 되는지, 단서 칸을 열어도 되는지, 계기를 띄워도 되는지, 깜빡임 시간을 세는지 같은 판정이다.
    /// 상태는 바꾸지 않고 읽기만 한다. 눈과 미로가 없는 씬에서는 깜빡임, 이동, 문 연출이 없는 것으로 본다.
    /// </summary>
    public class EncounterJudge
    {
        private readonly EncounterContext _ctx;

        /// <summary>
        /// 판정에 쓸 묶음을 받아 만든다.
        /// ctx를 사용하며, 판정할 대상을 정한다.
        /// </summary>
        public EncounterJudge(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;

        // 연출 상태
        public bool BlinkPlaying => _ctx.Blink != null && _ctx.Blink.IsPlaying;
        public bool BlinkRecovering => _ctx.Blink != null && _ctx.Blink.IsRecovering;
        public bool RespawnPlaying => _ctx.Blink != null && _ctx.Blink.IsRespawnPlaying;
        public bool WallChangePlaying => _ctx.Blink != null && _ctx.Blink.IsWallChangePlaying;
        public bool DoorConvulsing => _ctx.DoorFx != null && _ctx.DoorFx.IsConvulsing;
        public bool AbyssPulling => _ctx.DoorFx != null && _ctx.DoorFx.IsAbyssPulling;
        public bool DoorChangeAfterZoom => _ctx.DoorFx != null && _ctx.DoorFx.ChangeAfterZoom;

        /// <summary>눈을 깜빡이는 중이거나 뜬 직후, 문을 연 뒤 경련하거나 심연으로 빨려 들어가는 중이라 움직일 수 없는지</summary>
        public bool IsBlinking => BlinkPlaying || BlinkRecovering || DoorConvulsing || AbyssPulling;

        /// <summary>이 씬에 눈과 미로가 있는지. 없으면 들여다보기와 미로 스테이지에 들어가지 않는다.</summary>
        public bool HasMaze => _ctx.Maze != null && _ctx.Cursor != null;

        /// <summary>눈을 들여다보기 시작할 수 있는지</summary>
        public bool CanGaze => S.Mode == Mode.Talk && HasMaze;

        /// <summary>미로를 지나 동공 안(심연)에 들어와 있는지</summary>
        public bool InAbyss => S.Mode == Mode.Gaze && S.InAbyss;

        /// <summary>파편을 읽는 중이면 시선이 멈춘다.</summary>
        public bool IsReading => S.Mode == Mode.Gaze && S.Reading;

        /// <summary>미로 스테이지에서 움직이는 중에 대화 칸에 글이 떠 있어 이동을 멈춰야 하는지. Space로 글을 넘기면 다시 움직인다.</summary>
        public bool MessageHoldsMaze => S.MazeStage && S.Mode == Mode.Gaze && !S.Reading && !string.IsNullOrEmpty(S.Message);

        /// <summary>대화 칸의 글이나 남은 조사 글이 이동을 막는지. 움직여도 되는 한마디는 막지 않는다.</summary>
        public bool TextHoldsMaze => _ctx.Messages.HasQueuedLines || (MessageHoldsMaze && !_ctx.Messages.IsFreeMoveBark);

        /// <summary>
        /// 시선이 움직일 수 없는 상태인지. 들여다보는 중이 아니거나, 파편을 읽거나, 깜빡임과 벽 변화, 문 연출 중이거나,
        /// 대화 칸의 글이 이동을 막거나, 열쇠를 끼우거나 조합하는 중이면 true다.
        /// </summary>
        public bool SteerBlocked => S.Mode != Mode.Gaze || S.Reading || BlinkPlaying || BlinkRecovering || RespawnPlaying
            || DoorConvulsing || AbyssPulling || DoorChangeAfterZoom
            // 문 앞 대화 뒤 문이 열렸다는 한마디가 떠 있을 때는 움직일 수 있게 함
            || (MessageHoldsMaze && !_ctx.Messages.IsFreeMoveBark)
            || _ctx.Keys.Pending || _ctx.Combine.IsCombining;

        /// <summary>파편 요약 패널을 열 수 있는 상태인지</summary>
        public bool CanOpenRecap => Application.isPlaying && _ctx.Setup.AcceptInput && S.Mode != Mode.Ending && !S.InAbyss && !S.Reading
            && !_ctx.Dialogue.IsReadingResponse && !BlinkPlaying && !WallChangePlaying && !ModalInput.Blocks(Modal.DialogueLog)
            // 문을 연 뒤 경련하거나 심연으로 빨려 들어가는 중에는 조사하기 창을 열지 않음
            && !DoorConvulsing && !AbyssPulling;

        /// <summary>파편을 주운 뒤의 조사 글이나 그 파편의 대화가 아직 이어지는 중이라 단서 칸을 꺼내지 말아야 하는지</summary>
        public bool ClueRevealHeld => _ctx.Messages.HasQueuedLines || MessageHoldsMaze || (S.MazeStage && S.Mode == Mode.Talk) || _ctx.Gates.IsRevealing
            || _ctx.Triggers.HasPendingPickup;

        /// <summary>미로 스테이지의 대화 중이라 다시 미로로 돌아가는 공통 선택지를 고를 수 있는지. 대답을 읽는 중이나 결론 구슬 연출 중에는 고를 수 없다.</summary>
        public bool CanResumeMaze => S.MazeStage && S.Mode == Mode.Talk && !_ctx.Dialogue.IsReadingResponse && !_ctx.Inquiry.Conclusion.Active && !_ctx.Keys.FollowTalk;

        /// <summary>문 열림 연출이나 결론 구슬 연출 중이라 만남 화면의 입력을 받지 않아야 하는지</summary>
        public bool ScenePlaying => _ctx.Gates.RevealStarted || _ctx.Inquiry.Conclusion.Active;

        /// <summary>미로를 움직이는 중이 아니거나 읽기, 깜빡임, 문 연출, 열쇠 끼우기, 조합 중이라 기다리는 계기를 띄우지 말아야 하는지</summary>
        public bool TriggersHeld => !S.MazeStage || S.Mode != Mode.Gaze || S.InAbyss || S.Reading || BlinkPlaying || DoorConvulsing || AbyssPulling
            || _ctx.Keys.Pending || _ctx.Combine.IsCombining;

        /// <summary>들여다보는 중이고 심연, 파편 읽기, 층 맞추기 퍼즐이 아니라 깜빡임 시간을 셀 수 있는 때인지</summary>
        public bool BlinkTimeRuns => S.Mode == Mode.Gaze && !S.InAbyss && !S.Reading && !_ctx.Fragments.IsPuzzleOpen;

        /// <summary>
        /// 깜빡임 시간을 세지 말아야 하는지. 벽 변화, 일시 정지, 문 여는 장면, 문을 연 뒤의 경련과 다가간 화면, 심연으로 빨려 들어가기,
        /// 이동을 막는 글이 있는 동안이다. textHolds(이동을 막는 글이 있는지)를 사용한다.
        /// </summary>
        public bool BlinkHeld(bool textHolds) => RespawnPlaying || S.BlinkPaused || _ctx.Keys.Pending || DoorConvulsing || AbyssPulling || DoorChangeAfterZoom || textHolds;

        /// <summary>단서 칸의 열쇠를 지금 자물쇠에 끼워 볼 수 있는 때인지</summary>
        public bool CanTryKey => S.MazeStage && S.Mode == Mode.Gaze && !_ctx.Keys.Pending && !_ctx.Combine.IsCombining
            && !_ctx.Fragments.IsPuzzleOpen && !_ctx.Gates.IsRevealing;

        /// <summary>맞는 열쇠라도 문 여는 장면과 겹치지 않게 지금은 쓰지 말아야 하는지</summary>
        public bool KeyBusy => BlinkPlaying || DoorConvulsing || AbyssPulling;

        /// <summary>왼쪽 아래 손님 얼굴 칸을 숨길지. 책상 화면을 쓰는 씬에서 미로에 들어가기 전까지 숨긴다.</summary>
        public bool ClientFaceHidden => S.DeskView && !S.MazeStage;

        /// <summary>엔딩 뒤 대사(after)를 엔딩 대사의 마지막 줄로 대화 칸에 띄울지. 책상 화면을 쓰는 씬에서 켠다.</summary>
        public bool AfterLineInEnding => S.DeskView;

        /// <summary>
        /// 상황 글을 대화 칸에 띄우는 중에, 대화 칸의 지금 줄이 손님의 말이 아니라 주인공의 생각이나 서술인지.
        /// 큰따옴표로 시작하는 줄을 손님의 말로 본다.
        /// </summary>
        public bool ShowingThought => S.SituationInDialogue && S.Mode == Mode.Talk && !string.IsNullOrEmpty(S.Message) && !ClientSession.IsSpokenLine(S.Message);

        /// <summary>
        /// 상황 글을 대화 칸에 띄우는 중에, 대화 칸의 지금 줄이 대사 파일에서 주인공의 생각(speaker=player)으로 표시한 줄인지.
        /// 책상 화면에서 손님 그림을 어둡게 할 때 쓴다. 표시 없는 서술 줄은 생각으로 보지 않는다.
        /// </summary>
        public bool ShowingPlayerThought => S.SituationInDialogue && S.Mode == Mode.Talk && _ctx.Client.IsPlayerThought(S.Message);
    }
}

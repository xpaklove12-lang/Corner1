using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 만남의 상황 판단을 한곳에서 한다. 엔딩 줄 구성과 지금 줄이 주인공의 생각인지 같은 판정이다.
    /// 상태는 바꾸지 않고 읽기만 한다.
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

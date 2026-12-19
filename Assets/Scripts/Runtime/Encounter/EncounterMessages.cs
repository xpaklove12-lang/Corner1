namespace EyeMaze
{
    /// <summary>
    /// 대화 칸의 글을 맡는다. 글 띄우기와 읽지 않음 표시다.
    /// 글 자체는 EncounterState에 있다.
    /// </summary>
    public class EncounterMessages
    {
        private readonly EncounterContext _ctx;

        /// <summary>
        /// 대화 칸 글을 다룰 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public EncounterMessages(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;

        /// <summary>대화 칸이 다 올라와 있는지. 대화 UI가 알린다</summary>
        public bool BoxRaised { get; set; } = true;

        /// <summary>대화 칸의 지금 글</summary>
        public string Text => S.Message;

        /// <summary>대화 칸의 글을 아직 넘기지 않았는지</summary>
        public bool Unread { get; set; }

        /// <summary>
        /// 대화 칸에 글을 띄운다.
        /// text를 사용하며, 대화 칸 글을 바꾼다.
        /// </summary>
        public void Show(string text) => S.Message = text;

        /// <summary>
        /// 만남을 다시 시작할 때 대화 칸을 처음 글로 되돌린다.
        /// intro(처음 글)를 사용하며, 대화 칸 글과 읽지 않음 표시를 바꾼다.
        /// </summary>
        public void Reset(string intro)
        {
            S.Message = intro;
            Unread = false;
        }
    }
}

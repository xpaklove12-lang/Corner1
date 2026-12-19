using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 만남을 시작할 때의 안내를 맡는다. 손님이 처음 마주 앉아 먼저 하는 말이다.
    /// </summary>
    public class EncounterGuide
    {
        private readonly EncounterContext _ctx;

        /// <summary>
        /// 안내를 띄울 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public EncounterGuide(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;

        /// <summary>
        /// 만남을 시작할 때 처음 만나는데 먼저 하는 말(@greet)이 있고 아직 시작 대화 중이면 그 말을 한 줄씩 보인다.
        /// 대화 중에 나갔다 돌아오면 보던 대사와 선택지를 그대로 둔다.
        /// first(처음 만나는지)와 지금 손님의 먼저 하는 말을 사용하며, 결과 넘기기 상태와 대화 기록을 바꾼다.
        /// </summary>
        public void ShowEncounterGuide(bool first)
        {
            ClientCase c = _ctx.Client.ActiveCase;
            if (c == null || !first || S.Mode != Mode.Talk) return;
            string greet = c.GreetLines;
            // 케이스를 불러오며 이미 먼저 하는 말을 시작했으면 다시 시작하지 않는다. 줄은 대화 칸에 보일 때마다 대화 기록에 남는다.
            if (string.IsNullOrEmpty(greet) || _ctx.Dialogue.IsReadingResponse) return;
            _ctx.Dialogue.ShowResponse(greet, "", null);
        }
    }
}

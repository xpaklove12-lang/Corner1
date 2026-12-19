namespace EyeMaze
{
    /// <summary>나중에 온 눈들의 주인을 음성 기록으로 모두 찾은 뒤 동료가 찾아와 말하고 나가는 장면. 판독기의 눈은 그대로 둔다.</summary>
    public class VoicesFoundVisit : ReaderVisit
    {
        protected override bool IsDue => Reader.NeedsVisitAfterVoices;
        protected override bool IsFinished => true;

        /// <summary>
        /// 말을 시작하면 찾아왔다고 기억해, 눈 속에 다녀와도 다시 오지 않게 한다.
        /// line은 쓰지 않으며, 찾아왔다는 기억을 바꾼다.
        /// </summary>
        protected override void FollowLine(int line) => EyeReaderProgress.VisitedAfterVoices = true;
    }
}

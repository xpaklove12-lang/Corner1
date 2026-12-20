using UnityEngine;

namespace EyeMaze
{
    /// <summary>면담 기록의 눈들의 주인을 모두 찾은 뒤 동료가 찾아와 기록을 읽고 나가는 장면. 동료가 나가면 화면이 어두워지며 게임이 끝난다.</summary>
    public class RecordsFoundVisit : ReaderVisit
    {
        [Header("끝")]
        [Tooltip("동료가 나간 뒤 화면이 다 어두워지면 불러올 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _endScene = "Title";

        protected override bool IsDue => Reader.NeedsVisitAfterRecords;
        protected override bool IsFinished => true;

        /// <summary>
        /// 말을 시작하면 찾아왔다고 기억해, 눈 속에 다녀와도 다시 오지 않게 한다.
        /// line은 쓰지 않으며, 찾아왔다는 기억을 바꾼다.
        /// </summary>
        protected override void FollowLine(int line) => EyeReaderProgress.VisitedAfterRecords = true;

        /// <summary>
        /// 판독기를 잡아 둔 채 화면을 어둡게 하며 끝낸다.
        /// _endScene을 사용하며, 게임 흐름의 씬 전환 상태를 바꾼다.
        /// </summary>
        protected override void AfterLeave() => Flow.BeginCallScene(_endScene);
    }
}

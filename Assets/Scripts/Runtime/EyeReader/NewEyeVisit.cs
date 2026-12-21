using UnityEngine;

namespace EyeMaze
{
    /// <summary>처음 온 눈들의 주인을 모두 찾은 뒤 동료가 새 눈들을 가져오는 장면. 까마귀 사건을 정해 두면 그 사건의 장소까지 맞혀야 오고, 시신을 찾은 장면이 끝난 뒤에 온다. 판독기의 눈들은 동료가 들어오기 전에 꺼내 두고, 대화 줄에 맞춰 새 눈을 넣는다. 눈이 나가고 들어오는 모습은 판독기가 한다.</summary>
    public class NewEyeVisit : ReaderVisit
    {
        [Tooltip("그 말의 몇 번째 줄이 뜰 때 판독기에 새 눈을 넣을지. 첫 줄이 0이다")]
        [SerializeField, Min(0)] private int _insertLine = 4;
        [Tooltip("이 사건의 장소를 맞혀야 새 눈을 가져온다. 비우면 주인을 모두 찾았을 때 온다")]
        [SerializeField] private CrowCase _crowCase;
        [Tooltip("장소를 맞혔을 때 재생하는 장면. 이 장면이 끝난 뒤에 온다")]
        [SerializeField] private FoundCutscene _foundCutscene;

        protected override bool IsDue => Reader.NeedsNewEye && (_crowCase == null || CrowCaseProgress.IsSolved(_crowCase)) && !_foundCutscene.IsPlaying;
        protected override bool IsFinished => Reader.IsSwapDone;

        /// <summary>
        /// 동료가 들어오기 전에 판독기의 눈들을 꺼내기 시작한다.
        /// 입력값은 없으며, 판독기의 눈을 바꾼다.
        /// </summary>
        protected override void BeforeArrival() => Reader.RemoveEyes();

        /// <summary>
        /// 정한 줄이 뜨면 판독기에 새 눈들을 넣는다.
        /// line을 사용하며, 판독기의 눈을 바꾼다.
        /// </summary>
        protected override void FollowLine(int line)
        {
            if (line >= _insertLine) Reader.ReceiveNewEye();
        }
    }
}

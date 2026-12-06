using UnityEngine;
using UnityEngine.Localization;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 만남을 시작할 때의 안내를 맡는다. 시작 대화부터 하는 손님의 먼저 하는 말, 바로 들여다보는 손님의 미로 시작 안내와 첫마디다.
    /// </summary>
    public class EncounterGuide
    {
        // 처음 미로를 들여다볼 때 안내. 표에 없으면 디렉터의 글을 쓴다
        private static readonly LocalizedString FirstGuideText = new LocalizedString(LocText.UI, "msg.first_guide");
        // 다시 미로를 들여다볼 때 안내. 표에 없으면 디렉터의 글을 쓴다
        private static readonly LocalizedString AgainGuideText = new LocalizedString(LocText.UI, "msg.again_guide");

        private readonly EncounterContext _ctx;

        /// <summary>
        /// 안내를 띄울 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public EncounterGuide(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;
        private ClientCase ActiveCase => _ctx.Client.ActiveCase;

        /// <summary>
        /// 만남을 시작할 때 안내 문구를 보여준다. 손님이 바로 들여다보기를 쓰면 Play 중 대화 상태일 때 시작 대화 없이 바로 미로 스테이지를 시작하고, 문구와 처음이면 상대의 첫마디를 이동을 막지 않는 한마디로 띄운다.
        /// 바로 들여다보기를 끈 손님은 처음 만날 때 먼저 하는 말(@greet)을 한 줄씩 보이고 시작 대화로 이어진다. 미로 안에서 다시 시작하면 손님과 상관없이 미로 출발 칸으로 간다.
        /// first(처음 만나는지), 지금 손님, 지금 모드, 미로 안에서 다시 시작하는지를 사용하며, 문구, 결과 넘기기 상태, 미로 스테이지 여부, 모드, 이동을 막지 않는 한마디를 바꾼다.
        /// </summary>
        public void ShowEncounterGuide(bool first)
        {
            // 미로 안에서 R로 다시 시작하면 인사 없이 미로 출발 칸으로 감
            if (ActiveCase != null && !ActiveCase.StartInGaze && !S.RestartToMaze)
            {
                ShowTalkStartGuide(first);
                return;
            }
            string line = GuideLine(first);
            // 시작 대화를 빼고 만남에 들어오면 바로 눈을 들여다보게 함
            if (!Application.isPlaying || S.Mode != Mode.Talk)
            {
                S.Message = line;
                return;
            }
            _ctx.Explorer.StartMazeStage();
            ShowGazeStart(line, first);
        }

        /// <summary>
        /// 처음이거나 다시 마주 앉았을 때의 안내 한 줄을 고른다.
        /// first를 사용하며, 안내 문구를 반환한다.
        /// </summary>
        private string GuideLine(bool first) => first ? LocText.GetOr(FirstGuideText, _ctx.Setup.FirstGuide) : LocText.GetOr(AgainGuideText, _ctx.Setup.AgainGuide);

        /// <summary>
        /// 시작 대화부터 하는 손님의 만남 안내를 보여준다. 처음 만나는데 먼저 하는 말(@greet)이 있고 아직 시작 대화 중이면, 안내 대신 그 말을 한 줄씩 보인다.
        /// 대화 중에 나갔다 돌아오면 안내로 덮지 않고 보던 대사와 선택지를 그대로 둔다.
        /// first(처음 만나는지)와 지금 손님의 먼저 하는 말을 사용하며, 문구 또는 결과 넘기기 상태와 대화 기록을 바꾼다.
        /// </summary>
        private void ShowTalkStartGuide(bool first)
        {
            string greet = ActiveCase.GreetLines;
            if (first && !S.MazeStage && S.Mode == Mode.Talk && !string.IsNullOrEmpty(greet))
            {
                // 케이스를 불러오며 이미 먼저 하는 말을 시작했으면 다시 시작하지 않는다. 줄은 대화 칸에 보일 때마다 대화 기록에 남는다.
                if (_ctx.Dialogue.IsReadingResponse) return;
                _ctx.Dialogue.ShowResponse(greet, "", null);
                return;
            }
            // 대화 중에 나갔다 돌아오면 안내로 덮지 않고 보던 대사와 선택지를 그대로 이어 감
            if (_ctx.Dialogue.IsReadingResponse || !S.MazeStage) return;
            S.Message = GuideLine(first);
            _ctx.Messages.Unread = true;
        }

        /// <summary>
        /// 미로를 들여다보기 시작할 때 안내 한 줄을 이동을 막지 않는 한마디로 띄우고, 처음이면 상대의 첫마디(@gaze)를 그 아래에 붙인다.
        /// 상담이 시작 한마디를 끄면 아무것도 띄우지 않고 대화 칸 글을 비운다.
        /// line(안내 한 줄), first(처음 들여다보는지), 상담의 첫마디와 시작 한마디 설정을 사용하며, 한마디, 대화 기록, 이동을 막지 않는 한마디를 바꾼다.
        /// </summary>
        public void ShowGazeStart(string line, bool first)
        {
            EncounterMessages messages = _ctx.Messages;
            if (ActiveCase != null && !ActiveCase.ShowGazeStart)
            {
                // 대화 칸을 띄우지 않고 바로 미로를 움직이게 한다.
                S.Message = "";
                messages.Unread = false;
                messages.MarkFreeMove();
                return;
            }
            messages.ShowBark(line, "");
            string gaze = first && ActiveCase != null ? ActiveCase.GazeLine : null;
            // 첫마디를 대화 기록에 상대의 말로 남김
            if (!string.IsNullOrEmpty(gaze)) messages.AppendBark(gaze, _ctx.Client.Name);
            messages.MarkFreeMove();
        }
    }
}

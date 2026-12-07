using System.Collections.Generic;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 만남의 끝을 맡는다. 미로를 지나 심연에 들어서기, 가장 반짝이는 파편에 닿기, 엔딩 대사 줄 만들기와 넘기기다.
    /// </summary>
    public class AbyssEnding
    {
        private readonly EncounterContext _ctx;
        // 엔딩 대사 줄과 지금 줄
        private readonly EndingRunner _ending = new EndingRunner();

        /// <summary>
        /// 엔딩을 다룰 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public AbyssEnding(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;

        /// <summary>지금 진행 중인 엔딩</summary>
        public EndingDef CurrentEnding => _ctx.Client.FindEnding(_ctx.Setup.CurrentEnding);

        /// <summary>엔딩 대사를 끝까지 봤는지 (그 다음 입력부터 필드로 돌아갈 수 있음)</summary>
        // 지금 보이는 엔딩 줄 번호(첫 줄이 0) 프로퍼티 추가
        public int LineIndex => _ending.Index;

        public bool HeartFinished => S.Mode == Mode.Ending && Lines.AtLastLine;

        /// <summary>엔딩 대사 줄. 줄이 없으면 지금 엔딩으로 만든다</summary>
        private EndingRunner Lines
        {
            get
            {
                if (!_ending.HasLines) _ending.Begin(BuildEndingLines(CurrentEnding, null));
                return _ending;
            }
        }

        /// <summary>
        /// 미로의 가장 안쪽을 지나 동공(심연)으로 들어선다. 여기서부턴 벽이 없다.
        /// 입력값은 없으며, 심연 여부와 문구를 바꾼다.
        /// </summary>
        public void EnterAbyss()
        {
            S.InAbyss = true;
            S.Message = _ctx.Client.AbyssText;
        }

        /// <summary>
        /// 가장 반짝이는 파편에 닿아 마음이 들린다. 열쇠 파편을 주웠는지에 따라 truth / half 엔딩이 된다.
        /// 열쇠 파편을 사용하며, 엔딩을 시작한다.
        /// </summary>
        public void TouchCore()
        {
            CoreFragment core = _ctx.Setup.Core;
            if (core != null) core.Touch();
            StartEnding(_ctx.Client.KeyFragmentCollected() ? "truth" : "half", null);
        }

        /// <summary>
        /// 엔딩을 시작한다. 이동, 계기, 남은 글, 결과 넘기기를 멈추고 시선을 감춘다.
        /// id와 prefix(엔딩 대사 앞에 먼저 보여줄 한 줄)를 사용하며, 모드를 Ending으로 바꾸고 첫 줄을 띄운다.
        /// </summary>
        public void StartEnding(string id, string prefix)
        {
            S.Mode = Mode.Ending;
            S.InAbyss = false;
            _ctx.Halt();
            _ctx.Triggers.ClearPending();
            _ctx.Messages.ClearLines();
            _ctx.StopBump();
            if (_ctx.Cursor != null) _ctx.Cursor.Visible = false;
            _ctx.Setup.CurrentEnding = id;
            _ctx.Dialogue.StopResponse();
            _ending.Begin(BuildEndingLines(_ctx.Client.FindEnding(id), prefix));
            ShowHeartLine();
            // 엔딩에 들어서면 아직 깔린 미로 음악과 심장 소리를 정한 시간 동안 잦아들게 한다. 이미 잦아드는 중이면 그대로 둔다.
            GameSound.StopLoop(SoundLoop.MazeMusic);
            GameSound.StopLoop(SoundLoop.MazeHeartbeat);
        }

        /// <summary>
        /// 엔딩 대사를 다음 줄로 넘긴다. 입력은 GameFlow가 받아서 이 메서드를 부른다.
        /// 입력값은 없으며, 엔딩 줄 번호와 문구를 바꾼다.
        /// </summary>
        public void NextHeartLine()
        {
            if (S.Mode != Mode.Ending || !Lines.Next()) return;
            ShowHeartLine();
        }

        /// <summary>
        /// 엔딩에서 보여줄 줄 목록을 만든다. 책상 화면에서는 엔딩 뒤 대사도 같은 대화 칸에서 마지막 줄로 보인다. 이어지는 상담이 있으면 원래처럼 보이지 않는다.
        /// e와 prefix, 엔딩 뒤 대사 표시 여부, 지금 손님의 이어지는 상담을 사용하며, 앞줄 + 엔딩 대사 (+ 엔딩 뒤 대사) 목록을 반환한다.
        /// </summary>
        private List<string> BuildEndingLines(EndingDef e, string prefix)
        {
            ClientCase c = _ctx.Client.ActiveCase;
            bool continues = e != null && c != null && c.ContinueAfter(e.Id) != null;
            return EndingRunner.Build(e, prefix, _ctx.Judge.AfterLineInEnding && !continues, _ctx.Setup.EndingText);
        }

        /// <summary>
        /// 지금 엔딩 줄을 문구로 띄우고, 큰따옴표로 시작하면 손님의 말로, 아니면 서술로 대화 기록에 남긴다. 남길 때의 손님으로 채운다.
        /// 엔딩 줄을 사용하며, 대화 칸 글과 대화 기록을 바꾼다.
        /// </summary>
        private void ShowHeartLine()
        {
            S.Message = Lines.CurrentLine;
            string line = S.Message;
            // 대화 칸에서 상대의 말로 보이는 엔딩 줄은 기록에도 상대의 말로 남김
            if (ClientSession.IsSpokenLine(line)) DialogueLog.Add(_ctx.Client.SpeakerName, _ctx.Client.LogText(() => line), false, Client.PortraitOf(_ctx.Client.Name));
            else DialogueLog.Add("", _ctx.Client.LogText(() => line));
        }

        /// <summary>
        /// 만남을 다시 시작할 때 엔딩을 지운다.
        /// 입력값은 없으며, 지금 엔딩 id와 엔딩 줄을 바꾼다.
        /// </summary>
        public void Reset()
        {
            _ctx.Setup.CurrentEnding = "";
            _ending.Clear();
        }
    }
}

using System.Collections.Generic;
using System.Text.RegularExpressions;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 대화 칸의 글을 맡는다. 글 띄우기, 미로 중의 한마디와 머무는 시간, 파편 조사 글 차례, 움직여도 되는 한마디를 다룬다.
    /// 글 자체는 EncounterState에 있다.
    /// </summary>
    public class EncounterMessages
    {
        private readonly EncounterContext _ctx;
        // 파편을 주운 뒤 대화 칸에 차례로 띄울 조사 글
        private readonly Queue<string> _lineQueue = new Queue<string>();
        private BarkTimer _barkTimer;
        // 문 앞 대화 뒤 문이 열렸다는 한마디처럼 이동을 막지 않는 글
        private string _freeMoveBark;
        // 조사 글 차례에서 마지막으로 띄운 줄. 따옴표가 있어도 서술로 보이게 한다.
        private string _investigationLine;

        /// <summary>
        /// 대화 칸을 다룰 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public EncounterMessages(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;

        /// <summary>대화 칸 한마디가 머무는 시간을 재는 시계. 처음 쓸 때 Inspector 값으로 만든다</summary>
        private BarkTimer BarkTime => _barkTimer ??= new BarkTimer(_ctx.Setup.BarkBaseSeconds, _ctx.Setup.BarkSecondsPerChar);

        // 대화 판이 다 나타났는지 추가. 대화 UI가 알린다
        public bool BoxRaised { get; set; } = true;

        /// <summary>대화 칸의 지금 글</summary>
        public string Text => S.Message;

        /// <summary>대화 칸의 글을 아직 넘기지 않았는지</summary>
        public bool Unread { get; set; }

        /// <summary>차례를 기다리는 조사 글이 남아 있는지</summary>
        public bool HasQueuedLines => _lineQueue.Count > 0;

        /// <summary>지금 글이 이동을 막지 않는 한마디인지</summary>
        public bool IsFreeMoveBark => S.Message == _freeMoveBark;

        /// <summary>지금 대화 칸 글이 조사 글 차례에서 띄운 줄로 시작하는지. 뒤에 붙은 안내 줄은 보지 않는다</summary>
        public bool IsInvestigationLine => !string.IsNullOrEmpty(_investigationLine) && !string.IsNullOrEmpty(S.Message) && S.Message.StartsWith(_investigationLine);

        /// <summary>파편 글이 떠 있어 다 닫히면 깜빡임 시간을 처음부터 세야 하는지</summary>
        public bool FragmentTextShowing { get; set; }

        /// <summary>
        /// 대화 칸에 글을 띄운다. 미로 스테이지에서 움직이는 중이면 Space로 넘길 때까지 이동을 멈춘다.
        /// text를 사용하며, 대화 칸 글을 바꾼다.
        /// </summary>
        public void Show(string text) => S.Message = text;

        /// <summary>
        /// 지금 대화 칸의 글을 이동을 막지 않는 한마디로 정한다.
        /// 지금 글을 사용하며, _freeMoveBark를 바꾼다.
        /// </summary>
        public void MarkFreeMove() => _freeMoveBark = S.Message;

        /// <summary>
        /// 한마디를 대화 칸에 띄우고 대화 기록에 남긴다. 글자 수에 비례한 시간이 지나면 대화 칸에서 지운다.
        /// text(이름 칸을 채우기 전 글)와 speaker(비면 서술, player면 주인공, 그 밖에는 인물 이름)를 사용하며, 대화 칸 글, 한마디 시계, 대화 기록을 바꾼다.
        /// </summary>
        public void ShowBark(string text, string speaker)
        {
            S.Message = text;
            BarkTime.Start(text);
            if (string.IsNullOrEmpty(speaker)) DialogueLog.Add("", _ctx.Client.LogText(() => text));
            else if (speaker == DialogueScript.PlayerSpeaker) DialogueLog.Add("", _ctx.Client.LogText(() => text), true);
            else DialogueLog.Add(speaker, _ctx.Client.LogText(() => text), false, Client.PortraitOf(speaker));
        }

        /// <summary>
        /// 떠 있는 한마디 아래에 한 줄을 더하고, 머무는 시간을 그만큼 늘린다.
        /// line과 speaker(말한 사람, 비면 서술)를 사용하며, 대화 칸 글, 한마디 시계, 대화 기록을 바꾼다.
        /// </summary>
        public void AppendBark(string line, string speaker = "")
        {
            S.Message += "\n" + line;
            BarkTime.Extend(S.Message, line);
            // 말한 사람이 있으면 기록에 이름과 얼굴을 붙임
            DialogueLog.Add(speaker, _ctx.Client.LogText(() => line), false, string.IsNullOrEmpty(speaker) ? null : Client.PortraitOf(speaker));
        }

        /// <summary>
        /// 대화 칸이 비어 있으면 한마디로 띄우고, 글이 있으면 그 아래에 붙인다.
        /// line을 사용하며, 대화 칸 글, 한마디 시계, 대화 기록을 바꾼다.
        /// </summary>
        public void ShowOrAppendBark(string line)
        {
            if (string.IsNullOrEmpty(S.Message)) ShowBark(line, "");
            else AppendBark(line);
        }

        /// <summary>
        /// 미로를 움직이는 동안 대화 칸의 글이 머무는 시간을 줄이고, 다 지나면 지운다. 한마디가 아닌 글도 새로 바뀌면 글자 수에 맞춰 시간을 잰다.
        /// 미로 스테이지가 아니거나, 대화 중이거나, 파편을 읽는 중에는 지우지 않는다.
        /// dt를 사용하며, 한마디 시계와 대화 칸 글을 바꾼다.
        /// </summary>
        public void TickBark(float dt)
        {
            if (!S.MazeStage || S.Mode != Mode.Gaze || S.Reading || string.IsNullOrEmpty(S.Message))
            {
                BarkTime.Stop();
                return;
            }
            // 글이 찍히는 동안은 머무는 시간을 줄이지 않는다.
            if (!BoxRaised || Typewriter.AnyTyping) return;
            if (!BarkTime.Tick(S.Message, dt)) return;
            S.Message = "";
            ShowNextLine();
        }

        /// <summary>
        /// 한마디 시계를 멈춘다.
        /// 입력값은 없으며, 한마디 시계를 바꾼다.
        /// </summary>
        public void StopBark() => BarkTime.Stop();

        /// <summary>
        /// 대화 칸의 글을 넘긴다. 다음 조사 글이 있으면 띄운다.
        /// 입력값은 없으며, 대화 칸 글과 조사 글 차례를 바꾼다.
        /// </summary>
        public void Skip()
        {
            S.Message = "";
            ShowNextLine();
        }

        /// <summary>
        /// 주운 파편의 글을 문장마다 나눠 조사 글로 차례에 넣고 첫 문장을 대화 칸에 띄운다.
        /// text(파편 글)를 사용하며, 조사 글 차례, FragmentTextShowing, 대화 칸 글을 바꾼다.
        /// </summary>
        public void QueueInvestigation(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            // 대화 칸에 두 줄 안으로 들어가도록 문장 끝과 줄바꿈마다 나눈다. 문장 끝 뒤에 닫는 따옴표가 붙어도 그 뒤에서 나눈다.
            foreach (string line in Regex.Split(text.Replace("\\n", "\n").Trim(), @"(?<=[.!?…][""”]?)\s+|\n+"))
                if (line.Trim().Length > 0) _lineQueue.Enqueue(line.Trim());
            // 파편 글이 다 닫히면 깜빡임 시간을 처음부터 세도록 표시함
            FragmentTextShowing = _lineQueue.Count > 0;
            ShowNextLine();
        }

        /// <summary>
        /// 조사 글 차례의 맨 뒤에 한 줄을 넣는다.
        /// line을 사용하며, 조사 글 차례를 바꾼다.
        /// </summary>
        public void EnqueueLine(string line) => _lineQueue.Enqueue(line);

        /// <summary>
        /// 차례를 기다리는 조사 글이 있으면 다음 글을 서술 한마디로 띄운다.
        /// 조사 글 차례를 사용하며, 차례, _investigationLine, 대화 칸 글, 대화 기록을 바꾼다.
        /// </summary>
        public void ShowNextLine()
        {
            if (_lineQueue.Count == 0) return;
            _investigationLine = _lineQueue.Dequeue();
            ShowBark(_investigationLine, "");
        }

        /// <summary>
        /// 남은 조사 글과 한마디 시계를 지운다. 엔딩을 시작할 때 쓴다.
        /// 입력값은 없으며, 조사 글 차례, _investigationLine, 한마디 시계를 바꾼다.
        /// </summary>
        public void ClearLines()
        {
            _lineQueue.Clear();
            _investigationLine = null;
            BarkTime.Stop();
        }

        /// <summary>
        /// 만남을 다시 시작할 때 대화 칸을 처음 글로 되돌린다.
        /// intro(처음 글)를 사용하며, 대화 칸 글, 조사 글 차례, 한마디 시계, 읽지 않음 표시, FragmentTextShowing을 바꾼다.
        /// </summary>
        public void Reset(string intro)
        {
            S.Message = intro;
            FragmentTextShowing = false;
            ClearLines();
            Unread = false;
        }
    }
}

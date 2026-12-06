using System.Collections.Generic;
using System.Linq;
using System.Text;

using UnityEngine;
using UnityEngine.Localization;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 만남의 대화를 맡는다. 지금 장면, 보일 선택지, 고르기, 대답 줄 넘기기, 장면 이동과 뒤로가기, 공통 선택지, 시작 대화의 상황 글이다.
    /// 조합 대화, 문 질문, 열쇠로 연 문 앞 대화는 고른 뒤 처리를 각 클래스에 넘긴다.
    /// </summary>
    public class DialogueRunner
    {
        // 처음 이야기로 돌아가는 공통 선택지. 표에 없으면 디렉터의 글을 쓴다
        private static readonly LocalizedString ReturnChoiceText = new LocalizedString(LocText.UI, "ui.return_choice");
        // 조합 중 다시 미로로 돌아가는 공통 선택지
        private static readonly LocalizedString CancelCombineText = new LocalizedString(LocText.UI, "dialogue.cancel_combine");
        // 미로 스테이지에서 다시 미로로 돌아가는 공통 선택지
        private static readonly LocalizedString ResumeMazeText = new LocalizedString(LocText.UI, "dialogue.resume_maze");
        // 장면에 뒤로가기 말이 없을 때 쓰는 뒤로가기 말
        private static readonly LocalizedString BackText = new LocalizedString(LocText.UI, "dialogue.back");
        private static readonly LocalizedString NoTalkInGazeText = new LocalizedString(LocText.UI, "msg.no_talk_in_gaze");
        private static readonly LocalizedString LockedChoiceText = new LocalizedString(LocText.UI, "msg.locked_choice");
        // 이미 한 이야기를 다시 고를 때. {name}은 손님 이름
        private static readonly LocalizedString AlreadyText = new LocalizedString(LocText.UI, "msg.already");
        private static readonly LocalizedString GateOpenText = new LocalizedString(LocText.UI, "msg.gate_open");
        private static readonly LocalizedString DilationUpText = new LocalizedString(LocText.UI, "msg.dilation_up");
        private static readonly LocalizedString DilationDownText = new LocalizedString(LocText.UI, "msg.dilation_down");
        // 처음 미로를 들여다볼 때 안내. 표에 없으면 디렉터의 글을 쓴다
        private static readonly LocalizedString FirstGuideText = new LocalizedString(LocText.UI, "msg.first_guide");
        // 처음 이야기로 돌아왔을 때 안내. 표에 없으면 디렉터의 글을 쓴다
        private static readonly LocalizedString ReturnMessageText = new LocalizedString(LocText.UI, "msg.return");

        /// <summary>화면에 보여줄 선택지 하나 (뒤로가기 포함)</summary>
        public struct ChoiceView
        {
            public string Text;
            public bool Available;
            public bool IsBack;
            /// <summary>아직 켜지지 않은 need 플래그들</summary>
            public string Missing;
            /// <summary>이 답이 쓰는 구슬의 단서 플래그. 빨간 문 질문의 고를 수 있는 답이 아니면 null이다.</summary>
            public string OrbFlag;
        }

        private readonly EncounterContext _ctx;
        // 이미 고른 선택지와 화면에 보일 선택지
        private readonly ChoiceFilter _choiceFilter = new ChoiceFilter();
        private readonly List<ChoiceView> _choices = new List<ChoiceView>();
        // 여러 줄 결과를 한 줄씩 넘기는 상태
        private readonly ResponsePager _response = new ResponsePager();
        // 상황 글을 대화 칸에 띄울 때: 상황 글을 띄운 장면, 지금 줄을 넘긴 뒤 띄울 상황 글
        private string _situationShownNode;
        private string _pendingSituation;
        // 마지막으로 상황 문구를 대화 기록에 남긴 장면
        private DialogueScript.Node _loggedNode;

        /// <summary>
        /// 대화를 다룰 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public DialogueRunner(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;
        private EncounterMessages Messages => _ctx.Messages;
        private DialogueScript Script => _ctx.Client.Script;

        /// <summary>지금 대화 장면. id가 비었거나 CSV에 없으면 시작 장면</summary>
        public DialogueScript.Node CurrentNode
        {
            get
            {
                DialogueScript s = Script;
                if (s == null) return null;
                return s.Find(S.CurrentNodeId) ?? s.Root;
            }
        }

        /// <summary>지금 장면에서 뒤로가기('다른 질문을 해볼까요?')를 보여줄지. 미로 스테이지의 대화에는 대신 미로로 돌아가는 공통 선택지가 붙는다.</summary>
        public bool CanGoBack
        {
            get
            {
                DialogueScript.Node n = CurrentNode;
                return !S.MazeStage && n != null && n != Script.Root && n.BackLabel != DialogueScript.NoBack && n.BackLabel != DialogueScript.NoExit;
            }
        }

        /// <summary>대화 중이고 시작 장면이 아니며 4번 칸이 비어 있으면 처음 이야기로 돌아가는 공통 선택지를 고를 수 있다. 상담에서 이 선택지를 끄면 고를 수 없다.</summary>
        public bool CanReturnToStart
        {
            get
            {
                // 뒤로가기가 있는 장면과 빠져나가는 선택지를 막은 장면에는 공통 선택지를 만들지 않는다.
                DialogueScript.Node node = CurrentNode;
                ClientCase c = _ctx.Client.ActiveCase;
                return !S.MazeStage && S.Mode == Mode.Talk && node != null && node != Script.Root && !CanGoBack && node.BackLabel != DialogueScript.NoExit
                       && (c == null || c.ReturnToStartChoice);
            }
        }

        public string ReturnText => LocText.GetOr(ReturnChoiceText, _ctx.Setup.ReturnText);

        /// <summary>다시 미로로 돌아가는 공통 선택지의 글</summary>
        public string ResumeText => _ctx.Combine.Active
            ? LocText.Get(CancelCombineText)
            : LocText.Get(ResumeMazeText);

        /// <summary>선택지 결과를 한 줄씩 넘기는 중인지. 이때는 선택지와 들여다보기 전환을 받지 않는다.</summary>
        public bool IsReadingResponse => S.Mode == Mode.Talk && _response.Active;

        /// <summary>미로 스테이지로 이어지는 반응의 마지막 줄이 떠 있는지. 이 줄을 넘기면 미로가 시작된다.</summary>
        public bool AtMazeEntry => IsReadingResponse && (_response.PendingGoto == DialogueScript.MazeGoto || _response.PendingGoto == DialogueScript.NextSceneGoto) && _response.AtLastLine;

        /// <summary>대답 줄을 넘기는 중이거나 마지막 줄을 막 넘긴 프레임이라 선택지를 고를 수 없는지. 마지막 줄을 넘긴 그 프레임의 Space가 들여다보기를 켜지 않게 한다</summary>
        public bool TalkKeysBlocked => IsReadingResponse || _response.JustFinished;

        /// <summary>선택지를 골라 대답 첫 줄을 막 띄운 프레임인지. 고른 그 누름이 첫 줄을 넘기거나 다 보여 주지 않게 한다</summary>
        public bool ResponseJustBegan => IsReadingResponse && _response.JustBegan;

        /// <summary>
        /// 선택지를 고를 수 있는지 판단한다.
        /// o의 need 플래그들을 사용하며, 모두 켜져 있으면 true를 반환한다.
        /// </summary>
        public static bool IsAvailable(DialogueScript.Choice o) => o != null && Flags.AllSet(o.Need);

        /// <summary>
        /// 지금 장면에서 보여줄 선택지 목록을 만든다. 시작 장면이 아니면 맨 끝에 뒤로가기가 붙는다.
        /// 지금 장면과 플래그를 사용하며, 선택지 목록을 반환한다 (매번 같은 리스트를 다시 채운다).
        /// </summary>
        public IReadOnlyList<ChoiceView> CurrentChoices()
        {
            _choices.Clear();
            DialogueScript.Node node = CurrentNode;
            if (node == null || _ctx.Inquiry.Conclusion.Active) return _choices;
            // 이미 고른 안 좋은 말을 목록에서 제외
            foreach (int i in _choiceFilter.Visible(node))
            {
                DialogueScript.Choice c = node.Choices[i];
                bool ok = IsAvailable(c);
                _choices.Add(new ChoiceView
                {
                    Text = c.Text,
                    Available = ok,
                    Missing = ok ? "" : string.Join(", ", c.Need.Where(f => !Flags.IsOn(f))),
                    // 빨간 문 질문의 고를 수 있는 답에는 그 답이 쓰는 구슬을 붙임
                    OrbFlag = ok && _ctx.Inquiry.IsAbyssQuestion(node) ? _ctx.Inquiry.AnswerOrb(c) : null,
                });
            }
            if (CanGoBack)
                _choices.Add(new ChoiceView
                {
                    Text = string.IsNullOrEmpty(node.BackLabel) ? LocText.Get(BackText) : node.BackLabel,
                    Available = true,
                    IsBack = true,
                    Missing = "",
                });
            return _choices;
        }

        /// <summary>
        /// 장면의 한 선택지가 화면에서 몇 번째인지 찾는다.
        /// node와 choice를 사용하며, 화면 번호(보이지 않으면 -1)를 반환한다.
        /// </summary>
        public int ScreenIndexOf(DialogueScript.Node node, DialogueScript.Choice choice) => _choiceFilter.Visible(node).IndexOf(node.Choices.IndexOf(choice));

        /// <summary>
        /// 숫자키로 고른 번호를 처리한다. 공통 선택지의 번호면 공통 선택지를 고르고, 아니면 그 선택지를 고른다.
        /// 화면 번호 index와 공통 선택지 표시 여부를 사용하며, ChooseCommonChoice 또는 ChooseOption이 바꾸는 상태를 바꾼다.
        /// </summary>
        public void PressChoice(int index)
        {
            if ((CanReturnToStart || _ctx.Judge.CanResumeMaze) && index == CurrentChoices().Count) ChooseCommonChoice();
            else ChooseOption(index);
        }

        /// <summary>
        /// 공통 선택지를 고른다. 조합 대화면 조합을 그만두고, 미로 스테이지의 대화면 미로로 돌아가고, 시작 대화면 처음 이야기로 돌아간다. UI 버튼에서 쓴다.
        /// 입력값은 없으며, 조합 대화, 모드 또는 지금 장면을 바꾼다.
        /// </summary>
        public void ChooseCommonChoice()
        {
            // 대답 마지막 줄을 넘긴 그 누름이나, 만남 화면 밖의 누름으로 공통 선택지가 골라지지 않게 한다.
            if (_response.JustFinished || !_ctx.Setup.AcceptInput) return;
            // 공통 선택지를 고른 순간 고르는 소리를 낸다.
            GameSound.Play(SoundCue.Select);
            if (_ctx.Combine.Active && _ctx.Judge.CanResumeMaze) _ctx.Combine.Cancel();
            else if (_ctx.Judge.CanResumeMaze) _ctx.Explorer.ResumeMaze();
            else ReturnToStart();
        }

        /// <summary>
        /// 대화 선택지를 고른다. 동공을 키우는 좋은 말은 한 번만 통한다. 마지막 번호가 뒤로가기면 이전 장면으로 돌아간다.
        /// 문 질문의 답은 GateInquiry가 먼저 보고, 열쇠로 연 문 앞 대화는 플래그를 대화 끝까지 미룬다.
        /// index를 사용하며, 상대의 동공, 플래그, 문구, 대화 장면 또는 엔딩을 바꾼다.
        /// </summary>
        public void ChooseOption(int index)
        {
            // 대답 마지막 줄을 넘긴 그 누름(Enter, 패드 A)으로 다음 선택지가 골라지지 않게 한다.
            if (S.Mode == Mode.Ending || TalkKeysBlocked || _ctx.Inquiry.Conclusion.Active) return;
            if (S.Mode == Mode.Gaze) { Messages.Show(LocText.Get(NoTalkInGazeText)); return; }
            DialogueScript.Node node = CurrentNode;
            if (node == null || index < 0) return;
            // 화면 번호를 CSV 순번으로 변환
            List<int> visible = _choiceFilter.Visible(node);
            if (index == visible.Count && CanGoBack)
            {
                // 뒤로가기를 고른 순간 고르는 소리를 낸다.
                GameSound.Play(SoundCue.Select);
                GoBack();
                return;
            }
            if (index >= visible.Count) return;
            int choiceIndex = visible[index];
            DialogueScript.Choice o = node.Choices[choiceIndex];
            if (!IsAvailable(o)) { Messages.Show(LocText.Get(LockedChoiceText)); return; }
            // 고를 수 있는 선택지를 고른 순간 고르는 소리를 낸다.
            GameSound.Play(SoundCue.Select);
            bool opensAskedGate = _ctx.Inquiry.CountAnswer(node, o);

            // 같은 말을 반복해서 동공을 키울 수 없게 좋은 말은 한 번만 통한다.
            // 다른 장면으로 넘어가는 말이면 수치는 다시 주지 않고 그 장면으로만 간다 (뒤로 갔다가 다시 들어올 때).
            string key = ChoiceFilter.Key(node, choiceIndex);
            bool helpful = o.Dilation > 0f;
            if (helpful && _choiceFilter.IsUsed(key))
            {
                if (!string.IsNullOrEmpty(o.Goto) && string.IsNullOrEmpty(o.Ending))
                {
                    // 다른 장면으로 넘어가는 말은 다시 골라도 대화 기록에 남긴다.
                    DialogueLog.Add("", _ctx.Client.LogText(() => o.Text), true);
                    ShowResponse(o.Response, "", o.Goto);
                }
                else Messages.Show(LocText.Get(AlreadyText, ("name", LocText.Name(_ctx.Client.Name))));
                return;
            }
            _choiceFilter.MarkUsed(key);
            // 고른 말을 대화 기록에 남긴다.
            DialogueLog.Add("", _ctx.Client.LogText(() => o.Text), true);
            // 빨간 문 질문에서 문을 여는 답은 반응 없이 결론 구슬이나 구슬 넣는 장면으로 넘어간다.
            if (opensAskedGate && _ctx.Inquiry.TakeOpeningAnswer(node, o)) return;

            int openBefore = _ctx.Gates.OpenGateCount();
            if (_ctx.Person != null) _ctx.Person.Dilation = Mathf.Clamp01(_ctx.Person.Dilation + o.Dilation);
            // 열쇠로 연 문 앞 대화는 대화가 끝날 때 선택지의 플래그를 켠다. 문 플래그는 열쇠가 자물쇠에 닿는 순간 이미 켜졌다.
            bool autoTalk = _ctx.Keys.AutoTalk;
            foreach (string f in o.Set)
            {
                if (autoTalk) _ctx.Keys.DeferFlag(f);
                else Flags.Set(f);
            }
            // 결과 분기 조건이 모두 맞을 때만 엔딩으로 가고, 아니면 일반 선택지처럼 진행한다.
            if (!string.IsNullOrEmpty(o.Ending) && Flags.AllSet(o.EndingNeed)) { _ctx.Ending.StartEnding(o.Ending, o.Response); return; }
            var sb = new StringBuilder();
            // 문은 선택지가 켠 플래그로 열린다.
            if (_ctx.Gates.OpenGateCount() > openBefore) sb.Append("\n" + LocText.Get(GateOpenText));
            if (o.Dilation > 0.05f) sb.Append("\n" + LocText.Get(DilationUpText));
            if (o.Dilation < -0.05f) sb.Append("\n" + LocText.Get(DilationDownText));
            if (autoTalk)
            {
                _ctx.Keys.ShowAutoTalkResponse(node, o, sb.ToString());
                return;
            }
            ShowResponse(o.Response, sb.ToString(), o.Goto);
        }

        /// <summary>
        /// 선택지 결과를 대화 칸에 띄운다. 결과가 여러 줄이면 첫 줄만 띄우고 장면 이동을 마지막 줄 뒤로 미룬다.
        /// response(줄바꿈으로 나눈 결과), notes(마지막 줄 뒤에 붙일 안내 문구), gotoId, logLines(보인 줄을 대화 기록에 남길지)를 사용하며,
        /// 대화 칸 글, 결과 넘기기 상태, 대화 기록을 바꾸고, 한 줄이면 바로 장면 이동을 한다.
        /// </summary>
        public void ShowResponse(string response, string notes, string gotoId, bool logLines = true)
        {
            _response.SetLogOnly(logLines);
            string[] lines = (response ?? "").Split('\n');
            if (lines.Length <= 1)
            {
                S.Message = (response ?? "") + notes;
                Messages.Unread = true;
                _ctx.Client.RevealNameIfSaid(S.Message);
                LogShownLine(S.Message);
                AfterResponse(gotoId);
                return;
            }
            lines[lines.Length - 1] += notes;
            S.Message = _response.Begin(lines, gotoId, logLines);
            _ctx.Client.RevealNameIfSaid(S.Message);
            LogShownLine(S.Message);
        }

        /// <summary>
        /// 대화 칸에 막 보인 대답 줄을 대화 기록에 남긴다. 큰따옴표로 시작하면 손님의 말로, 아니면 서술로 남긴다.
        /// line(보인 줄, 줄바꿈 뒤에 붙은 안내 문구는 빼고 남김)과 대화 기록 여부를 사용하며, 대화 기록을 바꾼다.
        /// </summary>
        private void LogShownLine(string line)
        {
            if (!_response.LogLines || string.IsNullOrEmpty(line)) return;
            string text = line.Split('\n')[0];
            if (text.Trim().Length == 0) return;
            if (ClientSession.IsSpokenLine(text)) DialogueLog.Add(_ctx.Client.SpeakerName, _ctx.Client.LogText(() => text), false, Client.PortraitOf(_ctx.Client.Name));
            else DialogueLog.Add("", _ctx.Client.LogText(() => text));
        }

        /// <summary>
        /// 선택지 결과를 다음 줄로 넘긴다. 마지막 줄 다음이면 미뤄 둔 장면 이동을 한다. 입력은 GameFlow가 받아서 이 메서드를 부른다.
        /// 입력값은 없으며, 결과 줄 번호와 대화 칸 글, 대화 장면 또는 엔딩을 바꾼다.
        /// </summary>
        public void NextResponseLine()
        {
            if (!IsReadingResponse) return;
            if (_response.TryNext(out string next))
            {
                S.Message = next;
                _ctx.Client.RevealNameIfSaid(S.Message);
                LogShownLine(S.Message);
                return;
            }
            // 마지막 줄은 대화 칸에 남긴 채 다음 장면으로 간다. 이 줄 뒤에 띄울 상황 글이 있으면 그 글로 바꾼다.
            string gotoId = _response.Finish();
            Messages.Unread = false;
            if (_pendingSituation != null)
            {
                S.Message = _pendingSituation;
                _pendingSituation = null;
                // 미뤄 둔 장면 글이 대화 칸에 뜨는 순간 그 장면에 정한 소리를 낸다.
                GameSound.NoteSceneLine(_situationShownNode);
            }
            AfterResponse(gotoId);
        }

        /// <summary>
        /// 선택지 반응을 다 보인 뒤 다음으로 넘어간다. 조합 대화와 열쇠로 연 문 앞 대화는 그 클래스가 끝낸다.
        /// @maze면 미로 스테이지를 시작하고, @next면 다음 씬 요청을 켜고, 장면 id면 그 장면으로 간다.
        /// 갈 곳이 없으면 시작 대화에서는 그 장면에 머물고, 미로 스테이지의 대화에서는 미로로 돌아간다.
        /// gotoId를 사용하며, 지금 장면, 모드 또는 다음 씬 요청을 바꾼다.
        /// </summary>
        private void AfterResponse(string gotoId)
        {
            if (_ctx.Combine.Active)
            {
                _ctx.Combine.Finish();
                return;
            }
            if (_ctx.Keys.AutoTalk)
            {
                // 문 앞 대화가 다른 장면으로 이어지면 그 장면의 대화가 끝난 뒤에 문 앞 대화를 마친다.
                bool follow = !string.IsNullOrEmpty(gotoId) && gotoId != DialogueScript.MazeGoto && gotoId != DialogueScript.NextSceneGoto && Script?.Find(gotoId) != null;
                if (follow) _ctx.Keys.StartFollowTalk(gotoId);
                else _ctx.Keys.FinishAutoTalk();
                return;
            }
            if (_ctx.Keys.FollowTalk && string.IsNullOrEmpty(gotoId))
            {
                _ctx.Keys.FinishAutoTalk();
                return;
            }
            if (gotoId == DialogueScript.MazeGoto)
            {
                _ctx.Explorer.StartMazeStage();
                // 책상 화면의 시작 대화 끝에서 미로로 들어갈 때도 안내와 상대의 첫마디를 띄움
                _ctx.Guide.ShowGazeStart(LocText.GetOr(FirstGuideText, _ctx.Setup.FirstGuide), true);
            }
            else if (gotoId == DialogueScript.NextSceneGoto) S.NextSceneRequested = true;
            else if (!string.IsNullOrEmpty(gotoId)) GoTo(gotoId);
            else if (S.MazeStage && S.Mode == Mode.Talk) _ctx.Explorer.ResumeMaze();
        }

        /// <summary>
        /// 미로 스테이지에서 계기 장면의 대화를 시작한다. 미로는 멈추고 시선은 그 자리에 남는다.
        /// node를 사용하며, 모드, 지금 장면, 지나온 장면 목록, 속도, 밀려남을 바꾼다.
        /// </summary>
        public void StartMazeTalk(DialogueScript.Node node)
        {
            S.Mode = Mode.Talk;
            _ctx.Halt();
            _ctx.StopBump();
            S.CurrentNodeId = node.Id;
            S.NodeHistory.Clear();
        }

        /// <summary>
        /// 다른 장면으로 간다. 이미 지나온 장면이면 그곳까지 되감는다 (뒤로가기가 꼬이지 않게).
        /// id를 사용하며, 지금 장면과 지나온 장면 목록을 바꾼다.
        /// </summary>
        public void GoTo(string id)
        {
            DialogueScript s = Script;
            if (s == null || s.Find(id) == null) return;
            DialogueScript.Node cur = CurrentNode;
            if (cur != null && cur.Id == id) return;
            List<string> history = S.NodeHistory;
            int seen = history.LastIndexOf(id);
            if (seen >= 0) history.RemoveRange(seen, history.Count - seen);
            else if (cur != null) history.Add(cur.Id);
            S.CurrentNodeId = id;
        }

        /// <summary>
        /// 바로 전 장면으로 돌아간다 ('다른 질문을 해볼까요?').
        /// 지나온 장면 목록을 사용하며, 지금 장면과 문구를 바꾼다.
        /// </summary>
        public void GoBack()
        {
            DialogueScript s = Script;
            DialogueScript.Node node = CurrentNode;
            if (s == null || node == null) return;
            S.Message = string.IsNullOrEmpty(node.BackLabel) ? LocText.Get(BackText) : node.BackLabel;
            Messages.Unread = true;
            List<string> history = S.NodeHistory;
            if (history.Count > 0)
            {
                S.CurrentNodeId = history[history.Count - 1];
                history.RemoveAt(history.Count - 1);
            }
            else S.CurrentNodeId = s.Root != null ? s.Root.Id : "";
        }

        /// <summary>
        /// 공통 선택지를 고르고 대화를 시작 장면으로 되돌린다. 동공, 파편, 이야기 기록은 그대로 둔다.
        /// 입력값은 없으며, 지금 장면과 지나온 장면 목록, 문구를 바꾼다.
        /// </summary>
        public void ReturnToStart()
        {
            if (!CanReturnToStart) return;
            S.CurrentNodeId = Script.Root.Id;
            S.NodeHistory.Clear();
            S.Message = LocText.GetOr(ReturnMessageText, _ctx.Setup.ReturnMessage);
            Messages.Unread = true;
        }

        /// <summary>
        /// 상황 글을 대화 칸에 띄우는 중이면, 시작 대화에서 새로 들어선 장면의 상황 글을 대화 칸에 띄운다.
        /// 대화 칸에 아직 넘기지 않은 줄이 있으면 그 줄을 넘긴 뒤에 띄운다.
        /// SituationInDialogue, 지금 장면, 대화 칸 글과 읽지 않음 표시를 사용하며, _situationShownNode, 대화 칸 글, 결과 넘기기 상태, _pendingSituation을 바꾼다.
        /// </summary>
        public void ShowSituationInDialogue()
        {
            if (!S.SituationInDialogue || S.MazeStage || S.Mode != Mode.Talk || IsReadingResponse) return;
            DialogueScript.Node node = CurrentNode;
            if (node == null || node.Id == _situationShownNode) return;
            _situationShownNode = node.Id;
            string situation = node.Situation;
            if (string.IsNullOrEmpty(situation)) return;
            if (Messages.Unread && !string.IsNullOrEmpty(S.Message))
            {
                // 지금 줄을 한 줄짜리 결과로 다시 세워, 넘기면 상황 글로 바뀌게 한다.
                _response.Begin(new[] { S.Message }, null, _response.LogLines);
                _pendingSituation = situation;
            }
            else
            {
                S.Message = situation;
                // 장면 글이 대화 칸에 뜨는 순간 그 장면에 정한 소리를 낸다.
                GameSound.NoteSceneLine(node.Id);
            }
            Messages.Unread = false;
        }

        /// <summary>
        /// 지금 장면이 마지막으로 기록한 장면과 다르면 그 장면의 상황 문구를 대화 기록에 남긴다.
        /// CurrentNode와 _loggedNode를 사용하며, 대화 기록과 _loggedNode를 바꾼다.
        /// </summary>
        public void LogSituation()
        {
            DialogueScript.Node node = CurrentNode;
            if (node == null || node == _loggedNode) return;
            _loggedNode = node;
            DialogueLog.Add("", _ctx.Client.LogText(() => node.Situation));
        }

        /// <summary>
        /// 결과 넘기기를 멈춘다. 엔딩을 시작할 때 쓴다.
        /// 입력값은 없으며, 결과 넘기기 상태를 바꾼다.
        /// </summary>
        public void StopResponse() => _response.Clear(false);

        /// <summary>
        /// 만남을 다시 시작할 때 대화를 시작 장면으로 되돌린다. 이 대화의 선택지가 켜는 플래그는 끈다 (필드에서 켠 플래그는 유지).
        /// 지금 대화를 사용하며, 결과 넘기기 상태, 고른 선택지 기록, 지금 장면과 지나온 장면, 플래그, 상황 글 상태를 바꾼다.
        /// </summary>
        public void Reset()
        {
            _response.Clear(true);
            _choiceFilter.Clear();
            DialogueScript script = Script;
            S.CurrentNodeId = script != null && script.Root != null ? script.Root.Id : "";
            S.NodeHistory.Clear();
            if (script != null) foreach (string f in script.FlagsSet()) Flags.Set(f, false);
            _situationShownNode = null;
            _pendingSituation = null;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Text;

using UnityEngine.Localization;
using UnityEngine;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 만남의 대화를 맡는다. 지금 장면, 보일 선택지, 고르기, 대답 줄 넘기기, 장면 이동과 뒤로가기, 공통 선택지, 시작 대화의 상황 글이다.
    /// </summary>
    public class DialogueRunner
    {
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
        // 문 앞 대화에서 결과 줄 중 내 말이 시작하는 줄 번호와 줄 수. 그보다 앞 줄은 대화를 시작할 때 이미 남긴 장면 글이다. 문 앞 대화가 아니면 -1이다.
        private int _playerLineFrom = -1;
        private int _playerLineCount;
        // 대화 UI가 선택지가 모두 다 나타났다고 알렸는지와 그때의 장면. 장면이 바뀌면 다시 알릴 때까지 숫자키를 받지 않는다.
        private bool _choicesReady;
        private DialogueScript.Node _choicesReadyNode;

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

        /// <summary>지금 장면에서 뒤로가기('다른 질문을 해볼까요?')를 보여줄지</summary>
        public bool CanGoBack
        {
            get
            {
                DialogueScript.Node n = CurrentNode;
                return n != null && n != Script.Root && n.BackLabel != DialogueScript.NoBack && n.BackLabel != DialogueScript.NoExit;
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
                return S.Mode == Mode.Talk && node != null && node != Script.Root && !CanGoBack && node.BackLabel != DialogueScript.NoExit
                       && (c == null || c.ReturnToStartChoice);
            }
        }

        public string ReturnText => _ctx.Setup.ReturnText;

        /// <summary>선택지 결과를 한 줄씩 넘기는 중인지. 이때는 선택지와 들여다보기 전환을 받지 않는다.</summary>
        public bool IsReadingResponse => S.Mode == Mode.Talk && _response.Active;
        /// <summary>마지막으로 고른 선택지 글</summary>
        // 연출 편집기가 지금 읽는 답의 선택지를 알도록 마지막으로 고른 선택지 글을 알린다.
        public string LastChoiceText { get; private set; } = "";

        /// <summary>한 줄씩 넘기는 글에서 지금 보이는 줄의 번호(첫 줄이 0). IsReadingResponse일 때만 뜻이 있다.</summary>
        public int ResponseLine => _response.Index;

        /// <summary>다음 씬으로 이어지는 반응의 마지막 줄이 떠 있는지. 이 줄을 넘기면 다음 씬으로 간다.</summary>
        public bool AtSceneExit => IsReadingResponse && _response.PendingGoto == DialogueScript.NextSceneGoto && _response.AtLastLine;

        /// <summary>대답 줄을 넘기는 중이거나 마지막 줄을 막 넘긴 프레임이라 선택지를 고를 수 없는지</summary>
        public bool TalkKeysBlocked => IsReadingResponse || _response.JustFinished;

        /// <summary>
        /// 대화 칸의 선택지가 모두 다 나타났는지를 지금 장면과 함께 기억한다. 대화 UI가 매 프레임 부른다.
        /// ready와 CurrentNode를 사용하며, 숫자키를 받을지 정하는 _choicesReady와 _choicesReadyNode를 바꾼다.
        /// </summary>
        public void SetChoicesReady(bool ready)
        {
            _choicesReady = ready;
            _choicesReadyNode = CurrentNode;
        }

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
            if (node == null) return _choices;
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
                });
            }
            if (CanGoBack)
                _choices.Add(new ChoiceView
                {
                    Text = string.IsNullOrEmpty(node.BackLabel) ? (_ctx.Setup.BackLabel.IsEmpty ? "" : _ctx.Setup.BackLabel.GetLocalizedString()) : node.BackLabel,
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
        /// 숫자키로 고른 번호를 처리한다. 공통 선택지의 번호면 공통 선택지를 고르고, 아니면 그 선택지를 고른다. 선택지가 모두 다 나타나기 전에는 받지 않는다.
        /// 화면 번호 index, 선택지가 다 나타났다고 알린 장면, 공통 선택지 표시 여부를 사용하며, ChooseCommonChoice 또는 ChooseOption이 바꾸는 상태를 바꾼다.
        /// </summary>
        public void PressChoice(int index)
        {
            // 대화 UI가 아직 알리지 않았거나 알린 뒤 장면이 바뀌었으면 받지 않는다.
            if (!_choicesReady || _choicesReadyNode != CurrentNode) return;
            if (CanReturnToStart && index == CurrentChoices().Count) ChooseCommonChoice();
            else ChooseOption(index);
        }

        /// <summary>
        /// 공통 선택지를 골라 처음 이야기로 돌아간다. UI 버튼에서 쓴다.
        /// 입력값은 없으며, 지금 장면을 바꾼다.
        /// </summary>
        public void ChooseCommonChoice()
        {
            // 대답 마지막 줄을 넘긴 그 누름이나, 만남 화면 밖의 누름으로 공통 선택지가 골라지지 않게 한다.
            if (_response.JustFinished || !_ctx.Setup.AcceptInput) return;
            // 공통 선택지를 고른 순간 고르는 소리를 낸다.
            GameSound.Play(SoundCue.Select);
            PlayMetrics.ChoiceMade("dialogue", -1, CurrentChoices().Count);
            ReturnToStart();
        }

        /// <summary>
        /// 대화 선택지를 고른다. 동공을 키우는 좋은 말은 한 번만 통한다. 마지막 번호가 뒤로가기면 이전 장면으로 돌아간다.
        /// index를 사용하며, 상대의 동공, 플래그, 문구, 대화 장면 또는 엔딩을 바꾼다.
        /// </summary>
        public void ChooseOption(int index)
        {
            // 대답 마지막 줄을 넘긴 그 누름(Enter, 패드 A)으로 다음 선택지가 골라지지 않게 한다.
            if (S.Mode == Mode.Ending || TalkKeysBlocked) return;
            DialogueScript.Node node = CurrentNode;
            if (node == null || index < 0) return;
            // 화면 번호를 CSV 순번으로 변환
            List<int> visible = _choiceFilter.Visible(node);
            if (index == visible.Count && CanGoBack)
            {
                // 뒤로가기를 고른 순간 고르는 소리를 낸다.
                GameSound.Play(SoundCue.Select);
                PlayMetrics.ChoiceMade("dialogue", index, CurrentChoices().Count);
                GoBack();
                return;
            }
            if (index >= visible.Count) return;
            PlayMetrics.ChoiceMade("dialogue", index, CurrentChoices().Count);
            int choiceIndex = visible[index];
            DialogueScript.Choice o = node.Choices[choiceIndex];
            if (!IsAvailable(o)) { Messages.Show((_ctx.Setup.LockedChoice.IsEmpty ? "" : _ctx.Setup.LockedChoice.GetLocalizedString())); return; }
            // 연출 편집기가 같은 답이 여러 선택지에 있을 때 어느 선택지인지 알도록 고른 선택지 글을 기억한다.
            LastChoiceText = o.Text;
            // 고를 수 있는 선택지를 고른 순간 고르는 소리를 낸다.
            GameSound.Play(SoundCue.Select);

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
                else Messages.Show((_ctx.Setup.Already.IsEmpty ? "" : _ctx.Setup.Already.GetLocalizedString(_ctx.Client.Name)));
                return;
            }
            _choiceFilter.MarkUsed(key);
            // 고른 말을 대화 기록에 남긴다.
            DialogueLog.Add("", _ctx.Client.LogText(() => o.Text), true);
            if (_ctx.Person != null) _ctx.Person.Dilation = Mathf.Clamp01(_ctx.Person.Dilation + o.Dilation);
            foreach (string f in o.Set) Flags.Set(f);
            // 결과 분기 조건이 모두 맞을 때만 엔딩으로 가고, 아니면 일반 선택지처럼 진행한다.
            if (!string.IsNullOrEmpty(o.Ending) && Flags.AllSet(o.EndingNeed)) { _ctx.Ending.StartEnding(o.Ending, o.Response); return; }
            var sb = new StringBuilder();
            if (o.Dilation > 0.05f) sb.Append("\n" + (_ctx.Setup.DilationUp.IsEmpty ? "" : _ctx.Setup.DilationUp.GetLocalizedString()));
            if (o.Dilation < -0.05f) sb.Append("\n" + (_ctx.Setup.DilationDown.IsEmpty ? "" : _ctx.Setup.DilationDown.GetLocalizedString()));
            ShowResponse(o.Response, sb.ToString(), o.Goto);
        }

        /// <summary>
        /// 선택지 결과를 대화 칸에 띄운다. 결과가 여러 줄이면 첫 줄만 띄우고 장면 이동을 마지막 줄 뒤로 미룬다.
        /// response(줄바꿈으로 나눈 결과), notes(마지막 줄 뒤에 붙일 안내 문구), gotoId, logLines(보인 줄을 대화 기록에 남길지),
        /// playerLineFrom(결과 줄 중 내 말이 시작하는 줄 번호, 없으면 -1), playerLineCount(내 말의 줄 수)를 사용하며,
        /// 대화 칸 글, 결과 넘기기 상태, 대화 기록을 바꾸고, 한 줄이면 바로 장면 이동을 한다. 내 말이 든 문 앞 대화는 한 줄이어도 넘기기로 보인다.
        /// </summary>
        public void ShowResponse(string response, string notes, string gotoId, bool logLines = true, int playerLineFrom = -1, int playerLineCount = 0)
        {
            _response.SetLogOnly(logLines);
            _playerLineFrom = playerLineFrom;
            _playerLineCount = playerLineCount;
            string[] lines = (response ?? "").Split('\n');
            // 문 앞 대화의 내 말 한 줄은 바로 다음 장면 글에 덮이지 않도록 넘기기로 보여, 화면에 나온 뒤 기록되게 한다.
            if (lines.Length <= 1 && playerLineFrom < 0)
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
        /// 결과 줄 사이에 내 말이 끼어 있으면 줄 번호로 가른다. 내 말보다 앞 줄(이미 남긴 장면 글)은 건너뛰고, 내 말 줄은 내 말로, 그 뒤 줄은 대답으로 남긴다.
        /// line(보인 줄, 줄바꿈 뒤에 붙은 안내 문구는 빼고 남김), 대화 기록 여부, 지금 줄 번호, _playerLineFrom·_playerLineCount를 사용하며, 대화 기록을 바꾼다.
        /// </summary>
        private void LogShownLine(string line)
        {
            if (!_response.LogLines || string.IsNullOrEmpty(line)) return;
            string text = line.Split('\n')[0];
            if (text.Trim().Length == 0) return;
            // 문 앞 대화는 장면 글, 내 말, 대답 순서로 보이므로 글자가 아니라 줄 번호로 가른다.
            if (_playerLineFrom >= 0 && _response.Active)
            {
                int index = _response.Index;
                if (index < _playerLineFrom) return;
                if (index < _playerLineFrom + _playerLineCount)
                {
                    DialogueLog.Add("", _ctx.Client.LogText(() => text), true);
                    return;
                }
            }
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
        /// 선택지 반응을 다 보인 뒤 다음으로 넘어간다. @next면 다음 씬 요청을 켜고, 장면 id면 그 장면으로 간다. 갈 곳이 없으면 그 장면에 머문다.
        /// gotoId를 사용하며, 지금 장면 또는 다음 씬 요청을 바꾼다.
        /// </summary>
        private void AfterResponse(string gotoId)
        {
            if (gotoId == DialogueScript.NextSceneGoto) S.NextSceneRequested = true;
            else if (!string.IsNullOrEmpty(gotoId)) GoTo(gotoId);
        }

        /// <summary>
        /// 지정한 대화 장면 id로 즉시 이동한다. 진행 중인 반응 넘기기와 이동 기록을 정리하고 대화 모드로 전환한다.
        /// nodeId를 사용하며, 모드, 현재 장면 id, 지나온 장면 목록, 상황 글 표시 상태를 바꾼다.
        /// </summary>
        public void JumpToNode(string nodeId)
        {
            DialogueScript s = Script;
            if (s == null || s.Find(nodeId) == null) return;
            StopResponse();
            S.Mode = Mode.Talk;
            S.CurrentNodeId = nodeId;
            S.NodeHistory.Clear();
            _situationShownNode = null;
            _pendingSituation = null;
            DialogueScript.Node node = CurrentNode;
            if (node != null && !string.IsNullOrEmpty(node.Situation)) S.Message = node.Situation;
            Messages.Unread = false;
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
            S.Message = string.IsNullOrEmpty(node.BackLabel) ? (_ctx.Setup.BackLabel.IsEmpty ? "" : _ctx.Setup.BackLabel.GetLocalizedString()) : node.BackLabel;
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
            S.Message = _ctx.Setup.ReturnMessage;
            Messages.Unread = true;
        }

        /// <summary>
        /// 상황 글을 대화 칸에 띄우는 중이면, 시작 대화에서 새로 들어선 장면의 상황 글을 대화 칸에 띄운다.
        /// 대화 칸에 아직 넘기지 않은 줄이 있으면 그 줄을 넘긴 뒤에 띄운다.
        /// SituationInDialogue, 지금 장면, 대화 칸 글과 읽지 않음 표시를 사용하며, _situationShownNode, 대화 칸 글, 결과 넘기기 상태, _pendingSituation을 바꾼다.
        /// </summary>
        public void ShowSituationInDialogue()
        {
            if (!S.SituationInDialogue || S.Mode != Mode.Talk || IsReadingResponse) return;
            DialogueScript.Node node = CurrentNode;
            if (node == null || node.Id == _situationShownNode) return;
            _situationShownNode = node.Id;
            string situation = node.Situation;
            if (string.IsNullOrEmpty(situation)) return;
            bool unread = Messages.Unread && !string.IsNullOrEmpty(S.Message);
            IReadOnlyList<string> lines = node.SituationLines;
            if (lines.Count > 1)
            {
                var lead = new List<string>();
                if (unread) lead.Add(S.Message);
                for (int i = 0; i < lines.Count - 1; i++) lead.Add(lines[i]);
                _response.Begin(lead.ToArray(), null, true);
                _pendingSituation = situation;
                if (!unread)
                {
                    S.Message = lines[0];
                    GameSound.NoteSceneLine(node.Id);
                    LogShownLine(lines[0]);
                }
            }
            else if (unread)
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
        /// 지금 장면이 마지막으로 기록한 장면과 다르면 그 장면의 상황 문구를 대화 기록에 남긴다. 큰따옴표로 시작하면 손님의 말로, 아니면 서술로 남긴다.
        /// CurrentNode와 _loggedNode를 사용하며, 대화 기록과 _loggedNode를 바꾼다.
        /// </summary>
        public void LogSituation()
        {
            DialogueScript.Node node = CurrentNode;
            if (node == null || node == _loggedNode) return;
            _loggedNode = node;
            // 상대가 묻는 말로 여는 장면은 대답 줄과 같게 상대의 말풍선으로 남긴다.
            if (ClientSession.IsSpokenLine(node.Situation)) DialogueLog.Add(_ctx.Client.SpeakerName, _ctx.Client.LogText(() => node.Situation), false, Client.PortraitOf(_ctx.Client.Name));
            else DialogueLog.Add("", _ctx.Client.LogText(() => node.Situation));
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

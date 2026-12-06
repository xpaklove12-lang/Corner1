using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 잠긴 문 앞의 추리를 맡는다. 문의 의문 문장, 문 질문 대화, 정답을 고른 뒤의 결론 구슬, 빨간 문(동공 입구)에 넣을 구슬이다.
    /// </summary>
    public class GateInquiry
    {
        private static readonly LocalizedString DilationUpText = new LocalizedString(LocText.UI, "msg.dilation_up");

        /// <summary>단서가 모자란 잠긴 문에 막힐 때마다 화면 가운데에 띄울 내담자에 대한 의문. 뒤에 문을 여는 플래그가 붙는다</summary>
        public const string TRIGGER_GATE_QUESTION = "gate_question:";

        private readonly EncounterContext _ctx;
        private readonly List<string> _gateAskClues = new List<string>();
        // 결론 구슬 연출 상태와 문 열림 연출 뒤에 보일 정답 반응
        private readonly GateConclusion _conclusion = new GateConclusion();
        // 마지막으로 막힌 잠긴 문과, 지금 의문 문장을 띄우고 있는 문
        private MazeGate _lastBlockedGate;
        private MazeGate _questionGate;

        /// <summary>
        /// 문 앞 추리를 다룰 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public GateInquiry(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;
        private IrisMaze Maze => _ctx.Maze;

        /// <summary>빨간 문 질문에서 문을 여는 답을 골랐을 때 넣을 구슬의 색과 모양 씨앗(결론 구슬이면 섞은 색과 결론 문장 씨앗)을 함께 알린다. 받은 쪽은 구슬 넣는 장면을 보여 준 뒤 StartKeyTalk를 부른다.</summary>
        public event Action<Color, int> AnswerOrbChosen;

        /// <summary>추리 문의 정답을 고른 뒤 결론 구슬 연출의 상태(읽기 전용)</summary>
        public IConclusionView Conclusion => _conclusion;

        /// <summary>지금 화면 가운데에 띄울 잠긴 문의 의문 문장(이름 칸을 채우기 전 글). 그 문 옆에 있는 동안만 있고, 없으면 null이다.</summary>
        public string ActiveGateQuestion { get; private set; }

        /// <summary>지금 의문 문장을 띄우고 있는 문. 열쇠를 끼울 자물쇠다</summary>
        public MazeGate QuestionGate => _questionGate;

        /// <summary>추리 문 앞에서 틀린 답을 고른 횟수. 바뀌면 돌던 단서 구슬이 흔들린다.</summary>
        public int GateAskMisses { get; private set; }

        /// <summary>추리 질문 문의 질문에 답하는 대화 중인지. 질문은 대화 칸에 보인다.</summary>
        public bool IsGateAsk
        {
            get
            {
                DialogueScript.Node node = _ctx.Dialogue.CurrentNode;
                return S.MazeStage && S.Mode == Mode.Talk && node != null && node.Trigger.StartsWith(TRIGGER_GATE_QUESTION);
            }
        }

        /// <summary>
        /// 시선이 잠긴 문에 막혔음을 기억한다.
        /// gate를 사용하며, 마지막으로 막힌 문을 바꾼다.
        /// </summary>
        public void NoteBlocked(MazeGate gate) => _lastBlockedGate = gate;

        /// <summary>
        /// 방금 막힌 문의 의문 문장 장면에 선택지가 있고 문이 아직 닫혀 있으면, 그 장면으로 미로 대화를 시작한다. 의문 문장은 대화 칸에, 답은 선택지로 나온다.
        /// flag, 마지막으로 막힌 문, gate_question 계기 장면을 사용하며, 시작했으면 true를 반환하고 모드, 지금 장면, 대화 칸 글을 바꾼다.
        /// </summary>
        public bool StartGateAsk(string flag)
        {
            DialogueScript.Node node = _ctx.Client.Script?.FindTrigger(TRIGGER_GATE_QUESTION + flag);
            if (node == null || node.Choices.Count == 0 || Flags.IsOn(flag)) return false;
            if (_lastBlockedGate == null || _lastBlockedGate.RequiredFlag != flag) return false;
            _ctx.Dialogue.StartMazeTalk(node);
            S.Message = node.Situation;
            return true;
        }

        /// <summary>
        /// 추리 질문으로 여는 문 앞 대화 중이면, 그 문을 여는 답에 필요한 단서 중 이미 모은 것을 모은다. 대화 중이 아니거나 문이 이미 열렸으면 비어 있다.
        /// 지금 장면의 gate_question 계기, 그 장면 선택지의 need와 set, 플래그를 사용하며, 매번 같은 리스트를 다시 채워 반환한다.
        /// </summary>
        public IReadOnlyList<string> GateAskClues()
        {
            _gateAskClues.Clear();
            DialogueScript.Node node = S.MazeStage && S.Mode == Mode.Talk && !S.InAbyss ? _ctx.Dialogue.CurrentNode : null;
            if (node == null || !node.Trigger.StartsWith(TRIGGER_GATE_QUESTION)) return _gateAskClues;
            string gateFlag = node.Trigger.Substring(TRIGGER_GATE_QUESTION.Length);
            if (Flags.IsOn(gateFlag)) return _gateAskClues;
            foreach (DialogueScript.Choice c in node.Choices)
            {
                if (Array.IndexOf(c.Set, gateFlag) < 0) continue;
                foreach (string f in c.Need)
                    if (Flags.IsOn(f) && !_gateAskClues.Contains(f)) _gateAskClues.Add(f);
            }
            return _gateAskClues;
        }

        /// <summary>
        /// 방금 막힌 문의 의문 문장을 화면 가운데에 띄운다. 그 문 옆을 떠나면 TickGateQuestion이 지운다. 처음 띄울 때만 대화 기록에 서술로 남긴다.
        /// flag, 마지막으로 막힌 문, gate_question 계기 장면을 사용하며, ActiveGateQuestion, _questionGate, 나온 계기 기록, 대화 기록을 바꾼다.
        /// </summary>
        public void ShowGateQuestion(string flag)
        {
            string key = TRIGGER_GATE_QUESTION + flag;
            DialogueScript.Node node = _ctx.Client.Script?.FindTrigger(key);
            if (node == null || _lastBlockedGate == null || _lastBlockedGate.RequiredFlag != flag) return;
            if (_ctx.Triggers.MarkFired(key)) DialogueLog.Add("", _ctx.Client.LogText(() => node.Situation));
            _questionGate = _lastBlockedGate;
            ActiveGateQuestion = node.Situation;
        }

        /// <summary>
        /// 다음에 열 문과 그 의문 문장을 찾는다. 닫힌 문 중 순서가 빠른 것을 고르고 동공 문(순서 0)은 마지막이다.
        /// 미로의 문과 순서, gate_question 계기 장면을 사용하며, 문을 반환하고 문장을 question에 쓴다. 없으면 둘 다 null이다.
        /// </summary>
        public MazeGate NextGate(out string question)
        {
            question = null;
            if (Maze == null || _ctx.Client.Script == null) return null;
            foreach (MazeGate g in Maze.GetComponentsInChildren<MazeGate>(false)
                .Where(g => !g.CanPass(_ctx.Person))
                .OrderBy(g => g.Order <= 0 ? int.MaxValue : g.Order))
            {
                question = _ctx.Client.Script.FindTrigger(TRIGGER_GATE_QUESTION + g.RequiredFlag)?.Situation;
                if (!string.IsNullOrEmpty(question)) return g;
            }
            return null;
        }

        /// <summary>
        /// 시선이 의문을 띄운 문 옆 칸을 떠났거나, 미로를 움직이는 중이 아니면 의문 문장을 지운다.
        /// _questionGate와 시선 칸을 사용하며, ActiveGateQuestion과 _questionGate를 바꾼다.
        /// </summary>
        public void TickGateQuestion()
        {
            if (_questionGate == null) return;
            bool keep = S.MazeStage && S.Mode == Mode.Gaze && !S.InAbyss && IsNextToGate(_questionGate);
            if (keep) return;
            ClearQuestion();
        }

        /// <summary>
        /// 띄운 의문 문장을 지운다.
        /// 입력값은 없으며, ActiveGateQuestion과 _questionGate를 바꾼다.
        /// </summary>
        public void ClearQuestion()
        {
            _questionGate = null;
            ActiveGateQuestion = null;
        }

        /// <summary>
        /// 시선이 있는 칸의 안쪽이나 바깥쪽 원호가 그 문인지 판단한다.
        /// gate와 시선의 고리, 칸을 사용하며, 문 옆 칸이면 true를 반환한다.
        /// </summary>
        private bool IsNextToGate(MazeGate gate)
        {
            int ring = _ctx.Cursor.Ring;
            int sector = _ctx.Cursor.Sector;
            if (Maze.IsArcOpen(ring, sector, out MazeGate inner) && inner == gate) return true;
            return ring > 0 && Maze.IsArcOpen(ring - 1, sector, out MazeGate outer) && outer == gate;
        }

        /// <summary>
        /// 지금 의문을 띄운 문을 여는 구슬의 색을 정한다. 그 구슬을 아직 만들지 않았어도 조합 장면을 거슬러 올라가 만들어질 색을 계산한다.
        /// _questionGate와 그 문의 gate 계기 장면을 사용하며, 색을 반환하고 문이 없거나 구슬을 알 수 없으면 null을 반환한다.
        /// </summary>
        public Color? ActiveGateKeyColor()
        {
            if (_questionGate == null) return null;
            DialogueScript.Choice choice = _ctx.Gates.GateChoice(_questionGate.RequiredFlag, out _);
            if (choice == null || choice.Need.Length == 0) return null;
            return _ctx.Inventory.KeyColorOf(choice.Need[0]);
        }

        /// <summary>
        /// 장면이 빨간 문(동공 입구)의 질문 장면인지 판단한다. 미로 스테이지에서 그 문의 gate_question 계기 장면이면 빨간 문 질문이다.
        /// node와 지금 미로의 문을 사용하며, 빨간 문 질문이면 true를 반환한다.
        /// </summary>
        public bool IsAbyssQuestion(DialogueScript.Node node)
        {
            if (!S.MazeStage || Maze == null || node == null || !node.Trigger.StartsWith(TRIGGER_GATE_QUESTION)) return false;
            string gateFlag = node.Trigger.Substring(TRIGGER_GATE_QUESTION.Length);
            foreach (MazeGate g in Maze.GetComponentsInChildren<MazeGate>(false))
                if (g.Ring == Maze.Rings - 1 && g.RequiredFlag == gateFlag) return true;
            return false;
        }

        /// <summary>
        /// 답이 쓰는 구슬을 찾는다. 답의 need 가운데 단서 칸에 있는 첫 단서가 그 구슬이다.
        /// o의 need와 단서 목록을 사용하며, 구슬의 단서 플래그(없으면 null)를 반환한다.
        /// </summary>
        public string AnswerOrb(DialogueScript.Choice o)
        {
            IReadOnlyList<string> clues = _ctx.Inventory.Clues();
            foreach (string f in o.Need)
                if (clues.Contains(f)) return f;
            return null;
        }

        /// <summary>
        /// 문 질문 장면에서 고른 답이 그 문을 여는 답인지 가린다. 틀린 답이면 돌던 단서 구슬이 흔들리도록 틀린 횟수를 센다.
        /// node(지금 장면)와 o(고른 답)를 사용하며, 문을 여는 답이면 true를 반환하고 GateAskMisses를 바꾼다.
        /// </summary>
        public bool CountAnswer(DialogueScript.Node node, DialogueScript.Choice o)
        {
            bool gateAsk = S.MazeStage && node.Trigger.StartsWith(TRIGGER_GATE_QUESTION);
            bool opensAskedGate = gateAsk && Array.IndexOf(o.Set, node.Trigger.Substring(TRIGGER_GATE_QUESTION.Length)) >= 0;
            if (gateAsk && !opensAskedGate) GateAskMisses++;
            return opensAskedGate;
        }

        /// <summary>
        /// 빨간 문 질문에서 문을 여는 답을 골랐을 때, 돌던 구슬을 결론 구슬로 합치거나 반응 없이 그 답의 구슬을 넣는 장면으로 넘어간다.
        /// node(질문 장면)와 o(고른 답)를 사용하며, 넘어갔으면 true를 반환하고 결론 연출 또는 열쇠 사용 대기 상태를 바꾼다.
        /// </summary>
        public bool TakeOpeningAnswer(DialogueScript.Node node, DialogueScript.Choice o)
        {
            if (IsAbyssQuestion(node) && StartConclusion(o))
            {
                _conclusion.MarkAbyss(node);
                return true;
            }
            return StartAnswerOrb(node, o);
        }

        /// <summary>
        /// 빨간 문 질문에서 문을 여는 답을 고르면 대화를 닫고 그 답의 구슬을 넣는 장면을 기다리게 한다. 장면이 끝나면 StartKeyTalk가 심연으로 데려간다.
        /// node(질문 장면), o(고른 답), orbColor(넣을 구슬 색, 없으면 답이 쓰는 구슬 색), orbSeed(구슬 모양 씨앗, 없으면 답이 쓰는 구슬 씨앗)를 사용하며,
        /// 시작했으면 true를 반환하고 열쇠 사용 대기 상태와 모드를 바꾼 뒤 AnswerOrbChosen을 알린다.
        /// </summary>
        private bool StartAnswerOrb(DialogueScript.Node node, DialogueScript.Choice o, Color? orbColor = null, int? orbSeed = null)
        {
            if (!IsAbyssQuestion(node)) return false;
            string orb = AnswerOrb(o);
            if (orb == null) return false;
            string gateFlag = node.Trigger.Substring(TRIGGER_GATE_QUESTION.Length);
            _ctx.Keys.Hold(orb, gateFlag, Maze.Rings - 1);
            S.Message = "";
            _ctx.Explorer.ResumeMaze();
            // 결론 구슬이면 섞은 색과 결론 씨앗, 아니면 답이 쓰는 구슬의 색과 씨앗을 넘김
            AnswerOrbChosen?.Invoke(orbColor ?? _ctx.Inventory.ClueColor(orb), orbSeed ?? KeyGraphic.SeedOf(orb));
            return true;
        }

        /// <summary>
        /// 추리 문의 정답을 골랐을 때 돌던 단서가 있고 연출이 연결돼 있으면 결론 구슬 연출을 시작한다. 플래그와 반응은 연출이 끝날 때까지 미룬다.
        /// o(고른 정답), GateAskClues, 마지막으로 막힌 문, 결론 구슬 연출 연결을 사용하며, 시작했으면 true를 반환하고 결론 연출 상태와 대화 칸 글을 바꾼다.
        /// </summary>
        private bool StartConclusion(DialogueScript.Choice o)
        {
            if (_ctx.Setup.ClueOrbit == null || _lastBlockedGate == null) return false;
            IReadOnlyList<string> clues = GateAskClues();
            if (clues.Count == 0) return false;
            _conclusion.Begin(clues, o, _lastBlockedGate, _ctx.Gates.OpenGates());
            S.Message = "";
            _ctx.Messages.Unread = false;
            return true;
        }

        /// <summary>
        /// 결론 구슬이 문에 박히면 GateClueOrbit이 부른다. 정답의 동공 변화, 플래그, 감정을 반영하고 열린 문을 연출 차례에 넣은 뒤 미로로 돌아간다.
        /// 정답 반응은 문 열림 연출 뒤에 보이도록 미뤄 둔다. 빨간 문 질문이면 대신 결론 구슬 색으로 구슬 넣는 장면을 열고 합쳐진 단서를 단서 칸에서 뺀다.
        /// 결론 연출 상태를 사용하며, 동공, 플래그, 감정, 문 열림 차례, 미뤄 둔 반응, 모드(빨간 문이면 열쇠 사용 대기와 쓴 단서)를 바꾸고 결론 연출 상태를 비운다.
        /// </summary>
        public void FinishConclusion()
        {
            if (!_conclusion.Active) return;
            DialogueScript.Choice o = _conclusion.Choice;
            HashSet<MazeGate> openBefore = _conclusion.OpenBefore;
            // 빨간 문이면 플래그와 반응 없이 결론 구슬 색으로 구슬 넣는 장면으로 넘어감
            DialogueScript.Node abyssNode = _conclusion.AbyssNode;
            Color orbColor = _conclusion.MixColor(_ctx.Inventory.ClueColor);
            List<string> merged = new List<string>(_conclusion.Clues);
            _conclusion.Clear();
            // 결론 구슬 모양은 돌던 결론 구슬처럼 결론 문장으로 정함
            if (abyssNode != null && StartAnswerOrb(abyssNode, o, orbColor, KeyGraphic.SeedOf(o.Text)))
            {
                // 합쳐진 구슬들은 결론 구슬 하나가 되었으므로 장면을 연 뒤 단서 칸에서 모두 뺌
                foreach (string f in merged) _ctx.Inventory.Consume(f);
                return;
            }
            Person person = _ctx.Person;
            if (person != null) person.Dilation = Mathf.Clamp01(person.Dilation + o.Dilation);
            foreach (string f in o.Set) Flags.Set(f);
            EyeMazeEmotion emotion = _ctx.Setup.EyeEmotion;
            if (o.Emotion.HasValue && emotion != null) emotion.Change(o.Emotion.Value, _ctx.Client.ActiveCase);
            _ctx.Gates.QueueOpenedGates(openBefore);
            _conclusion.Defer(o.Response ?? "", o.Dilation > 0.05f ? "\n" + LocText.Get(DilationUpText) : "", o.Goto);
            _ctx.Explorer.ResumeMaze();
        }

        /// <summary>
        /// 결론 구슬로 문이 열린 뒤 미뤄 둔 정답 반응이 있으면 대화 칸에 보인다. 다 넘기면 미로로 돌아간다.
        /// 미뤄 둔 반응을 사용하며, 모드와 결과 넘기기 상태를 바꾸고 미뤄 둔 반응을 비운다.
        /// </summary>
        public void ShowDeferredResponse()
        {
            if (!_conclusion.HasDeferredResponse) return;
            _conclusion.TakeDeferred(out string response, out string notes, out string gotoId);
            S.Mode = Mode.Talk;
            _ctx.Halt();
            _ctx.Dialogue.ShowResponse(response, notes, gotoId);
        }

        /// <summary>
        /// 만남을 다시 시작할 때 결론 연출과 미뤄 둔 반응, 막힌 문과 의문 문장을 지운다.
        /// 입력값은 없으며, 결론 연출 상태, 미뤄 둔 반응, 마지막으로 막힌 문, 의문 문장을 바꾼다.
        /// </summary>
        public void Reset()
        {
            _conclusion.Clear();
            _conclusion.ClearDeferred();
            _lastBlockedGate = null;
            ClearQuestion();
        }
    }
}

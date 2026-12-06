using System;

using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>
    /// 두 단서를 조합하는 일을 맡는다. 조합 화면이 열려 있는지, 조합 장면의 추리 대화, 맞는 답으로 구슬 만들기, 조합 안내다.
    /// </summary>
    public class CombineTalk
    {
        /// <summary>두 구슬을 조합할 때의 계기. 뒤에 두 단서 플래그를 +로 이어 붙인다(순서 상관없음)</summary>
        private const string TRIGGER_COMBINE = ClueInventory.TRIGGER_COMBINE;

        // 구슬을 들고 이야기를 걸 수 있는 문이 생겼을 때 안내
        private static readonly LocalizedString GateTalkReadyText = new LocalizedString(LocText.UI, "msg.gate_talk_ready");
        // 조합 대화를 시작할 때 안내
        private static readonly LocalizedString CombineHintText = new LocalizedString(LocText.UI, "msg.combine_hint");

        private readonly EncounterContext _ctx;
        // 조합 대화의 장면과 두 단서
        private DialogueScript.Node _node;
        private string _a;
        private string _b;
        // 이 만남에서 조합 안내를 이미 보였는지
        private bool _hintShown;

        /// <summary>
        /// 조합을 다룰 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public CombineTalk(EncounterContext ctx) => _ctx = ctx;

        /// <summary>조합 대화가 끝날 때. 만든 구슬 플래그를 넘기고, 틀렸거나 그만두면 null을 넘긴다</summary>
        public event Action<string> CombineFinished;

        /// <summary>조합 화면이 열려 있는지</summary>
        public bool IsCombining { get; private set; }

        /// <summary>조합 화면에서 처음 고른 단서 플래그</summary>
        public string CombineFirst { get; private set; }

        /// <summary>조합 장면의 추리 대화 중인지</summary>
        public bool Active => _node != null;

        /// <summary>
        /// 조합 화면을 연다. 그동안 미로가 움직이지 않고 계기를 띄우지 않는다.
        /// flag(처음 고른 단서)를 사용하며, IsCombining, CombineFirst, 속도를 바꾼다.
        /// </summary>
        public void BeginCombine(string flag)
        {
            IsCombining = true;
            CombineFirst = flag;
            _ctx.Halt();
        }

        /// <summary>
        /// 조합 화면을 닫는다.
        /// 입력값은 없으며, IsCombining과 CombineFirst를 바꾼다.
        /// </summary>
        public void EndCombine()
        {
            IsCombining = false;
            CombineFirst = null;
        }

        /// <summary>
        /// 두 단서의 조합 장면이 있으면 그 추리 대화를 시작한다. 질문은 대화 칸에, 답은 선택지로 나온다.
        /// a, b(두 단서 플래그)와 combine 계기 장면을 사용하며, 시작했으면 true를 반환하고 조합 대화 상태, 모드, 지금 장면, 대화 칸 글을 바꾼다.
        /// </summary>
        public bool StartCombineTalk(string a, string b)
        {
            DialogueScript s = _ctx.Client.Script;
            DialogueScript.Node node = s?.FindTrigger(TRIGGER_COMBINE + a + "+" + b) ?? s?.FindTrigger(TRIGGER_COMBINE + b + "+" + a);
            if (node == null) return false;
            _node = node;
            _a = a;
            _b = b;
            // 답을 고르면 구슬 플래그가 바로 켜지므로, 새로 열 수 있게 된 문을 찾을 기준을 조합 전에 잡음
            _ctx.Gates.CaptureReadyGates();
            _ctx.Dialogue.StartMazeTalk(node);
            _ctx.State.Message = node.Situation;
            return true;
        }

        /// <summary>
        /// 조합 대화의 답을 다 보인 뒤 미로로 돌아간다. 맞는 답으로 구슬 플래그가 켜졌으면 두 단서를 쓰고 새 구슬을 단서 칸에 넣는다.
        /// 새 구슬로 이야기를 꺼낼 수 있게 된 문이 생기면 안내를 붙인다.
        /// 조합 대화 장면, 두 단서, 플래그를 사용하며, 단서 목록, 모드, 대화 칸 글을 바꾸고 CombineFinished를 부른다.
        /// </summary>
        public void Finish()
        {
            DialogueScript.Node node = _node;
            _node = null;
            string made = null;
            foreach (DialogueScript.Choice c in node.Choices)
                foreach (string f in c.Set)
                    if (Flags.IsOn(f) && !_ctx.Inventory.IsMade(f)) made = f;
            _ctx.Explorer.ResumeMaze();
            if (made != null)
            {
                _ctx.Inventory.AddCombined(made, _a, _b);
                if (_ctx.Gates.TakeNewReadyGate()) _ctx.Messages.ShowOrAppendBark(LocText.Get(GateTalkReadyText));
                _ctx.Inventory.NotifyAdded(made);
            }
            CombineFinished?.Invoke(made);
        }

        /// <summary>
        /// 조합 대화를 그만두고 미로로 돌아간다. 추리 질문을 지워 대화 칸이 내려가게 한다.
        /// 입력값은 없으며, 조합 대화 상태, 대화 칸 글, 모드를 바꾸고 CombineFinished에 null을 넘긴다.
        /// </summary>
        public void Cancel()
        {
            _node = null;
            _ctx.State.Message = "";
            _ctx.Explorer.ResumeMaze();
            CombineFinished?.Invoke(null);
        }

        /// <summary>
        /// 조합할 수 있는 두 단서를 이 만남에서 처음 모았으면, 파편 글 뒤에 단서 칸을 열어 조합하라는 안내를 한 번 붙인다.
        /// 대화의 combine 계기, 플래그, 쓴 단서 목록, _hintShown을 사용하며, 조사 글 차례와 _hintShown을 바꾼다.
        /// </summary>
        public void QueueHint()
        {
            DialogueScript script = _ctx.Client.Script;
            if (_hintShown || script == null) return;
            foreach (DialogueScript.Node node in script.Nodes)
            {
                if (!node.Trigger.StartsWith(TRIGGER_COMBINE)) continue;
                string[] pair = node.Trigger.Substring(TRIGGER_COMBINE.Length).Split('+');
                if (pair.Length != 2 || !Flags.IsOn(pair[0]) || !Flags.IsOn(pair[1])) continue;
                if (_ctx.Inventory.IsConsumed(pair[0]) || _ctx.Inventory.IsConsumed(pair[1])) continue;
                _hintShown = true;
                _ctx.Messages.EnqueueLine(LocText.Get(CombineHintText));
                return;
            }
        }

        /// <summary>
        /// 만남을 다시 시작할 때 조합 상태와 조합 안내 기록을 지운다.
        /// 입력값은 없으며, 조합 대화 상태, _hintShown, IsCombining, CombineFirst를 바꾼다.
        /// </summary>
        public void Reset()
        {
            _node = null;
            _hintShown = false;
            EndCombine();
        }
    }
}

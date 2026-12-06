using UnityEngine.Localization;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 미로 스테이지의 계기를 맡는다. 문에 막힘과 파편 줍기 같은 계기를 기다리는 줄에 넣고, 띄울 수 있을 때 하나씩 꺼내 대화 CSV의 계기 장면을 띄운다.
    /// </summary>
    public class MazeTriggers
    {
        /// <summary>단서가 모자란 잠긴 문에 처음 막혔을 때의 계기</summary>
        private const string TRIGGER_GATE_WAIT = "gate_wait:";

        // 구슬을 들고 이야기를 걸 수 있는 문이 생겼을 때 안내
        private static readonly LocalizedString GateTalkReadyText = new LocalizedString(LocText.UI, "msg.gate_talk_ready");

        private readonly EncounterContext _ctx;
        private readonly TriggerQueue _triggers = new TriggerQueue();

        /// <summary>
        /// 계기를 다룰 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public MazeTriggers(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;

        /// <summary>다음 파편 계기 뒤에 새로 이야기를 꺼낼 수 있게 된 문 안내를 붙일지</summary>
        public bool GateHintPending { get; set; }

        /// <summary>파편 계기가 아직 기다리는 줄에 있는지</summary>
        public bool HasPendingPickup => _triggers.HasPendingWith(FragmentPickup.TRIGGER_PICKUP);

        /// <summary>
        /// 미로 스테이지의 계기를 기다리는 줄에 넣는다. 이미 줄에 있으면 넣지 않는다.
        /// key와 미로 스테이지 여부를 사용하며, 기다리는 계기를 바꾼다.
        /// </summary>
        public void Queue(string key)
        {
            if (!S.MazeStage) return;
            _triggers.Enqueue(key);
        }

        /// <summary>
        /// 계기를 나온 것으로 기록한다.
        /// key를 사용하며, 처음 나왔으면 true를 반환하고 나온 계기 기록을 바꾼다.
        /// </summary>
        public bool MarkFired(string key) => _triggers.MarkFired(key);

        /// <summary>
        /// 미로를 움직이는 중이고 읽기, 깜빡임, 열쇠 끼우기, 심연이 아니면 기다리는 계기를 하나 꺼내 장면을 띄운다.
        /// 잠긴 문 계기는 문 질문이나 의문 문장이 되고, 단서가 모자라면 gate_wait 장면이 된다. 파편 계기에는 새로 열린 문 안내를 붙인다.
        /// 기다리는 계기와 상황 판단을 사용하며, 기다리는 계기, GateHintPending과 FireTrigger가 바꾸는 상태를 바꾼다.
        /// </summary>
        public void Process()
        {
            // 대화 칸에 글이 떠 있는 동안에는 그 글이 끝날 때까지 기다린다.
            if (!_triggers.HasPending || _ctx.Judge.TriggersHeld) return;
            string key = _triggers.Next;
            // 문에 닿은 계기는 움직여도 되는 한마디(빨간 문 잠김 글 등)가 떠 있어도 기다리지 않고 의문 문장을 띄움
            bool approachOverBark = key.StartsWith(MazeExplorer.PENDING_APPROACH) && _ctx.Messages.IsFreeMoveBark;
            if (_ctx.Judge.MessageHoldsMaze && !approachOverBark) return;
            _triggers.Dequeue();
            if (key.StartsWith(MazeExplorer.PENDING_APPROACH))
            {
                string flag = key.Substring(MazeExplorer.PENDING_APPROACH.Length);
                // 의문 문장 장면에 선택지가 있는 문은 그 질문에 답해야 열린다.
                if (_ctx.Inquiry.StartGateAsk(flag)) return;
                // 잠긴 문에 닿으면 의문 문장과 구슬 홈이 나오고, 문 앞 대화는 맞는 구슬을 써야 나온다.
                _ctx.Inquiry.ShowGateQuestion(flag);
                if (!_ctx.Gates.IsGateTalkReady(flag)) Fire(TRIGGER_GATE_WAIT + flag, true);
                return;
            }
            bool fired = Fire(key, true);
            if (!key.StartsWith(FragmentPickup.TRIGGER_PICKUP) || !GateHintPending) return;
            GateHintPending = false;
            // 파편 장면이 대화를 시작했으면 안내는 붙이지 않는다.
            if (S.Mode != Mode.Gaze) return;
            string hint = LocText.Get(GateTalkReadyText);
            if (fired) _ctx.Messages.AppendBark(hint);
            else _ctx.Messages.ShowBark(hint, "");
        }

        /// <summary>
        /// 계기에 맞는 장면을 찾아 한마디로 보이거나 대화를 시작한다.
        /// key와 once(이미 나온 계기면 다시 띄우지 않을지)를 사용하며, 장면을 띄웠으면 true를 반환하고 나온 계기 기록과 모드 또는 한마디를 바꾼다.
        /// </summary>
        private bool Fire(string key, bool once)
        {
            DialogueScript.Node node = _ctx.Client.Script?.FindTrigger(key);
            if (node == null || (once && _triggers.WasFired(key))) return false;
            _triggers.MarkFired(key);
            if (node.IsBark) _ctx.Messages.ShowBark(node.Situation, node.Speaker);
            else _ctx.Dialogue.StartMazeTalk(node);
            return true;
        }

        /// <summary>
        /// 기다리는 계기를 모두 지운다. 엔딩을 시작할 때 쓴다.
        /// 입력값은 없으며, 기다리는 계기를 바꾼다.
        /// </summary>
        public void ClearPending() => _triggers.ClearPending();

        /// <summary>
        /// 만남을 다시 시작할 때 계기 기록과 기다리는 계기, 문 안내 표시를 지운다.
        /// 입력값은 없으며, 계기 상태와 GateHintPending을 바꾼다.
        /// </summary>
        public void Reset()
        {
            _triggers.Clear();
            GateHintPending = false;
        }
    }
}

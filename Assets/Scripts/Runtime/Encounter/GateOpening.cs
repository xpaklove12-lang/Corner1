using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 잠긴 문이 열리는 일을 맡는다. 열린 문 세기, 새로 열린 문의 열림 연출, 이야기를 꺼낼 수 있는 문, 문 앞 대화 장면의 선택지 찾기다.
    /// </summary>
    public class GateOpening
    {
        /// <summary>단서를 다 모은 잠긴 문에 막혔을 때의 계기. 뒤에 문을 여는 플래그가 붙는다</summary>
        public const string TRIGGER_GATE = "gate:";

        private readonly EncounterContext _ctx;
        // 열리는 연출을 기다리는 문, 지금 연출 중인 문과 진행 시간
        private readonly GateReveal _reveal = new GateReveal();
        // 파편을 줍거나 조합하기 전과 뒤에 이야기를 꺼낼 수 있던 문
        private readonly HashSet<string> _readyGatesBefore = new HashSet<string>();
        private readonly HashSet<string> _readyGatesNow = new HashSet<string>();

        /// <summary>
        /// 문 열림을 다룰 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public GateOpening(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;
        private IrisMaze Maze => _ctx.Maze;

        /// <summary>문이 열리는 연출을 보여 주는 중인지. 이때는 움직이거나 단서 칸을 열 수 없다.</summary>
        public bool IsRevealing => _reveal.Active;

        /// <summary>문이 열리는 연출이 시작되었는지. 그 전에는 남은 글을 넘길 수 있다</summary>
        public bool RevealStarted => _reveal.Started;

        /// <summary>문이 열리는 연출에서 화면이 문으로 다가간 정도. 0이면 원래 자리, 1이면 문을 크게 비춘 자리다.</summary>
        public float RevealZoom => _reveal.Zoom(_ctx.Setup.RevealTiming);

        /// <summary>문이 열리는 연출에서 화면이 다가갈 문의 월드 자리. 연출 중이 아니면 원점이다.</summary>
        public Vector3 RevealTarget => _reveal.Target;

        /// <summary>
        /// 지금 손님의 미로에서 지나갈 수 있는 문의 수를 센다.
        /// 활성화된 문과 상대를 사용하며, 열린 문의 수(미로가 없으면 0)를 반환한다.
        /// </summary>
        public int OpenGateCount() => Maze != null ? Maze.GetComponentsInChildren<MazeGate>(false).Count(g => g.CanPass(_ctx.Person)) : 0;

        /// <summary>
        /// 지금 손님의 미로에서 지나갈 수 있는 문을 모은다.
        /// 활성화된 문과 상대를 사용하며, 열린 문 집합(미로가 없으면 빈 집합)을 반환한다.
        /// </summary>
        public HashSet<MazeGate> OpenGates() => Maze != null ? new HashSet<MazeGate>(Maze.GetComponentsInChildren<MazeGate>(false).Where(g => g.CanPass(_ctx.Person))) : new HashSet<MazeGate>();

        /// <summary>
        /// before 뒤에 새로 열린 문을 찾는다. 미로 스테이지면 그 문을 잠긴 모양으로 붙잡아 두고 열리는 연출 차례에 넣는다.
        /// before와 지금 열린 문, 미로 스테이지 여부를 사용하며, 새로 열린 문의 수를 반환하고 문의 Reveal과 문 열림 차례를 바꾼다.
        /// </summary>
        public int QueueOpenedGates(HashSet<MazeGate> before)
        {
            int count = 0;
            foreach (MazeGate g in OpenGates())
            {
                if (before.Contains(g)) continue;
                count++;
                if (!S.MazeStage) continue;
                g.Reveal = 0f;
                _reveal.Enqueue(g);
            }
            return count;
        }

        /// <summary>
        /// 문이 열리는 연출을 진행한다. 미로로 돌아와 대화 칸의 글이 사라지면 대화 칸이 내려가기를 기다리고,
        /// 화면이 문으로 다가가 문이 빛나며 사라진 뒤 화면이 돌아온다. 끝나면 미뤄 둔 정답 반응을 보인다.
        /// dt와 문 열림 차례, 연출 시간 설정값을 사용하며, 연출 상태, 문의 Reveal, 미뤄 둔 반응을 바꾼다.
        /// </summary>
        public void TickReveal(float dt)
        {
            bool canTake = S.MazeStage && S.Mode == Mode.Gaze && !S.InAbyss;
            bool textClear = string.IsNullOrEmpty(S.Message) && !_ctx.Messages.HasQueuedLines && !S.Reading && !_ctx.Judge.BlinkPlaying;
            bool done = _reveal.Tick(dt, _ctx.Setup.RevealTiming, canTake, textClear, _ctx.Halt);
            if (done) _ctx.Inquiry.ShowDeferredResponse();
        }

        /// <summary>
        /// 문의 gate 계기 장면에서 그 문 플래그를 켜는 선택지를 찾는다.
        /// flag와 지금 대화를 사용하며, 선택지(없으면 null)를 반환하고 그 장면을 node에 쓴다.
        /// </summary>
        public DialogueScript.Choice GateChoice(string flag, out DialogueScript.Node node)
        {
            node = _ctx.Client.Script?.FindTrigger(TRIGGER_GATE + flag);
            return node?.Choices.Find(c => Array.IndexOf(c.Set, flag) >= 0);
        }

        /// <summary>
        /// 구슬이 빨간 문(동공 입구)을 여는 구슬인지 판단한다. 마지막 고리의 문 중 gate 계기 장면에서 문 플래그를 켜는 선택지의 need에 이 구슬이 있으면 그렇다.
        /// key(구슬 플래그), 지금 미로의 문, 대화 장면을 사용하며, 빨간 문을 여는 구슬이면 true를 반환한다.
        /// </summary>
        public bool OpensAbyssGate(string key)
        {
            if (Maze == null || string.IsNullOrEmpty(key)) return false;
            foreach (MazeGate g in Maze.GetComponentsInChildren<MazeGate>(true))
            {
                if (g.Ring != Maze.Rings - 1) continue;
                DialogueScript.Choice choice = GateChoice(g.RequiredFlag, out _);
                if (choice != null && Array.IndexOf(choice.Need, key) >= 0) return true;
            }
            return false;
        }

        /// <summary>
        /// 지금 미로에서 고리와 문 플래그가 같은 문을 찾는다. 깜빡임으로 문 오브젝트가 다시 만들어져도 같은 자리의 문을 찾는 데 쓴다.
        /// flag(문 플래그)와 ring(문이 있는 고리)을 사용하며, 찾은 문 또는 null을 반환한다.
        /// </summary>
        public MazeGate FindGate(string flag, int ring)
        {
            if (Maze == null) return null;
            foreach (MazeGate g in Maze.GetComponentsInChildren<MazeGate>(false))
                if (g.Ring == ring && g.RequiredFlag == flag) return g;
            return null;
        }

        /// <summary>
        /// 문 앞 대화에서 그 문을 여는 이야기를 꺼낼 수 있는지 판단한다. 문이 아직 닫혀 있고, gate 계기 장면에 그 플래그를 켜는 고를 수 있는 선택지가 있어야 한다.
        /// flag(문을 여는 플래그)와 지금 대화, 플래그를 사용하며, 꺼낼 수 있으면 true를 반환한다.
        /// </summary>
        public bool IsGateTalkReady(string flag)
        {
            DialogueScript.Node node = _ctx.Client.Script?.FindTrigger(TRIGGER_GATE + flag);
            return node != null && !Flags.IsOn(flag) && node.Choices.Any(c => c.Set.Contains(flag) && DialogueRunner.IsAvailable(c));
        }

        /// <summary>
        /// 지금 이야기를 꺼낼 수 있는 문을 기억해 둔다. 파편을 줍거나 조합하기 전에 부르고, 뒤에 TakeNewReadyGate로 비교한다.
        /// 지금 대화의 gate 계기 장면들을 사용하며, 기억해 둔 문을 다시 채운다.
        /// </summary>
        public void CaptureReadyGates() => CollectReadyGates(_readyGatesBefore);

        /// <summary>
        /// 기억해 둔 뒤 새로 이야기를 꺼낼 수 있게 된 문이 있는지 보고, 기억을 비운다.
        /// 기억해 둔 문과 지금 꺼낼 수 있는 문을 사용하며, 새 문이 있으면 true를 반환하고 기억해 둔 문을 비운다.
        /// </summary>
        public bool TakeNewReadyGate()
        {
            CollectReadyGates(_readyGatesNow);
            bool newGate = _readyGatesNow.Any(g => !_readyGatesBefore.Contains(g));
            _readyGatesBefore.Clear();
            return newGate;
        }

        /// <summary>
        /// 지금 이야기를 꺼낼 수 있는 문의 플래그를 모은다.
        /// 지금 대화의 gate 계기 장면들을 사용하며, into를 다시 채운다.
        /// </summary>
        private void CollectReadyGates(HashSet<string> into)
        {
            into.Clear();
            DialogueScript s = _ctx.Client.Script;
            if (s == null) return;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_GATE)) continue;
                string flag = n.Trigger.Substring(TRIGGER_GATE.Length);
                if (IsGateTalkReady(flag)) into.Add(flag);
            }
        }

        /// <summary>
        /// 만남을 다시 시작할 때 문 열림 연출과 기억해 둔 문을 지운다. 붙잡아 둔 문은 열린 모양으로 돌려놓는다.
        /// 입력값은 없으며, 문 열림 차례, 문의 Reveal, 기억해 둔 문을 바꾼다.
        /// </summary>
        public void Reset()
        {
            _readyGatesBefore.Clear();
            _reveal.Clear();
        }
    }
}

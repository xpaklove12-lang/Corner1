using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 단서 칸의 열쇠로 잠긴 문을 여는 일을 맡는다. 열쇠가 맞는지 가리기, 문 여는 장면 뒤 문 열기, 문 쪽으로 다가간 뒤 선택지 없이 이어지는 문 앞 대화다.
    /// 빨간 문(동공 입구)은 문 앞 대화 없이 심연으로 빨려 들어간다.
    /// </summary>
    public class KeyGate
    {
        /// <summary>단서 칸의 열쇠를 사용했을 때의 결과. Busy는 깜빡임이나 미로 변화 중이라 지금은 쓰지 못한다는 뜻이다</summary>
        public enum UseResult { NoLock, Wrong, Right, Busy }

        private readonly EncounterContext _ctx;
        // 열쇠를 끼운 뒤 문 앞 대화가 끝날 때까지의 상태
        private readonly KeyGateTalk _talk = new KeyGateTalk();

        /// <summary>
        /// 열쇠 문을 다룰 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public KeyGate(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;

        /// <summary>맞는 열쇠를 끼운 뒤 문 앞 대화가 끝날 때까지의 상태(읽기 전용)</summary>
        public IKeyGateTalkView View => _talk;

        /// <summary>열쇠를 쓰는 장면이나 문 쪽으로 다가가는 장면을 기다리는 중인지</summary>
        public bool Pending => _talk.Pending;

        /// <summary>열쇠로 연 문 앞 대화를 선택지 없이 진행하는 중인지</summary>
        public bool AutoTalk => _talk.AutoTalk;

        /// <summary>열쇠로 연 문 앞 대화에 이어지는 장면에서 선택지를 고르는 중인지</summary>
        public bool FollowTalk => _talk.FollowTalk;

        /// <summary>
        /// 쓸 열쇠와 열 문을 기억하고 장면을 기다리게 한다. 빨간 문 질문의 답 구슬도 이 길로 문을 연다.
        /// key, gateFlag, ring을 사용하며, 열쇠 사용 대기 상태를 바꾼다.
        /// </summary>
        public void Hold(string key, string gateFlag, int ring) => _talk.Hold(key, gateFlag, ring);

        /// <summary>
        /// 문 앞 대화가 끝날 때 켤 플래그를 미뤄 둔다.
        /// flag를 사용하며, 미뤄 둔 플래그를 바꾼다.
        /// </summary>
        public void DeferFlag(string flag) => _talk.DeferFlag(flag);

        /// <summary>
        /// 단서 칸의 열쇠를 지금 의문을 띄운 문의 자물쇠에 끼운다. 그 문의 gate 계기 장면에서 문 플래그를 켜는 선택지의 need에 이 열쇠가 있고, need를 모두 모았으면 맞는 열쇠다.
        /// 맞으면 문 여는 장면이 나오는 동안 움직이지 않게 하고, 열 문을 기억해 둔다. 장면이 끝나면 StartKeyTalk를 불러야 한다.
        /// flag(열쇠 단서 플래그)와 의문을 띄운 문, 대화 장면, 플래그를 사용하며, 결과를 반환하고 열쇠 사용 대기 상태를 바꾼다.
        /// </summary>
        public UseResult UseKey(string flag)
        {
            MazeGate lockGate = _ctx.Inquiry.QuestionGate;
            if (!_ctx.Judge.CanTryKey || lockGate == null || string.IsNullOrEmpty(flag)) return UseResult.NoLock;
            string gateFlag = lockGate.RequiredFlag;
            DialogueScript.Choice choice = _ctx.Gates.GateChoice(gateFlag, out _);
            bool right = choice != null && !Flags.IsOn(gateFlag) && Array.IndexOf(choice.Need, flag) >= 0 && DialogueRunner.IsAvailable(choice);
            if (!right) return UseResult.Wrong;
            // 맞는 열쇠라도 눈을 깜빡이거나 미로가 바뀌는 중이면 문 여는 장면과 겹치지 않게 쓰지 않음
            if (_ctx.Judge.KeyBusy) return UseResult.Busy;
            // 열쇠는 자물쇠에 닿는 순간 문을 열며 함께 쓰므로 여기서는 맞는지만 정하고 열 문을 기억함
            _talk.Hold(flag, gateFlag, lockGate.Ring);
            _ctx.Halt();
            return UseResult.Right;
        }

        /// <summary>
        /// 맞는 열쇠의 문 여는 장면이 끝나는 순간 열쇠를 쓰고 문을 연다. 문은 먼지로 흩어지기 시작하고, 의문 문장을 지운 뒤 문 쪽으로 다가간다.
        /// 장면이 나오는 동안 깜빡임으로 문이 다시 만들어졌으면 같은 고리에서 같은 문 플래그를 가진 지금 문을 연다. 빨간 문은 심연으로 빨려 들어간다.
        /// 기억해 둔 열쇠와 문, 그 문의 gate 계기 장면을 사용하며, 쓴 단서, 문 플래그, 문의 먼지, 의문 문장, 열쇠 사용 대기 상태, 대화 칸 글을 바꾼다.
        /// </summary>
        public void StartKeyTalk()
        {
            if (!_talk.TakeHeld(out string key, out string gateFlag, out int ring)) return;
            _ctx.Inquiry.ClearQuestion();
            DialogueScript.Choice choice = _ctx.Gates.GateChoice(gateFlag, out DialogueScript.Node node);
            IrisMaze maze = _ctx.Maze;
            // 빨간 문은 질문의 답으로 여므로 문 앞 대화 장면이 없어도 열고, 문 앞 대화와 먼지, 미로 변화 없이 심연으로 빨려 들어감
            if (maze != null && ring == maze.Rings - 1)
            {
                _ctx.Inventory.Consume(key);
                Flags.Set(gateFlag);
                _ctx.StopBump();
                _ctx.Halt();
                if (_ctx.DoorFx != null) _ctx.DoorFx.StartAbyssPull();
                return;
            }
            if (choice == null) return;
            _ctx.Inventory.Consume(key);
            MazeGate gate = _ctx.Gates.FindGate(gateFlag, ring);
            // 먼지는 문 쪽으로 다 다가간 뒤에 흩어지기 시작함
            if (gate == null && maze != null) maze.MarkGateDissolved(ring);
            // 문 앞 대화를 바로 띄우지 않고, 열쇠 사용 대기를 유지한 채 문 쪽으로 다가가 먼지가 다 흩어진 뒤 대화를 시작함
            _talk.WaitForDoor();
            // 다가가는 동안 대화 칸에 남은 글이 화면을 가리지 않게 지움
            S.Message = "";
            if (_ctx.DoorFx != null) _ctx.DoorFx.BeginKeyGate(gate, gateFlag);
        }

        /// <summary>
        /// 문 쪽으로 다가가 먼지를 보여 준 뒤 문 앞 대화를 시작한다. 선택지는 문 플래그가 켜지기 전 상태로 고르고, 고른 뒤 문 플래그를 켠다.
        /// 문 연출 컴포넌트가 먼지가 다 흩어지면 부른다. gateFlag와 문 앞 대화 장면을 사용하며, 열쇠 사용 대기 상태, 모드, 자동 대화 상태, 플래그를 바꾼다.
        /// </summary>
        public void StartDoorTalk(string gateFlag)
        {
            _talk.StopWaiting();
            DialogueScript.Choice choice = _ctx.Gates.GateChoice(gateFlag, out DialogueScript.Node node);
            if (choice == null) return;
            _ctx.Dialogue.StartMazeTalk(node);
            // 문 앞 대화는 곧바로 대답 줄을 넘기므로, 화면 첫 줄인 장면 설명을 내 말보다 먼저 기록한다.
            _ctx.Dialogue.LogSituation();
            _talk.BeginAutoTalk();
            _ctx.Dialogue.ChooseOption(_ctx.Dialogue.ScreenIndexOf(node, choice));
            Flags.Set(gateFlag);
            if (_ctx.DoorFx != null) _ctx.DoorFx.OnDoorTalkStarted();
        }

        /// <summary>
        /// 문 앞 대화에서 고른 선택지의 반응을 장면 설명, 내 말, 반응 순서로 한 줄씩 보인다.
        /// 각 줄은 대화 칸에 보일 때 기록되며, 내 말은 내 말로, 따옴표로 시작하는 반응은 상대의 말로, 나머지는 서술로 남는다.
        /// node(문 앞 대화 장면), o(고른 선택지), notes(마지막 줄 뒤 안내)를 사용하며, 대화 기록과 결과 넘기기 상태를 바꾼다.
        /// </summary>
        public void ShowAutoTalkResponse(DialogueScript.Node node, DialogueScript.Choice o, string notes)
        {
            // 넘기지 않은 반응이 대화 기록에 먼저 보이지 않도록 줄이 보일 때 기록하고, 내 말은 장면 설명 다음 줄 번호로 알려 준다.
            int playerLineFrom = string.IsNullOrEmpty(node.Situation) ? 0 : node.Situation.Split('\n').Length;
            _ctx.Dialogue.ShowResponse(AutoTalkLines(node, o), notes, o.Goto, true, playerLineFrom, o.Text.Split('\n').Length);
        }

        /// <summary>
        /// 문 앞 대화의 반응이 끝난 뒤 이어지는 장면으로 간다. 그 장면의 장면 설명을 대화 칸에 띄우고 선택지를 고르게 한다.
        /// 이 대화가 끝나면 FinishAutoTalk로 문 앞 대화를 마친다. gotoId(이어지는 장면)를 사용하며, 자동 대화 상태, 지금 장면, 대화 칸 글을 바꾼다.
        /// </summary>
        public void StartFollowTalk(string gotoId)
        {
            _talk.BeginFollowTalk();
            _ctx.Dialogue.GoTo(gotoId);
            DialogueScript.Node node = _ctx.Dialogue.CurrentNode;
            S.Message = node != null ? node.Situation : "";
            _ctx.Messages.Unread = false;
        }

        /// <summary>
        /// 구슬로 연 문 앞 대화의 줄을 만든다. 장면 설명, 내 말, 반응 줄 순서다.
        /// node의 장면 설명과 o의 글과 반응을 사용하며, 줄바꿈으로 이은 글을 반환한다.
        /// </summary>
        private static string AutoTalkLines(DialogueScript.Node node, DialogueScript.Choice o)
        {
            var lines = new List<string>();
            if (!string.IsNullOrEmpty(node.Situation)) lines.Add(node.Situation);
            // 주인공의 말은 따옴표 없이 넣어 상대의 말과 구분되게 함
            lines.Add(o.Text);
            if (!string.IsNullOrEmpty(o.Response)) lines.Add(o.Response);
            return string.Join("\n", lines);
        }

        /// <summary>
        /// 열쇠로 연 문 앞 대화가 끝났을 때 미뤄 둔 플래그를 켜고 미로로 돌아간다. 열쇠로 문을 열었거나 새로 열린 문이 있으면 눈이 경련하다 감기며 미로가 바뀐 뒤에 알린다.
        /// 깊이 옵션을 켠 미로에서 지금 깊이의 동공 쪽 문을 열쇠로 열었으면 대화 칸을 비우고 경련 대신 바로 다음 깊이로 파고든다.
        /// 미뤄 둔 플래그와 열쇠로 문을 열었는지, 연 문의 고리를 사용하며, 플래그, 자동 대화 상태, 모드, 대화 칸 글, 문 연출이나 파고들기를 바꾼다.
        /// </summary>
        public void FinishAutoTalk()
        {
            int openBefore = _ctx.Gates.OpenGateCount();
            // 문은 열쇠가 닿는 순간 이미 열렸으므로, 열쇠로 연 문도 대화 뒤에 열렸다고 알림
            bool keyOpened = _talk.EndAutoTalk(f => Flags.Set(f));
            _ctx.Explorer.ResumeMaze();
            if (!keyOpened && _ctx.Gates.OpenGateCount() <= openBefore) return;
            // 깊이 옵션을 켠 미로에서 지금 깊이의 동공 쪽 문을 열었으면, 눈 경련과 미로 바뀜 없이 바로 다음 깊이로 파고든다.
            IrisMaze maze = _ctx.Maze;
            if (keyOpened && maze != null && maze.HasDeeperDepth && _ctx.DoorFx != null && _ctx.DoorFx.GateRing == maze.DepthLastRing)
            {
                // 문 앞 대화의 마지막 글을 비워, 대화 칸을 띄운 채로 빨려 들기와 파동이 나오지 않게 한다.
                S.Message = "";
                _ctx.DoorFx.EndZoom();
                _ctx.Explorer.DiveDeeper();
                return;
            }
            if (_ctx.DoorFx != null) _ctx.DoorFx.OnDoorTalkFinished();
        }

        /// <summary>
        /// 문을 연 뒤 눈이 경련하기 시작할 때 문 연출 컴포넌트가 부른다. 밀려남을 멈추고, 문 앞 대화의 마지막 글이 남지 않게 대화 칸을 비운다.
        /// 입력값은 없으며, 밀려남과 대화 칸 글을 바꾼다.
        /// </summary>
        public void OnDoorChangeStart()
        {
            _ctx.StopBump();
            S.Message = "";
        }

        /// <summary>
        /// 문을 연 뒤의 장면이 끝나면 문 연출 컴포넌트가 부른다. 문이 열렸다는 한마디를 이동을 막지 않게 띄워, 바로 문 자리를 지나갈 수 있게 한다.
        /// 입력값은 없으며, 대화 칸 글과 움직여도 되는 한마디를 바꾼다.
        /// </summary>
        public void ShowDoorOpenedBark()
        {
            _ctx.Messages.ShowBark(Strings.Get("msg.gate_open"), "");
            _ctx.Messages.MarkFreeMove();
        }

        /// <summary>
        /// 만남을 다시 시작할 때 열쇠 사용 대기와 문 앞 대화 상태를 지운다.
        /// 입력값은 없으며, 열쇠 문 상태를 바꾼다.
        /// </summary>
        public void Reset() => _talk.Clear();
    }
}

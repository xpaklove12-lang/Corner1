using System;

namespace EyeMaze
{
    /// <summary>
    /// 만남을 나눠 맡은 클래스들을 한곳에 모은다. 각 클래스는 이 묶음을 받아 상태와 씬 부품, 다른 클래스를 찾는다.
    /// 디렉터가 한 번 만들고, 클래스끼리는 만들어진 뒤에만 서로를 부른다.
    /// </summary>
    public class EncounterContext
    {
        /// <summary>
        /// 설정과 상태로 나눈 클래스들을 모두 만든다.
        /// setup(씬 연결과 Inspector 값), state(직렬화된 진행 상태), resetAll(만남을 처음으로 되돌리는 방법)을 사용하며, 모든 클래스를 만든다.
        /// </summary>
        public EncounterContext(IEncounterSetup setup, EncounterState state, Action resetAll)
        {
            Setup = setup;
            State = state;
            ResetAll = resetAll;
            Judge = new EncounterJudge(this);
            Client = new ClientSession(this);
            Messages = new EncounterMessages(this);
            Dialogue = new DialogueRunner(this);
            Guide = new EncounterGuide(this);
            Explorer = new MazeExplorer(this);
            Fragments = new FragmentPickup(this);
            Triggers = new MazeTriggers(this);
            Inquiry = new GateInquiry(this);
            Gates = new GateOpening(this);
            Combine = new CombineTalk(this);
            Keys = new KeyGate(this);
            Ending = new AbyssEnding(this);
            Input = new EncounterInput(this);
            Inventory = new ClueInventory(() => Fragments.All, () => Client.Script);
        }

        public IEncounterSetup Setup { get; }
        public EncounterState State { get; }

        /// <summary>만남을 처음 상태로 되돌린다. 디렉터의 ResetAll이다</summary>
        public Action ResetAll { get; }

        public EncounterJudge Judge { get; }
        public ClientSession Client { get; }
        public EncounterMessages Messages { get; }
        public DialogueRunner Dialogue { get; }
        public EncounterGuide Guide { get; }
        public MazeExplorer Explorer { get; }
        public FragmentPickup Fragments { get; }
        public MazeTriggers Triggers { get; }
        public GateInquiry Inquiry { get; }
        public GateOpening Gates { get; }
        public CombineTalk Combine { get; }
        public KeyGate Keys { get; }
        public AbyssEnding Ending { get; }
        public EncounterInput Input { get; }
        public ClueInventory Inventory { get; }

        public IrisMaze Maze => Setup.Maze;
        public GazeCursor Cursor => Setup.Cursor;
        public Person Person => Setup.Person;
        public EyeMazeMovement Movement => Setup.Movement;
        public EyeMazeBlink Blink => Setup.Blink;
        public EyeMazeDoorFx DoorFx => Setup.DoorFx;
        public EyeMazeDive Dive => Setup.Dive;

        /// <summary>
        /// 시선의 이동을 멈춘다. 이동 컴포넌트가 없는 씬에서는 아무것도 하지 않는다.
        /// 입력값은 없으며, 이동 컴포넌트의 속도를 바꾼다.
        /// </summary>
        public void Halt()
        {
            if (Movement != null) Movement.Halt();
        }

        /// <summary>
        /// 벽에 부딪힌 뒤의 밀려남과 초점 요동을 멈춘다. 이동 컴포넌트가 없는 씬에서는 아무것도 하지 않는다.
        /// 입력값은 없으며, 이동 컴포넌트의 밀려남 상태를 바꾼다.
        /// </summary>
        public void StopBump()
        {
            if (Movement != null) Movement.StopBump();
        }
    }
}

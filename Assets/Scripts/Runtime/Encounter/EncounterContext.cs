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
            Ending = new AbyssEnding(this);
            Input = new EncounterInput(this);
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
        public AbyssEnding Ending { get; }
        public EncounterInput Input { get; }

        public Person Person => Setup.Person;
    }
}

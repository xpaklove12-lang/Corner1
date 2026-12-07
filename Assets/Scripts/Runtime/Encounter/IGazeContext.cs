namespace EyeMaze
{
    /// <summary>
    /// 시선 이동, 깜빡임, 문 연출 컴포넌트가 읽는 만남 상태다.
    /// 컴포넌트는 디렉터를 직접 알지 않고 이 인터페이스로만 상태를 읽으며, 일어난 일은 이벤트로 알린다.
    /// </summary>
    public interface IGazeContext
    {
        /// <summary>손님 눈 속 미로</summary>
        IrisMaze Maze { get; }
        /// <summary>시선 점</summary>
        GazeCursor Cursor { get; }
        /// <summary>지금 손님</summary>
        Person Person { get; }
        /// <summary>동공 한가운데의 가장 반짝이는 파편</summary>
        CoreFragment Core { get; }
        /// <summary>문을 연 뒤의 화면 연출. 없는 씬이면 null이다</summary>
        EyeMazeDoorFx DoorFx { get; }
        /// <summary>눈을 들여다보는 중인지</summary>
        bool Gazing { get; }
        /// <summary>시선이 움직일 수 없는 상태인지</summary>
        bool SteerBlocked { get; }
        /// <summary>동공 안(심연)에 들어와 있는지</summary>
        bool InAbyss { get; }
        /// <summary>파편을 읽는 중인지</summary>
        bool IsReading { get; }

        /// <summary>
        /// 걸음을 멈추고 시선을 지금 칸 가운데에 세운다.
        /// 입력값은 없으며, 걸음 상태와 시선 위치를 바꾼다.
        /// </summary>
        void SettleGaze();
    }
}

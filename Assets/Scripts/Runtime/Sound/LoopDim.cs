namespace EyeMaze
{
    /// <summary>
    /// 깔리는 소리를 줄여 두는 단계. 단계마다의 음량 배율은 소리 설정의 깔리는 소리 칸에 있다.
    /// </summary>
    public enum LoopDim
    {
        /// <summary>아무것도 들여다보지 않는 동안(수사실의 자리)</summary>
        None,
        /// <summary>가까이 들여다보는 동안(수사실의 장비 앞)</summary>
        Near,
        /// <summary>화면에 집중하는 동안(수사실의 컴퓨터 화면)</summary>
        Screen,
        /// <summary>판독 화면 안에 있는 동안</summary>
        Scope,
    }
}

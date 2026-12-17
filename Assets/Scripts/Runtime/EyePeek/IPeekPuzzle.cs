namespace EyeMaze
{
    /// <summary>
    /// 눈 속에서 푸는 퍼즐. 푼 판 수를 알려 주고, 단서를 읽는 동안 다음으로 넘어가지 않게 멈춰 둘 수 있다.
    /// </summary>
    public interface IPeekPuzzle
    {
        /// <summary>이 눈에서 푸는 판 수</summary>
        int StageCount { get; }
        /// <summary>지금까지 푼 판 수</summary>
        int SolvedStages { get; }
        /// <summary>판을 푼 뒤 다음으로 넘어가지 않게 멈춰 둘지. 푼 판의 단서를 보이는 쪽이 켜고 끈다</summary>
        bool HoldAfterClear { get; set; }
    }
}

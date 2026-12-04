namespace EyeMaze
{
    /// <summary>
    /// 열쇠 문 장면과 문 앞 대화를 보여 주는 UI가 읽는 상태. 바꾸는 일은 디렉터가 한다.
    /// </summary>
    public interface IKeyGateTalkView
    {
        /// <summary>맞는 열쇠의 문 여는 장면이나 문 쪽으로 다가가는 장면을 기다리는 중인지</summary>
        bool Pending { get; }

        /// <summary>열쇠로 연 문 앞 대화를 선택지 없이 진행하는 중인지</summary>
        bool AutoTalk { get; }
    }
}

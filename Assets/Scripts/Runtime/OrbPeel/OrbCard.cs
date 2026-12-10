namespace EyeMaze
{
    /// <summary>
    /// 감정 하나와 숫자 하나를 가진 구슬 한 개. 만들어진 뒤에는 바뀌지 않는다.
    /// </summary>
    public readonly struct OrbCard
    {
        /// <summary>구슬 감정(색)의 종류 수. OrbEmotion의 값 수와 같다</summary>
        public const int EMOTION_COUNT = 8;

        /// <summary>구슬의 감정</summary>
        public OrbEmotion Emotion { get; }
        /// <summary>구슬의 숫자</summary>
        public int Value { get; }

        /// <summary>
        /// 감정과 숫자로 구슬을 만든다.
        /// emotion과 value를 사용하며, Emotion과 Value를 정한다.
        /// </summary>
        public OrbCard(OrbEmotion emotion, int value)
        {
            Emotion = emotion;
            Value = value;
        }
    }
}

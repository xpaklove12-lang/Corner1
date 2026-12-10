namespace EyeMaze
{
    /// <summary>
    /// 겹 벗기기 구슬의 감정(색). 플루치크 감정 바퀴의 기본 감정 여덟이다. 본 게임의 의뢰인 감정(ClientEmotion)과는 따로 둔다.
    /// 바퀴 순서대로 놓여 있어 번호가 하나 차이 나는 감정(마지막과 처음도)이 바퀴에서 이웃한다. 감정 수는 OrbCard.EMOTION_COUNT와 같아야 한다.
    /// </summary>
    public enum OrbEmotion
    {
        Joy,
        Trust,
        Fear,
        Surprise,
        Sadness,
        Disgust,
        Anger,
        Anticipation,
    }
}

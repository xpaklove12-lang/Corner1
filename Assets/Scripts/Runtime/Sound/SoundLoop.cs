namespace EyeMaze
{
    /// <summary>
    /// 게임 코드가 GameSound.StartLoop와 StopLoop로 켜고 끄는 깔리는 소리. 어떤 FMOD 이벤트를 낼지는 소리 설정 애셋에서 정한다.
    /// </summary>
    public enum SoundLoop
    {
        /// <summary>수면실 기계음</summary>
        CryoBed,
        /// <summary>엔진 소리</summary>
        RoomEngine,
        /// <summary>상담실 공기 소리</summary>
        RoomAir,
        /// <summary>미로 음악</summary>
        MazeMusic,
        /// <summary>미로 밑에 깔리는 심장 소리</summary>
        MazeHeartbeat,
        // 미로를 깬 뒤 느려진 심장 소리 추가
        /// <summary>심연으로 끌려가기 시작한 뒤 씬이 바뀔 때까지 남는 느린 심장 소리</summary>
        MazeHeartbeatClear,
    }
}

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
        /// <summary>수사실 창틈으로 드는 약한 바람 하나</summary>
        OfficeWindA,
        /// <summary>수사실 창틈으로 드는 약한 바람 둘. 하나와 길이가 달라 겹치는 모양이 계속 바뀐다</summary>
        OfficeWindB,
        /// <summary>수사실에 가끔 지나가는 센 바람</summary>
        OfficeGust,
        /// <summary>수사실 컴퓨터 본체의 웅웅거림</summary>
        OfficeComputer,
        /// <summary>수사실 형광등의 떨림</summary>
        OfficeLight,
        /// <summary>판독 장비의 낮은 웅웅거림</summary>
        ScopeMachineLow,
        /// <summary>판독 장비의 높은 떨림</summary>
        ScopeMachineHigh,
        /// <summary>판독 화면의 유리 울림</summary>
        ScopeGlass,
        /// <summary>수사실에서 판독 화면 안에 있는 동안의 음악</summary>
        InvestigationMusic,
        /// <summary>판독 화면에 깔리는 데이터 흐름 소리</summary>
        ScopeData,
        /// <summary>수사실에서 판독 화면 밖에 있는 동안의 음악</summary>
        OfficeMusic,
        /// <summary>수사실에 음악 대신 깔리는 낮은 지속음</summary>
        OfficeDrone,
        /// <summary>수사실 낮은 지속음 밑에 겹치는 더 낮은 울림</summary>
        OfficeDroneDeep,
        /// <summary>수사실 창밖 아래 길에서 가끔 차가 지나가는 소리</summary>
        OfficeStreet,
        /// <summary>수사실 창밖 아래 길에서 몇 분에 한 번 울리는 먼 경적</summary>
        OfficeHorn,
        /// <summary>수사실 왼쪽 복도에서 몇 분에 한 번 엘리베이터가 올라와 문이 열리고 사람이 지나가는 소리</summary>
        OfficePasser,
        /// <summary>판독 화면에 깔리는 깊은 물속처럼 먹먹하고 느리게 출렁이는 소리</summary>
        ScopeDeep,
        /// <summary>판독 화면에 깔리는 기기에서 새는 전기 신호의 낮은 지직거림</summary>
        ScopeSignal,
        /// <summary>판독 화면에 깔리는 큰 공간에서 울리는 낮은 음</summary>
        ScopeHall,
        /// <summary>판독 화면에 깔리는 텅 빈 계단실의 낮은 바람 소리</summary>
        ScopeAir,
        /// <summary>판독 화면에 길게 이어지는 낮은 한 음</summary>
        ScopeTone,
        /// <summary>수사실 방 안에 고여 있는 낮은 공기 소리</summary>
        OfficeRoom,
        /// <summary>수사실에 깔리는 낮고 흐린 웅웅거림. 자리와 장비 앞에서만 들린다</summary>
        OfficeHum,
        /// <summary>창밖 멀리서 뭉쳐 들리는 밤 도시의 울림. 자리와 장비 앞에서만 들린다</summary>
        OfficeCity,
        /// <summary>왼쪽 앞 벽 바깥의 배관으로 물이 흘러내리는 소리. 긴 무음 사이에 가끔 난다</summary>
        OfficePipe,
    }
}

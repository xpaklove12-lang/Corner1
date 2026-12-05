namespace EyeMaze
{
    /// <summary>
    /// 게임 코드가 GameSound.Play로 내는 한 번 나는 소리 신호. 어떤 FMOD 이벤트를 낼지는 소리 설정 애셋에서 정한다.
    /// </summary>
    public enum SoundCue
    {
        /// <summary>시작 독백 첫 줄. 캡슐이 열린다</summary>
        CapsuleOpen,
        /// <summary>시작 독백 둘째 줄. 깨어나며 숨을 들이쉰다</summary>
        WakeInhale,
        /// <summary>상대가 들어와 의자에 앉는다</summary>
        ChairSit,
        /// <summary>손가락으로 두드린다</summary>
        FingerTap,
        /// <summary>숨을 길게 내쉰다</summary>
        Sigh,
        /// <summary>눈 속으로 들어간다</summary>
        Dive,
        /// <summary>잠긴 문에 닿는다</summary>
        GateTouch,
        /// <summary>빨간 문에 닿는다</summary>
        RedGateTouch,
        /// <summary>열쇠로 연 문이 먼지로 흩어진다</summary>
        GateDust,
        /// <summary>기억 파편을 줍는다</summary>
        FragmentPick,
        /// <summary>깜빡임 뒤 고리 한 층이 돌기 시작한다</summary>
        RingTurn,
        /// <summary>맞지 않는 구슬이 맞부딪힌다</summary>
        OrbWrong,
        /// <summary>맞지 않는 구슬이 튕겨 나간다</summary>
        OrbBounce,
        /// <summary>조합한 두 구슬이 모여든다</summary>
        OrbRiseShort,
        /// <summary>문 질문의 구슬들이 돌며 모여든다</summary>
        OrbRiseLong,
        /// <summary>구슬이 하나로 합쳐진다</summary>
        OrbMerge,
        /// <summary>문 여는 장면에서 구슬이 벽 홈에 앉는다</summary>
        OrbSeat,
        /// <summary>문 여는 장면에서 구슬에서 빛줄기가 뻗기 시작한다</summary>
        LightBeam,
        /// <summary>심연으로 끌려 들어간다</summary>
        AbyssPull,
        /// <summary>글자 하나가 찍힌다</summary>
        TextBlip,
        /// <summary>대사를 넘긴다</summary>
        Advance,
        /// <summary>선택지나 구슬 커서를 옮긴다</summary>
        CursorMove,
        /// <summary>선택지를 고른다</summary>
        Select,
        /// <summary>창이 열린다</summary>
        PanelOpen,
        /// <summary>창이 닫힌다</summary>
        PanelClose,
        /// <summary>상담 기록 모니터로 다가가며 연다</summary>
        MonitorOpen,
        /// <summary>상담 기록에 글자를 쓴다</summary>
        RecordType,
        // 호출 씬 독백과 대화의 새 소리 다섯 추가. 설정 애셋에 저장된 번호가 밀리지 않게 맨 뒤에 둔다.
        /// <summary>시작 독백: 반응 없는 벽 스위치를 누른다</summary>
        DeadSwitch,
        /// <summary>시작 독백: 문밖 쇠 복도에서 발소리가 다가온다</summary>
        FootstepsOutside,
        /// <summary>시작 독백: 천장 전등이 켜지며 깜빡인다</summary>
        LightOn,
        /// <summary>상대가 들어오기 직전 방문이 열린다</summary>
        DoorOpen,
        /// <summary>손끝으로 금속 팔을 톡톡 두드린다</summary>
        MetalTap,
        // 상담 기록 줄 넘김·저장 소리 추가. 설정 애셋에 저장된 번호가 밀리지 않게 맨 뒤에 둔다.
        /// <summary>상담 기록에서 줄 끝을 눌러 다음 줄로 넘긴다</summary>
        RecordReturn,
        /// <summary>상담 기록을 다 쓴 뒤 눌러 저장한다</summary>
        RecordSave,
        // 문을 연 뒤 눈 경련 소리 둘 추가. 설정 애셋에 저장된 번호가 밀리지 않게 맨 뒤에 둔다.
        /// <summary>문을 연 뒤 경련하는 눈꺼풀이 크게 튄다</summary>
        EyeTwitch,
        /// <summary>경련이 끝난 눈을 꾹 감는다</summary>
        EyeSqueeze,
        // 평소 눈 깜빡임 소리 추가. 설정 애셋에 저장된 번호가 밀리지 않게 맨 뒤에 둔다.
        /// <summary>미로를 들여다보는 동안 눈이 깜빡여 다 감긴다. 경련 끝 꾹 감기와 같은 소리를 쓴다</summary>
        EyeBlink,
        // 경련 뒤 맵 바뀌는 소리 추가. 설정 애셋에 저장된 번호가 밀리지 않게 맨 뒤에 둔다.
        /// <summary>문을 연 뒤 경련이 끝나 다시 뜨는 눈의 동공에서 파문이 퍼지며 미로 벽이 바뀐다</summary>
        MazeRipple,
    }
}

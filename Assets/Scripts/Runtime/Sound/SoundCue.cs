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
        // 링 미로 소리. 설정 애셋에 번호로 저장되므로 맨 뒤에 둔다.
        /// <summary>링 미로: 고른 층이 한 칸 돈다</summary>
        RingLayerTurn,
        /// <summary>링 미로: 영혼이 노드를 떠나 날아간다</summary>
        SoulLaunch,
        /// <summary>링 미로: 날아가던 영혼이 노드에 붙는다</summary>
        SoulLand,
        /// <summary>링 미로: 날아가던 영혼이 벽에 막힌다</summary>
        SoulBlocked,
        /// <summary>링 미로: 날아가던 영혼이 워프홀로 짝 구멍에 건너뛴다</summary>
        SoulWarp,
        /// <summary>링 미로: 한 번 떠나면 사라지는 노드가 사라지기 시작한다</summary>
        NodeVanish,
        /// <summary>링 미로: 영혼이 동공에 닿아 껍질에 금이 퍼지기 시작한다</summary>
        PupilCrack,
        /// <summary>링 미로: 동공 껍질이 깨져 조각이 흩어진다</summary>
        PupilBreak,
        /// <summary>링 미로: 흩어진 껍질 조각이 돌아와 맞물리며 동공이 다시 봉인되기 시작한다. 한 소리가 코어가 다 맺힐 때까지 이어진다</summary>
        PupilReseal,
        /// <summary>링 미로: 동공을 감싸는 빨간 경계가 나타나 두 번 뛰고, 새 미로가 생기는 동안 흐르는 소리가 깔린다</summary>
        PupilBeat,
        /// <summary>링 미로: 새 미로의 층 하나가 맺히기 시작한다</summary>
        LayerForm,
        /// <summary>링 미로: 영혼이 시작 노드에서 나타나기 시작한다</summary>
        SoulAppear,
        /// <summary>조합: 조각들이 소용돌이치며 가운데로 모여들어 합쳐지는 순간까지 커진다</summary>
        OrbSpiral,
        /// <summary>링 미로: W·S로 돌릴 층을 바꿔 고른다</summary>
        RingSelect,
        /// <summary>수사실 판독: 판독 화면이 열려 홍채가 화면을 채운다</summary>
        ScopeOpen,
        /// <summary>수사실 판독: 돌릴 고리를 바꿔 고른다</summary>
        ScopeRingPick,
        /// <summary>수사실 판독: 고른 고리가 한 칸 돌기 시작한다</summary>
        ScopeRingStep,
        /// <summary>수사실 판독: 꺼져 있던 표적에 빛이 닿아 켜진다</summary>
        ScopeTargetLit,
        /// <summary>수사실 판독: 빛이 프리즘에 새로 닿아 세 색으로 갈라진다</summary>
        ScopePrismSplit,
        /// <summary>수사실 판독: 빛이 화살표 벽에 새로 닿아 꺾인다</summary>
        ScopeDeflect,
        /// <summary>수사실 판독: 모든 표적이 켜져 한 판이 완성된다</summary>
        ScopeSolved,
        /// <summary>수사실 판독: R로 판을 처음으로 되돌린다</summary>
        ScopeReset,
        /// <summary>수사실 판독: 피해자의 판을 다 풀어 컴퓨터에 판독 결과가 도착한다</summary>
        EvidenceArrive,
        /// <summary>수사실 컴퓨터: 바탕 화면과 창의 단추가 눌려 프로그램이 내는 소리</summary>
        DeskClick,
        /// <summary>수사실 메신저: 내 글이나 파일을 보낸다</summary>
        // 저장된 번호가 바뀌지 않게 지운 신호의 번호는 비워 둔다.
        ChatSend = 68,
        /// <summary>수사실 컴퓨터: 화면을 보는 동안 마우스 왼쪽 단추를 누른다(실제 마우스 소리)</summary>
        DeskMouse,
        /// <summary>수사실 판독: 고른 고리를 마우스로 끌어 한 칸 돌린다(빠르게 끌면 부드러운 소리로 이어진다)</summary>
        ScopeRingDrag,
        /// <summary>수사실 판독: 꺼져 있던 표적에 빛이 닿아 켜질 때 낮은 울림과 함께 나는 또렷한 확인음</summary>
        ScopeTargetChime,
        /// <summary>수사실 메신저: 상대의 글이 한 줄 도착한다</summary>
        ChatArrive,
        /// <summary>수사실 신원 확인: 조회를 눌러 사진이 돌기 시작한다</summary>
        LookupStart,
        /// <summary>수사실 신원 확인과 장소 대조: 조회나 대조가 끝나 결과가 뜬다</summary>
        LookupDone,
        /// <summary>수사실 신원 확인: 맞는 사람이 없거나 고른 사람이 틀렸다</summary>
        LookupFail,
        /// <summary>수사실 판독 화면: 어두워진 렌즈에 죽은 사람이 본 장면이 떠오른다</summary>
        GlimpseFocus,
        /// <summary>수사실 자리: 천장 형광등이 꺼질 듯 틱, 틱 튄다. 불빛도 같은 때 함께 깜빡인다</summary>
        LightFlicker,
        /// <summary>출동 장면 B2의 현장 소리. 냉동 창고, 물기 있는 콘크리트</summary>
        DispatchB2,
        /// <summary>출동 장면 B3의 현장 소리. 강가 건물 안, 나무 널판</summary>
        DispatchB3,
        /// <summary>출동 장면 B5의 현장 소리. 강가, 진흙땅</summary>
        DispatchB5,
        /// <summary>출동 장면 B7의 현장 소리. 강가 건물 안, 콘크리트. 시신을 찾는다</summary>
        DispatchB7,
        /// <summary>출동 장면 C6의 현장 소리. 빈 정비소, 콘크리트</summary>
        DispatchC6,
        /// <summary>출동 장면 C8의 현장 소리. 불 꺼진 도료 창고, 콘크리트</summary>
        DispatchC8,
        /// <summary>출동 장면 J4의 현장 소리. 빈 공장, 콘크리트</summary>
        DispatchJ4,
        /// <summary>출동 장면 K2의 현장 소리. 빈 정비 공장, 콘크리트</summary>
        DispatchK2,
        /// <summary>출동 장면 K6의 현장 소리. 철길 옆 야외, 진흙땅. 시신을 찾는다</summary>
        DispatchK6,
        /// <summary>출동 장면 L3의 현장 소리. 빈 차고, 물기가 조금 있는 콘크리트</summary>
        DispatchL3,
        /// <summary>출동 장면 L5의 현장 소리. 철길 옆 야외, 자갈</summary>
        DispatchL5,
        /// <summary>출동 장면 L8의 현장 소리. 철길 옆 야외, 진흙땅</summary>
        DispatchL8,
        /// <summary>수사실 자리: 망막 데이터를 받기 전에 옵토그래퍼로 다가가 조리개가 다 열리고 안내 글이 드러난다</summary>
        LensEmpty,
        /// <summary>수사실 자리: 옵토그래퍼에서 물러나며 열려 있던 조리개가 닫힌다</summary>
        ScopeClose,
        /// <summary>수사 사진 창: 새로 받은 사진의 어긋난 숫자 줄이 미끄러져 와 제자리에 붙는다</summary>
        PhotoAlign,
        /// <summary>수사 제외 장면: 손이 기록철을 끌고 나가고 볼펜이 남은 뒤 문이 닫힐 때까지의 소리</summary>
        CaseTaken,
        /// <summary>수사실 컴퓨터: 아무 키나 마우스로 화면 보호기를 깨워 로그인된다</summary>
        DeskLogin,
        /// <summary>수사실 판독: 빛이 구슬에 새로 닿아 색이 바뀐다</summary>
        ScopeTint,
        /// <summary>수사실 장비: 장비 앞에서 렌즈를 바로 확대한다</summary>
        ScopeZoom,
        /// <summary>수사 사진 창: 후보 검색이 사진 한 장의 대조를 시작한다. 직접 사진을 넘길 때는 내지 않는다</summary>
        PhotoTurn,
        /// <summary>게임오버 창: 다시 하기를 누른다</summary>
        GameOverRetry,
        /// <summary>기억 화면: 조사 글 한 줄이 적히기 시작한다. 줄이 다 적히면 끊는다</summary>
        SurveyWrite,
        /// <summary>신원 확인 창: 신원 확정을 누른다. 맞고 틀림과 상관없이 난다</summary>
        IdentityPress,
        /// <summary>신원 확인 창: 신원 확정을 눌렀는데 틀렸다. 누르는 소리와 겹치지 않게 조금 뒤에 난다</summary>
        IdentityWrong,
        /// <summary>로고 화면: 글자가 내려앉고 로고 둘이 차례로 나오는 동안의 소리. 영상의 첫 장과 함께 시작한다</summary>
        LogoScreen,
        /// <summary>증거 제출: 문밖 복도에서 발소리가 다가와 멈춘다</summary>
        DoorSteps,
        /// <summary>증거 제출: 방문을 세 번 두드린다</summary>
        DoorKnock,
        /// <summary>증거 제출: 방문을 거칠게 두드리고 문손잡이를 덜컥거린다</summary>
        DoorPound,
        /// <summary>증거 제출: 다 보낸 뒤 방문을 조용히 두 번 두드린다</summary>
        DoorKnockSoft,
        /// <summary>증거 제출: 캄캄한 동안 사이렌이 다가와 멈추고 문밖에서 체포하는 소리가 난다</summary>
        DoorArrest,
        /// <summary>출동 장면 D7의 현장 소리. 유리 천장이 있는 실내 수영장, 젖은 타일과 고인 물</summary>
        DispatchD7,
        /// <summary>출동 장면 C7의 현장 소리. 밤의 버려진 온실, 흙바닥과 비닐</summary>
        DispatchC7,
        /// <summary>수사실 장비: 처음 보는 눈이 0과 1로 번지기 시작한다. 숫자가 걷힐 때 잦아든다</summary>
        EyeData,
    }
}

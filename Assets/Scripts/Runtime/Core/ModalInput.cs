using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>게임 입력을 막는 창. 여러 창을 함께 물을 때는 | 로 묶는다.</summary>
    [Flags]
    public enum Modal
    {
        None = 0,
        DialogueLog = 1 << 0,
        /// <summary>눈 미로에서 모은 단서를 읽는 화면</summary>
        Clues = 1 << 1,
        Situation = 1 << 2,
        Hologram = 1 << 3,
        /// <summary>책상 앞에서 쓰는 통화 창. 터미널 대화가 쓴다</summary>
        Call = 1 << 4,
        /// <summary>개발용 디버그 오버레이 창</summary>
        Debug = 1 << 5,
        /// <summary>만남 화면 입력을 막는 세 창(대화 기록, 상황 창, 상담 기록 홀로그램)</summary>
        Encounter = DialogueLog | Situation | Hologram,
    }

    /// <summary>
    /// 창이 열려 있거나 막 닫혀 게임 입력을 막아야 하는지를 한곳에서 관리한다.
    /// 창은 열 때 Open, 닫을 때 Close를 부르고, 입력을 받는 쪽은 Blocks로 묻는다.
    /// </summary>
    public static class ModalInput
    {
        private const int MODAL_COUNT = 6;

        private static Modal _open;
        private static readonly int[] _closedFrame = new int[MODAL_COUNT];

        /// <summary>지금 열려 있는 창 플래그 묶음</summary>
        public static Modal CurrentOpen => _open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _open = Modal.None;
            for (int i = 0; i < MODAL_COUNT; i++) _closedFrame[i] = -1;
        }

        /// <summary>
        /// 창이 열렸다고 기록한다.
        /// modal을 사용하며, 열린 창 목록을 바꾼다.
        /// </summary>
        public static void Open(Modal modal) => _open |= modal;

        /// <summary>
        /// 창이 닫혔다고 기록하고 닫은 프레임을 남긴다. 닫는 키가 같은 프레임에 게임 입력으로 쓰이지 않게 한다.
        /// modal을 사용하며, 열린 창 목록과 닫은 프레임을 바꾼다.
        /// </summary>
        public static void Close(Modal modal)
        {
            _open &= ~modal;
            for (int i = 0; i < MODAL_COUNT; i++)
                if (((int)modal & (1 << i)) != 0) _closedFrame[i] = Time.frameCount;
        }

        /// <summary>
        /// 닫은 프레임을 남기지 않고 창을 닫힌 상태로 돌린다. 창 오브젝트가 꺼지거나 Play를 새로 시작할 때 쓴다.
        /// modal을 사용하며, 열린 창 목록과 닫은 프레임을 바꾼다.
        /// </summary>
        public static void Clear(Modal modal)
        {
            _open &= ~modal;
            for (int i = 0; i < MODAL_COUNT; i++)
                if (((int)modal & (1 << i)) != 0) _closedFrame[i] = -1;
        }

        /// <summary>
        /// 모든 창의 열림 상태와 닫은 프레임 기록을 초기화한다.
        /// 입력값은 없으며, 열린 창 목록과 닫은 프레임을 모두 비운다.
        /// </summary>
        public static void ClearAll()
        {
            _open = Modal.None;
            for (int i = 0; i < MODAL_COUNT; i++) _closedFrame[i] = -1;
        }

        /// <summary>
        /// modals 가운데 하나라도 열려 있는지 반환한다.
        /// </summary>
        public static bool IsOpen(Modal modals) => (_open & modals) != 0;

        /// <summary>
        /// modals 가운데 하나라도 열려 있거나 이번 프레임에 닫혀 게임 입력을 막아야 하는지 반환한다.
        /// 디버그 창이 입력 차단을 켜고 열려 있거나 이번 프레임에 닫혔을 때도 true를 반환한다.
        /// </summary>
        public static bool Blocks(Modal modals)
        {
            Modal check = modals | Modal.Debug;
            if ((_open & check) != 0) return true;
            int frame = Time.frameCount;
            for (int i = 0; i < MODAL_COUNT; i++)
                if (((int)check & (1 << i)) != 0 && _closedFrame[i] == frame) return true;
            return false;
        }
    }
}

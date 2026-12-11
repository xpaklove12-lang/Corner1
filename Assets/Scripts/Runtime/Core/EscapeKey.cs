using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 이번 프레임의 Esc를 어떤 창이 닫기로 썼는지 남긴다.
    /// Esc로 닫는 창은 쓸 때 MarkUsed를 부르고, 설정 창은 아무도 쓰지 않은 Esc에만 열린다.
    /// </summary>
    public static class EscapeKey
    {
        private static int _usedFrame = -1;

        /// <summary>이번 프레임의 Esc를 이미 어떤 창이 썼는지</summary>
        public static bool UsedThisFrame => _usedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _usedFrame = -1;

        /// <summary>
        /// 이번 프레임의 Esc를 썼다고 남긴다.
        /// 지금 프레임 번호를 사용하며, 쓴 프레임을 바꾼다.
        /// </summary>
        public static void MarkUsed() => _usedFrame = Time.frameCount;
    }
}

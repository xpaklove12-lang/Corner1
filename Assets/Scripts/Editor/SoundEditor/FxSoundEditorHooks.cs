using UnityEditor;

namespace EyeMaze
{
    /// <summary>
    /// 연출 편집기의 멈춤과 장면 가기를 소리 쪽에 잇는다. 편집기 멈춤이 바뀌면 게임 소리 시계를 세우거나 풀고,
    /// "그 장면으로"가 고른 줄에 닿으면 건너뛴 줄의 음악과 환경음을 되살린다.
    /// </summary>
    [InitializeOnLoad]
    public static class FxSoundEditorHooks
    {
        /// <summary>
        /// 편집기가 스크립트를 읽을 때 멈춤과 장면 가기 알림을 받기 시작하고, 지금 멈춤 상태를 소리 시계에 맞춘다.
        /// FxSceneJump의 알림과 멈춤 상태를 사용하며, 알림 구독과 PauseClock을 바꾼다.
        /// </summary>
        static FxSoundEditorHooks()
        {
            FxSceneJump.PauseChanged -= OnPauseChanged;
            FxSceneJump.PauseChanged += OnPauseChanged;
            FxSceneJump.JumpArrived -= OnJumpArrived;
            FxSceneJump.JumpArrived += OnJumpArrived;
            AssemblyReloadEvents.beforeAssemblyReload -= Unsubscribe;
            AssemblyReloadEvents.beforeAssemblyReload += Unsubscribe;
            PauseClock.SetPaused(EditorApplication.isPlaying && FxSceneJump.Paused);
        }

        /// <summary>
        /// 편집기 멈춤이 바뀌면 소리 시계를 세우거나 푼다. 소리 재생기가 그 알림으로 게임 소리를 멈추거나 잇는다.
        /// paused를 사용하며, PauseClock을 바꾼다.
        /// </summary>
        private static void OnPauseChanged(bool paused)
        {
            PauseClock.SetPaused(paused);
        }

        /// <summary>
        /// 장면 가기가 고른 줄에 닿으면 그 줄 앞에 정한 음악과 환경음을 깐다. 지금 화면의 줄에 제자리로 닿았으면 소리가 이미 그 줄의 상태라 그대로 둔다.
        /// line(닿은 줄의 글)과 제자리 도착 여부를 사용하며, Play 중일 때 소리 재생기의 음악과 환경음을 바꾼다.
        /// </summary>
        private static void OnJumpArrived(string line)
        {
            // 제자리에서 다시 깔면 진행 중인 음악·환경음 전환이 끝 음량으로 튄다.
            if (EditorApplication.isPlaying && !FxSceneJump.ArrivedInPlace) FxSoundHistory.Restore(line);
        }

        /// <summary>
        /// 스크립트를 다시 읽기 전에 알림 구독을 푼다. 다시 읽은 뒤 정적 생성자가 새로 구독한다.
        /// 입력값은 없으며, 알림 구독을 바꾼다.
        /// </summary>
        private static void Unsubscribe()
        {
            FxSceneJump.PauseChanged -= OnPauseChanged;
            FxSceneJump.JumpArrived -= OnJumpArrived;
            AssemblyReloadEvents.beforeAssemblyReload -= Unsubscribe;
        }
    }
}

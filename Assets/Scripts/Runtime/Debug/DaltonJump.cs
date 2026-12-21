#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    internal enum DaltonStep
    {
        None, Opening, Greeting, Anger, SecondMemory, Refraction, AfterIris, Mix, Injection, AfterInjection, Record
    }

    /// <summary>F1에서 고른 구간까지 건너뛸 때 필요한 상담 상태를 다음 씬에 한 번 전달한다.</summary>
    internal static class DaltonJump
    {
        internal static DaltonStep Target { get; private set; }

        /// <summary>새 플레이나 일반 씬 이동 시 미처 소비하지 못한 바로 가기를 해제한다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Clear() => Target = DaltonStep.None;

        /// <summary>선택한 step에 맞게 이전 상담의 임시 기록을 비우고 기상 또는 기억 복원 장면으로 이동한다.</summary>
        internal static void Go(DaltonStep step)
        {
            Time.timeScale = 1f;
            ModalInput.ClearAll();
            HologramRecords.ResetForNewGame();
            DialogueLog.ResetForNewGame();
            ConsultationMemories.Clear();
            Target = step == DaltonStep.Opening ? DaltonStep.None : step;
            bool maze = step >= DaltonStep.Anger;
            SceneTransition.PrepareJump(maze);
            SceneManager.LoadScene(maze ? "IrisBeams" : "FacilityCall");
        }
    }
}
#endif

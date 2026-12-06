using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 이 컴포넌트가 켜진 씬은 Scene 뷰에도 흑백 외곽선을 그린다. 게임 카메라에는 영향이 없다.
    /// </summary>
    [ExecuteAlways]
    public class NoirOutlineScene : MonoBehaviour
    {
        private static int s_count;

        /// <summary>외곽선을 그릴 씬이 하나라도 열려 있는지</summary>
        public static bool Active => s_count > 0;

        void OnEnable() => s_count++;

        void OnDisable() => s_count = Mathf.Max(0, s_count - 1);
    }
}

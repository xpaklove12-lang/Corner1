using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 끝까지 본 장면의 이름을 이 컴퓨터에 적고 읽는다. 다시 하기나 새 게임 뒤에도 남아 있어, 처음 보는 장면만 건너뛰지 못하게 한다.
    /// </summary>
    internal static class SeenScenes
    {
        private const string PREF_PREFIX = "scene.seen.";

        /// <summary>에디터에서는 첫 재생부터, 빌드에서는 scene을 끝까지 본 경우에만 건너뛰기를 허용한다.</summary>
        internal static bool CanSkip(string scene) => Application.isEditor || Has(scene);

        /// <summary>
        /// 장면 scene을 끝까지 본 적이 있는지 반환한다.
        /// scene을 이름으로 PlayerPrefs를 읽으며, 상태는 바꾸지 않는다.
        /// </summary>
        internal static bool Has(string scene) => PlayerPrefs.HasKey(PREF_PREFIX + scene);

        /// <summary>
        /// 장면 scene을 끝까지 본 것으로 적는다. 이미 적혀 있으면 아무것도 하지 않는다.
        /// scene을 이름으로 PlayerPrefs에 기록한다.
        /// </summary>
        internal static void Add(string scene)
        {
            if (Has(scene)) return;
            PlayerPrefs.SetInt(PREF_PREFIX + scene, 1);
            PlayerPrefs.Save();
        }
    }
}

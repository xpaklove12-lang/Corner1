using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 게임 전역 설정 매니저. 씬에 하나 두며, 다른 스크립트보다 먼저 초기화된다.
    /// Unity Localization을 초기화한다.
    /// 현재 언어 코드는 어디서나 GameSettings.Language로 읽고, 바꿀 때는 GameSettings.SetLanguage를 부른다.
    /// 값은 정적 Loc에 보관하므로 이 오브젝트를 찾지 않아도 되고, 씬이 바뀌어도 유지된다. 씬마다 이 오브젝트를 하나씩 둔다.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameSettings : MonoBehaviour
    {
        /// <summary>현재 언어 코드 (예: ko, en, ja)</summary>
        public static string Language => Loc.Current;

        void Awake()
        {
            Loc.Init();
            // 다른 프로그램을 보는 동안에도 게임과 소리가 이어지게 한다.
            Application.runInBackground = true;
        }

        /// <summary>
        /// 플레이어가 고른 언어로 바꾸고 저장한다.
        /// code를 사용하며, 목록에 있는 언어면 현재 언어를 바꾸고 true를 반환한다.
        /// </summary>
        public static bool SetLanguage(string code) => Loc.SetLanguage(code);

    }
}

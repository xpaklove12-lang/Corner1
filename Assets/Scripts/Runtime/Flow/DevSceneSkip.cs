using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>
    /// 개발용 키. 누르면 정해 둔 씬(눈 미로 다음 씬)을 바로 불러온다. 에디터와 Development Build에서만 동작한다.
    /// </summary>
    public class DevSceneSkip : MonoBehaviour
    {
        [Header("개발자 키")]
        [Tooltip("누르면 아래 씬을 바로 불러오는 키")]
        [SerializeField] private Key _key = Key.F2;
        [Tooltip("불러올 씬 이름 (Build Settings에 있어야 한다)")]
        [SerializeField] private string _sceneName = "FacilityEnd";

        void Update()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            Keyboard kb = Keyboard.current;
            if (kb == null || string.IsNullOrEmpty(_sceneName) || !kb[_key].wasPressedThisFrame) return;
            // 빨리감기나 연출이 바꿔 둔 시간 배속이 다음 씬에 남지 않게 되돌린다.
            Time.timeScale = 1f;
            SceneManager.LoadScene(_sceneName);
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>
    /// 다음 씬으로 넘어가는 일을 맡는다. 화면을 어둡게 한 뒤 씬을 불러오고, 불러온 씬에 어떻게 넘어왔는지 알려 준다.
    /// GameFlow가 Begin으로 요청하고, 어두워지는 정도는 Fade로 읽어 화면 전환 그림에 쓴다.
    /// </summary>
    public class SceneTransition : MonoBehaviour
    {
        // 앞 씬이 눈으로 파고들며 이 씬을 불렀는지. 씬을 불러오기 직전에 켜고, 불러온 씬이 읽고 끈다.
        private static bool _enterMazeOnLoad;
        // 앞 씬이 어두운 화면으로 이 씬을 불렀는지. 불러온 씬은 어둠에서 밝아지며 시작한다.
        private static bool _fadeInOnLoad;
        // 지금 씬이 눈으로 파고들며 넘어왔는지. 지금 씬을 다시 부를 때 같은 방식으로 부른다.
        private static bool _arrivedIntoMaze;
        // 앞 씬이 어두운 화면 없이 밀려나듯 이 씬을 불렀는지. 씬을 바꾸기 직전에 켜고, 불러온 씬이 읽고 끈다.
        private static bool _knockbackOnLoad;
        // 지금 씬이 앞 씬에서 밀려나듯 넘어왔는지
        private static bool _arrivedKnockedBack;

        [Header("다음 씬")]
        [Tooltip("대화에서 goto가 @next인 선택지의 반응을 다 넘기면 불러올 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _nextScene;
        [Tooltip("눈 상담을 마친 뒤 손님이 앉은 책상으로 복귀한다. 첫 만남과 시작 독백은 건너뛴다.")]
        [SerializeField] private bool _returnToDesk;
        [Tooltip("다음 씬으로 넘어가기 전에 화면이 완전히 어두워지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 1.5f;

        private bool _loading;
        private bool _loadRequested;
        private bool _enterMaze;
        private float _fade;
        // 비어 있지 않으면 다음 씬 대신 불러올 씬 이름
        private string _sceneToLoad;
        // 미리 불러 두고 활성화를 멈춰 둔 씬
        private AsyncOperation _preload;

        /// <summary>지금 씬이 앞 씬에서 눈으로 파고들며 넘어왔는지</summary>
        public static bool ArrivedIntoMaze => _arrivedIntoMaze;
        /// <summary>로드된 씬이 진입 정보를 읽기 전까지 이번 전환이 상담실 복귀인지 알려 준다.</summary>
        public static bool ReturningToDesk { get; private set; }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>개발용 이동 직전에 maze에 맞게 눈 진입 플래그만 남기고 이전 전환 상태를 지운다.</summary>
        internal static void PrepareJump(bool maze)
        {
            _enterMazeOnLoad = maze;
            _fadeInOnLoad = false;
            _knockbackOnLoad = false;
            ReturningToDesk = false;
        }
#endif
        /// <summary>지금 씬이 앞 씬에서 어두운 화면 없이 밀려나듯 넘어왔는지</summary>
        public static bool ArrivedKnockedBack => _arrivedKnockedBack;

        /// <summary>불러올 다음 씬이 정해져 있는지</summary>
        public bool HasNextScene => !string.IsNullOrEmpty(_nextScene);
        /// <summary>화면을 어둡게 하며 다음 씬을 불러오는 중인지</summary>
        public bool IsLoading => _loading;
        /// <summary>다음 씬으로 넘어가며 어두워진 정도 (0~1)</summary>
        public float Fade => _fade;
        /// <summary>화면이 완전히 어두워지는 데 걸리는 시간(초)</summary>
        public float FadeSeconds => _fadeSeconds;
        /// <summary>미리 불러 둔 씬이 바로 바꿀 수 있을 만큼 다 불러졌는지</summary>
        public bool PreloadReady => _preload != null && _preload.progress >= 0.9f;

        /// <summary>
        /// 이 씬이 앞 씬에서 어떻게 넘어왔는지 한 번 읽고 지운다. 밀려나듯 넘어왔는지는 ArrivedKnockedBack에 남긴다.
        /// enterMaze에는 눈으로 파고들며 넘어왔는지를 쓰고, 어두운 화면으로 넘어왔으면 true를 반환한다.
        /// </summary>
        public static bool ConsumeArrival(out bool enterMaze)
        {
            enterMaze = _enterMazeOnLoad;
            _arrivedIntoMaze = enterMaze;
            _enterMazeOnLoad = false;
            ReturningToDesk = false;
            _arrivedKnockedBack = _knockbackOnLoad;
            _knockbackOnLoad = false;
            bool arrived = _fadeInOnLoad;
            _fadeInOnLoad = false;
            return arrived;
        }

        /// <summary>
        /// 화면을 지금 어두운 정도에서 더 어둡게 하기 시작하고, 다 어두워지면 다음 씬을 불러온다.
        /// fromFade(지금 어두운 정도)와 enterMaze(다음 씬에서 미로로 바로 들어갈지)를 사용하며, 불러오기 상태와 Fade를 바꾼다.
        /// </summary>
        public void Begin(float fromFade, bool enterMaze)
        {
            BeginLoad(_nextScene, fromFade, enterMaze);
        }

        /// <summary>
        /// 화면을 지금 어두운 정도에서 더 어둡게 하기 시작하고, 다 어두워지면 sceneName 씬을 불러온다.
        /// sceneName, fromFade, enterMaze를 사용하며, 불러올 씬과 불러오기 상태, 로드 요청 여부, Fade를 바꾼다.
        /// </summary>
        public void BeginLoad(string sceneName, float fromFade, bool enterMaze)
        {
            _sceneToLoad = sceneName;
            _loading = true;
            _loadRequested = false;
            _enterMaze = enterMaze;
            _fade = fromFade;
        }

        /// <summary>
        /// 지금 씬을 처음부터 다시 부르기 시작한다. 이 씬에 들어올 때 미로로 바로 들어왔으면 다시 불러도 미로로 들어간다.
        /// fromFade와 지금 씬이 넘어온 방식을 사용하며, 불러올 씬과 불러오기 상태를 바꾼다.
        /// </summary>
        public void BeginReload(float fromFade)
        {
            BeginLoad(SceneManager.GetActiveScene().name, fromFade, _arrivedIntoMaze);
        }

        /// <summary>
        /// sceneName 씬을 화면을 어둡게 하지 않고 뒤에서 미리 불러 두기 시작한다. 다 불러도 ActivatePreload를 부르기 전에는 씬을 바꾸지 않는다.
        /// sceneName을 사용하며, 미리 불러 둔 씬을 바꾼다.
        /// </summary>
        public void Preload(string sceneName)
        {
            _preload = SceneManager.LoadSceneAsync(sceneName);
            _preload.allowSceneActivation = false;
        }

        /// <summary>
        /// 미리 불러 둔 씬으로 어두운 화면 없이 바로 바꾼다. 불러온 씬은 밀려나듯 넘어온 것으로 안다.
        /// 미리 불러 둔 씬을 사용하며, 밀려나며 넘어옴 표시와 씬 활성화를 바꾼다.
        /// </summary>
        public void ActivatePreload()
        {
            _knockbackOnLoad = true;
            _preload.allowSceneActivation = true;
        }

        void Update()
        {
            if (!_loading || _loadRequested) return;
            _fade = Mathf.MoveTowards(_fade, 1f, Time.deltaTime / _fadeSeconds);
            if (_fade < 1f) return;
            // 씬이 실제로 바뀔 때까지 전환 중 상태를 유지해 마지막 프레임의 어둠을 지키고, 로드는 한 번만 요청한다.
            _loadRequested = true;
            _enterMazeOnLoad = _enterMaze;
            ReturningToDesk = _returnToDesk && !_enterMaze && _sceneToLoad == _nextScene;
            _fadeInOnLoad = true;
            SceneManager.LoadScene(_sceneToLoad);
        }
    }
}

#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>
    /// 에디터 재생 중 F1으로 여는 인게임 디버그 창.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class DebugWindow : MonoBehaviour
    {
        private const int WINDOW_ID = 948201;
        private const float REFERENCE_WIDTH = 1920f;
        private const float REFERENCE_HEIGHT = 1080f;
        private const float MIN_SCALE = 0.5f;
        private const float MAX_SCALE = 3f;
        private const float DEFAULT_WIDTH = 560f;
        private const float DEFAULT_HEIGHT = 680f;
        private const float MARGIN = 20f;

        private static readonly string[] TAB_NAMES = { "진행 스킵", "날짜 이동", "씬 & 흐름" };

        private static DebugWindow _instance;

        private readonly DebugInvestigationTab _investigationTab = new DebugInvestigationTab();
        private readonly DebugSceneTab _sceneTab = new DebugSceneTab();

        private bool _visible;
        private bool _blockInput = true;
        private BaseInputModule _blockedModule;
        private readonly InputAction _toggle = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/f1");
        private bool _toggleRequested;
        private int _tabIndex;
        private Rect _windowRect = new Rect(MARGIN, MARGIN, DEFAULT_WIDTH, DEFAULT_HEIGHT);
        private Vector2 _scroll;

        private GameFlow _flow;

        private GUIStyle _windowStyle;
        private GUIStyle _sectionStyle;
        private Texture2D _bgTex;
        private Texture2D _sectionTex;

        /// <summary>디버그 창이 현재 열려 있는지</summary>
        public static bool IsVisible => _instance != null && _instance._visible;

        /// <summary>
        /// 첫 씬이 로드된 뒤 디버그 창 오브젝트를 자동으로 만들어 씬 전환에도 유지한다.
        /// 입력값은 없으며, _instance를 생성한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("[DebugWindow]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DebugWindow>();
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            RefreshSceneRefs();
        }

        void OnEnable()
        {
            _toggle.performed += RequestToggle;
            _toggle.Enable();
        }

        void OnDisable()
        {
            _toggle.Disable();
            _toggle.performed -= RequestToggle;
            _toggleRequested = false;
            SetVisible(false);
        }

        /// <summary>F1 입력 context를 받아 다음 게임 프레임에 창 표시를 전환하도록 예약한다.</summary>
        private void RequestToggle(InputAction.CallbackContext context) => _toggleRequested = true;

        void OnDestroy()
        {
            _toggle.Dispose();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            ModalInput.Clear(Modal.Debug);
            if (_bgTex != null) Destroy(_bgTex);
            if (_sectionTex != null) Destroy(_sectionTex);
            if (_instance == this) _instance = null;
        }

        void Update()
        {
            if (_toggleRequested)
            {
                _toggleRequested = false;
                SetVisible(!_visible);
            }
            if (!_visible || !_blockInput) return;
            OptionsWindow.ConsumeEscape();
            ApplyInputBlock();
        }

        /// <summary>창 표시와 입력 차단 설정에 따라 게임 UI 입력 모듈을 잠그거나 직접 잠근 모듈을 복원한다.</summary>
        private void ApplyInputBlock()
        {
            if (_visible && _blockInput)
            {
                ModalInput.Open(Modal.Debug);
                if (!_blockedModule && EventSystem.current && EventSystem.current.currentInputModule is BaseInputModule module && module.enabled)
                {
                    _blockedModule = module;
                    module.enabled = false;
                }
                return;
            }
            if (_blockedModule) _blockedModule.enabled = true;
            _blockedModule = null;
            ModalInput.Close(Modal.Debug);
        }

        void OnGUI()
        {
            if (!_visible) return;
            EnsureStyles();

            float scale = ComputeUiScale();
            float virtualWidth = Screen.width / scale;
            float virtualHeight = Screen.height / scale;
            ClampWindowRect(virtualWidth, virtualHeight);

            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            _windowRect = GUI.Window(WINDOW_ID, _windowRect, DrawWindow, "InsideTheEyes Debug (F1)", _windowStyle);
            GUI.matrix = prevMatrix;
        }

        /// <summary>
        /// 창 표시 상태를 바꾸고 입력 차단 설정에 맞춰 Modal.Debug를 열거나 닫는다.
        /// visible을 사용하며, _visible, 씬 참조, ModalInput 상태를 바꾼다.
        /// </summary>
        private void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            if (_visible)
            {
                _tabIndex = 0;
                _scroll = Vector2.zero;
                RefreshSceneRefs();
            }
            ApplyInputBlock();
        }

        /// <summary>
        /// 씬이 바뀔 때 현재 씬의 핵심 컴포넌트 참조를 다시 찾는다.
        /// 씬 로드 알림을 받아 수사 명령과 흐름 참조를 갱신한다.
        /// </summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RefreshSceneRefs();
        }

        /// <summary>
        /// 현재 씬에서 제어 대상 컴포넌트들을 찾아 캐시한다.
        /// 현재 씬에서 찾은 게임 흐름과 수사 장비를 저장한다.
        /// </summary>
        private void RefreshSceneRefs()
        {
            _investigationTab.Refresh();
            _flow = FindFirstObjectByType<GameFlow>();
        }

        /// <summary>
        /// 디버그 창 내부 UI(헤더, 탭 바, 선택된 탭 본문)를 그린다.
        /// id를 사용하며, 사용자 조작에 따라 창 상태와 각 탭의 기능을 실행한다.
        /// </summary>
        private void DrawWindow(int id)
        {
            // 상단 헤더: 현재 씬, 시간 배속, 입력 차단 토글, 닫기 버튼
            GUILayout.BeginHorizontal();
            string sceneName = SceneManager.GetActiveScene().name;
            GUILayout.Label($"씬: {sceneName}  |  배속: {Time.timeScale:0.##}x");
            GUILayout.FlexibleSpace();

            bool nextBlock = GUILayout.Toggle(_blockInput, "입력 차단", GUILayout.Width(80f));
            if (nextBlock != _blockInput)
            {
                _blockInput = nextBlock;
                ApplyInputBlock();
            }

            if (GUILayout.Button("X", GUILayout.Width(26f)))
            {
                SetVisible(false);
                GUILayout.EndHorizontal();
                return;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            int nextTab = GUILayout.Toolbar(_tabIndex, TAB_NAMES);
            if (nextTab != _tabIndex)
            {
                _tabIndex = nextTab;
                _scroll = Vector2.zero;
                RefreshSceneRefs();
            }

            GUILayout.Space(6f);
            _scroll = GUILayout.BeginScrollView(_scroll);
            switch (_tabIndex)
            {
                case 0:
                    if (_investigationTab.Draw(_sectionStyle)) SetVisible(false);
                    break;
                case 1:
                    if (_investigationTab.DrawDays(_sectionStyle)) SetVisible(false);
                    break;
                case 2:
                    _sceneTab.Draw(_flow, _blockInput, _sectionStyle);
                    break;
            }
            GUILayout.EndScrollView();

            GUI.DragWindow(new Rect(0f, 0f, _windowRect.width, 24f));
        }

        /// <summary>
        /// 현재 화면 해상도와 기준 해상도(1920x1080)의 비율로 IMGUI 배율을 계산한다.
        /// Screen.width와 Screen.height를 사용하며, MIN_SCALE~MAX_SCALE 범위의 배율을 반환한다.
        /// </summary>
        private static float ComputeUiScale()
        {
            float scale = Mathf.Min(Screen.width / REFERENCE_WIDTH, Screen.height / REFERENCE_HEIGHT);
            return Mathf.Clamp(scale, MIN_SCALE, MAX_SCALE);
        }

        /// <summary>
        /// 창이 가상 화면 밖으로 벗어나지 않도록 크기와 위치를 현재 가상 해상도 안으로 제한한다.
        /// virtualWidth와 virtualHeight를 사용하며, _windowRect를 바꾼다.
        /// </summary>
        private void ClampWindowRect(float virtualWidth, float virtualHeight)
        {
            float maxW = Mathf.Max(340f, virtualWidth - MARGIN * 2f);
            float maxH = Mathf.Max(280f, virtualHeight - MARGIN * 2f);
            _windowRect.width = Mathf.Min(DEFAULT_WIDTH, maxW);
            _windowRect.height = Mathf.Min(DEFAULT_HEIGHT, maxH);
            _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Mathf.Max(0f, virtualWidth - _windowRect.width));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, Mathf.Max(0f, virtualHeight - _windowRect.height));
        }

        /// <summary>
        /// 가독성 높은 어두운 오버레이용 IMGUI 스타일을 처음 한 번 만든다.
        /// GUI.skin을 사용하며, 창과 구역 스타일을 초기화한다.
        /// </summary>
        private void EnsureStyles()
        {
            if (_windowStyle != null) return;

            _bgTex = MakeTexture(new Color(0.09f, 0.1f, 0.12f, 0.94f));
            _sectionTex = MakeTexture(new Color(0.15f, 0.17f, 0.2f, 0.9f));

            _windowStyle = new GUIStyle(GUI.skin.window);
            _windowStyle.normal.background = _bgTex;
            _windowStyle.onNormal.background = _bgTex;
            _windowStyle.normal.textColor = new Color(0.92f, 0.95f, 1f, 1f);
            _windowStyle.padding = new RectOffset(10, 10, 24, 10);

            _sectionStyle = new GUIStyle(GUI.skin.box);
            _sectionStyle.normal.background = _sectionTex;
            _sectionStyle.padding = new RectOffset(8, 8, 6, 6);
            _sectionStyle.margin = new RectOffset(0, 0, 0, 8);
        }

        /// <summary>
        /// 단색 1x1 텍스처를 생성한다.
        /// color를 사용하며, 생성한 Texture2D를 반환한다.
        /// </summary>
        private static Texture2D MakeTexture(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }
    }
}
#endif

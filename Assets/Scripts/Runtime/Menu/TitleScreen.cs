using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 게임을 켜면 덮여 있는 타이틀 화면. "시작", "설정", "끝내기" 버튼을 받는다.
    /// 타이틀이 열려 있는 동안 시작 독백과 게임 흐름은 IsOpen을 보고 기다린다.
    /// 한 번 지나간 뒤에는 엔딩에서 타이틀로 돌아올 때까지 다시 뜨지 않는다.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        // 이번 실행에서 타이틀을 이미 지나왔는지. 엔딩의 "타이틀로"가 다시 끈다.
        private static bool _passed;
        private static TitleScreen _current;

        [Header("표시")]
        [Tooltip("켜면 이 씬을 열 때 타이틀을 띄운다. 게임의 첫 씬에서만 켠다")]
        [SerializeField] private bool _showOnStart;

        [Header("연결")]
        [Tooltip("켜고 끄는 타이틀 창. 처음에는 꺼 둔다")]
        [SerializeField] private GameObject _window;
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _quitButton;
        [Tooltip("설정 버튼으로 여는 설정 창")]
        [SerializeField] private SettingsWindow _settings;

        /// <summary>타이틀 화면이 떠 있어 게임 시작을 기다려야 하는지</summary>
        public static bool IsOpen => _current != null && _current._window.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _passed = false;
            _current = null;
        }

        /// <summary>
        /// 다음에 타이틀이 있는 씬을 열 때 타이틀을 다시 띄우게 한다.
        /// 입력값은 없으며, 타이틀을 지나왔는지 표시를 끈다.
        /// </summary>
        public static void ShowOnNextLoad() => _passed = false;

        void Awake()
        {
            _current = this;
            _startButton.onClick.AddListener(StartGame);
            _settingsButton.onClick.AddListener(OpenSettings);
            _quitButton.onClick.AddListener(PlayerOptions.Quit);
            // 독백과 게임 흐름이 Start에서 타이틀을 보도록 Awake에서 연다.
            _window.SetActive(_showOnStart && !_passed);
        }

        void Start()
        {
            if (_window.activeSelf) Select();
        }

        void OnDestroy()
        {
            if (_current == this) _current = null;
        }

        /// <summary>
        /// 타이틀을 닫고 게임을 시작하게 한다. 이번 실행에서는 다시 뜨지 않는다.
        /// 입력값은 없으며, 타이틀 창 표시와 지나왔는지 표시를 바꾼다.
        /// </summary>
        private void StartGame()
        {
            if (_settings.IsOpen) return;
            _passed = true;
            _window.SetActive(false);
        }

        /// <summary>
        /// 설정 창을 열고, 닫히면 타이틀의 설정 버튼을 다시 고르게 한다.
        /// 입력값은 없으며, 설정 창 표시를 바꾼다.
        /// </summary>
        private void OpenSettings()
        {
            _settings.Open(() => SelectButton(_settingsButton));
        }

        /// <summary>
        /// 키보드로 고를 수 있게 시작 버튼을 고른다.
        /// 입력값은 없으며, EventSystem의 고른 오브젝트를 바꾼다.
        /// </summary>
        private void Select() => SelectButton(_startButton);

        /// <summary>
        /// button을 EventSystem에서 고른 상태로 만든다.
        /// button을 사용하며, EventSystem의 고른 오브젝트를 바꾼다.
        /// </summary>
        private static void SelectButton(Button button)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 제목 화면. 게임 이름과 시작, 옵션 버튼 글을 현재 언어로 넣고, 시작 버튼을 누르면 진행 상태를 처음으로 되돌린 뒤 화면을 어둡게 하고 첫 씬을 불러온다.
    /// 옵션 버튼을 누르면 옵션 창을 연다. 켜질 때 시작 버튼을 골라 두어 키보드와 패드로도 누를 수 있게 한다.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("화면을 어둡게 하며 첫 씬을 불러오는 씬 전환")]
        [SerializeField] private SceneTransition _transition;
        [Tooltip("씬 전환의 어두운 정도를 칠할 화면 전환 그림")]
        [SerializeField] private Image _fadeOverlay;
        [Tooltip("누르면 게임을 시작하는 버튼")]
        [SerializeField] private Button _startButton;
        [Tooltip("누르면 옵션 창을 여는 버튼")]
        [SerializeField] private Button _optionsButton;
        [Tooltip("소리 크기와 대사 속도를 고르는 옵션 창")]
        [SerializeField] private OptionsWindow _options;
        [Tooltip("게임 이름을 넣을 글")]
        [SerializeField] private TMP_Text _titleLabel;
        [Tooltip("시작 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _startLabel;
        [Tooltip("옵션 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _optionsLabel;

        [Header("씬")]
        [Tooltip("시작 버튼을 누르면 불러올 첫 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _firstScene = "FacilityCall";

        [Header("글")]
        [Tooltip("화면에 보일 게임 이름")]
        [SerializeField, SceneText] private string _title = "scene.titlescreen.title.0";
        [Tooltip("시작 버튼 글")]
        [SerializeField, SceneText] private string _startText = "scene.titlescreen.start.0";
        [Tooltip("옵션 버튼 글")]
        [SerializeField, SceneText] private string _optionsText = "scene.titlescreen.options.0";

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshTexts;
            RefreshTexts();
            _startButton.onClick.AddListener(StartGame);
            _optionsButton.onClick.AddListener(OpenOptions);
            _options.OpenRequested += OpenOptions;
        }

        void Start()
        {
            EventSystem.current.SetSelectedGameObject(_startButton.gameObject);
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= RefreshTexts;
            _startButton.onClick.RemoveListener(StartGame);
            _optionsButton.onClick.RemoveListener(OpenOptions);
            _options.OpenRequested -= OpenOptions;
        }

        void Update()
        {
            if (!_transition.IsLoading) GameInputManager.SubmitTitleSelection();
            _fadeOverlay.color = new Color(0f, 0f, 0f, _transition.Fade);
        }

        /// <summary>
        /// 게임 이름과 시작, 옵션 버튼 글을 현재 언어로 넣는다.
        /// _title, _startText, _optionsText를 사용하며, _titleLabel, _startLabel, _optionsLabel의 글을 바꾼다.
        /// </summary>
        private void RefreshTexts()
        {
            _titleLabel.text = Strings.Scene(_title);
            _startLabel.text = Strings.Scene(_startText);
            _optionsLabel.text = Strings.Scene(_optionsText);
        }

        /// <summary>
        /// 옵션 창을 연다. 창이 열린 동안 시작과 옵션 버튼을 막는다.
        /// 씬 전환의 불러오기 상태를 사용하며, 두 버튼의 누를 수 있음과 옵션 창 표시를 바꾼다.
        /// </summary>
        private void OpenOptions()
        {
            if (_transition.IsLoading || _options.IsOpen) return;
            _startButton.interactable = false;
            _optionsButton.interactable = false;
            _options.Open(CloseOptions);
        }

        /// <summary>
        /// 옵션 창이 닫힌 뒤 두 버튼을 다시 누를 수 있게 하고 옵션 버튼을 골라 둔다.
        /// 입력값은 없으며, 두 버튼의 누를 수 있음과 EventSystem 선택을 바꾼다.
        /// </summary>
        private void CloseOptions()
        {
            _startButton.interactable = true;
            _optionsButton.interactable = true;
            EventSystem.current.SetSelectedGameObject(_optionsButton.gameObject);
        }

        /// <summary>
        /// 시작 입력을 받으면 두 버튼을 잠그고 진행 상태를 초기화한 뒤 게임 시작 업적을 요청한다.
        /// _firstScene에 지정된 첫 씬으로 전환을 시작한다.
        /// </summary>
        private void StartGame()
        {
            if (_transition.IsLoading) return;
            _startButton.interactable = false;
            _optionsButton.interactable = false;
            ResetProgress();
            SteamAchievementManager.Unlock("gamestart");
            _transition.BeginLoad(_firstScene, 0f, false);
        }

        /// <summary>
        /// 제목으로 돌아와 다시 시작할 때 앞 게임의 진행이 섞이지 않게 진행 상태를 처음으로 되돌린다.
        /// 입력값은 없으며, 플래그, 상담 기록, 대화 기록, 다시 하기 기억, 수사 날짜, 바탕 화면 아이콘 자리를 비운다.
        /// </summary>
        public static void ResetProgress()
        {
            Flags.ResetAll();
            HologramRecords.ResetForNewGame();
            DialogueLog.ResetForNewGame();
            CounselRetry.ResetForNewGame();
            CaseCalendar.ResetForNewGame();
            DesktopIcon.ResetForNewGame();
        }
    }
}

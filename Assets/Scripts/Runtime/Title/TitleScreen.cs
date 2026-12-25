using System.Collections;

using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 제목 화면. 게임 이름과 버튼 글을 현재 언어로 넣고, 시작 버튼을 누르면 화면을 어둡게 하고 첫 씬을 불러온다. 저장된 날이 있으면 그날부터, 없으면 처음부터 시작한다.
    /// 톱니바퀴 버튼으로 옵션 창을 열고, 종료 버튼으로 게임을 끈다. 켜질 때 시작 버튼을 골라 두어 키보드와 패드로도 누를 수 있게 한다.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("화면을 어둡게 하며 첫 씬을 불러오는 씬 전환")]
        [SerializeField] private SceneTransition _transition;
        [Tooltip("씬 전환의 어두운 정도를 칠할 화면 전환 그림")]
        [SerializeField] private Image _fadeOverlay;
        [Tooltip("제목 화면이 열릴 때 검은 화면에서 밝아지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _brightSeconds = 1.2f;
        [Tooltip("누르면 게임을 시작하는 버튼. 저장된 날이 있으면 그날부터 이어 한다")]
        [SerializeField] private Button _startButton;
        [Tooltip("누르면 옵션 창을 여는 톱니바퀴 버튼")]
        [SerializeField] private Button _optionsButton;
        [Tooltip("누르면 게임을 끄는 버튼")]
        [SerializeField] private Button _quitButton;
        [Tooltip("소리 크기와 화면, 언어를 고르는 옵션 창")]
        [SerializeField] private OptionsWindow _options;
        [Tooltip("게임 이름을 넣을 글")]
        [SerializeField] private TMP_Text _titleLabel;
        [Tooltip("시작 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _startLabel;
        [Tooltip("게임 종료 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _quitLabel;

        [Header("씬")]
        [Tooltip("시작 버튼을 누르면 불러올 첫 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _firstScene = "FacilityCall";

        [Header("글")]
        [Tooltip("화면에 보일 게임 이름")]
        [SerializeField] private LocalizedString _title;
        [Tooltip("시작 버튼 글")]
        [SerializeField] private LocalizedString _startText;
        [Tooltip("게임 종료 버튼 글")]
        [SerializeField] private LocalizedString _quitText;

        // 제목 화면이 열릴 때 남아 있는 어둠의 진하기
        private float _darkness = 1f;

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshTexts;
            RefreshTexts();
            _startButton.onClick.AddListener(StartGame);
            _optionsButton.onClick.AddListener(OpenOptions);
            _quitButton.onClick.AddListener(OptionsWindow.Quit);
            _options.OpenRequested += OpenOptions;
            _options.NewGameRequested += StartOver;
        }

        void Start()
        {
            EventSystem.current.SetSelectedGameObject(_startButton.gameObject);
            StartCoroutine(Brighten());
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= RefreshTexts;
            _startButton.onClick.RemoveListener(StartGame);
            _optionsButton.onClick.RemoveListener(OpenOptions);
            _quitButton.onClick.RemoveListener(OptionsWindow.Quit);
            _options.OpenRequested -= OpenOptions;
            _options.NewGameRequested -= StartOver;
        }

        void Update()
        {
            if (!_transition.IsLoading) GameInputManager.SubmitTitleSelection();
            _fadeOverlay.color = new Color(0f, 0f, 0f, Mathf.Max(_transition.Fade, _darkness));
        }

        /// <summary>
        /// 제목 화면을 검은 화면에서 서서히 밝힌다.
        /// _brightSeconds를 사용하며, _darkness를 0까지 줄인다.
        /// </summary>
        private IEnumerator Brighten()
        {
            // 씬을 불러오느라 길어진 첫 프레임의 시간이 밝아지는 연출을 건너뛰지 않게 한 프레임 쉰다.
            yield return null;
            while (_darkness > 0f)
            {
                _darkness = Mathf.MoveTowards(_darkness, 0f, Time.unscaledDeltaTime / _brightSeconds);
                yield return null;
            }
        }

        /// <summary>
        /// 게임 이름과 버튼들의 글을 현재 언어로 넣는다.
        /// 이름과 버튼마다 정한 문구를 사용하며, 게임 이름과 두 버튼의 글을 바꾼다.
        /// </summary>
        private void RefreshTexts()
        {
            _titleLabel.text = _title.GetLocalizedString();
            _startLabel.text = _startText.GetLocalizedString();
            _quitLabel.text = _quitText.GetLocalizedString();
        }

        /// <summary>
        /// 옵션 창을 연다. 창이 열린 동안 제목 화면의 버튼을 막는다. 이미 열려 있으면 아무것도 하지 않는다.
        /// 씬 전환의 불러오기 상태와 옵션 창의 상태를 사용하며, 버튼들의 누를 수 있음과 옵션 창 표시를 바꾼다.
        /// </summary>
        private void OpenOptions()
        {
            if (_transition.IsLoading || _options.IsOpen) return;
            SetButtons(false);
            _options.Open(ReturnFromOptions);
        }

        /// <summary>옵션 창이 닫힌 뒤 버튼들을 다시 누를 수 있게 하고 톱니바퀴를 골라 둔다. 입력값은 없으며, 버튼들의 누를 수 있음과 EventSystem 선택을 바꾼다.</summary>
        private void ReturnFromOptions()
        {
            SetButtons(true);
            EventSystem.current.SetSelectedGameObject(_optionsButton.gameObject);
        }

        /// <summary>제목 화면의 세 버튼을 한꺼번에 막거나 푼다. usable을 사용하며, 버튼들의 누를 수 있음을 바꾼다.</summary>
        private void SetButtons(bool usable)
        {
            _startButton.interactable = usable;
            _optionsButton.interactable = usable;
            _quitButton.interactable = usable;
        }

        /// <summary>
        /// 남은 진행을 비우고, 저장된 날이 있으면 그날 아침부터, 없으면 처음부터 시작한다. 처음 시작할 때는 게임 시작 업적을 요청한다.
        /// 저장 파일과 _firstScene을 사용하며, 진행 상태와 씬 전환을 바꾼다.
        /// </summary>
        private void StartGame()
        {
            if (_transition.IsLoading) return;
            ResetProgress();
            if (CaseSave.TryLoad(out _)) CaseCalendar.ContinueSaved();
            else SteamAchievementManager.Unlock("gamestart");
            LeaveTitle();
        }

        /// <summary>저장된 날을 지우고 1일차부터 시작한다. 저장 파일을 사용하며, 저장 파일과 진행 상태, 씬 전환을 바꾼다.</summary>
        private void StartOver()
        {
            CaseSave.Delete();
            StartGame();
        }

        /// <summary>버튼들을 막고 첫 씬으로 전환을 시작한다. _firstScene을 사용하며, 버튼들의 누를 수 있음과 씬 전환을 바꾼다.</summary>
        private void LeaveTitle()
        {
            SetButtons(false);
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

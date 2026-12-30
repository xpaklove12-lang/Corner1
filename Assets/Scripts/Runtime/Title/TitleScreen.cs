using System.Collections;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 제목 화면. 새 게임, 이어하기, 환경 설정, 게임 종료 버튼이 있고 글은 현재 언어로 넣는다. 저장된 날이 없으면 이어하기를 흐리게 하고 누르지 못하게 한다.
    /// 화면이 다 밝아지면 첫 씬의 파일을 뒤에서 읽어 두고, 버튼을 누르면 어두워지는 동안 그 씬을 불러온다.
    /// 켜질 때 이어 할 수 있으면 이어하기를, 아니면 새 게임을 골라 두어 키보드와 패드로도 누를 수 있게 한다.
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
        [Tooltip("누르면 1일차부터 시작하는 버튼. 저장된 날이 있으면 지워도 되는지 먼저 묻는다")]
        [SerializeField] private Button _newGameButton;
        [Tooltip("누르면 저장된 날 아침부터 이어 하는 버튼. 저장된 날이 없으면 누를 수 없다")]
        [SerializeField] private Button _continueButton;
        [Tooltip("누르면 환경 설정 창을 여는 버튼")]
        [SerializeField] private Button _optionsButton;
        [Tooltip("누르면 게임을 끄는 버튼")]
        [SerializeField] private Button _quitButton;
        [Tooltip("소리 크기와 화면, 언어를 고르는 환경 설정 창")]
        [SerializeField] private OptionsWindow _options;
        [Tooltip("저장된 날을 지우기 전에 한 번 묻는 창")]
        [SerializeField] private ConfirmWindow _confirm;
        [Tooltip("게임 이름을 넣을 글")]
        [SerializeField] private TMP_Text _titleLabel;
        [Tooltip("새 게임 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _newGameLabel;
        [Tooltip("이어하기 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _continueLabel;
        [Tooltip("환경 설정 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _optionsLabel;
        [Tooltip("게임 종료 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _quitLabel;
        [Tooltip("이어 할 날이 없을 때 이어하기 글의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _unavailableAlpha = 0.18f;

        [Header("씬")]
        [Tooltip("새 게임이나 이어하기를 누르면 불러올 첫 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _firstScene = "FacilityCall";
        [Tooltip("새 게임에서 추격 장면 대신 재생할 별도 인트로 씬 이름. 비워 두거나 빌드 설정에 없으면 추격 장면을 사용한다")]
        [SerializeField] private string _introScene = "";
        [SerializeField] private FoundationIntro _chase = new FoundationIntro();

        [Header("글")]
        [Tooltip("화면에 보일 게임 이름")]
        [SerializeField] private LocalizedString _title;
        [Tooltip("새 게임 버튼 글")]
        [SerializeField] private LocalizedString _newGameText;
        [Tooltip("저장된 날을 지우기 전에 묻는 글")]
        [SerializeField] private LocalizedString _newGameAsk;
        [Tooltip("이어하기 버튼 글")]
        [SerializeField] private LocalizedString _continueText;
        [Tooltip("환경 설정 버튼 글")]
        [SerializeField] private LocalizedString _optionsText;
        [Tooltip("게임 종료 버튼 글")]
        [SerializeField] private LocalizedString _quitText;

        // 제목 화면이 열릴 때 남아 있는 어둠의 진하기
        private float _darkness = 1f;
        // 이어 할 날이 저장되어 있는지
        private bool _hasSave;
        private readonly SceneFileReader _reader = new SceneFileReader();

        private bool Leaving => _transition.IsLoading || _chase.IsPlaying;

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshTexts;
            RefreshTexts();
            _hasSave = CaseSave.TryLoad(out _);
            _continueLabel.alpha = _hasSave ? 1f : _unavailableAlpha;
            SetButtons(true);
            _newGameButton.onClick.AddListener(AskNewGame);
            _continueButton.onClick.AddListener(ContinueGame);
            _optionsButton.onClick.AddListener(OpenOptions);
            _quitButton.onClick.AddListener(OptionsWindow.Quit);
            _options.OpenRequested += OpenOptions;
        }

        void Start()
        {
            EventSystem.current.SetSelectedGameObject((_hasSave ? _continueButton : _newGameButton).gameObject);
            StartCoroutine(Brighten());
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= RefreshTexts;
            _newGameButton.onClick.RemoveListener(AskNewGame);
            _continueButton.onClick.RemoveListener(ContinueGame);
            _optionsButton.onClick.RemoveListener(OpenOptions);
            _quitButton.onClick.RemoveListener(OptionsWindow.Quit);
            _options.OpenRequested -= OpenOptions;
            _reader.Stop();
            _chase.Stop(_fadeOverlay);
        }

        void Update()
        {
            if (!Leaving) GameInputManager.SubmitTitleSelection();
            if (_chase.IsPlaying)
            {
                if (!_chase.Advance()) return;
                _chase.Stop(_fadeOverlay);
                _transition.BeginLoad(_firstScene, 1f, false);
            }
            _fadeOverlay.color = new Color(0f, 0f, 0f, Mathf.Max(_transition.Fade, _darkness));
        }

        /// <summary>
        /// 제목 화면을 검은 화면에서 서서히 밝히고, 다 밝아졌을 때 아직 머물러 있으면 첫 씬의 파일을 뒤에서 읽기 시작한다.
        /// _brightSeconds와 _firstScene을 사용하며, _darkness를 0까지 줄인다.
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
            if (!Leaving) _reader.Begin(_firstScene);
        }

        /// <summary>
        /// 게임 이름과 버튼들의 글을 현재 언어로 넣는다.
        /// 이름과 버튼마다 정한 문구를 사용하며, 게임 이름과 네 버튼의 글을 바꾼다.
        /// </summary>
        private void RefreshTexts()
        {
            _titleLabel.text = _title.GetLocalizedString();
            _newGameLabel.text = _newGameText.GetLocalizedString();
            _continueLabel.text = _continueText.GetLocalizedString();
            _optionsLabel.text = _optionsText.GetLocalizedString();
            _quitLabel.text = _quitText.GetLocalizedString();
        }

        /// <summary>
        /// 환경 설정 창을 연다. 창이 열린 동안 제목 화면의 버튼을 막는다. 이미 열려 있으면 아무것도 하지 않는다.
        /// 씬 전환의 불러오기 상태와 창의 상태를 사용하며, 버튼들의 누를 수 있음과 창 표시를 바꾼다.
        /// </summary>
        private void OpenOptions()
        {
            if (Leaving || _options.IsOpen) return;
            SetButtons(false);
            _options.Open(() => ReturnTo(_optionsButton));
        }

        /// <summary>창이 닫힌 뒤 버튼들을 다시 누를 수 있게 하고 그 창을 연 button을 골라 둔다. button을 사용하며, 버튼들의 누를 수 있음과 EventSystem 선택을 바꾼다.</summary>
        private void ReturnTo(Button button)
        {
            SetButtons(true);
            EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        /// <summary>제목 화면의 버튼들을 한꺼번에 막거나 푼다. 이어 할 날이 없으면 이어하기는 풀지 않는다. usable과 _hasSave를 사용하며, 버튼들의 누를 수 있음을 바꾼다.</summary>
        private void SetButtons(bool usable)
        {
            _newGameButton.interactable = usable;
            _continueButton.interactable = usable && _hasSave;
            _optionsButton.interactable = usable;
            _quitButton.interactable = usable;
        }

        /// <summary>
        /// 저장된 날이 있으면 지워진다고 알리고 물은 뒤, 없으면 바로 새 게임을 시작한다.
        /// _hasSave를 사용하며, 묻는 창 표시나 씬 전환을 바꾼다.
        /// </summary>
        private void AskNewGame()
        {
            if (Leaving) return;
            if (!_hasSave)
            {
                StartNewGame();
                return;
            }
            SetButtons(false);
            _confirm.Open(_newGameText, _newGameAsk, StartNewGame, () => ReturnTo(_newGameButton));
        }

        /// <summary>저장된 날과 창 크기, 남은 진행을 비우고 1일차부터 시작하며 게임 시작 업적을 요청한다. 입력값은 없으며, 저장 파일과 진행 상태, 씬 전환을 바꾼다.</summary>
        private void StartNewGame()
        {
            CaseSave.Delete();
            // 이어 할 때는 남기고 새 게임에서만 사용자가 바꾼 창 크기를 지운다.
            DesktopFrames.ResetForNewGame();
            ResetProgress();
            SteamAchievementManager.Unlock("gamestart");
            LeaveTitle(NewGameScene(), true);
        }

        /// <summary>남은 진행을 비우고 저장된 날 아침부터 이어 한다. 저장 파일을 사용하며, 진행 상태와 씬 전환을 바꾼다.</summary>
        private void ContinueGame()
        {
            if (Leaving) return;
            ResetProgress();
            CaseCalendar.ContinueSaved();
            LeaveTitle(_firstScene);
        }

        /// <summary>새 게임을 누를 때 불러올 씬을 고른다. _introScene과 _firstScene을 사용하며, 인트로가 정해져 있고 빌드에 있으면 인트로를, 아니면 첫 씬을 반환한다.</summary>
        private string NewGameScene()
        {
            bool hasIntro = !string.IsNullOrEmpty(_introScene) && Application.CanStreamedLevelBeLoaded(_introScene);
            return hasIntro ? _introScene : _firstScene;
        }

        /// <summary>버튼을 막고 scene을 미리 불러온다. 새 게임이고 별도 인트로 씬이 없으면 추격 장면이 끝날 때까지 씬 전환을 미룬다.</summary>
        private void LeaveTitle(string scene, bool newGame = false)
        {
            SetButtons(false);
            _reader.Stop();
            _transition.Preload(scene);
            if (newGame && scene == _firstScene && _chase.TryPlay(_fadeOverlay)) return;
            _transition.BeginLoad(scene, 0f, false);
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

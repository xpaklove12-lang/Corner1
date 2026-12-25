using System;
using System.Collections;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 제목 화면과 수사실의 옵션 창. 열면 왼쪽 목록의 첫 항목을 골라 두고, 닫기 버튼과 X 버튼, Esc, 패드 B 버튼으로 닫으면 연 쪽에 알린다.
    /// 소리 크기, 화면 설정, 언어 줄은 각자 값을 바꾸고 저장한다. 게임 중인 씬에서는 제목 화면으로 가거나 게임을 끄는 버튼이, 저장된 날이 있는 제목 화면에서는 처음부터 다시 하는 버튼이 보인다.
    /// </summary>
    public class OptionsWindow : MonoBehaviour
    {
        private static int _handledFrame = -1;
        private static bool _visible;

        [Header("연결")]
        [SerializeField] private TMP_Dropdown _languageDropdown;
        [Tooltip("창 전체. 처음에는 꺼 둔다")]
        [SerializeField] private GameObject _window;
        [Tooltip("창을 열면 처음 고를 것. 왼쪽 목록의 첫 항목을 넣으면 그 항목의 설정이 보인다")]
        [SerializeField] private Selectable _firstSelected;
        [Tooltip("누르면 창을 닫는 버튼")]
        [SerializeField] private Button _closeButton;
        [Tooltip("제목 줄 끝의 X 버튼. 누르면 창을 닫는다")]
        [SerializeField] private Button _cornerButton;
        [Tooltip("창 제목을 넣을 글")]
        [SerializeField] private TMP_Text _titleLabel;
        [Tooltip("닫기 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _closeLabel;

        [Header("게임에서 나가기")]
        [Tooltip("켜면 타이틀로 가는 버튼과 게임을 끄는 버튼을 보인다. 제목 화면에서는 끈다")]
        [SerializeField] private bool _canLeave = true;
        [Tooltip("타이틀로 갈 때 불러올 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _titleScene = "Title";
        [Tooltip("타이틀로 갈 때 화면 전체를 덮는 검은 그림. 처음에는 꺼 둔다")]
        [SerializeField] private CanvasGroup _leaveCover;
        [Tooltip("타이틀로 갈 때 화면이 어두워지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _leaveSeconds = 1.2f;
        [Tooltip("나가기 전에 한 번 묻는 창")]
        [SerializeField] private ConfirmWindow _confirm;
        [Tooltip("누르면 제목 화면으로 가는 버튼")]
        [SerializeField] private Button _toTitleButton;
        [Tooltip("누르면 게임을 끄는 버튼")]
        [SerializeField] private Button _quitButton;
        [Tooltip("타이틀로 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _toTitleLabel;
        [Tooltip("게임 종료 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _quitLabel;

        [Header("처음부터 다시 하기")]
        [Tooltip("누르면 저장된 날을 지우고 1일차부터 다시 시작하는 버튼. 저장된 날이 있을 때 제목 화면에서만 보인다")]
        [SerializeField] private Button _newGameButton;
        [Tooltip("처음부터 하기 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _newGameLabel;

        [Header("글")]
        [Tooltip("창 제목")]
        [SerializeField] private LocalizedString _titleText;
        [Tooltip("닫기 버튼 글")]
        [SerializeField] private LocalizedString _closeText;
        [Tooltip("타이틀로 버튼 글")]
        [SerializeField] private LocalizedString _toTitleText;
        [Tooltip("게임 종료 버튼 글")]
        [SerializeField] private LocalizedString _quitText;
        [Tooltip("타이틀로 가기 전에 묻는 글")]
        [SerializeField] private LocalizedString _toTitleAsk;
        [Tooltip("게임을 끄기 전에 묻는 글")]
        [SerializeField] private LocalizedString _quitAsk;
        [Tooltip("처음부터 하기 버튼 글")]
        [SerializeField] private LocalizedString _newGameText;
        [Tooltip("저장된 날을 지우기 전에 묻는 글")]
        [SerializeField] private LocalizedString _newGameAsk;

        private Coroutine _localization;
        private Action _closed;
        private GameObject _previousSelection;
        private bool _dropdownExpanded;
        // 제목 화면으로 가려고 어두워지는 중인지
        private bool _leaving;

        public event Action OpenRequested;
        public event Action NewGameRequested;
        public static bool BlocksInput => _visible || _handledFrame == Time.frameCount;

        /// <summary>현재 프레임을 기록해 다른 창에서 사용한 Esc 입력이 설정창까지 전달되지 않게 한다.</summary>
        public static void ConsumeEscape() => _handledFrame = Time.frameCount;

        /// <summary>창이 열려 있는지</summary>
        public bool IsOpen => _window.activeSelf;

        /// <summary>초기화된 번역 설정을 사용해 현재 문구를 표시하고 언어 변경을 구독한다.</summary>
        private void BindLanguage()
        {
            Loc.LanguageChanged += RefreshTexts;
            RefreshTexts();
        }

        void OnEnable()
        {
            _localization = StartCoroutine(Loc.WhenReady(BindLanguage));
            _closeButton.onClick.AddListener(Close);
            _cornerButton.onClick.AddListener(Close);
            _toTitleButton.gameObject.SetActive(_canLeave);
            _quitButton.gameObject.SetActive(_canLeave);
            _toTitleButton.onClick.AddListener(AskToTitle);
            _quitButton.onClick.AddListener(AskQuit);
            _newGameButton.onClick.AddListener(AskNewGame);
        }

        void OnDisable()
        {
            if (_localization != null) StopCoroutine(_localization);
            _visible = false;
            Loc.LanguageChanged -= RefreshTexts;
            _closeButton.onClick.RemoveListener(Close);
            _cornerButton.onClick.RemoveListener(Close);
            _toTitleButton.onClick.RemoveListener(AskToTitle);
            _quitButton.onClick.RemoveListener(AskQuit);
            _newGameButton.onClick.RemoveListener(AskNewGame);
        }

        void LateUpdate()
        {
            if (_leaving || _handledFrame == Time.frameCount) return;
            bool choosing = _dropdownExpanded || _languageDropdown.IsExpanded;
            _dropdownExpanded = _languageDropdown.IsExpanded;
            if (!GameInputManager.BackPressed || choosing) return;
            if (IsOpen) Close();
            else if (GameInputManager.EscapePressed)
            {
                if (OpenRequested != null) OpenRequested.Invoke();
                else Open(null);
            }
        }

        /// <summary>
        /// 창을 열고 첫 항목을 골라 둔다. 닫히면 closed를 한 번 부른다. 제목 화면이고 저장된 날이 있으면 처음부터 하기 버튼도 보인다.
        /// closed와 저장 파일을 사용하며, 창과 버튼의 표시, _closed, EventSystem 선택을 바꾼다.
        /// </summary>
        public void Open(Action closed)
        {
            if (IsOpen) return;
            _previousSelection = EventSystem.current.currentSelectedGameObject;
            _visible = true;
            _closed = closed;
            _newGameButton.gameObject.SetActive(!_canLeave && CaseSave.TryLoad(out _));
            _window.SetActive(true);
            EventSystem.current.SetSelectedGameObject(_firstSelected.gameObject);
        }

        /// <summary>
        /// 창을 닫고 연 쪽에 알린다. 이미 닫혀 있으면 아무것도 하지 않는다.
        /// _closed를 사용하며, 창 표시와 _closed를 바꾼다.
        /// </summary>
        private void Close()
        {
            if (!IsOpen) return;
            ConsumeEscape();
            _visible = false;
            _dropdownExpanded = false;
            _window.SetActive(false);
            if (_closed == null) EventSystem.current.SetSelectedGameObject(_previousSelection);
            _previousSelection = null;
            Action closed = _closed;
            _closed = null;
            closed?.Invoke();
        }

        /// <summary>오늘 진행이 저장되지 않는다고 알리고 제목 화면으로 갈지 묻는다. 입력값은 없으며, 묻는 창을 연다.</summary>
        private void AskToTitle() => _confirm.Open(_toTitleText, _toTitleAsk, LeaveToTitle, () => Reselect(_toTitleButton));

        /// <summary>
        /// 다른 조작을 막고 제목 화면으로 나가기 시작한다.
        /// _leaveCover를 사용하며, 고른 버튼을 비우고 어두워지는 연출을 시작한다.
        /// </summary>
        private void LeaveToTitle()
        {
            _leaving = true;
            EventSystem.current.SetSelectedGameObject(null);
            _leaveCover.gameObject.SetActive(true);
            StartCoroutine(DarkenAndLoad());
        }

        /// <summary>
        /// 화면과 방 소리를 함께 가라앉힌 뒤 제목 화면을 연다.
        /// _leaveSeconds와 _titleScene을 사용하며, _leaveCover의 진하기를 바꾸고 씬을 불러온다.
        /// </summary>
        private IEnumerator DarkenAndLoad()
        {
            GameSound.HushLoops(0f, _leaveSeconds);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / _leaveSeconds)
            {
                _leaveCover.alpha = t;
                yield return null;
            }
            _leaveCover.alpha = 1f;
            SceneManager.LoadScene(_titleScene);
        }

        /// <summary>오늘 진행이 저장되지 않는다고 알리고 게임을 끌지 묻는다. 입력값은 없으며, 묻는 창을 연다.</summary>
        private void AskQuit() => _confirm.Open(_quitText, _quitAsk, Quit, () => Reselect(_quitButton));

        /// <summary>저장된 날이 지워진다고 알리고 처음부터 다시 할지 묻는다. 입력값은 없으며, 묻는 창을 연다.</summary>
        private void AskNewGame() => _confirm.Open(_newGameText, _newGameAsk, RequestNewGame, () => Reselect(_newGameButton));

        /// <summary>창을 닫고 제목 화면에 처음부터 시작하라고 알린다. NewGameRequested를 사용하며, 창 표시를 바꾼다.</summary>
        private void RequestNewGame()
        {
            Close();
            NewGameRequested?.Invoke();
        }

        /// <summary>묻는 창에서 물러나면 눌렀던 button을 다시 골라 둔다. button을 사용하며, EventSystem 선택을 바꾼다.</summary>
        private static void Reselect(Button button) => EventSystem.current.SetSelectedGameObject(button.gameObject);

        /// <summary>게임을 끈다. 편집기에서는 재생을 멈춘다. 입력값은 없으며, 실행 상태를 바꾼다.</summary>
        internal static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// 창 제목과 버튼들의 글을 현재 언어로 넣는다.
        /// _titleText, _closeText, _toTitleText, _quitText, _newGameText를 사용하며, 제목과 네 버튼의 글을 바꾼다.
        /// </summary>
        private void RefreshTexts()
        {
            _titleLabel.text = _titleText.GetLocalizedString();
            _closeLabel.text = _closeText.GetLocalizedString();
            _toTitleLabel.text = _toTitleText.GetLocalizedString();
            _quitLabel.text = _quitText.GetLocalizedString();
            _newGameLabel.text = _newGameText.GetLocalizedString();
        }
    }
}

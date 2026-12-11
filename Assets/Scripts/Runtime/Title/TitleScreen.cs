using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 제목 화면. 게임 이름과 시작 버튼 글을 현재 언어로 넣고, 시작 버튼을 누르면 진행 상태를 처음으로 되돌린 뒤 화면을 어둡게 하고 첫 씬을 불러온다.
    /// 켜질 때 시작 버튼을 골라 두어 키보드와 패드로도 누를 수 있게 한다.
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
        [Tooltip("게임 이름을 넣을 글")]
        [SerializeField] private TMP_Text _titleLabel;
        [Tooltip("시작 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _startLabel;

        [Header("씬")]
        [Tooltip("시작 버튼을 누르면 불러올 첫 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _firstScene = "FacilityCall";

        [Header("글")]
        [Tooltip("화면에 보일 게임 이름")]
        [SerializeField, SceneText] private string _title = "scene.titlescreen.title.0";
        [Tooltip("시작 버튼 글")]
        [SerializeField, SceneText] private string _startText = "scene.titlescreen.start.0";

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshTexts;
            RefreshTexts();
            _startButton.onClick.AddListener(StartGame);
        }

        void Start()
        {
            EventSystem.current.SetSelectedGameObject(_startButton.gameObject);
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= RefreshTexts;
            _startButton.onClick.RemoveListener(StartGame);
        }

        void Update()
        {
            _fadeOverlay.color = new Color(0f, 0f, 0f, _transition.Fade);
        }

        /// <summary>
        /// 게임 이름과 시작 버튼 글을 현재 언어로 넣는다.
        /// _title과 _startText를 사용하며, _titleLabel과 _startLabel의 글을 바꾼다.
        /// </summary>
        private void RefreshTexts()
        {
            _titleLabel.text = Strings.Scene(_title);
            _startLabel.text = Strings.Scene(_startText);
        }

        /// <summary>
        /// 시작 버튼을 막고, 앞서 한 게임의 진행 상태를 지운 뒤 화면을 어둡게 하며 첫 씬을 불러오기 시작한다.
        /// _firstScene을 사용하며, 시작 버튼의 누를 수 있음, 진행 상태, 씬 전환의 불러오기 상태를 바꾼다.
        /// </summary>
        private void StartGame()
        {
            if (_transition.IsLoading) return;
            _startButton.interactable = false;
            ResetProgress();
            _transition.BeginLoad(_firstScene, 0f, false);
        }

        /// <summary>
        /// 제목으로 돌아와 다시 시작할 때 앞 게임의 진행이 섞이지 않게 진행 상태를 처음으로 되돌린다.
        /// 입력값은 없으며, 플래그, 상담 기록, 대화 기록, 다시 하기 기억을 비운다.
        /// </summary>
        private void ResetProgress()
        {
            Flags.ResetAll();
            HologramRecords.ResetForNewGame();
            DialogueLog.ResetForNewGame();
            CounselRetry.ResetForNewGame();
        }
    }
}

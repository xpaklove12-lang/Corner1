using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 기록을 다 쓰면 모니터 화면이 떠 있는 그대로 그 위를 천천히 검게 칠하고, 다 검어지면 모니터를 닫은 뒤 "타이틀로 돌아가기" 버튼을 띄운다.
    /// 버튼을 누르면 제목 씬을 불러온다. 모니터가 열린 동안은 시간이 멈춰 있으므로 어두워짐은 멈추지 않는 시간으로 센다.
    /// </summary>
    public class ReturnToTitle : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("기록이 끝났는지 읽을 게임 흐름")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("다 검어지면 닫을 상담 기록 모니터")]
        [SerializeField] private MonitorUI _monitor;
        [Tooltip("제목 씬을 불러올 씬 전환")]
        [SerializeField] private SceneTransition _transition;
        [Tooltip("모니터 화면 위를 덮는 검은 그림. 처음에는 투명하게 둔다")]
        [SerializeField] private Image _blackout;
        [Tooltip("버튼을 담은 창. 처음에는 꺼 둔다")]
        [SerializeField] private GameObject _panel;
        [Tooltip("누르면 제목으로 돌아가는 버튼")]
        [SerializeField] private Button _button;
        [Tooltip("버튼에 넣을 글")]
        [SerializeField] private TMP_Text _label;
        [Tooltip("버튼 창 가운데에 보일 인사 글")]
        [SerializeField] private TMP_Text _message;

        [Header("연출")]
        [Tooltip("기록을 다 쓴 뒤 화면이 다 검어지기까지 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 1.5f;

        [Header("씬")]
        [Tooltip("버튼을 누르면 불러올 제목 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _titleScene = "Title";

        [Header("글")]
        [Tooltip("버튼 글")]
        [SerializeField, SceneText] private string _buttonText = "scene.returntotitle.button.0";
        [Tooltip("화면 가운데 인사 글. 여러 줄을 쓸 수 있다")]
        [SerializeField, SceneText(2)] private string _messageText = "scene.returntotitle.message.0";

        private float _fade;

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshText;
            RefreshText();
            _button.onClick.AddListener(GoToTitle);
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= RefreshText;
            _button.onClick.RemoveListener(GoToTitle);
        }

        void Update()
        {
            if (_panel.activeSelf || !_flow.RecordEnded) return;
            _fade = Mathf.MoveTowards(_fade, 1f, Time.unscaledDeltaTime / _fadeSeconds);
            _blackout.color = new Color(0f, 0f, 0f, _fade);
            if (_fade < 1f) return;
            ShowButton();
        }

        /// <summary>
        /// 다 검어진 화면 뒤에서 모니터를 닫고 버튼 창을 띄워 버튼을 골라 둔다.
        /// _monitor와 _button을 사용하며, 모니터 열림, 버튼 창 표시, 고른 버튼을 바꾼다.
        /// </summary>
        private void ShowButton()
        {
            _monitor.CloseNow();
            _panel.SetActive(true);
            EventSystem.current.SetSelectedGameObject(_button.gameObject);
        }

        /// <summary>
        /// 버튼 글과 인사 글을 현재 언어로 넣는다.
        /// _buttonText와 _messageText를 사용하며, _label과 _message의 글을 바꾼다.
        /// </summary>
        private void RefreshText()
        {
            _label.text = Strings.Scene(_buttonText);
            _message.text = Strings.Scene(_messageText);
        }

        /// <summary>
        /// 버튼 창을 닫고 제목 씬을 불러오기 시작한다. 화면은 이미 다 어두우므로 바로 넘어간다.
        /// _titleScene을 사용하며, 버튼 창 표시와 씬 전환의 불러오기 상태를 바꾼다.
        /// </summary>
        private void GoToTitle()
        {
            if (_transition.IsLoading) return;
            _panel.SetActive(false);
            _transition.BeginLoad(_titleScene, 1f, false);
        }
    }
}

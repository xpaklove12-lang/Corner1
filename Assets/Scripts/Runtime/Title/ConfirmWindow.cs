using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 되돌릴 수 없는 선택을 하기 전에 한 번 묻는 창. 제목과 묻는 글, "예", "아니요" 버튼이 있고, 무엇을 할지는 연 쪽이 정한다.
    /// </summary>
    public class ConfirmWindow : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("창 전체. 처음에는 꺼 둔다")]
        [SerializeField] private GameObject _window;
        [Tooltip("창 제목을 넣을 글")]
        [SerializeField] private TMP_Text _titleLabel;
        [Tooltip("묻는 말을 넣을 글")]
        [SerializeField] private TMP_Text _messageLabel;
        [Tooltip("누르면 그대로 하는 버튼")]
        [SerializeField] private Button _yesButton;
        [Tooltip("누르면 물러나는 버튼. 창을 열면 이 버튼을 골라 둔다")]
        [SerializeField] private Button _noButton;
        [Tooltip("제목 줄 끝의 X 버튼. 누르면 물러난다")]
        [SerializeField] private Button _cornerButton;
        [Tooltip("예 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _yesLabel;
        [Tooltip("아니요 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _noLabel;

        [Header("글")]
        [Tooltip("예 버튼 글")]
        [SerializeField] private LocalizedString _yesText;
        [Tooltip("아니요 버튼 글")]
        [SerializeField] private LocalizedString _noText;

        private Action _accepted;
        private Action _declined;

        /// <summary>창이 열려 있는지</summary>
        public bool IsOpen => _window.activeSelf;

        void OnEnable()
        {
            _yesButton.onClick.AddListener(Accept);
            _noButton.onClick.AddListener(Decline);
            _cornerButton.onClick.AddListener(Decline);
        }

        void OnDisable()
        {
            _yesButton.onClick.RemoveListener(Accept);
            _noButton.onClick.RemoveListener(Decline);
            _cornerButton.onClick.RemoveListener(Decline);
        }

        void Update()
        {
            if (!IsOpen || !GameInputManager.BackPressed) return;
            // 뒤에 열린 옵션 창이 같은 입력으로 함께 닫히지 않게 먼저 쓴다.
            OptionsWindow.ConsumeEscape();
            Decline();
        }

        /// <summary>
        /// 묻는 말을 띄우고 "아니요"를 골라 둔다. 이미 열려 있으면 아무것도 하지 않는다.
        /// title과 message, "예"를 눌렀을 때 부를 accepted, 물러났을 때 부를 declined를 사용하며, 창 표시와 EventSystem 선택을 바꾼다.
        /// </summary>
        public void Open(LocalizedString title, LocalizedString message, Action accepted, Action declined)
        {
            if (IsOpen) return;
            _accepted = accepted;
            _declined = declined;
            _titleLabel.text = title.GetLocalizedString();
            _messageLabel.text = message.GetLocalizedString();
            _yesLabel.text = _yesText.GetLocalizedString();
            _noLabel.text = _noText.GetLocalizedString();
            _window.SetActive(true);
            EventSystem.current.SetSelectedGameObject(_noButton.gameObject);
        }

        /// <summary>창을 닫고 연 쪽에 그대로 하라고 알린다. 입력값은 없으며, 창 표시를 바꾼다.</summary>
        private void Accept() => Close(_accepted);

        /// <summary>창을 닫고 연 쪽에 물러났다고 알린다. 입력값은 없으며, 창 표시를 바꾼다.</summary>
        private void Decline() => Close(_declined);

        /// <summary>
        /// 창을 닫고 기억해 둔 두 응답을 비운 뒤 고른 쪽을 부른다.
        /// answer를 사용하며, 창 표시와 _accepted, _declined를 바꾼다.
        /// </summary>
        private void Close(Action answer)
        {
            _window.SetActive(false);
            _accepted = _declined = null;
            answer?.Invoke();
        }
    }
}

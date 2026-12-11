using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 제목 화면의 옵션 창. 열면 첫 줄을 골라 두고, 닫기 버튼이나 Esc, 패드 B 버튼으로 닫으면 연 쪽에 알린다.
    /// 소리 크기와 대사 속도 줄은 각자 값을 바꾸고 저장한다.
    /// </summary>
    public class OptionsWindow : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("창 전체. 처음에는 꺼 둔다")]
        [SerializeField] private GameObject _window;
        [Tooltip("창을 열면 처음 고를 줄")]
        [SerializeField] private Selectable _firstSelected;
        [Tooltip("누르면 창을 닫는 버튼")]
        [SerializeField] private Button _closeButton;
        [Tooltip("창 제목을 넣을 글")]
        [SerializeField] private TMP_Text _titleLabel;
        [Tooltip("닫기 버튼에 넣을 글")]
        [SerializeField] private TMP_Text _closeLabel;

        [Header("글")]
        [Tooltip("창 제목")]
        [SerializeField, SceneText] private string _titleText = "scene.titlescreen.options.0";
        [Tooltip("닫기 버튼 글")]
        [SerializeField, SceneText] private string _closeText = "scene.titlescreen.close.0";

        private Action _closed;

        /// <summary>창이 열려 있는지</summary>
        public bool IsOpen => _window.activeSelf;

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshTexts;
            RefreshTexts();
            _closeButton.onClick.AddListener(Close);
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= RefreshTexts;
            _closeButton.onClick.RemoveListener(Close);
        }

        void Update()
        {
            if (!IsOpen) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (back) Close();
        }

        /// <summary>
        /// 창을 열고 첫 줄을 골라 둔다. 닫히면 closed를 한 번 부른다.
        /// closed를 사용하며, 창 표시, _closed, EventSystem 선택을 바꾼다.
        /// </summary>
        public void Open(Action closed)
        {
            _closed = closed;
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
            _window.SetActive(false);
            Action closed = _closed;
            _closed = null;
            closed?.Invoke();
        }

        /// <summary>
        /// 창 제목과 닫기 버튼 글을 현재 언어로 넣는다.
        /// _titleText와 _closeText를 사용하며, _titleLabel과 _closeLabel의 글을 바꾼다.
        /// </summary>
        private void RefreshTexts()
        {
            _titleLabel.text = Strings.Scene(_titleText);
            _closeLabel.text = Strings.Scene(_closeText);
        }
    }
}

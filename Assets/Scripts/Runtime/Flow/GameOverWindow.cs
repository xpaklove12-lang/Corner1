using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 상담이 실패 엔딩으로 끝났을 때 뜨는 게임오버 창. "다시 하기"와 "그대로 진행" 중 고른 쪽을 알린다.
    /// 창 UI는 공통 UI 프리팹에 두고, 이 컴포넌트는 창을 켜고 끄며 두 버튼을 받는다.
    /// </summary>
    public class GameOverWindow : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("켜고 끄는 창. 처음에는 꺼 둔다")]
        [SerializeField] private GameObject _window;
        [Tooltip("이 상담을 처음부터 다시 하는 버튼")]
        [SerializeField] private Button _retryButton;
        [Tooltip("실패를 기록하고 실패 씬으로 넘어가는 버튼")]
        [SerializeField] private Button _proceedButton;

        private Action _onRetry;
        private Action _onProceed;

        /// <summary>창이 떠 있는지</summary>
        public bool IsOpen => _window.activeSelf;

        void Awake()
        {
            _retryButton.onClick.AddListener(() => Choose(_onRetry));
            _proceedButton.onClick.AddListener(() => Choose(_onProceed));
        }

        /// <summary>
        /// 창을 띄우고 "다시 하기" 버튼을 골라 둔다. 키보드로도 고를 수 있다.
        /// onRetry와 onProceed(각 버튼을 눌렀을 때 부를 일)를 사용하며, 창 표시와 고른 버튼을 바꾼다.
        /// </summary>
        public void Open(Action onRetry, Action onProceed)
        {
            _onRetry = onRetry;
            _onProceed = onProceed;
            _window.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_retryButton.gameObject);
        }

        /// <summary>
        /// 창을 닫고 고른 쪽의 일을 부른다. 한 번 고르면 다시 부르지 않는다.
        /// chosen을 사용하며, 창 표시와 알릴 곳을 비운다.
        /// </summary>
        private void Choose(Action chosen)
        {
            if (!IsOpen) return;
            _window.SetActive(false);
            _onRetry = null;
            _onProceed = null;
            chosen?.Invoke();
        }
    }
}

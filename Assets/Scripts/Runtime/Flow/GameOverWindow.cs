using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 상담이 실패 엔딩으로 끝났을 때 뜨는 게임오버 창. "다시 하기"를 누르면 알린다.
    /// 창 UI는 공통 UI 프리팹에 두고, 이 컴포넌트는 창을 켜고 끄며 버튼을 받는다.
    /// </summary>
    public class GameOverWindow : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("켜고 끄는 창. 처음에는 꺼 둔다")]
        [SerializeField] private GameObject _window;
        [Tooltip("이 상담을 처음부터 다시 하는 버튼")]
        [SerializeField] private Button _retryButton;
        private Action _onRetry;

        // 창이 떠 있는 동안 바탕 소리를 가라앉히는 값 추가
        [Header("소리")]
        [Tooltip("창이 떠 있는 동안 깔리는 소리 전체에 곱하는 배율. 1이면 그대로다")]
        [SerializeField, Range(0f, 1f)] private float _soundLevel = 0.2f;
        [Tooltip("그 배율까지 가라앉고 되돌아오는 시간(초)")]
        [SerializeField, Min(0f)] private float _soundFadeSeconds = 1.5f;

        /// <summary>창이 떠 있는지</summary>
        public bool IsOpen => _window.activeSelf;

        void Awake()
        {
            _retryButton.onClick.AddListener(Retry);
        }

        /// <summary>
        /// 창을 띄우고 바탕 소리를 가라앉힌 뒤 "다시 하기" 버튼을 골라 둔다. 키보드로도 고를 수 있다.
        /// onRetry(버튼을 눌렀을 때 부를 일)를 사용하며, 창 표시와 고른 버튼, 깔리는 소리의 크기를 바꾼다.
        /// </summary>
        public void Open(Action onRetry)
        {
            _onRetry = onRetry;
            _window.SetActive(true);
            GameSound.HushLoops(_soundLevel, _soundFadeSeconds);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_retryButton.gameObject);
        }

        /// <summary>
        /// 창을 닫고 누른 소리를 내며 바탕 소리를 되돌린 뒤 다시 하기 일을 부른다. 한 번 누르면 다시 부르지 않는다.
        /// _onRetry를 사용하며, 창 표시와 알릴 곳을 비우고 깔리는 소리의 크기를 바꾼다.
        /// </summary>
        private void Retry()
        {
            if (!IsOpen) return;
            _window.SetActive(false);
            GameSound.Play(SoundCue.GameOverRetry);
            GameSound.HushLoops(1f, _soundFadeSeconds);
            Action retry = _onRetry;
            _onRetry = null;
            retry?.Invoke();
        }
    }
}

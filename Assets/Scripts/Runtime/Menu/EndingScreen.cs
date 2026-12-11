using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 이야기가 다음 씬 없이 끝나 화면이 다 어두워지면 뜨는 엔딩 화면. "타이틀로"와 "끝내기" 버튼을 받는다.
    /// GameFlow가 Open으로 띄운다.
    /// </summary>
    public class EndingScreen : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("켜고 끄는 엔딩 창. 처음에는 꺼 둔다")]
        [SerializeField] private GameObject _window;
        [SerializeField] private Button _titleButton;
        [SerializeField] private Button _quitButton;

        [Header("타이틀")]
        [Tooltip("타이틀로 돌아갈 때 불러올 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _titleScene = "FacilityCall";

        /// <summary>엔딩 화면이 떠 있는지</summary>
        public bool IsOpen => _window.activeSelf;

        void Awake()
        {
            _titleButton.onClick.AddListener(BackToTitle);
            _quitButton.onClick.AddListener(PlayerOptions.Quit);
        }

        /// <summary>
        /// 엔딩 화면을 띄우고 "타이틀로" 버튼을 골라 둔다.
        /// 입력값은 없으며, 창 표시와 EventSystem의 고른 오브젝트를 바꾼다.
        /// </summary>
        public void Open()
        {
            if (IsOpen) return;
            _window.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_titleButton.gameObject);
        }

        /// <summary>
        /// 플래그, 상담 기록, 실패 기억을 처음으로 되돌리고 타이틀이 뜨는 씬을 다시 불러온다.
        /// _titleScene을 사용하며, 진행 상태와 지금 씬을 바꾼다.
        /// </summary>
        private void BackToTitle()
        {
            Flags.ResetAll();
            HologramRecords.ResetAll();
            CounselRetry.Forget();
            TitleScreen.ShowOnNextLoad();
            SceneManager.LoadScene(_titleScene);
        }
    }
}

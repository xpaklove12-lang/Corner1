using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 기억 목록에서 고른 파편의 요약 패널. 제목과 획득 문구를 보여 준다.
    /// 패널이 열려 있는 동안 게임 시간을 멈춘다.
    /// </summary>
    public class FragmentRecapUI : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("패널을 열 수 있는지 물을 디렉터")]
        [SerializeField] private EyeMazeDirector _director;

        [Header("패널")]
        [Tooltip("열고 닫을 패널 오브젝트")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _bodyText;
        // 회상 방을 없애며 회상 다시 재생 버튼과 보던 파편 기억을 지움
        [SerializeField] private Button _closeButton;

        private float _savedTimeScale = 1f;

        /// <summary>패널이 열려 있는지</summary>
        private static bool IsOpen => ModalInput.IsOpen(Modal.Recap);

        void OnEnable()
        {
            _closeButton.onClick.AddListener(Close);
        }

        void OnDisable()
        {
            _closeButton.onClick.RemoveListener(Close);
            if (IsOpen) Close();
        }

        void Update()
        {
            // 대화 기록 창이 위에 열려 있으면 그 창이 닫힌 뒤에 닫을 수 있다.
            if (!IsOpen || ModalInput.Blocks(Modal.DialogueLog)) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (back) Close();
        }

        /// <summary>
        /// 파편의 요약 패널을 연다. 디렉터가 열 수 없는 상태라고 하면 아무것도 하지 않는다.
        /// fragment의 제목과 획득 문구를 사용하며, 패널 글, 패널 열림 상태(ModalInput), Time.timeScale을 바꾼다.
        /// </summary>
        public void Open(MemoryFragment fragment)
        {
            if (IsOpen || !_director.Judge.CanOpenRecap) return;
            _titleText.text = fragment.Title;
            _bodyText.text = fragment.Text;
            _panel.SetActive(true);
            ModalInput.Open(Modal.Recap);
            // 요약 창이 열리는 순간 창 소리를 낸다.
            GameSound.Play(SoundCue.PanelOpen);
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        /// <summary>
        /// 파편이 아닌 단서(조합으로 만든 열쇠)의 요약 패널을 이름과 설명만으로 연다. 디렉터가 열 수 없는 상태라고 하면 아무것도 하지 않는다.
        /// title과 text를 사용하며, 패널 글, 패널 열림 상태(ModalInput), Time.timeScale을 바꾼다.
        /// </summary>
        public void OpenText(string title, string text)
        {
            if (IsOpen || !_director.Judge.CanOpenRecap) return;
            _titleText.text = title;
            _bodyText.text = text;
            _panel.SetActive(true);
            ModalInput.Open(Modal.Recap);
            // 요약 창이 열리는 순간 창 소리를 낸다.
            GameSound.Play(SoundCue.PanelOpen);
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        /// <summary>
        /// 패널을 닫고 게임 시간을 열기 전 값으로 되돌린다.
        /// _savedTimeScale을 사용하며, 패널 활성 상태와 패널 열림 상태(ModalInput), Time.timeScale을 바꾼다.
        /// </summary>
        public void Close()
        {
            if (!IsOpen) return;
            ModalInput.Close(Modal.Recap);
            // 요약 창이 닫히는 순간 창 소리를 낸다.
            GameSound.Play(SoundCue.PanelClose);
            Time.timeScale = _savedTimeScale;
            _panel.SetActive(false);
        }
    }
}

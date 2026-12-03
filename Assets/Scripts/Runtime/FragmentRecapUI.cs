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
        public static bool IsOpen { get; private set; }
        /// <summary>패널을 닫은 프레임 번호</summary>
        public static int ClosedFrame { get; private set; } = -1;
        /// <summary>패널이 열려 있거나 이번 프레임에 닫혀서 게임 입력을 막아야 하는지</summary>
        public static bool BlocksInput => IsOpen || ClosedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsOpen = false;
            ClosedFrame = -1;
        }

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
            if (!IsOpen || DialogueLog.BlocksInput) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (back) Close();
        }

        /// <summary>
        /// 파편의 요약 패널을 연다. 디렉터가 열 수 없는 상태라고 하면 아무것도 하지 않는다.
        /// fragment의 제목과 획득 문구를 사용하며, 패널 글, IsOpen, Time.timeScale을 바꾼다.
        /// </summary>
        public void Open(MemoryFragment fragment)
        {
            if (IsOpen || !_director.CanOpenRecap) return;
            _titleText.text = fragment.Title;
            _bodyText.text = fragment.Text;
            _panel.SetActive(true);
            IsOpen = true;
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        /// <summary>
        /// 파편이 아닌 단서(조합으로 만든 열쇠)의 요약 패널을 이름과 설명만으로 연다. 디렉터가 열 수 없는 상태라고 하면 아무것도 하지 않는다.
        /// title과 text를 사용하며, 패널 글, IsOpen, Time.timeScale을 바꾼다.
        /// </summary>
        public void OpenText(string title, string text)
        {
            if (IsOpen || !_director.CanOpenRecap) return;
            _titleText.text = title;
            _bodyText.text = text;
            _panel.SetActive(true);
            IsOpen = true;
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        /// <summary>
        /// 패널을 닫고 게임 시간을 열기 전 값으로 되돌린다.
        /// _savedTimeScale을 사용하며, 패널 활성 상태와 IsOpen, ClosedFrame, Time.timeScale을 바꾼다.
        /// </summary>
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            ClosedFrame = Time.frameCount;
            Time.timeScale = _savedTimeScale;
            _panel.SetActive(false);
        }
    }
}

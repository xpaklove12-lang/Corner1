using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 호출 단말을 누르면 뜨는 홀로그램 관리자 목록. 부를 수 있는 칸을 클릭하면 닫히고 호출을 잇는다.
    /// 부를 수 없는 칸은 이름 대신 노이즈를 보이고, 눌러도 부르지 않는다. 열린 동안 필드 입력을 막는다.
    /// </summary>
    public class CallHologram : MonoBehaviour
    {
        private const string NOISE_CHARS = "#%&@$*+=/\\?!<>";

        /// <summary>홀로그램 목록의 칸 하나. 관리자 이름과 지금 부를 수 있는지를 씬에서 정한다.</summary>
        [Serializable]
        private class Slot
        {
            [SerializeField] private Button _button;
            [SerializeField] private Text _nameText;
            [SerializeField] private Text _statusText;
            [Tooltip("부를 수 있을 때 보이는 관리자 이름")]
            [SerializeField, SceneText] private string _managerName;
            [Tooltip("이 칸의 관리자를 지금 부를 수 있는지. 끄면 이름 대신 노이즈가 보인다")]
            [SerializeField] private bool _callable;

            public bool Callable => _callable;

            /// <summary>
            /// 칸 버튼을 누르면 onClick을 부르게 연결한다.
            /// onClick을 사용하며, 버튼의 클릭 이벤트를 바꾼다.
            /// </summary>
            public void Bind(Action onClick)
            {
                _button.onClick.AddListener(() => onClick());
            }

            /// <summary>
            /// 칸의 이름과 상태 글을 다시 쓴다. 부를 수 없는 칸은 이름 자리에 새 노이즈를 쓴다.
            /// noise, callableText, noSignalText를 사용하며, 이름 글과 상태 글을 바꾼다.
            /// </summary>
            public void Refresh(string noise, string callableText, string noSignalText)
            {
                _nameText.text = _callable ? Strings.Scene(_managerName) : noise;
                _statusText.text = _callable ? callableText : noSignalText;
            }
        }

        private static int _closedFrame = -1;

        [Header("창")]
        [Tooltip("열고 닫을 홀로그램 창. 기본으로 꺼 둔다")]
        [SerializeField] private GameObject _window;

        [Header("칸")]
        [Tooltip("왼쪽부터 놓인 관리자 칸")]
        [SerializeField] private Slot[] _slots;

        [Header("글")]
        [Tooltip("부를 수 있는 칸의 상태 글")]
        [SerializeField, SceneText] private string _callableText = "호출";
        [Tooltip("부를 수 없는 칸의 상태 글")]
        [SerializeField, SceneText] private string _noSignalText = "(신호 없음)";

        [Header("노이즈")]
        [Tooltip("노이즈 글자 수")]
        [SerializeField, Min(1)] private int _noiseLength = 7;
        [Tooltip("노이즈가 바뀌는 간격(초)")]
        [SerializeField, Min(0.02f)] private float _noiseInterval = 0.09f;

        private Action _onCall;
        private float _noiseTimer;

        /// <summary>홀로그램이 열려 있는지</summary>
        public static bool IsOpen { get; private set; }
        /// <summary>홀로그램이 열려 있거나 이번 프레임에 닫혀서 필드 입력을 막아야 하는지</summary>
        public static bool BlocksInput => IsOpen || _closedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsOpen = false;
            _closedFrame = -1;
        }

        void Awake()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                int index = i;
                _slots[i].Bind(() => Pick(index));
            }
        }

        void OnDisable()
        {
            if (IsOpen) Close();
        }

        void Update()
        {
            if (!IsOpen) return;
            _noiseTimer += Time.unscaledDeltaTime;
            if (_noiseTimer < _noiseInterval) return;
            _noiseTimer = 0f;
            RefreshSlots();
        }

        /// <summary>
        /// 홀로그램 목록을 연다. 부를 수 있는 칸을 고르면 닫고 onCall을 부른다.
        /// onCall을 사용하며, 창 활성 상태, IsOpen, _onCall을 바꾼다.
        /// </summary>
        public void Open(Action onCall)
        {
            _onCall = onCall;
            IsOpen = true;
            _noiseTimer = 0f;
            _window.SetActive(true);
            RefreshSlots();
        }

        /// <summary>
        /// 칸을 고른다. 부를 수 없는 칸이면 노이즈만 다시 흔들고, 부를 수 있는 칸이면 닫고 호출을 잇는다.
        /// index를 사용하며, 창 상태를 바꾸고 _onCall을 부른다.
        /// </summary>
        private void Pick(int index)
        {
            if (!IsOpen) return;
            if (!_slots[index].Callable)
            {
                RefreshSlots();
                return;
            }
            Action call = _onCall;
            Close();
            call?.Invoke();
        }

        /// <summary>
        /// 홀로그램을 닫는다.
        /// 입력값은 없으며, 창 활성 상태, IsOpen, _closedFrame, _onCall을 바꾼다.
        /// </summary>
        private void Close()
        {
            IsOpen = false;
            _closedFrame = Time.frameCount;
            _onCall = null;
            _window.SetActive(false);
        }

        /// <summary>
        /// 모든 칸의 글을 다시 쓴다. 부를 수 없는 칸마다 새 노이즈를 만든다.
        /// _slots와 글 설정을 사용하며, 칸의 이름 글과 상태 글을 바꾼다.
        /// </summary>
        private void RefreshSlots()
        {
            string callable = Strings.Scene(_callableText);
            string noSignal = Strings.Scene(_noSignalText);
            foreach (Slot slot in _slots) slot.Refresh(MakeNoise(), callable, noSignal);
        }

        /// <summary>
        /// 노이즈 글을 만든다.
        /// _noiseLength와 NOISE_CHARS를 사용하며, 무작위 글자로 된 글을 반환한다.
        /// </summary>
        private string MakeNoise()
        {
            char[] chars = new char[_noiseLength];
            for (int i = 0; i < chars.Length; i++) chars[i] = NOISE_CHARS[UnityEngine.Random.Range(0, NOISE_CHARS.Length)];
            return new string(chars);
        }
    }
}

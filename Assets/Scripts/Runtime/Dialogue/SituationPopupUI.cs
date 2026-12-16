using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 만남 화면의 상황 글이 바뀌면 화면 가운데 창으로 띄운다. Space나 패드 A로 닫는다.
    /// 창이 열려 있는 동안 게임 시간을 멈추고 게임 입력을 막는다.
    /// </summary>
    public class SituationPopupUI : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("입력을 받는 중인지 묻는 대화 진행 컴포넌트. IDialogueHost를 구현해야 한다(상담 씬은 디렉터)")]
        [SerializeField, FormerlySerializedAs("_director")] private MonoBehaviour _host;

        [Header("창")]
        [Tooltip("열고 닫을 창. 화면 전체를 덮어 뒤의 클릭을 막는다. 기본으로 꺼 둔다")]
        [SerializeField] private GameObject _window;
        [SerializeField] private Text _text;
        [Tooltip("창 글을 한 글자씩 찍는 효과. 찍히는 중의 Space는 글을 다 보여 준다")]
        [SerializeField] private Typewriter _typewriter;

        [Header("조작")]
        [Tooltip("열린 동안 Time.timeScale을 0으로 두어 게임을 멈출지")]
        [SerializeField] private bool _pauseGame = true;

        private float _savedTimeScale = 1f;

        // 연출 편집기가 이 창이 시간을 멈추는지 알도록 공개 프로퍼티 추가
        /// <summary>열린 동안 게임 시간을 멈추는지</summary>
        public bool PausesGame => _pauseGame;
        private string _shownText;
        private string _shownKey;
        private int _openedFrame = -1;

        /// <summary>창이 열려 있는지</summary>
        private static bool IsOpen => ModalInput.IsOpen(Modal.Situation);

        void OnDisable()
        {
            if (IsOpen) Close();
        }

        void OnValidate()
        {
            // 오브젝트를 끌어 넣으면 첫 컴포넌트가 들어가므로, 그 오브젝트에서 IDialogueHost를 구현한 컴포넌트를 찾아 넣는다.
            if (_host == null || _host is IDialogueHost) return;
            _host = _host.GetComponent<IDialogueHost>() as MonoBehaviour;
            if (_host == null) Debug.LogWarning("SituationPopupUI의 연결 칸에는 IDialogueHost를 구현한 컴포넌트를 넣어야 한다.", this);
        }

        void Update()
        {
            // 대화 기록 창이 위에 열려 있으면 그 창이 닫힌 뒤에 닫을 수 있다. 연 프레임의 누름으로는 닫지 않는다.
            if (!IsOpen || ModalInput.Blocks(Modal.DialogueLog) || _openedFrame == Time.frameCount) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool press = (kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame) || AdvanceClick.PressedThisFrame();
            if (!press) return;
            if (_typewriter.IsTyping) _typewriter.Complete();
            else
            {
                // 다 찍힌 상황 글을 넘겨 창을 닫는 순간 넘김 소리를 낸다.
                GameSound.Play(SoundCue.Advance);
                Close();
            }
        }

        /// <summary>
        /// 지금 상황 글과 기준 글을 받아, 기준 글이 지난번과 다르면 창을 연다. 창이 열려 있으면 글만 바꾼다.
        /// 기준 글이 같거나 null이면 상황 글이 바뀌어도 새로 띄우지 않는다. null은 지난 기준 글을 그대로 둔다.
        /// 만남 화면이 아니면 기억을 지우고, 다시 들어온 뒤 처음 받는 상황 글은 띄우지 않고 기억만 한다. 다른 창이 열린 동안은 그 창이 닫힐 때까지 미룬다.
        /// text와 key를 사용하며, 창 활성 상태와 글, _shownText, _shownKey, 창 열림 상태(ModalInput), Time.timeScale을 바꾼다.
        /// </summary>
        public void Present(string text, string key)
        {
            if (!Application.isPlaying) return;
            if (!((IDialogueHost)_host).AcceptInput)
            {
                _shownText = null;
                _shownKey = null;
                return;
            }
            text ??= "";
            if (IsOpen)
            {
                if (key != null) _shownKey = key;
                if (text != _shownText)
                {
                    _shownText = text;
                    Typewriter.SetText(_text, text);
                }
                return;
            }
            if (key == null || key == _shownKey) return;
            // 만남 화면에 막 들어왔을 때의 상황 글은 띄우지 않고 기억만 한다.
            if (_shownKey == null)
            {
                _shownKey = key;
                _shownText = text;
                return;
            }
            // 회상 방을 없애며 회상 재생 중 조건을 지움
            if (ModalInput.Blocks(Modal.DialogueLog)) return;
            _shownKey = key;
            _shownText = text;
            if (text.Length > 0) Open(text);
        }

        /// <summary>
        /// 창을 열고 글을 찍기 시작한다.
        /// text와 _pauseGame을 사용하며, 창 활성 상태와 글, 창 열림 상태(ModalInput), _openedFrame, Time.timeScale을 바꾼다.
        /// </summary>
        private void Open(string text)
        {
            ModalInput.Open(Modal.Situation);
            // 상황 창이 열리는 순간 창 소리를 낸다.
            GameSound.Play(SoundCue.PanelOpen);
            _openedFrame = Time.frameCount;
            if (_pauseGame)
            {
                _savedTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            _window.SetActive(true);
            Typewriter.SetText(_text, text);
        }

        /// <summary>
        /// 창을 닫고 멈췄던 시간을 되돌린다.
        /// _savedTimeScale을 사용하며, 창 활성 상태와 창 열림 상태(ModalInput), Time.timeScale을 바꾼다.
        /// </summary>
        private void Close()
        {
            ModalInput.Close(Modal.Situation);
            // 상황 창이 닫히는 순간 창 소리를 낸다.
            GameSound.Play(SoundCue.PanelClose);
            if (_pauseGame) Time.timeScale = _savedTimeScale;
            _window.SetActive(false);
        }
    }
}

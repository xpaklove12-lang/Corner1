using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 투입구에서 꺼낸 상자를 가까이에서 열어 보는 화면. 뚜껑이 열리고 유리병 속의 눈이 보인 뒤, 닫을 때까지 뒷부분을 되풀이한다.
    /// 다 열린 뒤 Esc나 화면을 누르면 닫힌다.
    /// 게임 흐름이 입력을 읽기 전에 창이 열려 있다고 알리도록 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class ParcelWindow : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("창 전체. 열려 있는 동안 뒤의 화면을 누르지 못하게 막는다")]
        [SerializeField] private CanvasGroup _root;
        [Tooltip("상자가 열리는 그림 칸")]
        [SerializeField] private RawImage _screen;
        [Tooltip("화면 전체를 덮는 버튼. 다 열린 뒤 누르면 닫힌다")]
        [SerializeField] private Button _outside;
        [SerializeField] private TMP_Text _closeHint;

        [Header("그림")]
        [Tooltip("칸들을 가로로 늘어놓은 그림. 위 줄 왼쪽부터 차례로 재생한다")]
        [SerializeField] private Texture2D _sheet;
        [Tooltip("그림 한 줄에 놓인 칸 수")]
        [SerializeField, Min(1)] private int _columns = 10;
        [Tooltip("그림에 든 칸 수")]
        [SerializeField, Min(1)] private int _frameCount = 60;
        [Tooltip("다 열린 뒤 되풀이할 첫 칸. 마지막 칸까지 갔다가 이 칸으로 돌아온다")]
        [SerializeField, Min(0)] private int _loopStart = 36;
        [Tooltip("한 칸의 가로세로 픽셀 수")]
        [SerializeField] private Vector2Int _frameSize = new Vector2Int(320, 180);
        [Tooltip("1초에 넘기는 칸 수")]
        [SerializeField, Min(1f)] private float _framesPerSecond = 12f;

        [Header("문구")]
        [Tooltip("닫는 방법 안내")]
        [SerializeField, SceneText] private string _closeLabel;

        [Header("시간 (초)")]
        [Tooltip("창이 나타나고 사라지는 시간")]
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.2f;

        [Header("소리")]
        [SerializeField] private SoundCue _closeSound = SoundCue.PanelClose;

        private bool _open;
        private float _time;

        /// <summary>상자를 열어 보고 있는지</summary>
        public bool IsOpen => _open;

        /// <summary>상자가 다 열려 닫을 수 있는지</summary>
        private bool CanClose => _open && _time * _framesPerSecond >= _loopStart;

        void Awake()
        {
            _screen.texture = _sheet;
            _outside.onClick.AddListener(TryClose);
            _closeHint.text = Strings.Scene(_closeLabel);
            _root.alpha = 0f;
            _root.interactable = false;
            _root.blocksRaycasts = false;
        }

        void OnDisable()
        {
            if (_open) ModalInput.Clear(Modal.Call);
        }

        void Update()
        {
            _root.alpha = Mathf.MoveTowards(_root.alpha, _open ? 1f : 0f, Time.deltaTime / _fadeSeconds);
            if (!_open) return;
            _time += Time.deltaTime;
            ShowFrame(Mathf.FloorToInt(_time * _framesPerSecond));
            _closeHint.enabled = CanClose;
            if (ModalInput.Blocks(Modal.Encounter)) return;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) TryClose();
        }

        /// <summary>
        /// 화면을 띄우고 상자를 처음부터 연다.
        /// 입력값은 없으며, 창의 상태와 _time, 입력을 막는 창 목록을 바꾼다.
        /// </summary>
        public void Open()
        {
            _open = true;
            _time = 0f;
            _closeHint.enabled = false;
            _root.interactable = true;
            _root.blocksRaycasts = true;
            ModalInput.Open(Modal.Call);
            ShowFrame(0);
        }

        /// <summary>
        /// 상자가 다 열렸으면 화면을 닫고 게임 입력을 돌려준다.
        /// CanClose를 사용하며, 창의 상태와 입력을 막는 창 목록을 바꾼다.
        /// </summary>
        private void TryClose()
        {
            if (!CanClose) return;
            _open = false;
            _root.interactable = false;
            _root.blocksRaycasts = false;
            ModalInput.Close(Modal.Call);
            GameSound.Play(_closeSound);
        }

        /// <summary>
        /// 처음부터 센 칸에 맞는 그림을 잘라 보인다. 마지막 칸을 넘으면 뒷부분을 되풀이한다.
        /// frame과 _frameCount, _loopStart, _columns, _frameSize를 사용하며, _screen의 uvRect를 바꾼다.
        /// </summary>
        private void ShowFrame(int frame)
        {
            if (frame >= _frameCount) frame = _loopStart + (frame - _loopStart) % (_frameCount - _loopStart);
            float w = (float)_frameSize.x / _sheet.width;
            float h = (float)_frameSize.y / _sheet.height;
            // 그림의 v는 아래에서 위로 늘므로 위 줄부터 읽게 뒤집는다.
            _screen.uvRect = new Rect(frame % _columns * w, 1f - (frame / _columns + 1) * h, w, h);
        }
    }
}

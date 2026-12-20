using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 이름을 적는 창 아래 이름 라벨 옆의 입력 버튼. 이름을 적는 창이 판정할 수 있는지 알려 주면 버튼이 켜지고, 누르면 그 프레임에 눌렸다고 알린다.
    /// 판정은 버튼을 쓰는 창이 한다. 창들이 같은 프레임에 눌림을 읽도록 그 창들보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public class EyeReaderSubmit : MonoBehaviour
    {
        private const int NONE = -1;

        [Header("연결")]
        [Tooltip("버튼이 달린 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;

        [Header("버튼")]
        [SerializeField] private Image _back;
        [SerializeField] private TMP_Text _text;

        [Header("문구")]
        [SerializeField, SceneText] private string _label;

        [Header("색")]
        [Tooltip("누를 수 있을 때의 바탕")]
        [SerializeField] private Color _readyBack = new Color(0.69f, 0.69f, 0.69f, 1f);
        [Tooltip("누를 수 있는 버튼을 가리켰을 때의 바탕")]
        [SerializeField] private Color _hoverBack = new Color(0.92f, 0.92f, 0.92f, 1f);
        [Tooltip("누를 수 없을 때의 바탕")]
        [SerializeField] private Color _idleBack = new Color(0.69f, 0.69f, 0.69f, 0.3f);
        [Tooltip("누를 수 없을 때 글의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _idleAlpha = 0.35f;

        private bool _ready;
        private bool _hovered;
        private int _pressedFrame = NONE;

        /// <summary>이번 프레임에 버튼이 눌렸는지</summary>
        public bool WasPressed => _pressedFrame == Time.frameCount;

        void Update()
        {
            _hovered = false;
            if (!_ready || !_reader.CanUseScreen || ModalInput.Blocks(Modal.Encounter | Modal.Call)) return;
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 frame = CameraAspectFit.ScreenToFrame01(mouse.position.ReadValue());
            _hovered = EyeReaderScreen.Hits(_back.rectTransform, _flow.Cam.ViewportPointToRay(new Vector3(frame.x, frame.y, 0f)));
            if (_hovered && mouse.leftButton.wasPressedThisFrame) _pressedFrame = Time.frameCount;
        }

        void LateUpdate()
        {
            _text.text = Strings.Scene(_label);
            Color back = !_ready ? _idleBack : _hovered ? _hoverBack : _readyBack;
            if (_back.color != back) _back.color = back;
            float ink = _ready ? 1f : _idleAlpha;
            if (_text.alpha != ink) _text.alpha = ink;
        }

        /// <summary>
        /// 지금 판정할 수 있는지 정한다. 이름을 적는 창이 매 프레임 알린다.
        /// ready를 사용하며, 버튼이 켜지는지를 바꾼다.
        /// </summary>
        public void SetReady(bool ready) => _ready = ready;
    }
}

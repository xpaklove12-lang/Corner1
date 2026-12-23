using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 화면을 덮고 재생하는 짧은 도트 장면. 시신을 찾은 장면과 헛걸음 장면, 다음 날로 넘어가는 장면이 같이 쓴다.
    /// 한 칸씩 가로로 늘어놓은 그림 한 장을 정해 둔 빠르기로 넘겨 보이고, 끝나거나 Esc(패드 B)를 누르고 있으면 닫힌다.
    /// 정해 두면 재생하는 동안 판독기를 잡아 둔다.
    /// </summary>
    public class FoundCutscene : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("장면을 보일 그림 칸. 재생할 때만 보인다")]
        [SerializeField] private RawImage _screen;
        [Tooltip("장면 전체의 진하기를 바꾸는 묶음")]
        [SerializeField] private CanvasGroup _group;
        [Tooltip("재생하는 동안 잡아 둘 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("재생하는 동안 판독기를 잡아 둘지. 잡으면 판독기에서 물러나고 지도 창이 들어간다. 장면 뒤에 동료가 찾아올 때만 켠다")]
        [SerializeField] private bool _holdReader = true;

        [Header("그림")]
        [Tooltip("칸들을 가로로 늘어놓은 그림. 위 줄 왼쪽부터 차례로 재생한다")]
        [SerializeField] private Texture2D _sheet;
        [Tooltip("그림 한 줄에 놓인 칸 수")]
        [SerializeField, Min(1)] private int _columns = 10;
        [Tooltip("그림에 든 칸 수")]
        [SerializeField, Min(1)] private int _frameCount = 168;
        [Tooltip("한 칸의 가로세로 픽셀 수")]
        [SerializeField] private Vector2Int _frameSize = new Vector2Int(320, 180);
        [Tooltip("1초에 넘기는 칸 수")]
        [SerializeField, Min(1f)] private float _framesPerSecond = 12f;

        [Header("소리")]
        [Tooltip("소리를 낼 칸 번호. 처음 칸이 0이고, -1이면 소리를 내지 않는다")]
        [SerializeField, Min(-1)] private int _soundFrame = -1;
        [Tooltip("그 칸에서 낼 소리")]
        [SerializeField] private SoundCue _sound = SoundCue.OrbSeat;

        [Header("시간 (초)")]
        [Tooltip("장면이 나타나고 사라지는 시간")]
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.4f;
        [Tooltip("건너뛰려면 Esc나 패드 B를 누르고 있어야 하는 시간")]
        [SerializeField, Min(0.1f)] private float _skipHoldSeconds = 1f;

        private bool _playing;
        private bool _closing;
        // 재생을 시작한 뒤 지난 시간과 닫기 시작한 뒤 지난 시간
        private float _time;
        private float _closeTime;
        private float _held;
        private bool _sounded;

        /// <summary>장면을 재생하거나 닫는 중인지</summary>
        public bool IsPlaying => _playing;
        /// <summary>장면이 화면을 다 덮어 뒤가 보이지 않는지</summary>
        public bool IsCovering => _playing && _group.alpha >= 1f;

        void Awake()
        {
            _screen.texture = _sheet;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _screen.enabled = false;
        }

        void Update()
        {
            if (!_playing) return;
            float dt = Time.unscaledDeltaTime;
            _time += dt;
            ShowFrame(Mathf.Min(Mathf.FloorToInt(_time * _framesPerSecond), _frameCount - 1));
            if (!_sounded && _soundFrame >= 0 && _time * _framesPerSecond >= _soundFrame)
            {
                _sounded = true;
                GameSound.Play(_sound);
            }
            if (!_closing && (_time * _framesPerSecond >= _frameCount || ReadSkip(dt))) _closing = true;
            if (_closing)
            {
                _closeTime += dt;
                _group.alpha = 1f - Mathf.Clamp01(_closeTime / _fadeSeconds);
                if (_closeTime >= _fadeSeconds) Stop();
                return;
            }
            _group.alpha = Mathf.Clamp01(_time / _fadeSeconds);
        }

        /// <summary>
        /// 장면을 처음부터 재생한다. 정해 두면 판독기를 잡아 두고, 그림 칸을 켜며, 아래 UI를 누르지 못하게 막는다.
        /// _reader, _holdReader, _screen을 사용하며, 재생 상태와 시간들, 판독기를 잡아 둔 상태를 바꾼다.
        /// </summary>
        public void Play()
        {
            _playing = true;
            _closing = false;
            _time = 0f;
            _closeTime = 0f;
            _held = 0f;
            _sounded = false;
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            _screen.enabled = true;
            if (_holdReader) _reader.SetHeld(true);
            ShowFrame(0);
        }

        /// <summary>
        /// 장면을 닫는다. 그림 칸을 끄고 막아 둔 누르기를 풀며, 잡아 둔 판독기를 놓아준다.
        /// _reader, _holdReader, _screen을 사용하며, 재생 상태와 판독기를 잡아 둔 상태를 바꾼다.
        /// </summary>
        private void Stop()
        {
            _playing = false;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _screen.enabled = false;
            if (_holdReader) _reader.SetHeld(false);
        }

        /// <summary>
        /// 그림에서 칸 frame의 자리를 잘라 보인다.
        /// frame과 _columns, _frameSize, 그림 크기를 사용하며, _screen의 uvRect를 바꾼다.
        /// </summary>
        private void ShowFrame(int frame)
        {
            float w = (float)_frameSize.x / _sheet.width;
            float h = (float)_frameSize.y / _sheet.height;
            int column = frame % _columns;
            int row = frame / _columns;
            // 그림의 v는 아래에서 위로 늘므로 위 줄부터 읽게 뒤집는다.
            _screen.uvRect = new Rect(column * w, 1f - (row + 1) * h, w, h);
        }

        /// <summary>
        /// Esc나 패드 B를 정해 둔 시간만큼 누르고 있었는지 읽는다.
        /// dt와 키보드, 패드 입력, _skipHoldSeconds를 사용하며, _held를 바꾸고 건너뛸지를 돌려준다.
        /// </summary>
        private bool ReadSkip(float dt)
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool holding = (keyboard != null && keyboard.escapeKey.isPressed) || (pad != null && pad.buttonEast.isPressed);
            _held = holding ? _held + dt : 0f;
            return _held >= _skipHoldSeconds;
        }
    }
}

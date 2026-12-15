using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 탑승 명단의 검색 칸. 글을 치는 동안 다른 키 입력을 막고, 친 말을 자모 순서로 담는다.
    /// 무엇을 찾을지는 화면이 Keys를 읽어 정한다.
    /// </summary>
    public class ManifestSearchBox : MonoBehaviour
    {
        private const string KOREAN = "ko";
        private const char BACKSPACE = '\b';

        [Header("연결")]
        [Tooltip("누르면 글을 치기 시작하는 칸")]
        [SerializeField] private RectTransform _area;
        [Tooltip("검색 칸의 바탕")]
        [SerializeField] private Image _back;
        [Tooltip("친 말이나 안내를 보이는 글")]
        [SerializeField] private TMP_Text _text;

        [Header("문구")]
        [Tooltip("아무것도 치지 않았을 때의 안내")]
        [SerializeField, SceneText] private string _placeholder;

        [Header("색")]
        [SerializeField] private Color _ink = Color.white;
        [SerializeField] private Color _placeholderInk = new Color(1f, 1f, 1f, 0.4f);
        [SerializeField] private Color _idleBack = new Color(1f, 1f, 1f, 0.07f);
        [SerializeField] private Color _focusedBack = new Color(1f, 1f, 1f, 0.16f);

        [Header("입력")]
        [Tooltip("칠 수 있는 자모의 최대 개수")]
        [SerializeField, Min(1)] private int _maxKeys = 48;
        [Tooltip("지우기 키를 누르고 있을 때 이어 지우기 시작하는 시간(초)")]
        [SerializeField, Min(0f)] private float _repeatDelay = 0.4f;
        [Tooltip("이어 지우는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _repeatSeconds = 0.05f;
        [Tooltip("커서가 깜빡이는 빠르기 (초당 횟수)")]
        [SerializeField, Min(0.1f)] private float _cursorRate = 1.6f;

        private float _repeatAt;
        private float _lastEdit;

        /// <summary>친 말. 한글은 자모 순서로 풀려 있다</summary>
        public string Keys { get; private set; } = "";
        /// <summary>지금 글을 치고 있는지</summary>
        public bool IsFocused { get; private set; }
        public RectTransform Area => _area;

        void OnDestroy()
        {
            if (IsFocused) EndFocus();
        }

        void Update()
        {
            if (IsFocused) ReadKeys(Keyboard.current);
            Paint();
        }

        /// <summary>
        /// 글을 치기 시작한다. 그동안 다른 키 입력을 막는다.
        /// 입력값은 없으며, IsFocused와 열린 창 목록을 바꾸고 글자 입력을 받기 시작한다.
        /// </summary>
        public void Focus()
        {
            if (IsFocused) return;
            IsFocused = true;
            _lastEdit = Time.unscaledTime;
            ModalInput.Open(Modal.Hologram);
            if (Keyboard.current != null) Keyboard.current.onTextInput += TypeText;
        }

        /// <summary>
        /// 글 치기를 끝낸다.
        /// keepInput(이번 프레임의 누름을 다른 곳에서 이어 써도 되는지)을 사용하며, IsFocused와 열린 창 목록을 바꾼다.
        /// </summary>
        public void Unfocus(bool keepInput)
        {
            if (!IsFocused) return;
            EndFocus();
            if (!keepInput) ModalInput.Close(Modal.Hologram);
        }

        /// <summary>
        /// 글자 입력 받기를 멈추고 막았던 입력을 푼다.
        /// 입력값은 없으며, IsFocused와 열린 창 목록을 바꾼다.
        /// </summary>
        private void EndFocus()
        {
            IsFocused = false;
            if (Keyboard.current != null) Keyboard.current.onTextInput -= TypeText;
            ModalInput.Clear(Modal.Hologram);
        }

        /// <summary>
        /// 지우기와, 한국어일 때의 글자 키를 읽는다. 한글은 윈도우의 한/영 상태와 상관없이 키 자리로 읽는다.
        /// keyboard를 사용하며, Keys와 이어 지울 시각을 바꾼다.
        /// </summary>
        private void ReadKeys(Keyboard keyboard)
        {
            if (keyboard == null) return;
            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                _repeatAt = Time.unscaledTime + _repeatDelay;
                Type(BACKSPACE);
            }
            else if (keyboard.backspaceKey.isPressed && Time.unscaledTime >= _repeatAt)
            {
                _repeatAt = Time.unscaledTime + _repeatSeconds;
                Type(BACKSPACE);
            }
            if (Loc.Current != KOREAN || keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed) return;
            foreach (KeyControl key in keyboard.allKeys)
            {
                if (key == null || !key.wasPressedThisFrame) continue;
                char jamo = HangulKeys.FromKey(key.keyCode, keyboard.shiftKey.isPressed);
                if (jamo != '\0') Type(jamo);
            }
        }

        /// <summary>
        /// 윈도우가 보낸 글자를 받는다. 한국어일 때는 키 자리로 이미 읽은 글자를 빼고 숫자와 빈칸만 받는다.
        /// letter를 사용하며, Keys를 바꾼다.
        /// </summary>
        private void TypeText(char letter)
        {
            if (char.IsControl(letter) || (Loc.Current == KOREAN && char.IsLetter(letter))) return;
            foreach (char key in HangulKeys.ToKeys(letter.ToString())) Type(key);
        }

        /// <summary>
        /// 글자 하나를 덧붙이거나 마지막 자모를 지우고 소리를 낸다.
        /// key(지우기면 BACKSPACE)와 _maxKeys를 사용하며, Keys와 _lastEdit를 바꾼다.
        /// </summary>
        private void Type(char key)
        {
            if (key == BACKSPACE ? Keys.Length == 0 : Keys.Length >= _maxKeys) return;
            Keys = key == BACKSPACE ? Keys.Substring(0, Keys.Length - 1) : Keys + key;
            _lastEdit = Time.unscaledTime;
            GameSound.Play(SoundCue.RecordType);
        }

        /// <summary>
        /// 친 말과 깜빡이는 커서, 빈 칸의 안내를 보인다.
        /// Keys, IsFocused, _lastEdit를 사용하며, 칸의 글과 색을 바꾼다.
        /// </summary>
        private void Paint()
        {
            bool hint = Keys.Length == 0 && !IsFocused;
            bool cursor = IsFocused && Mathf.Repeat((Time.unscaledTime - _lastEdit) * _cursorRate, 1f) < 0.5f;
            string text = hint ? Strings.Scene(_placeholder) : HangulKeys.ToText(Keys) + (cursor ? "|" : "");
            if (_text.text != text) _text.text = text;
            Color ink = hint ? _placeholderInk : _ink;
            if (_text.color != ink) _text.color = ink;
            Color back = IsFocused ? _focusedBack : _idleBack;
            if (_back.color != back) _back.color = back;
        }
    }
}

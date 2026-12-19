using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// Esc나 패드 B를 누르고 있으면 인트로를 건너뛰게 한다. 아무 키나 누르면 건너뛰는 방법을 잠깐 보인다.
    /// </summary>
    public class IntroSkip : MonoBehaviour
    {
        private const string HINT_KEY = "intro.skip";

        [Header("연결")]
        [Tooltip("건너뛰기 안내 전체. 안내할 때만 켠다")]
        [SerializeField] private GameObject _hint;
        [Tooltip("건너뛰기 안내 글")]
        [SerializeField] private TMP_Text _label;
        [Tooltip("누르고 있는 만큼 차오르는 막대")]
        [SerializeField] private Image _bar;

        [Header("시간")]
        [Tooltip("건너뛰려면 누르고 있어야 하는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _holdSeconds = 1f;
        [Tooltip("키를 뗀 뒤 안내가 남아 있는 시간(초)")]
        [SerializeField, Min(0f)] private float _hintSeconds = 2f;

        private float _held;
        private float _hintLeft;

        /// <summary>건너뛸 만큼 오래 눌렀는지. 한 번 켜지면 꺼지지 않는다</summary>
        public bool Skipped { get; private set; }

        void Start()
        {
            _label.text = Strings.Get(HINT_KEY);
            _hint.SetActive(false);
        }

        void Update()
        {
            if (Skipped) return;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool holding = (keyboard != null && keyboard.escapeKey.isPressed) || (pad != null && pad.buttonEast.isPressed);
            bool pressed = holding || (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
                           || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));

            _held = holding ? _held + Time.unscaledDeltaTime : 0f;
            _hintLeft = pressed ? _hintSeconds : _hintLeft - Time.unscaledDeltaTime;
            _hint.SetActive(_hintLeft > 0f);
            _bar.fillAmount = _held / _holdSeconds;
            Skipped = _held >= _holdSeconds;
        }
    }
}

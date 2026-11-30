using UnityEngine;

using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PulseMaze
{
    /// <summary>대화 칸에서 지금 말하는 쪽</summary>
    internal enum DialogueSpeaker { None, Hero, Partner }

    /// <summary>
    /// 대화 칸의 글과 양쪽 초상을 보여 준다. 글은 잠깐 뒤 한 글자씩 찍히고, 말하는 쪽 초상은 찍히는 동안 살짝 흔들리며 말하지 않는 쪽은 어둡게 보인다.
    /// 기본은 직접 넘기기다. 클릭, Enter, Space를 누르면 찍히는 중에는 글이 한 번에 다 보이고, 다 보인 뒤에는 다음 글로 넘어간다.
    /// Z를 누르면 자동 넘기기가 켜지고 꺼지며, 켜져 있으면 글이 다 보인 뒤 정해진 시간이 지나 저절로 넘어간다.
    /// </summary>
    public sealed class PulseDialogueView : MonoBehaviour
    {
        // 자동 넘기기는 R로 씬을 다시 열어도 이어지고, Play를 새로 시작하면 꺼진다.
        private static bool s_autoAdvance;

        [Header("연결")]
        [Tooltip("대화 칸의 글")]
        [SerializeField] private Text _text;
        [Tooltip("대화 칸 왼쪽 위에 서는 주인공 초상")]
        [SerializeField] private Image _heroPortrait;
        [Tooltip("대화 칸 오른쪽 위에 서는 상대 초상")]
        [SerializeField] private Image _partnerPortrait;
        [Tooltip("인물이 말하는 동안 대화 칸에 보이는 자동 넘기기 켜짐·꺼짐 표시")]
        [SerializeField] private Text _autoLabel;
        [Tooltip("글이 다 찍혀 넘기기를 기다리는 동안 대화 칸 오른쪽 아래에 보이는 표시")]
        [SerializeField] private Text _advanceMark;

        [Header("넘기기 표시")]
        [Tooltip("글이 다 찍힌 뒤 아무것도 누르지 않은 채 이만큼(초) 지나면 처음 빛난다")]
        [SerializeField, Min(0f)] private float _idleGlowDelay = 10f;
        [Tooltip("처음 빛난 뒤 다시 빛나기까지의 간격(초)")]
        [SerializeField, Min(0.1f)] private float _idleGlowPeriod = 30f;
        [Tooltip("한 번에 빛났다 가라앉는 횟수")]
        [SerializeField, Min(1)] private int _glowCount = 2;
        [Tooltip("한 번 빛났다 가라앉는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _glowSeconds = 0.5f;
        [Tooltip("가장 밝을 때 표시가 커지는 배율")]
        [SerializeField, Min(1f)] private float _glowScale = 1.3f;
        [Tooltip("평소 표시 색")]
        [SerializeField] private Color _markColor = new Color(1f, 1f, 1f, 0.6f);
        [Tooltip("가장 밝을 때 표시 색")]
        [SerializeField] private Color _glowColor = Color.white;
        private float _idle;

        [Header("자동 넘기기 표시")]
        [Tooltip("자동 넘기기가 켜져 있을 때의 표시 글")]
        [SerializeField] private string _autoOnText = "Z 자동 넘김: ON";
        [Tooltip("자동 넘기기가 꺼져 있을 때의 표시 글")]
        [SerializeField] private string _autoOffText = "Z 자동 넘김: OFF";
        [Tooltip("켜져 있을 때의 표시 색")]
        [SerializeField] private Color _autoOnColor = Color.white;
        [Tooltip("꺼져 있을 때의 표시 색. 켜짐과 한눈에 구분되게 어둡게 둔다")]
        [SerializeField] private Color _autoOffColor = new Color(0.45f, 0.45f, 0.45f, 1f);

        [Header("글")]
        [Tooltip("글이 찍히는 빠르기(글자/초)")]
        [SerializeField, Min(1f)] private float _typeCharactersPerSecond = 20f;
        [Tooltip("대화 칸이 열린 뒤 첫 글자가 찍히기까지의 시간(초). 이 동안 누른 키는 받지 않는다")]
        [SerializeField, Min(0f)] private float _startDelay = 0.4f;
        [Tooltip("자동 넘기기에서 글이 다 보인 뒤 다음 글로 넘어가기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _autoAdvanceSeconds = 4.5f;
        private string _line = string.Empty;
        private float _shown;
        private float _delayLeft;
        private float _waitLeft;
        private bool _talking;
        private bool _advance;
        private bool _waitsForAdvance;
        private DialogueSpeaker _speaker;

        [Header("초상")]
        [Tooltip("말하는 쪽 초상이 흔들리는 최대 거리(픽셀)")]
        [SerializeField, Min(0f)] private float _shakeDistance = 4f;
        [Tooltip("흔들림 위치가 1초에 바뀌는 횟수")]
        [SerializeField, Min(1f)] private float _shakeRate = 14f;
        [Tooltip("말하는 쪽 초상의 색")]
        [SerializeField] private Color _speakingColor = Color.white;
        [Tooltip("말하지 않는 쪽 초상의 색. 밝기를 낮춰 꺼진 듯 보이게 한다")]
        [SerializeField] private Color _silentColor = new Color(0.35f, 0.35f, 0.35f, 1f);
        private Vector2 _heroHome;
        private Vector2 _partnerHome;

        void Awake()
        {
            _heroHome = _heroPortrait.rectTransform.anchoredPosition;
            _partnerHome = _partnerPortrait.rectTransform.anchoredPosition;
            Clear();
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.zKey.wasPressedThisFrame) s_autoAdvance = !s_autoAdvance;
            ApplyAutoLabel();
            if (!_talking) return;

            float dt = Time.deltaTime;
            if (_delayLeft > 0f)
            {
                _delayLeft -= dt;
                ApplyPortraits(false);
                return;
            }

            bool typing = _shown < _line.Length;
            if (AdvancePressed(keyboard))
            {
                // 찍히는 중에 누르면 글을 다 보여 주고, 다 보인 뒤에 누르면 다음 글로 넘긴다.
                if (typing) _shown = _line.Length;
                else _advance = true;
            }
            else if (typing) _shown = Mathf.Min(_line.Length, _shown + _typeCharactersPerSecond * dt);
            else if (s_autoAdvance)
            {
                _waitLeft -= dt;
                if (_waitLeft <= 0f) _advance = true;
            }

            typing = _shown < _line.Length;
            _text.text = _line.Substring(0, Mathf.FloorToInt(_shown));
            ApplyPortraits(typing);
            ApplyAdvanceMark(!typing && _waitsForAdvance, dt);
        }

        /// <summary>
        /// 말하는 쪽을 정해 글을 한 글자씩 찍기 시작한다. 말하는 쪽이 없으면 초상을 숨긴 채 글만 찍는다.
        /// line과 speaker, waitsForAdvance(다음 글로 넘길 수 있는 글인지), showPortraits(말하는 쪽이 있어도 초상을 숨길지), _startDelay, _autoAdvanceSeconds를 사용하며,
        /// 글, 찍힌 글자 수, 기다림, 말하는 쪽, 넘기기 요청, 넘기기 표시, 초상 보임을 바꾼다.
        /// </summary>
        internal void Say(string line, DialogueSpeaker speaker, bool waitsForAdvance = true, bool showPortraits = true)
        {
            _line = line ?? string.Empty;
            _shown = 0f;
            _delayLeft = _startDelay;
            _waitLeft = _autoAdvanceSeconds;
            _speaker = speaker;
            _talking = true;
            _advance = false;
            _waitsForAdvance = waitsForAdvance;
            _text.text = string.Empty;
            ApplyAdvanceMark(false, 0f);
            bool portraits = showPortraits && speaker != DialogueSpeaker.None;
            _heroPortrait.gameObject.SetActive(portraits);
            _partnerPortrait.gameObject.SetActive(portraits);
            ApplyAutoLabel();
            ApplyPortraits(false);
        }

        /// <summary>
        /// Play를 새로 시작할 때 자동 넘기기를 끈다. 도메인 다시 읽기를 끈 편집기에서도 지난 Play의 상태가 남지 않게 한다.
        /// 입력값은 없으며, 자동 넘기기 상태를 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAutoAdvance()
        {
            s_autoAdvance = false;
        }

        /// <summary>
        /// 인물이 말하는 동안 자동 넘기기 표시를 켜짐·꺼짐 글과 색으로 보여 주고, 그 밖에는 숨긴다.
        /// 말하는 중 상태, 말하는 쪽, 자동 넘기기 상태와 표시 설정을 사용하며, 표시의 보임, 글, 색을 바꾼다.
        /// </summary>
        private void ApplyAutoLabel()
        {
            bool visible = _talking && _speaker != DialogueSpeaker.None;
            _autoLabel.gameObject.SetActive(visible);
            if (!visible) return;
            _autoLabel.text = s_autoAdvance ? _autoOnText : _autoOffText;
            _autoLabel.color = s_autoAdvance ? _autoOnColor : _autoOffColor;
        }

        /// <summary>
        /// 안내 글을 찍지 않고 바로 보여 준다. 초상과 자동 넘기기 표시는 숨기고, 넘기기를 기다리지 않는다.
        /// text를 사용하며, 대화 칸 글과 초상, 표시, 말하는 중 상태를 바꾼다.
        /// </summary>
        internal void ShowNotice(string text)
        {
            Clear();
            _text.text = text ?? string.Empty;
        }

        /// <summary>
        /// 대화 칸을 비우고 초상과 자동 넘기기 표시를 숨긴다.
        /// 입력값은 없으며, 대화 칸 글, 초상 위치와 표시, 말하는 중 상태, 넘기기 요청을 바꾼다.
        /// </summary>
        internal void Clear()
        {
            _talking = false;
            _advance = false;
            _line = string.Empty;
            _text.text = string.Empty;
            _heroPortrait.rectTransform.anchoredPosition = _heroHome;
            _partnerPortrait.rectTransform.anchoredPosition = _partnerHome;
            _heroPortrait.gameObject.SetActive(false);
            _partnerPortrait.gameObject.SetActive(false);
            _autoLabel.gameObject.SetActive(false);
            ApplyAdvanceMark(false, 0f);
        }

        /// <summary>
        /// 글이 다 찍혀 넘기기를 기다리는 동안 넘기기 표시를 보인다. 아무것도 누르지 않은 채 정해진 시간이 지나면 정해진 횟수만큼 빛났다 가라앉고,
        /// 그 뒤 정해진 간격마다 되풀이한다. 기다리지 않을 때는 숨기고 기다린 시간을 지운다.
        /// waiting, dt, 빛남 설정을 사용하며, 기다린 시간과 표시의 보임, 색, 크기를 바꾼다.
        /// </summary>
        private void ApplyAdvanceMark(bool waiting, float dt)
        {
            _advanceMark.gameObject.SetActive(waiting);
            if (!waiting)
            {
                _idle = 0f;
                return;
            }

            _idle += dt;
            float glow = 0f;
            float since = _idle - _idleGlowDelay;
            if (since >= 0f)
            {
                // 주기의 앞부분에서만 정해진 횟수만큼 빛났다 가라앉고, 나머지 시간은 평소 모습으로 있는다.
                float phase = since % _idleGlowPeriod;
                if (phase < _glowSeconds * _glowCount) glow = Mathf.Sin(Mathf.Repeat(phase, _glowSeconds) / _glowSeconds * Mathf.PI);
            }
            _advanceMark.color = Color.Lerp(_markColor, _glowColor, glow);
            _advanceMark.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, _glowScale, glow);
        }

        /// <summary>
        /// 지금 글을 넘길 차례면 한 번만 true를 돌려준다. 직접 넘기기의 키 입력이나 자동 넘기기의 시간이 채워졌을 때다.
        /// _advance를 사용하며, 돌려준 뒤 넘기기 요청을 지운다.
        /// </summary>
        internal bool TakeAdvance()
        {
            if (!_advance) return false;
            _advance = false;
            return true;
        }

        /// <summary>
        /// 지금 글이 끝까지 다 찍혀 보이는지 알려 준다. 글이 없거나 찍기 전 틈이면 false다.
        /// _talking, _delayLeft, _shown, _line을 사용하며, 바꾸는 상태는 없다.
        /// </summary>
        internal bool Typed => _talking && _delayLeft <= 0f && _shown >= _line.Length;

        /// <summary>
        /// 이번 프레임에 넘기기 입력(왼쪽 클릭, Enter, Space)을 새로 눌렀는지 본다.
        /// keyboard와 마우스를 사용하며, 눌렀으면 true를 반환한다.
        /// </summary>
        private static bool AdvancePressed(Keyboard keyboard)
        {
            bool key = keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
            Mouse mouse = Mouse.current;
            return key || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        }

        /// <summary>
        /// 말하는 쪽 초상은 밝게, 말하지 않는 쪽은 어둡게 칠하고, 말하는 쪽은 글이 찍히는 동안 정해진 빠르기로 자리를 조금씩 옮겨 흔들린다.
        /// typing, 말하는 쪽, 초상 색과 흔들림 설정을 사용하며, 초상의 색과 위치를 바꾼다.
        /// </summary>
        private void ApplyPortraits(bool typing)
        {
            bool hero = _speaker == DialogueSpeaker.Hero;
            bool partner = _speaker == DialogueSpeaker.Partner;
            _heroPortrait.color = hero ? _speakingColor : _silentColor;
            _partnerPortrait.color = partner ? _speakingColor : _silentColor;

            Vector2 offset = Vector2.zero;
            if (typing)
            {
                int step = Mathf.FloorToInt(Time.time * _shakeRate);
                // 같은 흔들림 단계에서는 같은 자리를 쓰도록 단계 번호로 위치를 정한다.
                float angle = Mathf.Repeat(step * 2.3999f, Mathf.PI * 2f);
                offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _shakeDistance;
            }
            _heroPortrait.rectTransform.anchoredPosition = _heroHome + (hero ? offset : Vector2.zero);
            _partnerPortrait.rectTransform.anchoredPosition = _partnerHome + (partner ? offset : Vector2.zero);
        }
    }
}

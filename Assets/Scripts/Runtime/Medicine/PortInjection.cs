using System;
using System.Collections;

using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>주입기를 연결하고 안정 구간에서 누르고 있는 동안에만 약품을 보낸다.</summary>
    public sealed class PortInjection : MonoBehaviour
    {
        private const Modal INTERRUPT = Modal.DialogueLog | Modal.Situation | Modal.Call;

        [Header("목 뒤 포트")]
        [SerializeField] private CanvasGroup _screen;
        [SerializeField] private InjectorGauge _gauge;
        [SerializeField] private TextMeshProUGUI _amount;
        [SerializeField] private TextMeshProUGUI _state;
        [SerializeField] private TextMeshProUGUI _guide;

        [Header("압력 및 주입")]
        [SerializeField, Range(0.05f, 0.8f)] private float _stableMin = 0.32f;
        [SerializeField, Range(0.2f, 0.95f)] private float _stableMax = 0.74f;
        [SerializeField, Min(0.1f)] private float _risePerSecond = 0.46f;
        [SerializeField, Min(0.1f)] private float _fallPerSecond = 0.41f;
        [SerializeField, Min(0.5f)] private float _doseSeconds = 2.35f;

        [Header("연출 시간 (초)")]
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.32f;
        [SerializeField, Min(0.05f)] private float _connectSeconds = 0.38f;
        [SerializeField, Min(0.1f)] private float _settleSeconds = 0.85f;
        private bool _active;

        private static bool Held => Keyboard.current?.spaceKey.isPressed == true
            || Mouse.current?.leftButton.isPressed == true || Gamepad.current?.buttonSouth.isPressed == true;

        void OnValidate()
        {
            _stableMax = Mathf.Max(_stableMax, _stableMin + 0.1f);
        }

        void OnDisable()
        {
            if (!_active) return;
            StopAllCoroutines();
            _screen.gameObject.SetActive(false);
            ModalInput.Clear(Modal.Hologram);
            _active = false;
        }

        /// <summary>상담 입력을 차단하고 주입을 시작한다. 모두 주입하고 포트를 닫으면 done을 호출한다.</summary>
        internal void Begin(Action done)
        {
            if (_active) return;
            _active = true;
            ModalInput.Open(Modal.Hologram);
            StartCoroutine(Deliver(done));
        }

        /// <summary>연결을 기다린 후 누르는 시간에 따라 압력과 주입량을 바꾸고 분리 연출이 끝나야 done으로 넘긴다.</summary>
        private IEnumerator Deliver(Action done)
        {
            _screen.alpha = 0f;
            _screen.gameObject.SetActive(true);
            _gauge.SetRange(_stableMin, _stableMax);
            _gauge.Draw(0f, 0f, 0f);
            _amount.SetText("0%");
            _state.text = Strings.Scene("연결 대기");
            _guide.text = Strings.Scene("Space 또는 클릭으로 포트 연결");
            yield return Transition(true, true);

            while (Held || ModalInput.Blocks(INTERRUPT)) yield return null;
            while (!Held || ModalInput.Blocks(INTERRUPT)) yield return null;
            _state.text = Strings.Scene("연결 중");
            _guide.text = Strings.Scene("눌러서 압력을 높이고, 떼서 낮추세요.");
            yield return Transition(true, false);
            GameSound.Play(SoundCue.OrbSeat, 0.65f);
            _guide.text = Strings.Scene("초록 구간에서 눌러 주입하세요.");
            yield return Regulate();

            GameSound.Play(SoundCue.OrbMerge, 0.7f);
            _state.text = Strings.Scene("주입 완료");
            _guide.text = "";
            for (float elapsed = 0f; elapsed < _settleSeconds;)
            {
                yield return null;
                if (!ModalInput.Blocks(INTERRUPT)) elapsed += Time.unscaledDeltaTime;
            }
            yield return Transition(false, false);
            yield return Transition(false, true);
            _screen.gameObject.SetActive(false);
            ModalInput.Close(Modal.Hologram);
            _active = false;
            done?.Invoke();
        }

        /// <summary>키나 마우스를 누르면 압력을 올리고 떼면 내린다. 안정 압력에서만 누적한 양이 전량이 될 때까지 화면을 갱신한다.</summary>
        private IEnumerator Regulate()
        {
            float pressure = 0f;
            float dose = 0f;
            bool high = false;
            string last = null;
            int percent = 0;
            while (dose < 1f)
            {
                yield return null;
                if (ModalInput.Blocks(INTERRUPT)) continue;
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                bool pressed = Held;
                pressure = Mathf.Clamp01(pressure + dt * (pressed ? _risePerSecond : -_fallPerSecond));
                bool above = pressure > _stableMax;
                if (above && !high) GameSound.Play(SoundCue.OrbWrong, 0.35f);
                high = above;
                bool flowing = pressed && !above && pressure >= _stableMin;
                if (flowing) dose = Mathf.Min(1f, dose + dt / _doseSeconds);

                string status = above ? "과압  ·  손을 떼세요" : flowing ? "안정  ·  주입 중" :
                    pressure < _stableMin ? "압력 부족  ·  누르세요" : "안정  ·  눌러서 주입";
                if (last != status)
                {
                    last = status;
                    _state.text = Strings.Scene(status);
                    _state.color = _gauge.Signal(pressure);
                }
                int next = Mathf.FloorToInt(dose * 100f);
                if (percent != next)
                {
                    percent = next;
                    _amount.SetText("{0}%", percent);
                }
                _gauge.Draw(1f, pressure, dose);
            }
        }

        /// <summary>enter 방향과 fade 여부에 따라 화면의 불투명도 또는 포트 연결 거리를 설정한 시간 동안 보간한다.</summary>
        private IEnumerator Transition(bool enter, bool fade)
        {
            float duration = fade ? _fadeSeconds : _connectSeconds;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                if (ModalInput.Blocks(INTERRUPT)) continue;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                float fraction = enter ? t : 1f - t;
                if (fade) _screen.alpha = fraction;
                else _gauge.Draw(fraction, 0f, enter ? 0f : 1f);
            }
        }
    }
}

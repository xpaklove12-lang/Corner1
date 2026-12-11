using System;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 3층 구슬 파편을 먹을 때 여는 짧은 게임 창의 공통 바탕이다. 창을 띄우고 감추기, Esc로 그만두기, 다른 창이 열린 동안 멈추기,
    /// 다 끝낸 뒤 머물렀다가 onSolved를 부르고 Close가 불릴 때까지 기다리기를 맡는다. 게임마다 다른 조작은 하위 클래스가 TickGame에서 한다.
    /// 창의 UI는 편집기에서 만들어 씬에 두고, 이 컴포넌트는 그것을 참조만 한다.
    /// </summary>
    public abstract class StoryGimmick : FragmentPuzzle
    {
        protected enum Phase { Closed, FadeIn, Playing, Finishing, Waiting, FadeOut }

        [Header("창")]
        [Tooltip("창 전체의 투명도를 맡는 CanvasGroup")]
        [SerializeField] private CanvasGroup _group;
        [Tooltip("흔들림으로 움직일 내용 묶음")]
        [SerializeField] private RectTransform _content;
        [Tooltip("나타나고 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.35f;
        [Tooltip("조작 안내. 게임을 하는 동안만 보인다")]
        [SerializeField] private GameObject _hint;
        [Tooltip("게임이 끝난 뒤 파편 글이 뜨기까지 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _solvedHoldSeconds = 0.8f;

        [Header("흔들림")]
        [Tooltip("한 번 튀는 흔들림이 잦아드는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _shakeSeconds = 0.3f;
        [Tooltip("흔들림의 빠르기. 클수록 잘게 떨린다")]
        [SerializeField, Min(0.1f)] private float _shakeFrequency = 22f;

        private Action _onSolved;
        private Action<bool> _onClosed;
        private bool _closingSolved;
        private float _t;
        private int _openFrame = -1;
        private Vector2 _contentBase;
        private float _shakeAmount;
        private float _shakeT = 1f;

        /// <summary>지금 창의 단계</summary>
        protected Phase CurrentPhase { get; private set; } = Phase.Closed;
        /// <summary>계속 떨리는 세기(px). 하위 클래스가 게임 중에 정한다</summary>
        protected float SteadyShake { get; set; }
        /// <summary>내용 묶음을 씬 저장 자리에서 옮기는 양(px). 화면이 움직이는 연출에 쓴다</summary>
        protected Vector2 ContentOffset { get; set; }
        /// <summary>내용 묶음을 기울이는 각도. 화면이 움직이는 연출에 쓴다</summary>
        protected float ContentAngle { get; set; }
        /// <summary>내용 묶음의 크기 배율. 1보다 작으면 화면이 멀어진다</summary>
        protected float ContentScale { get; set; } = 1f;

        public override bool IsOpen => CurrentPhase != Phase.Closed;

        protected virtual void Awake()
        {
            // 흔들림이 끝나면 돌아올 자리로 씬에 저장된 위치를 기억한다.
            _contentBase = _content.anchoredPosition;
        }

        void Update()
        {
            if (CurrentPhase == Phase.Closed) return;
            // 기록 창이나 기억 요약 창이 열려 있는 동안에는 게임의 시간이 흐르지 않는다.
            float dt = ModalInput.IsOpen(Modal.DialogueLog) ? 0f : Time.unscaledDeltaTime;
            switch (CurrentPhase)
            {
                case Phase.FadeIn: TickFadeIn(dt); break;
                case Phase.Playing: TickPlaying(dt); break;
                case Phase.Finishing: TickFinishing(dt); break;
                case Phase.FadeOut: TickFadeOut(dt); break;
            }
            UpdateShake(dt);
        }

        /// <summary>
        /// 창을 열어 게임을 시작한다. 이미 열렸거나 풀렸으면 아무것도 하지 않는다. Esc로 그만뒀던 창이면 하위 클래스가 끝낸 부분을 남긴다.
        /// onSolved, onClosed를 사용하며, 콜백, 단계, 안내를 바꾸고 OnOpenGame을 부른다. origin과 tint는 쓰지 않는다.
        /// </summary>
        public override void Open(Action onSolved, Action<bool> onClosed, Vector3 origin, Color tint)
        {
            if (IsOpen || IsSolved) return;
            _onSolved = onSolved;
            _onClosed = onClosed;
            _t = 0f;
            _openFrame = Time.frameCount;
            SteadyShake = 0f;
            ContentOffset = Vector2.zero;
            ContentAngle = 0f;
            ContentScale = 1f;
            OnOpenGame();
            if (_hint != null) _hint.SetActive(false);
            CurrentPhase = Phase.FadeIn;
            PlayMetrics.PuzzleBegin(GetType().Name);
        }

        /// <summary>
        /// 창을 처음 상태로 되돌린다. 열려 있으면 콜백 없이 바로 닫는다.
        /// 입력값은 없으며, 단계, 투명도, 콜백, 흔들림, 내용 묶음 위치, IsSolved를 바꾸고 ResetGame을 부른다.
        /// </summary>
        public override void ResetState()
        {
            CurrentPhase = Phase.Closed;
            _group.alpha = 0f;
            if (_hint != null) _hint.SetActive(false);
            _onSolved = null;
            _onClosed = null;
            IsSolved = false;
            SteadyShake = 0f;
            _shakeT = 1f;
            ContentOffset = Vector2.zero;
            ContentAngle = 0f;
            ContentScale = 1f;
            if (Application.isPlaying)
            {
                _content.anchoredPosition = _contentBase;
                _content.localEulerAngles = Vector3.zero;
                _content.localScale = Vector3.one;
            }
            ResetGame();
        }

        /// <summary>
        /// 다 끝낸 뒤 파편 글을 읽는 동안 기다리던 창을 닫는다. 사라진 뒤 onClosed(true)를 부른다. 기다리는 중이 아니면 아무것도 하지 않는다.
        /// 입력값은 없으며, 단계를 바꾼다.
        /// </summary>
        public override void Close()
        {
            if (CurrentPhase == Phase.Waiting) BeginFadeOut(true);
        }

        /// <summary>
        /// 게임을 하는 동안 한 프레임을 진행한다. 다른 창이 입력을 막거나 Esc를 누른 프레임에는 불리지 않는다.
        /// dt(멈춘 동안 0)를 사용하며, 하위 클래스의 게임 상태를 바꾼다.
        /// </summary>
        protected abstract void TickGame(float dt);

        /// <summary>
        /// 창을 열 때 게임을 준비한다. Esc로 그만뒀던 창이면 끝낸 부분은 남기고 하던 부분만 처음부터 한다.
        /// 하위 클래스의 상태를 사용하며, 그 상태와 그림을 바꾼다.
        /// </summary>
        protected abstract void OnOpenGame();

        /// <summary>
        /// 게임을 처음 상태로 되돌린다(만남을 다시 시작할 때).
        /// 입력값은 없으며, 하위 클래스의 상태와 그림을 바꾼다.
        /// </summary>
        protected abstract void ResetGame();

        /// <summary>
        /// 게임이 끝난 뒤 마무리 연출을 한 프레임 진행한다. 다 끝났으면 true를 반환한다. 기본은 연출 없이 끝난다.
        /// dt를 사용하며, 하위 클래스의 연출 그림을 바꾼다.
        /// </summary>
        protected virtual bool TickEnding(float dt) => true;

        /// <summary>
        /// 다른 창이 입력을 막는 프레임에 불린다. 누르고 있던 동작을 판정 없이 멈출 때 쓴다. 기본은 아무것도 하지 않는다.
        /// 입력값은 없으며, 하위 클래스의 상태를 바꾼다.
        /// </summary>
        protected virtual void OnInputBlocked() { }

        /// <summary>
        /// 게임을 끝내고 마무리 연출과 머무는 시간을 시작한다.
        /// 입력값은 없으며, 안내, _t, 단계를 바꾼다.
        /// </summary>
        protected void Finish()
        {
            if (_hint != null) _hint.SetActive(false);
            _t = 0f;
            CurrentPhase = Phase.Finishing;
        }

        /// <summary>
        /// 내용 묶음을 한 번 튀게 한다. 이미 더 센 흔들림이 남아 있으면 그쪽을 둔다.
        /// amount(세기 px)를 사용하며, _shakeAmount와 _shakeT를 바꾼다.
        /// </summary>
        protected void Shake(float amount)
        {
            float left = _shakeAmount * (1f - _shakeT);
            if (amount <= left) return;
            _shakeAmount = amount;
            _shakeT = 0f;
        }

        /// <summary>
        /// 확인 키(Space, 패드 아래 버튼)를 이번 프레임에 눌렀는지 본다.
        /// 키보드와 게임패드 입력을 사용하며, 눌렀으면 true를 반환한다.
        /// </summary>
        protected static bool ConfirmPressed()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
        }

        /// <summary>
        /// 확인 키를 누르고 있는지 본다.
        /// 키보드와 게임패드 입력을 사용하며, 누르고 있으면 true를 반환한다.
        /// </summary>
        protected static bool ConfirmHeld()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (kb != null && kb.spaceKey.isPressed) || (pad != null && pad.buttonSouth.isPressed);
        }

        /// <summary>
        /// 이번 프레임에 누른 방향(방향키, WASD, 패드 십자키)을 한 칸 단위로 돌려준다.
        /// 키보드와 게임패드 입력을 사용하며, 누른 방향(없으면 0)을 반환한다.
        /// </summary>
        protected static Vector2Int DirectionPressed()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            Vector2Int d = Vector2Int.zero;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) d.x -= 1;
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) d.x += 1;
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) d.y += 1;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) d.y -= 1;
            }
            if (pad != null)
            {
                if (pad.dpad.left.wasPressedThisFrame) d.x -= 1;
                if (pad.dpad.right.wasPressedThisFrame) d.x += 1;
                if (pad.dpad.up.wasPressedThisFrame) d.y += 1;
                if (pad.dpad.down.wasPressedThisFrame) d.y -= 1;
            }
            return d;
        }

        /// <summary>
        /// 창을 서서히 띄우고, 다 뜨면 게임을 받기 시작한다.
        /// dt와 _fadeSeconds를 사용하며, _t, 투명도, 안내, 단계를 바꾼다.
        /// </summary>
        private void TickFadeIn(float dt)
        {
            _t += dt / _fadeSeconds;
            _group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t));
            if (_t < 1f) return;
            _group.alpha = 1f;
            if (_hint != null) _hint.SetActive(true);
            CurrentPhase = Phase.Playing;
        }

        /// <summary>
        /// 게임을 한 프레임 진행한다. 창이 열린 프레임이나 다른 창이 입력을 막으면 OnInputBlocked만 부르고, Esc를 누르면 그만둔다.
        /// dt와 입력 막음 상태를 사용하며, 단계를 바꾸거나 TickGame을 부른다.
        /// </summary>
        private void TickPlaying(float dt)
        {
            if (InputBlocked())
            {
                OnInputBlocked();
                return;
            }
            if (BackPressed())
            {
                BeginFadeOut(false);
                return;
            }
            if (DirectionPressed() != Vector2Int.zero) PlayMetrics.PuzzleMove(GetType().Name);
            if (ConfirmPressed()) PlayMetrics.PuzzleSpace(GetType().Name);
            TickGame(dt);
        }

        /// <summary>
        /// 마무리 연출이 끝나고 머무는 시간이 지나면 풀린 것으로 하고 onSolved를 부른다.
        /// dt, _solvedHoldSeconds와 TickEnding의 결과를 사용하며, _t, IsSolved, 단계를 바꾸고 _onSolved를 부른다.
        /// </summary>
        private void TickFinishing(float dt)
        {
            _t += dt;
            bool ended = TickEnding(dt);
            if (!ended || _t < _solvedHoldSeconds) return;
            SteadyShake = 0f;
            IsSolved = true;
            PlayMetrics.PuzzleEnd(GetType().Name, true);
            CurrentPhase = Phase.Waiting;
            Action solved = _onSolved;
            _onSolved = null;
            if (solved != null) solved();
            else BeginFadeOut(true);
        }

        /// <summary>
        /// 창을 서서히 감추고, 다 감추면 닫힌 것으로 하고 onClosed를 부른다.
        /// dt, _fadeSeconds, _closingSolved를 사용하며, _t, 투명도, 내용 묶음 위치, 단계를 바꾸고 _onClosed를 부른다.
        /// </summary>
        private void TickFadeOut(float dt)
        {
            _t += dt / _fadeSeconds;
            _group.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t));
            if (_t < 1f) return;
            _group.alpha = 0f;
            _content.anchoredPosition = _contentBase;
            _content.localEulerAngles = Vector3.zero;
            _content.localScale = Vector3.one;
            _shakeT = 1f;
            CurrentPhase = Phase.Closed;
            Action<bool> closed = _onClosed;
            _onClosed = null;
            _onSolved = null;
            closed?.Invoke(_closingSolved);
        }

        /// <summary>
        /// 창을 감추기 시작한다.
        /// solved(다 끝냈는지)를 사용하며, _closingSolved, 떨림, 안내, _t, 단계를 바꾼다.
        /// </summary>
        private void BeginFadeOut(bool solved)
        {
            _closingSolved = solved;
            PlayMetrics.PuzzleEnd(GetType().Name, solved);
            SteadyShake = 0f;
            if (_hint != null) _hint.SetActive(false);
            _t = 0f;
            CurrentPhase = Phase.FadeOut;
        }

        /// <summary>
        /// 화면 옮김, 튀는 흔들림, 계속 떨림을 내용 묶음에 준다. 흔들림은 매 프레임 튀지 않고 부드럽게 이어지는 잡음으로 만든다.
        /// 시간이 멈춘 프레임에는 움직이지 않는다. dt, 흔들림 설정, SteadyShake, ContentOffset, ContentAngle, ContentScale, _contentBase를 사용하며,
        /// _shakeT와 내용 묶음 위치·각도·크기를 바꾼다.
        /// </summary>
        private void UpdateShake(float dt)
        {
            if (dt <= 0f || CurrentPhase == Phase.FadeOut) return;
            if (_shakeT < 1f) _shakeT = Mathf.Min(1f, _shakeT + dt / _shakeSeconds);
            float amount = _shakeAmount * (1f - _shakeT) + SteadyShake;
            float n = Time.unscaledTime * _shakeFrequency;
            Vector2 noise = new Vector2(Mathf.PerlinNoise(n, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, n) - 0.5f) * 2f;
            _content.anchoredPosition = _contentBase + ContentOffset + noise * amount;
            _content.localEulerAngles = new Vector3(0f, 0f, ContentAngle);
            _content.localScale = Vector3.one * ContentScale;
        }

        /// <summary>
        /// 이번 프레임에 입력을 받지 않아야 하는지 본다. 창이 열린 프레임과 다른 창(기록, 요약, 상황 창)이 막은 입력은 받지 않는다.
        /// _openFrame과 다른 창의 입력 막음 상태를 사용하며, 막아야 하면 true를 반환한다.
        /// </summary>
        private bool InputBlocked() => _openFrame == Time.frameCount || ModalInput.Blocks(Modal.DialogueLog | Modal.Situation);

        /// <summary>
        /// 그만두기 입력(Esc, 패드 오른쪽 버튼)이 이번 프레임에 눌렸는지 본다.
        /// 키보드와 게임패드 입력을 사용하며, 눌렸으면 true를 반환한다.
        /// </summary>
        private static bool BackPressed()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
        }
    }
}

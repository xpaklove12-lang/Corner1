using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 두 번째 헛걸음이나 두 번째 오인 체포 뒤 수사기록철을 빼앗기는 장면. 메신저의 마지막 말을 읽을 시간을 두고 어두워져 장면을 보인 뒤, 검은 화면 뒤에 다음 창을 띄우고 걷힌다.
    /// Esc(패드 B)를 누르고 있으면 건너뛴다.
    /// </summary>
    // 장면 동안 다른 창보다 먼저 입력을 받는다.
    [DefaultExecutionOrder(-100)]
    public sealed class RemovalCutscene : MonoBehaviour
    {
        private enum Phase { Idle, Read, Darken, Show, Cut, Return }

        [Header("연결")]
        [Tooltip("장면을 보일 그림 칸")]
        [SerializeField] private RemovalScreen _screen;
        [Tooltip("검은 바탕까지 장면 전체의 진하기를 바꾸는 묶음")]
        [SerializeField] private CanvasGroup _group;

        [Header("시간 (초)")]
        [Tooltip("메신저의 마지막 말이 다 찍힌 뒤 읽을 수 있게 두는 시간")]
        [SerializeField, Min(0f)] private float _readSeconds = 1.3f;
        [Tooltip("장면 전에 화면이 어두워지는 시간")]
        [SerializeField, Min(0.01f)] private float _darkenSeconds = 1.2f;
        [Tooltip("1초에 넘기는 장 수")]
        [SerializeField, Min(1f)] private float _framesPerSecond = 24f;
        [Tooltip("건너뛸 때 화면이 검게 닫히는 시간")]
        [SerializeField, Min(0.01f)] private float _cutSeconds = 0.3f;
        [Tooltip("장면이 끝난 뒤 다음 창이 드러나는 시간")]
        [SerializeField, Min(0.01f)] private float _returnSeconds = 0.42f;
        [Tooltip("건너뛰려면 Esc나 패드 B를 누르고 있어야 하는 시간")]
        [SerializeField, Min(0.1f)] private float _skipHoldSeconds = 1f;

        [Header("소리")]
        [Tooltip("장면과 함께 들리는 소리. 첫 장에서 한 번 튼다")]
        [SerializeField] private SoundCue _sound;
        [Tooltip("마지막 말을 읽는 동안 방에 깔린 소리가 줄어드는 크기. 읽는 시간에 걸쳐 줄어든다")]
        [SerializeField, Range(0f, 1f)] private float _readLevel = 0.2f;
        [Tooltip("어두워지기 시작한 뒤 방에 깔린 소리가 다 사라지는 시간(초). 어두워지는 시간보다 짧으면 그만큼 조용한 틈이 생긴다")]
        [SerializeField, Min(0f)] private float _silenceSeconds = 0.9f;

        [Header("건너뛰기 안내")]
        [Tooltip("안내 전체. 처음에는 꺼 두고 Esc나 패드 B를 누르면 켠다")]
        [SerializeField] private GameObject _hint;
        [Tooltip("안내 글을 넣을 칸")]
        [SerializeField] private TMP_Text _hintLabel;
        [Tooltip("안내 글")]
        [SerializeField] private LocalizedString _hintText;
        [Tooltip("키를 뗀 뒤 안내가 남아 있는 시간(초)")]
        [SerializeField, Min(0f)] private float _hintSeconds = 2f;

        private Phase _phase;
        // 지금 단계에 들어온 뒤 지난 시간
        private float _time;
        // 건너뛴 순간의 진하기와 보이던 장. 장면을 보이기 전이면 장은 -1이다.
        private float _cutFrom;
        private int _frame;
        private float _held;
        private float _hintLeft;
        // 게임 창을 벗어난 시간
        private readonly AwayTime _awayTime = new AwayTime();
        private Action _covered;

        /// <summary>마지막 말을 읽는 시간부터 다음 창이 다 드러날 때까지 참이다</summary>
        public bool IsPlaying => _phase != Phase.Idle;

        void Awake()
        {
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        void Update()
        {
            if (_phase == Phase.Idle || OptionsWindow.BlocksInput) return;
            OptionsWindow.ConsumeEscape();
            // 게임 창을 벗어난 동안에는 소리가 멈춰 있으므로 그 시간을 장면에 더하지 않는다.
            float dt = _awayTime.DeltaTime();
            _time += dt;
            if (_phase < Phase.Cut && ReadSkip(dt)) Enter(Phase.Cut);
            switch (_phase)
            {
                case Phase.Read:
                    if (_time >= _readSeconds) Enter(Phase.Darken);
                    break;
                case Phase.Darken:
                    // 화면은 빛의 세기로 섞이므로, 눈에 보이는 밝기가 고르게 줄도록 진하기를 바꿔 넣는다.
                    _group.alpha = 1f - Mathf.GammaToLinearSpace(Mathf.SmoothStep(1f, 0f, _time / _darkenSeconds));
                    if (_time >= _darkenSeconds) Enter(Phase.Show);
                    break;
                case Phase.Show:
                    _frame = Mathf.Min(Mathf.FloorToInt(_time * _framesPerSecond), _screen.FrameCount - 1);
                    _screen.Show(_frame, 1f);
                    if (_time * _framesPerSecond >= _screen.FrameCount) Enter(Phase.Return);
                    break;
                case Phase.Cut:
                    float closed = Mathf.Clamp01(_time / _cutSeconds);
                    _group.alpha = Mathf.Lerp(_cutFrom, 1f, closed);
                    if (_frame >= 0) _screen.Show(_frame, 1f - closed);
                    if (_time >= _cutSeconds) Enter(Phase.Return);
                    break;
                case Phase.Return:
                    _group.alpha = Mathf.SmoothStep(1f, 0f, _time / _returnSeconds);
                    if (_time >= _returnSeconds) Stop();
                    break;
            }
        }

        void OnApplicationPause(bool paused) => _awayTime.SetPaused(paused);

        void OnDisable()
        {
            if (_phase == Phase.Idle) return;
            // 장면 도중 씬을 나가도 장면 소리가 다음 화면까지 이어지지 않게 한다.
            GameSound.Stop(_sound);
            GameSound.HushLoops(1f, _returnSeconds);
        }

        /// <summary>
        /// 겉장에 사건 번호 number를 얹은 장면을 처음부터 재생한다. 마지막 말을 읽는 시간부터 시작한다.
        /// 장면이 끝나 화면이 검게 덮인 순간 covered를 한 번 부르고, 그 뒤 검은 화면이 걷힌다.
        /// </summary>
        public void Play(string number, Action covered)
        {
            _covered = covered;
            _screen.Write(number);
            _frame = -1;
            _held = 0f;
            _awayTime.Clear();
            _hintLeft = 0f;
            _hintLabel.text = _hintText.GetLocalizedString();
            _group.alpha = 0f;
            Enter(Phase.Read);
        }

        /// <summary>
        /// 단계 next로 넘어가고 지난 시간을 처음으로 되돌린다.
        /// 마지막 말을 읽는 동안 방에 깔린 소리를 줄이고 어두워질 때 마저 없앤 뒤, 첫 장에서 장면 소리를 낸다. 걷히기 시작할 때 다음 창을 띄우며, 그 뒤의 소리 크기는 다음 창이 정한다.
        /// </summary>
        private void Enter(Phase next)
        {
            _phase = next;
            _time = 0f;
            if (next == Phase.Read) GameSound.HushLoops(_readLevel, _readSeconds);
            else if (next == Phase.Darken) Cover(_silenceSeconds);
            else if (next == Phase.Show) GameSound.Play(_sound);
            else if (next == Phase.Cut)
            {
                Cover(_cutSeconds);
                _hint.SetActive(false);
                _cutFrom = _group.alpha;
                GameSound.Stop(_sound);
            }
            else if (next == Phase.Return)
            {
                _hint.SetActive(false);
                _screen.Hide();
                _group.alpha = 1f;
                Action covered = _covered;
                _covered = null;
                covered?.Invoke();
            }
        }

        /// <summary>아래 UI의 클릭을 막고 선택을 풀며, 방에 깔린 소리를 seconds초 동안 없앤다. _group의 클릭 막기와 깔린 소리의 크기를 바꾼다.</summary>
        private void Cover(float seconds)
        {
            _group.blocksRaycasts = true;
            // 뒤에 가려진 단추나 글 칸이 선택된 채 남아 Enter와 글자를 받지 않게 선택을 푼다.
            EventSystem.current.SetSelectedGameObject(null);
            GameSound.HushLoops(0f, seconds);
        }

        /// <summary>재생을 끝내고 아래 UI의 클릭을 다시 허용한다. _phase를 쉬는 단계로 바꾼다.</summary>
        private void Stop()
        {
            _phase = Phase.Idle;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        /// <summary>
        /// 장면을 건너뛸지 읽는다. Esc나 패드 B를 정해 둔 시간만큼 누르고 있으면 참이다.
        /// dt와 _skipHoldSeconds를 사용하며, _held와 안내의 표시를 바꾼다.
        /// </summary>
        private bool ReadSkip(float dt)
        {
            bool holding = GameInputManager.SkipHeld;
            _held = holding ? _held + dt : 0f;
            _hintLeft = holding ? _hintSeconds : _hintLeft - dt;
            _hint.SetActive(_hintLeft > 0f);
            return _held >= _skipHoldSeconds;
        }
    }
}

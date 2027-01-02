using System;

using UnityEngine;
using UnityEngine.EventSystems;


namespace EyeMaze
{
    /// <summary>
    /// 두 번째 헛걸음이나 두 번째 오인 체포 뒤 수사기록철을 빼앗기는 장면. 메신저의 마지막 말을 읽을 시간을 두고 어두워져 장면을 보인 뒤, 검은 화면 뒤에 다음 창을 띄우고 걷힌다.
    /// 끝까지 본 적이 있으면 Esc(패드 B)를 누르고 있어 건너뛸 수 있다.
    /// </summary>
    // 장면 동안 다른 창보다 먼저 입력을 받는다.
    [DefaultExecutionOrder(-100)]
    public sealed class RemovalCutscene : MonoBehaviour
    {
        private enum Phase { Idle, Read, Darken, Show, Cut, Return }

        // 본 장면을 적을 때 쓰는 이름
        private const string SCENE = "Removal";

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
        [SerializeField] private SkipIndicator _hint;

        private Phase _phase;
        // 지금 단계에 들어온 뒤 지난 시간
        private float _time;
        // 건너뛴 순간의 진하기와 보이던 장면의 시간. 장면을 보이기 전이면 시간은 -1이다.
        private float _cutFrom;
        private float _shown;
        // 전에 끝까지 본 장면이라 건너뛸 수 있는지
        private bool _skippable;
        // 게임 창을 벗어난 시간
        private readonly AwayTime _awayTime = new AwayTime();
        // 게임 창을 벗어나 있는지와 그래서 장면을 멈춰 두었는지 기억하는 값 추가
        private bool _away;
        private bool _paused;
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
            // 게임 창을 벗어난 동안에는 장면과 소리를 멈춰 두고 돌아오면 잇는다.
            if (_away != _paused)
            {
                _paused = _away;
                GameSound.Hold(_sound, _paused);
                if (_phase == Phase.Show) _screen.Hold(_paused);
            }
            if (_away) return;
            // 게임 창을 벗어난 동안에는 소리가 멈춰 있으므로 그 시간을 장면에 더하지 않는다.
            float dt = _awayTime.DeltaTime();
            _time += dt;
#if UNITY_EDITOR
            if (_phase < Phase.Cut && GameInputManager.TryConsumeConfirm()) Enter(Phase.Cut);
#endif
            if (_skippable && _phase < Phase.Cut && _hint.ReadHold(dt, _skipHoldSeconds)) Enter(Phase.Cut);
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
                    _shown = _time;
                    _screen.Show(_shown, 1f);
                    if (_time >= _screen.Length)
                    {
                        SeenScenes.Add(SCENE);
                        Enter(Phase.Return);
                    }
                    break;
                case Phase.Cut:
                    float closed = Mathf.Clamp01(_time / _cutSeconds);
                    _group.alpha = Mathf.Lerp(_cutFrom, 1f, closed);
                    if (_shown >= 0f) _screen.Show(_shown, 1f - closed);
                    if (_time >= _cutSeconds) Enter(Phase.Return);
                    break;
                case Phase.Return:
                    _group.alpha = Mathf.SmoothStep(1f, 0f, _time / _returnSeconds);
                    if (_time >= _returnSeconds) Stop();
                    break;
            }
        }

        // 게임은 뒤에서도 흐르므로 창을 벗어났는지 따로 받아 장면만 멈춘다.
        void OnApplicationFocus(bool focused) => _away = !focused;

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
        /// 처음 보는 장면이면 건너뛰기를 막고 안내도 띄우지 않는다. 장면이 끝나 화면이 검게 덮인 순간 covered를 한 번 부르고, 그 뒤 검은 화면이 걷힌다.
        /// </summary>
        public void Play(string number, Action covered)
        {
            _covered = covered;
            _paused = false;
            _screen.Write(number);
            _shown = -1f;
            _awayTime.Clear();
            _skippable = SeenScenes.Has(SCENE);
            if (_skippable) _hint.Show();
            else _hint.gameObject.SetActive(false);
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
            else if (next == Phase.Show)
            {
                _screen.Play();
                GameSound.Play(_sound);
            }
            else if (next == Phase.Cut)
            {
                Cover(_cutSeconds);
                if (_shown >= 0f) _screen.Hold(true);
                _hint.gameObject.SetActive(false);
                _cutFrom = _group.alpha;
                GameSound.Stop(_sound);
            }
            else if (next == Phase.Return)
            {
                _hint.gameObject.SetActive(false);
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

    }
}

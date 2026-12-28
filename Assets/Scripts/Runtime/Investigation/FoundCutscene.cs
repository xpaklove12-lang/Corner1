using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 지도에서 수사관을 보낸 뒤 보고가 올 때 화면을 덮고 재생하는 짧은 도트 장면. 시신을 찾은 장면과 헛걸음 장면이 같이 쓴다.
    /// 화면을 어둡게 한 뒤 고른 장소의 그림을 정해 둔 빠르기로 넘겨 보이고, 끝나거나 Esc(패드 B)를 누르고 있으면 다시 밝아지며 닫힌다. 한 번 누르면 건너뛰는 방법을 잠깐 알려 준다.
    /// 장면 동안에는 방에 깔린 소리를 가라앉히고 그 장소의 현장 소리를 낸다.
    /// </summary>
    public class FoundCutscene : MonoBehaviour
    {
        private enum Phase { Idle, Darken, Lead, Show, Tail, Return }

        /// <summary>지도의 장소 번호와 그곳에서 수색하는 그림의 짝</summary>
        [Serializable]
        private sealed class Place
        {
            [Tooltip("지도의 장소 번호(예: B7)")]
            [SerializeField] private string _block;
            [Tooltip("이 장소에서 재생할 그림. 칸 배치는 아래의 칸 수와 크기를 따른다")]
            [SerializeField] private Texture2D _sheet;
            [Tooltip("이 장소의 장면과 함께 들리는 소리. 앞의 검은 화면이 시작될 때 한 번 튼다")]
            [SerializeField] private SoundCue _sound;
            [Tooltip("이 장소의 그림에 든 칸 수. 0이면 아래 그림 설정의 칸 수를 쓴다")]
            [SerializeField, Min(0)] private int _frameCount;
            // 장소마다 앞쪽 검은 화면의 길이를 따로 두는 칸
            [Tooltip("이 장소의 앞쪽 검은 화면이 이어지는 시간(초). 그곳에 들어가는 소리가 잦아드는 때까지이며, 소리 파일의 앞부분 길이와 같아야 한다. 0이면 아래의 공통 시간을 쓴다")]
            [SerializeField, Min(0f)] private float _lead;

            internal string Block => _block;
            internal Texture2D Sheet => _sheet;
            internal SoundCue Sound => _sound;
            internal int FrameCount => _frameCount;
            internal float Lead => _lead;
        }

        [Header("연결")]
        [Tooltip("장면을 보일 그림 칸. 재생할 때만 보인다")]
        [SerializeField] private RawImage _screen;
        [Tooltip("장면 전체의 진하기를 바꾸는 묶음")]
        [SerializeField] private CanvasGroup _group;

        [Header("그림")]
        [Tooltip("장소마다 재생할 그림. 모든 그림의 칸 배치가 같아야 한다")]
        [SerializeField] private Place[] _places;
        [Tooltip("장소에 맞는 그림이 없을 때 재생할 그림. 위 줄 왼쪽부터 차례로 재생한다")]
        [SerializeField] private Texture2D _sheet;
        [Tooltip("그림 한 줄에 놓인 칸 수")]
        [SerializeField, Min(1)] private int _columns = 12;
        [Tooltip("그림에 든 칸 수")]
        [SerializeField, Min(1)] private int _frameCount = 182;
        [Tooltip("한 칸의 가로세로 픽셀 수")]
        [SerializeField] private Vector2Int _frameSize = new Vector2Int(320, 180);
        [Tooltip("1초에 넘기는 칸 수")]
        [SerializeField, Min(1f)] private float _framesPerSecond = 24f;

        [Header("시간 (초)")]
        [Tooltip("장면 전에 화면이 어두워지는 시간")]
        [SerializeField, Min(0.01f)] private float _darkenSeconds = 1.2f;
        // 화면보다 소리가 먼저 사라지게 하는 시간
        [Tooltip("화면이 어두워지는 동안 방에 깔린 소리가 다 사라지는 시간")]
        [SerializeField, Min(0f)] private float _silenceSeconds = 0.9f;
        [Tooltip("장면 앞의 검은 화면이 이어지는 시간. 장소에 따로 정한 시간이 있으면 그 값을 쓴다")]
        [SerializeField, Min(0f)] private float _leadSeconds = 0.9f;
        [Tooltip("장면 뒤의 검은 화면이 이어지는 시간")]
        [SerializeField, Min(0f)] private float _tailSeconds = 0.8f;
        [Tooltip("장면이 끝나거나 건너뛴 뒤 화면이 다시 밝아지는 시간")]
        [SerializeField, Min(0.01f)] private float _returnSeconds = 0.6f;
        [Tooltip("건너뛰려면 Esc나 패드 B를 누르고 있어야 하는 시간")]
        [SerializeField, Min(0.1f)] private float _skipHoldSeconds = 1f;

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
        // 지금 재생하는 장소. 장소에 맞는 그림이 없으면 비어 있다.
        private Place _place;
        // 지금 단계에 들어온 뒤 지난 시간과 밝아지기 시작할 때의 진하기
        private float _time;
        private float _returnFrom;
        private float _held;
        private float _hintLeft;
        // 옵션 창이 열려 현장 소리를 멈춰 둔 상태인지
        private bool _soundHeld;
        // 게임 창을 벗어난 시간
        private readonly AwayTime _awayTime = new AwayTime();

        /// <summary>화면이 어두워지기 시작한 뒤 다시 다 밝아질 때까지 참이다</summary>
        public bool IsPlaying => _phase != Phase.Idle;

        void Awake()
        {
            _screen.texture = _sheet;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _screen.enabled = false;
        }

        void Update()
        {
            if (_phase != Phase.Idle) HoldSound(OptionsWindow.BlocksInput);
            if (OptionsWindow.BlocksInput) return;
            if (_phase == Phase.Idle) return;
            if (GameInputManager.EscapePressed) OptionsWindow.ConsumeEscape();
            // 게임 창을 벗어난 동안에는 소리가 멈춰 있으므로 그 시간을 장면에 더하지 않는다.
            float dt = _awayTime.DeltaTime();
            _time += dt;
            if (_phase != Phase.Return && ReadSkip(dt))
            {
                StopSound();
                Enter(Phase.Return);
            }
            switch (_phase)
            {
                case Phase.Darken:
                    // 눈에 보이는 밝기가 고르게 바뀌게 한다.
                    _group.alpha = 1f - Mathf.GammaToLinearSpace(Mathf.SmoothStep(1f, 0f, _time / _darkenSeconds));
                    if (_time >= _darkenSeconds) Enter(Phase.Lead);
                    break;
                case Phase.Lead:
                    if (_time >= PlayingLead()) Enter(Phase.Show);
                    break;
                case Phase.Show:
                    // 장소마다 장면 길이가 달라 그 장소의 칸 수까지만 넘긴다.
                    int frameCount = PlayingFrameCount();
                    ShowFrame(Mathf.Min(Mathf.FloorToInt(_time * _framesPerSecond), frameCount - 1));
                    if (_time * _framesPerSecond >= frameCount) Enter(Phase.Tail);
                    break;
                case Phase.Tail:
                    if (_time >= _tailSeconds) Enter(Phase.Return);
                    break;
                case Phase.Return:
                    // 밝아질 때도 눈에 보이는 밝기가 고르게 바뀌게 한다.
                    _group.alpha = 1f - Mathf.GammaToLinearSpace(Mathf.SmoothStep(Mathf.LinearToGammaSpace(1f - _returnFrom), 1f, _time / _returnSeconds));
                    if (_time >= _returnSeconds) Stop();
                    break;
            }
        }

        void OnApplicationPause(bool paused) => _awayTime.SetPaused(paused);

        void OnDisable()
        {
            if (_phase == Phase.Idle) return;
            // 장면 도중 씬을 나가도 현장 소리가 다음 화면까지 이어지지 않게 한다.
            StopSound();
            GameSound.HushLoops(1f, _returnSeconds);
        }

        /// <summary>
        /// 장소 번호 block의 장면을 처음부터 재생하고 아래 UI의 입력을 막는다.
        /// _places에서 고른 장소를 _place에 두고 그 그림을 _screen에 넣은 뒤, 화면이 어두워지는 단계부터 시작한다.
        /// 전용 그림이 없는 장소면 재생하지 않아 IsPlaying이 거짓으로 남는다.
        /// </summary>
        public void Play(string block)
        {
            _place = Array.Find(_places, p => p.Block == block);
            // 전용 그림이 없는 장소는 장면을 재생하지 않는다. 출동을 기다리며 줄여 둔 방의 소리는 되돌린다.
            if (_place == null)
            {
                GameSound.HushLoops(1f, _returnSeconds);
                return;
            }
            _screen.texture = _place.Sheet;
            _held = 0f;
            _hintLeft = 0f;
            _hintLabel.text = _hintText.GetLocalizedString();
            _soundHeld = false;
            _awayTime.Clear();
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            Enter(Phase.Darken);
        }

        /// <summary>
        /// 단계 next로 넘어가고 지난 시간을 처음으로 되돌린다.
        /// 그림은 장면을 보이는 단계에서 켜고 뒤쪽 검은 화면에서 끈다. 도중에 건너뛰면 보이던 그림이 함께 옅어진다.
        /// 방에 깔린 소리는 어두워질 때 가라앉히고 밝아질 때 되돌리며, 현장 소리는 앞쪽 검은 화면에서 시작한다.
        /// </summary>
        private void Enter(Phase next)
        {
            _phase = next;
            _time = 0f;
            if (next == Phase.Darken) GameSound.HushLoops(0f, _silenceSeconds);
            else if (next == Phase.Lead)
            {
                // 소리 파일에 앞쪽 검은 화면의 시간이 들어 있어 여기서 시작해야 그림과 맞는다.
                if (_place != null) GameSound.Play(_place.Sound);
            }
            else if (next == Phase.Show)
            {
                ShowFrame(0);
                _screen.enabled = true;
            }
            else if (next == Phase.Tail) _screen.enabled = false;
            else if (next == Phase.Return)
            {
                _hint.SetActive(false);
                _returnFrom = _group.alpha;
                GameSound.HushLoops(1f, _returnSeconds);
            }
        }

        /// <summary>
        /// 옵션 창이 장면을 멈춘 동안 현장 소리도 그 자리에 멈춰 두고, 닫히면 잇는다.
        /// hold와 _place를 사용하며, _soundHeld와 소리의 재생 상태를 바꾼다.
        /// </summary>
        private void HoldSound(bool hold)
        {
            if (hold == _soundHeld) return;
            _soundHeld = hold;
            if (_place != null) GameSound.Hold(_place.Sound, hold);
        }

        /// <summary>
        /// 재생 중인 현장 소리를 줄여 끊는다.
        /// _place를 사용하며, 소리의 재생 상태를 바꾼다.
        /// </summary>
        private void StopSound()
        {
            if (_place != null) GameSound.Stop(_place.Sound);
        }

        /// <summary>
        /// 재생을 끝내고 아래 UI의 입력을 다시 허용한다.
        /// _screen과 _group을 사용해 그림을 숨기고 _phase를 쉬는 단계로 바꾼다.
        /// </summary>
        private void Stop()
        {
            _phase = Phase.Idle;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _screen.enabled = false;
        }

        /// <summary>
        /// 지금 재생하는 그림에 든 칸 수를 돌려준다.
        /// _place에 칸 수가 적혀 있으면 그 값을, 없으면 _frameCount를 사용하며, 상태는 바꾸지 않는다.
        /// </summary>
        private int PlayingFrameCount()
        {
            return _place != null && _place.FrameCount > 0 ? _place.FrameCount : _frameCount;
        }

        /// <summary>
        /// 지금 재생하는 장소의 앞쪽 검은 화면이 이어지는 시간을 돌려준다.
        /// _place에 시간이 적혀 있으면 그 값을, 없으면 _leadSeconds를 사용하며, 상태는 바꾸지 않는다.
        /// </summary>
        private float PlayingLead()
        {
            return _place != null && _place.Lead > 0f ? _place.Lead : _leadSeconds;
        }

        /// <summary>
        /// 그림에서 칸 frame의 자리를 잘라 보인다.
        /// frame과 _columns, _frameSize, 그림 크기를 사용하며, _screen의 uvRect를 바꾼다.
        /// </summary>
        private void ShowFrame(int frame)
        {
            float w = (float)_frameSize.x / _screen.texture.width;
            float h = (float)_frameSize.y / _screen.texture.height;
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
            bool holding = GameInputManager.SkipHeld;
            _held = holding ? _held + dt : 0f;
            _hintLeft = holding ? _hintSeconds : _hintLeft - dt;
            _hint.SetActive(_hintLeft > 0f);
            return _held >= _skipHoldSeconds;
        }
    }
}

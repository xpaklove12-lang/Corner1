using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace EyeMaze
{
    /// <summary>
    /// 게임을 켜면 가장 먼저 나오는 로고 화면. 로고 영상을 한 번 틀고, 그동안 게임의 파일을 뒤에서 미리 읽는다. 끝나면 다음 씬을 불러온다.
    /// 소리는 영상의 첫 장이 보일 때 함께 시작한다. 어떤 입력도 받지 않는다. 영상을 틀 수 없으면 검은 화면에서 바로 다음 씬으로 넘어간다.
    /// </summary>
    public sealed class LogoIntro : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("로고 영상을 트는 재생기")]
        [SerializeField] private VideoPlayer _player;
        [Tooltip("영상을 보일 그림. 첫 장이 나올 때까지 꺼 둔다")]
        [SerializeField] private RawImage _screen;

        [Header("소리")]
        [Tooltip("로고 영상의 첫 장과 함께 시작하는 소리")]
        [SerializeField] private SoundCue _sound = SoundCue.LogoScreen;

        [Header("씬")]
        [Tooltip("로고 뒤에 불러올 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _nextScene = "Title";
        [Tooltip("로고가 나오는 동안 파일을 미리 읽어 둘 씬 이름들. 위에 적은 것부터 읽는다")]
        [SerializeField] private string[] _readAheadScenes = { "Logo", "Title", "Investigation" };

        [Header("시간")]
        [Tooltip("영상이 이 시간(초) 동안 나아가지 않으면 틀 수 없는 것으로 보고 다음 씬으로 넘어간다")]
        [SerializeField, Min(1f)] private float _stallSeconds = 6f;

        // 마지막으로 본 영상의 장 번호와 그 뒤로 멈춰 있는 시간
        private long _lastFrame = -1;
        private float _stalled;
        private bool _finished;

        // 로고가 나오는 동안 게임 파일을 뒤에서 읽는 것
        private readonly SceneFileReader _reader = new SceneFileReader();

        void Awake()
        {
            // 다른 창을 보는 동안에도 로고가 이어지게 한다.
            Application.runInBackground = true;
            _screen.enabled = false;
            _player.loopPointReached += OnEnded;
            _player.errorReceived += OnFailed;
            // 소리는 멈춘 채로 미리 준비해 두고, 영상의 첫 장이 보일 때 잇는다. 그래야 소리가 화면보다 늦지 않는다.
            GameSound.Play(_sound);
            GameSound.Hold(_sound, true);
            _player.Play();
            // 영상이 든 로고 씬부터 읽어 두면, 큰 파일을 읽는 동안에도 영상이 디스크를 기다리지 않는다.
            _reader.Begin(_readAheadScenes);
        }

        void OnDestroy()
        {
            _player.loopPointReached -= OnEnded;
            _player.errorReceived -= OnFailed;
        }

        void Update()
        {
            if (_finished) return;
            long frame = _player.frame;
            // 첫 장이 나오기 전에 켜면 빈 그림이 보이므로 그때까지는 검은 화면을 둔다.
            if (frame >= 0 && !_screen.enabled)
            {
                _screen.texture = _player.texture;
                _screen.enabled = true;
                GameSound.Hold(_sound, false);
            }
            // 게임을 켜는 동안 길어진 한 프레임이 멈춘 시간으로 세어지지 않게 막는다.
            _stalled = frame != _lastFrame ? 0f : _stalled + Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _lastFrame = frame;
            if (_stalled >= _stallSeconds) LoadNext();
        }

        /// <summary>
        /// 영상이 끝까지 나왔을 때 다음 씬으로 넘어간다.
        /// player는 쓰지 않으며, 다음 씬을 불러온다.
        /// </summary>
        private void OnEnded(VideoPlayer player)
        {
            LoadNext();
        }

        /// <summary>
        /// 영상을 틀 수 없을 때 로고 없이 다음 씬으로 넘어간다.
        /// message를 경고로 남기고, 다음 씬을 불러온다.
        /// </summary>
        private void OnFailed(VideoPlayer player, string message)
        {
            Debug.LogWarning("로고 영상을 틀 수 없어 건너뜁니다: " + message);
            LoadNext();
        }

        /// <summary>
        /// 미리 읽기와 로고 소리를 멈추고 다음 씬을 한 번만 불러온다. 남은 파일은 제목 화면이 다 밝아진 뒤 이어 읽는다.
        /// _nextScene을 사용하며, _finished를 켜고 화면을 검게 둔다.
        /// </summary>
        private void LoadNext()
        {
            if (_finished) return;
            _finished = true;
            _screen.enabled = false;
            _reader.Stop();
            GameSound.Stop(_sound);
            SceneManager.LoadScene(_nextScene);
        }
    }
}

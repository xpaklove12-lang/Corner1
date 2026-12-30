using System;

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 새 게임의 인트로. 1년 전 신문이 한 장씩 놓이고, 1년 뒤 새 상자를 여는 순간 끊겨 수사실로 이어진다.
    /// 화면에 보이는 것은 모두 지금 시각 하나로 정한다.
    /// </summary>
    public sealed class CrowIntro : MonoBehaviour
    {
        /// <summary>화면 밖에서 들어와 씬에 놓인 자리에 멈추는 종이 한 장</summary>
        [Serializable]
        private sealed class Sheet
        {
            [SerializeField] private RectTransform _paper;
            [SerializeField] private CanvasGroup _group;
            [Tooltip("들어오기 시작하는 시각(초)")]
            [SerializeField, Min(0f)] private float _time;
            [Tooltip("놓이는 자리에서 얼마나 떨어진 곳에서 들어오는지")]
            [SerializeField] private Vector2 _entry;
            [Tooltip("들어올 때 더 기울어져 있는 각도")]
            [SerializeField] private float _tilt;
            [Tooltip("종이가 놓일 때 나는 소리의 크기")]
            [SerializeField, Min(0f)] private float _volume = 1f;
            private Vector2 _place;
            private float _angle;

            internal float Time => _time;
            internal float Volume => _volume;

            /// <summary>씬에서 잡은 자리와 각도를 기억한다. _paper를 사용하며, _place와 _angle을 채운다.</summary>
            internal void Prepare()
            {
                _place = _paper.anchoredPosition;
                _angle = _paper.localEulerAngles.z;
            }

            /// <summary>종이를 time 시각의 자리로 맞춘다. time과 놓이는 데 걸리는 seconds를 사용하며, 위치와 각도, 진하기를 바꾼다.</summary>
            internal void Show(float time, float seconds)
            {
                float ratio = Mathf.Clamp01((time - _time) / seconds);
                float left = (1f - ratio) * (1f - ratio) * (1f - ratio);
                _paper.anchoredPosition = _place + _entry * left;
                _paper.localRotation = Quaternion.Euler(0f, 0f, _angle + _tilt * left);
                _group.alpha = Mathf.Clamp01(ratio * 4f);
            }
        }

        /// <summary>손이 지나는 자리 하나</summary>
        [Serializable]
        private struct HandStop
        {
            [Tooltip("지나는 시각(초)")]
            [SerializeField, Min(0f)] private float _time;
            [SerializeField] private Vector2 _position;
            [SerializeField] private float _angle;

            internal float Time => _time;
            internal Vector2 Position => _position;
            internal float Angle => _angle;
        }

        /// <summary>정해진 자리를 차례로 지나는 손 하나</summary>
        [Serializable]
        private sealed class Hand
        {
            [SerializeField] private RectTransform _hand;
            [Tooltip("시각이 이른 것부터 둘 이상 적는다")]
            [SerializeField] private HandStop[] _stops;

            /// <summary>손을 time 시각의 자리로 옮긴다. time과 _stops를 사용하며, _hand의 위치와 각도를 바꾼다.</summary>
            internal void Show(float time)
            {
                int next = 1;
                while (next < _stops.Length - 1 && time > _stops[next].Time) next++;
                HandStop from = _stops[next - 1];
                HandStop to = _stops[next];
                float ratio = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from.Time, to.Time, time));
                _hand.anchoredPosition = Vector2.Lerp(from.Position, to.Position, ratio);
                _hand.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(from.Angle, to.Angle, ratio));
            }
        }

        [Header("신문")]
        [Tooltip("신문 더미 전체. 보이는 동안 천천히 커진다")]
        [SerializeField] private RectTransform _pile;
        [SerializeField] private CanvasGroup _pileGroup;
        [SerializeField] private Sheet[] _sheets;
        [Tooltip("종이 한 장이 놓이는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _landSeconds = 0.45f;
        [Tooltip("신문이 다 사라지는 시각(초)")]
        [SerializeField, Min(0f)] private float _pileEnd = 27.8f;
        [Tooltip("신문 더미가 끝까지 커졌을 때의 크기")]
        [SerializeField, Min(1f)] private float _pileScale = 1.05f;
        [Tooltip("마지막 신문 뒤의 신문들을 어둡게 덮는 그림")]
        [SerializeField] private Image _shade;
        [Tooltip("어두워지기 시작하는 시각(초)")]
        [SerializeField, Min(0f)] private float _shadeTime = 19.2f;
        [SerializeField, Range(0f, 1f)] private float _shadeAlpha = 0.85f;

        [Header("1년 뒤")]
        [SerializeField] private CanvasGroup _year;
        [SerializeField, Min(0f)] private float _yearStart = 28.2f;
        [SerializeField, Min(0f)] private float _yearEnd = 30.2f;

        [Header("상자")]
        [SerializeField] private CanvasGroup _desk;
        [SerializeField, Min(0f)] private float _deskStart = 30.4f;
        [SerializeField] private Hand[] _hands;
        [Tooltip("묶인 끈")]
        [SerializeField] private Graphic _tied;
        [Tooltip("풀린 끈")]
        [SerializeField] private Graphic _loose;
        [Tooltip("끈이 풀리는 시각(초)")]
        [SerializeField, Min(0f)] private float _untieTime = 34f;

        [Header("시작과 끝")]
        [Tooltip("신문, 글, 상자가 나타나고 사라지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.6f;
        [Tooltip("화면을 덮는 검은 그림")]
        [SerializeField] private Image _cover;
        [Tooltip("화면과 소리가 한꺼번에 끊기는 시각(초)")]
        [SerializeField, Min(0f)] private float _cutTime = 37.4f;
        [Tooltip("끊긴 뒤 검은 화면으로 있는 시간(초)")]
        [SerializeField, Min(0f)] private float _blackSeconds = 1.2f;
        [SerializeField] private IntroSkip _skip;
        [Tooltip("건너뛰어 나갈 때 어두워지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _leaveSeconds = 0.6f;
        [Tooltip("끝난 뒤 불러올 씬. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _nextScene = "Investigation";

        [Header("소리")]
        [Tooltip("처음부터 끊길 때까지 깔리는 소리")]
        [SerializeField] private SoundLoop[] _ambiences;
        [Tooltip("종이가 놓일 때 나는 소리")]
        [SerializeField] private SoundCue _paperSound = SoundCue.PhotoTurn;
        [Tooltip("끈이 풀릴 때 나는 소리의 크기")]
        [SerializeField, Min(0f)] private float _untieVolume = 0.6f;

        private readonly SceneFileReader _reader = new SceneFileReader();
        private float _time;
        // 건너뛴 뒤 지난 시간. 건너뛰지 않았으면 음수다.
        private float _leaving = -1f;
        private bool _loading;

        void Awake()
        {
            foreach (Sheet sheet in _sheets) sheet.Prepare();
            Show(0f);
        }

        void Start()
        {
            foreach (SoundLoop loop in _ambiences) GameSound.StartLoop(loop);
            // 끝난 뒤 검은 화면이 길어지지 않게 수사실 파일을 미리 읽어 둔다.
            _reader.Begin(new[] { _nextScene });
        }

        void Update()
        {
            if (_loading) return;
            float before = _time;
            // 씬을 불러오느라 길어진 첫 프레임이 장면을 건너뛰지 않게 한 번에 흐르는 시간을 막는다.
            _time += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Show(_time);
            PlaySounds(before, _time);
            if (_leaving < 0f && _time < _cutTime && _skip.Skipped) Leave();
            if (_leaving >= 0f)
            {
                _leaving += Time.unscaledDeltaTime;
                _cover.color = new Color(0f, 0f, 0f, Mathf.Max(_cover.color.a, _leaving / _leaveSeconds));
            }
            if (_leaving < _leaveSeconds && _time < _cutTime + _blackSeconds) return;
            _loading = true;
            _reader.Stop();
            SceneManager.LoadScene(_nextScene);
        }

        void OnDestroy()
        {
            _reader.Stop();
        }

        /// <summary>
        /// 장면을 time 시각의 모습으로 맞춘다. 앞뒤 어느 시각으로 불러도 같은 모습이 나온다.
        /// time과 Inspector의 시각들을 사용하며, 신문, 글, 상자, 검은 덮개를 바꾼다.
        /// </summary>
        private void Show(float time)
        {
            foreach (Sheet sheet in _sheets) sheet.Show(time, _landSeconds);
            _pile.localScale = Vector3.one * Mathf.Lerp(1f, _pileScale, time / _pileEnd);
            _pileGroup.alpha = Mathf.Clamp01((_pileEnd - time) / _fadeSeconds);
            _shade.color = new Color(0f, 0f, 0f, _shadeAlpha * Mathf.Clamp01((time - _shadeTime) / _fadeSeconds));
            _year.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min(time - _yearStart, _yearEnd - time) / _fadeSeconds);
            _desk.alpha = Mathf.Clamp01((time - _deskStart) / _fadeSeconds);
            foreach (Hand hand in _hands) hand.Show(time);
            _tied.enabled = time < _untieTime;
            _loose.enabled = time >= _untieTime;
            _cover.color = new Color(0f, 0f, 0f, time >= _cutTime ? 1f : 0f);
        }

        /// <summary>
        /// before와 now 사이에 지나간 시각의 소리를 낸다. 종이가 놓이는 소리, 끈이 풀리는 소리, 끝의 정적을 다룬다.
        /// before와 now를 사용하며, 재생 중인 소리와 건너뛰기 안내를 바꾼다.
        /// </summary>
        private void PlaySounds(float before, float now)
        {
            if (_leaving >= 0f) return;
            bool Passed(float time) => before < time && now >= time;
            foreach (Sheet sheet in _sheets)
                if (Passed(sheet.Time)) GameSound.Play(_paperSound, sheet.Volume, true);
            if (Passed(_untieTime)) GameSound.Play(_paperSound, _untieVolume, true);
            if (!Passed(_cutTime)) return;
            _skip.enabled = false;
            StopAmbiences(0f);
        }

        /// <summary>인트로를 그만 보고 나가기 시작한다. _leaveSeconds를 사용하며, _leaving을 바꾸고 나던 소리를 줄인다.</summary>
        private void Leave()
        {
            _leaving = 0f;
            StopAmbiences(_leaveSeconds);
        }

        /// <summary>깔린 소리를 모두 fadeSeconds에 걸쳐 끈다. fadeSeconds와 _ambiences를 사용하며, 재생 중인 소리를 바꾼다.</summary>
        private void StopAmbiences(float fadeSeconds)
        {
            foreach (SoundLoop loop in _ambiences) GameSound.StopLoop(loop, fadeSeconds);
        }
    }
}

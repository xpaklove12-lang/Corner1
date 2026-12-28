using System;

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 크레딧 장면. 아무도 없는 수사실의 창가에서 카메라가 천천히 물러나는 동안 크레딧이 한 장씩 지나가고 등과 소리가 하나씩 꺼진다.
    /// 마지막에 메시지 알림이 울리며 모니터가 켜지고 화면이 끊긴다. 화면에 보이는 것은 모두 지금 시각 하나로 정한다.
    /// </summary>
    public sealed class CreditsRoll : MonoBehaviour
    {
        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private static readonly int Brightness = Shader.PropertyToID("_Brightness");

        /// <summary>한 번에 보이는 크레딧 한 장</summary>
        [Serializable]
        private sealed class Card
        {
            [SerializeField] private CanvasGroup _group;
            [Tooltip("나타나기 시작하는 시각(초)")]
            [SerializeField, Min(0f)] private float _start;
            [Tooltip("다 사라지는 시각(초)")]
            [SerializeField, Min(0f)] private float _end;

            public CanvasGroup Group => _group;
            public float Start => _start;
            public float End => _end;
        }

        /// <summary>함께 꺼지는 등 한 묶음</summary>
        [Serializable]
        private sealed class Lamp
        {
            [SerializeField] private Light[] _lights;
            [Tooltip("켜져 있을 때 스스로 빛나는 등의 모델")]
            [SerializeField] private Renderer[] _bulbs;
            [Tooltip("꺼졌을 때 등의 모델에 씌울 재질. 모델과 같은 순서로 넣는다")]
            [SerializeField] private Material[] _darkMaterials;
            [Tooltip("꺼지기 시작하는 시각(초). 소리도 이때 난다")]
            [SerializeField, Min(0f)] private float _time;
            [Tooltip("꺼지기 시작한 뒤의 시간(초)마다 밝기에 곱하는 배율. 소리의 박자에 맞추고 끝은 0으로 둔다")]
            [SerializeField] private AnimationCurve _brightness = AnimationCurve.Constant(0f, 0f, 0f);
            [SerializeField] private SoundCue _sound;

            private float[] _intensities;
            private Material[] _litMaterials;

            public float Time => _time;
            public SoundCue Sound => _sound;

            /// <summary>켜져 있을 때의 모습을 기억한다. 씬에 저장된 조명 세기와 재질을 읽어 _intensities와 _litMaterials에 넣는다.</summary>
            public void Prepare()
            {
                _intensities = Array.ConvertAll(_lights, light => light.intensity);
                _litMaterials = Array.ConvertAll(_bulbs, bulb => bulb.sharedMaterial);
            }

            /// <summary>time 시각의 밝기로 맞춘다. _time과 _brightness를 사용하며, 조명 세기와 등 모델의 재질을 바꾼다.</summary>
            public void Show(float time)
            {
                float brightness = time < _time ? 1f : _brightness.Evaluate(time - _time);
                for (int i = 0; i < _lights.Length; i++) _lights[i].intensity = _intensities[i] * brightness;
                for (int i = 0; i < _bulbs.Length; i++) _bulbs[i].sharedMaterial = brightness > 0.5f ? _litMaterials[i] : _darkMaterials[i];
            }
        }

        /// <summary>카메라가 정한 시각에 지나는 자리 하나</summary>
        [Serializable]
        private sealed class Stop
        {
            [Tooltip("이 시각의 카메라 자리와 방향")]
            [SerializeField] private Transform _place;
            [Tooltip("지나는 시각(초)")]
            [SerializeField, Min(0f)] private float _time;

            public Vector3 Position => _place.position;
            public float Time => _time;

            /// <summary>방향을 -180도에서 180도 사이의 각으로 준다. _place의 방향을 사용하며, 축마다의 각을 반환한다.</summary>
            public Vector3 Angles
            {
                get
                {
                    Vector3 angles = _place.eulerAngles;
                    return new Vector3(Mathf.DeltaAngle(0f, angles.x), Mathf.DeltaAngle(0f, angles.y), Mathf.DeltaAngle(0f, angles.z));
                }
            }
        }

        /// <summary>처음부터 깔리다가 정한 시각에 사라지는 배경 소리</summary>
        [Serializable]
        private sealed class Ambience
        {
            [SerializeField] private SoundLoop _loop;
            [Tooltip("사라지기 시작하는 시각(초). 화면이 끊기는 시각보다 늦으면 끝까지 깔린다")]
            [SerializeField, Min(0f)] private float _stop;

            public SoundLoop Loop => _loop;
            public float Stop => _stop;
        }

        [Header("크레딧")]
        [SerializeField] private Card[] _cards;
        [Tooltip("한 장이 나타나고 사라지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _cardFadeSeconds = 1.4f;

        [Header("카메라")]
        [SerializeField] private Camera _camera;
        [Tooltip("구도를 잡은 화면 비율에서의 세로 화각(도)")]
        [SerializeField, Range(5f, 100f)] private float _fov = 49f;
        [Tooltip("구도를 잡은 화면 비율(가로 나누기 세로). 이보다 좁은 화면에서는 화각을 넓혀 양옆이 잘리지 않게 한다")]
        [SerializeField, Min(1f)] private float _minAspect = 1.7778f;
        [Tooltip("카메라가 차례로 지나는 자리. 시각이 이른 것부터 둘 이상 적는다")]
        [SerializeField] private Stop[] _path;

        [Header("등")]
        [SerializeField] private Lamp[] _lamps;

        [Header("모니터")]
        [SerializeField] private Renderer _screen;
        [Tooltip("모니터 모델의 재질 가운데 화면이 몇 번째인지. 0부터 센다")]
        [SerializeField, Min(0)] private int _screenMaterial;
        [Tooltip("모니터 앞을 비추는 빛")]
        [SerializeField] private Light _screenLight;
        [Tooltip("메시지가 오기 전의 화면")]
        [SerializeField] private Texture2D _desktop;
        [Tooltip("메시지가 온 화면")]
        [SerializeField] private Texture2D _message;
        [Tooltip("화면이 꺼지는 시각(초)")]
        [SerializeField, Min(0f)] private float _screenOffTime = 40f;
        [Tooltip("메시지 알림이 울리고 화면이 다시 켜지는 시각(초)")]
        [SerializeField, Min(0f)] private float _alertTime = 60f;
        [Tooltip("화면이 켜지고 꺼지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _screenFadeSeconds = 0.35f;

        [Header("시작과 끝")]
        [Tooltip("화면을 덮는 검은 그림")]
        [SerializeField] private Image _cover;
        [Tooltip("처음에 화면이 밝아지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _openSeconds = 4f;
        [Tooltip("화면과 소리가 한꺼번에 끊기는 시각(초)")]
        [SerializeField, Min(0f)] private float _cutTime = 64f;
        [Tooltip("끊긴 뒤 검은 화면으로 있는 시간(초)")]
        [SerializeField, Min(0f)] private float _blackSeconds = 2.5f;
        [SerializeField] private IntroSkip _skip;
        [Tooltip("건너뛰어 나갈 때 어두워지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _leaveSeconds = 0.6f;
        [Tooltip("끝난 뒤 돌아갈 씬")]
        [SerializeField] private string _nextScene = "Title";

        [Header("소리")]
        [SerializeField] private Ambience[] _ambiences;
        [Tooltip("배경 소리 하나가 사라지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0f)] private float _ambienceFadeSeconds = 2f;

        private MaterialPropertyBlock _screenBlock;
        private float _screenIntensity;
        private float _time;
        // 건너뛴 뒤 지난 시간. 건너뛰지 않았으면 음수다.
        private float _leaving = -1f;
        private bool _loading;

        void Awake()
        {
            Prepare();
            Show(0f);
        }

        void Start()
        {
            foreach (Ambience ambience in _ambiences) GameSound.StartLoop(ambience.Loop);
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
            SceneManager.LoadScene(_nextScene);
        }

        /// <summary>
        /// 등과 모니터가 켜져 있을 때의 모습을 기억한다.
        /// 씬에 저장된 조명 세기와 재질을 사용하며, 등 묶음과 _screenIntensity, _screenBlock을 채운다.
        /// </summary>
        private void Prepare()
        {
            foreach (Lamp lamp in _lamps) lamp.Prepare();
            _screenIntensity = _screenLight.intensity;
            _screenBlock = new MaterialPropertyBlock();
        }

        /// <summary>
        /// 장면을 time 시각의 모습으로 맞춘다. 앞뒤 어느 시각으로 불러도 같은 모습이 나온다.
        /// time과 Inspector의 시각들을 사용하며, 카메라, 등, 모니터, 크레딧, 검은 덮개를 바꾼다.
        /// </summary>
        private void Show(float time)
        {
            MoveCamera(time);
            foreach (Lamp lamp in _lamps) lamp.Show(time);
            foreach (Card card in _cards) card.Group.alpha = CardAlpha(card, time);
            ShowScreen(time);
            float dark = time >= _cutTime ? 1f : 1f - Mathf.SmoothStep(0f, 1f, time / _openSeconds);
            _cover.color = new Color(0f, 0f, 0f, dark);
        }

        /// <summary>
        /// 카메라를 time 시각의 자리로 옮긴다. 자리 사이를 끊김 없이 이어 지나고, 첫 자리와 마지막 자리에서는 멈춘다.
        /// time과 _path를 사용하며, _camera의 위치와 방향, 화각을 바꾼다.
        /// </summary>
        private void MoveCamera(float time)
        {
            int next = 1;
            while (next < _path.Length - 1 && time > _path[next].Time) next++;
            Stop from = _path[next - 1];
            Stop to = _path[next];
            float seconds = to.Time - from.Time;
            float ratio = Mathf.Clamp01((time - from.Time) / seconds);
            (Vector3 position, Vector3 angles) leave = Speed(next - 1);
            (Vector3 position, Vector3 angles) arrive = Speed(next);
            _camera.fieldOfView = FitFov();
            _camera.transform.SetPositionAndRotation(
                Between(from.Position, leave.position * seconds, to.Position, arrive.position * seconds, ratio),
                Quaternion.Euler(Between(from.Angles, leave.angles * seconds, to.Angles, arrive.angles * seconds, ratio)));
        }

        /// <summary>지금 화면 비율에서도 구도의 좌우가 다 보이는 세로 화각을 구한다. _fov와 _minAspect, 화면 비율을 사용하며, 화각을 반환한다.</summary>
        private float FitFov()
        {
            float height = Mathf.Max(1f, _minAspect / _camera.aspect);
            float half = _fov * Mathf.Deg2Rad * 0.5f;
            return 2f * Mathf.Atan(Mathf.Tan(half) * height) * Mathf.Rad2Deg;
        }

        /// <summary>index번째 자리를 지나는 빠르기를 구한다. 앞뒤 자리와 시각을 사용하며, 1초에 바뀌는 위치와 각을 반환한다. 양 끝은 0이다.</summary>
        private (Vector3 position, Vector3 angles) Speed(int index)
        {
            if (index == 0 || index == _path.Length - 1) return (Vector3.zero, Vector3.zero);
            Stop before = _path[index - 1];
            Stop after = _path[index + 1];
            float seconds = after.Time - before.Time;
            return ((after.Position - before.Position) / seconds, (after.Angles - before.Angles) / seconds);
        }

        /// <summary>두 값 사이를 양 끝의 빠르기에 맞춰 부드럽게 잇는다. 두 값과 빠르기, 0에서 1 사이의 ratio를 사용하며, 그 사이 값을 반환한다.</summary>
        private static Vector3 Between(Vector3 from, Vector3 leave, Vector3 to, Vector3 arrive, float ratio)
        {
            float square = ratio * ratio;
            float cube = square * ratio;
            return (2f * cube - 3f * square + 1f) * from + (cube - 2f * square + ratio) * leave
                + (3f * square - 2f * cube) * to + (cube - square) * arrive;
        }

        /// <summary>time 시각에 card가 보이는 정도를 구한다. 카드의 시작과 끝, _cardFadeSeconds를 사용하며, 0에서 1 사이 값을 반환한다.</summary>
        private float CardAlpha(Card card, float time)
        {
            float edge = Mathf.Min(time - card.Start, card.End - time) / _cardFadeSeconds;
            return Mathf.SmoothStep(0f, 1f, edge);
        }

        /// <summary>
        /// 모니터를 time 시각의 화면으로 맞춘다. 꺼지기 전에는 바탕 화면, 알림 뒤에는 메시지가 온 화면이 켜져 있다.
        /// time과 두 시각을 사용하며, 모니터의 그림과 밝기, 모니터 빛의 세기를 바꾼다.
        /// </summary>
        private void ShowScreen(float time)
        {
            bool woken = time >= _alertTime;
            float brightness = woken
                ? Mathf.Clamp01((time - _alertTime) / _screenFadeSeconds)
                : 1f - Mathf.Clamp01((time - _screenOffTime) / _screenFadeSeconds);
            _screenBlock.SetTexture(MainTex, woken ? _message : _desktop);
            _screenBlock.SetFloat(Brightness, brightness);
            _screen.SetPropertyBlock(_screenBlock, _screenMaterial);
            _screenLight.intensity = _screenIntensity * brightness;
        }

        /// <summary>
        /// before와 now 사이에 지나간 시각의 소리를 낸다. 등이 꺼지는 소리, 배경 소리의 사라짐, 메시지 알림, 끝의 정적을 다룬다.
        /// before와 now를 사용하며, 재생 중인 소리를 바꾼다.
        /// </summary>
        private void PlaySounds(float before, float now)
        {
            if (_leaving >= 0f) return;
            bool Passed(float time) => before < time && now >= time;
            foreach (Lamp lamp in _lamps)
                if (Passed(lamp.Time)) GameSound.Play(lamp.Sound);
            foreach (Ambience ambience in _ambiences)
                if (Passed(ambience.Stop)) GameSound.StopLoop(ambience.Loop, _ambienceFadeSeconds);
            if (Passed(_alertTime)) GameSound.Play(SoundCue.ChatArrive);
            if (Passed(_cutTime))
            {
                _skip.enabled = false;
                StopAmbiences(0f);
            }
        }

        /// <summary>크레딧을 그만 보고 나가기 시작한다. 등의 소리와 _leaveSeconds를 사용하며, _leaving을 바꾸고 나던 소리를 멈춘다.</summary>
        private void Leave()
        {
            _leaving = 0f;
            foreach (Lamp lamp in _lamps) GameSound.Stop(lamp.Sound);
            StopAmbiences(_leaveSeconds);
        }

        /// <summary>배경 소리를 모두 fadeSeconds에 걸쳐 끈다. fadeSeconds와 _ambiences를 사용하며, 재생 중인 소리를 바꾼다.</summary>
        private void StopAmbiences(float fadeSeconds)
        {
            foreach (Ambience ambience in _ambiences) GameSound.StopLoop(ambience.Loop, fadeSeconds);
        }
    }
}

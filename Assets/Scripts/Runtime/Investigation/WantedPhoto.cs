using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>용의자가 찍힌 사진 전체를 보이다가, 스캔 단추를 누르면 얼굴까지 단계별로 확대하고, 위에서 아래로 훑으며 선명하게, 이어서 밝게 가공한다. 끝나면 스캔 띠를 쓸 수 있게 한다. 어두운 사진에 붙인다.</summary>
    [RequireComponent(typeof(RawImage), typeof(WantedScanBand))]
    public sealed class WantedPhoto : MonoBehaviour
    {
        // 프레임이 길어도 과정을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;

        private static readonly int BLUR = Shader.PropertyToID("_Blur");
        private static readonly int GLARE = Shader.PropertyToID("_Glare");

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;

        [Header("시작")]
        [Tooltip("확대와 가공을 시작하는 단추. 누르면 사라진다")]
        [SerializeField] private GameObject _scanButton;

        [Header("확대")]
        [Tooltip("얼굴까지 나누어 확대하는 횟수")]
        [SerializeField, Min(1)] private int _zoomSteps = 5;
        [Tooltip("한 번 확대하고 머무는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _zoomStepSeconds = 0.28f;
        [Tooltip("다 확대했을 때 사진이 흐린 정도. 확대할수록 이 값에 가까워진다")]
        [SerializeField, Range(0f, 0.2f)] private float _zoomBlur = 0.03f;

        [Header("가공")]
        [Tooltip("선명하게, 밝게 하는 과정을 각각 시작하기 전에 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _pauseSeconds = 0.35f;
        [Tooltip("사진을 위에서 아래까지 한 번 훑는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _passSeconds = 1.1f;
        [Tooltip("가공을 마친 사진의 밝기. 0이면 원본과 같다. 너무 높이면 스캔하지 않아도 얼굴이 보인다")]
        [SerializeField, Range(0f, 2f)] private float _brightness = 0.35f;

        private RawImage _photo;
        private WantedScanBand _band;
        private Material _photoMaterial;
        private Material _passMaterial;
        private bool _started;
        private float _elapsed;

        // 몽타주 창이 정한 사진. 정하지 않았으면 오늘의 사진을 쓴다.
        private WantedList _list;

        private WantedList List => _list ? _list : _calendar.Today.WantedList;
        /// <summary>확대와 가공을 마쳤는지</summary>
        internal bool Ready { get; private set; }

        /// <summary>확대와 가공을 마쳤을 때 알린다.</summary>
        internal event Action Finished;

        void Awake()
        {
            _photo = GetComponent<RawImage>();
            _band = GetComponent<WantedScanBand>();
            // 가공 중인 사진만 바뀌도록 다른 사진과 함께 쓰는 재질을 복사해 쓴다.
            _photoMaterial = new Material(_photo.material);
            _passMaterial = new Material(_photo.material);
            _photo.material = _photoMaterial;
            Restart();
        }

        /// <summary>확대할 사진이 든 자료 list를 _list에 정한다. 이미 다른 사진을 보이던 중이면 처음부터 다시 보인다.</summary>
        internal void Load(WantedList list)
        {
            if (_list == list) return;
            _list = list;
            if (_photo) Restart();
        }

        /// <summary>_list의 사진을 처음 상태로 되돌린다. 스캔하지 않는 사진이면 얼굴을 바로 크게 보이고 Ready를 켠 뒤 Finished로 알린다.</summary>
        private void Restart()
        {
            _photo.texture = List.Photo;
            _started = false;
            _elapsed = 0f;
            _band.enabled = false;
            Ready = !List.NeedsScan;
            _scanButton.SetActive(!Ready);
            if (!Ready)
            {
                Draw();
                return;
            }
            _photo.color = List.View;
            Develop(_photoMaterial, 0f, 0f);
            _band.Reveal(List.Photo, List.View, _passMaterial, 0f);
            Finished?.Invoke();
        }

        void OnEnable()
        {
            if (!Ready) Draw();
        }

        void Update()
        {
            if (!_started || Ready) return;
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP);
            Draw();
        }

        void OnDestroy()
        {
            Destroy(_photoMaterial);
            Destroy(_passMaterial);
        }

        /// <summary>스캔 단추를 누르면 단추를 숨기고 확대와 가공을 시작한다.</summary>
        public void Scan()
        {
            _started = true;
            _scanButton.SetActive(false);
        }

        /// <summary>흐른 시간 _elapsed에 맞춰 사진의 확대와 가공 정도를 그린다. 시작하기 전에는 사진 전체를 보이고, 모든 과정이 지났으면 마무리한다.</summary>
        private void Draw()
        {
            int step = _started ? Mathf.Min(_zoomSteps, Mathf.FloorToInt(_elapsed / _zoomStepSeconds) + 1) : 0;
            float zoomed = (float)step / _zoomSteps;
            float time = _elapsed - _zoomSteps * _zoomStepSeconds;
            float cycle = _pauseSeconds + _passSeconds;
            if (time >= cycle * 2f)
            {
                Finish();
                return;
            }

            _photo.color = List.ViewAt(zoomed);
            bool brightening = time >= cycle;
            Develop(_photoMaterial, brightening ? 0f : _zoomBlur * zoomed, 0f);
            Develop(_passMaterial, 0f, brightening ? _brightness : 0f);
            float pass = (brightening ? time - cycle : time) - _pauseSeconds;
            _band.Reveal(List.Photo, List.View, _passMaterial, Mathf.Clamp01(pass / _passSeconds));
        }

        /// <summary>재질 material로 그리는 사진의 흐린 정도 blur와 밝기 brightness를 바꾼다.</summary>
        private static void Develop(Material material, float blur, float brightness)
        {
            material.SetFloat(BLUR, blur);
            material.SetFloat(GLARE, brightness);
        }

        /// <summary>가공을 마친 사진을 남기고 스캔 띠를 켠 뒤 Finished로 알린다. 다시 열어도 과정을 되풀이하지 않게 Ready를 켠다.</summary>
        private void Finish()
        {
            Ready = true;
            _photo.color = List.View;
            Develop(_photoMaterial, 0f, _brightness);
            _band.enabled = true;
            _band.Show(List.ScannedPhoto, List.View);
            _band.ResetPlace();
            Finished?.Invoke();
        }
    }
}

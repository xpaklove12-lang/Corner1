using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>작업 표시줄의 스피커로 여닫는 소리 조절 칸. 설정 창의 전체 음량과 같은 값을 바꾼다.</summary>
    public sealed class DesktopVolume : MonoBehaviour
    {
        [Header("스피커")]
        [SerializeField] private Button _button;
        [SerializeField] private Image _speaker;
        [SerializeField] private Sprite _soundOn;
        [SerializeField] private Sprite _soundOff;

        [Header("조절 칸")]
        [SerializeField] private GameObject _panel;
        [Tooltip("설정 창과 같은 단계로 움직이게 정수만 쓰고, 최댓값을 단계 수로 둔다")]
        [SerializeField] private CrtSlider _slider;
        [Tooltip("소리를 껐을 때만 보이는 체크 표시")]
        [SerializeField] private GameObject _muteCheck;

        private float _shown = -1f;

        internal Button Speaker => _button;
        internal bool IsOpen => _panel.activeSelf;

        void OnEnable()
        {
            _slider.onValueChanged.AddListener(SetVolume);
            _slider.Released += PlaySample;
        }

        void OnDisable()
        {
            _slider.onValueChanged.RemoveListener(SetVolume);
            _slider.Released -= PlaySample;
        }

        void LateUpdate()
        {
            // 설정 창에서 전체 음량을 바꿔도 스피커 그림과 막대가 따라간다.
            float volume = SoundVolume.Get(SoundChannel.Master);
            if (volume != _shown) Show(volume);
        }

        /// <summary>조절 칸이 닫혀 있으면 모든 창 위에 열고, 열려 있으면 닫는다.</summary>
        internal void Toggle()
        {
            _panel.SetActive(!_panel.activeSelf);
            BringToFront();
        }

        /// <summary>조절 칸을 닫는다. 정한 소리 크기는 그대로다.</summary>
        internal void Close() => _panel.SetActive(false);

        /// <summary>새 창이 앞으로 와도 조절 칸이 가리지 않게 맨 위로 옮긴다.</summary>
        internal void BringToFront() => _panel.transform.SetAsLastSibling();

        /// <summary>소리를 끄거나, 꺼져 있으면 끄기 전 크기로 되돌린다.</summary>
        public void ToggleMute() => SoundVolume.ToggleMute();

        /// <summary>막대에서 고른 단계 step을 전체 음량으로 저장하고 바로 들리게 한다.</summary>
        private void SetVolume(float step) => SoundVolume.Set(SoundChannel.Master, step / _slider.maxValue);

        /// <summary>전체 음량 volume에 맞춰 막대와 체크 표시, 스피커 그림을 바꾼다.</summary>
        private void Show(float volume)
        {
            _shown = volume;
            _slider.SetValueWithoutNotify(volume * _slider.maxValue);
            _muteCheck.SetActive(volume <= 0f);
            _speaker.sprite = volume <= 0f ? _soundOff : _soundOn;
        }

        /// <summary>막대를 놓은 순간 바뀐 크기를 귀로 알 수 있게 단추 소리를 한 번 낸다.</summary>
        private void PlaySample() => GameSound.Play(SoundCue.DeskClick);
    }
}

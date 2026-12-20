using UnityEngine;

namespace EyeMaze
{
    /// <summary>대답을 기다리는 동안에도 창가의 바람과 먼 새소리를 독립적으로 반복한다.</summary>
    public sealed class DreamSound : MonoBehaviour
    {
        [Header("창가 환경음")]
        [SerializeField] private AudioSource _window;
        [SerializeField] private AudioSource _birds;
        [SerializeField, Range(0f, 1f)] private float _windowLevel = 0.91f;
        [SerializeField, Range(0f, 1f)] private float _birdLevel = 0.69f;

        void OnEnable()
        {
            _window.volume = 0f;
            _birds.volume = 0f;
            _window.Play();
            _birds.Play();
        }

        void OnDisable()
        {
            _window.Stop();
            _birds.Stop();
        }

        /// <summary>
        /// 장면 전체의 fade와 새소리 비율 birds에 전체 및 환경음 설정을 반영해 두 트랙의 크기를 바꾼다.
        /// </summary>
        public void Mix(float fade, float birds)
        {
            float level = SoundVolume.Get(SoundChannel.Master) * SoundVolume.Get(SoundChannel.Ambience) * fade;
            _window.volume = level * _windowLevel;
            _birds.volume = level * _birdLevel * birds;
        }
    }
}

using UnityEngine;
using UnityEngine.Playables;

namespace EyeMaze
{
    /// <summary>
    /// 타임라인을 정한 초당 횟수로 끊어 재생하고, 그때만 도트 화면 카메라가 그리게 한다.
    /// 카메라가 낮은 해상도 텍스처에 그리므로 도트 크기와 움직임이 화면 전체에서 같다. 한 칸 사이에는 텍스처에 앞 그림이 남는다.
    /// </summary>
    [RequireComponent(typeof(PlayableDirector))]
    public class SteppedTimeline : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("낮은 해상도 텍스처에 도트 화면을 그리는 카메라")]
        [SerializeField] private Camera _pixelCamera;

        [Header("재생")]
        [Tooltip("초당 그림이 바뀌는 횟수. 그림들이 이 값에 맞춰 만들어져 있다")]
        [SerializeField, Range(1, 60)] private int _stepsPerSecond = 12;

        private PlayableDirector _director;
        private float _time;
        private int _step = -1;

        /// <summary>타임라인을 끝까지 재생했는지</summary>
        public bool Finished => _time >= _director.duration;
        /// <summary>지금까지 재생한 시간(초)</summary>
        public float CurrentTime => _time;

        void Awake()
        {
            _director = GetComponent<PlayableDirector>();
            _director.timeUpdateMode = DirectorUpdateMode.Manual;
            _director.Play();
        }

        void Update()
        {
            // 씬을 불러오느라 길어진 첫 프레임 때문에 앞부분을 건너뛰지 않게 한다.
            if (_step >= 0) _time += Time.deltaTime;
            int step = Mathf.FloorToInt(Mathf.Min(_time, (float)_director.duration) * _stepsPerSecond);
            bool changed = step != _step;
            _pixelCamera.enabled = changed;
            if (changed) ShowStep(step);
        }

        /// <summary>
        /// 타임라인을 step번째 칸의 시각으로 옮겨 그 순간의 그림을 만든다.
        /// step과 _stepsPerSecond를 사용하며, _step과 타임라인의 시각을 바꾼다.
        /// </summary>
        private void ShowStep(int step)
        {
            _step = step;
            // 칸의 경계에서 앞 칸 그림이 잡히지 않도록 칸 안쪽 시각을 쓴다. 끝을 넘기면 처음 상태로 돌아가므로 끝 바로 앞에서 멈춘다.
            double time = (step + 0.25) / _stepsPerSecond;
            _director.time = System.Math.Min(time, _director.duration - 0.001);
            _director.Evaluate();
        }
    }
}

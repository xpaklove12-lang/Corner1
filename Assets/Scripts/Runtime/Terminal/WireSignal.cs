using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기와 터미널을 이은 전선 위로 흘러가는 빛. 판독기가 읽은 단서가 터미널로 갈 때와, 터미널에서 적은 이름이 판독기로 갈 때 재생한다.
    /// 전선을 따라 놓은 자리들을 차례로 지나고, 뒤따르는 점은 조금씩 늦게 간다.
    /// </summary>
    public class WireSignal : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("전선을 따라 판독기 쪽부터 놓은 자리들")]
        [SerializeField] private Transform[] _points = new Transform[0];
        [Tooltip("흘러가는 점들. 앞의 것이 앞장선다")]
        [SerializeField] private SpriteRenderer[] _lights = new SpriteRenderer[0];

        [Header("움직임")]
        [Tooltip("앞장선 점이 전선 끝까지 가는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _seconds = 0.9f;
        [Tooltip("뒤따르는 점이 늦게 출발하는 간격(초)")]
        [SerializeField, Min(0f)] private float _gap = 0.12f;
        [Tooltip("흘러가는 횟수")]
        [SerializeField, Min(1)] private int _repeats = 2;
        [Tooltip("점이 딱 맞춰 서는 도트 하나의 크기. 0이면 부드럽게 움직인다")]
        [SerializeField, Min(0f)] private float _dot = 0.0625f;

        private bool _playing;
        // 터미널에서 판독기 쪽으로 거꾸로 흐르는지
        private bool _backward;
        private float _time;

        /// <summary>빛이 흘러가는 중인지</summary>
        public bool IsPlaying => _playing;

        /// <summary>점들이 모두 끝까지 가는 데 걸리는 시간</summary>
        private float RunSeconds => _seconds + _gap * (_lights.Length - 1);

        void Awake() => HideLights();

        void Update()
        {
            if (!_playing) return;
            _time += Time.deltaTime;
            if (_time >= RunSeconds * _repeats)
            {
                _playing = false;
                HideLights();
                return;
            }
            float run = Mathf.Repeat(_time, RunSeconds);
            for (int i = 0; i < _lights.Length; i++)
            {
                float part = (run - _gap * i) / _seconds;
                _lights[i].enabled = part >= 0f && part <= 1f;
                if (_lights[i].enabled) _lights[i].transform.localPosition = PlaceAt(_backward ? 1f - part : part);
            }
        }

        /// <summary>
        /// 빛을 처음부터 흘려보낸다.
        /// toReader(터미널에서 판독기로 흐를지)를 사용하며, _playing과 _backward, _time을 바꾼다.
        /// </summary>
        public void Play(bool toReader = false)
        {
            _backward = toReader;
            _playing = true;
            _time = 0f;
        }

        /// <summary>
        /// 전선 위의 한 자리를 구하고 도트에 맞춘다.
        /// part(전선 처음이 0, 끝이 1)와 _points, _dot을 사용하며, 이 오브젝트 기준의 자리를 반환한다.
        /// </summary>
        private Vector3 PlaceAt(float part)
        {
            float along = part * (_points.Length - 1);
            int index = Mathf.Min(Mathf.FloorToInt(along), _points.Length - 2);
            Vector3 place = Vector3.Lerp(_points[index].localPosition, _points[index + 1].localPosition, along - index);
            if (_dot <= 0f) return place;
            return new Vector3(Mathf.Round(place.x / _dot) * _dot, Mathf.Round(place.y / _dot) * _dot, place.z);
        }

        /// <summary>
        /// 점들을 모두 끈다.
        /// _lights를 사용하며, 점들이 보이는지를 바꾼다.
        /// </summary>
        private void HideLights()
        {
            foreach (SpriteRenderer dot in _lights) dot.enabled = false;
        }
    }
}

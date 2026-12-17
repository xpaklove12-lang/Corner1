using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 새 스테이지가 나타나는 장면의 시간과 순서. 동공 테두리가 먼저 뛰며 생기고, 동공에서 나온 길이 갈림길마다 갈라지며 바깥까지 그어진 뒤, 플레이어의 선이 눈 가장자리에서 들어온다.
    /// 그리는 일은 IrisStrokeView가 하고, 여기서는 지금 무엇이 얼마나 보여야 하는지만 알려 준다.
    /// </summary>
    [Serializable]
    public class IrisStrokeAppear
    {
        [Tooltip("동공 테두리가 생기며 뛰는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _coreSeconds = 0.7f;
        [Tooltip("동공 테두리가 뛰는 횟수")]
        [SerializeField, Min(1)] private int _coreBeats = 2;
        [Tooltip("뛸 때 동공 테두리가 굵어지는 배율")]
        [SerializeField, Min(1f)] private float _coreBeatWidth = 2.5f;
        [Tooltip("길이 동공에서 시작해 모두 그어지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _drawSeconds = 1.5f;
        [Tooltip("길이 다 그어진 뒤 플레이어의 선이 들어오는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _strokeSeconds = 0.4f;
        [Tooltip("길이 닿은 점이 다 커지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _pointSeconds = 0.25f;

        private IrisStrokeBoard _board;
        private IrisStrokeView _view;
        // 갈림길마다 동공에서 길을 따라 잰 거리와, 마지막 길이 끝나는 거리
        private float[] _distances = new float[0];
        private float _longest;
        private float _time;

        /// <summary>나타나는 장면이 이어지는 중인지</summary>
        public bool IsPlaying => _time < StrokeStart + _strokeSeconds;
        /// <summary>동공 테두리가 보이는 정도 (0~1)</summary>
        public float CoreAmount => Mathf.Clamp01(2f * _time / _coreSeconds);
        /// <summary>동공 테두리의 굵기 배율. 뛰지 않을 때는 1이다</summary>
        public float CoreWidth
        {
            get
            {
                if (_time >= _coreSeconds) return 1f;
                float beat = Mathf.Sin(Mathf.PI * _time / _coreSeconds * _coreBeats);
                return Mathf.Lerp(1f, _coreBeatWidth, beat * beat);
            }
        }
        /// <summary>플레이어의 선이 들어온 정도 (0~1)</summary>
        public float StrokeAmount => Mathf.SmoothStep(0f, 1f, (_time - StrokeStart) / _strokeSeconds);
        // 플레이어의 선이 들어오기 시작하는 시각
        private float StrokeStart => _coreSeconds + _drawSeconds;

        /// <summary>
        /// 장면을 처음부터 시작하고 동공이 뛰는 소리를 낸다.
        /// 판 board와 길이를 잴 그림 view를 사용하며, _distances, _longest, _time을 바꾼다.
        /// </summary>
        public void Begin(IrisStrokeBoard board, IrisStrokeView view)
        {
            _board = board;
            _view = view;
            _time = 0f;
            Measure();
            GameSound.Play(SoundCue.PupilBeat);
        }

        /// <summary>
        /// 장면 시간을 흘린다. 길이 새 층에 처음 닿을 때와 플레이어의 선이 들어올 때 소리를 낸다.
        /// 지난 시간 seconds를 사용하며, _time을 바꾼다.
        /// </summary>
        public void Tick(float seconds)
        {
            float before = _time;
            _time += seconds;
            for (int ring = 0; ring < _board.RingOf(_board.Pupil); ring++)
            {
                if (Passed(before, TimeAt(RingDistance(ring)))) GameSound.Play(SoundCue.LayerForm);
            }
            if (Passed(before, StrokeStart)) GameSound.Play(SoundCue.SoulAppear);
        }

        /// <summary>
        /// 길 하나가 그어진 정도를 구한다. 길은 동공에서 가까운 끝에서 먼 끝으로 그어진다.
        /// a, b와 장면 시간을 사용하며, 그어진 정도(0~1)를 반환하고 그어지기 시작하는 끝을 from에, 반대 끝을 to에 담는다.
        /// </summary>
        public float LinkAmount(int a, int b, out int from, out int to)
        {
            bool swap = _distances[b] < _distances[a];
            from = swap ? b : a;
            to = swap ? a : b;
            float start = TimeAt(_distances[from]);
            return Mathf.Clamp01((_time - start) / (TimeAt(_distances[from] + _view.LinkLength(a, b)) - start));
        }

        /// <summary>
        /// 길이 갈림길에 닿은 뒤 그 자리의 점이 커진 정도를 구한다.
        /// index와 장면 시간을 사용하며, 커진 정도(0~1)를 반환한다.
        /// </summary>
        public float SpotAmount(int index) => Mathf.SmoothStep(0f, 1f, (_time - TimeAt(_distances[index])) / _pointSeconds);

        /// <summary>
        /// 길을 따라 온 거리를 장면 시각으로 바꾼다.
        /// distance와 _longest, 시간 설정을 사용하며, 장면 시작부터의 초를 반환한다.
        /// </summary>
        private float TimeAt(float distance) => _coreSeconds + _drawSeconds * distance / _longest;

        /// <summary>
        /// 이번에 흘린 시간 동안 시각 at을 지났는지 확인한다.
        /// 흘리기 전 시각 before와 _time을 사용하며, 지났으면 true를 반환한다.
        /// </summary>
        private bool Passed(float before, float at) => before < at && _time >= at;

        /// <summary>
        /// 길이 한 층에 처음 닿는 거리를 구한다.
        /// ring과 _distances를 사용하며, 그 층에서 가장 가까운 갈림길의 거리를 반환한다.
        /// </summary>
        private float RingDistance(int ring)
        {
            float nearest = float.MaxValue;
            for (int sector = 0; sector < _board.Sectors; sector++) nearest = Mathf.Min(nearest, _distances[ring * _board.Sectors + sector]);
            return nearest;
        }

        /// <summary>
        /// 동공에서 갈림길마다 길을 따라 가장 짧은 거리를 잰다. 동공과 이어지지 않은 길은 가운데에서 곧게 잰 거리에서 시작한다.
        /// _board와 _view를 사용하며, _distances와 _longest를 바꾼다.
        /// </summary>
        private void Measure()
        {
            _distances = new float[_board.Pupil + 1];
            for (int i = 0; i < _distances.Length; i++) _distances[i] = float.MaxValue;
            // 번호가 클수록 안쪽이라, 이어지지 않은 길도 안쪽부터 시작한다.
            for (int seed = _board.Pupil; seed >= 0; seed--)
            {
                if (_distances[seed] < float.MaxValue) continue;
                _distances[seed] = seed == _board.Pupil ? 0f : _view.SpotPosition(seed).magnitude - _view.PupilRadius;
                Spread(seed);
            }

            _longest = 0f;
            for (int a = 0; a < _distances.Length; a++)
            {
                foreach (int b in _board.Links(a)) _longest = Mathf.Max(_longest, Mathf.Min(_distances[a], _distances[b]) + _view.LinkLength(a, b));
            }
        }

        /// <summary>
        /// 거리가 정해진 갈림길에서 이어진 갈림길로 거리를 퍼뜨린다. 더 짧은 길이 있으면 그 거리로 고친다.
        /// from과 길의 길이를 사용하며, _distances를 바꾼다.
        /// </summary>
        private void Spread(int from)
        {
            foreach (int to in _board.Links(from))
            {
                float distance = _distances[from] + _view.LinkLength(from, to);
                if (distance >= _distances[to]) continue;
                _distances[to] = distance;
                Spread(to);
            }
        }
    }
}

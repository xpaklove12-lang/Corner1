using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>출동 직후 텔레비전 속보와 두 신문 지면을 차례로 겹쳐 보여 준다.</summary>
    public sealed class CaseBulletins : MonoBehaviour
    {
        [Serializable]
        private sealed class Shot
        {
            [SerializeField] private CanvasGroup _layer;
            [SerializeField] private RectTransform _subject;
            [SerializeField] private RectTransform _accent;
            [SerializeField] private Vector2 _entry;
            [SerializeField] private Vector2 _drift;
            [SerializeField] private float _tilt;
            [SerializeField, Min(.1f)] private float _scale = 1.04f;
            [SerializeField, Min(1f)] private float _hold = 5f;
            private Vector2 _origin;
            private Quaternion _angle;
            private Vector3 _baseSize;
            private Vector3 _accentSize;

            internal float Hold => _hold;

            /// <summary>씬에서 편집한 위치, 각도와 크기를 지면 연출의 기준으로 저장한다.</summary>
            internal void Cache()
            {
                _origin = _subject.anchoredPosition;
                _angle = _subject.localRotation;
                _baseSize = _subject.localScale;
                _accentSize = _accent.localScale;
            }

            /// <summary>장면 경과 시간 time과 겹침 시간 fade에 맞춰 불투명도, 지면 움직임과 강조선을 바꾼다.</summary>
            internal void Sample(float time, float fade)
            {
                float enter = Mathf.SmoothStep(0f, 1f, time / fade);
                float movement = Mathf.Clamp01(time / (2f * fade + Hold));
                _layer.alpha = enter;
                _subject.anchoredPosition = _origin + _entry * (1f - enter) + _drift * movement;
                _subject.localRotation = _angle * Quaternion.Euler(0f, 0f, _tilt * (1f - enter));
                _subject.localScale = _baseSize * Mathf.Lerp(1f, _scale, movement);
                float reveal = Mathf.SmoothStep(0f, 1f, (time - fade * .82f) / (fade * .68f));
                _accent.localScale = Vector3.Scale(_accentSize, new Vector3(reveal, 1f, 1f));
            }
        }

        [Header("출동 보도")]
        [SerializeField] private DispatchReport _report;
        [SerializeField] private CanvasGroup _screen;
        [SerializeField] private Shot[] _shots;
        [SerializeField, Min(.2f)] private float _delay = 1.7f;
        [SerializeField, Min(.2f)] private float _overlap = 1.85f;
        [SerializeField, Min(.1f)] private float _returnTime = .55f;
        private float _start;
        private bool _returned;

        void Awake()
        {
            foreach (Shot shot in _shots) shot.Cache();
        }

        /// <summary>출동 시각부터 연출을 시작하고 모든 보도 장면을 첫 프레임으로 되돌린다.</summary>
        internal void Play()
        {
            gameObject.SetActive(true);
            _returned = false;
            _start = Time.unscaledTime + _delay;
            _screen.alpha = 1f;
            foreach (Shot shot in _shots) shot.Sample(0, _overlap);
        }

        void Update()
        {
            float time = Time.unscaledTime - _start;
            foreach (Shot shot in _shots)
            {
                shot.Sample(time, _overlap);
                time -= _overlap + shot.Hold;
            }
            if (time < 0f) return;
            if (!_returned)
            {
                _returned = true;
                _report.ReturnToChat();
            }
            _screen.alpha = 1f - Mathf.SmoothStep(0f, 1f, time / _returnTime);
            if (time >= _returnTime) gameObject.SetActive(false);
        }
    }
}

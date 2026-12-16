using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 렌즈 안의 초점. 흐릿하게 시작해 초점이 맞으며 또렷해지고, 떠날 때 다시 흐려진다. 초점을 맞추거나 흐리는 때는 화면 흐름이 정한다.
    /// </summary>
    public class LensFocus : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("렌즈 안만 따로 찍는 카메라. 흐린 동안에만 켜진다")]
        [SerializeField] private Camera _camera;
        [Tooltip("찍은 렌즈 안을 흐리게 덮어 그리는 그림. 셰이더가 이 그림의 불투명도를 흐린 정도로 읽는다")]
        [SerializeField] private RawImage _view;

        [Header("초점")]
        [Tooltip("초점이 맞는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _focusSeconds = 2f;
        [Tooltip("초점이 맞는 동안의 흐린 정도. 가로는 지난 정도, 세로는 1이면 가장 흐리고 0이면 또렷하다. 중간쯤에서 뿌연 빛이 번진다")]
        [SerializeField] private AnimationCurve _focusCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
        [Tooltip("다시 흐려지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _blurSeconds = 1.2f;

        private float _t;
        private bool _focusing;

        /// <summary>렌즈 안이 다 흐려졌는지</summary>
        public bool IsBlurred => _t <= 0f;
        /// <summary>초점이 다 맞아 렌즈 안이 또렷한지</summary>
        public bool IsFocused => _t >= 1f;

        void Awake() => Paint();

        void Update()
        {
            float target = _focusing ? 1f : 0f;
            if (_t == target) return;
            _t = Mathf.MoveTowards(_t, target, Time.deltaTime / (_focusing ? _focusSeconds : _blurSeconds));
            Paint();
        }

        /// <summary>
        /// 초점을 맞추거나 흐리기 시작한다.
        /// focused를 사용하며, _focusing을 바꾼다.
        /// </summary>
        public void SetFocused(bool focused) => _focusing = focused;

        /// <summary>
        /// 렌즈 안을 지금 흐린 정도로 그리고, 초점이 다 맞으면 찍는 카메라와 그림을 끈다.
        /// _t, _focusing, _focusCurve를 사용하며, _camera와 _view의 표시 여부와 _view의 불투명도를 바꾼다.
        /// </summary>
        private void Paint()
        {
            float blur = _focusing ? Mathf.Clamp01(_focusCurve.Evaluate(_t)) : Mathf.SmoothStep(1f, 0f, _t);
            bool show = _t < 1f;
            _camera.enabled = show;
            _view.enabled = show;
            Color color = _view.color;
            color.a = blur;
            _view.color = color;
        }
    }
}

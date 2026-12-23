using UnityEngine;
using UnityEngine.Rendering;

namespace EyeMaze
{
    /// <summary>기존 장비의 렌즈에 적용할 확대 상태와 투영 배율을 관리한다.</summary>
    public sealed class IrisScope : MonoBehaviour
    {
        [Header("렌즈 확대")]
        [SerializeField] private Volume _lensFocus;
        [SerializeField, Min(.1f)] private float _zoomSeconds = .74f;
        [SerializeField, Range(.5f, 1f)] private float _lensFill = .8f;
        private float _zoom;
        private bool _open;

        internal bool InScope => _open || _zoom > 0f;
        internal bool IsZooming => _open ? _zoom < 1f : _zoom > 0f;

        /// <summary>기존 렌즈를 향해 카메라가 접근하도록 확대 목표를 설정한다.</summary>
        internal void Open() => _open = true;

        /// <summary>현재 고리 위치를 유지하고 카메라의 목표를 원래 책상 구도로 돌린다.</summary>
        internal void Close() => _open = false;

        /// <summary>장비 시점에서 벗어날 때 진행 중인 확대와 축소 상태를 해제한다.</summary>
        internal void ResetZoom()
        {
            _open = false;
            _zoom = 0f;
            _lensFocus.weight = 0f;
        }

        /// <summary>이동 시간을 반영해 렌즈의 투영 왜곡을 줄이고 화면 점유율과 진행률을 반환한다.</summary>
        internal (float fill, float progress) Advance()
        {
            _zoom = Mathf.MoveTowards(_zoom, _open ? 1f : 0f, Time.unscaledDeltaTime / _zoomSeconds);
            float t = Mathf.SmoothStep(0f, 1f, _zoom);
            _lensFocus.weight = t;
            return (_lensFill, t);
        }
    }
}

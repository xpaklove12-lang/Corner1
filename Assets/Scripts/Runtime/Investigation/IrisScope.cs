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
        internal float LensFill => _lensFill;

        /// <summary>장비로 접근하는 진행률 progress에 초점을 맞추고 도착 즉시 렌즈를 조작할 수 있게 한다.</summary>
        internal void FollowApproach(float progress)
        {
            _open = true;
            _zoom = Mathf.Clamp01(progress);
            _lensFocus.weight = _zoom;
        }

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

        /// <summary>경과 시간에 따라 수동 확대와 축소의 초점 강도를 바꾸고 카메라 보간 비율을 반환한다.</summary>
        internal float Advance()
        {
            _zoom = Mathf.MoveTowards(_zoom, _open ? 1f : 0f, Time.unscaledDeltaTime / _zoomSeconds);
            float t = Mathf.SmoothStep(0f, 1f, _zoom);
            _lensFocus.weight = t;
            return t;
        }
    }
}

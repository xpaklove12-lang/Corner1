using UnityEngine;

namespace EyeMaze
{
    /// <summary>기존 장비의 렌즈에 적용할 확대 상태와 투영 배율을 관리한다.</summary>
    public sealed class IrisScope : MonoBehaviour
    {
        [Header("렌즈 확대")]
        [SerializeField] private EvidencePuzzle _puzzle;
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
        }

        /// <summary>고리의 표시 영역과 화면 크기에서 줌 진행률을 갱신하고 영상과 조작부에 적용할 배율과 이동 비율을 반환한다.</summary>
        internal (float scale, float progress) Advance(RectTransform panel, RectTransform reference)
        {
            _zoom = Mathf.MoveTowards(_zoom, _open ? 1f : 0f, Time.unscaledDeltaTime / _zoomSeconds);
            float t = Mathf.SmoothStep(0f, 1f, _zoom);
            RectTransform board = (RectTransform)_puzzle.transform;
            float diameter = board.rect.height * board.localScale.y * reference.localScale.y * panel.parent.lossyScale.y;
            float target = Mathf.Min(Screen.width, Screen.height) * _lensFill;
            return (Mathf.Lerp(1f, Mathf.Max(1f, target / diameter), t), t);
        }
    }
}

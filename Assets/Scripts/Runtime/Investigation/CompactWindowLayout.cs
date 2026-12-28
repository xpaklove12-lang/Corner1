using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>작은 수사 단말 창에서 보조 표시를 접고 그 공간을 본문과 조작에 배분한다.</summary>
    public sealed class CompactWindowLayout : MonoBehaviour
    {
        [Serializable]
        private sealed class Adjustment
        {
            [SerializeField] private RectTransform _target;
            [Tooltip("작은 창에서 왼쪽과 아래쪽 가장자리를 옮길 거리")]
            [SerializeField] private Vector2 _offsetMin;
            [Tooltip("작은 창에서 오른쪽과 위쪽 가장자리를 옮길 거리")]
            [SerializeField] private Vector2 _offsetMax;
            private Vector2 _position;
            private Vector2 _size;

            /// <summary>compact가 켜지면 대상의 원래 배치를 기억하고 양 끝을 옮긴다. 꺼지면 기억한 위치와 크기를 복원한다.</summary>
            internal void Apply(bool compact)
            {
                if (compact)
                {
                    _position = _target.anchoredPosition;
                    _size = _target.sizeDelta;
                    _target.offsetMin += _offsetMin;
                    _target.offsetMax += _offsetMax;
                }
                else
                {
                    _target.sizeDelta = _size;
                    _target.anchoredPosition = _position;
                }
            }
        }

        [Header("작은 창")]
        [Tooltip("폭이나 높이가 해당 값보다 작으면 접는다. 0인 축은 사용하지 않는다.")]
        [SerializeField] private Vector2 _compactBelow;
        [Tooltip("진행에 따라 표시가 바뀌지 않는 보조 항목만 지정한다.")]
        [SerializeField] private GameObject[] _hide = Array.Empty<GameObject>();
        [SerializeField] private Adjustment[] _adjustments = Array.Empty<Adjustment>();
        private bool[] _wasVisible;
        private bool _compact;

        void OnEnable() => Refresh();

        void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled) Refresh();
        }

        void OnDisable()
        {
            if (gameObject.activeInHierarchy) SetCompact(false);
        }

        /// <summary>실행 중 창 자체의 크기를 프리팹의 기준과 비교해 작은 창 배치를 적용하거나 해제한다.</summary>
        private void Refresh()
        {
            if (!Application.isPlaying) return;
            Vector2 size = ((RectTransform)transform).rect.size;
            SetCompact(size.x < _compactBelow.x || size.y < _compactBelow.y);
        }

        /// <summary>compact가 바뀔 때만 보조 항목의 표시 상태와 본문 영역을 바꾸며 원래 꺼져 있던 항목은 켜지 않는다.</summary>
        private void SetCompact(bool compact)
        {
            if (_compact == compact) return;
            _compact = compact;
            _wasVisible ??= new bool[_hide.Length];
            for (int i = 0; i < _hide.Length; i++)
            {
                if (compact) _wasVisible[i] = _hide[i].activeSelf;
                if (_wasVisible[i]) _hide[i].SetActive(!compact);
            }
            foreach (Adjustment adjustment in _adjustments) adjustment.Apply(compact);
        }
    }
}

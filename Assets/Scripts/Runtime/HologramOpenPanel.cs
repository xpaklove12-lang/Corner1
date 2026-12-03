using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>큰 창을 열 때 펼쳐지는 판 한 장. 오른쪽 아래를 붙박은 채 장마다 왼쪽 위가 펼쳐진다.</summary>
    [Serializable]
    public class HologramOpenPanel
    {
        [SerializeField] private RectTransform _rect;
        [Tooltip("이 판이 처음 보이는 장 (1부터 센다)")]
        [SerializeField, Min(1)] private int _firstFrame = 1;
        [Tooltip("장마다 왼쪽 위가 다 펼친 자리에서 오른쪽 아래로 들어간 거리 (화면 px). 장 수보다 짧으면 나머지 장은 다 펼친 크기다")]
        [SerializeField] private Vector2[] _frameInsets = new Vector2[0];

        private Vector2 _fullSize;

        /// <summary>
        /// 프리팹에 놓인 크기를 다 펼친 크기로 기억한다.
        /// _rect의 sizeDelta를 사용하며, _fullSize를 바꾼다.
        /// </summary>
        public void SaveFullSize()
        {
            _fullSize = _rect.sizeDelta;
        }

        /// <summary>
        /// 여는 움직임의 장에 맞춰 판을 보이거나 감추고 크기를 맞춘다.
        /// frame(1부터, 다 열렸으면 장 수보다 큰 값), _firstFrame, _frameInsets를 사용하며, _rect의 켜짐과 크기를 바꾼다.
        /// </summary>
        public void Apply(int frame)
        {
            bool shown = frame >= _firstFrame;
            if (_rect.gameObject.activeSelf != shown) _rect.gameObject.SetActive(shown);
            if (!shown) return;
            Vector2 inset = frame - 1 < _frameInsets.Length ? _frameInsets[frame - 1] : Vector2.zero;
            _rect.sizeDelta = _fullSize - inset;
        }
    }
}

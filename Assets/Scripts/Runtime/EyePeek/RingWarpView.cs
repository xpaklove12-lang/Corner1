using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로 워프홀 구멍 하나의 그림. 워프홀 프리팹의 뿌리에 붙어 구멍 스프라이트를 묶는다.
    /// 스프라이트는 흰색으로 두고, 링 미로가 쌍마다 다른 색을 SetColor로 칠한다. 모양은 프리팹의 스프라이트에서 고친다.
    /// 진하기와 고른 층 표시는 링 미로가 알려 주는 대로 그림 묶음에 적용한다.
    /// </summary>
    public class RingWarpView : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("워프홀 그림을 모두 담는 묶음. 고른 층에서 커질 때 이 묶음의 크기를 바꾼다")]
        [SerializeField] private Transform _body;

        [Header("고른 층")]
        [Tooltip("워프홀이 고른 층에 있을 때 커지는 배율")]
        [SerializeField, Min(1f)] private float _selectedScale = 1.12f;

        private SpriteRenderer[] _sprites;
        private Color _color = Color.white;
        private float _alpha = 1f;
        private bool _selected;

        /// <summary>
        /// 워프홀 쌍의 색을 정한다. 스프라이트마다 이 색에 지금 진하기를 곱해 칠한다.
        /// color를 사용하며, _color와 스프라이트 색을 바꾼다.
        /// </summary>
        public void SetColor(Color color)
        {
            _color = color;
            Apply();
        }

        /// <summary>
        /// 워프홀 그림의 진하기를 정한다.
        /// alpha(0~1)를 사용하며, _alpha와 스프라이트 색을 바꾼다.
        /// </summary>
        public void SetLook(float alpha)
        {
            _alpha = alpha;
            Apply();
        }

        /// <summary>
        /// 고른 층에 있는지를 정한다. 고른 층에 있으면 _selectedScale만큼 커진다.
        /// selected를 사용하며, _selected와 _body 크기를 바꾼다.
        /// </summary>
        public void SetSelected(bool selected)
        {
            _selected = selected;
            Apply();
        }

        /// <summary>
        /// 지금 색, 진하기, 고른 층 여부를 그림에 적용한다.
        /// _color, _alpha, _selected, _selectedScale을 사용하며, 스프라이트 색과 _body 크기를 바꾼다.
        /// </summary>
        private void Apply()
        {
            if (_sprites == null) _sprites = GetComponentsInChildren<SpriteRenderer>(true);
            Color color = _color;
            color.a *= _alpha;
            foreach (SpriteRenderer sprite in _sprites) sprite.color = color;
            _body.localScale = Vector3.one * (_selected ? _selectedScale : 1f);
        }
    }
}

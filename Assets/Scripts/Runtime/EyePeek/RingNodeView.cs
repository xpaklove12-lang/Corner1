using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로 노드 하나의 그림. 노드 프리팹의 뿌리에 붙어 속 채움, 테두리, 끊긴 테두리, 방향 꺾쇠 스프라이트를 묶는다.
    /// 링 미로는 칸마다 이 프리팹을 놓고 Setup으로 날아갈 방향과 사라지는 노드인지만 정한다. 모양과 색은 프리팹의 스프라이트에서 고친다.
    /// 진하기, 커지는 정도, 고른 층 표시, 고정 노드의 버티기는 링 미로가 알려 주는 대로 그림 묶음에 적용한다.
    /// </summary>
    public class RingNodeView : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("노드 그림을 모두 담는 묶음. 크기 변화는 이 묶음에 준다")]
        [SerializeField] private Transform _body;
        [Tooltip("노드 속을 옅게 채우는 그림")]
        [SerializeField] private SpriteRenderer _fill;
        [Tooltip("노드 뒤에 까는 어두운 그림자")]
        [SerializeField] private SpriteRenderer _shadow;
        [Tooltip("보통 노드의 이어진 테두리")]
        [SerializeField] private SpriteRenderer _outline;
        [Tooltip("사라지는 노드의 끊긴 테두리")]
        [SerializeField] private SpriteRenderer _dashed;
        [Tooltip("날아갈 방향을 가리키는 꺾쇠를 담는 오브젝트. 꺾쇠 스프라이트는 이 오브젝트의 +X를 가리키게 두고, Setup이 이 오브젝트를 돌린다")]
        [SerializeField] private Transform _pointer;
        [Tooltip("영혼이 이 노드에 서 있을 때 노드 속을 가운데에서 가장자리로 차오르는 빛. 크기 1이 속 채움 크기다")]
        [SerializeField] private SpriteRenderer _restMark;

        [Header("고른 층")]
        [Tooltip("층과 함께 도는 노드가 고른 층에 있을 때 커지는 배율")]
        [SerializeField, Min(1f)] private float _selectedScale = 1.12f;

        [Header("버티기")]
        [Tooltip("고정 노드가 놓인 층을 돌리는 동안 노드 그림이 하양 쪽으로 밝아지는 정도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _holdBrighten = 0.4f;
        [Tooltip("고정 노드가 놓인 층을 돌리는 동안 힘을 주듯 커지는 배율")]
        [SerializeField, Min(1f)] private float _holdScale = 1.08f;

        private SpriteRenderer[] _sprites;
        private Color[] _baseColors;
        private float _alpha = 1f;
        private float _grow = 1f;
        private bool _selected;
        private float _hold;
        private Color _restBaseColor;
        private bool _restCaptured;
        // 칸 모양 판으로 그릴 때 이 노드가 만들어 가진 그림. 노드가 없어질 때 함께 지운다.
        private readonly List<Object> _ownedArt = new List<Object>();

        /// <summary>노드 그림을 모두 담는 묶음. 노드에 덧붙이는 그림도 이 아래에 두면 함께 옅어지고 커진다.</summary>
        public Transform Body => _body;
        /// <summary>보통 노드 테두리를 담는 오브젝트. 칸 모양 판의 테두리 조각은 이 아래에 둔다.</summary>
        public Transform OutlineRoot => _outline.transform;
        /// <summary>끊긴 테두리를 담는 오브젝트. 칸 모양 판의 끊긴 테두리 조각은 이 아래에 둔다.</summary>
        public Transform DashedRoot => _dashed.transform;
        /// <summary>방향 꺾쇠를 담는 오브젝트</summary>
        public Transform Pointer => _pointer;
        /// <summary>테두리 색</summary>
        public Color OutlineColor => _outline.color;

        void OnDestroy()
        {
            foreach (Object art in _ownedArt)
            {
                if (art != null) DestroyImmediate(art);
            }
            _ownedArt.Clear();
        }

        /// <summary>
        /// 노드를 칸 모양 판으로 그리게 그림을 바꾼다. 속, 그림자, 서 있음 표시를 받은 스프라이트로 바꾸고, 프리팹의 테두리 스프라이트는 비워 테두리 조각을 대신 쓰게 한다.
        /// 받은 스프라이트와 그 텍스처는 이 노드가 가지고 있다가 노드가 없어질 때 지운다. fill, shadow, rest 스프라이트를 사용하며, 그림과 _ownedArt를 바꾼다.
        /// </summary>
        public void UseTile(Sprite fill, Sprite shadow, Sprite rest)
        {
            _fill.sprite = fill;
            _shadow.sprite = shadow;
            _shadow.transform.localScale = Vector3.one;
            _restMark.sprite = rest;
            _outline.sprite = null;
            _dashed.sprite = null;
            foreach (Sprite sprite in new[] { fill, shadow, rest })
            {
                if (sprite == null || _ownedArt.Contains(sprite)) continue;
                _ownedArt.Add(sprite);
                _ownedArt.Add(sprite.texture);
            }
        }

        /// <summary>
        /// 날아갈 방향과 사라지는 노드인지에 맞춰 그림을 고른다. 사라지는 노드는 끊긴 테두리를, 보통 노드는 이어진 테두리를 보이고 꺾쇠를 방향으로 돌린다.
        /// 부모 기준 방향 direction과 oneShot을 사용하며, 테두리와 끊긴 테두리가 보이는지, _pointer의 회전을 바꾼다.
        /// </summary>
        public void Setup(Vector3 direction, bool oneShot)
        {
            _outline.gameObject.SetActive(!oneShot);
            _dashed.gameObject.SetActive(oneShot);
            _pointer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// 노드 그림의 진하기와 커지는 정도를 정한다. 진하기는 스프라이트마다 프리팹의 원래 알파에 곱한다.
        /// alpha(0~1)와 grow(크기 배율)를 사용하며, _alpha, _grow와 스프라이트 색, _body 크기를 바꾼다.
        /// </summary>
        public void SetLook(float alpha, float grow)
        {
            _alpha = alpha;
            _grow = grow;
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
        /// 고정 노드가 놓인 층이 도는 동안 버티는 정도를 정한다. 클수록 노드 그림이 밝아지고 힘을 주듯 커진다. 그림자나 나사 홈처럼 어두운 그림은 밝히지 않는다.
        /// hold(0~1)를 사용하며, _hold와 스프라이트 색, _body 크기를 바꾼다.
        /// </summary>
        public void SetHold(float hold)
        {
            _hold = hold;
            Apply();
        }

        /// <summary>
        /// 영혼이 이 노드에 서 있음을 보이는 표시의 진하기와 크기를 정한다. 진하기가 0이면 숨긴다.
        /// alpha(0~1)와 크기 배율 scale을 사용하며, _restMark의 색, 크기, 보이는지를 바꾼다.
        /// </summary>
        public void SetRest(float alpha, float scale)
        {
            if (!_restCaptured)
            {
                _restBaseColor = _restMark.color;
                _restCaptured = true;
            }
            _restMark.enabled = alpha > 0.001f;
            if (!_restMark.enabled) return;
            Color color = _restBaseColor;
            color.a *= alpha;
            _restMark.color = color;
            _restMark.transform.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// 지금 진하기, 커지는 정도, 고른 층 여부, 버티는 정도를 그림에 적용한다. 처음 부를 때 스프라이트들의 원래 색을 기억한다.
        /// _alpha, _grow, _selected, _selectedScale, _hold와 버티기 설정을 사용하며, 스프라이트 색과 _body 크기를 바꾼다.
        /// </summary>
        private void Apply()
        {
            if (_sprites == null)
            {
                // 서 있음 표시는 SetRest가 따로 다루므로 뺀다.
                _sprites = System.Array.FindAll(GetComponentsInChildren<SpriteRenderer>(true), sprite => sprite != _restMark);
                _baseColors = new Color[_sprites.Length];
                for (int i = 0; i < _sprites.Length; i++) _baseColors[i] = _sprites[i].color;
            }
            for (int i = 0; i < _sprites.Length; i++)
            {
                Color color = _baseColors[i];
                // 그림자나 나사 홈처럼 어두운 그림은 밝히지 않아 버티는 동안에도 형태가 또렷하다.
                if (color.grayscale > 0.3f)
                {
                    float a = color.a;
                    color = Color.Lerp(color, Color.white, _holdBrighten * _hold);
                    color.a = a;
                }
                color.a *= _alpha;
                _sprites[i].color = color;
            }
            float hold = Mathf.Lerp(1f, _holdScale, _hold);
            _body.localScale = Vector3.one * (_grow * (_selected ? _selectedScale : 1f) * hold);
        }
    }
}

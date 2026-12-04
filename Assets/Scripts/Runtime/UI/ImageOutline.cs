using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// UI 그림의 보이는 모양을 따라 외곽선을 켜고 끈다. 켜면 외곽선 재질을 넣고, 끄면 원래 재질로 되돌린다.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class ImageOutline : MonoBehaviour
    {
        private static readonly int OUTLINE_COLOR = Shader.PropertyToID("_OutlineColor");
        private static readonly int OUTLINE_WIDTH = Shader.PropertyToID("_OutlineWidth");

        [Header("연결")]
        [Tooltip("EyeMaze/ImageOutline 셰이더")]
        [SerializeField] private Shader _shader;

        [Header("외곽선")]
        [SerializeField] private bool _on;
        [SerializeField] private Color _color = Color.white;
        [Tooltip("화면 픽셀 단위 굵기. 선은 그림 칸 안에만 그려지므로 그림 가장자리에 여백이 필요하다")]
        [SerializeField, Min(0f)] private float _width = 4f;

        private Image _image;
        private Material _original;
        private Material _material;
        private bool _applied;

        /// <summary>외곽선이 켜져 있는지. 바꾸면 바로 반영한다.</summary>
        public bool IsOn
        {
            get => _on;
            set
            {
                _on = value;
                if (isActiveAndEnabled) Apply();
            }
        }

        void Awake()
        {
            _image = GetComponent<Image>();
        }

        void OnEnable() => Apply();

        void OnDisable() => Restore();

        void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        void OnValidate()
        {
            if (Application.isPlaying && _image != null && isActiveAndEnabled) Apply();
        }

        /// <summary>
        /// 켜짐 여부에 맞춰 그림의 재질을 바꾼다.
        /// _on, _color, _width를 사용하며, 그림의 재질을 바꾼다.
        /// </summary>
        private void Apply()
        {
            if (!_on)
            {
                Restore();
                return;
            }
            if (_material == null) _material = new Material(_shader);
            _material.SetColor(OUTLINE_COLOR, _color);
            _material.SetFloat(OUTLINE_WIDTH, _width);
            if (!_applied)
            {
                _original = _image.material == _image.defaultMaterial ? null : _image.material;
                _applied = true;
            }
            _image.material = _material;
            _image.SetMaterialDirty();
        }

        /// <summary>
        /// 외곽선 재질을 넣었으면 원래 재질로 되돌린다.
        /// _original을 사용하며, 그림의 재질을 바꾼다.
        /// </summary>
        private void Restore()
        {
            if (!_applied) return;
            _image.material = _original;
            _applied = false;
        }
    }
}

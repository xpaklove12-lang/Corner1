using UnityEngine;
using UnityEngine.Video;

namespace EyeMaze
{
    public sealed class OrbitVideoOpacity : MonoBehaviour
    {
        private static readonly int TextureId = Shader.PropertyToID("_MainTex");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        [Header("동심원 영상")]
        [SerializeField, Range(0f, 1f)] private float _opacity = 0.3f;

        [Header("연결")]
        [SerializeField] private VideoPlayer _player;
        [SerializeField] private MeshRenderer _screen;
        private MaterialPropertyBlock _properties;
        private Texture _texture;
        private float _lastOpacity;

        void Awake()
        {
            _properties = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            Texture current = _player.texture;
            if (_texture == current && _lastOpacity == _opacity) return;

            _texture = current;
            _lastOpacity = _opacity;
            _screen.enabled = current != null && _opacity > 0f;
            if (!_screen.enabled) return;

            _properties.SetTexture(TextureId, current);
            _properties.SetFloat(OpacityId, _opacity);
            _screen.SetPropertyBlock(_properties);
        }

        void OnDisable()
        {
            _texture = null;
            _screen.enabled = false;
        }
    }
}

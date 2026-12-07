using UnityEngine;

namespace EyeMaze
{
    public class GuestHeadOverlaySync : MonoBehaviour
    {
        [Header("렌더러")]
        [SerializeField] private SpriteRenderer _sourceRenderer;
        [SerializeField] private SpriteRenderer _overlayRenderer;

        private void LateUpdate()
        {
            _overlayRenderer.enabled = _sourceRenderer.enabled;
            _overlayRenderer.color = _sourceRenderer.color;
            _overlayRenderer.sprite = _sourceRenderer.sprite;
            _overlayRenderer.flipX = _sourceRenderer.flipX;
            _overlayRenderer.flipY = _sourceRenderer.flipY;
            _overlayRenderer.sortingLayerID = _sourceRenderer.sortingLayerID;
            _overlayRenderer.sortingOrder = _sourceRenderer.sortingOrder + 1;
        }
    }
}

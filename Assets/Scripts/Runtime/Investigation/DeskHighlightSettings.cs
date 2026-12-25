using UnityEngine;

namespace EyeMaze
{
    /// <summary>옵토그래퍼와 수사 단말기에 공통으로 적용할 아웃라인 설정을 보관한다.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("EyeMaze/책상 아웃라인 설정")]
    public sealed class DeskHighlightSettings : MonoBehaviour
    {
        [Header("책상 아웃라인")]
        [SerializeField, InspectorName("아웃라인 사용"), Tooltip("마우스와 Alt 외곽선만 켜거나 끕니다. 행동 안내 문구는 유지됩니다.")]
        private bool _outlineEnabled = true;
        [SerializeField, InspectorName("색상 및 불투명도")]
        private Color _outlineColor = new Color32(232, 152, 82, 255);
        [SerializeField, InspectorName("두께"), Range(0f, 10f)]
        private float _outlineWidth = 2f;
        [SerializeField, InspectorName("Alt 표시 불투명도 배율"), Range(0f, 1f)]
        private float _altOpacity = .65f;

        /// <summary>대상 hint에 공통 외곽선 설정을 적용하고 hover 여부에 따라 불투명도를 조절한다.</summary>
        internal void ApplyStyle(DeskHint hint, bool hover)
        {
            hint.SetStyle(_outlineEnabled ? _outlineWidth : 0f, _outlineColor, hover ? 1f : _altOpacity);
        }
    }
}

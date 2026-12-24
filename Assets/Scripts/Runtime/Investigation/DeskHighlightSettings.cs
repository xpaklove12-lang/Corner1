using UnityEngine;

namespace EyeMaze
{
    /// <summary>옵토그래퍼와 수사 단말기에 공통으로 적용할 반사광과 아웃라인 설정을 보관한다.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("EyeMaze/책상 반사광 및 아웃라인 설정")]
    public sealed class DeskHighlightSettings : MonoBehaviour
    {
        [Header("책상 반사광")]
        [SerializeField, InspectorName("반사광 사용")]
        private bool _glintEnabled = true;
        [SerializeField, InspectorName("반사광 색상 및 불투명도")]
        private Color _glintColor = new Color(1f, .9955913f, .9593466f, 1f);
        [SerializeField, InspectorName("강도 (배율)"), Range(0f, 10f), Tooltip("0은 끄기, 1은 기본 밝기입니다.")]
        private float _glintStrength = 1f;
        [SerializeField, InspectorName("빛 띠 폭 (배율)"), Range(.05f, 1.4f), Tooltip("1은 기존 폭, 0.5는 절반입니다. 빛의 이동 속도는 유지됩니다.")]
        private float _glintWidth = .5f;
        [SerializeField, InspectorName("반복 주기 (초)"), Min(.2f), Tooltip("같은 장비에서 빛이 다시 나타나는 간격입니다. 두 장비는 반 주기 차이로 빛납니다.")]
        private float _interval = 5.5f;
        [SerializeField, InspectorName("지속 시간 (초)"), Min(.1f), Tooltip("한 번 빛이 스치는 시간입니다. 반복 주기의 절반까지 적용됩니다.")]
        private float _glintSeconds = 1.15f;

        [Header("책상 아웃라인")]
        [SerializeField, InspectorName("아웃라인 사용"), Tooltip("마우스와 Alt 외곽선만 켜거나 끕니다. 행동 안내 문구는 유지됩니다.")]
        private bool _outlineEnabled = true;
        [SerializeField, InspectorName("색상 및 불투명도")]
        private Color _outlineColor = new Color32(232, 152, 82, 255);
        [SerializeField, InspectorName("두께"), Range(0f, 10f)]
        private float _outlineWidth = 2f;
        [SerializeField, InspectorName("Alt 표시 불투명도 배율"), Range(0f, 1f)]
        private float _altOpacity = .65f;

        internal float Interval => _interval;
        internal float Duration => Mathf.Min(_glintSeconds, _interval * .5f);

        /// <summary>대상 hint에 공통 반사광과 외곽선 설정을 적용하고 hover 여부에 따라 불투명도를 조절한다.</summary>
        internal void ApplyStyle(DeskHint hint, bool hover)
        {
            hint.SetStyle(_glintEnabled ? _glintStrength : 0f, _glintWidth, _glintColor,
                _outlineEnabled ? _outlineWidth : 0f, _outlineColor, hover ? 1f : _altOpacity);
        }
    }
}

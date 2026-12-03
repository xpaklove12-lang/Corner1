using UnityEngine;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>눈을 들여다보는 상대. 동공 열림은 눈 표현으로만 보이고 문을 열지 않는다.</summary>
    public class Person : MonoBehaviour
    {
        [Header("상태")]
        [SerializeField, FormerlySerializedAs("displayName")] private string _displayName = "은재";
        // 신뢰를 없애며 신뢰 값과 옳은 대답 신뢰 누적값을 지움
        [Tooltip("동공 크기. 높을수록 마음이 열려 있음")]
        [SerializeField, FormerlySerializedAs("dilation"), Range(0f, 1f)] private float _dilation = 0.2f;

        public string DisplayName { get => _displayName; set => _displayName = value; }
        public float Dilation { get => _dilation; set => _dilation = Mathf.Clamp01(value); }

        void OnValidate() => EyeHooks.Repaint();
    }
}

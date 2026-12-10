using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 구슬의 감정이나 숫자가 나올 가중치를 곱하거나 더해서 확률을 바꾸는 보물. 애셋으로 만들어 가진 보물 목록에 넣는다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/구슬 보물", fileName = "OrbTreasure")]
    public class OrbTreasure : ScriptableObject
    {
        /// <summary>효과가 바꾸는 것이 감정인지 숫자인지</summary>
        public enum TargetKind
        {
            [InspectorName("감정")] Emotion,
            [InspectorName("숫자")] Number,
        }

        /// <summary>가중치에 곱하는지 더하는지</summary>
        public enum Operation
        {
            [InspectorName("곱한다")] Multiply,
            [InspectorName("더한다")] Add,
        }

        /// <summary>감정 하나 또는 숫자 하나의 가중치를 바꾸는 효과 하나</summary>
        [Serializable]
        public class Effect
        {
            [SerializeField] private TargetKind _target;
            [Tooltip("대상이 감정일 때 어느 감정인지")]
            [SerializeField] private OrbEmotion _emotion;
            [Tooltip("대상이 숫자일 때 어느 숫자인지")]
            [SerializeField] private int _number;
            [SerializeField] private Operation _operation;
            [Tooltip("곱하는 값이나 더하는 값")]
            [SerializeField] private float _amount = 1f;

            public TargetKind Target => _target;
            public OrbEmotion Emotion => _emotion;
            public int Number => _number;

            /// <summary>
            /// 가중치에 이 효과를 적용한다.
            /// weight를 사용하며, 곱하거나 더한 가중치를 반환한다.
            /// </summary>
            public float Apply(float weight) => _operation == Operation.Multiply ? weight * _amount : weight + _amount;
        }

        [Tooltip("보물 이름의 글 key (UI.csv). 비우면 애셋 이름을 쓴다")]
        [SerializeField] private string _nameKey;
        [Tooltip("보물 설명의 글 key (UI.csv)")]
        [SerializeField] private string _descriptionKey;
        [Tooltip("가진 동안 적용되는 효과. 위에서부터 차례로 적용한다")]
        [SerializeField] private Effect[] _effects = new Effect[0];

        /// <summary>보물 이름</summary>
        public string DisplayName => string.IsNullOrEmpty(_nameKey) ? name : Strings.Get(_nameKey, name);
        /// <summary>보물 설명</summary>
        public string Description => string.IsNullOrEmpty(_descriptionKey) ? "" : Strings.Get(_descriptionKey, "");
        /// <summary>이 보물의 효과 목록</summary>
        public Effect[] Effects => _effects;
    }
}

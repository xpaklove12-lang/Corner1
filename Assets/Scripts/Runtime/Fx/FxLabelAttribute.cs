using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 연출 효과 값의 칸 이름을 한국어로 보이게 한다. 범위를 주면 숫자 칸을 그 범위의 슬라이더로, Vector2 칸을 그 범위로 묶어 그린다.
    /// 그리는 일은 에디터의 FxLabelDrawer가 맡는다.
    /// </summary>
    public class FxLabelAttribute : PropertyAttribute
    {
        public string Label { get; }
        public float Min { get; }
        public float Max { get; }
        public bool HasRange { get; }

        /// <summary>
        /// 범위 없이 칸 이름만 정한다.
        /// label을 사용하며, Label을 정한다.
        /// </summary>
        public FxLabelAttribute(string label)
        {
            Label = label;
        }

        /// <summary>
        /// 칸 이름과 값의 범위를 정한다.
        /// label, min, max를 사용하며, Label과 범위를 정한다.
        /// </summary>
        public FxLabelAttribute(string label, float min, float max)
        {
            Label = label;
            Min = min;
            Max = max;
            HasRange = true;
        }
    }
}

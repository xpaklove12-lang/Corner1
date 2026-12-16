using UnityEditor;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// FxLabel이 붙은 연출 효과 값을 한국어 이름으로 그린다. 범위가 있으면 숫자는 슬라이더로, Vector2는 범위 안으로 묶어 그린다.
    /// </summary>
    [CustomPropertyDrawer(typeof(FxLabelAttribute))]
    public class FxLabelDrawer : PropertyDrawer
    {
        /// <summary>
        /// 값 칸 하나를 한국어 이름으로 그린다.
        /// position, property, label과 FxLabel 설정을 사용하며, 바뀐 값을 property에 넣는다.
        /// </summary>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            FxLabelAttribute fxLabel = (FxLabelAttribute)attribute;
            GUIContent content = new GUIContent(fxLabel.Label, label.tooltip);
            if (fxLabel.HasRange && property.propertyType == SerializedPropertyType.Float)
            {
                EditorGUI.Slider(position, property, fxLabel.Min, fxLabel.Max, content);
                return;
            }
            if (fxLabel.HasRange && property.propertyType == SerializedPropertyType.Vector2)
            {
                EditorGUI.BeginChangeCheck();
                Vector2 value = EditorGUI.Vector2Field(position, content, property.vector2Value);
                if (EditorGUI.EndChangeCheck())
                {
                    property.vector2Value = new Vector2(Mathf.Clamp(value.x, fxLabel.Min, fxLabel.Max), Mathf.Clamp(value.y, fxLabel.Min, fxLabel.Max));
                }
                return;
            }
            EditorGUI.PropertyField(position, property, content, true);
        }

        /// <summary>
        /// 값 칸의 높이를 구한다.
        /// property와 label을 사용하며, 높이를 반환한다.
        /// </summary>
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label, true);
        }
    }
}

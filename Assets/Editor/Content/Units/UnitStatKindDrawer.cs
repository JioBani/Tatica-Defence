using System;
using System.Linq;
using Tatica.Battle.Units.Presentation.Stats;
using Tatica.Content.Units;
using UnityEditor;
using UnityEngine;

namespace Tatica.Editor.Content.Units
{
    /// <summary>능력치 종류를 전투 화면과 같은 이름으로 고르게 한다. 정의에 없는 번호는 바꾸지 않고 그대로 보여 준다.</summary>
    [CustomPropertyDrawer(typeof(UnitStatKind))]
    public class UnitStatKindDrawer : PropertyDrawer
    {
        private static readonly UnitStatKind[] Kinds = (UnitStatKind[])Enum.GetValues(typeof(UnitStatKind));

        private static readonly GUIContent[] Names = Kinds
            .Select(kind => new GUIContent(kind.GetDisplayName()))
            .ToArray();

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            label = EditorGUI.BeginProperty(position, label, property);

            int index = Array.IndexOf(Kinds, (UnitStatKind)property.intValue);
            if (index < 0 && !property.hasMultipleDifferentValues)
            {
                label.text += $" (정의에 없는 번호 {property.intValue})";
            }

            EditorGUI.BeginChangeCheck();
            int selected = EditorGUI.Popup(position, label, index, Names);
            if (EditorGUI.EndChangeCheck() && selected >= 0)
            {
                property.intValue = (int)Kinds[selected];
            }

            EditorGUI.EndProperty();
        }
    }
}

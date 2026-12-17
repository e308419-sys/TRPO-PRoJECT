// Copyright (c) 2026 Lucasoft Arts.
using UnityEditor;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>Shows engine colours (<see cref = "PixelColor"/>) as regular Unity colour pickers.</summary>
    [CustomPropertyDrawer(typeof(PixelColor))]
    public sealed class PixelColorDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty r = property.FindPropertyRelative("r");
            SerializedProperty g = property.FindPropertyRelative("g");
            SerializedProperty b = property.FindPropertyRelative("b");
            SerializedProperty a = property.FindPropertyRelative("a");
            EditorGUI.BeginProperty(position, label, property);
            var current = new Color32((byte)r.intValue, (byte)g.intValue, (byte)b.intValue, (byte)a.intValue);
            EditorGUI.BeginChangeCheck();
            Color32 picked = EditorGUI.ColorField(position, label, current, true, false, false);
            if (EditorGUI.EndChangeCheck())
            {
                r.intValue = picked.r;
                g.intValue = picked.g;
                b.intValue = picked.b;
                a.intValue = 255;
            }

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }
    }
}

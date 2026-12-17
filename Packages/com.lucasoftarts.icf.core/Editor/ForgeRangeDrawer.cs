// Copyright (c) 2026 Lucasoft Arts.
using UnityEditor;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>Draws <see cref = "ForgeRangeAttribute"/> integer fields as sliders.</summary>
    [CustomPropertyDrawer(typeof(ForgeRangeAttribute))]
    public sealed class ForgeRangeDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var range = (ForgeRangeAttribute)attribute;
            if (property.propertyType == SerializedPropertyType.Integer)
                EditorGUI.IntSlider(position, property, range.Min, range.Max, label);
            else
                EditorGUI.PropertyField(position, property, label);
        }
    }
}

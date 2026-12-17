// Copyright (c) 2026 Lucasoft Arts.
using UnityEditor;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>Section headings for <see cref = "ForgeHeaderAttribute"/> (the engine's equivalent of [Header]).</summary>
    [CustomPropertyDrawer(typeof(ForgeHeaderAttribute))]
    public sealed class ForgeHeaderDrawer : DecoratorDrawer
    {
        public override float GetHeight() => EditorGUIUtility.singleLineHeight * 1.5f;
        public override void OnGUI(Rect position)
        {
            position.yMin += EditorGUIUtility.singleLineHeight * 0.5f;
            position = EditorGUI.IndentedRect(position);
            GUI.Label(position, ((ForgeHeaderAttribute)attribute).Text, EditorStyles.boldLabel);
        }
    }

    /// <summary>One line per weighted option: the value on the left, its weight as a slider on the right.</summary>
    [CustomPropertyDrawer(typeof(Weighted<>))]
    public sealed class WeightedDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty value = property.FindPropertyRelative("value");
            SerializedProperty weight = property.FindPropertyRelative("weight");
            EditorGUI.BeginProperty(position, label, property);
            int indent = EditorGUI.indentLevel;
            Rect content = EditorGUI.IndentedRect(position);
            EditorGUI.indentLevel = 0;
            float weightWidth = Mathf.Min(150f, content.width * 0.45f);
            var valueRect = new Rect(content.x, content.y, content.width - weightWidth - 4f, content.height);
            var weightRect = new Rect(content.x + content.width - weightWidth, content.y, weightWidth, content.height);
            EditorGUI.PropertyField(valueRect, value, GUIContent.none);
            EditorGUI.IntSlider(weightRect, weight, 0, 100, GUIContent.none);
            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => EditorGUIUtility.singleLineHeight;
    }

    /// <summary>Feature chances on one line: the feature and its probability in percent.</summary>
    [CustomPropertyDrawer(typeof(FeatureChance))]
    public sealed class FeatureChanceDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty feature = property.FindPropertyRelative("feature");
            SerializedProperty chance = property.FindPropertyRelative("chance");
            EditorGUI.BeginProperty(position, label, property);
            int indent = EditorGUI.indentLevel;
            Rect content = EditorGUI.IndentedRect(position);
            EditorGUI.indentLevel = 0;
            float chanceWidth = Mathf.Min(150f, content.width * 0.45f);
            var featureRect = new Rect(content.x, content.y, content.width - chanceWidth - 4f, content.height);
            var chanceRect = new Rect(content.x + content.width - chanceWidth, content.y, chanceWidth, content.height);
            EditorGUI.PropertyField(featureRect, feature, GUIContent.none);
            EditorGUI.IntSlider(chanceRect, chance, 0, 100, GUIContent.none);
            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => EditorGUIUtility.singleLineHeight;
    }

    /// <summary>"min – max" on one line.</summary>
    [CustomPropertyDrawer(typeof(IntRange))]
    public sealed class IntRangeDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty min = property.FindPropertyRelative("min");
            SerializedProperty max = property.FindPropertyRelative("max");
            EditorGUI.BeginProperty(position, label, property);
            Rect field = EditorGUI.PrefixLabel(position, label);
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            float half = (field.width - 16f) * 0.5f;
            var minRect = new Rect(field.x, field.y, half, field.height);
            var dashRect = new Rect(field.x + half, field.y, 16f, field.height);
            var maxRect = new Rect(field.x + half + 16f, field.y, half, field.height);
            EditorGUI.BeginChangeCheck();
            int newMin = EditorGUI.IntField(minRect, min.intValue);
            GUI.Label(dashRect, "–", EditorStyles.centeredGreyMiniLabel);
            int newMax = EditorGUI.IntField(maxRect, max.intValue);
            if (EditorGUI.EndChangeCheck())
            {
                min.intValue = newMin;
                max.intValue = Mathf.Max(newMin, newMax);
            }

            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => EditorGUIUtility.singleLineHeight;
    }
}

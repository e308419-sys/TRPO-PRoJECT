// Copyright (c) 2026 Lucasoft Arts.
using UnityEditor;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    [CustomEditor(typeof(PixelCharacterAnimator))]
    public sealed class PixelCharacterAnimatorEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "startingAnimation", "restAnimation");
            // The Core's animations and every installed theme's slots (stored by id).
            var animations = ForgeAnimationInfo.All;
            var names = ForgeAnimationInfo.AllNames;
            var start = serializedObject.FindProperty("startingAnimation");
            start.intValue = Pick("Starting Animation", start.intValue, animations, names);
            var rest = serializedObject.FindProperty("restAnimation");
            using (new EditorGUILayout.HorizontalScope())
            {
                rest.intValue = Pick(new GUIContent("Rest Animation", "The state one-shots return to: Idle for the living, Lurch for the unarmed risen dead."), rest.intValue, animations, names);
                var view = ((PixelCharacterAnimator)target).GetComponent<PixelCharacterView>();
                using (new EditorGUI.DisabledScope(view == null || view.definition == null))
                    if (GUILayout.Button(new GUIContent("Suggest", "Lurch for the unarmed risen dead, Idle otherwise."), EditorStyles.miniButton, GUILayout.Width(64)))
                        rest.intValue = (int)Undeath.RestAnimation(view.definition);
            }
            serializedObject.ApplyModifiedProperties();
            var player = (PixelCharacterAnimator)target;
            EditorGUILayout.HelpBox("Edit-time preview: Window > 2D Infinite Character Forge Core. In Play mode, use the buttons below. Die holds until Revive; Block holds until another state is played.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                int chosen = GUILayout.SelectionGrid(-1, names, 4, EditorStyles.miniButton);
                if (chosen >= 0)
                    player.Play(animations[chosen], true);

                if (GUILayout.Button("Revive"))
                    player.Revive();
            }
        }

        private static int Pick(string label, int id, System.Collections.Generic.List<ForgeAnimation> animations, string[] names) => Pick(new GUIContent(label), id, animations, names);

        private static int Pick(GUIContent label, int id, System.Collections.Generic.List<ForgeAnimation> animations, string[] names)
        {
            int index = EditorGUILayout.Popup(label, Mathf.Max(0, animations.IndexOf((ForgeAnimation)id)), names);
            return (int)animations[Mathf.Clamp(index, 0, animations.Count - 1)];
        }
    }
}

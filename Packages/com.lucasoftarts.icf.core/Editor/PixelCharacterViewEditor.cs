// Copyright (c) 2026 Lucasoft Arts.
using UnityEditor;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>Adds seed browsing buttons above the regular PixelCharacterView inspector.</summary>
    [CustomEditor(typeof(PixelCharacterView))]
    [CanEditMultipleObjects]
    public sealed class PixelCharacterViewEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("◀ Prev"))
                    Step(-1);
                if (GUILayout.Button("Generate From Seed"))
                    Step(0);
                if (GUILayout.Button("Next ▶"))
                    Step(1);
                if (GUILayout.Button("Random"))
                    Randomize();
            }

            if (targets.Length == 1 && GUILayout.Button("Open In 2D Infinite Character Forge Core Window"))
            {
                var view = (PixelCharacterView)target;
                ForgeWindow.Edit(view.definition, view.seed, view.race, view.racePreset, view.style);
            }

            if (targets.Length == 1)
            {
                var view = (PixelCharacterView)target;
                var race = (CharacterRace)EditorGUILayout.EnumPopup("Apply Race Preset", view.definition.race);
                if (race != view.definition.race)
                {
                    Undo.RecordObject(view, "Change Character Race");
                    view.SetRace(race);
                    EditorUtility.SetDirty(view);
                }

                int current = ViewPainter.DirectionIndex(view.definition.view, view.definition.facing);
                int chosen = GUILayout.Toolbar(current, ViewPainter.DirectionNames);
                if (chosen != current)
                {
                    Undo.RecordObject(view, "Change Character Direction");
                    var d = view.definition.Clone();
                    ViewPainter.Direction(chosen, out d.view, out d.facing);
                    view.SetDefinition(d);
                    EditorUtility.SetDirty(view);
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Save Editable Prefab"))
                        ForgePrefabExporter.Export(view.definition, view.style, view.seed, view.pixelsPerUnit, false, view.racePreset);
                    if (GUILayout.Button("Bake Animated Prefab"))
                        ForgePrefabExporter.Export(view.definition, view.style, view.seed, view.pixelsPerUnit, true, view.racePreset);
                }

                if (view.GetComponent<PixelCharacterAnimator>() == null && GUILayout.Button("Add Animation"))
                    Undo.AddComponent<PixelCharacterAnimator>(view.gameObject);
            }

            EditorGUILayout.Space(4);
            DrawDefaultInspector();
        }

        private void Step(int delta)
        {
            foreach (Object t in targets)
            {
                var view = (PixelCharacterView)t;
                Undo.RecordObject(view, "Generate Pixel Character");
                view.GenerateFromSeed(view.seed + delta);
                EditorUtility.SetDirty(view);
            }
        }

        private void Randomize()
        {
            foreach (Object t in targets)
            {
                var view = (PixelCharacterView)t;
                Undo.RecordObject(view, "Randomize Pixel Character");
                view.GenerateFromSeed(Random.Range(0, int.MaxValue));
                EditorUtility.SetDirty(view);
            }
        }
    }
}

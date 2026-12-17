// Copyright (c) 2026 Lucasoft Arts.
using UnityEditor;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>
    /// Inspector for custom races: a live preview of eight generated characters above the preset tables, and a
    /// shortcut to start from any built-in race. Every change to a weight or range shows its effect immediately.
    /// </summary>
    [CustomEditor(typeof(RacePresetAsset))]
    public sealed class RacePresetAssetEditor : UnityEditor.Editor
    {
        private const int PreviewCount = 8;
        private readonly Texture2D[] _previews = new Texture2D[PreviewCount];
        private int _firstSeed;
        private bool _dirty = true;
        private void OnEnable()
        {
            _dirty = true;
            Undo.undoRedoPerformed += MarkDirty;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= MarkDirty;
            for (int i = 0; i < _previews.Length; i++)
                ForgeTextureUtility.DestroySafe(_previews[i]);
        }

        private void MarkDirty()
        {
            _dirty = true;
            Repaint();
        }

        public override void OnInspectorGUI()
        {
            var asset = (RacePresetAsset)target;
            if (asset.preset == null)
                asset.preset = RaceLibrary.Find("Human");
            DrawPreview(asset);
            EditorGUILayout.Space(4);
            string[] names = BuiltInNames();
            int picked = EditorGUILayout.Popup("Copy Built-in Race", -1, names);
            if (picked >= 0)
            {
                Undo.RecordObject(asset, "Copy Built-in Race");
                asset.preset = RaceLibrary.Find(names[picked]);
                EditorUtility.SetDirty(asset);
                serializedObject.Update();
                _dirty = true;
            }

            EditorGUILayout.Space(4);
            if (DrawDefaultInspector())
                _dirty = true;
        }

        private void DrawPreview(RacePresetAsset asset)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Preview", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("◀", EditorStyles.miniButtonLeft, GUILayout.Width(26)))
                {
                    _firstSeed -= PreviewCount;
                    _dirty = true;
                }

                GUILayout.Label("Seeds " + _firstSeed + "–" + (_firstSeed + PreviewCount - 1), EditorStyles.miniLabel);
                if (GUILayout.Button("▶", EditorStyles.miniButtonRight, GUILayout.Width(26)))
                {
                    _firstSeed += PreviewCount;
                    _dirty = true;
                }
            }

            if (_dirty)
            {
                for (int i = 0; i < PreviewCount; i++)
                {
                    PixelImage image = CharacterRenderer.Render(CharacterGenerator.Generate(asset.preset, _firstSeed + i));
                    _previews[i] = ForgeTextureUtility.ToTexture(image, _previews[i]);
                }

                _dirty = false;
            }

            float width = EditorGUIUtility.currentViewWidth - 40f;
            float cell = Mathf.Floor(width / 4f);
            for (int row = 0; row < 2; row++)
            {
                Rect line = GUILayoutUtility.GetRect(width, cell, GUILayout.ExpandWidth(false));
                for (int col = 0; col < 4; col++)
                {
                    var r = new Rect(line.x + col * cell, line.y, cell - 2f, cell - 2f);
                    ForgeEditorGUI.DrawPixelTexture(r, _previews[row * 4 + col], ForgeEditorGUI.DarkBackground);
                }
            }
        }

        private static string[] BuiltInNames()
        {
            RacePreset[] all = RaceLibrary.All();
            var names = new string[all.Length];
            for (int i = 0; i < all.Length; i++)
                names[i] = all[i].variantName;
            return names;
        }
    }
}

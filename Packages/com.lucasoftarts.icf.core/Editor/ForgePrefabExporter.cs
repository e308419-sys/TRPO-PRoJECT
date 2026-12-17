// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>Creates portable prefabs and persistent sprite sub-assets using Unity's asset database.</summary>
    public static class ForgePrefabExporter
    {
        public static void Export(CharacterDefinition definition, StyleProfileAsset style, int seed, float pixelsPerUnit, bool baked, RacePresetAsset racePreset = null, Material material = null, bool emissionLayer = true)
        {
            string name = string.IsNullOrWhiteSpace(definition.displayName) ? "Character" : definition.displayName;
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            string path = EditorUtility.SaveFilePanelInProject(baked ? "Save baked animated prefab" : "Save editable animated prefab", name + (baked ? "_Baked" : "_Editable"), "prefab", "Select a folder for the prefab.");
            if (string.IsNullOrEmpty(path))
                return;
            // Never overwrite an existing character accidentally; repeat exports get a unique name.
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            GameObject go = null;
            string animationPath = null;
            ForgeAnimationSet set = null;
            bool saved = false;
            try
            {
                go = new GameObject(name);
                go.SetActive(false);
                var renderer = go.AddComponent<SpriteRenderer>();
                if (material != null)
                {
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                    renderer.receiveShadows = true;
                }

                if (baked)
                {
                    animationPath = AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(path, null) + "_Animations.asset");
                    set = ScriptableObject.CreateInstance<ForgeAnimationSet>();
                    set.sourceFacing = definition.facing;
                    set.emissionIntensity = definition.glow != null ? definition.glow.emissionIntensity : 2.5f;
                    var animations = ForgeAnimationInfo.All; // the Core's and every installed theme's slots
                    set.clips = new ForgeAnimationClip[animations.Count];
                    AssetDatabase.CreateAsset(set, animationPath);
                    for (int i = 0; i < animations.Count; i++)
                    {
                        var generated = new ForgeSpriteAnimation(definition, animations[i], style != null ? style.profile : null, pixelsPerUnit);
                        // Ownership transfers to the asset database. Do not Dispose persistent objects.
                        generated.Texture.hideFlags = HideFlags.None;
                        AssetDatabase.AddObjectToAsset(generated.Texture, set);
                        if (generated.EmissionTexture != null)
                        {
                            generated.EmissionTexture.hideFlags = HideFlags.None;
                            AssetDatabase.AddObjectToAsset(generated.EmissionTexture, set);
                        }

                        foreach (var sprite in generated.Clip.frames)
                        {
                            sprite.hideFlags = HideFlags.None;
                            AssetDatabase.AddObjectToAsset(sprite, set);
                        }

                        if (generated.Clip.emissionFrames != null)
                            foreach (var sprite in generated.Clip.emissionFrames)
                            {
                                sprite.hideFlags = HideFlags.None;
                                AssetDatabase.AddObjectToAsset(sprite, set);
                            }

                        set.clips[i] = generated.Clip;
                    }

                    EditorUtility.SetDirty(set);
                    renderer.sprite = set.Find(ForgeAnimation.Idle).frames[0];
                }
                else
                {
                    var view = go.AddComponent<PixelCharacterView>();
                    view.seed = seed;
                    view.race = definition.race;
                    view.role = definition.role;
                    view.racePreset = racePreset;
                    view.generateOnAwake = false;
                    view.style = style;
                    view.pixelsPerUnit = pixelsPerUnit;
                    view.definition = definition.Clone();
                }

                var animator = go.AddComponent<PixelCharacterAnimator>();
                animator.bakedAnimations = set;
                if (emissionLayer)
                    go.AddComponent<PixelCharacterEmission>();
                go.SetActive(true);
                // Editable views regenerate on load. Never serialize their temporary sprite references.
                if (!baked)
                    renderer.sprite = null;
                AssetDatabase.SaveAssets();
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
                saved = prefab != null;
                if (!saved)
                    throw new InvalidOperationException("Unity could not save the prefab.");
                EditorGUIUtility.PingObject(prefab);
                Selection.activeObject = prefab;
                Debug.Log("2D Infinite Character Forge Core: saved " + path);
                ReviewPrompt.Exported();
            }
            finally
            {
                if (go != null)
                    UnityEngine.Object.DestroyImmediate(go);
                if (!saved && animationPath != null)
                    AssetDatabase.DeleteAsset(animationPath);
            }
        }
    }
}

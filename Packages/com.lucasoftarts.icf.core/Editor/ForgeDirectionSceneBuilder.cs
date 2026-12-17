// Copyright (c) 2026 Lucasoft Arts.
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>
    /// Builds the direction bench scene (a camera and the <see cref = "ForgeDirectionBench"/>: one character in all six
    /// directions at once), and hands the bench every installed theme's generator from the Forge window.
    /// </summary>
    [InitializeOnLoad]
    public static class ForgeDirectionSceneBuilder
    {
        static ForgeDirectionSceneBuilder()
        {
            foreach (var type in ForgeThemeEditor.Types)
            {
                ForgeThemeEditor theme;
                try { theme = (ForgeThemeEditor)Activator.CreateInstance(type); }
                catch (Exception) { continue; }
                ForgeDirectionBench.Register(theme.Name, seed => theme.Generate(null, CharacterRace.Human, seed));
            }
        }

        [MenuItem("Tools/2D Infinite Character Forge Core/Create Direction Bench Scene")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var camera = Camera.main;
            if (camera != null)
            {
                camera.orthographic = true;
                camera.orthographicSize = 4.2f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.12f, 0.14f, 0.17f);
                camera.transform.position = new Vector3(-1.2f, 0.3f, -10);
            }
            var bench = new GameObject("Direction Bench - press Play").AddComponent<ForgeDirectionBench>();
            Selection.activeGameObject = bench.gameObject;
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/ForgeDirectionBench.unity");
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("2D Infinite Character Forge Core: direction bench saved to " + path + ". Press Play: pick the forge, roll a character and switch the animation in the panel.");
        }
    }
}

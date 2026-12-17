// Copyright (c) 2026 Lucasoft Arts.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>
    /// Builds the in-game character creator scene: a camera and a <see cref = "ForgeCharacterCreator"/> with its
    /// character. Press Play; switch panel sections on and off in the creator's Features in the Inspector.
    /// </summary>
    public static class ForgeCreatorSceneBuilder
    {
        [MenuItem("Tools/2D Infinite Character Forge Core/Create Character Creator Scene")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var camera = Camera.main;
            if (camera != null)
            {
                camera.orthographic = true;
                camera.orthographicSize = 1.6f; // the 2-unit character fills most of the stage
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.10f, 0.11f, 0.15f);
                camera.transform.position = new Vector3(0, 0, -10);
            }

            var creator = new GameObject("Character Creator - press Play").AddComponent<ForgeCharacterCreator>();
            var go = new GameObject("Character");
            go.SetActive(false);
            go.transform.SetParent(creator.transform, false);
            go.AddComponent<SpriteRenderer>();
            var view = go.AddComponent<PixelCharacterView>();
            view.definition = view.GenerateDefinition(creator.seed);
            go.AddComponent<PixelCharacterAnimator>();
            go.SetActive(true);
            creator.view = view;
            creator.stageCamera = camera;

            Selection.activeGameObject = creator.gameObject;
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/ForgeCharacterCreator.unity");
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("2D Infinite Character Forge Core: character creator saved to " + path + ". Press Play. Toggle panel sections under Features on the creator.");
        }
    }
}

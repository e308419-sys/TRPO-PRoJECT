// Copyright (c) 2026 Lucasoft Arts.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    public static class ForgeAnimationSceneBuilder
    {
        [MenuItem("Tools/2D Infinite Character Forge Core/Create Animation Demo Scene")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var camera = Camera.main;
            if (camera != null)
            {
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(8f, 16.5f / Mathf.Max(0.1f, camera.aspect));
                camera.backgroundColor = new Color(0.12f, 0.14f, 0.17f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.transform.position = new Vector3(0, 0, -10);
            }

            var root = new GameObject("Animation Gallery - press Play");
            const int columns = 12;
            var animations = ForgeAnimationInfo.All; // the Core's and every installed theme's slots
            int rows = (animations.Count + columns - 1) / columns;
            var d = CharacterGenerator.Generate(CharacterRace.Human, 1, new CoreOptions { mixedQuality = false });
            for (int i = 0; i < animations.Count; i++)
                {
                    int row = i / columns, col = i % columns;
                    var animation = animations[i];
                    var go = new GameObject(ForgeAnimationInfo.Name(animation));
                    go.SetActive(false);
                    go.transform.SetParent(root.transform, false);
                    go.transform.localPosition = new Vector3((col - (columns - 1) * 0.5f) * 2.6f, ((rows - 1) * 0.5f - row) * 2.5f, 0);
                    var view = go.AddComponent<PixelCharacterView>();
                    view.seed = 1;
                    view.definition = d.Clone();
                    var animator = go.AddComponent<PixelCharacterAnimator>();
                    animator.startingAnimation = animation;
                    go.SetActive(true);
                }

            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/ForgeCoreAnimationDemo.unity");
            EditorSceneManager.SaveScene(scene, path);
            Selection.activeGameObject = root;
            Debug.Log("2D Infinite Character Forge Core: animation gallery saved to " + path + ". Press Play. Includes every animation state. Select a character to replay any state in its Animator Inspector.");
        }
    }
}

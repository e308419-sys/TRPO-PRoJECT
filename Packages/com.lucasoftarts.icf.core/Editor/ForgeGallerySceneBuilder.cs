// Copyright (c) 2026 Lucasoft Arts.
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>
    /// Builds and saves a gallery scene: one row per role, four characters per row (idle, walking toward the camera,
    /// the role's action, walking away). Themes call it from their own "Create Role Gallery Scene" menu item.
    /// </summary>
    public static class ForgeGallerySceneBuilder
    {
        public static void Create(string theme, string[] roles, Func<int, int, CharacterDefinition> generate, ForgeAnimation action, Action<GameObject, int> setup = null)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            const float columnGap = 3.2f, rowGap = 2.6f;
            float height = roles.Length * rowGap;
            var camera = Camera.main;
            if (camera != null)
            {
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(height / 2 + 1, (4 * columnGap + 1) / 2 / Mathf.Max(0.1f, camera.aspect));
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.12f, 0.14f, 0.17f);
                camera.transform.position = new Vector3(0, 0, -10);
            }

            var columns = new (ForgeAnimation animation, ViewAngle view, Facing facing)[]
            {
                (ForgeAnimation.Idle, ViewAngle.ThreeQuarterFront, Facing.Right),
                (ForgeAnimation.Walk, ViewAngle.Front, Facing.Right),
                (action, ViewAngle.ThreeQuarterFront, Facing.Right),
                (ForgeAnimation.Walk, ViewAngle.ThreeQuarterBack, Facing.Left),
            };
            var root = new GameObject(theme + " role gallery");
            for (int row = 0; row < roles.Length; row++)
                for (int col = 0; col < columns.Length; col++)
                {
                    var go = new GameObject(roles[row] + " - " + columns[col].animation);
                    go.SetActive(false);
                    go.transform.SetParent(root.transform, false);
                    go.transform.localPosition = new Vector3((col - 1.5f) * columnGap, height / 2 - rowGap * (row + 0.7f), 0);
                    var view = go.AddComponent<PixelCharacterView>();
                    view.seed = 7 + col;
                    var definition = generate(row, view.seed);
                    definition.view = columns[col].view;
                    definition.facing = columns[col].facing;
                    view.definition = definition;
                    setup?.Invoke(go, row);
                    go.AddComponent<PixelCharacterAnimator>().startingAnimation = columns[col].animation;
                    go.SetActive(true);
                }

            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/" + theme.Replace(" ", "") + "RoleGallery.unity");
            EditorSceneManager.SaveScene(scene, path);
            Selection.activeGameObject = root;
            Debug.Log($"2D Infinite Character Forge ({theme}): role gallery saved to {path}. Press Play. Select a character to edit it in the Inspector.");
        }
    }
}

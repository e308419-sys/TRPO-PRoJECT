// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>Isolated lit preview. All temporary Unity objects are owned and released by this helper.</summary>
    internal sealed class ForgeMaterialPreview : IDisposable
    {
        private PreviewRenderUtility _preview;
        private SpriteRenderer _renderer;
        private Sprite _sprite;
        private Material _material, _groundMaterial, _source;
        private Texture2D _texture;
        private GameObject _ground;
        private int _materialVersion;
        public void Draw(Rect area, Texture2D texture, Material source, float zoom, float yaw, float intensity)
        {
            if (Event.current.type != EventType.Repaint || texture == null || source == null)
                return;
            if (_preview == null)
            {
                _preview = new PreviewRenderUtility();
                _preview.camera.orthographic = true;
                _preview.camera.nearClipPlane = .01f;
                _preview.camera.farClipPlane = 50;
                _preview.camera.clearFlags = CameraClearFlags.Color;
                _preview.camera.backgroundColor = new Color(.15f, .16f, .19f, 1);
                _preview.ambientColor = new Color(.3f, .3f, .3f, 1);
                var go = new GameObject("Forge preview character")
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                _renderer = go.AddComponent<SpriteRenderer>();
                _renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
                _renderer.receiveShadows = true;
                _preview.AddSingleGO(go);
                _ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                _ground.hideFlags = HideFlags.HideAndDontSave;
                _ground.transform.position = new Vector3(0, -.03f, 1);
                _ground.transform.localScale = new Vector3(.8f, 1, .8f);
                UnityEngine.Object.DestroyImmediate(_ground.GetComponent<Collider>());
                var shader = Shader.Find(GraphicsSettings.currentRenderPipeline != null ? "Universal Render Pipeline/Lit" : "Standard");
                if (shader != null)
                {
                    _groundMaterial = new Material(shader)
                    {
                        hideFlags = HideFlags.HideAndDontSave
                    };
                    _groundMaterial.color = new Color(.28f, .29f, .32f);
                    _ground.GetComponent<Renderer>().sharedMaterial = _groundMaterial;
                }

                _preview.AddSingleGO(_ground);
            }

            int version = EditorUtility.GetDirtyCount(source);
            if (_source != source || _materialVersion != version)
            {
                if (_material != null)
                    UnityEngine.Object.DestroyImmediate(_material);
                _material = new Material(source)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                _source = source;
                _materialVersion = version;
                _renderer.sharedMaterial = _material;
            }

            if (_texture != texture || _sprite == null || _sprite.rect.height != texture.height)
            {
                if (_sprite != null)
                    UnityEngine.Object.DestroyImmediate(_sprite);
                _sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, (texture.height > 64 ? 18f : 17f) / texture.height), 16, 0, SpriteMeshType.FullRect);
                _sprite.hideFlags = HideFlags.HideAndDontSave;
                _texture = texture;
                _renderer.sprite = _sprite;
            }

            if (_material.HasProperty("_MainTex"))
                _material.SetTexture("_MainTex", texture);
            if (_material.HasProperty("_BaseMap"))
                _material.SetTexture("_BaseMap", texture);
            float k = texture.height / 64f; // a Huge mech's frame is taller: frame it whole
            _preview.camera.transform.position = new Vector3(0, 1.3f * k, -8);
            _preview.camera.transform.rotation = Quaternion.Euler(8, 0, 0);
            _preview.camera.orthographicSize = 2.1f * k / Mathf.Max(.5f, zoom);
            _preview.lights[0].transform.rotation = Quaternion.Euler(40, yaw, 0);
            _preview.lights[0].intensity = intensity;
            _preview.lights[0].shadows = LightShadows.Hard;
            _preview.lights[1].intensity = .12f;
            _preview.BeginPreview(area, GUIStyle.none);
            Texture result;
            try
            {
                _preview.Render(true, false);
            }
            finally
            {
                result = _preview.EndPreview();
            }

            GUI.DrawTexture(area, result, ScaleMode.StretchToFill, false);
        }

        public void Dispose()
        {
            if (_preview != null)
                _preview.Cleanup();
            _preview = null;
            if (_sprite != null)
                UnityEngine.Object.DestroyImmediate(_sprite);
            if (_material != null)
                UnityEngine.Object.DestroyImmediate(_material);
            if (_groundMaterial != null)
                UnityEngine.Object.DestroyImmediate(_groundMaterial);
            _sprite = null;
            _material = null;
            _groundMaterial = null;
            _texture = null;
            _source = null;
        }

        internal const string MaterialGuid = "71df583c5dc641098999d95ca9c74554";
        internal static Material FindSuppliedMaterial()
        {
            string path = AssetDatabase.GUIDToAssetPath(MaterialGuid);
            var material = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            // Also support projects where Unity regenerated the optional material's metadata.
            string package = FindSuppliedPackage();
            if (string.IsNullOrEmpty(package))
                return null;
            string installed = Path.Combine(Path.GetDirectoryName(package), "Installed/ForgeSpriteWithShadows.mat").Replace('\\', '/');
            return AssetDatabase.LoadAssetAtPath<Material>(installed);
        }

        private static string FindSuppliedPackage()
        {
            string path = AssetDatabase.GUIDToAssetPath("e88ce72b77874b9ea8b82d79ed6b575a");
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                return path;
            string[] scripts = AssetDatabase.FindAssets("ForgeWindow t:MonoScript");
            foreach (string guid in scripts)
            {
                string editor = Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(guid));
                // Packages/... asset paths are virtual: GetFullPath gives the folder on disk.
                path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(editor), "Integrations/URP/ForgeURP.unitypackage"));
                if (File.Exists(path))
                    return path;
            }

            return null;
        }

        // A successful return can mean an asynchronous import was started. The window resolves
        // the material after importPackageCompleted instead of assigning a premature null result.
        internal static bool InstallSuppliedMaterial(out Material material, out string error)
        {
            error = null;
            material = FindSuppliedMaterial();
            if (material != null)
                return true;
            bool urp = false;
            for (var type = GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.GetType() : null; type != null; type = type.BaseType)
                if (type.Name == "UniversalRenderPipelineAsset")
                    urp = true;
            if (!urp)
            {
                error = "Activate a URP pipeline before importing the supplied shader.";
                return false;
            }

            string source = FindSuppliedPackage();
            if (string.IsNullOrEmpty(source))
            {
                error = "The optional ForgeURP.unitypackage is missing. Reimport the Integrations/URP folder.";
                return false;
            }

            AssetDatabase.ImportPackage(source, false);
            return true;
        }
    }
}

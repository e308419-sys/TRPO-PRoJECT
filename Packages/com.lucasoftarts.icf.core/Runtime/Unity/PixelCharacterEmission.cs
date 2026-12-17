// Copyright (c) 2026 Lucasoft Arts.
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Glow layer for a forge character. Keeps a child SpriteRenderer in sync with the character's current frame and
    /// draws its emission mask additively with an HDR intensity, so lights reach Bloom while the character itself keeps
    /// any material (Sprite-Lit-Default under 2D lights, Sprite-Default, the optional URP material).
    /// Works with a PixelCharacterAnimator (live or baked) and with a static PixelCharacterView.
    /// The child is generated and never saved into scenes or prefabs.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [AddComponentMenu("2D Infinite Character Forge Core/Pixel Character Emission")]
    public sealed class PixelCharacterEmission : MonoBehaviour
    {
        public const string DefaultMaterialName = "ForgeCoreEmissionAdditive";
        private const string LayerName = "Emission (generated)";
        private static readonly int IntensityId = Shader.PropertyToID("_EmissionIntensity");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Tooltip("Additive emission material. Empty = the supplied 'Sprite Emission Additive' material.")]
        public Material material;
        [Tooltip("Use the intensity saved with the character (glow layer) or the baked animation set.")]
        public bool useCharacterIntensity = true;
        [Tooltip("HDR multiplier when Use Character Intensity is off. Above 1 reaches typical Bloom thresholds.")]
        [Min(0)]
        public float intensity = 2.5f;
        [Tooltip("Tint multiplied into the glow. HDR values brighten it further.")]
        [ColorUsage(false, true)]
        public Color tint = Color.white;
        [Tooltip("Sorting order of the glow relative to the character.")]
        public int sortingOrderOffset = 1;

        private SpriteRenderer _source;
        private SpriteRenderer _layer;
        private MaterialPropertyBlock _block;
        private PixelCharacterAnimator _animator;
        private PixelCharacterView _view;
        private Material _fallbackMaterial;

        /// <summary>The generated glow renderer (null while disabled).</summary>
        public SpriteRenderer Layer => _layer;

        /// <summary>The intensity in use this frame.</summary>
        public float EffectiveIntensity
        {
            get
            {
                if (useCharacterIntensity)
                {
                    if (_animator != null && _animator.bakedAnimations != null)
                        return _animator.bakedAnimations.emissionIntensity;
                    if (_view != null && _view.definition != null && _view.definition.glow != null)
                        return _view.definition.glow.emissionIntensity;
                }
                return intensity;
            }
        }

        private void OnEnable()
        {
            _source = GetComponent<SpriteRenderer>();
            _animator = GetComponent<PixelCharacterAnimator>();
            _view = GetComponent<PixelCharacterView>();
            EnsureLayer();
            Sync();
        }

        private void OnDisable()
        {
            // Never destroy children while the hierarchy is being deactivated; hide the layer instead.
            if (_layer != null)
                _layer.enabled = false;
        }

        private void OnDestroy()
        {
            if (_layer != null)
                ForgeTextureUtility.DestroySafe(_layer.gameObject);
            _layer = null;
            if (_fallbackMaterial != null)
                ForgeTextureUtility.DestroySafe(_fallbackMaterial);
            _fallbackMaterial = null;
        }

        private void LateUpdate()
        {
            Sync();
        }

        private void EnsureLayer()
        {
            if (_layer != null)
                return;
            // Reuse a layer left from a previous enable (DontSave children survive disable/enable).
            for (int i = 0; i < transform.childCount; i++)
            {
                var existing = transform.GetChild(i);
                if (existing.name == LayerName && existing.hideFlags == HideFlags.DontSave)
                {
                    _layer = existing.GetComponent<SpriteRenderer>();
                    if (_layer != null)
                    {
                        _block = new MaterialPropertyBlock();
                        return;
                    }
                }
            }
            var child = new GameObject(LayerName);
            child.hideFlags = HideFlags.DontSave;
            child.transform.SetParent(transform, false);
            child.layer = gameObject.layer;
            _layer = child.AddComponent<SpriteRenderer>();
            _layer.sharedMaterial = ResolveMaterial();
            _block = new MaterialPropertyBlock();
        }

        private Material ResolveMaterial()
        {
            if (material != null)
                return material;
            var supplied = Resources.Load<Material>(DefaultMaterialName);
            if (supplied != null)
                return supplied;
            if (_fallbackMaterial == null)
            {
                var shader = Shader.Find("Lucasoft/ICF Core/Sprite Emission Additive");
                if (shader != null)
                    _fallbackMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };
            }
            return _fallbackMaterial;
        }

        /// <summary>Emission sprite for the frame currently shown by the character.</summary>
        public Sprite CurrentEmissionSprite()
        {
            if (_animator == null) _animator = GetComponent<PixelCharacterAnimator>();
            if (_view == null) _view = GetComponent<PixelCharacterView>();
            if (_animator != null && _animator.isActiveAndEnabled && _animator.HasClip)
                return _animator.CurrentEmissionSprite;
            if (_view != null && _view.isActiveAndEnabled)
                return _view.EmissionSprite;
            return null;
        }

        /// <summary>Copies frame, facing, sorting and alpha to the glow layer. Runs every LateUpdate.</summary>
        public void Sync()
        {
            if (_source == null) _source = GetComponent<SpriteRenderer>();
            EnsureLayer();
            var sprite = CurrentEmissionSprite();
            var mat = ResolveMaterial();
            if (_layer.sharedMaterial != mat) _layer.sharedMaterial = mat;
            _layer.sprite = sprite;
            _layer.enabled = sprite != null && _source.enabled && mat != null;
            _layer.flipX = _source.flipX;
            _layer.flipY = _source.flipY;
            _layer.sortingLayerID = _source.sortingLayerID;
            _layer.sortingOrder = _source.sortingOrder + sortingOrderOffset;
            _layer.maskInteraction = _source.maskInteraction;
            _layer.color = new Color(1, 1, 1, _source.color.a);
            if (_block == null) _block = new MaterialPropertyBlock();
            _layer.GetPropertyBlock(_block);
            _block.SetFloat(IntensityId, EffectiveIntensity);
            _block.SetColor(ColorId, tint);
            _layer.SetPropertyBlock(_block);
        }
    }
}

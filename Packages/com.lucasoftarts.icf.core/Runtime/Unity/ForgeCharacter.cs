// Copyright (c) 2026 Lucasoft Arts.
using System;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// A generated character at runtime: its editable definition plus the Unity texture and sprite drawn from it.
    /// Change <see cref = "Definition"/> (or the style) and call <see cref = "Rebuild"/> to redraw; the same
    /// definition always produces the same pixels. Call <see cref = "Dispose"/> when you no longer need the
    /// graphics (textures created at runtime are not garbage collected by Unity).
    /// </summary>
    public sealed class ForgeCharacter : IDisposable
    {
        private Texture2D _texture;
        private Texture2D _emissionTexture;
        private Sprite _sprite;
        private Sprite _emissionSprite;
        private float _spritePixelsPerUnit;
        private Vector2 _spritePivot;
        public CharacterDefinition Definition { get; private set; }
        public StyleProfile Style { get; set; }
        public RenderResult LastRender { get; private set; }

        public ForgeCharacter(CharacterDefinition definition, StyleProfile style = null)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Style = style;
            Rebuild();
        }

        /// <summary>Engine image (row 0 = top). Use it for custom exports or atlases.</summary>
        public PixelImage Image => LastRender.Image;

        /// <summary>Point-filtered texture of the current render.</summary>
        public Texture2D Texture
        {
            get
            {
                if (_texture == null)
                    _texture = ForgeTextureUtility.ToTexture(LastRender.Image);
                return _texture;
            }
        }

        /// <summary>Emission mask of the current render (lit glow pixels, transparent elsewhere). Updated by <see cref = "Rebuild"/>.</summary>
        public PixelImage EmissionImage => LastRender.Emission;
        /// <summary>True when the current render has at least one lit glow pixel.</summary>
        public bool HasEmission => LastRender.HasEmission;
        /// <summary>Size class of the body (Large inside power armour). Sprites keep the pixel size, so a Large
        /// character is about 1.5x as tall in the scene at the same pixels per unit.</summary>
        public SizeClass Size => SizeClasses.Of(Definition);

        /// <summary>Point-filtered emission-mask texture, same size as <see cref = "Texture"/>.</summary>
        public Texture2D EmissionTexture
        {
            get
            {
                if (_emissionTexture == null)
                    _emissionTexture = ForgeTextureUtility.ToTexture(LastRender.Emission);
                return _emissionTexture;
            }
        }

        /// <summary>
        /// Sprite with its pivot between the feet, cached per pixels-per-unit value. The sprite shares the
        /// texture, so after <see cref = "Rebuild"/> it shows the new pixels without being replaced (only a
        /// canvas-size change in the style creates a new sprite; fetch it again in that case).
        /// </summary>
        public Sprite GetSprite(float pixelsPerUnit = 16f)
        {
            if (_sprite == null || !Mathf.Approximately(_spritePixelsPerUnit, pixelsPerUnit))
            {
                ForgeTextureUtility.DestroySafe(_sprite);
                _spritePivot = new Vector2(LastRender.PivotX, LastRender.PivotY);
                _sprite = ForgeTextureUtility.ToSprite(Texture, _spritePivot.x, _spritePivot.y, pixelsPerUnit, EmissionTexture);
                ForgeTextureUtility.DestroySafe(_emissionSprite);
                _emissionSprite = ForgeTextureUtility.ToSprite(EmissionTexture, _spritePivot.x, _spritePivot.y, pixelsPerUnit);
                _emissionSprite.name = "PixelCharacterEmission";
                _spritePixelsPerUnit = pixelsPerUnit;
            }

            return _sprite;
        }

        /// <summary>Replaces the gear quality (material, craft, condition per slot) and redraws.</summary>
        public void SetQuality(GearQualitySet quality)
        {
            Definition.quality = (quality ?? new GearQualitySet()).Clone();
            Definition.quality.Clamp();
            Rebuild();
        }

        /// <summary>Replaces the glow layer (lights, pattern, emission) and redraws.</summary>
        public void SetGlow(GlowParameters glow)
        {
            Definition.glow = (glow ?? new GlowParameters()).Clone();
            Definition.glow.Clamp();
            Rebuild();
        }

        /// <summary>Replaces the zombie layer (see <see cref = "Undeath.ApplyZombie"/> for stage presets) and redraws.</summary>
        public void SetZombie(ZombieParameters zombie)
        {
            Definition.zombie = (zombie ?? new ZombieParameters()).Clone();
            Definition.zombie.Clamp();
            Rebuild();
        }

        /// <summary>Emission-mask sprite matching <see cref = "GetSprite"/> (same rect, pivot and pixels per unit).</summary>
        public Sprite GetEmissionSprite(float pixelsPerUnit = 16f)
        {
            GetSprite(pixelsPerUnit);
            return _emissionSprite;
        }

        /// <summary>Replaces the definition (a copy is stored) and redraws.</summary>
        public void SetDefinition(CharacterDefinition definition)
        {
            Definition = (definition ?? throw new ArgumentNullException(nameof(definition))).Clone();
            Rebuild();
        }

        public void SetRace(CharacterRace race)
        {
            Definition = RaceChange.Apply(Definition, CharacterGenerator.Generate(race, Definition.variationSeed));
            Rebuild();
        }

        public void SetEquipment(EquipmentParameters equipment)
        {
            Definition.equipment = (equipment ?? new EquipmentParameters()).Clone();
            Definition.equipment.Clamp();
            Rebuild();
        }

        /// <summary>Redraws after the definition or style changed. The texture is updated in place.</summary>
        public void Rebuild()
        {
            LastRender = CharacterRenderer.RenderFull(Definition, Style);
            if (_emissionTexture != null)
            {
                Texture2D previousEmission = _emissionTexture;
                _emissionTexture = ForgeTextureUtility.ToTexture(LastRender.Emission, _emissionTexture);
                if (_emissionTexture != previousEmission)
                    InvalidateSprite();
            }
            if (_texture == null)
                return;
            Texture2D previous = _texture;
            _texture = ForgeTextureUtility.ToTexture(LastRender.Image, _texture);
            bool pivotMoved = _spritePivot != new Vector2(LastRender.PivotX, LastRender.PivotY);
            if (_texture != previous || pivotMoved)
                InvalidateSprite();
        }

        /// <summary>PNG bytes of the current render, upscaled by an integer factor.</summary>
        public byte[] EncodePng(int scale = 1) => ForgeTextureUtility.EncodePng(LastRender.Image, scale);
        /// <summary>PNG bytes of the current emission mask, upscaled by an integer factor.</summary>
        public byte[] EncodeEmissionPng(int scale = 1) => ForgeTextureUtility.EncodePng(LastRender.Emission, scale);
        public string ToJson(bool prettyPrint = true) => JsonUtility.ToJson(Definition, prettyPrint);
        public static ForgeCharacter FromJson(string json, StyleProfile style = null)
        {
            var definition = JsonUtility.FromJson<CharacterDefinition>(json);
            if (definition == null)
                throw new ArgumentException("JSON does not contain a character definition.", nameof(json));
            definition.Clamp();
            return new ForgeCharacter(definition, style);
        }

        public void Dispose()
        {
            InvalidateSprite();
            ForgeTextureUtility.DestroySafe(_texture);
            ForgeTextureUtility.DestroySafe(_emissionTexture);
            _texture = null;
            _emissionTexture = null;
        }

        private void InvalidateSprite()
        {
            ForgeTextureUtility.DestroySafe(_sprite);
            ForgeTextureUtility.DestroySafe(_emissionSprite);
            _sprite = null;
            _emissionSprite = null;
        }
    }
}

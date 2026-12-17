// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>Output of one render: the pixels plus the information needed to place them in a scene.</summary>
    public sealed class RenderResult
    {
        public readonly PixelImage Image;
        public readonly CharacterRig Rig;
        /// <summary>Pivot between the feet, normalised, origin bottom-left (Unity sprite convention).</summary>
        public readonly float PivotX;
        public readonly float PivotY;
        /// <summary>True when the canvas was too small and part of the character was cut off.</summary>
        public readonly bool Clipped;
        /// <summary>
        /// Emission mask, same size and pivot as <see cref = "Image"/>: every lit light pixel (suit lights, visor HUDs,
        /// cores, energy blades, bolts, beams, muzzle flashes, thruster flames) in its rendered colour, everything else
        /// transparent. Switched-off lights (Die shutdown, Hurt flicker) are absent. Never null.
        /// </summary>
        public readonly PixelImage Emission;
        /// <summary>True when <see cref = "Emission"/> holds at least one lit pixel.</summary>
        public readonly bool HasEmission;
        public RenderResult(PixelImage image, CharacterRig rig, float pivotX, float pivotY) : this(image, rig, pivotX, pivotY, rig.Clipped)
        {
        }

        public RenderResult(PixelImage image, CharacterRig rig, float pivotX, float pivotY, bool clipped) : this(image, rig, pivotX, pivotY, clipped, null)
        {
        }

        public RenderResult(PixelImage image, CharacterRig rig, float pivotX, float pivotY, bool clipped, PixelImage emission)
        {
            Image = image;
            Rig = rig;
            PivotX = pivotX;
            PivotY = pivotY;
            Clipped = clipped;
            Emission = emission ?? new PixelImage(image.Width, image.Height);
            HasEmission = Array.Exists(Emission.Pixels, p => p.a != 0);
        }
    }

    /// <summary>
    /// The procedural drawing pipeline. Pure function of (definition, style): no randomness beyond the
    /// definition's own seed, no Unity APIs, no textures loaded from disk.
    ///   1. Rig      - anatomy parameters to pixel landmarks.
    ///   2. Shapes   - parts painted back to front into a material map (no colours yet).
    ///   3. Lighting - back-edge and cast-shadow rules assign shade offsets.
    ///   4. Details  - eyes, nose, mouth, face features, neckline, buckle with fixed tones.
    ///   5. Colour   - hue-shifted ramps generated from the definition's base colours.
    ///   5b. Surface - material texture and wear (grime, scorch, sealant patches, tears, damage) and mutated skin.
    ///   6. Outline  - 1 px outline around the silhouette; mirroring for left-facing characters.
    ///   7. Light    - lit light pixels and light effects (bolts, beams, flames) form the emission mask.
    /// </summary>
    public static class CharacterRenderer
    {
        private static readonly StyleProfile DefaultStyle = StyleProfile.CreateDefault();
        public static PixelImage Render(CharacterDefinition definition, StyleProfile style = null)
        {
            return RenderFull(definition, style).Image;
        }

        public static RenderResult RenderFull(CharacterDefinition definition, StyleProfile style = null)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));
            // One pipeline for every character: frames, prostheses, mutations, lights and gear wear are all frame-based.
            return CharacterAnimationRenderer.RenderFrame(definition, ForgeAnimation.Idle, 0, style);
        }
    }
}

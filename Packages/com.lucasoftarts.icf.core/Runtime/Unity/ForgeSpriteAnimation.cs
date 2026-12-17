// Copyright (c) 2026 Lucasoft Arts.
using System;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>One lazily generated clip atlas. Dispose only transient instances; baked assets own theirs.</summary>
    public sealed class ForgeSpriteAnimation : IDisposable
    {
        public Texture2D Texture { get; private set; }
        /// <summary>Emission-mask atlas with the same layout as <see cref = "Texture"/>; null when no frame has lit pixels.</summary>
        public Texture2D EmissionTexture { get; private set; }
        public ForgeAnimationClip Clip { get; private set; }

        public ForgeSpriteAnimation(CharacterDefinition definition, ForgeAnimation animation, StyleProfile style = null, float pixelsPerUnit = 16)
        {
            int count = ForgeAnimationInfo.FrameCount(animation);
            RenderResult first = CharacterAnimationRenderer.RenderFrame(definition, animation, 0, style);
            int w = first.Image.Width, h = first.Image.Height;
            var atlas = new PixelImage(w * count, h);
            var emission = new PixelImage(w * count, h);
            bool lit = first.HasEmission;
            atlas.Blit(first.Image, 0, 0);
            emission.Blit(first.Emission, 0, 0);
            for (int i = 1; i < count; i++)
            {
                var frame = CharacterAnimationRenderer.RenderFrame(definition, animation, i, style);
                atlas.Blit(frame.Image, i * w, 0);
                emission.Blit(frame.Emission, i * w, 0);
                lit |= frame.HasEmission;
            }
            Texture = ForgeTextureUtility.ToTexture(atlas);
            Texture.name = definition.displayName + "_" + ForgeAnimationInfo.Name(animation);
            if (lit)
            {
                EmissionTexture = ForgeTextureUtility.ToTexture(emission);
                EmissionTexture.name = Texture.name + "_Emission";
            }
            Clip = new ForgeAnimationClip
            {
                animation = animation,
                framesPerSecond = ForgeAnimationInfo.FramesPerSecond(animation),
                loop = ForgeAnimationInfo.Loops(animation),
                holdLastFrame = ForgeAnimationInfo.HoldsLastFrame(animation),
                frameSeconds = new float[count],
                frames = new Sprite[count],
                emissionFrames = lit ? new Sprite[count] : null
            };
            for (int i = 0; i < count; i++)
            {
                Clip.frameSeconds[i] = ForgeAnimationInfo.FrameSeconds(animation, i);
                var rect = new Rect(i * w, 0, w, h);
                var pivot = new Vector2(first.PivotX, first.PivotY);
                var sprite = ForgeTextureUtility.CreateSprite(Texture, rect, pivot, pixelsPerUnit, EmissionTexture);
                sprite.name = ForgeAnimationInfo.Name(animation) + "_" + i.ToString("00");
                sprite.hideFlags = HideFlags.DontSave;
                Clip.frames[i] = sprite;
                if (lit)
                {
                    var glow = ForgeTextureUtility.CreateSprite(EmissionTexture, rect, pivot, pixelsPerUnit, null);
                    glow.name = sprite.name + "_Emission";
                    glow.hideFlags = HideFlags.DontSave;
                    Clip.emissionFrames[i] = glow;
                }
            }
        }

        public void Dispose()
        {
            if (Clip != null && Clip.frames != null)
                foreach (var sprite in Clip.frames)
                    ForgeTextureUtility.DestroySafe(sprite);
            if (Clip != null && Clip.emissionFrames != null)
                foreach (var sprite in Clip.emissionFrames)
                    ForgeTextureUtility.DestroySafe(sprite);
            ForgeTextureUtility.DestroySafe(Texture);
            ForgeTextureUtility.DestroySafe(EmissionTexture);
            Clip = null;
            Texture = null;
            EmissionTexture = null;
        }
    }
}

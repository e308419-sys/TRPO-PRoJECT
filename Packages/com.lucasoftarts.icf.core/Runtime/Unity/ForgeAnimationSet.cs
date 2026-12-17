// Copyright (c) 2026 Lucasoft Arts.
using System;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    [Serializable]
    public sealed class ForgeAnimationClip
    {
        public ForgeAnimation animation;
        public float framesPerSecond = 10;
        // Optional per-frame timing; older baked assets retain their uniform FPS fallback.
        public float[] frameSeconds;
        public double FrameDuration(int frame) => frameSeconds != null && frameSeconds.Length == frames.Length && frameSeconds[frame] > 0 && !float.IsInfinity(frameSeconds[frame]) ? frameSeconds[frame] : 1.0 / Math.Max(.01, framesPerSecond);
        public double FrameStart(int frame)
        {
            double t = 0;
            for (int i = 0; i < Math.Min(frame, frames.Length); i++)
                t += FrameDuration(i);
            return t;
        }

        public int FrameAt(double time)
        {
            for (int i = 0; i < frames.Length; i++)
            {
                time -= FrameDuration(i);
                if (time < 0)
                    return i;
            }

            return frames.Length - 1;
        }

        public bool loop;
        public bool holdLastFrame;
        public Sprite[] frames;
        /// <summary>
        /// Emission-mask sprites, one per frame, same rect and pivot as <see cref = "frames"/>. Null when the clip has
        /// no lit pixels or for assets baked before emission support. Used by PixelCharacterEmission.
        /// </summary>
        public Sprite[] emissionFrames;
        public Sprite EmissionFrame(int frame) => emissionFrames != null && frame >= 0 && frame < emissionFrames.Length ? emissionFrames[frame] : null;
    }

    /// <summary>Persistent sprite animation data. Share this asset between any number of baked prefabs.</summary>
    [CreateAssetMenu(menuName = "2D Infinite Character Forge Core/Animation Set", fileName = "CharacterAnimations")]
    public sealed class ForgeAnimationSet : ScriptableObject
    {
        public Facing sourceFacing = Facing.Right;
        [Tooltip("HDR multiplier used by PixelCharacterEmission for this baked set (copied from the character's glow layer).")]
        [Min(0)]
        public float emissionIntensity = 2.5f;
        public ForgeAnimationClip[] clips = new ForgeAnimationClip[0];
        public ForgeAnimationClip Find(ForgeAnimation animation)
        {
            if (clips != null)
                foreach (var clip in clips)
                    if (clip != null && clip.animation == animation)
                        return clip;
            return null;
        }
    }
}

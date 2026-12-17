// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Lightweight sprite flipbook player. Use a PixelCharacterView for procedural appearance, or assign
    /// a baked animation set without a view. No Animator Controller, physics or input-system dependency.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [AddComponentMenu("2D Infinite Character Forge Core/Pixel Character Animator")]
    public sealed class PixelCharacterAnimator : MonoBehaviour
    {
        [Tooltip("Empty: generate from PixelCharacterView. Assigned: play shared baked sprites.")]
        public ForgeAnimationSet bakedAnimations;
        public ForgeAnimation startingAnimation = ForgeAnimation.Idle;
        [Tooltip("The state one-shot animations return to: Idle for the living, Lurch for the unarmed risen dead. Use Undeath.RestAnimation(definition) to pick it from a character.")]
        public ForgeAnimation restAnimation = ForgeAnimation.Idle;
        [Min(0)]
        public float speed = 1;
        public bool useUnscaledTime;
        [Tooltip("When disabled, the character remains at its current frame.")]
        public bool playing = true;
        public ForgeAnimation CurrentAnimation { get; private set; }
        public int CurrentFrame { get; private set; }
        public bool IsComplete { get; private set; }
        /// <summary>True while a clip is assigned; its sprite (and emission sprite) is then owned by this animator.</summary>
        public bool HasClip => _clip != null && _clip.frames != null && _clip.frames.Length > 0;
        /// <summary>Emission-mask sprite of the frame on screen, or null when the clip has no lit pixels.</summary>
        public Sprite CurrentEmissionSprite => _clip != null ? _clip.EmissionFrame(CurrentFrame) : null;

        public event Action<ForgeAnimation> AnimationCompleted;
        /// <summary>One notification at the strike frame: Attack 5, Attack1 2, Attack2 4, Grab 3, Bite 3, a theme slot's StrikeFrame. Gameplay decides targets, range and damage.</summary>
        public event Action AttackMoment;
        /// <summary>Reload notification at frame 5. Gameplay owns ammunition and reload duration.</summary>
        public event Action ReloadMoment;
        /// <summary>One event per shot: Shoot at frame 2, Kneel Shoot at frame 3, every ShotFrames frame of a theme slot (automatic visual bursts included). Gameplay owns fire cadence and projectiles.</summary>
        public event Action ShootMoment;
        /// <summary>Throw: the grenade leaves the hand (frame 5). Gameplay owns the projectile, its flight and the blast.</summary>
        public event Action ThrowMoment;
        private readonly Dictionary<ForgeAnimation, ForgeSpriteAnimation> _cache = new Dictionary<ForgeAnimation, ForgeSpriteAnimation>();
        private PixelCharacterView _view;
        private SpriteRenderer _renderer;
        private ForgeAnimationClip _clip;
        private double _elapsed;
        private int _playVersion;
        private bool _sourceDirty;
        private bool _attackMomentSent;
        private bool _reloadMomentSent;
        private int _shotsSent;
        private bool _throwMomentSent;
        private void OnEnable()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _view = GetComponent<PixelCharacterView>();
            if (_view != null)
                _view.Rebuilt += OnAppearanceChanged;
            Play(startingAnimation, true);
        }

        private void OnDisable()
        {
            if (_view != null)
                _view.Rebuilt -= OnAppearanceChanged;
            if (_renderer != null)
                _renderer.sprite = null;
            ClearCache();
            _clip = null;
            if (_view != null && _view.isActiveAndEnabled)
                _view.Rebuild();
        }

        private void OnDestroy()
        {
            ClearCache();
        }

        private void OnValidate()
        {
            _sourceDirty = true;
        }

        private void Update()
        {
            if (_sourceDirty)
            {
                _sourceDirty = false;
                RebuildAnimations();
            }

            if (!playing || _clip == null || IsComplete)
                return;
            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            Advance(dt);
        }

        /// <summary>Start a state. Repeated calls to the same state do not reset it. Die requires Revive.</summary>
        public void Play(ForgeAnimation animation, bool restart = false)
        {
            ForgeAnimationInfo.Validate(animation);
            if (!restart && _clip != null && (CurrentAnimation == animation || CurrentAnimation == ForgeAnimation.Die))
                return;
            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();
            if (_view == null)
                _view = GetComponent<PixelCharacterView>();
            var next = Resolve(animation);
            if (next == null || next.frames == null || next.frames.Length == 0)
            {
                Debug.LogError("2D Infinite Character Forge Core: no frames for " + animation + ". Assign a complete baked set or a PixelCharacterView.", this);
                return;
            }

            _clip = next;
            CurrentAnimation = animation;
            CurrentFrame = 0;
            _elapsed = 0;
            IsComplete = false;
            _attackMomentSent = false;
            _reloadMomentSent = false;
            _shotsSent = 0;
            _throwMomentSent = false;
            _playVersion++;
            _renderer.sprite = _clip.frames[0];
        }

        public void Revive()
        {
            Play(restAnimation, true);
        }

        public void SetFacing(Facing facing)
        {
            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();
            // Baked art can be authored facing either direction. Use flipX directly for custom baked sets.
            if (bakedAnimations == null && _view != null)
            {
                if (_view.definition.facing != facing)
                {
                    var d = _view.definition.Clone();
                    d.facing = facing;
                    _view.SetDefinition(d);
                }

                _renderer.flipX = false;
            }
            else
                _renderer.flipX = bakedAnimations != null ? facing != bakedAnimations.sourceFacing : facing == Facing.Left;
        }

        /// <summary>
        /// Turns a live character to one of six directions (index in <see cref = "ViewPainter.DirectionNames"/>:
        /// S, SE, NE, N, NW, SW). Baked animation sets hold one view only, so they just flip.
        /// </summary>
        public void SetDirection(int direction)
        {
            ViewPainter.Direction(direction, out var view, out var facing);
            if (bakedAnimations == null && _view != null && _view.definition.view != view)
            {
                var d = _view.definition.Clone();
                d.view = view;
                d.facing = facing;
                _view.SetDefinition(d);
            }
            SetFacing(facing);
        }

        /// <summary>Manual stepping for replay/tests. Disable this component's playing flag to own the clock.</summary>
        public void Advance(float seconds)
        {
            if (_clip == null || IsComplete || float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0)
                return;
            float rate = float.IsNaN(speed) || float.IsInfinity(speed) ? 1 : Mathf.Max(0, speed);
            _elapsed += seconds * (double)rate;
            double duration = _clip.FrameStart(_clip.frames.Length);
            int count = _clip.frames.Length;
            int strikeFrame = ForgeAnimationInfo.StrikeFrame(CurrentAnimation);
            bool melee = ForgeAnimationInfo.IsThemeSlot(CurrentAnimation) && strikeFrame >= 0 || CurrentAnimation == ForgeAnimation.Attack || CurrentAnimation == ForgeAnimation.Attack1 || CurrentAnimation == ForgeAnimation.Attack2 || CurrentAnimation == ForgeAnimation.Grab || CurrentAnimation == ForgeAnimation.Bite;
            if (melee && !_attackMomentSent && _elapsed >= _clip.FrameStart(strikeFrame))
            {
                _attackMomentSent = true;
                ShowFrame(Mathf.Min(count - 1, strikeFrame));
                int attackVersion = _playVersion;
                AttackMoment?.Invoke();
                if (this == null || !isActiveAndEnabled || attackVersion != _playVersion)
                    return;
            }

            if (CurrentAnimation == ForgeAnimation.Reload && !_reloadMomentSent && _elapsed >= _clip.FrameStart(5))
            {
                _reloadMomentSent = true;
                ShowFrame(Mathf.Min(count - 1, 5));
                int reloadVersion = _playVersion;
                ReloadMoment?.Invoke();
                if (this == null || !isActiveAndEnabled || reloadVersion != _playVersion)
                    return;
            }

            if (CurrentAnimation == ForgeAnimation.Throw && !_throwMomentSent && _elapsed >= _clip.FrameStart(strikeFrame))
            {
                _throwMomentSent = true;
                ShowFrame(Mathf.Min(count - 1, strikeFrame));
                int throwVersion = _playVersion;
                ThrowMoment?.Invoke();
                if (this == null || !isActiveAndEnabled || throwVersion != _playVersion)
                    return;
            }

            // One event per shot frame (a theme slot may fire in several frames).
            int[] shotFrames = ForgeAnimationInfo.ShotFrames(CurrentAnimation);
            while (_shotsSent < shotFrames.Length && _elapsed >= _clip.FrameStart(shotFrames[_shotsSent]))
            {
                int shotFrame = shotFrames[_shotsSent++];
                ShowFrame(Mathf.Min(count - 1, shotFrame));
                int shotVersion = _playVersion;
                ShootMoment?.Invoke();
                if (this == null || !isActiveAndEnabled || shotVersion != _playVersion)
                    return;
            }

            if (_clip.loop)
            {
                _elapsed %= duration;
                ShowFrame(_clip.FrameAt(_elapsed));
                return;
            }

            ShowFrame(_clip.FrameAt(_elapsed));
            if (_elapsed < duration)
                return;
            IsComplete = true;
            int version = _playVersion;
            bool hold = _clip.holdLastFrame;
            AnimationCompleted?.Invoke(CurrentAnimation);
            if (this != null && isActiveAndEnabled && version == _playVersion && !hold)
                Play(restAnimation, true);
        }

        /// <summary>Generate every clip during a loading screen to avoid first-use generation costs.</summary>
        public void Prewarm()
        {
            if (_view == null)
                _view = GetComponent<PixelCharacterView>();
            foreach (var animation in ForgeAnimationInfo.All)
                Resolve(animation);
        }

        private void ShowFrame(int frame)
        {
            CurrentFrame = frame;
            _renderer.sprite = _clip.frames[frame];
        }

        private ForgeAnimationClip Resolve(ForgeAnimation animation)
        {
            if (bakedAnimations != null)
                return bakedAnimations.Find(animation);
            if (_view == null)
                return null;
            if (!_cache.TryGetValue(animation, out var generated))
            {
                generated = new ForgeSpriteAnimation(_view.definition, animation, _view.style != null ? _view.style.profile : null, _view.pixelsPerUnit);
                _cache.Add(animation, generated);
            }

            return generated.Clip;
        }

        private void OnAppearanceChanged()
        {
            RebuildAnimations();
        }

        /// <summary>Call after assigning a different baked set in code. Appearance edits call this automatically.</summary>
        public void RebuildAnimations()
        {
            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();
            if (_view == null)
                _view = GetComponent<PixelCharacterView>();
            // View has just assigned its static sprite. Restore the current animation even in baked mode.
            ClearCache();
            _clip = Resolve(CurrentAnimation);
            if (_clip != null && _clip.frames != null && _clip.frames.Length > 0)
                ShowFrame(Mathf.Min(CurrentFrame, _clip.frames.Length - 1));
        }

        private void ClearCache()
        {
            foreach (var generated in _cache.Values)
                generated.Dispose();
            _cache.Clear();
        }
    }
}

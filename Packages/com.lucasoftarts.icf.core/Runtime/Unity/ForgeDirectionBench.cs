// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Direction bench: one character drawn six times in a ring, each copy facing its own direction outwards (S, SE,
    /// NE, N, NW, SW), all playing the same animation in step. The panel picks the forge (the Core or an installed
    /// theme), rolls a new character and switches the animation on the fly. A one-shot holds its last frame a moment,
    /// then plays again.
    /// </summary>
    [AddComponentMenu("2D Infinite Character Forge/Samples/Direction Bench")]
    public sealed class ForgeDirectionBench : MonoBehaviour
    {
        public const string Core = "Core";

        private static readonly List<KeyValuePair<string, Func<int, CharacterDefinition>>> Forges = new List<KeyValuePair<string, Func<int, CharacterDefinition>>>();

        /// <summary>
        /// Adds a forge to the panel: its name and its character for a seed (in the editor every theme's Forge window
        /// generator is added automatically). Registering a name again replaces it.
        /// </summary>
        public static void Register(string name, Func<int, CharacterDefinition> generate)
        {
            Forges.RemoveAll(f => f.Key == name);
            Forges.Add(new KeyValuePair<string, Func<int, CharacterDefinition>>(name, generate));
        }

        [Tooltip("\"Core\" or an installed theme's name, as in the Forge window's Theme popup.")]
        public string forge = Core;
        [Tooltip("Half width and half height of the ring, in units.")]
        public Vector2 radius = new Vector2(3.4f, 2.3f);
        public int seed = 1;

        private readonly PixelCharacterAnimator[] _ring = new PixelCharacterAnimator[6];
        private string[] _forgeNames;
        private List<ForgeAnimation> _animations;
        private string[] _animationNames;
        private ForgeAnimation _animation = ForgeAnimation.Idle;
        private float _hold;
        private string _info = "";
        private Vector2 _scroll;

        private void Start()
        {
            _animations = ForgeAnimationInfo.All;
            _animationNames = ForgeAnimationInfo.AllNames;
            Spawn();
        }

        private CharacterDefinition Generate()
        {
            foreach (var f in Forges)
                if (f.Key == forge)
                    return f.Value(seed);
            forge = Core;
            var races = (CharacterRace[])Enum.GetValues(typeof(CharacterRace));
            var race = races[new System.Random(seed).Next(races.Length)];
            return CharacterGenerator.Generate(race, seed);
        }

        private void Spawn()
        {
            foreach (var c in _ring)
                if (c != null) Destroy(c.gameObject);
            var d = Generate();
            _info = (forge == Core ? d.race.ToString() : forge) + ", seed " + seed;
            for (int i = 0; i < _ring.Length; i++)
            {
                // S at the bottom, then round anticlockwise; each copy faces outwards.
                float angle = (-90 + 60 * i) * Mathf.Deg2Rad;
                ViewPainter.Direction(i, out var view, out var facing);
                var go = new GameObject("Ring " + ViewPainter.DirectionNames[i]);
                go.SetActive(false);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y, 0);
                go.AddComponent<SpriteRenderer>().sortingOrder = -Mathf.RoundToInt(go.transform.localPosition.y * 100);
                var character = go.AddComponent<PixelCharacterView>();
                var copy = d.Clone();
                copy.view = view;
                copy.facing = facing;
                character.definition = copy;
                var animator = go.AddComponent<PixelCharacterAnimator>();
                animator.startingAnimation = _animation;
                _ring[i] = animator;
                go.SetActive(true);
            }
            _hold = 0;
        }

        private void Play(ForgeAnimation animation)
        {
            _animation = animation;
            _hold = 0;
            foreach (var c in _ring)
                c.Play(animation, true);
        }

        private void Update()
        {
            if (_ring[0] == null || !_ring[0].IsComplete) return;
            _hold += Time.deltaTime;
            if (_hold < 0.7f) return;
            Play(_animation);
        }

        private void OnGUI()
        {
            if (_animationNames == null) return;
            if (_forgeNames == null || _forgeNames.Length != Forges.Count + 1)
            {
                _forgeNames = new string[Forges.Count + 1];
                _forgeNames[0] = Core;
                for (int i = 0; i < Forges.Count; i++) _forgeNames[i + 1] = Forges[i].Key;
            }
            GUILayout.BeginArea(new Rect(10, 10, 260, Screen.height - 20), GUI.skin.box);
            GUILayout.Label("Forge");
            int current = Math.Max(0, Array.IndexOf(_forgeNames, forge));
            int forgePick = GUILayout.SelectionGrid(current, _forgeNames, 2);
            if (forgePick != current)
            {
                forge = _forgeNames[forgePick];
                Spawn();
            }
            GUILayout.Label(_info);
            if (GUILayout.Button("New character", GUILayout.Height(32)))
            {
                seed = UnityEngine.Random.Range(1, 1000000);
                Spawn();
            }
            GUILayout.Label(ForgeAnimationInfo.Name(_animation));
            _scroll = GUILayout.BeginScrollView(_scroll);
            int pick = GUILayout.SelectionGrid(_animations.IndexOf(_animation), _animationNames, 2);
            if (pick >= 0 && _animations[pick] != _animation) Play(_animations[pick]);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}

// Copyright (c) 2026 Lucasoft Arts.
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Shows a procedurally drawn character on a SpriteRenderer, in edit mode and in play mode.
    /// Every Inspector change redraws immediately. Right-click the component header for
    /// "Generate From Seed", "Randomize Seed" and "Export PNG".
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [AddComponentMenu("2D Infinite Character Forge Core/Pixel Character View")]
    public sealed class PixelCharacterView : MonoBehaviour
    {
        [Tooltip("Seed used by 'Generate From Seed' (component context menu) and by Generate On Awake.")]
        public int seed = 1;
        public CharacterRole role = CharacterRole.Commoner;
        [Tooltip("Stick, gear grade, prostheses, mutation and zombie stage used when generating from the seed.")]
        public CoreOptions options = new CoreOptions();
        [Tooltip("Race used when generating from the seed.")]
        public CharacterRace race = CharacterRace.Human;
        [Tooltip("Optional custom race preset. When set, it is used instead of Race.")]
        public RacePresetAsset racePreset;
        [Tooltip("In play mode, replace the definition with the one generated from the seed when the object awakes.")]
        public bool generateOnAwake = false;
        [Tooltip("Optional style profile asset. Empty = built-in pixel style.")]
        public StyleProfileAsset style;
        [Tooltip("Texture pixels per world unit. 16 makes a 32 px canvas two units wide.")]
        [Min(0.01f)]
        public float pixelsPerUnit = 16f;
        public CharacterDefinition definition = new CharacterDefinition();
        public event System.Action Rebuilt;
        private ForgeCharacter _character;
        private SpriteRenderer _renderer;
        private bool _dirty = true;
        /// <summary>The runtime character behind this view (texture, sprite, JSON helpers).</summary>
        public ForgeCharacter Character
        {
            get
            {
                if (_character == null || _dirty)
                    Rebuild();
                return _character;
            }
        }

        private void Awake()
        {
            if (Application.isPlaying && generateOnAwake)
                definition = GenerateDefinition(seed);
        }

        private void OnEnable()
        {
            _dirty = true;
            Rebuild();
        }

        private void OnDisable()
        {
            if (_renderer != null)
                _renderer.sprite = null;
            if (_character != null)
                _character.Dispose();
            _character = null;
        }

        private void OnValidate()
        {
            // Applying the sprite inside OnValidate is not allowed, so redraw on the next update.
            _dirty = true;
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
        }

        private void Update()
        {
            if (_dirty)
                Rebuild();
        }

        /// <summary>Emission-mask sprite of the static render, or null when nothing is lit. Used by PixelCharacterEmission.</summary>
        /// <summary>Size class of the character (Large inside power armour). Use it for colliders and spacing.</summary>
        public SizeClass SizeClass => SizeClasses.Of(definition);

        public Sprite EmissionSprite
        {
            get
            {
                var character = Character;
                return character != null && character.HasEmission ? character.GetEmissionSprite(pixelsPerUnit) : null;
            }
        }

        /// <summary>Redraws from the current definition and style.</summary>
        public void Rebuild()
        {
            _dirty = false;
            if (definition == null)
                definition = new CharacterDefinition();
            StyleProfile profile = style != null ? style.profile : null;
            if (_character == null)
            {
                _character = new ForgeCharacter(definition.Clone(), profile);
            }
            else
            {
                _character.Style = profile;
                _character.SetDefinition(definition);
            }

            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();
            _renderer.sprite = _character.GetSprite(pixelsPerUnit);
            Rebuilt?.Invoke();
        }

        /// <summary>Replaces the definition with a freshly generated one of the selected race.</summary>
        public void GenerateFromSeed(int newSeed)
        {
            seed = newSeed;
            definition = GenerateDefinition(newSeed);
            Rebuild();
        }

        /// <summary>Definition for a seed using <see cref = "racePreset"/> if set, otherwise <see cref = "race"/>.</summary>
        public CharacterDefinition GenerateDefinition(int forSeed)
        {
            var preset = racePreset != null && racePreset.preset != null ? racePreset.preset : RaceLibrary.PickVariant(race, forSeed);
            return CharacterGenerator.Generate(preset, forSeed, options);
        }

        /// <summary>Sets every gear slot to a grade (material, craft and condition) and redraws.</summary>
        public void SetGrade(GearGrade grade, int forSeed, bool mixed = false)
        {
            if (definition == null) definition = new CharacterDefinition();
            CharacterGenerator.ApplyQuality(definition, grade, forSeed, mixed);
            Rebuild();
        }

        /// <summary>Replaces the gear quality (per-slot material, craft, condition, wear seed) and redraws.</summary>
        public void SetQuality(GearQualitySet quality)
        {
            if (definition == null) definition = new CharacterDefinition();
            definition.quality = (quality ?? new GearQualitySet()).Clone();
            definition.quality.Clamp();
            Rebuild();
        }

        /// <summary>
        /// Rebuilds the zombie layer as a stage preset (None = alive again) and redraws. Race, outfit, gear and the space
        /// layer stay; with <paramref name = "dropGear"/> the dead let go of weapon and shield from Risen on. Androids and
        /// droids cannot turn.
        /// </summary>
        public void SetZombieStage(ZombieStage stage, int forSeed, bool dropGear = false)
        {
            if (definition == null) definition = new CharacterDefinition();
            Undeath.ApplyZombie(definition, stage, forSeed, dropGear);
            Rebuild();
        }

        /// <summary>Continuous zombification, 0 (alive) ... 100 (a bare skeleton), for one character turning gradually.</summary>
        public void SetZombieProgress(int progress, int forSeed)
        {
            if (definition == null) definition = new CharacterDefinition();
            Undeath.SetZombieProgress(definition, progress, forSeed);
            Rebuild();
        }

        /// <summary>Replaces the whole zombie layer (a copy is stored) and redraws.</summary>
        public void SetZombie(ZombieParameters zombie)
        {
            if (definition == null) definition = new CharacterDefinition();
            definition.zombie = (zombie ?? new ZombieParameters()).Clone();
            definition.zombie.Clamp();
            Rebuild();
        }

        /// <summary>Replaces the prostheses and redraws.</summary>
        public void SetProsthetics(ProstheticParameters prosthetics)
        {
            if (definition == null) definition = new CharacterDefinition();
            definition.prosthetics = (prosthetics ?? new ProstheticParameters()).Clone();
            definition.prosthetics.Clamp();
            Rebuild();
        }

        /// <summary>Replaces the mutation layer and redraws.</summary>
        public void SetMutations(MutationParameters mutations)
        {
            if (definition == null) definition = new CharacterDefinition();
            definition.mutations = (mutations ?? new MutationParameters()).Clone();
            definition.mutations.Clamp();
            Rebuild();
        }

        public void SetEquipment(EquipmentParameters equipment)
        {
            if (definition == null)
                definition = new CharacterDefinition();
            definition.equipment = (equipment ?? new EquipmentParameters()).Clone();
            definition.equipment.Clamp();
            Rebuild();
        }

        public void SetRace(CharacterRace newRace)
        {
            race = newRace;
            racePreset = null;
            SetDefinition(RaceChange.Apply(definition ?? new CharacterDefinition(), CharacterGenerator.Generate(race, seed)));
        }

        public void SetRace(RacePreset preset)
        {
            var generated = CharacterGenerator.Generate(preset, seed);
            race = generated.race;
            racePreset = null;
            SetDefinition(RaceChange.Apply(definition ?? new CharacterDefinition(), generated));
        }

        public void GenerateFromSeed(int newSeed, CharacterRace newRace)
        {
            race = newRace;
            racePreset = null;
            GenerateFromSeed(newSeed);
        }

        /// <summary>Shows a copy of <paramref name = "newDefinition"/>.</summary>
        public void SetDefinition(CharacterDefinition newDefinition)
        {
            definition = newDefinition.Clone();
            race = definition.race;
            role = definition.role;
            Rebuild();
        }
#if UNITY_EDITOR
        [ContextMenu("Generate From Seed")]
        private void GenerateFromSeedMenu()
        {
            UnityEditor.Undo.RecordObject(this, "Generate Pixel Character");
            GenerateFromSeed(seed);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        [ContextMenu("Randomize Seed")]
        private void RandomizeSeedMenu()
        {
            UnityEditor.Undo.RecordObject(this, "Randomize Pixel Character");
            GenerateFromSeed(Random.Range(0, int.MaxValue));
            UnityEditor.EditorUtility.SetDirty(this);
        }

        [ContextMenu("Export PNG (8x)...")]
        private void ExportPngMenu()
        {
            string path = UnityEditor.EditorUtility.SaveFilePanel("Export character PNG", "", definition.displayName + ".png", "png");
            if (string.IsNullOrEmpty(path)) return;
            System.IO.File.WriteAllBytes(path, Character.EncodePng(8));
        }
#endif
    }
}

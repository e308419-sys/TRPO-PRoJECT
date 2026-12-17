// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Turning any organic character into a zombie, step by step, and the animation rules that go with it. Every method
    /// changes only the zombie layer: race, face, outfit, gear, quality and the space layer stay as they are.
    /// Androids and droids are machines: they cannot turn (<see cref = "CanTurn"/>).
    /// </summary>
    public static class Undeath
    {
        /// <summary>True for bodies the zombie layer applies to: organic characters of every race, in or out of power armour.</summary>
        public static bool CanTurn(CharacterDefinition d) => d != null && ForgeLayers.CanTurn(d);

        private static readonly string[] GhostLights = { "#9FF3FF", "#9FF3FF", "#8CFFB0", "#F2F6FF", "#C7B8FF" };

        /// <summary>
        /// Turns the character into its own ghost: spectral 1-100 makes it translucent in a ghost light (the glow
        /// colour) and floating; the legs fade into a wisp from 50 on; 0 makes it solid and grounded again. Keeps
        /// clothes and gear.
        /// </summary>
        public static void ApplySpirit(CharacterDefinition d, int spectral, int seed)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            d.Clamp();
            var h = d.spirit;
            h.spectral = Math.Max(0, Math.Min(100, spectral));
            h.floating = h.spectral > 0;
            h.wisp = h.spectral >= 50;
            if (h.spectral > 0)
                d.glow.glowColor = PixelColor.FromHex(ForgeRandom.ForFeature(seed, "spirit").Pick(GhostLights));
        }

        /// <summary>
        /// Rebuilds the zombie layer as a stage preset (None turns the character back to the living). From Risen on the
        /// dead let go of their weapon and shield when <paramref name = "dropGear"/> is true; otherwise their arms stay whole
        /// so they can keep holding them. Androids and droids are left unchanged.
        /// </summary>
        public static void ApplyZombie(CharacterDefinition d, ZombieStage stage, int seed, bool dropGear = false)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            d.Clamp();
            if (!CanTurn(d))
            {
                d.zombie = new ZombieParameters();
                return;
            }
            if (dropGear && stage >= ZombieStage.Risen)
            {
                d.equipment.weapon = WeaponKind.None;
                d.equipment.shield = ShieldKind.None;
            }
            // Power-armour shells keep both arms: the shell holds the limbs together.
            bool keepArms = IsArmed(d) || IsShell(d);
            d.zombie.Randomize(seed, stage, keepArms);
            d.Clamp();
        }

        /// <summary>
        /// Continuous zombification, 0 (alive) ... 100 (a bare skeleton): see <see cref = "ZombieParameters.SetProgress"/>.
        /// Keep the seed fixed and raise the progress to turn one character gradually. Arms stay whole while the character
        /// holds gear or wears power armour.
        /// </summary>
        public static void SetZombieProgress(CharacterDefinition d, int progress, int seed)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            d.Clamp();
            if (!CanTurn(d))
            {
                d.zombie = new ZombieParameters();
                return;
            }
            d.zombie.SetProgress(seed, progress, IsArmed(d) || IsShell(d));
            d.Clamp();
        }

        /// <summary>
        /// Render-copy rules: machines never show the zombie layer, power-armour shells keep their arms, and worn gear is
        /// drawn at the zombie stage's lower condition. Call on the copy the renderer draws, never on stored data.
        /// </summary>
        public static void Prepare(CharacterDefinition d)
        {
            if (d == null) return;
            if (!CanTurn(d))
            {
                d.zombie = new ZombieParameters();
                return;
            }
            var z = d.zombie;
            if (!z.Any) return;
            if (IsShell(d))
            {
                z.rightArm = z.leftArm = ZombieArm.Whole;
                z.bones &= ~(ExposedBone.Ribs | ExposedBone.Forearm);
                z.wounds &= ~(ZombieWounds.ArmBite | ZombieWounds.LegWound);
                z.bandage = false;
            }
            Infection.DecayWornGear(d);
        }

        // ---- Animation rules ---------------------------------------------------------------------------------

        /// <summary>True for the risen dead (Risen or later, or a skeleton) that the layer is drawn on.</summary>
        public static bool IsRisen(CharacterDefinition d) => CanTurn(d) && d.zombie != null && (d.zombie.stage >= ZombieStage.Risen || d.zombie.skeletal);

        /// <summary>True when the character holds a weapon or a shield.</summary>
        public static bool IsArmed(CharacterDefinition d) => d != null && d.equipment != null && (d.equipment.weapon != WeaponKind.None || d.equipment.shield != ShieldKind.None);

        private static bool IsShell(CharacterDefinition d) => ForgeLayers.Frame(d) == ArmorFrame.PowerArmor;

        /// <summary>
        /// The walk that suits the character: Shamble for the unarmed risen dead, Walk for the rest (an armed zombie or
        /// skeleton keeps its weapon and marches).
        /// </summary>
        public static ForgeAnimation MoveAnimation(CharacterDefinition d) => IsRisen(d) && !IsArmed(d) ? ForgeAnimation.Shamble : ForgeAnimation.Walk;

        /// <summary>
        /// The state one-shots should return to: Lurch for the unarmed risen dead, Idle otherwise (armed undead stand
        /// ready with their weapon).
        /// </summary>
        public static ForgeAnimation RestAnimation(CharacterDefinition d) => IsRisen(d) && !IsArmed(d) ? ForgeAnimation.Lurch : ForgeAnimation.Idle;
    }
}

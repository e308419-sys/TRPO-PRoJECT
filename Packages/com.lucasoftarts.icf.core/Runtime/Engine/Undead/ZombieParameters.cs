// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    // Enum values are serialized as integers: new members are only ever appended.

    /// <summary>
    /// Zombification, step by step. A stage is a seeded preset; every detail stays editable afterwards.
    ///   Bitten  - a fresh bite (often bandaged), the first pallor.
    ///   Turning - grey skin, dark veins, sunken bloodshot eyes.
    ///   Risen   - the dead walk: clouded eyes, slack bloody mouth, wounds, blood down the front.
    ///   Rotting - rot patches, torn cheek or exposed ribs, hair coming out, clothes in shreds.
    ///   Decayed - bone shows through: jaw, skull, ribs or a forearm; empty eye sockets.
    ///   Skeleton - nothing but bone: a bare skull, ribcage, spine, pelvis and bone limbs; the clothes hang in rags
    ///              and only metal gear (helmet, mail, weapon, shield) has lasted.
    /// </summary>
    public enum ZombieStage { None, Bitten, Turning, Risen, Rotting, Decayed, Skeleton }

    /// <summary>Eye of an infected character. Empty is a dark socket.</summary>
    public enum InfectedEye { Normal, Bloodshot, Clouded, Empty }

    /// <summary>Open wounds. Any combination is allowed.</summary>
    [Flags]
    public enum ZombieWounds
    {
        None = 0,
        /// <summary>Bite on the side of the neck.</summary>
        NeckBite = 1,
        /// <summary>Bite on the near forearm.</summary>
        ArmBite = 2,
        /// <summary>The near cheek is torn open and the teeth show.</summary>
        TornCheek = 4,
        /// <summary>A ragged hole in the chest (through the clothes and armour).</summary>
        ChestWound = 8,
        /// <summary>Torn trouser leg over a wound.</summary>
        LegWound = 16,
    }

    /// <summary>Bone showing through. Any combination is allowed.</summary>
    [Flags]
    public enum ExposedBone
    {
        None = 0,
        /// <summary>The lower jaw is bare bone with teeth.</summary>
        Jaw = 1,
        /// <summary>A bare patch of skull on the crown.</summary>
        Skull = 2,
        /// <summary>Ribs show through torn clothes.</summary>
        Ribs = 4,
        /// <summary>The far forearm is bare bone.</summary>
        Forearm = 8,
    }

    /// <summary>One arm of a zombie: whole, or torn off below the shoulder.</summary>
    public enum ZombieArm { Whole, Stump }

    /// <summary>
    /// The zombie layer. It works on every organic race (humans, fantasy races and aliens) and on top of every other
    /// layer: a zombie trooper keeps the plate and the suit, which decay with the body (see <see cref = "gearDecay"/>).
    /// Inside power armour the head turns and the shell is battered. Androids and droids are machines: the layer is
    /// kept in their data but not drawn. Skin colour is mixed towards
    /// <see cref = "corpseColor"/> by <see cref = "pallor"/>; rot, veins and blood are surface effects that stay attached
    /// to their part in every animation frame.
    /// </summary>
    [Serializable]
    public sealed class ZombieParameters
    {
        /// <summary>The preset the details were last generated from. Informational: the renderer draws the fields below.</summary>
        public ZombieStage stage = ZombieStage.None;
        /// <summary>0 = living skin colour, 100 = full corpse colour.</summary>
        [ForgeRange(0, 100)]
        public int pallor;
        /// <summary>Rot patches and raw spots on the skin.</summary>
        [ForgeRange(0, 100)]
        public int rot;
        /// <summary>Blood around the mouth, down the front, on the hands and on the clothes.</summary>
        [ForgeRange(0, 100)]
        public int blood;
        /// <summary>Dark veins under the skin (the turning stage).</summary>
        public bool veins;
        /// <summary>Dark rings under sunken eyes.</summary>
        public bool sunkenEyes;
        /// <summary>The mouth hangs open in every frame (it also opens in the Bite animation).</summary>
        public bool slackJaw;
        /// <summary>Hair (and beard) coming out in patches.</summary>
        public bool hairLoss;
        /// <summary>A bandage over the bite.</summary>
        public bool bandage;
        public InfectedEye rightEye = InfectedEye.Normal;
        public InfectedEye leftEye = InfectedEye.Normal;
        public ZombieWounds wounds = ZombieWounds.None;
        public ExposedBone bones = ExposedBone.None;
        /// <summary>Right (near, weapon) arm.</summary>
        public ZombieArm rightArm = ZombieArm.Whole;
        /// <summary>Left (far, shield) arm.</summary>
        public ZombieArm leftArm = ZombieArm.Whole;
        /// <summary>
        /// Clothes rot with the body (grime, shreds and holes), and worn gear (headwear, armour, outfit and life support) is
        /// drawn at a lower condition (render-time; the stored quality is unchanged).
        /// </summary>
        public bool gearDecay = true;
        public PixelColor corpseColor = PixelColor.FromHex("#93A08A");
        public PixelColor bloodColor = PixelColor.FromHex("#8E2121");
        /// <summary>
        /// Nothing but bone (the Skeleton stage): skull face, ribcage, spine, pelvis and bone arms and legs. Hair, ears,
        /// skin details and shoes are drawn away at render time only; the stored appearance is kept, so turning
        /// this off brings the character back exactly.
        /// </summary>
        public bool skeletal;
        /// <summary>How much of the clothes is left on a skeleton, 0 (none) ... 100 (most of it, in rags). Metal gear always stays.</summary>
        [ForgeRange(0, 100)]
        public int remnants = 25;
        /// <summary>Colour of bare bone (skeletons, bare jaw, skull, ribs and forearm).</summary>
        public PixelColor boneColor = PixelColor.FromHex("#DCD2B8");
        /// <summary>The cold light in a skeleton's eye sockets (when the sockets are not empty).</summary>
        public PixelColor socketColor = PixelColor.FromHex("#9FD8EC");

        public bool Any => stage != ZombieStage.None || pallor > 0 || rot > 0 || blood > 0 || veins || sunkenEyes || slackJaw || hairLoss || bandage ||
                           rightEye != InfectedEye.Normal || leftEye != InfectedEye.Normal || wounds != ZombieWounds.None || bones != ExposedBone.None ||
                           rightArm != ZombieArm.Whole || leftArm != ZombieArm.Whole || skeletal;
        public bool Has(ZombieWounds w) => (wounds & w) != 0;
        public bool Has(ExposedBone b) => (bones & b) != 0;
        public InfectedEye Eye(bool near) => near ? rightEye : leftEye;
        public ZombieArm Arm(bool near) => near ? rightArm : leftArm;

        public ZombieParameters Clone() => (ZombieParameters)MemberwiseClone();

        public void Clamp()
        {
            if (!Enum.IsDefined(typeof(ZombieStage), stage)) stage = ZombieStage.None;
            if (!Enum.IsDefined(typeof(InfectedEye), rightEye)) rightEye = InfectedEye.Normal;
            if (!Enum.IsDefined(typeof(InfectedEye), leftEye)) leftEye = InfectedEye.Normal;
            if (!Enum.IsDefined(typeof(ZombieArm), rightArm)) rightArm = ZombieArm.Whole;
            if (!Enum.IsDefined(typeof(ZombieArm), leftArm)) leftArm = ZombieArm.Whole;
            wounds &= ZombieWounds.NeckBite | ZombieWounds.ArmBite | ZombieWounds.TornCheek | ZombieWounds.ChestWound | ZombieWounds.LegWound;
            bones &= ExposedBone.Jaw | ExposedBone.Skull | ExposedBone.Ribs | ExposedBone.Forearm;
            pallor = Clamp100(pallor);
            remnants = Clamp100(remnants);
            rot = Clamp100(rot);
            blood = Clamp100(blood);
        }

        internal static int Clamp100(int v) => Math.Max(0, Math.Min(100, v));

        /// <summary>Corpse tones that read on every skin: grey-green, ash, cold blue-grey, clay and moss.</summary>
        public static readonly PixelColor[] CorpsePresets =
        {
            PixelColor.FromHex("#93A08A"), PixelColor.FromHex("#A3A69A"), PixelColor.FromHex("#8E9AA6"), PixelColor.FromHex("#9C9282"), PixelColor.FromHex("#8A9670"),
        };

        /// <summary>Old bone: ivory, bleached, tomb-brown and moss-stained.</summary>
        public static readonly PixelColor[] BonePresets =
        {
            PixelColor.FromHex("#DCD2B8"), PixelColor.FromHex("#E6E0CF"), PixelColor.FromHex("#C9B994"), PixelColor.FromHex("#C4C3A4"),
        };

        /// <summary>Light in a skeleton's sockets: cold blue, pale green, ember and violet.</summary>
        public static readonly PixelColor[] SocketPresets =
        {
            PixelColor.FromHex("#9FD8EC"), PixelColor.FromHex("#9FD8EC"), PixelColor.FromHex("#B8F0A0"), PixelColor.FromHex("#FF8A4A"), PixelColor.FromHex("#C6A8FF"),
        };

        /// <summary>
        /// Seeded preset for a stage. Zombie wounds are mostly one-sided, and every stage includes the previous one's signs.
        /// <paramref name = "keepArms"/> keeps both arms whole (for characters that should still hold their gear).
        /// </summary>
        public void Randomize(int seed, ZombieStage preset, bool keepArms = false)
        {
            var rng = ForgeRandom.ForFeature(seed, "zombie");
            stage = preset;
            pallor = rot = blood = 0;
            veins = sunkenEyes = slackJaw = hairLoss = bandage = false;
            rightEye = leftEye = InfectedEye.Normal;
            wounds = ZombieWounds.None;
            bones = ExposedBone.None;
            rightArm = leftArm = ZombieArm.Whole;
            skeletal = false;
            remnants = 25;
            corpseColor = rng.Pick(CorpsePresets);
            boneColor = rng.Pick(BonePresets);
            socketColor = rng.Pick(SocketPresets);
            if (preset == ZombieStage.None) return;
            var bite = rng.Chance(55) ? ZombieWounds.ArmBite : ZombieWounds.NeckBite;
            switch (preset)
            {
                case ZombieStage.Bitten:
                    wounds = bite;
                    pallor = rng.Range(15, 25);
                    blood = rng.Range(30, 45);
                    bandage = bite == ZombieWounds.ArmBite && rng.Chance(60);
                    sunkenEyes = rng.Chance(50);
                    break;
                case ZombieStage.Turning:
                    wounds = bite;
                    pallor = rng.Range(35, 50);
                    blood = rng.Range(20, 40);
                    veins = true;
                    sunkenEyes = true;
                    bandage = rng.Chance(40);
                    rightEye = InfectedEye.Bloodshot;
                    leftEye = rng.Chance(70) ? InfectedEye.Bloodshot : InfectedEye.Normal;
                    break;
                case ZombieStage.Risen:
                    wounds = bite | (rng.Chance(35) ? ZombieWounds.ChestWound : ZombieWounds.None) | (rng.Chance(30) ? ZombieWounds.LegWound : ZombieWounds.None);
                    pallor = rng.Range(65, 80);
                    rot = rng.Range(5, 18);
                    blood = rng.Range(55, 80);
                    veins = rng.Chance(60);
                    sunkenEyes = true;
                    slackJaw = rng.Chance(60);
                    rightEye = InfectedEye.Clouded;
                    leftEye = rng.Chance(80) ? InfectedEye.Clouded : InfectedEye.Bloodshot;
                    break;
                case ZombieStage.Rotting:
                    wounds = bite | ZombieWounds.TornCheek | (rng.Chance(50) ? ZombieWounds.ChestWound : ZombieWounds.LegWound);
                    pallor = rng.Range(80, 89);
                    rot = rng.Range(35, 55);
                    blood = rng.Range(45, 70);
                    sunkenEyes = true;
                    slackJaw = rng.Chance(70);
                    hairLoss = rng.Chance(60);
                    rightEye = InfectedEye.Clouded;
                    leftEye = rng.Chance(30) ? InfectedEye.Empty : InfectedEye.Clouded;
                    if (rng.Chance(40)) bones |= ExposedBone.Ribs;
                    if (!keepArms && rng.Chance(15)) leftArm = ZombieArm.Stump;
                    break;
                case ZombieStage.Skeleton:
                    // Nothing left to rot: bone, rags and old blood on the gear.
                    skeletal = true;
                    // No flesh is left; pallor stays at its peak so progress only ever grows paler (the skeleton
                    // itself is drawn in bone colour).
                    pallor = 100;
                    remnants = rng.Range(15, 35);
                    blood = rng.Range(0, 12);
                    hairLoss = true;
                    bool lit = rng.Chance(60);
                    rightEye = lit ? InfectedEye.Normal : InfectedEye.Empty;
                    leftEye = lit ? InfectedEye.Normal : InfectedEye.Empty;
                    if (!keepArms && rng.Chance(12)) leftArm = ZombieArm.Stump;
                    break;
                default:
                    wounds = ZombieWounds.TornCheek | (rng.Chance(60) ? ZombieWounds.ChestWound : ZombieWounds.None) | (rng.Chance(50) ? ZombieWounds.LegWound : ZombieWounds.None);
                    pallor = rng.Range(90, 100);
                    rot = rng.Range(60, 80);
                    blood = rng.Range(25, 45);
                    sunkenEyes = true;
                    slackJaw = true;
                    hairLoss = true;
                    rightEye = rng.Chance(60) ? InfectedEye.Empty : InfectedEye.Clouded;
                    leftEye = InfectedEye.Empty;
                    bones = ExposedBone.Jaw | (rng.Chance(60) ? ExposedBone.Skull : ExposedBone.None) | (rng.Chance(60) ? ExposedBone.Ribs : ExposedBone.None) | (rng.Chance(45) ? ExposedBone.Forearm : ExposedBone.None);
                    if (!keepArms && rng.Chance(30)) leftArm = ZombieArm.Stump;
                    if (!keepArms && rng.Chance(10)) rightArm = ZombieArm.Stump;
                    break;
            }
        }

        /// <summary>
        /// Continuous zombification, 0 (alive) ... 100 (a bare skeleton). The seed fixes the corpse colour and where the
        /// bite is for every stage, so the same seed at rising values reads as one character turning. Each stage owns a
        /// band of the scale (Bitten 1-17, Turning 18-34, Risen 35-50, Rotting 51-67, Decayed 68-84, Skeleton 85-100,
        /// see <see cref = "Infection.StageAt"/>); pallor, rot and blood are blended from the previous stage within the band.
        /// </summary>
        public void SetProgress(int seed, int progress, bool keepArms = false)
        {
            progress = Clamp100(progress);
            var stageNow = Infection.StageAt(progress);
            if (stageNow == ZombieStage.None)
            {
                Randomize(seed, ZombieStage.None, keepArms);
                return;
            }
            var previous = new ZombieParameters();
            previous.Randomize(seed, stageNow - 1, keepArms);
            Randomize(seed, stageNow, keepArms);
            double t = Infection.BandFraction(progress);
            pallor = Lerp(previous.pallor, pallor, t);
            rot = Lerp(previous.rot, rot, t);
            blood = Lerp(previous.blood, blood, t);
            // Signs from the previous stage that this stage's preset happens to lack stay until the band is half done.
            if (t < 0.5)
            {
                wounds |= previous.wounds;
                bandage |= previous.bandage && !Has(ZombieWounds.ChestWound);
            }
        }

        private static int Lerp(int a, int b, double t) => (int)Math.Round(a + (b - a) * t, MidpointRounding.AwayFromZero);
    }

    /// <summary>Shared rules of the zombie layer.</summary>
    public static class Infection
    {
        /// <summary>Number of stages after None (Bitten ... Skeleton).</summary>
        public const int StageCount = 6;

        /// <summary>How many condition points a zombie stage takes from helmets and armour (and how much the clothes rot).</summary>
        public static int Decay(ZombieStage stage)
        {
            switch (stage)
            {
                case ZombieStage.Turning: return 5;
                case ZombieStage.Risen: return 20;
                case ZombieStage.Rotting: return 40;
                case ZombieStage.Decayed: return 60;
                case ZombieStage.Skeleton: return 80;
                default: return 0;
            }
        }

        /// <summary>Clothing decay of a definition, 0 ... 80 (0 when <see cref = "ZombieParameters.gearDecay"/> is off).</summary>
        public static int ClothDecay(CharacterDefinition d)
        {
            if (d == null || d.zombie == null || !d.zombie.gearDecay) return 0;
            return d.zombie.skeletal ? Math.Max(Decay(ZombieStage.Skeleton), Decay(d.zombie.stage)) : Decay(d.zombie.stage);
        }

        /// <summary>True for the gear the body wears (headwear, armour, outfit, life support): weapons, shields and prostheses do not rot.</summary>
        public static bool IsWorn(GearSlot slot) => slot == GearSlot.Headwear || slot == GearSlot.Armor || slot == GearSlot.Outfit || slot == GearSlot.Accessories;

        /// <summary>
        /// Lowers the condition of every worn slot by the zombie decay. Call on the render copy only: the stored quality is
        /// never changed.
        /// </summary>
        public static void DecayWornGear(CharacterDefinition d)
        {
            int decay = ClothDecay(d);
            if (decay == 0 || d.quality == null) return;
            foreach (var slot in GearQualitySet.Slots)
            {
                if (!IsWorn(slot)) continue;
                var q = d.quality[slot];
                q.condition = Math.Max(0, q.condition - decay);
            }
        }

        /// <summary>Lowest progress value of each stage's band (index = stage); the band ends where the next begins.</summary>
        private static readonly int[] BandStart = { 0, 1, 18, 35, 51, 68, 85, 101 };

        /// <summary>The stage of a continuous progress value (see <see cref = "ZombieParameters.SetProgress"/>).</summary>
        public static ZombieStage StageAt(int progress)
        {
            progress = ZombieParameters.Clamp100(progress);
            if (progress <= 0) return ZombieStage.None;
            int stage = 1;
            while (stage < StageCount && progress >= BandStart[stage + 1]) stage++;
            return (ZombieStage)stage;
        }

        /// <summary>Progress at the middle of a stage's band (Bitten 9 ... Skeleton 93; None 0).</summary>
        public static int ProgressOf(ZombieStage stage)
        {
            int s = (int)stage;
            if (s <= 0) return 0;
            s = Math.Min(StageCount, s);
            return (BandStart[s] + BandStart[s + 1] - 1) / 2;
        }

        /// <summary>How far into its stage's band a progress value is, 0 ... 1 (1 at the band's last value).</summary>
        public static double BandFraction(int progress)
        {
            progress = ZombieParameters.Clamp100(progress);
            if (progress <= 0) return 0;
            int s = (int)StageAt(progress);
            int start = BandStart[s], end = BandStart[s + 1] - 1;
            return Math.Min(1.0, (progress - start + 1) / (double)(end - start + 1));
        }
    }
}

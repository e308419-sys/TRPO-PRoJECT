// Copyright (c) 2026 Lucasoft Arts.
using System;
namespace LucasoftArts.InfiniteCharacterForge
{
    // Enum values are serialized as integers: new members are only ever appended.

    /// <summary>Mutation scale. A level is a seeded preset; every mutation stays editable afterwards.</summary>
    public enum MutationLevel { None, Touched, Mutated, Twisted, Abomination }

    /// <summary>Surface of exposed skin. Applied to every skin pixel (face, hands, bare arms and torso).</summary>
    public enum MutantSkin { Normal, Blotched, Scaly, Peeling, Lesions }

    /// <summary>Where growths sit. Any combination is allowed.</summary>
    [Flags]
    public enum MutantGrowths { None = 0, Head = 1, Shoulder = 2, Back = 4, Arm = 8 }

    /// <summary>Overgrown: thick bare arm with a heavy fist. Claw: bony talons for a hand. Withered: a thin stick arm.</summary>
    public enum MutantArm { Normal, Overgrown, Claw, Withered }
    public enum MutantEye { Normal, Milky, Bulging }

    [Serializable]
    public sealed class MutationSide
    {
        public MutantArm arm;
        public MutantEye eye;
        public MutationSide Clone() => (MutationSide)MemberwiseClone();
        public void Clamp()
        {
            if (!Enum.IsDefined(typeof(MutantArm), arm)) arm = MutantArm.Normal;
            if (!Enum.IsDefined(typeof(MutantEye), eye)) eye = MutantEye.Normal;
        }
    }

    /// <summary>
    /// A mutation layer that works on any race. Mutations are painted on the race's own body: an orc with an
    /// overgrown arm keeps its tusks, a gnome with scaly skin keeps its bulb nose. A prosthetic arm on a side
    /// replaces that side's mutant arm.
    /// </summary>
    [Serializable]
    public sealed class MutationParameters
    {
        /// <summary>The preset the mutations were last generated from. Informational.</summary>
        public MutationLevel level = MutationLevel.None;
        public MutantSkin skin = MutantSkin.Normal;
        public MutantGrowths growths = MutantGrowths.None;
        public MutationSide right = new MutationSide();
        public MutationSide left = new MutationSide();
        /// <summary>Additional eyes on the forehead and cheek (0..2).</summary>
        [ForgeRange(0, 2)]
        public int extraEyes;
        /// <summary>Bony spines along the back of the head and torso.</summary>
        public bool spines;
        /// <summary>Horn stubs on the crown.</summary>
        public bool hornStubs;
        /// <summary>Patchy hair loss.</summary>
        public bool hairLoss;
        /// <summary>Growth and blotch colour.</summary>
        public PixelColor fleshColor = PixelColor.FromHex("#B8786A");
        /// <summary>Lesion colour (a saturated pixel colour, not a light source).</summary>
        public PixelColor lesionColor = PixelColor.FromHex("#B6E05A");

        public MutationSide Side(bool near) => near ? right : left;
        public bool Any => skin != MutantSkin.Normal || growths != MutantGrowths.None || extraEyes > 0 || spines || hornStubs || hairLoss ||
                           right.arm != MutantArm.Normal || left.arm != MutantArm.Normal || right.eye != MutantEye.Normal || left.eye != MutantEye.Normal;
        public bool Has(MutantGrowths g) => (growths & g) != 0;

        public MutationParameters Clone()
        {
            var copy = (MutationParameters)MemberwiseClone();
            copy.right = (right ?? new MutationSide()).Clone();
            copy.left = (left ?? new MutationSide()).Clone();
            return copy;
        }

        public void Clamp()
        {
            right = right ?? new MutationSide(); left = left ?? new MutationSide();
            right.Clamp(); left.Clamp();
            if (!Enum.IsDefined(typeof(MutationLevel), level)) level = MutationLevel.None;
            if (!Enum.IsDefined(typeof(MutantSkin), skin)) skin = MutantSkin.Normal;
            growths &= MutantGrowths.Head | MutantGrowths.Shoulder | MutantGrowths.Back | MutantGrowths.Arm;
            extraEyes = Math.Max(0, Math.Min(2, extraEyes));
        }

        public static readonly PixelColor[] LesionPresets =
        {
            PixelColor.FromHex("#B6E05A"), PixelColor.FromHex("#E0C24A"), PixelColor.FromHex("#E06A4A"), PixelColor.FromHex("#9A6AE0"), PixelColor.FromHex("#5AD0B0"),
        };

        /// <summary>
        /// Seeded preset. Mutations are mostly one-sided: an overgrown arm, a single bulging eye, a growth on one shoulder.
        ///   Touched     - one surface mark (blotches, a milky eye, hair loss).
        ///   Mutated     - a skin change plus one or two body changes.
        ///   Twisted     - several body changes, an extra eye or spines.
        ///   Abomination - an overgrown or clawed arm, growths, extra eyes and a full skin change.
        /// <paramref name = "skinColor"/> derives the flesh colour so growths belong to the body.
        /// </summary>
        public void Randomize(int seed, MutationLevel preset, PixelColor skinColor)
        {
            var rng = ForgeRandom.ForFeature(seed, "mutations");
            level = preset;
            skin = MutantSkin.Normal; growths = MutantGrowths.None; extraEyes = 0;
            spines = false; hornStubs = false; hairLoss = false;
            right = new MutationSide(); left = new MutationSide();
            fleshColor = MaterialPalette.Mix(skinColor, PixelColor.FromHex("#B05A58"), 0.35);
            lesionColor = rng.Pick(LesionPresets);
            if (preset == MutationLevel.None) return;
            // The right (near) side faces the viewer in the canonical artwork, so arm mutations prefer it.
            var side = rng.Chance(70) ? right : left;
            var other = side == right ? left : right;
            switch (preset)
            {
                case MutationLevel.Touched:
                    switch (rng.Range(0, 3))
                    {
                        case 0: skin = MutantSkin.Blotched; break;
                        case 1: side.eye = MutantEye.Milky; break;
                        case 2: hairLoss = true; skin = rng.Chance(50) ? MutantSkin.Blotched : MutantSkin.Normal; break;
                        default: skin = MutantSkin.Lesions; break;
                    }
                    break;
                case MutationLevel.Mutated:
                    skin = rng.Pick(new[] { MutantSkin.Blotched, MutantSkin.Scaly, MutantSkin.Peeling, MutantSkin.Lesions });
                    for (int i = rng.Range(1, 2); i > 0; i--)
                        switch (rng.Range(0, 4))
                        {
                            case 0: growths |= rng.Pick(new[] { MutantGrowths.Head, MutantGrowths.Shoulder, MutantGrowths.Arm }); break;
                            case 1: side.eye = rng.Pick(new[] { MutantEye.Milky, MutantEye.Bulging }); break;
                            case 2: side.arm = rng.Pick(new[] { MutantArm.Withered, MutantArm.Claw }); break;
                            case 3: hornStubs = true; break;
                            default: hairLoss = true; break;
                        }
                    break;
                case MutationLevel.Twisted:
                    skin = rng.Pick(new[] { MutantSkin.Scaly, MutantSkin.Peeling, MutantSkin.Lesions, MutantSkin.Blotched });
                    growths |= rng.Pick(new[] { MutantGrowths.Head, MutantGrowths.Shoulder, MutantGrowths.Back });
                    side.arm = rng.Pick(new[] { MutantArm.Overgrown, MutantArm.Claw, MutantArm.Overgrown });
                    if (rng.Chance(50)) extraEyes = 1; else side.eye = MutantEye.Bulging;
                    spines = rng.Chance(40);
                    hairLoss = rng.Chance(50);
                    break;
                default:
                    skin = rng.Pick(new[] { MutantSkin.Peeling, MutantSkin.Lesions, MutantSkin.Scaly });
                    growths = MutantGrowths.Head | rng.Pick(new[] { MutantGrowths.Shoulder, MutantGrowths.Back }) | MutantGrowths.Arm;
                    side.arm = MutantArm.Overgrown;
                    other.arm = rng.Pick(new[] { MutantArm.Normal, MutantArm.Claw, MutantArm.Withered });
                    extraEyes = rng.Range(1, 2);
                    other.eye = MutantEye.Milky;
                    spines = rng.Chance(60);
                    hornStubs = rng.Chance(40);
                    hairLoss = true;
                    break;
            }
        }
    }
}

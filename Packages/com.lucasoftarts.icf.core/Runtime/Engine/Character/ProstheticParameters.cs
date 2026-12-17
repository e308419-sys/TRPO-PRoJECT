// Copyright (c) 2026 Lucasoft Arts.
using System;
namespace LucasoftArts.InfiniteCharacterForge
{
    // Enum values are serialized as integers: new members are only ever appended.

    /// <summary>How much of the body is replaced. A level is a generation preset; every part stays editable.</summary>
    public enum ProstheticLevel { None, Single, Several, Heavy }

    /// <summary>Replacement arm. Every variant keeps a gripping point on the hand anchor, so weapons still fit.</summary>
    public enum ProstheticArm { Original, Hook, Claw, Piston, Strut }
    public enum ProstheticLeg { Original, Peg, Strut, Piston }
    /// <summary>Lens: a glass eye in a metal rim. Scope: a jutting telescopic eye. Sewn: a stitched-shut socket.</summary>
    public enum ProstheticEye { Original, Lens, Scope, Sewn }
    public enum FacePlate { None, JawPlate, CheekPlate }
    /// <summary>A brace or plates on the torso. Plates show fully with the Exposed outfit; the brace shows through clothing.</summary>
    public enum TorsoBrace { None, SpineBrace, BoltedPlates }

    /// <summary>One anatomical side. Near is the right/weapon side of the canonical artwork; mirroring preserves this identity.</summary>
    [Serializable]
    public sealed class ProstheticSide
    {
        public ProstheticArm arm;
        public ProstheticLeg leg;
        public ProstheticEye eye;
        /// <summary>The sleeve covers the arm (only the hand part shows).</summary>
        public bool coverArm;
        /// <summary>The trouser leg covers the leg.</summary>
        public bool coverLeg;
        public ProstheticSide Clone() => (ProstheticSide)MemberwiseClone();
        public void Clamp()
        {
            if (!Enum.IsDefined(typeof(ProstheticArm), arm)) arm = ProstheticArm.Original;
            if (!Enum.IsDefined(typeof(ProstheticLeg), leg)) leg = ProstheticLeg.Original;
            if (!Enum.IsDefined(typeof(ProstheticEye), eye)) eye = ProstheticEye.Original;
        }
        public bool IsOrganic => arm == ProstheticArm.Original && leg == ProstheticLeg.Original && eye == ProstheticEye.Original;
    }

    /// <summary>
    /// Home-made and salvaged prostheses. Their material, construction and condition come from the
    /// Prosthetics slot of <see cref = "GearQualitySet"/>: the same hook is a bent pipe with tape at Junk grade
    /// and a clean imperial hand at Imperial grade.
    /// </summary>
    [Serializable]
    public sealed class ProstheticParameters
    {
        /// <summary>The preset the parts were last generated from. Informational: the renderer draws the fields below.</summary>
        public ProstheticLevel level = ProstheticLevel.None;
        /// <summary>False: the left side mirrors the right side.</summary>
        public bool separateSides = true;
        public ProstheticSide right = new ProstheticSide();
        public ProstheticSide left = new ProstheticSide();
        public FacePlate face;
        public TorsoBrace torso;
        /// <summary>Use the colours below instead of the Prosthetics material colours.</summary>
        public bool customColors;
        public PixelColor metalColor = PixelColor.FromHex("#7E7C74");
        public PixelColor jointColor = PixelColor.FromHex("#4A3F36");

        public ProstheticSide Side(bool near) => near || !separateSides ? right : left;
        public bool Any => !Side(true).IsOrganic || !Side(false).IsOrganic || face != FacePlate.None || torso != TorsoBrace.None;

        public ProstheticParameters Clone()
        {
            var copy = (ProstheticParameters)MemberwiseClone();
            copy.right = (right ?? new ProstheticSide()).Clone();
            copy.left = (left ?? new ProstheticSide()).Clone();
            return copy;
        }
        public void CopyRightToLeft() { left = right.Clone(); }
        public void CopyLeftToRight() { right = left.Clone(); }
        public void Clamp()
        {
            right = right ?? new ProstheticSide(); left = left ?? new ProstheticSide();
            right.Clamp(); left.Clamp();
            if (!Enum.IsDefined(typeof(ProstheticLevel), level)) level = ProstheticLevel.None;
            if (!Enum.IsDefined(typeof(FacePlate), face)) face = FacePlate.None;
            if (!Enum.IsDefined(typeof(TorsoBrace), torso)) torso = TorsoBrace.None;
        }

        /// <summary>
        /// Seeded preset. Rerolls arms, legs, eyes, face and torso; keeps colours.
        ///   None    - no prostheses.
        ///   Single  - one replaced part: an arm, a leg or an eye (always one side only).
        ///   Several - two or three parts, mixed kinds, rarely symmetric.
        ///   Heavy   - most limbs replaced plus face or torso hardware.
        /// Frontier prostheses are deliberately one-sided: it is the main source of body asymmetry.
        /// </summary>
        public void Randomize(int seed, ProstheticLevel preset)
        {
            var rng = ForgeRandom.ForFeature(seed, "prosthetics");
            level = preset;
            right = new ProstheticSide(); left = new ProstheticSide();
            face = FacePlate.None; torso = TorsoBrace.None;
            separateSides = true;
            if (preset == ProstheticLevel.None) return;
            int parts = preset == ProstheticLevel.Single ? 1 : preset == ProstheticLevel.Several ? rng.Range(2, 3) : rng.Range(4, 5);
            for (int i = 0; i < parts; i++)
            {
                var side = rng.Chance(55) ? right : left;
                switch (rng.Pick(new[] { 0, 0, 1, 1, 2, 3, 4 }))
                {
                    case 0: side.arm = rng.Pick(new[] { ProstheticArm.Hook, ProstheticArm.Claw, ProstheticArm.Piston, ProstheticArm.Strut, ProstheticArm.Hook }); break;
                    case 1: side.leg = rng.Pick(new[] { ProstheticLeg.Peg, ProstheticLeg.Strut, ProstheticLeg.Piston, ProstheticLeg.Peg }); break;
                    case 2: side.eye = rng.Pick(new[] { ProstheticEye.Lens, ProstheticEye.Scope, ProstheticEye.Sewn }); break;
                    case 3: if (preset != ProstheticLevel.Single) face = rng.Pick(new[] { FacePlate.JawPlate, FacePlate.CheekPlate }); else side.eye = ProstheticEye.Lens; break;
                    default: if (preset != ProstheticLevel.Single) torso = rng.Pick(new[] { TorsoBrace.SpineBrace, TorsoBrace.BoltedPlates }); else side.arm = ProstheticArm.Hook; break;
                }
            }
            if (preset == ProstheticLevel.Heavy && torso == TorsoBrace.None) torso = TorsoBrace.SpineBrace;
            // The weapon hand keeps working: a hook or claw on the right side still holds the grip on its anchor.
            right.coverArm = right.arm != ProstheticArm.Original && rng.Chance(15);
            left.coverArm = left.arm != ProstheticArm.Original && rng.Chance(15);
        }
    }
}

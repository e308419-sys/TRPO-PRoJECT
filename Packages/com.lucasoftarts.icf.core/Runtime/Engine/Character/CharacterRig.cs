// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>Body frame a character is built in: a hardsuit or power armour widens and deepens the rig.</summary>
    public enum ArmorFrame { None, Hardsuit, PowerArmor, Giant, Small, Mech, Mount }

    /// <summary>
    /// The parametric skeleton: converts anatomy parameters into pixel landmarks (boxes for head, torso,
    /// limbs, eye and mouth rows). All shape painters work from these landmarks, so any change in anatomy
    /// moves every layer consistently. Coordinates are canvas pixels, origin top-left, y down.
    ///
    /// Default proportion rules (standard human, interior pixels):
    ///   head 9x10, torso 8x4, 1 hip row, legs 2 rows -> 19 px tall with outline; head ~55% of height.
    ///   The face front is aligned with the torso front; the near (back) side of the skull overhangs by 1 px.
    ///   Eyes sit 5 rows above the chin: 2 eye rows, 1 lower-lid row, 1 mouth row, 1 chin row.
    /// Animation poses transform these landmarks.
    /// </summary>
    public sealed class CharacterRig
    {
        public readonly int CanvasWidth;
        public readonly int CanvasHeight;
        /// <summary>Column boundary at the centre of the body; the sprite pivot sits here.</summary>
        public readonly int AnchorX;
        /// <summary>Bottom interior row (soles). The outline occupies Ground + 1.</summary>
        public readonly int Ground;
        public readonly int HeadX0, HeadX1, HeadY0, HeadY1;
        public readonly int EyeY, NearEyeX, FarEyeX, MouthY;
        public readonly int TorsoX0, TorsoX1, TorsoY0, TorsoY1;
        public readonly int PelvisY;
        public readonly int LegY0, LegWidth, NearLegX0, FarLegX0;
        public readonly int NearArmX0, NearArmX1, FarArmX0, FarArmX1, ArmY0, HandY;
        /// <summary>Extra pixels the belly adds in front of / behind the torso box.</summary>
        public readonly int BellyFront, BellyBack;
        /// <summary>
        /// Quick estimate made from the anatomy alone: true when the body cannot fit the canvas.
        /// <see cref = "RenderResult.Clipped"/> is exact (it also accounts for hair, ears and noses).
        /// </summary>
        public readonly bool Clipped;
        public int HeadWidth => HeadX1 - HeadX0 + 1;
        public int HeadHeight => HeadY1 - HeadY0 + 1;
        public int TorsoWidth => TorsoX1 - TorsoX0 + 1;
        /// <summary>The armour frame this rig was built for (see <see cref = "ArmorFrame"/>).</summary>
        public readonly ArmorFrame Frame;
        /// <summary>Rows the head sinks into the armour collar (power armour).</summary>
        public readonly int HeadSink;
        /// <summary>Size class of the body (power armour is <see cref = "SizeClass.Large"/>).</summary>
        public readonly SizeClass Size;
        /// <summary>Motion scale of the size class: stride and swing offsets are multiplied by it (1 for normal bodies).</summary>
        public float Scale => SizeClasses.Scale(Size);
        /// <summary>Rows from the hip to the knee joint (shell legs bend here).</summary>
        public readonly int KneeY;
        /// <summary>Effective leg length after the frame (the occupant's own anatomy for normal bodies).</summary>
        public readonly int LegLength;
        /// <summary>True for Large bodies (power armour and giants): motion is scaled up.</summary>
        public bool IsLarge => Size == SizeClass.Large || Size == SizeClass.Huge;
        /// <summary>True for a Small body (sidekicks and tiny heroes): a child-sized body, motion scaled down.</summary>
        public bool IsSmall => Size == SizeClass.Small;
        /// <summary>True when the body is a power-armour shell drawn instead of the organic body.</summary>
        public bool IsShell => Frame == ArmorFrame.PowerArmor;
        /// <summary>True for a giant: the organic body grown to Large size.</summary>
        public bool IsGiant => Frame == ArmorFrame.Giant;
        /// <summary>True for a Huge walker or mech: a theme draws the whole frame around the pilot (the landmarks are the pilot's).</summary>
        public bool IsMech => Frame == ArmorFrame.Mech;

        public CharacterRig(AnatomyParameters anatomy, int canvasWidth, int canvasHeight, int groundPadding = 1) : this(anatomy, canvasWidth, canvasHeight, groundPadding, ArmorFrame.None)
        {
        }

        /// <summary>
        /// Rig for a body inside an armour frame. The frame bulks the clamped anatomy beyond its normal ranges:
        /// Hardsuit +1 torso width and height, longer legs and visible sleeves; PowerArmor a Large shell
        /// (14 x 10 torso, 4 x 10 legs, 4-px arms) whose shape does not depend on the occupant; the occupant's head
        /// (clamped to 10 x 11) sinks three rows into the collar.
        /// </summary>
        public CharacterRig(AnatomyParameters anatomy, int canvasWidth, int canvasHeight, int groundPadding, ArmorFrame frame) : this(anatomy, canvasWidth, canvasHeight, groundPadding, frame, ViewAngle.ThreeQuarterFront)
        {
        }

        /// <summary>The camera angle the landmarks are laid out for (the art is drawn in this view, not turned).</summary>
        public readonly ViewAngle View;
        /// <summary>Head width in the 3/4 views (hair and ears are designed at this width, then drawn for the view).</summary>
        public readonly int SideHeadWidth;
        /// <summary>Width of each eye in pixels: the far eye is foreshortened to 1 in the 3/4 front view.</summary>
        public readonly int NearEyeWidth = 2, FarEyeWidth = 1;
        /// <summary>Front or back: the body faces or turns away from the camera squarely and is drawn symmetric.</summary>
        public bool Frontal => View == ViewAngle.Front || View == ViewAngle.Back;
        /// <summary>The face is seen (3/4 front or front); otherwise the back of the head is.</summary>
        public bool FaceVisible => View == ViewAngle.ThreeQuarterFront || View == ViewAngle.Front;
        /// <summary>The near limbs (the right arm and leg) are on the right of the picture (the views seen from behind).</summary>
        public bool NearOnRight => View == ViewAngle.ThreeQuarterBack || View == ViewAngle.Back;
        /// <summary>The middle column(s) of the head: equal for an odd head width.</summary>
        public int HeadMid0 => (HeadX0 + HeadX1) / 2;
        public int HeadMid1 => (HeadX0 + HeadX1 + 1) / 2;
        /// <summary>The middle column(s) of the torso.</summary>
        public int TorsoMid0 => (TorsoX0 + TorsoX1) / 2;
        public int TorsoMid1 => (TorsoX0 + TorsoX1 + 1) / 2;
        /// <summary>
        /// Columns of the band over the eyes (visors, goggles) in this view: from just behind the near eye to the face
        /// front in 3/4 front, across both eyes front on, only the edge wrapping round the right side in 3/4 back, and
        /// none from behind (<see cref = "EyeBandX0"/> &gt; <see cref = "EyeBandX1"/>).
        /// </summary>
        public int EyeBandX0 => View == ViewAngle.Front ? NearEyeX - 1 : View == ViewAngle.ThreeQuarterBack ? HeadX1 : View == ViewAngle.Back ? 1 : NearEyeX - 1;
        public int EyeBandX1 => View == ViewAngle.Front ? FarEyeX + FarEyeWidth : View == ViewAngle.ThreeQuarterBack ? HeadX1 + 1 : View == ViewAngle.Back ? 0 : HeadX1 + 1;
        /// <summary>
        /// Left column of the ear on the camera side (2 px wide): behind the near eye in 3/4 front, by the cheek in 3/4
        /// back. Front and back show both ears at the sides of the head (see <see cref = "Frontal"/>).
        /// </summary>
        public int SideEarX => View == ViewAngle.ThreeQuarterBack ? HeadX1 - 3 : HeadX0;

        /// <summary>
        /// True when the back of the torso faces the camera (3/4 back and back): a back pack is then painted over the
        /// torso instead of behind it.
        /// </summary>
        public bool BackShown => View == ViewAngle.ThreeQuarterBack || View == ViewAngle.Back;

        /// <summary>
        /// Right column of a back pack <paramref name = "w"/> px wide: behind the left edge of the torso in 3/4 front,
        /// on the left half of the back (1 px out past the edge) in 3/4 back, centred on the torso front on and from behind.
        /// </summary>
        public int PackRight(int w) => View == ViewAngle.ThreeQuarterBack ? TorsoX0 - 2 + w : Frontal ? TorsoMid0 + w / 2 : TorsoX0 - 1;

        public CharacterRig(AnatomyParameters anatomy, int canvasWidth, int canvasHeight, int groundPadding, ArmorFrame frame, ViewAngle view)
        {
            if (anatomy == null)
                throw new ArgumentNullException(nameof(anatomy));
            var a = anatomy.Clone();
            a.Clamp();
            Frame = frame;
            View = view;
            SideHeadWidth = a.headWidth;
            int armExtra = 0;
            switch (frame)
            {
                case ArmorFrame.Hardsuit:
                    a.torsoWidth = Math.Min(13, a.torsoWidth + 1);
                    a.torsoHeight = Math.Min(8, Math.Max(5, a.torsoHeight + 1));
                    a.legLength = Math.Min(5, Math.Max(3, a.legLength + 1));
                    a.musculature = Math.Max(1, a.musculature);
                    a.legWidth = Math.Max(2, a.legWidth);
                    a.belly = 0;
                    break;
                case ArmorFrame.PowerArmor:
                    // A Large shell (about 1.5x a normal body). The shell's size is fixed: the occupant's body is inside
                    // and never changes it. Only the occupant's head shows, clamped so it fits the collar.
                    Size = SizeClass.Large;
                    a.torsoWidth = ShellTorsoWidth;
                    a.torsoHeight = ShellTorsoHeight;
                    a.legWidth = ShellLegWidth;
                    a.legLength = ShellLegLength;
                    a.musculature = 2;
                    a.belly = 0;
                    a.headLean = Math.Min(a.headLean, 0);
                    a.headWidth = Math.Min(MaxShellHeadWidth, a.headWidth);
                    a.headHeight = Math.Min(MaxShellHeadHeight, a.headHeight);
                    HeadSink = a.headHeight >= 11 ? 4 : 3;
                    break;
                case ArmorFrame.Small:
                    // About 0.75x: a child-sized body (head at most 8 x 8, a short torso and short legs).
                    Size = SizeClass.Small;
                    a.headWidth = Math.Min(8, a.headWidth);
                    a.headHeight = a.headHeight >= 10 ? 8 : 7;
                    a.torsoWidth = Math.Max(5, Math.Min(6, a.torsoWidth - 2));
                    a.torsoHeight = 3;
                    a.legLength = 1;
                    a.legWidth = Math.Min(2, a.legWidth);
                    a.musculature = Math.Min(1, a.musculature);
                    a.belly = Math.Min(1, a.belly);
                    a.headLean = Math.Min(1, a.headLean);
                    break;
                case ArmorFrame.Giant:
                    // The whole person grows: a bigger head, a broad body, thick arms and legs.
                    Size = SizeClass.Large;
                    a.torsoWidth = GiantTorsoWidth + (a.torsoWidth >= 10 ? 1 : 0);
                    a.torsoHeight = GiantTorsoHeight;
                    a.legWidth = GiantLegWidth;
                    a.legLength = GiantLegLength;
                    a.musculature = 2;
                    a.belly = Math.Min(2, a.belly);
                    a.headLean = Math.Max(1, a.headLean);
                    a.headWidth = Math.Min(MaxGiantHeadWidth, a.headWidth + 2);
                    a.headHeight = Math.Min(MaxGiantHeadHeight, a.headHeight + 2);
                    HeadSink = 1;
                    break;
                case ArmorFrame.Mech:
                    // A Huge walker or mech (about 2x): the theme draws the frame (ForgeLayer.DrawFrame). The landmarks stay
                    // the pilot's own, so the Core-painted head and body are the pilot, ready for the cockpit.
                    Size = SizeClass.Huge;
                    break;
                // ArmorFrame.Mount (a rider on a big animal, or the animal alone): only the canvas is Huge; the rider
                // keeps a Normal body and Normal poses.
            }
            LegLength = a.legLength;
            CanvasWidth = canvasWidth;
            CanvasHeight = canvasHeight;
            // ---- Vertical stack, built upwards from the ground -------------------------------------------
            Ground = canvasHeight - 1 - Math.Max(1, groundPadding);
            LegY0 = Ground - a.legLength + 1;
            PelvisY = LegY0 - 1;
            TorsoY1 = PelvisY - 1;
            TorsoY0 = TorsoY1 - a.torsoHeight + 1;
            HeadY1 = TorsoY0 - 1 + HeadSink;
            HeadY0 = HeadY1 - a.headHeight + 1;
            // ---- Horizontal: centre the torso on the anchor, align the face front with the torso front ----
            AnchorX = canvasWidth / 2;
            TorsoX0 = AnchorX - a.torsoWidth / 2;
            TorsoX1 = TorsoX0 + a.torsoWidth - 1;
            int overhang = Math.Max(0, (a.torsoWidth - a.headWidth + 1) / 2);
            if (IsShell) overhang = Math.Max(0, overhang - 1); // the helm sits forward between the pauldrons
            HeadX1 = TorsoX1 - overhang + a.headLean;
            HeadX0 = HeadX1 - a.headWidth + 1;
            // ---- Face landmarks ------------------------------------------------------------------------------
            EyeY = HeadY1 - 4 + a.eyeOffset;
            FarEyeX = HeadX1;
            int eyeGap = a.headWidth >= 9 ? 3 : 2;
            NearEyeX = FarEyeX - eyeGap - 2;
            MouthY = EyeY + 3;
            // ---- Legs ----------------------------------------------------------------------------------------
            int legWidth = a.legWidth;
            while (legWidth > 1 && a.torsoWidth - 2 * legWidth < 1)
                legWidth--;
            LegWidth = legWidth;
            int gap = a.torsoWidth - 2 * legWidth;
            int inset = gap > 4 ? (gap - 3) / 2 : 0;
            NearLegX0 = TorsoX0 + inset;
            FarLegX0 = TorsoX1 - legWidth + 1 - inset;
            // ---- Belly: bulges forward first, then backwards -------------------------------------------------
            BellyFront = a.belly == 0 ? 0 : (a.belly >= 2 && a.torsoHeight >= 3 ? 2 : 1);
            BellyBack = a.belly >= 3 ? 1 : 0;
            // ---- Arms (idle pose) ----------------------------------------------------------------------------
            ArmY0 = TorsoY0;
            HandY = PelvisY;
            KneeY = PelvisY + Math.Max(1, (Ground - PelvisY) / 2);
            if (IsShell)
            {
                // Shell arms: 4 px thick. In profile the near arm and its pauldron sit over the back half of the
                // torso (the power pack shows behind them); the far arm is behind the front of the torso.
                NearArmX0 = TorsoX0 + 2;
                NearArmX1 = TorsoX0 + 5;
                FarArmX0 = TorsoX1 - 4;
                FarArmX1 = TorsoX1 - 1;
                ArmY0 = TorsoY0 + 2;
                HandY = PelvisY + 1;
            }
            else if (IsGiant)
            {
                // Giant arms: 4 px thick, outside the torso, hanging past the hips.
                NearArmX0 = TorsoX0 - 4 - BellyBack;
                NearArmX1 = TorsoX0 - 1 - BellyBack;
                FarArmX0 = TorsoX1 + 1 + BellyFront;
                FarArmX1 = TorsoX1 + 3 + BellyFront;
                ArmY0 = TorsoY0 + 1;
                HandY = PelvisY + 2;
            }
            else
            switch (a.musculature)
            {
                case 0: // slim: arms tucked inside the torso silhouette, only the hands show
                    NearArmX0 = TorsoX0;
                    NearArmX1 = TorsoX0;
                    FarArmX0 = TorsoX1;
                    FarArmX1 = TorsoX1;
                    break;
                case 1: // visible sleeve that overhangs the torso by 1 px
                    NearArmX0 = TorsoX0 - 1 - BellyBack;
                    NearArmX1 = TorsoX0 - BellyBack;
                    FarArmX0 = TorsoX1 + 1 + BellyFront;
                    FarArmX1 = TorsoX1 + 1 + BellyFront;
                    break;
                default: // bulky: arms fully outside the torso, shoulders one row below the collar
                    NearArmX0 = TorsoX0 - 3 - BellyBack - armExtra;
                    NearArmX1 = TorsoX0 - 1 - BellyBack;
                    FarArmX0 = TorsoX1 + 1 + BellyFront;
                    FarArmX1 = TorsoX1 + 2 + BellyFront + armExtra;
                    ArmY0 = TorsoY0 + 1;
                    break;
            }

            // ---- Fit check: hair may reach 2 px above / behind the skull and 3 px in front of it, and every
            // painted pixel needs one free pixel around it for the outline.
            if (IsShell) { NearLegX0 = AnchorX - LegWidth - 1; FarLegX0 = AnchorX + 1; }

            if (view == ViewAngle.ThreeQuarterBack)
            {
                // Seen from behind at 3/4 the outline is the 3/4 front one (the face still points right, turned away),
                // but the camera sees the body's other flank: the near (right) arm and leg are at the front edge,
                // in front of the body, and the far ones at the back edge, behind it.
                int l = TorsoX0 - BellyBack, rr = TorsoX1 + BellyFront;
                int n0 = l + rr - NearArmX1, n1 = l + rr - NearArmX0, f0 = l + rr - FarArmX1, f1 = l + rr - FarArmX0;
                NearArmX0 = n0; NearArmX1 = n1; FarArmX0 = f0; FarArmX1 = f1;
                int nl = NearLegX0;
                NearLegX0 = FarLegX0;
                FarLegX0 = nl;
            }
            else if (view == ViewAngle.Front || view == ViewAngle.Back)
            {
                // Square on: the body is drawn symmetric about the anchor. The head and torso are one pixel narrower
                // than their 3/4 width (the 3/4 view shows the side as well as the front); both get the same parity
                // so the head sits exactly over the middle of the torso. The belly bulges towards the camera, so the
                // outline keeps no bulge.
                int hw = Math.Max(5, a.headWidth - 1), tw = Math.Max(4, a.torsoWidth - 1);
                if (IsShell) tw = a.torsoWidth;
                if (((hw - tw) & 1) != 0) tw++;
                BellyFront = BellyBack = 0;
                TorsoX0 = AnchorX - tw / 2;
                TorsoX1 = TorsoX0 + tw - 1;
                HeadX0 = (TorsoX0 + TorsoX1 - hw + 1) / 2;
                HeadX1 = HeadX0 + hw - 1;
                // Two eyes of equal width, one pixel in from the sides, at least two pixels apart for the nose.
                int ew = hw >= 7 ? 2 : 1;
                NearEyeWidth = FarEyeWidth = ew;
                int margin = Math.Max(1, (hw - 2 * ew - 2) / 2);
                NearEyeX = HeadX0 + margin;
                FarEyeX = HeadX1 - margin - ew + 1;
                // Legs side by side under the torso.
                int lw = LegWidth;
                while (lw > 1 && tw - 2 * lw < 1)
                    lw--;
                LegWidth = lw;
                int g = tw - 2 * lw, ins = g > 4 ? (g - 3) / 2 : 0;
                NearLegX0 = TorsoX0 + ins;
                FarLegX0 = TorsoX1 - lw + 1 - ins;
                if (IsShell) { NearLegX0 = AnchorX - lw - 1; FarLegX0 = AnchorX + 1; }
                // Arms hang at the sides: as wide as the far arm of the 3/4 view (its full depth is never seen).
                int aw = IsShell || IsGiant ? 4 : a.musculature >= 2 ? 2 : a.musculature == 1 ? 2 : 1;
                int outside = IsShell ? 2 : IsGiant ? 3 : a.musculature >= 2 ? 2 : a.musculature == 1 ? 1 : 0;
                NearArmX1 = TorsoX0 - outside + aw - 1;
                NearArmX0 = TorsoX0 - outside;
                FarArmX0 = TorsoX1 + outside - aw + 1;
                FarArmX1 = TorsoX1 + outside;
                if (view == ViewAngle.Back)
                {
                    // The right arm and leg are on the right of the picture.
                    int t0 = NearArmX0, t1 = NearArmX1;
                    NearArmX0 = FarArmX0; NearArmX1 = FarArmX1; FarArmX0 = t0; FarArmX1 = t1;
                    int t = NearLegX0;
                    NearLegX0 = FarLegX0;
                    FarLegX0 = t;
                }
            }

            int minX = Math.Min(HeadX0 - 2, Math.Min(NearArmX0, TorsoX0 - BellyBack));
            int maxX = Math.Max(HeadX1 + 3, Math.Max(FarArmX1, TorsoX1 + BellyFront));
            Clipped = HeadY0 - 2 < 1 || minX < 1 || maxX > canvasWidth - 2;
        }

        /// <summary>Power-armour shell dimensions (interior pixels): a 14 x 10 torso, 4 x 10 legs.</summary>
        public const int ShellTorsoWidth = 14, ShellTorsoHeight = 10, ShellLegWidth = 4, ShellLegLength = 10;
        /// <summary>Largest occupant head the shell collar takes; bigger heads are drawn at this size.</summary>
        public const int MaxShellHeadWidth = 10, MaxShellHeadHeight = 11;
        /// <summary>Giant body (interior pixels): a 13 x 9 torso (14 for broad builds), 4 x 7 legs.</summary>
        public const int GiantTorsoWidth = 13, GiantTorsoHeight = 9, GiantLegWidth = 4, GiantLegLength = 7;
        /// <summary>Giant head: two pixels larger than the own head each way, up to 12 x 12.</summary>
        public const int MaxGiantHeadWidth = 12, MaxGiantHeadHeight = 12;

        /// <summary>Leftmost torso pixel on row <paramref name = "y"/> (includes the belly bulge).</summary>
        public int TorsoLeft(int y)
        {
            if (BellyBack > 0 && y > TorsoY0 && y <= TorsoY1)
                return TorsoX0 - BellyBack;
            return TorsoX0;
        }

        /// <summary>Rightmost torso pixel on row <paramref name = "y"/> (includes the belly bulge).</summary>
        public int TorsoRight(int y)
        {
            if (BellyFront == 0 || y <= TorsoY0 || y > TorsoY1)
                return TorsoX1;
            if (BellyFront >= 2 && y >= TorsoY0 + 2)
                return TorsoX1 + 2; // the belly sags: fullest at the belt
            return TorsoX1 + 1;
        }

        /// <summary>Sprite pivot in normalised texture coordinates (Unity convention: origin bottom-left).</summary>
        public void GetPivot(out float x, out float y)
        {
            x = AnchorX / (float)CanvasWidth;
            y = (CanvasHeight - (Ground + 1)) / (float)CanvasHeight;
        }
    }
}

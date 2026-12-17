// Copyright (c) 2026 Lucasoft Arts.
using System;
namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Paints the mutation layer on top of the race's own body, on the same layered canvases and anchors, so
    /// growths, spines and mutant arms move with every animation. Mutated skin is a surface effect and is applied
    /// by <see cref = "SurfacePass"/>.
    /// </summary>
    public static class MutationPainter
    {
        private static Brush Flesh(PartId part, int shade = 0, bool locked = false) => new Brush(part, MaterialSlot.MutantFlesh, shade, locked);
        private static Brush Bone(PartId part, int shade = 0) => new Brush(part, MaterialSlot.Bone, shade, true);

        // ---- Head ----------------------------------------------------------------------------------------------

        /// <summary>Hair loss, head growth, horn stubs, head spines and eye mutations. Runs after the face details.</summary>
        public static void Head(PartCanvas c, CharacterRig r, CharacterDefinition d, bool closedEyes)
        {
            var m = d.mutations;
            if (m == null || !m.Any) return;
            if (m.hairLoss) HairLoss(c, r, d.variationSeed);
            if (m.Has(MutantGrowths.Head))
            {
                // A swelling on the back of the crown, over hair or skin.
                int x0 = r.Frontal ? r.HeadMid0 - 1 : r.HeadX0, y0 = r.HeadY0 - 1;
                c.FillEllipse(x0, y0, x0 + 3, y0 + 2, Flesh(PartId.Head));
                c.Plot(x0 + 1, y0, Flesh(PartId.Head, 1, true));
                c.Plot(x0 + 3, y0 + 2, Flesh(PartId.Head, -1, true));
            }
            if (m.hornStubs)
            {
                int hx = r.Frontal ? r.HeadX0 + 1 : r.HeadX0 + Math.Max(3, r.HeadWidth / 2);
                c.Plot(hx, r.HeadY0 - 1, Bone(PartId.Head));
                c.Plot(hx, r.HeadY0 - 2, Bone(PartId.Head, 1));
                c.Plot(r.HeadX1 - 1, r.HeadY0 - 1, Bone(PartId.Head));
                if (r.Frontal) c.Plot(r.HeadX1 - 1, r.HeadY0 - 2, Bone(PartId.Head, 1));
            }
            if (m.spines && r.View != ViewAngle.Front)
                for (int y = r.HeadY0 + 2; y <= r.EyeY + 1; y += 2)
                    c.Plot(r.View == ViewAngle.Back ? r.HeadMid0 : r.View == ViewAngle.ThreeQuarterBack ? r.HeadMid0 - 1 : r.HeadX0 - 1, y, Bone(PartId.Head, y == r.HeadY0 + 2 ? 1 : 0));
            if (!r.FaceVisible) return;
            bool front = r.View == ViewAngle.Front;
            // Extra eyes: beside the near eye first (mid-brow from the front), then on the brow. Only where skin shows.
            for (int i = 0; i < m.extraEyes; i++)
            {
                if (front && i > 0) break;
                int ex = i == 0 && !front ? r.NearEyeX - 2 : (r.NearEyeX + r.FarEyeX + 1) / 2;
                int ey = i == 0 && !front ? r.EyeY : r.EyeY - 2;
                if (!IsSkin(c, ex, ey) || !IsSkin(c, ex, ey + 1)) continue;
                if (closedEyes)
                    c.Plot(ex, ey + 1, new Brush(PartId.Head, MaterialSlot.Skin, -2, true));
                else
                {
                    c.Plot(ex, ey, new Brush(PartId.Head, MaterialSlot.Eye, 0, true));
                    c.Plot(ex, ey + 1, new Brush(PartId.Head, MaterialSlot.Eye, -1, true));
                }
                if (IsSkin(c, ex - 1, ey)) c.SetShade(ex - 1, ey, -1);
            }
            if (closedEyes) return;
            for (int side = 0; side < 2; side++)
            {
                bool near = side == 0;
                var eye = m.Side(near).eye;
                var prosthetic = d.prosthetics?.Side(near).eye ?? ProstheticEye.Original;
                if (eye == MutantEye.Normal || prosthetic != ProstheticEye.Original) continue;
                int x0 = near ? r.NearEyeX : r.FarEyeX, x1 = near ? r.NearEyeX + r.NearEyeWidth - 1 : r.FarEyeX + r.FarEyeWidth - 1;
                if (eye == MutantEye.Milky)
                {
                    for (int y = r.EyeY - 1; y <= r.EyeY + 1; y++)
                        for (int x = x0; x <= x1; x++)
                            if (c.PartAt(x, y) == PartId.Head && c.MaterialAt(x, y) == MaterialSlot.Eye)
                                c.Plot(x, y, new Brush(PartId.Head, MaterialSlot.Tooth, y == r.EyeY ? 0 : -1, true));
                }
                else
                {
                    // Bulging: the eye swells upwards and the far eye pokes out past the face.
                    c.FillRect(x0, r.EyeY - 1, x1, r.EyeY + 1, new Brush(PartId.Head, MaterialSlot.Eye, 0, true));
                    c.Plot(x0, r.EyeY - 1, new Brush(PartId.Head, MaterialSlot.Tooth, 1, true));
                    if (!near && !front) c.Plot(x1 + 1, r.EyeY, new Brush(PartId.Head, MaterialSlot.Eye, -1, true));
                }
            }
        }

        private static void HairLoss(PartCanvas c, CharacterRig r, int seed)
        {
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < c.Width; x++)
                {
                    var part = c.PartAt(x, y);
                    if (part != PartId.Hair && part != PartId.LongHair) continue;
                    uint h = SurfacePass.Hash((uint)seed ^ 0xB41Du, (uint)((x / 2) * 7919 + (y / 2) * 104729));
                    if (h % 100 >= 45) continue;
                    bool insideSkull = x >= r.HeadX0 && x <= r.HeadX1 && y >= r.HeadY0 + 1 && y <= r.HeadY1;
                    if (insideSkull) c.Plot(x, y, new Brush(PartId.Head, MaterialSlot.Skin));
                    else c.Erase(x, y);
                }
        }

        private static bool IsSkin(PartCanvas c, int x, int y) => c.PartAt(x, y) == PartId.Head && c.MaterialAt(x, y) == MaterialSlot.Skin;

        // ---- Torso ---------------------------------------------------------------------------------------------

        /// <summary>Back growth and back spines, on the body layer (over clothing: they burst through). The shoulder growth rides on the near arm.</summary>
        public static void Torso(PartCanvas c, CharacterRig r, CharacterDefinition d)
        {
            var m = d.mutations;
            if (m == null || !m.Any) return;
            int t = r.TorsoY0, bt = r.TorsoY1;
            if (m.Has(MutantGrowths.Back) && r.View == ViewAngle.Back)
            {
                int mx = r.TorsoMid0;
                c.FillEllipse(mx - 2, t + 1, mx + 2, Math.Max(t + 3, bt - 1), Flesh(PartId.Torso));
                c.Plot(mx - 1, t + 1, Flesh(PartId.Torso, 1, true));
            }
            else if (m.Has(MutantGrowths.Back) && r.View != ViewAngle.Front)
            {
                int x1 = r.TorsoLeft(t + 1) - 1;
                c.FillEllipse(x1 - 2, t, x1, Math.Max(t + 2, bt), Flesh(PartId.Torso));
                c.Plot(x1 - 1, t, Flesh(PartId.Torso, 1, true));
            }
            if (m.spines && r.View == ViewAngle.Back)
                for (int y = t; y <= bt; y += 2) c.Plot(r.TorsoMid0, y, Bone(PartId.Torso, y == t ? 1 : 0));
            else if (m.spines && r.View != ViewAngle.Front)
                for (int y = t; y <= bt; y += 2)
                {
                    int x = r.TorsoLeft(y) - 1;
                    while (c.PartAt(x, y) == PartId.Torso && x > 1) x--;
                    c.Plot(x, y, Bone(PartId.Torso, y == t ? 1 : 0));
                }
        }

        // ---- Arms ----------------------------------------------------------------------------------------------

        /// <summary>True when this side draws a mutant arm instead of the organic one.</summary>
        public static bool HasArm(CharacterDefinition d, bool near) =>
            d.mutations != null && d.mutations.Side(near).arm != MutantArm.Normal && (d.prosthetics == null || d.prosthetics.Side(near).arm == ProstheticArm.Original);

        /// <summary>Mutant arm on the shared hand anchor: the grip point (h.X, h.Y) is always a hand pixel.</summary>
        public static void Arm(PartCanvas c, ForgeHandPose h, bool near, MutantArm arm, bool running, CharacterDefinition d)
        {
            var part = near ? PartId.NearArm : PartId.FarArm;
            c.SetFrameAlong(h.ShoulderX, h.ShoulderY, h.X, h.Y);
            int ex = (h.ShoulderX + h.X) / 2 - (running ? 1 : 0);
            int ey = (h.ShoulderY + h.Y) / 2 + (running ? 1 : 0);
            var sleeve = new Brush(part, ProstheticPainter.SleeveMaterial(d));
            var skin = new Brush(part, MaterialSlot.Skin);
            int width = h.Width;
            switch (arm)
            {
                case MutantArm.Overgrown:
                {
                    // Thick bare arm that has burst its sleeve: a torn cuff at the shoulder and a heavy fist.
                    int wide = width + 2;
                    int sx = h.ShoulderX - (near ? wide - width : 0);
                    for (int w = 0; w < wide; w++)
                    {
                        c.DrawLine(sx + w, h.ShoulderY, ex - (near ? wide - width : 0) + w, ey, skin);
                        c.DrawLine(ex - (near ? wide - width : 0) + w, ey, h.X - (near ? wide - width : 0) + w, h.Y, skin);
                    }
                    for (int w = 0; w < wide; w++) c.Plot(sx + w, h.ShoulderY, sleeve.WithShade(-1));
                    // Swollen veins and a bulge at the elbow.
                    c.Plot(ex - (near ? wide - width : 0), ey, new Brush(part, MaterialSlot.MutantFlesh));
                    c.Plot(ex - (near ? wide - width : 0) + 1, ey + 1, new Brush(part, MaterialSlot.MutantSkin));
                    c.Plot(sx + 1, h.ShoulderY + 1, new Brush(part, MaterialSlot.MutantSkin));
                    // Fist: one row below the grip.
                    for (int w = 0; w < wide; w++) c.Plot(h.X - (near ? wide - width : 0) + w, h.Y + 1, skin.WithShade(-1));
                    for (int w = 0; w < width; w++) c.Plot(h.X + w, h.Y, skin);
                    break;
                }
                case MutantArm.Withered:
                    c.DrawLine(h.ShoulderX, h.ShoulderY, ex, ey, sleeve);
                    c.DrawLine(ex, ey, h.X, h.Y, new Brush(part, MaterialSlot.MutantSkin));
                    c.Plot(h.X, h.Y, skin);
                    break;
                default:
                    // Claw: a normal sleeve, then bony talons around the grip.
                    for (int w = 0; w < width; w++)
                    {
                        if (running)
                        {
                            c.DrawLine(h.ShoulderX + w, h.ShoulderY, ex + w, ey, sleeve);
                            c.DrawLine(ex + w, ey, h.X + w, h.Y, sleeve);
                        }
                        else c.DrawLine(h.ShoulderX + w, h.ShoulderY, h.X + w, h.Y, sleeve);
                        c.Plot(h.X + w, h.Y, skin);
                    }
                    c.Plot(h.X - 1, h.Y + 1, Bone(part));
                    c.Plot(h.X + width, h.Y + 1, Bone(part, 1));
                    c.Plot(h.X + width, h.Y, Bone(part));
                    break;
            }
            if (d.mutations.Has(MutantGrowths.Arm) && arm != MutantArm.Withered)
                c.Plot(ex + (near ? -1 : width), ey - 1, Flesh(part, 0, true));
            c.ResetFrame();
        }

        /// <summary>A growth on top of the near shoulder, painted on the near arm so it follows its swing.</summary>
        public static void ShoulderGrowth(PartCanvas c, ForgeHandPose h)
        {
            c.SetFrameAlong(h.ShoulderX, h.ShoulderY, h.X, h.Y);
            int x = h.ShoulderX - 1, y = h.ShoulderY;
            c.FillEllipse(x, y - 3, x + h.Width + 1, y, Flesh(PartId.NearArm));
            c.Plot(x + 1, y - 3, Flesh(PartId.NearArm, 1, true));
            c.Plot(x + h.Width + 1, y - 1, Flesh(PartId.NearArm, -1, true));
            c.ResetFrame();
        }

        /// <summary>A growth on an otherwise normal arm (the side without a mutant arm gets it when Arm growth is on).</summary>
        public static void ArmGrowth(PartCanvas c, ForgeHandPose h, bool near, bool running)
        {
            var part = near ? PartId.NearArm : PartId.FarArm;
            c.SetFrameAlong(h.ShoulderX, h.ShoulderY, h.X, h.Y);
            int ex = (h.ShoulderX + h.X) / 2 - (running ? 1 : 0);
            int ey = (h.ShoulderY + h.Y) / 2 + (running ? 1 : 0);
            c.Plot(ex + (near ? -1 : h.Width), ey - 1, Flesh(part, 0, true));
            c.Plot(ex + (near ? -1 : h.Width), ey, Flesh(part, -1, true));
            c.ResetFrame();
        }
    }
}

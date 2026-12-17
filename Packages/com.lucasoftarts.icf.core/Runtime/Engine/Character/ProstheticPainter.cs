// Copyright (c) 2026 Lucasoft Arts.
using System;
namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Home-made prostheses. Everything paints into the same layered part canvases as the organic body, on the
    /// same rig and hand/foot anchors, so prostheses follow every animated limb, the head bob, rolls and the death
    /// collapse. Construction details depend on the Prosthetics craft:
    ///   Jury-rigged - tape wraps, cord lashings, a strap cuff where it meets the body.
    ///   Licensed    - riveted joints and bolted cuffs.
    ///   Fabricator  - clean shells with a highlighted joint.
    /// </summary>
    public static class ProstheticPainter
    {
        /// <summary>Sleeve material of an organic arm: skin for the Exposed outfit, otherwise the outfit's main cloth.</summary>
        public static MaterialSlot SleeveMaterial(CharacterDefinition d) => d.outfit != null && d.outfit.style == OutfitStyle.Exposed ? MaterialSlot.Skin : MaterialSlot.ClothPrimary;

        private static Brush Metal(PartId part, int shade = 0, bool locked = false) => new Brush(part, MaterialSlot.ProstheticMetal, shade, locked);
        private static Brush Joint(PartId part, int shade = 0) => new Brush(part, MaterialSlot.ProstheticJoint, shade, true);
        private static Brush Tape(PartId part) => new Brush(part, MaterialSlot.Tape, 0, false);
        private static Brush Cord(PartId part) => new Brush(part, MaterialSlot.Cord, 0, true);
        private static GearCraft Craft(CharacterDefinition d) => (d.quality?.prosthetics ?? new GearQuality()).craft;

        // ---- Arms ----------------------------------------------------------------------------------------------

        /// <summary>Prosthetic arm on the shared hand anchor. Every variant keeps a gripping point at (h.X, h.Y).</summary>
        public static void Arm(PartCanvas c, ForgeHandPose h, bool near, ProstheticSide side, bool running, CharacterDefinition d)
        {
            var part = near ? PartId.NearArm : PartId.FarArm;
            c.SetFrameAlong(h.ShoulderX, h.ShoulderY, h.X, h.Y);
            var metal = Metal(part);
            var joint = Joint(part);
            int ex = (h.ShoulderX + h.X) / 2 - (running ? 1 : 0);
            int ey = (h.ShoulderY + h.Y) / 2 + (running ? 1 : 0);
            var craft = Craft(d);
            var sleeve = new Brush(part, SleeveMaterial(d));
            int width = h.Width;
            // Upper arm: organic (sleeve or skin) down to the stump, unless the whole arm is a frame.
            bool fullArm = side.arm == ProstheticArm.Strut || side.arm == ProstheticArm.Piston;
            if (!fullArm || side.coverArm)
                Segment(c, h.ShoulderX, h.ShoulderY, ex, ey, width, sleeve);
            switch (side.arm)
            {
                case ProstheticArm.Hook:
                case ProstheticArm.Claw:
                {
                    // A narrow pipe forearm with a cuff over the stump.
                    var forearm = side.coverArm ? sleeve : metal;
                    c.DrawLine(ex, ey, h.X, h.Y, forearm);
                    if (width > 1 && !side.coverArm) c.DrawLine(ex + 1, ey, h.X + 1, h.Y - 1, metal.WithShade(-1));
                    for (int w = 0; w < Math.Max(2, width); w++) c.Plot(ex + w, ey, joint);
                    if (side.arm == ProstheticArm.Hook)
                    {
                        // The hook bends forward and up: its inner curve is the grip.
                        c.Plot(h.X, h.Y, metal.WithShade(1));
                        c.Plot(h.X + 1, h.Y + 1, metal);
                        c.Plot(h.X + 2, h.Y, metal.WithShade(1));
                    }
                    else
                    {
                        // Two prongs either side of the grip point.
                        c.Plot(h.X, h.Y, joint);
                        c.Plot(h.X - 1, h.Y + 1, metal);
                        c.Plot(h.X + 1, h.Y + 1, metal.WithShade(1));
                        c.Plot(h.X + 1, h.Y - 1, metal);
                    }
                    break;
                }
                case ProstheticArm.Piston:
                {
                    if (side.coverArm)
                    {
                        Segment(c, ex, ey, h.X, h.Y, width, sleeve);
                        break;
                    }
                    int wide = width + 1;
                    Segment(c, h.ShoulderX, h.ShoulderY, ex, ey, wide, metal);
                    Segment(c, ex, ey, h.X, h.Y, wide, metal);
                    // Shoulder bracket and the piston running along the forearm.
                    c.FillRect(h.ShoulderX - 1, h.ShoulderY - 1, h.ShoulderX + wide - 1, h.ShoulderY, metal.WithShade(1));
                    c.DrawLine(ex + wide - 1, ey + 1, h.X + wide - 1, h.Y - 1, joint);
                    c.Plot(ex, ey, joint);
                    break;
                }
                case ProstheticArm.Strut:
                {
                    if (side.coverArm)
                    {
                        Segment(c, ex, ey, h.X, h.Y, width, sleeve);
                        break;
                    }
                    // Bare struts: a dark main bar and a lighter brace, bolted at the elbow.
                    for (int w = 0; w < Math.Max(1, width); w++)
                    {
                        var bar = w == 0 ? joint : metal.WithShade(-1);
                        c.DrawLine(h.ShoulderX + w, h.ShoulderY, ex + w, ey, bar);
                        c.DrawLine(ex + w, ey, h.X + w, h.Y, bar);
                    }
                    c.Plot(h.ShoulderX, h.ShoulderY, metal.WithShade(1));
                    c.Plot(ex, ey, metal.WithShade(1));
                    break;
                }
            }
            if (side.arm != ProstheticArm.Hook && side.arm != ProstheticArm.Claw)
                for (int w = 0; w < h.Width; w++) c.Plot(h.X + w, h.Y, metal.WithShade(1));
            // Construction.
            int mx = (ex + h.X) / 2, my = (ey + h.Y) / 2;
            if (!side.coverArm)
                switch (craft)
                {
                    case GearCraft.JuryRigged:
                        c.Plot(mx, my, Tape(part));
                        if (width > 1) c.Plot(mx + 1, my, Tape(part));
                        c.Plot(ex, ey - 1, Cord(part));
                        break;
                    case GearCraft.Licensed:
                        c.Plot(ex, ey, metal.WithShade(2));
                        break;
                    default:
                        c.Plot(ex, ey, joint.WithShade(1));
                        break;
                }
            c.ResetFrame();
        }

        private static void Segment(PartCanvas c, int x0, int y0, int x1, int y1, int width, Brush brush)
        {
            for (int w = 0; w < width; w++) c.DrawLine(x0 + w, y0, x1 + w, y1, brush);
        }

        // ---- Legs ----------------------------------------------------------------------------------------------

        public static void Leg(PartCanvas c, CharacterRig r, ForgePose p, bool near, ProstheticSide side, CharacterDefinition d)
        {
            int x = near ? r.NearLegX0 : r.FarLegX0;
            int dx = near ? p.NearFootX : p.FarFootX, dy = near ? p.NearFootY : p.FarFootY;
            int top = r.PelvisY + p.BodyY, bottom = r.Ground + dy;
            var part = near ? PartId.NearLeg : PartId.FarLeg;
            c.SetFrameAlong(x, top, x + dx, bottom);
            var metal = Metal(part);
            var joint = Joint(part);
            var cloth = new Brush(part, MaterialSlot.ClothSecondary);
            int width = r.LegWidth;
            int kx = x + dx / 2 + (p.Running ? 1 : 0), ky = (top + bottom) / 2;
            var craft = Craft(d);
            switch (side.leg)
            {
                case ProstheticLeg.Peg:
                {
                    // Organic thigh in its trouser leg, then a single peg from the knee with a strap.
                    for (int w = 0; w < width; w++) c.DrawLine(x + w, top, kx + w, ky, cloth);
                    int px = kx + (width - 1) / 2;
                    c.DrawLine(px, ky, x + dx + (width - 1) / 2, bottom, craft == GearCraft.JuryRigged ? new Brush(part, MaterialSlot.EquipmentWood) : metal);
                    for (int w = 0; w < width; w++) c.Plot(kx + w, ky, joint);
                    c.Plot(x + dx + (width - 1) / 2, bottom, metal.WithShade(-1));
                    break;
                }
                case ProstheticLeg.Strut:
                    for (int w = 0; w < width; w++)
                    {
                        var bar = w == 0 ? joint : metal.WithShade(-1);
                        c.DrawLine(x + w, top, kx + w, ky, bar);
                        c.DrawLine(kx + w, ky, x + dx + w, bottom, bar);
                    }
                    c.Plot(kx, ky, metal.WithShade(1));
                    c.DrawLine(x + dx, bottom, x + dx + width, bottom, metal.WithShade(1));
                    break;
                default:
                {
                    // Piston: a heavy lower leg one pixel wider at the front, with a broad foot.
                    for (int w = 0; w < width; w++) c.DrawLine(x + w, top, kx + w, ky, cloth);
                    for (int w = 0; w <= width; w++) c.DrawLine(kx + w, ky, x + dx + w, bottom, metal);
                    c.FillRect(kx, ky, kx + width, ky, joint);
                    c.DrawLine(x + dx, bottom, x + dx + width + 1, bottom, metal.WithShade(-1));
                    if (bottom - ky > 2) c.Plot(kx + width, ky + 1, metal.WithShade(1));
                    break;
                }
            }
            if (craft == GearCraft.JuryRigged && side.leg != ProstheticLeg.Strut && ky + 1 < bottom)
                c.Plot(kx + (width > 1 ? 1 : 0), ky + 1, Tape(part));
            c.ResetFrame();
        }

        // ---- Head ----------------------------------------------------------------------------------------------

        /// <summary>Prosthetic eyes and face plates. Runs after the organic face details.</summary>
        public static void Head(PartCanvas c, CharacterRig r, CharacterDefinition d, bool closedEyes)
        {
            var b = d.prosthetics;
            var metal = Metal(PartId.Head);
            var joint = Joint(PartId.Head);
            var craft = Craft(d);
            bool front = r.View == ViewAngle.Front, qback = r.View == ViewAngle.ThreeQuarterBack;
            switch (b.face)
            {
                case FacePlate.JawPlate when front:
                    PlateOver(c, r.HeadX0 + 1, r.MouthY, r.HeadX1 - 1, r.HeadY1, metal);
                    c.Plot(r.HeadX0 + 1, r.MouthY, metal.WithShade(2));
                    c.Plot(r.HeadX1 - 1, r.MouthY, craft == GearCraft.JuryRigged ? Cord(PartId.Head) : metal.WithShade(2));
                    break;
                case FacePlate.JawPlate when qback:
                    PlateOver(c, r.HeadX1 - 1, r.MouthY, r.HeadX1 + 1, r.HeadY1, metal);
                    break;
                case FacePlate.JawPlate when r.FaceVisible:
                    PlateOver(c, r.NearEyeX - 1, r.MouthY, r.HeadX1 + 1, r.HeadY1, metal);
                    // Rivets or lashings at the hinge.
                    c.Plot(r.NearEyeX - 1, r.MouthY, craft == GearCraft.JuryRigged ? Cord(PartId.Head) : metal.WithShade(2));
                    for (int x = r.NearEyeX + 1; x <= r.HeadX1; x += 2)
                        if (c.PartAt(x, r.HeadY1) == PartId.Head && c.MaterialAt(x, r.HeadY1) == MaterialSlot.ProstheticMetal) c.Plot(x, r.HeadY1, joint);
                    break;
                case FacePlate.CheekPlate when qback:
                    PlateOver(c, r.HeadX1 - 2, r.EyeY + 2, r.HeadX1, r.HeadY1 - 1, metal);
                    break;
                case FacePlate.CheekPlate when r.FaceVisible:
                    PlateOver(c, r.HeadX0 + 1, r.EyeY + 2, r.NearEyeX + 1, r.HeadY1 - 1, metal);
                    c.Plot(r.HeadX0 + 1, r.EyeY + 2, metal.WithShade(2));
                    c.Plot(r.NearEyeX + 1, r.HeadY1 - 1, craft == GearCraft.JuryRigged ? Tape(PartId.Head) : metal.WithShade(2));
                    break;
            }
            if (!r.FaceVisible) return;
            for (int i = 0; i < 2; i++)
            {
                bool near = i == 0;
                var eye = b.Side(near).eye;
                if (eye != ProstheticEye.Original)
                    Eye(c, r, near ? r.NearEyeX : r.FarEyeX, r.EyeY, near ? r.NearEyeWidth : r.FarEyeWidth, eye, closedEyes, near && !front);
            }
        }

        private static void Eye(PartCanvas c, CharacterRig r, int x, int y, int width, ProstheticEye eye, bool closed, bool near)
        {
            var rim = Metal(PartId.Head, 1, true);
            var lens = new Brush(PartId.Head, MaterialSlot.Lens, closed ? -1 : 1, true);
            var dark = new Brush(PartId.Head, MaterialSlot.Void, 0, true);
            switch (eye)
            {
                case ProstheticEye.Lens:
                    c.FillRect(x - 1, y - 1, x + width, y + 2, rim);
                    c.FillRect(x, y, x + width - 1, y + 1, lens.WithShade(closed ? -1 : 0));
                    c.Plot(x, y, lens);
                    break;
                case ProstheticEye.Scope:
                {
                    c.FillRect(x - 1, y - 1, x + width, y + 2, rim);
                    c.FillRect(x, y, x + width - 1, y + 1, Joint(PartId.Head));
                    // The tube juts out past the face (it never shortens: the far eye sits on the face edge).
                    int tip = near ? Math.Max(x + width + 1, r.FarEyeX + 2) : x + 3;
                    c.FillRect(x + width, y, tip - 1, y, Metal(PartId.Head, 0, true));
                    c.Plot(tip, y, lens);
                    break;
                }
                case ProstheticEye.Sewn:
                    // Stitched-shut lid: skin over the socket with dark stitches.
                    c.FillRect(x, y, x + width - 1, y + 1, new Brush(PartId.Head, MaterialSlot.Skin, -1, true));
                    c.Plot(x, y + 1, dark);
                    if (width > 1) c.Plot(x + 1, y, dark);
                    break;
            }
        }

        /// <summary>Plates the head pixels inside a box, keeping teeth and tusks.</summary>
        private static void PlateOver(PartCanvas c, int x0, int y0, int x1, int y1, Brush metal)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (c.PartAt(x, y) == PartId.Head && c.MaterialAt(x, y) != MaterialSlot.Tooth && c.MaterialAt(x, y) != MaterialSlot.Eye)
                        c.Plot(x, y, metal);
        }

        // ---- Torso ---------------------------------------------------------------------------------------------

        /// <summary>Spine brace or bolted plates on the body layer.</summary>
        public static void Torso(PartCanvas c, CharacterRig r, CharacterDefinition d)
        {
            var b = d.prosthetics;
            var metal = Metal(PartId.Torso);
            var joint = Joint(PartId.Torso);
            bool exposed = d.outfit.style == OutfitStyle.Exposed;
            int t = r.TorsoY0, bt = r.TorsoY1;
            switch (b.torso)
            {
                case TorsoBrace.SpineBrace:
                {
                    // A rod down the back with a strap across the chest at mid height.
                    int bx = r.View == ViewAngle.Back ? r.TorsoMid0 : r.TorsoLeft(t) - 1;
                    if (r.View != ViewAngle.Front) c.DrawLine(bx, t - 1, bx, bt, metal);
                    if (r.View != ViewAngle.Front) c.Plot(bx, t - 1, metal.WithShade(1));
                    int sy = t + Math.Max(1, (bt - t) / 2);
                    for (int x = r.TorsoLeft(sy); x <= r.TorsoRight(sy); x++)
                        if (c.PartAt(x, sy) == PartId.Torso) c.Plot(x, sy, Craft(d) == GearCraft.JuryRigged ? Cord(PartId.Torso) : joint);
                    break;
                }
                case TorsoBrace.BoltedPlates:
                    c.DrawLine(r.TorsoX0, t, r.TorsoX1, t, metal.WithShade(1));
                    for (int y = t + 1; y < bt && (exposed || !r.BackShown); y++)
                        for (int x = r.TorsoLeft(y); x <= r.TorsoRight(y); x++)
                            if (c.PartAt(x, y) == PartId.Torso && (exposed ? c.MaterialAt(x, y) == MaterialSlot.Skin : x >= (r.Frontal ? r.TorsoX0 : r.AnchorX)))
                                c.Plot(x, y, metal);
                    c.Plot(r.TorsoX1 - 1, t + 1, metal.WithShade(2));
                    break;
            }
        }

        // ---- Grip restoration ----------------------------------------------------------------------------------

        /// <summary>Weapon painters repaint the grip. Restore only prosthetic hand pixels, never the weapon itself.</summary>
        public static void RestoreGrip(PartCanvas c, CharacterRig r, ForgePose p, ProstheticParameters b)
        {
            for (int side = 0; side < 2; side++)
            {
                bool near = side == 0;
                if (b.Side(near).arm == ProstheticArm.Original) continue;
                var h = ForgeHandPose.Get(r, p, near);
                var part = near ? PartId.NearArm : PartId.FarArm;
                for (int y = h.Y - 1; y <= h.Y + 1; y++)
                    for (int x = h.X; x < h.X + Math.Max(2, h.Width); x++)
                        if (c.PartAt(x, y) == part && c.MaterialAt(x, y) == MaterialSlot.Skin)
                            c.Plot(x, y, new Brush(part, MaterialSlot.ProstheticMetal, 1, true));
            }
        }
    }
}

// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// The last zombie stage: a bare skeleton (<see cref = "ZombieParameters.skeletal"/>). It is drawn on the same rig,
    /// canvases and anchors as the living character, so it keeps the race's head shape, height, build, helmet,
    /// armour plates, life support, weapon and shield, and moves through every animation.
    ///   Head  - skin turns to bone, the face to a skull (dark sockets, a nose hole, a row of teeth); hair, beard,
    ///           ears and skin details are gone. Tusks and fangs stay.
    ///   Torso - collarbones, rib bars over dark gaps, a sternum, a bare spine at the waist and a pelvis.
    ///   Limbs - one-pixel bones from shoulder to hand and from hip to foot, with bony toes.
    ///   Cloth - only rags are left: strips hanging from the shoulders and the belt, scraps of sleeve and trouser,
    ///           tatters of cloaks and robes (<see cref = "ZombieParameters.remnants"/>). Metal gear lasts.
    /// The stored appearance and outfit are never changed: <see cref = "Prepare"/> works on the render copy.
    /// Every rag is a pure function of the variation seed and each pixel's texture coordinates, so the rags stay
    /// in place in every frame and in both facings.
    /// </summary>
    public static class SkeletonPainter
    {
        private static Brush B(PartId part, MaterialSlot material, int shade = 0) => new Brush(part, material, shade, true);

        /// <summary>True when the definition is drawn as a skeleton.</summary>
        public static bool IsSkeleton(CharacterDefinition d) => d != null && d.zombie != null && d.zombie.skeletal;

        /// <summary>
        /// Render-copy changes for a skeleton: skull face, bone skin, no hair or ears, no shoes, no soft boots or gloves.
        /// Call on the clone the renderer draws, never on stored data.
        /// </summary>
        public static void Prepare(CharacterDefinition d)
        {
            if (!IsSkeleton(d)) return;
            var a = d.appearance;
            var z = d.zombie;
            a.skinColor = z.boneColor;
            a.hairStyle = HairStyle.Bald;
            a.beardStyle = BeardStyle.None;
            a.eyebrows = false;
            a.mouth = false;
            a.earStyle = EarStyle.None;
            a.eyeStyle = EyeStyle.Hollow;
            a.noseStyle = NoseStyle.Hole;
            a.eyeColor = z.socketColor;
            // Bone keeps tusks, fangs and the hard alien parts (mandibles, crystal shards, bony frills); everything soft is gone.
            a.features = (a.features & (FaceFeature.Tusks | FaceFeature.Fangs | FaceFeature.Earring | FaceFeature.Mandibles | FaceFeature.Shards | FaceFeature.Frill)) | FaceFeature.Grin;
            z.pallor = 0;
            z.rot = 0;
            z.veins = false;
            z.sunkenEyes = false;
            z.slackJaw = false;
            z.bandage = false;
            z.wounds = ZombieWounds.None;
            z.bones = ExposedBone.None;
            d.outfit.shoes = false;
            // Flesh mutations rot away with the flesh; metal prostheses last.
            d.mutations = new MutationParameters();
            var e = d.equipment;
        }

        // ---- Torso ---------------------------------------------------------------------------------------------

        /// <summary>
        /// Replaces the body canvas (torso, skirt, pelvis, armour and cape, painted at rest) with the ribcage, spine and
        /// pelvis plus whatever rags and metal survive. Runs after the outfit, armour and accessories.
        /// </summary>
        public static void Body(PartCanvas c, CharacterRig r, CharacterDefinition d)
        {
            if (!IsSkeleton(d)) return;
            var z = d.zombie;
            var src = Snapshot(c);
            uint seed = (uint)d.variationSeed * 2654435761u ^ 0x5E1Eu;
            int t = r.TorsoY0, b = r.TorsoY1;
            // Wipe everything that is not lasting metal or a rag.
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < c.Width; x++)
                {
                    var part = src.PartAt(x, y);
                    if (part == PartId.None) continue;
                    var m = src.MaterialAt(x, y);
                    if (IsMetal(m))
                    {
                        // Mail and plates rot at their straps: a few holes open, the rest hangs on.
                        if (Cell(seed ^ 0x77u, src.UAt(x, y), src.VAt(x, y), 2) < 0.28 + (100 - z.remnants) / 400.0)
                            c.Erase(x, y);
                        continue;
                    }
                    if (IsSoft(m) && Rag(seed, src, x, y, part, r, z.remnants))
                        continue;
                    c.Erase(x, y);
                }

            // The ribcage: shoulder ends and a dark neck gap on the top row (so the skull stands clear of the chest),
            // rib bars on the rows below with dark gaps between them, a sternum and spine down the middle; the waist
            // row is spine only.
            var bone = new Brush(PartId.Torso, MaterialSlot.Bone);
            var gap = B(PartId.Torso, MaterialSlot.Void);
            int left = r.TorsoX0, right = r.TorsoX1, mid = r.Frontal ? r.TorsoMid0 : r.AnchorX;
            int spine = mid;
            for (int y = t; y <= b; y++)
            {
                int k = y - t;
                bool waist = y == b && b >= t + 2;
                for (int x = left; x <= right; x++)
                {
                    if (!c.IsEmpty(x, y)) continue; // a rag or mail sits in front
                    bool edge = x == left || x == right;
                    if (waist)
                    {
                        if (x == spine) c.Plot(x, y, bone.WithShade(-1));
                        continue;
                    }
                    if (k == 0)
                    {
                        bool shoulder = x <= left + 1 || x >= right - 1;
                        c.Plot(x, y, shoulder ? bone.WithShade(x >= right - 1 ? 1 : 0) : x == spine ? bone.WithShade(-1) : gap);
                    }
                    else if ((k & 1) == 1)
                    {
                        // Lower ribs curve in: their outermost pixels step inside.
                        if (edge && k >= 3) continue;
                        c.Plot(x, y, bone.WithShade(x < mid ? -1 : x == right ? 1 : 0));
                    }
                    else if (x == spine || x == mid + 1)
                        c.Plot(x, y, bone.WithShade(x == spine ? -1 : 0));
                    else if (!edge)
                        c.Plot(x, y, gap);
                }
            }

            // Pelvis: a bone bar over the hips with a dark middle.
            int py = r.PelvisY;
            int p0 = Math.Max(left, r.NearLegX0), p1 = Math.Min(right, r.FarLegX0 + r.LegWidth - 1);
            for (int x = p0; x <= p1; x++)
            {
                if (!c.IsEmpty(x, py) && c.MaterialAt(x, py) != MaterialSlot.Bone) continue;
                bool hole = x > p0 && x < p1 && x != spine && p1 - p0 >= 4;
                c.Plot(x, py, hole ? B(PartId.Pelvis, MaterialSlot.Void) : new Brush(PartId.Pelvis, MaterialSlot.Bone, x == p0 ? -1 : 0, true));
            }
            if (c.IsEmpty(spine, py)) c.Plot(spine, py, new Brush(PartId.Pelvis, MaterialSlot.Bone, -1, true));
        }

        /// <summary>
        /// True where a rag of cloth survives: strips that hang from the shoulder line and the belt down to a seeded
        /// length, plus the belt itself when there is enough left. Robes, hems and cloaks keep strips from their top.
        /// </summary>
        private static bool Rag(uint seed, PartCanvas s, int x, int y, PartId part, CharacterRig r, int remnants)
        {
            if (remnants <= 0) return false;
            int u = s.UAt(x, y), v = s.VAt(x, y);
            uint key = seed ^ (uint)part * 0x9E37u;
            // The belt row lasts longest (leather and buckle).
            var m = s.MaterialAt(x, y);
            if (part == PartId.Torso && y == r.TorsoY1 && (m == MaterialSlot.Leather || m == MaterialSlot.Accent || m == MaterialSlot.Cord))
                return remnants >= 12 && Hash(key ^ 0xBE17u, (uint)u) % 100 < 55 + remnants / 2;
            // Each column is a strip or not; a strip hangs from the top of its region down to a seeded length.
            bool strip = Hash(key ^ 0x51u, (uint)(u * 31 + 7)) % 100 < (part == PartId.Torso ? 6 + remnants / 2 : 14 + remnants * 7 / 10);
            if (!strip) return false;
            int top = part == PartId.Torso ? r.TorsoY0 : part == PartId.Pelvis ? r.PelvisY : TopOf(s, x, y, part);
            int length = 1 + (int)(Hash(key ^ 0x52u, (uint)(u * 17 + 3)) % (uint)(2 + remnants / 12));
            return v - top < length;
        }

        /// <summary>Top row of the region of <paramref name = "part"/> in this column (cloaks, robes, hems).</summary>
        private static int TopOf(PartCanvas s, int x, int y, PartId part)
        {
            int top = y;
            while (top > 0 && s.PartAt(x, top - 1) == part) top--;
            return s.VAt(x, top);
        }

        private static bool IsMetal(MaterialSlot m) =>
            m == MaterialSlot.ArmorMetal || m == MaterialSlot.ArmorTrim || m == MaterialSlot.AccessoryMetal || m == MaterialSlot.AccessoryTrim ||
            m == MaterialSlot.EquipmentMetal || m == MaterialSlot.EquipmentTrim || m == MaterialSlot.Scorch || m == MaterialSlot.ProstheticMetal ||
            m == MaterialSlot.ProstheticJoint || m == MaterialSlot.Insignia || m == MaterialSlot.InsigniaBack || CharacterAnimationRenderer.IsLight(m);

        private static bool IsSoft(MaterialSlot m) =>
            m == MaterialSlot.ClothPrimary || m == MaterialSlot.ClothSecondary || m == MaterialSlot.Leather || m == MaterialSlot.Accent ||
            m == MaterialSlot.ArmorLeather || m == MaterialSlot.AccessoryLeather || m == MaterialSlot.EquipmentLeather ||
            m == MaterialSlot.Patch || m == MaterialSlot.Cord || m == MaterialSlot.Tape || m == MaterialSlot.Marking || m == MaterialSlot.Tooth || m == MaterialSlot.ScrapPaint;

        // ---- Limbs ---------------------------------------------------------------------------------------------

        /// <summary>
        /// A bone arm from the shoulder to the hand (one pixel thick, a bony hand at the end), with a scrap of sleeve at
        /// the shoulder when the seed leaves one. Replaces the living arm painter for skeletons.
        /// </summary>
        public static void Arm(PartCanvas c, ForgeHandPose h, bool near, CharacterDefinition d, bool running)
        {
            var part = near ? PartId.NearArm : PartId.FarArm;
            c.SetFrameAlong(h.ShoulderX, h.ShoulderY, h.X, h.Y);
            var bone = new Brush(part, MaterialSlot.Skin);
            int sx = h.ShoulderX + (h.Width - 1) / 2;
            if (running)
            {
                int elbowX = (h.ShoulderX + h.X) / 2 - 1 + (h.Width - 1) / 2;
                int elbowY = (h.ShoulderY + h.Y) / 2 + 1;
                c.DrawLine(sx, h.ShoulderY, elbowX, elbowY, bone);
                c.DrawLine(elbowX, elbowY, h.X + (h.Width - 1) / 2, h.Y, bone);
            }
            else
                c.DrawLine(sx, h.ShoulderY, h.X + (h.Width - 1) / 2, h.Y, bone);
            for (int i = 0; i < h.Width; i++)
                c.Plot(h.X + i, h.Y, bone.WithMaterial(MaterialSlot.Skin));
            uint key = (uint)d.variationSeed * 40503u ^ (near ? 0xA1u : 0xA2u);
            if (d.zombie.remnants >= 10 && !BareArms(d.outfit.style) && Hash(key, 0x51EEu) % 100 < 35 + d.zombie.remnants)
            {
                c.Plot(sx, h.ShoulderY, new Brush(part, MaterialSlot.ClothPrimary));
                if (h.Width > 1) c.Plot(sx + 1, h.ShoulderY, new Brush(part, MaterialSlot.ClothPrimary, -1, true));
            }
            c.ResetFrame();
        }

        /// <summary>
        /// A bone leg from the hip to a bony foot that points forward, with a trouser scrap at the hip when the seed
        /// leaves one. Greaves are kept; soft boots and shoes are gone.
        /// </summary>
        public static void Leg(PartCanvas c, CharacterRig r, ForgePose p, bool near, CharacterDefinition d)
        {
            int x0 = near ? r.NearLegX0 : r.FarLegX0;
            int dx = near ? p.NearFootX : p.FarFootX, dy = near ? p.NearFootY : p.FarFootY;
            var part = near ? PartId.NearLeg : PartId.FarLeg;
            var bone = new Brush(part, MaterialSlot.Skin);
            int top = r.PelvisY + p.BodyY, footY = r.Ground + dy;
            int x = x0 + (r.LegWidth - 1) / 2;
            c.SetFrameAlong(x, top, x + dx, footY);
            if (p.Running)
            {
                int kneeX = x + dx / 2 + 1;
                int kneeY = (top + footY) / 2;
                c.DrawLine(x, top, kneeX, kneeY, bone);
                c.DrawLine(kneeX, kneeY, x + dx, footY, bone);
            }
            else
                c.DrawLine(x, top, x + dx, footY, bone);
            // Toes point forward (+x before mirroring).
            c.Plot(x + dx + 1, footY, bone.WithShade(-1));
            uint key = (uint)d.variationSeed * 69069u ^ (near ? 0xB1u : 0xB2u);
            if (d.zombie.remnants >= 10 && true && Hash(key, 0x7EA5u) % 100 < 30 + d.zombie.remnants)
                c.Plot(x, top, new Brush(part, MaterialSlot.ClothSecondary));
            EquipmentPainter.PaintBoot(c, x + dx, footY, Math.Min(2, r.LegWidth), near, d);
            c.ResetFrame();
        }

        // ---- Helpers -------------------------------------------------------------------------------------------

        /// <summary>Outfits without sleeves (no sleeve scrap is left on a skeleton's arm).</summary>
        private static bool BareArms(OutfitStyle style) => style == OutfitStyle.Exposed || style == OutfitStyle.Waistcoat;

        private static PartCanvas Snapshot(PartCanvas c)
        {
            var copy = new PartCanvas(c.Width, c.Height);
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < c.Width; x++)
                    copy.CopyPixel(c, x, y, x, y);
            return copy;
        }

        private static int Floor(int a, int size) => a >= 0 ? a / size : (a - size + 1) / size;

        private static double Cell(uint key, int u, int v, int size) => (Hash(key, unchecked((uint)(Floor(u, size) * 83492791) ^ (uint)Floor(v, size) * 2654435761u)) % 1000) / 1000.0;

        private static uint Hash(uint a, uint b) => SurfacePass.Hash(a, b);
    }
}

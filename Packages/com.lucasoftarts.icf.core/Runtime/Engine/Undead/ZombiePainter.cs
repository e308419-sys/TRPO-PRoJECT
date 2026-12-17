// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Paints the zombie layer on the character's own head, body and limbs, on the same layered canvases and anchors,
    /// so wounds, bone and blood move with every animation. Corpse pallor is a palette change
    /// (<see cref = "MaterialPalette.InfectedSkin"/>); rot patches, veins and blood on skin and clothes are surface effects
    /// (<see cref = "UndeadSurfacePass"/>). Works for every organic race: ears, tusks, beards and alien features stay where they are.
    /// </summary>
    public static class ZombiePainter
    {
        private static Brush B(PartId part, MaterialSlot material, int shade = 0) => new Brush(part, material, shade, true);

        // ---- Head ----------------------------------------------------------------------------------------------

        /// <summary>Eyes, sunken sockets, mouth, torn cheek, bare jaw and skull, neck bite and hair loss. Runs after the face details.</summary>
        public static void Head(PartCanvas c, CharacterRig r, CharacterDefinition d, bool closedEyes, bool mouthOpen)
        {
            var z = d.zombie;
            if (z == null || !z.Any) return;
            if (z.skeletal)
            {
                // A skull: no hair or beard (inside the skull outline it turns to bone), sockets lit or empty,
                // nothing else of the flesh layer.
                for (int y = 0; y < c.Height; y++)
                    for (int x = 0; x < c.Width; x++)
                    {
                        var part = c.PartAt(x, y);
                        if (part != PartId.Hair && part != PartId.LongHair && part != PartId.Beard) continue;
                        bool insideSkull = x >= r.HeadX0 && x <= r.HeadX1 && y >= r.HeadY0 && y <= r.HeadY1;
                        if (insideSkull) c.Plot(x, y, new Brush(PartId.Head, MaterialSlot.Skin));
                        else c.Erase(x, y);
                    }
                if (!closedEyes && r.FaceVisible)
                {
                    Eye(c, r, true, z.Eye(true));
                    Eye(c, r, false, z.Eye(false));
                }
                return;
            }
            bool faceOn = r.View == ViewAngle.Front, face = r.FaceVisible;
            int nl = r.NearEyeX, nr = r.NearEyeX + r.NearEyeWidth - 1, fx = MouthX(r), ey = r.EyeY, my = r.MouthY, chin = r.HeadY1;
            int jaw0 = faceOn ? r.HeadX0 + 1 : nl - 1, jaw1 = faceOn ? r.HeadX1 - 1 : fx;
            if (z.hairLoss) HairLoss(c, r, d.variationSeed, 0x2D3Au, 50);
            if (z.sunkenEyes && face)
            {
                foreach (int x in faceOn ? new[] { nl, nr, r.FarEyeX, r.FarEyeX + r.FarEyeWidth - 1 } : new[] { nl, nr, r.FarEyeX })
                {
                    ShadeSkin(c, x, ey + 2, -2);
                    ShadeSkin(c, x, ey - 1, -1);
                }
            }
            if (!closedEyes && r.FaceVisible)
            {
                Eye(c, r, true, z.Eye(true));
                Eye(c, r, false, z.Eye(false));
            }
            if (z.Has(ExposedBone.Jaw) && face)
            {
                // Bare lower jaw: bone with a row of teeth; the lips (and a beard over them) are gone.
                for (int y = my; y <= chin; y++)
                    for (int x = jaw0; x <= jaw1; x++)
                        if (IsFace(c, x, y))
                            c.Plot(x, y, B(PartId.Head, MaterialSlot.Bone, y == chin ? -1 : 0));
                for (int x = jaw0 + 1; x <= jaw1 - (faceOn ? 1 : 0); x++)
                    if (c.PartAt(x, my) == PartId.Head)
                        c.Plot(x, my, B(PartId.Head, ((x - jaw0 - 1) & 1) == 0 ? MaterialSlot.Tooth : MaterialSlot.Void, 1));
                c.Plot(jaw0, my - 1, B(PartId.Head, MaterialSlot.Wound));
            }
            if (z.Has(ZombieWounds.TornCheek) && !z.Has(ExposedBone.Jaw) && face)
            {
                // Teeth show through a hole in the near cheek.
                PlotOnFace(c, nl - 1, my, B(PartId.Head, MaterialSlot.Wound, -1));
                PlotOnFace(c, nl, my, B(PartId.Head, MaterialSlot.Tooth, 1));
                PlotOnFace(c, nr, my, B(PartId.Head, MaterialSlot.Wound));
                PlotOnFace(c, nl, my - 1, B(PartId.Head, MaterialSlot.Wound, -1));
            }
            if (z.slackJaw || mouthOpen)
                OpenMouth(c, r, z.blood, z.Has(ExposedBone.Jaw));
            else if (z.blood >= 35 && face)
            {
                // Bloody lips and a smear on the chin.
                PlotOnFace(c, fx - 1, my, B(PartId.Head, MaterialSlot.Blood));
                PlotOnFace(c, fx, my, B(PartId.Head, MaterialSlot.Blood, -1));
                if (z.blood >= 55) PlotOnFace(c, fx - 1, chin, B(PartId.Head, MaterialSlot.DriedBlood));
            }
            if (z.Has(ExposedBone.Skull))
            {
                // A bare patch on the crown, ragged at the edge.
                int x0 = r.Frontal ? r.HeadMid0 - 1 : r.HeadX0 + Math.Max(2, r.HeadWidth / 2 - 2), y0 = r.HeadY0;
                for (int y = y0 - 1; y <= y0 + 1; y++)
                    for (int x = x0; x <= x0 + 2; x++)
                    {
                        var part = c.PartAt(x, y);
                        bool inside = x >= r.HeadX0 && x <= r.HeadX1 && y >= r.HeadY0;
                        if (!inside) { if (part == PartId.Hair || part == PartId.LongHair) c.Erase(x, y); continue; }
                        if (part == PartId.Head || part == PartId.Hair)
                            c.Plot(x, y, B(PartId.Head, MaterialSlot.Bone, y == y0 ? 1 : 0));
                    }
                Plot(c, x0 - 1, y0 + 1, B(PartId.Head, MaterialSlot.Wound, -1), PartId.Head, PartId.Hair);
                Plot(c, x0 + 3, y0, B(PartId.Head, MaterialSlot.Wound, -1), PartId.Head, PartId.Hair);
            }
            if (z.Has(ZombieWounds.NeckBite))
            {
                // A bite at the back of the jaw, on the side of the neck.
                int x = r.HeadX0 + 1;
                Plot(c, x, chin, B(PartId.Head, MaterialSlot.Wound, -1), PartId.Head, PartId.Hair, PartId.Beard, PartId.LongHair);
                Plot(c, x + 1, chin, B(PartId.Head, MaterialSlot.Blood), PartId.Head, PartId.Hair, PartId.Beard, PartId.LongHair);
                Plot(c, x + 1, chin - 1, B(PartId.Head, MaterialSlot.Wound), PartId.Head, PartId.Hair, PartId.Beard, PartId.LongHair);
            }
        }

        /// <summary>
        /// An open mouth at the front of the face: upper teeth, a dark gap and a dropped chin one pixel below the jaw line.
        /// Blood runs from the corner when <paramref name = "blood"/> is high.
        /// </summary>
        public static void OpenMouth(PartCanvas c, CharacterRig r, int blood, bool bareJaw)
        {
            if (!r.FaceVisible) return;
            int fx = MouthX(r), my = r.MouthY, chin = r.HeadY1;
            var part = PartId.Head;
            if (!bareJaw)
            {
                PlotOnFace(c, fx - 2, my, B(part, MaterialSlot.Tooth, 1));
                PlotOnFace(c, fx - 1, my, B(part, MaterialSlot.Void));
                PlotOnFace(c, fx, my, B(part, MaterialSlot.Void));
                PlotOnFace(c, fx - 1, chin, B(part, MaterialSlot.Tooth));
            }
            else
            {
                PlotOnFace(c, fx - 1, my, B(part, MaterialSlot.Void));
                PlotOnFace(c, fx, my, B(part, MaterialSlot.Void));
            }
            // The jaw hangs one row lower (behind a beard it stays hidden).
            var jaw = bareJaw ? B(part, MaterialSlot.Bone, -1) : new Brush(part, MaterialSlot.Skin, -1, true);
            if (c.PartAt(fx - 2, chin + 1) != PartId.Beard) c.Plot(fx - 2, chin + 1, jaw);
            if (c.PartAt(fx - 1, chin + 1) != PartId.Beard) c.Plot(fx - 1, chin + 1, jaw);
            if (blood >= 30) c.Plot(fx, chin, B(part, MaterialSlot.Blood));
            if (blood >= 55 && c.PartAt(fx - 1, chin + 1) == part) c.Plot(fx - 1, chin + 1, B(part, MaterialSlot.Blood, -1));
        }

        /// <summary>The front corner of the mouth: the far eye column in profile, just right of centre head-on.</summary>
        private static int MouthX(CharacterRig r) => r.View == ViewAngle.Front ? r.HeadMid1 + 1 : r.FarEyeX;

        private static void Eye(PartCanvas c, CharacterRig r, bool near, InfectedEye eye)
        {
            if (eye == InfectedEye.Normal) return;
            int x0 = near ? r.NearEyeX : r.FarEyeX, x1 = near ? r.NearEyeX + r.NearEyeWidth - 1 : r.FarEyeX + r.FarEyeWidth - 1;
            for (int y = r.EyeY - 1; y <= r.EyeY + 1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if (c.PartAt(x, y) != PartId.Head || (c.MaterialAt(x, y) != MaterialSlot.Eye && c.MaterialAt(x, y) != MaterialSlot.Tooth)) continue;
                    switch (eye)
                    {
                        case InfectedEye.Bloodshot:
                            // A pale eye with a red lower half.
                            c.Plot(x, y, y > r.EyeY ? B(PartId.Head, MaterialSlot.Blood, 1) : B(PartId.Head, MaterialSlot.Tooth, 0));
                            break;
                        case InfectedEye.Clouded:
                            c.Plot(x, y, B(PartId.Head, MaterialSlot.Tooth, y == r.EyeY ? 1 : -1));
                            break;
                        default:
                            c.Plot(x, y, B(PartId.Head, MaterialSlot.Void));
                            break;
                    }
                }
            if (eye == InfectedEye.Empty)
            {
                // The socket: darker skin around the hole.
                for (int x = x0 - 1; x <= x1 + 1; x++)
                {
                    ShadeSkin(c, x, r.EyeY - 1, -2);
                    ShadeSkin(c, x, r.EyeY + 2, -2);
                }
            }
        }

        // ---- Torso ---------------------------------------------------------------------------------------------

        /// <summary>Blood down the front, a chest wound or bare ribs, blood from a neck bite. Painted over clothes and armour.</summary>
        public static void Torso(PartCanvas c, CharacterRig r, CharacterDefinition d)
        {
            var z = d.zombie;
            if (z == null || !z.Any || z.skeletal) return;
            bool faceOn = r.View == ViewAngle.Front;
            int t = r.TorsoY0, b = r.TorsoY1, mid = faceOn ? r.TorsoMid0 - 2 : r.AnchorX;
            int front = faceOn ? r.TorsoMid1 + 3 : r.TorsoRight(t);
            if (r.FaceVisible && z.Has(ExposedBone.Ribs))
            {
                // The clothes are torn open over the ribs: bone bars on dark flesh.
                for (int y = t + 1; y <= Math.Min(b, t + 3); y++)
                    for (int x = mid; x <= front - 1; x++)
                        if (!c.IsEmpty(x, y))
                            c.Plot(x, y, ((y - t) & 1) == 1 ? B(PartId.Armor, MaterialSlot.Bone, x == mid ? -1 : 0) : B(PartId.Armor, MaterialSlot.Wound, -2));
                Plot(c, mid - 1, t + 2, B(PartId.Armor, MaterialSlot.Void), PartId.Torso, PartId.Armor);
            }
            else if (r.FaceVisible && z.Has(ZombieWounds.ChestWound))
            {
                int x = mid + 1, y = t + 1;
                Plot(c, x, y, B(PartId.Armor, MaterialSlot.Void), PartId.Torso, PartId.Armor);
                Plot(c, x - 1, y, B(PartId.Armor, MaterialSlot.Wound), PartId.Torso, PartId.Armor);
                Plot(c, x + 1, y, B(PartId.Armor, MaterialSlot.Wound, -1), PartId.Torso, PartId.Armor);
                Plot(c, x, y + 1, B(PartId.Armor, MaterialSlot.Wound, -1), PartId.Torso, PartId.Armor);
                Plot(c, x, y + 2, B(PartId.Armor, MaterialSlot.Blood), PartId.Torso, PartId.Armor);
            }
            if (z.blood >= 40 && r.FaceVisible)
            {
                // Drool and blood from the mouth run down the front of the clothes.
                int x = faceOn ? r.TorsoMid0 : front - 1;
                if (faceOn) front = r.TorsoMid1;
                Plot(c, x, t, B(PartId.Armor, MaterialSlot.Blood), PartId.Torso, PartId.Armor);
                Plot(c, front, t, B(PartId.Armor, MaterialSlot.Blood, -1), PartId.Torso, PartId.Armor);
                Plot(c, x, t + 1, B(PartId.Armor, MaterialSlot.Blood, -1), PartId.Torso, PartId.Armor);
                if (z.blood >= 65)
                {
                    Plot(c, x - 1, t + 1, B(PartId.Armor, MaterialSlot.DriedBlood), PartId.Torso, PartId.Armor);
                    Plot(c, x, t + 2, B(PartId.Armor, MaterialSlot.DriedBlood), PartId.Torso, PartId.Armor);
                }
            }
            if (z.Has(ZombieWounds.NeckBite))
                Plot(c, r.HeadX0 + 2, t, B(PartId.Armor, MaterialSlot.Blood, -1), PartId.Torso, PartId.Armor);
        }

        // ---- Arms and legs -------------------------------------------------------------------------------------

        /// <summary>Bite (or bandage) on the near forearm, a bare-bone far forearm, bloody hands. Runs after the arm.</summary>
        public static void Arm(PartCanvas c, ForgeHandPose h, bool near, CharacterDefinition d)
        {
            var z = d.zombie;
            if (z == null || !z.Any || z.skeletal) return;
            var part = near ? PartId.NearArm : PartId.FarArm;
            c.SetFrameAlong(h.ShoulderX, h.ShoulderY, h.X, h.Y);
            if (near && z.Has(ZombieWounds.ArmBite))
            {
                At(h, 0.72, out int x, out int y);
                if (z.bandage)
                {
                    // A wrap round the forearm that sticks out past the sleeve, spotted with blood.
                    At(h, 0.55, out int x2, out int y2);
                    c.Plot(x, y, B(part, MaterialSlot.Bandage, 1));
                    c.Plot(x2, y2, B(part, MaterialSlot.Bandage));
                    c.Plot(x - 1, y, B(part, MaterialSlot.Bandage, -1));
                    c.Plot(x - 1, y2, B(part, MaterialSlot.Blood));
                }
                else
                {
                    c.Plot(x, y, B(part, MaterialSlot.Wound));
                    c.Plot(x - 1, y, B(part, MaterialSlot.Blood, -1));
                    if (z.blood >= 30) c.Plot(x - 1, y + 1, B(part, MaterialSlot.Blood));
                }
            }
            if (!near && z.Has(ExposedBone.Forearm))
            {
                // Bare radius down to a bony hand.
                for (int k = 55; k <= 100; k += 15)
                {
                    At(h, k / 100.0, out int x, out int y);
                    c.Plot(x, y, B(part, MaterialSlot.Bone, k == 100 ? -1 : 0));
                }
                c.Plot(h.X + h.Width, h.Y, B(part, MaterialSlot.Bone, -1));
            }
            else if (z.blood >= 55)
            {
                // Bloody hands.
                for (int i = 0; i < h.Width; i++)
                    if (((i + (near ? 0 : 1)) & 1) == 0)
                        c.Plot(h.X + i, h.Y, B(part, MaterialSlot.Blood, near ? 0 : -1));
            }
            c.ResetFrame();
        }

        /// <summary>An arm torn off above the elbow: a shredded sleeve, a bone end and a drip of blood.</summary>
        public static void Stump(PartCanvas c, ForgeHandPose h, bool near, CharacterDefinition d)
        {
            var part = near ? PartId.NearArm : PartId.FarArm;
            c.SetFrameAlong(h.ShoulderX, h.ShoulderY, h.X, h.Y);
            // Hang straight down from the shoulder whatever the pose: a stump cannot reach.
            int len = Math.Max(1, (h.Y - h.ShoulderY) * 35 / 100);
            var sleeve = new Brush(part, MaterialSlot.ClothPrimary);
            for (int i = 0; i < h.Width; i++)
                c.DrawLine(h.ShoulderX + i, h.ShoulderY, h.ShoulderX + i, h.ShoulderY + len, sleeve);
            c.Plot(h.ShoulderX, h.ShoulderY + len + 1, B(part, MaterialSlot.Wound));
            c.Plot(h.ShoulderX + (h.Width > 1 ? 1 : 0), h.ShoulderY + len + 1, B(part, MaterialSlot.Bone, 1));
            if (d.zombie.blood >= 25)
                c.Plot(h.ShoulderX, h.ShoulderY + len + 2, B(part, MaterialSlot.Blood, -1));
            c.ResetFrame();
        }

        /// <summary>Torn trouser leg over a wound on the near thigh.</summary>
        public static void Leg(PartCanvas c, CharacterRig r, ForgePose p, bool near, CharacterDefinition d)
        {
            var z = d.zombie;
            if (z == null || !near || z.skeletal || !z.Has(ZombieWounds.LegWound)) return;
            var part = PartId.NearLeg;
            int x0 = r.NearLegX0, dx = p.NearFootX, top = r.PelvisY + p.BodyY, bottom = r.Ground + p.NearFootY;
            c.SetFrameAlong(x0, top, x0 + dx, bottom);
            int y = (top + bottom) / 2;
            int x = x0 + (dx * (y - top)) / Math.Max(1, bottom - top);
            if (c.PartAt(x, y) == part) c.Plot(x, y, B(part, MaterialSlot.Wound));
            if (c.PartAt(x + 1, y) == part) c.Plot(x + 1, y, B(part, MaterialSlot.Void));
            if (z.blood >= 30 && c.PartAt(x, y + 1) == part) c.Plot(x, y + 1, B(part, MaterialSlot.Blood, -1));
            c.ResetFrame();
        }

        /// <summary>True when the hand on this side can wear a glove and hold gear (not a stump, not a bare-bone hand).</summary>
        public static bool HasHand(CharacterDefinition d, bool near)
        {
            var z = d.zombie;
            if (z == null) return true;
            return z.Arm(near) == ZombieArm.Whole && !(!near && z.Has(ExposedBone.Forearm));
        }

        // ---- Helpers -------------------------------------------------------------------------------------------

        /// <summary>The arm point at fraction <paramref name = "f"/> from shoulder to hand (straight line).</summary>
        internal static void At(ForgeHandPose h, double f, out int x, out int y)
        {
            x = (int)Math.Round(h.ShoulderX + (h.X - h.ShoulderX) * f, MidpointRounding.AwayFromZero);
            y = (int)Math.Round(h.ShoulderY + (h.Y - h.ShoulderY) * f, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Hair coming out in patches: seeded 2x2 cells of hair turn to scalp (inside the skull) or disappear. Beards thin
        /// out too, a little less.
        /// </summary>
        internal static void HairLoss(PartCanvas c, CharacterRig r, int seed, uint salt, int percent)
        {
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < c.Width; x++)
                {
                    var part = c.PartAt(x, y);
                    if (part != PartId.Hair && part != PartId.LongHair && part != PartId.Beard) continue;
                    uint h = UndeadSurfacePass.Hash((uint)seed ^ salt, (uint)((x / 2) * 7919 + (y / 2) * 104729));
                    if (h % 100 >= (part == PartId.Beard ? percent * 6 / 10 : percent)) continue;
                    bool insideSkull = x >= r.HeadX0 && x <= r.HeadX1 && y >= r.HeadY0 + 1 && y <= r.HeadY1;
                    if (insideSkull) c.Plot(x, y, new Brush(PartId.Head, MaterialSlot.Skin));
                    else c.Erase(x, y);
                }
        }

        internal static bool IsSkin(PartCanvas c, int x, int y)
        {
            var m = c.MaterialAt(x, y);
            return c.PartAt(x, y) == PartId.Head && m == MaterialSlot.Skin;
        }

        /// <summary>Head pixels that belong to the face (skin, beard, mouth details), not hair or ears.</summary>
        internal static bool IsFace(PartCanvas c, int x, int y)
        {
            var p = c.PartAt(x, y);
            return p == PartId.Head || p == PartId.Beard;
        }

        internal static void PlotOnFace(PartCanvas c, int x, int y, Brush b)
        {
            if (IsFace(c, x, y)) c.Plot(x, y, b);
        }

        internal static void ShadeSkin(PartCanvas c, int x, int y, int shade)
        {
            if (IsSkin(c, x, y)) c.SetShade(x, y, Math.Min(shade, c.ShadeAt(x, y)), true);
        }

        internal static void Plot(PartCanvas c, int x, int y, Brush b, params PartId[] over)
        {
            var p = c.PartAt(x, y);
            foreach (var o in over)
                if (p == o) { c.Plot(x, y, b); return; }
        }
    }
}

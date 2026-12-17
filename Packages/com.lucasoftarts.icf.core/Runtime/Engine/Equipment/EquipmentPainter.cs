// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// The held weapon and shield (registered in <see cref = "ForgeCatalog"/>) and the worn gear (drawn by the theme
    /// layers). Weapons and shields are drawn side-on and projected into the view here; worn gear is drawn per view by
    /// the layers. The Core's own weapon is the <see cref = "WeaponKind.Stick"/>.
    /// </summary>
    public static class EquipmentPainter
    {
        [ThreadStatic] private static MaterialSlot _handSlot;

        /// <summary>The material of a bare hand for the current render (skin, or a theme's gauntlet).</summary>
        public static MaterialSlot HandSlot { get => _handSlot == MaterialSlot.None ? MaterialSlot.Skin : _handSlot; set => _handSlot = value; }

        /// <summary>Barrel or blade length from the grip (0: no weapon).</summary>
        public static int WeaponLength(CharacterRig r, WeaponKind w) => w == WeaponKind.None ? 0 : ForgeCatalog.Weapon(w)?.Length ?? 0;

        public static void MuzzlePoint(CharacterRig r, ForgePose p, EquipmentParameters e, out int x, out int y)
        {
            var h = ForgeHandPose.Get(r, p, true);
            var art = e.WeaponArt;
            x = h.X + (h.Width - 1) / 2 + (art?.Length ?? 0);
            y = h.Y + (art?.MuzzleY ?? -2);
        }

        /// <param name = "craft">Construction level of the weapon (see <see cref = "GearCraft"/>).</param>
        /// <param name = "clock">Light intensity of the frame (energy blades, power cells).</param>
        public static void PaintWeapon(PartCanvas c, CharacterRig r, ForgePose p, EquipmentParameters e, bool paintHands = true, GearCraft craft = GearCraft.Licensed, GlowClock clock = default)
        {
            if (!r.Frontal && !r.BackShown || e.weapon == WeaponKind.None)
            {
                PaintWeaponSide(c, r, p, e, paintHands, craft, clock);
                return;
            }

            // The weapon is drawn side-on, pointing forward (+x) from the trigger hand. Front on and from behind forward
            // runs along the view: the length is foreshortened onto the screen column of the hand (see
            // ForgeHandPose.Forward), the weapon's height stays vertical and its thickness is 2 px. Seen from behind (and
            // in 3/4 back) the weapon is in front of the body, so it only shows where the body does not cover it.
            var art = new PartCanvas(c.Width, c.Height);
            PaintWeaponSide(art, r, p, e, false, craft, clock);
            var hand = ForgeHandPose.Get(r, p, true);
            int ax = hand.X + (hand.Width - 1) / 2;
            bool behind = r.BackShown;
            for (int x = 0; x < c.Width; x++) // the near end last, so it covers the far end
                for (int y = 0; y < c.Height; y++)
                {
                    if (art.IsEmpty(x, y)) continue;
                    // A long weapon pointed along the view (a spear lunge, a lowered standard) stops at the outline border
                    // instead of running off the canvas: the column just ends there, which reads the same end-on.
                    int ty = r.Frontal ? Math.Max(1 - p.RootY, Math.Min(c.Height - 2 - p.RootY, y + ForgeHandPose.Forward(r, x - ax))) : y; // the root shift comes later
                    for (int w = 0; w < (r.Frontal ? 2 : 1); w++)
                    {
                        int tx = r.Frontal ? hand.X + w : ax + ForgeHandPose.Across(r, x - ax); // 3/4 back: two thirds as long
                        if (tx < 0 || ty < 0 || tx >= c.Width || ty >= c.Height || behind && !c.IsEmpty(tx, ty)) continue;
                        c.CopyPixel(art, x, y, tx, ty);
                    }
                }
            if (paintHands && r.Frontal && e.IsFirearm && !e.IsShellWeapon)
                c.FillRect(hand.X, hand.Y, hand.X + hand.Width - 1, hand.Y, new Brush(PartId.NearArm, HandSlot));
        }

        /// <summary>
        /// Front on, from behind and in 3/4 back (shortened like the weapon, see ForgeHandPose.Across): shot effects (<paramref name = "side"/>, painted side-on along +x from the muzzle)
        /// turned to run along the view like the weapon. A flash or a bolt is round about the barrel, so its spread
        /// above and below the barrel becomes the spread to the sides; its length is foreshortened down (front) or up
        /// (back) the screen. From behind only where the body does not cover it.
        /// </summary>
        public static void ProjectShot(PixelImage side, PixelImage image, CharacterRig r, ForgePose p, EquipmentParameters e)
        {
            MuzzlePoint(r, p, e, out int mx, out int my);
            mx += p.RootX;
            my += p.RootY;
            var grip = ForgeHandPose.Get(r, p, true);
            int ox = grip.X + (grip.Width - 1) / 2 + p.RootX; // the barrel starts at the trigger hand
            for (int x = 0; x < side.Width; x++)
                for (int y = 0; y < side.Height; y++)
                {
                    var px = side.Get(x, y);
                    if (px.a == 0) continue;
                    bool square = r.Frontal;
                    int tx = square ? ox + (y - my) : ox + ForgeHandPose.Across(r, x - ox), ty = square ? my + ForgeHandPose.Forward(r, x - ox) : y;
                    if (tx < 0 || ty < 0 || tx >= image.Width || ty >= image.Height) continue;
                    if (r.BackShown && image.Get(tx, ty).a != 0) continue;
                    image.Set(tx, ty, px);
                }
        }

        private static void PaintWeaponSide(PartCanvas c, CharacterRig r, ForgePose p, EquipmentParameters e, bool paintHands, GearCraft craft, GlowClock clock)
        {
            e.WeaponArt?.Paint?.Invoke(c, r, p, e, paintHands, craft, clock);
        }

        /// <summary>
        /// The Core's weapon: a plain wooden stick held at the grip and swung with <see cref = "ForgePose.WeaponAngle"/>.
        /// Every animation that needs a prop (a tool, a gun, an instrument) shows the stick until a theme supplies one.
        /// </summary>
        public static void PaintStick(PartCanvas c, CharacterRig r, ForgePose p, EquipmentParameters e, bool paintHands, GearCraft craft, GlowClock clock)
        {
            var h = ForgeHandPose.Get(r, p, true);
            double angle = p.WeaponAngle * Math.PI / 180;
            double ux = Math.Sin(angle), uy = -Math.Cos(angle);
            const int length = 8;
            c.SetFrameAlong(h.X, h.Y, h.X + (int)Math.Round(ux * 10), h.Y + (int)Math.Round(uy * 10));
            var wood = new Brush(PartId.Weapon, MaterialSlot.WeaponWood);
            for (int i = -1; i <= length; i++)
            {
                int x = h.X + (int)Math.Round(ux * i), y = h.Y + (int)Math.Round(uy * i);
                // Darker near the hand and at the knot, a lighter tip.
                c.Plot(x, y, wood.WithShade(i == length ? 1 : i == length / 2 ? -1 : 0));
            }
            if (craft == GearCraft.JuryRigged)
                c.Plot(h.X + (int)Math.Round(ux * 2), h.Y + (int)Math.Round(uy * 2), new Brush(PartId.Weapon, MaterialSlot.Cord, 0, true));
            c.ResetFrame();
        }

        public static void PaintShield(PartCanvas c, CharacterRig r, ForgePose p, EquipmentParameters e, GearCraft craft = GearCraft.Licensed, GlowClock clock = default)
        {
            var art = e.shield == ShieldKind.None ? null : ForgeCatalog.Shield(e.shield);
            if (art?.Paint == null || (e.IsFirearm && !e.IsSidearm))
                return;
            if (r.View == ViewAngle.ThreeQuarterFront)
            {
                art.Paint(c, r, p, e, craft, clock);
                return;
            }

            // The shield's face points forward. The 3/4 front drawing sees it turned 45 degrees (narrowed to about two
            // thirds); front on it faces the camera, so it is drawn half as wide again about the hand, over the body.
            // From behind and in 3/4 back it is in front of the body: only where the body does not cover it.
            var side = new PartCanvas(c.Width, c.Height);
            art.Paint(side, r, p, e, craft, clock);
            var h = ForgeHandPose.Get(r, p, false);
            bool face = r.View == ViewAngle.Front;
            for (int y = 0; y < c.Height; y++)
                for (int tx = 0; tx < c.Width; tx++)
                {
                    int sx = face ? h.X + (int)Math.Floor((tx - h.X) / 1.5) : tx;
                    if (sx < 0 || sx >= c.Width || side.IsEmpty(sx, y) || !face && !c.IsEmpty(tx, y)) continue;
                    c.CopyPixel(side, sx, y, tx, y);
                }
        }

        // ---- Worn gear: the theme layers draw it --------------------------------------------------------------

        public static void PaintGlove(PartCanvas c, ForgeHandPose hand, bool near, CharacterDefinition d)
        {
            foreach (var layer in ForgeCatalog.Layers(d)) layer.Glove(c, hand, near, d);
        }

        public static void PaintBoot(PartCanvas c, int x, int y, int height, bool near, CharacterDefinition d)
        {
            foreach (var layer in ForgeCatalog.Layers(d)) layer.Boot(c, x, y, height, near, d);
        }

        public static void PaintSideLegGear(PartCanvas c, CharacterRig r, ForgePose p, bool near, CharacterDefinition d)
        {
            foreach (var layer in ForgeCatalog.Layers(d)) layer.LegGear(c, r, p, near, d);
        }

        public static void PaintArmGear(PartCanvas c, ForgeHandPose hand, bool near, bool running, CharacterDefinition d)
        {
            foreach (var layer in ForgeCatalog.Layers(d)) layer.ArmGear(c, hand, near, running, d);
        }

        public static void PaintCape(PartCanvas c, CharacterRig r, CharacterDefinition d, bool over = false, GlowClock clock = default)
        {
            foreach (var layer in ForgeCatalog.Layers(d)) layer.Cape(c, r, d, over, clock);
        }

        public static void PaintArmor(PartCanvas c, CharacterRig r, CharacterDefinition d)
        {
            foreach (var layer in ForgeCatalog.Layers(d)) layer.Armor(c, r, d);
        }

        /// <summary>Draws the headwear with the first layer that has one.</summary>
        public static void PaintHelmet(PartCanvas c, CharacterRig r, CharacterDefinition d, GlowClock clock)
        {
            foreach (var layer in ForgeCatalog.Layers(d))
                if (layer.Helmet(c, r, d, clock)) return;
        }

        /// <summary>True when a layer's headwear hides the whole head.</summary>
        public static bool IsClosedHelmet(CharacterDefinition d)
        {
            foreach (var layer in ForgeCatalog.Layers(d))
                if (layer.ClosedHelmet(d)) return true;
            return false;
        }
    }
}

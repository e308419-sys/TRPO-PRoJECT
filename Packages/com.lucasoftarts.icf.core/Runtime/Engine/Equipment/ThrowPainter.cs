// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// The Throw slot's grenade: a compact energy grenade (metal shell, a light band) taken from the belt, armed (the
    /// light comes on and blinks), thrown overhand at frame 5 and seen in flight at three points of its arc. The light
    /// is a glow material, so it is part of the emission mask. Shells throw a larger grenade.
    /// </summary>
    public static class ThrowPainter
    {
        /// <summary>Paints the grenade of a Throw frame (<see cref = "ForgePose.Grenade"/>): in the hand (1-2) or in flight (3-5).</summary>
        public static void PaintGrenade(PartCanvas c, CharacterRig r, ForgePose p, CharacterDefinition d, GlowClock clock)
        {
            if (p.Grenade <= 0) return;
            bool large = r.IsLarge;
            var metal = new Brush(PartId.Weapon, MaterialSlot.WeaponMetal);
            bool armed = p.Grenade >= 2;
            // Armed grenades blink: bright and dim on alternate frames.
            int lightShade = !armed ? -2 : (clock.Frame & 1) == 0 ? 2 : 1;
            var light = new Brush(PartId.Weapon, MaterialSlot.AccentGlow, lightShade, true);
            int x, y;
            if (p.Grenade <= 2)
            {
                var hand = ForgeHandPose.Get(r, p, true);
                x = hand.X + (hand.Width - 1) / 2;
                y = hand.Y - (large ? 2 : 1);
            }
            else
            {
                Flight(r, p.Grenade, out x, out y);
                x += p.BodyX;
            }
            c.SetFrame(x, y);
            int size = large ? 3 : 2;
            bool themed = false;
            foreach (var layer in ForgeCatalog.Layers(d))
                if (layer.Grenade(c, r, p, d, x, y)) { themed = true; break; }
            if (themed) { }
            else if (p.Grenade == 4)
            {
                // Tumbling on its side at the top of the arc.
                c.FillRect(x, y, x + size, y + size - 2, metal);
                c.Plot(x + size / 2, y, light);
            }
            else
            {
                c.FillRect(x, y, x + size - 1, y + size - 1, metal);
                c.Plot(x + size - 1, y, metal.WithShade(1));
                c.Plot(x, y + (size - 1) / 2, light);
                if (large) c.Plot(x + 1, y + 1, light);
            }
            c.ResetFrame();
            if (p.Grenade <= 2)
            {
                // The fingers close round the grenade.
                var hand = ForgeHandPose.Get(r, p, true);
                var material = ForgeLayers.Hand(d);
                c.FillRect(hand.X, hand.Y, hand.X + hand.Width - 1, hand.Y, new Brush(PartId.NearArm, material));
            }
        }

        /// <summary>Where a thrown grenade is at a flight stage (3 = just thrown, 4 = top of the arc, 5 = falling far out).</summary>
        public static void Flight(CharacterRig r, int stage, out int x, out int y)
        {
            int s = r.IsLarge ? 2 : 0;
            switch (stage)
            {
                case 3: x = r.TorsoX1 + 5 + s; y = r.HeadY0 - s / 2; break;
                case 4: x = r.TorsoX1 + 11 + s * 2; y = r.HeadY0 - 3 - s; break;
                default: x = r.TorsoX1 + 17 + s * 3; y = r.HeadY0 - 1 - s / 2; break;
            }
        }
    }
}

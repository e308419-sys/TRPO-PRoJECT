// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>Shared hand landmarks before global root/fall transforms (canvas pixels, y down).
    /// In the right-facing artwork, near is the right/weapon hand and far is the left/shield hand.</summary>
    public struct ForgeHandPose
    {
        public int ShoulderX, ShoulderY, X, Y, Width;
        public static ForgeHandPose Get(CharacterRig r, ForgePose p, bool near)
        {
            int x0 = near ? r.NearArmX0 : r.FarArmX0;
            int x1 = near ? r.NearArmX1 : r.FarArmX1;
            int y = r.ArmY0 + (near ? 0 : 1) + p.BodyY;
            int length = Math.Max(2, r.HandY - r.ArmY0 - (near ? 0 : 1));
            double angle = (near ? p.NearArmAngle : p.FarArmAngle) * Math.PI / 180;
            // The poses are made side-on: x is forward. In the 3/4 views forward is across the screen; front on it
            // points at the camera and from behind away from it, which the top-down camera shows as down / up the
            // screen foreshortened (see Forward). A hand reaching forward also comes in towards the middle of the chest
            // (both hands meet there on a gun): by the square of how far forward it reaches, so a walking swing stays
            // at the side.
            int forward = p.HandOffsets ? (near ? p.NearHandX : p.FarHandX) : Round(-Math.Sin(angle) * length) + (near ? p.AttackReach : 0);
            int drop = p.HandOffsets ? r.HandY + p.BodyY + (near ? p.NearHandY : p.FarHandY) : y + Round(Math.Cos(angle) * length);
            int inward = 0;
            if (r.Frontal && forward > 0)
            {
                double t = Math.Min(1.0, forward / (double)length);
                inward = Round((r.TorsoMid0 - (x1 - x0) / 2 - x0) * t * t);
            }
            return new ForgeHandPose
            {
                ShoulderX = x0 + p.BodyX,
                ShoulderY = y,
                Width = x1 - x0 + 1,
                // Prone frames: the renderer has placed the hands in final pixels.
                X = p.ScreenHands ? (near ? p.NearHandX : p.FarHandX) : x0 + p.BodyX + (r.Frontal ? inward : Across(r, forward)),
                Y = p.ScreenHands ? (near ? p.NearHandY : p.FarHandY) : drop + Forward(r, forward)
            };
        }

        /// <summary>
        /// Screen columns a point <paramref name = "forward"/> px in front of the body moves by: all of it in 3/4 front
        /// (the poses are drawn for it), two thirds in 3/4 back (forward also leads away from the camera there).
        /// </summary>
        public static int Across(CharacterRig r, int forward)
        {
            // Rounded, not truncated: the walk's 1 px arm swing and a short-legged 1 px stride would otherwise vanish.
            return r.View == ViewAngle.ThreeQuarterBack ? Round(forward * 2 / 3.0) : forward;
        }

        /// <summary>
        /// Screen rows a point <paramref name = "forward"/> px in front of the body moves by: none in the 3/4 views
        /// (forward is across the screen there), a third of it down the screen front on (towards the camera) and up it
        /// from behind (away): the camera looks down at the ground at a shallow angle.
        /// </summary>
        public static int Forward(CharacterRig r, int forward)
        {
            return r.View == ViewAngle.Front ? forward / 3 : r.View == ViewAngle.Back ? -forward / 3 : 0;
        }

        private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }
}

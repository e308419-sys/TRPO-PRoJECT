// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    // Stalk and Lunge from the Horror forge. (Its Float, Phase and Rise are the Core's; the Wild West Fan is the Core's Burst.)
    public static partial class ForgeAnimationInfo
    {
        private static readonly float[] StalkTimes = { .26f, .18f, .16f, .20f, .26f, .18f, .16f, .20f };
        private static readonly float[] LungeTimes = { .14f, .16f, .06f, .10f, .14f, .16f };

        internal static bool IsHorror(ForgeAnimation a) => a == ForgeAnimation.Stalk || a == ForgeAnimation.Lunge;

        private static int HorrorFrameCount(ForgeAnimation a) => a == ForgeAnimation.Stalk ? 8 : a == ForgeAnimation.Lunge ? 6 : 0;

        private static float[] HorrorTimes(ForgeAnimation a) => a == ForgeAnimation.Stalk ? StalkTimes : a == ForgeAnimation.Lunge ? LungeTimes : null;
    }

    public partial struct ForgePose
    {
        /// <summary>Stalk and Lunge, laid out side-on on the 3/4 front rig like the field slots. The weapon stays as posed.</summary>
        private static ForgePose HorrorPose(ForgeAnimation state, int f, CharacterDefinition d, CharacterRig view)
        {
            var frame = view?.Frame ?? ForgeLayers.Frame(d);
            var r = view != null && view.View == ViewAngle.ThreeQuarterFront ? view
                : new CharacterRig(d.anatomy, view?.CanvasWidth ?? 144, view?.CanvasHeight ?? 112, 17, frame);
            var p = new ForgePose { HandOffsets = true, WeaponAngle = 80, Posed = true };
            int legs = r.LegLength;
            if (state == ForgeAnimation.Stalk)
            {
                // Long, slow steps with a held contact pose; the body leans in and the weapon hangs low in front.
                int stride = legs >= 3 ? 2 : 1;
                int[] near = { stride, stride, 1, 0, -stride, -stride, -1, 0 };
                p.NearFootX = near[f];
                p.FarFootX = -near[f];
                if (f == 3) p.FarFootY = -1;
                if (f == 7) p.NearFootY = -1;
                p.BodyY = f == 0 || f == 4 ? Math.Min(1, legs) : 0;
                p.HeadX = 1;
                p.BodyX = f == 1 || f == 2 || f == 5 || f == 6 ? 1 : 0;
                p.NearHandX = 2;
                p.NearHandY = 1;
                p.FarHandX = f < 4 ? -1 : 1;
                p.WeaponAngle = 118;
                return p;
            }

            // Lunge: crouch back, spring forward with both hands out (strikes at frame 3), recover.
            int[] root = { 0, -1, 2, 4, 3, 1 }, rootY = { 0, 0, -2, -1, 0, 0 }, bodyY = { 1, 1, 0, 0, 1, 0 };
            int[] handX = { -2, -3, r.TorsoX1 - r.NearArmX0 + 2, r.TorsoX1 - r.NearArmX0 + 4, r.TorsoX1 - r.NearArmX0 + 1, 1 };
            int[] handY = { 0, 0, r.TorsoY0 - 2 - r.HandY, r.TorsoY0 + 2 - r.HandY, r.TorsoY0 + 3 - r.HandY, 0 };
            float[] weapon = { 100, 110, 10, 140, 130, 90 };
            p.RootX = root[f];
            p.RootY = rootY[f];
            p.BodyY = bodyY[f];
            p.BodyX = f >= 2 && f <= 4 ? 1 : f <= 1 ? -1 : 0;
            p.HeadX = f >= 2 && f <= 4 ? 1 : 0;
            p.NearHandX = handX[f];
            p.NearHandY = handY[f];
            p.FarHandX = f >= 2 && f <= 4 ? handX[f] - 1 + r.NearArmX0 - r.FarArmX0 : -2;
            p.FarHandY = f >= 2 && f <= 4 ? handY[f] + 1 : 0;
            p.WeaponAngle = weapon[f];
            p.NearFootX = f >= 2 && f <= 3 ? -1 : f == 4 ? 1 : 0;
            p.FarFootX = f >= 2 && f <= 3 ? -2 : f == 4 ? -1 : 0;
            p.NearFootY = p.FarFootY = f == 2 || f == 3 ? -1 : 0;
            p.MouthOpen = f >= 2 && f <= 3;
            return p;
        }
    }
}

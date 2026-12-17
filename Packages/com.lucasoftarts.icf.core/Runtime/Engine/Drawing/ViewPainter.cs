// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Direction helpers for the six views (S, SE, NE, N, NW, SW) and the one-sided-gear filter. Every view is drawn
    /// natively by the painters; nothing is reprojected.
    /// </summary>
    public static class ViewPainter
    {
        public const double SourceYaw = 45;

        public static double Yaw(ViewAngle view) => view switch
        {
            ViewAngle.Front => 0,
            ViewAngle.ThreeQuarterBack => 135,
            ViewAngle.Back => 180,
            _ => SourceYaw,
        };

        /// <summary>The six directions clockwise from the front, as compass points (screen up = north).</summary>
        public static readonly string[] DirectionNames = { "S", "SE", "NE", "N", "NW", "SW" };

        /// <summary>View angle and facing of direction <paramref name = "index"/> in <see cref = "DirectionNames"/>.</summary>
        public static void Direction(int index, out ViewAngle view, out LucasoftArts.InfiniteCharacterForge.Facing facing)
        {
            view = index == 0 ? ViewAngle.Front : index == 3 ? ViewAngle.Back : index == 2 || index == 4 ? ViewAngle.ThreeQuarterBack : ViewAngle.ThreeQuarterFront;
            facing = index >= 4 ?  Facing.Left :  Facing.Right;
        }

        /// <summary>Index in <see cref = "DirectionNames"/> of a view angle and facing (front and back ignore facing).</summary>
        public static int DirectionIndex(ViewAngle view,  Facing facing)
        {
            for (int i = 0; i < DirectionNames.Length; i++)
            {
                Direction(i, out var v, out var f);
                if (v == view && (f == facing || v == ViewAngle.Front || v == ViewAngle.Back))
                    return i;
            }
            return 1;
        }

        // Face features painted on one side only.
        private const FaceFeature OneSidedFeatures = FaceFeature.Eyepatch | FaceFeature.Scar | FaceFeature.Earring | FaceFeature.Stitches | FaceFeature.Tattoo;

        /// <summary>
        /// The character without anything drawn on one side only (headset, eyepatch, scars, earring, side armour), shown
        /// from the source angle. Where it differs from the full render, the pixel is one-sided and must not be mirrored.
        /// </summary>
        public static CharacterDefinition WithoutOneSidedGear(CharacterDefinition d)
        {
            var bare = d.Clone();
            bare.view = ViewAngle.ThreeQuarterFront;
            bare.appearance.features &= ~OneSidedFeatures;
            bare.equipment.rightGear = new SideGear();
            bare.equipment.leftGear = new SideGear();
            return bare;
        }
    }
}

// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Alien face features (<see cref = "FaceFeature.Antennae"/> and the rest of the Space Empire flags). Like every
    /// face feature they are independent flags: any race can carry them, and the alien race presets choose them
    /// with weighted chances. Crown features use the hair part and chin features the beard part, so closed helmets
    /// remove them and a dome helmet shows them. Each view draws them natively: the front and back views are
    /// symmetric, the face features only show where the face does.
    /// </summary>
    public static class AlienPainter
    {
        public static void Paint(PartCanvas c, CharacterRig r, CharacterDefinition d)
        {
            var look = d.appearance;
            const FaceFeature alien = FaceFeature.Antennae | FaceFeature.Mandibles | FaceFeature.Tentacles | FaceFeature.Shards | FaceFeature.Whiskers | FaceFeature.Frill;
            if ((look.features & alien) == 0) return;
            var marking = new Brush(PartId.Hair, MaterialSlot.Marking);
            int top = r.HeadY0, front = r.HeadX1, back = r.HeadX0;
            bool frontal = r.Frontal, faceOn = r.View == ViewAngle.Front, qback = r.View == ViewAngle.ThreeQuarterBack;
            if (look.Has(FaceFeature.Frill))
            {
                // Plates down the back of the skull with spikes every other row; flaring out on both sides head-on.
                for (int y = top + 1; y <= r.EyeY + 1; y++)
                {
                    bool spike = ((y - top) & 1) == 1;
                    c.PlotOver(back - 1, y, PartId.None, marking);
                    if (spike) c.PlotOver(back - 2, y, PartId.None, marking.WithShade(-1));
                    if (!frontal) continue;
                    c.PlotOver(front + 1, y, PartId.None, marking);
                    if (spike) c.PlotOver(front + 2, y, PartId.None, marking.WithShade(-1));
                    if (r.View == ViewAngle.Back) c.Plot(r.HeadMid0, y, marking.WithShade(spike ? 1 : 0));
                }
                c.PlotOver(back, top, PartId.None, marking.WithShade(1));
                if (frontal) c.PlotOver(front, top, PartId.None, marking.WithShade(1));
            }
            if (look.Has(FaceFeature.Shards))
            {
                var crystal = new Brush(PartId.Hair, MaterialSlot.Marking, 2, true);
                int[] xs = frontal ? new[] { back + 2, r.HeadMid0, front - 2 } : new[] { back + 2, r.AnchorX, front - 2 };
                int[] heights = { 2, 3, 2 };
                for (int i = 0; i < xs.Length; i++)
                    for (int k = 1; k <= heights[i]; k++)
                    {
                        // Tips lean forward in profile, outward head-on.
                        int lean = k != heights[i] ? 0 : frontal ? (i == 0 ? -1 : i == 2 ? 1 : 0) : 1;
                        c.PlotOver(xs[i] + lean, top - k, PartId.None, k == 1 ? crystal.WithShade(0) : crystal.WithShade(k == heights[i] ? 2 : 1));
                    }
            }
            if (look.Has(FaceFeature.Antennae))
            {
                if (frontal)
                {
                    // Two equal feelers bending outward, bulbs at the tips.
                    foreach (var (x, dir) in new[] { (back + 2, -1), (front - 2, 1) })
                    {
                        for (int k = 1; k <= 3; k++)
                            c.PlotOver(x + (k == 3 ? dir : 0), top - k, PartId.None, marking);
                        c.PlotOver(x + dir, top - 4, PartId.None, marking.WithShade(1));
                        c.PlotOver(x + 2 * dir, top - 4, PartId.None, marking.WithShade(1));
                    }
                }
                else
                {
                    // Two feelers sweeping forward, the far one shorter, each with a bulb tip.
                    var feelers = qback ? new[] { (r.HeadMid0 - 1, 2), (front - 2, 3) } : new[] { (r.NearEyeX, 3), (r.FarEyeX - 1, 2) };
                    foreach (var (x, h) in feelers)
                    {
                        for (int k = 1; k <= h; k++)
                            c.PlotOver(x + (k == h ? 1 : 0), top - k, PartId.None, marking);
                        c.PlotOver(x + 2, top - h - 1, PartId.None, marking.WithShade(1));
                        c.PlotOver(x + 1, top - h - 1, PartId.None, marking.WithShade(1));
                    }
                }
            }
            if (r.View == ViewAngle.Back) return;
            if (look.Has(FaceFeature.Mandibles))
            {
                // Jutting past the jaw: one side in profile, both sides head-on.
                var bone = new Brush(PartId.Beard, MaterialSlot.Bone);
                foreach (int dir in faceOn ? new[] { -1, 1 } : new[] { 1 })
                {
                    int edge = dir > 0 ? front : back;
                    c.PlotOver(edge + dir, r.MouthY, PartId.None, bone);
                    c.PlotOver(edge + dir, r.MouthY + 1, PartId.None, bone.WithShade(-1));
                    c.PlotOver(edge, r.HeadY1 + 1, PartId.None, bone);
                    c.PlotOver(edge + dir, r.HeadY1 + 1, PartId.None, bone.WithShade(1));
                }
            }
            if (look.Has(FaceFeature.Tentacles) && r.FaceVisible)
            {
                var flesh = new Brush(PartId.Beard, MaterialSlot.Skin, -1, true);
                var tip = new Brush(PartId.Beard, MaterialSlot.Marking, 0, true);
                int[] xs = faceOn ? new[] { r.HeadMid0 - 2, r.HeadMid0, r.HeadMid1 + 2 } : new[] { r.FarEyeX - 4, r.FarEyeX - 2, r.FarEyeX };
                for (int i = 0; i < xs.Length; i++)
                {
                    int length = i == 1 ? 3 : 2;
                    for (int k = 1; k <= length; k++)
                        c.PlotOver(xs[i] + (k == length && i != 1 ? (i == 0 ? -1 : 1) : 0), r.HeadY1 + k, PartId.None, k == length ? tip : flesh);
                }
            }
            if (look.Has(FaceFeature.Whiskers))
            {
                var whisker = new Brush(PartId.Detail, MaterialSlot.Tooth, 1, true);
                int y = r.MouthY;
                foreach (int dir in faceOn ? new[] { -1, 1 } : new[] { 1 })
                {
                    int edge = dir > 0 ? front : back;
                    c.PlotOver(edge + dir, y - 1, PartId.None, whisker);
                    c.PlotOver(edge + 2 * dir, y - 2, PartId.None, whisker);
                    c.PlotOver(edge + dir, y + 1, PartId.None, whisker);
                }
                // Dark nose pad on the muzzle.
                var pad = new Brush(PartId.Head, MaterialSlot.Marking, -2, true);
                if (faceOn)
                {
                    for (int x = r.HeadMid0; x <= r.HeadMid1; x++)
                        if (c.PartAt(x, y - 1) == PartId.Head) c.Plot(x, y - 1, pad);
                }
                else if (r.FaceVisible && c.PartAt(front, y - 1) == PartId.Head) c.Plot(front, y - 1, pad);
            }
        }
    }
}

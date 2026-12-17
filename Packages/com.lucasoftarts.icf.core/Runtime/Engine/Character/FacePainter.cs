// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Facial features, placed from the rig's face landmarks so they follow any head size:
    ///   near eye (2 px wide) at NearEyeX, far eye (1 px) on the face's front edge at FarEyeX, eye rows EyeY..EyeY+1,
    ///   lower-lid row EyeY+2, mouth row MouthY, chin = last head row.
    /// Everything here runs after the shading pass, so the tones are exactly the ones chosen below.
    /// Details are only painted onto plain skin, so hair, beards and ears always stay on top.
    /// </summary>
    public static class FacePainter
    {
        // ---- Silhouette parts (painted before lighting) -------------------------------------------------------
        /// <summary>Noses that stick out of the face. Flat noses are painted later as shading.</summary>
        public static void PaintNoseShape(PartCanvas canvas, CharacterRig rig, NoseStyle style)
        {
            int x = rig.HeadX1 + 1, y = rig.EyeY + 2;
            var skin = new Brush(PartId.Head, MaterialSlot.Skin, 0, true);
            switch (style)
            {
                case NoseStyle.Pointed:
                    canvas.Plot(x, y, skin);
                    canvas.Plot(x + 1, y, skin);
                    canvas.Plot(x, y + 1, skin.WithShade(-1));
                    break;
                case NoseStyle.Hooked:
                    canvas.Plot(x, y - 1, skin);
                    canvas.Plot(x, y, skin);
                    canvas.Plot(x + 1, y, skin);
                    canvas.Plot(x + 1, y + 1, skin.WithShade(-1));
                    break;
                case NoseStyle.Bulb:
                    var bulb = new Brush(PartId.Head, MaterialSlot.Blush, 0, true);
                    canvas.Plot(x, y, bulb);
                    canvas.Plot(x, y + 1, bulb.WithShade(-1));
                    break;
            }
        }

        /// <summary>The heavy jaw of <see cref = "HeadShape.Jaw"/>: the mouth and chin rows stick out at the front.</summary>
        public static void PaintJaw(PartCanvas canvas, CharacterRig rig)
        {
            var skin = new Brush(PartId.Head, MaterialSlot.Skin);
            for (int y = Math.Max(rig.HeadY0, rig.MouthY); y <= rig.HeadY1; y++)
                canvas.Plot(rig.HeadX1 + 1, y, skin);
        }

        // ---- Details (painted after lighting) ---------------------------------------------------------------------
        /// <summary>
        /// Columns of the face in the current view. 3/4 front: the near eye is 2 px (L0..L1), the far eye 1 px on the
        /// face's front edge (R0 = R1), the nose root and mouth just behind it. Front: two equal eyes, nose and mouth on
        /// the middle column(s). F0..F1 is the skin of the face (3/4 front: the back column belongs to the cheek line).
        /// </summary>
        private struct Face
        {
            public int L0, L1, R0, R1, F0, F1, N0, N1, M0, M1;
            public bool Square;
            public static Face Of(CharacterRig rig)
            {
                var f = new Face
                {
                    L0 = rig.NearEyeX,
                    L1 = rig.NearEyeX + rig.NearEyeWidth - 1,
                    R0 = rig.FarEyeX,
                    R1 = rig.FarEyeX + rig.FarEyeWidth - 1,
                    Square = rig.View == ViewAngle.Front
                };
                if (f.Square)
                {
                    f.F0 = rig.HeadX0;
                    f.F1 = rig.HeadX1;
                    f.N0 = f.M0 = (f.L1 + f.R0) / 2;
                    f.N1 = f.M1 = (f.L1 + f.R0 + 1) / 2;
                }
                else
                {
                    f.F0 = rig.HeadX0 + 1;
                    f.F1 = rig.HeadX1;
                    f.N0 = f.N1 = f.R0 - 1;
                    f.M0 = f.R0 - 2;
                    f.M1 = f.R0 - 1;
                }

                return f;
            }

            public System.Collections.Generic.IEnumerable<int> EyeColumns()
            {
                for (int x = L0; x <= L1; x++)
                    yield return x;
                for (int x = R0; x <= R1; x++)
                    yield return x;
            }
        }

        public static void Paint(PartCanvas canvas, CharacterRig rig, CharacterDefinition definition, StyleProfile style, EarPair ears, bool closedEyes = false)
        {
            AppearanceParameters look = definition.appearance;
            if (!rig.FaceVisible)
            {
                // Seen from behind: only an earring on a visible ear.
                if (look.Has(FaceFeature.Earring))
                    PaintEarring(canvas, rig, ears);
                return;
            }

            var f = Face.Of(rig);
            int ey = rig.EyeY;
            int browY = look.eyeStyle == EyeStyle.Big ? ey - 2 : ey - 1;
            if (look.Has(FaceFeature.HeavyBrow))
                for (int x = f.F0; x <= (f.Square ? f.F1 - 1 : f.F1); x++)
                    if (IsSkin(canvas, x, browY))
                        canvas.SetShade(x, browY, -1, true);
            if (look.eyebrows)
            {
                var brow = new Brush(PartId.Head, MaterialSlot.Beard, -1, true);
                // 3/4: the near brow reaches one pixel behind the eye, the far one over the nose root.
                for (int x = f.Square ? f.L0 : f.L0 - 1; x <= f.L1; x++)
                    PaintOnSkin(canvas, x, browY, brow);
                for (int x = f.Square ? f.R0 : f.R0 - 1; x <= f.R1; x++)
                    PaintOnSkin(canvas, x, browY, brow);
            }

            PaintEyes(canvas, f, ey, look.eyeStyle, style, closedEyes);
            if (look.mouth)
            {
                var mouth = new Brush(PartId.Head, MaterialSlot.Skin, -2, true);
                for (int x = f.M0; x <= f.M1; x++)
                    PaintOnSkin(canvas, x, rig.MouthY, mouth);
            }

            PaintNoseDetail(canvas, f, rig.EyeY + 2, look.noseStyle);
            if (look.features != FaceFeature.None)
                PaintFeatures(canvas, rig, f, definition, ears);
        }

        private static void PaintEyes(PartCanvas canvas, Face f, int ey, EyeStyle eyeStyle, StyleProfile style, bool closedEyes)
        {
            if (closedEyes && eyeStyle != EyeStyle.Hollow)
            {
                var lid = new Brush(PartId.Head, MaterialSlot.Skin, -2, true);
                foreach (int x in f.EyeColumns())
                    PaintOnSkin(canvas, x, ey + 1, lid);
                return;
            }

            var eye = new Brush(PartId.Head, MaterialSlot.Eye, 0, true);
            int lidShade = eyeStyle == EyeStyle.Glowing ? -2 : -1;
            if (style.underEyeShadow || eyeStyle == EyeStyle.Glowing)
            {
                int y = ey + 2;
                foreach (int x in f.EyeColumns())
                    if (IsSkin(canvas, x, y))
                        canvas.SetShade(x, y, Math.Min(lidShade, canvas.ShadeAt(x, y)), true);
            }

            void Both(int top, int bottom, Brush b)
            {
                canvas.FillRect(f.L0, top, f.L1, bottom, b);
                canvas.FillRect(f.R0, top, f.R1, bottom, b);
            }

            switch (eyeStyle)
            {
                case EyeStyle.Narrow:
                    foreach (int x in f.EyeColumns())
                        if (IsSkin(canvas, x, ey))
                            canvas.SetShade(x, ey, -1, true); // heavy upper lids
                    Both(ey + 1, ey + 1, eye);
                    break;
                case EyeStyle.Big:
                    Both(ey - 1, ey + 1, eye);
                    canvas.Plot(f.L0, ey - 1, new Brush(PartId.Head, MaterialSlot.Tooth, 1, true)); // catch light
                    if (f.Square)
                        canvas.Plot(f.R0, ey - 1, new Brush(PartId.Head, MaterialSlot.Tooth, 1, true));
                    break;
                case EyeStyle.Glowing:
                    foreach (int x in f.EyeColumns())
                        if (IsSkin(canvas, x, ey - 1))
                            canvas.SetShade(x, ey - 1, -1, true); // sunken sockets
                    Both(ey, ey + 1, eye.WithShade(2));
                    canvas.Plot(f.L0, ey + 1, eye.WithShade(1));
                    if (f.Square)
                        canvas.Plot(f.R1, ey + 1, eye.WithShade(1));
                    break;
                case EyeStyle.Almond:
                    // Large glossy almond eyes slanting up at the outer corner, one catch light.
                    Both(ey - 1, ey + 1, eye.WithShade(-1));
                    canvas.Plot(f.L0 - 1, ey - 1, eye.WithShade(-1));
                    if (f.Square)
                        canvas.Plot(f.R1 + 1, ey - 1, eye.WithShade(-1));
                    canvas.Plot(f.L1, ey + 1, eye.WithShade(-2));
                    if (f.Square)
                        canvas.Plot(f.R0, ey + 1, eye.WithShade(-2));
                    canvas.Plot(f.L0, ey - 1, new Brush(PartId.Head, MaterialSlot.Tooth, 2, true));
                    if (f.Square)
                        canvas.Plot(f.R0, ey - 1, new Brush(PartId.Head, MaterialSlot.Tooth, 2, true));
                    break;
                case EyeStyle.Compound:
                    // Faceted: a checker of light and dark facets.
                    for (int y = ey - 1; y <= ey + 1; y++)
                    {
                        for (int x = f.L0; x <= f.L1; x++)
                            canvas.Plot(x, y, eye.WithShade(((x + y) & 1) == 0 ? 1 : -1));
                        if (y >= ey || f.Square)
                            for (int x = f.R0; x <= f.R1; x++)
                                canvas.Plot(x, y, eye.WithShade(((x + y) & 1) == 0 ? 1 : -1));
                    }

                    break;
                case EyeStyle.Hollow:
                    var socket = new Brush(PartId.Head, MaterialSlot.Void, 0, true);
                    Both(ey, ey + 1, socket);
                    canvas.Plot(f.L1, ey, eye.WithShade(2)); // glowing pupil
                    if (f.Square)
                        canvas.Plot(f.R1, ey, eye.WithShade(2));
                    break;
                default:
                    Both(ey, ey + 1, eye);
                    break;
            }
        }

        private static void PaintNoseDetail(PartCanvas canvas, Face f, int y, NoseStyle style)
        {
            switch (style)
            {
                case NoseStyle.Button:
                    for (int x = f.N0; x <= f.N1; x++)
                        ShadeSkin(canvas, x, y, -1);
                    break;
                case NoseStyle.Flat:
                    // 3/4: the nose root and one more pixel back; front: the root and a nostril each side.
                    for (int x = f.Square ? f.N0 - 1 : f.N0 - 1; x <= (f.Square ? f.N1 + 1 : f.N1); x++)
                        ShadeSkin(canvas, x, y, -1);
                    break;
                case NoseStyle.Hole:
                    for (int x = f.N0; x <= f.N1; x++)
                        PaintOnSkin(canvas, x, y, new Brush(PartId.Head, MaterialSlot.Void, 0, true));
                    break;
                case NoseStyle.Bulb:
                    if (f.Square)
                    {
                        // Front on, the bulb sits on the face instead of sticking out of it.
                        for (int x = f.N0; x <= f.N1; x++)
                        {
                            PaintOnSkin(canvas, x, y, new Brush(PartId.Head, MaterialSlot.Blush, 0, true));
                            ShadeSkin(canvas, x, y + 1, -1);
                        }

                        break;
                    }

                    ShadeSkin(canvas, f.N0, y, -1);
                    break;
                case NoseStyle.Pointed:
                case NoseStyle.Hooked:
                    for (int x = f.N0; x <= f.N1; x++)
                        ShadeSkin(canvas, x, y, -1); // the nose's root between the eyes (front: its shadow)
                    break;
            }
        }

        private static void PaintFeatures(PartCanvas canvas, CharacterRig rig, Face f, CharacterDefinition definition, EarPair ears)
        {
            AppearanceParameters look = definition.appearance;
            int ey = rig.EyeY;
            int lid = ey + 2, my = rig.MouthY;
            var marking = new Brush(PartId.Head, MaterialSlot.Marking, 0, true);
            var blush = new Brush(PartId.Head, MaterialSlot.Blush, 0, true);
            var voidBrush = new Brush(PartId.Head, MaterialSlot.Void, 0, true);
            var tooth = new Brush(PartId.Head, MaterialSlot.Tooth, 0, true);
            int seed = definition.variationSeed;
            if (look.Has(FaceFeature.WarPaint))
            {
                int pattern = ForgeRandom.ForFeature(seed, "warpaint").Range(0, 2);
                if (pattern == 0)
                {
                    // Mask band through the eyes.
                    for (int y = ey; y <= ey + 1; y++)
                        for (int x = f.F0; x <= f.F1; x++)
                            PaintOnSkin(canvas, x, y, marking);
                }
                else if (pattern == 1)
                {
                    // Stripes running down from the eyes.
                    foreach (int x in new[] { f.L0, f.R1 })
                        for (int y = lid; y <= lid + 1; y++)
                            PaintOnSkin(canvas, x, y, marking);
                }
                else
                {
                    // Bars across the cheeks.
                    for (int x = f.F0; x <= f.L1; x++)
                        PaintOnSkin(canvas, x, lid + 1, marking);
                    for (int x = f.Square ? f.R0 : f.R0 - 1; x <= (f.Square ? f.F1 : f.R1); x++)
                        PaintOnSkin(canvas, x, lid + 1, marking);
                }
            }

            if (look.Has(FaceFeature.Tattoo))
            {
                PaintOnSkin(canvas, f.L0, lid + 1, marking);
                PaintOnSkin(canvas, f.L0 - 1, lid + 2, marking);
                PaintOnSkin(canvas, f.R1, lid + 1, marking);
            }

            if (look.Has(FaceFeature.Freckles))
            {
                var rng = ForgeRandom.ForFeature(seed, "freckles");
                int[,] spots = f.Square
                    ? new[,] { { f.L0 - 1, lid }, { f.L0, lid + 1 }, { f.R1 + 1, lid }, { f.R1, lid + 1 }, { f.L1 + 1, lid + 1 } }
                    : new[,] { { f.L0 - 1, lid }, { f.L0, lid + 1 }, { f.L1 + 2, lid }, { f.R0 - 1, lid + 1 }, { f.L1 + 1, lid + 1 } };
                for (int i = 0; i < spots.GetLength(0); i++)
                    if (rng.Chance(70))
                        ShadeSkin(canvas, spots[i, 0], spots[i, 1], -2);
            }

            if (look.Has(FaceFeature.Blush))
                foreach (int x in f.EyeColumns())
                    PaintOnSkin(canvas, x, lid + 1, blush);
            if (look.Has(FaceFeature.Spots))
            {
                var rng = ForgeRandom.ForFeature(seed, "spots");
                int[,] spots =
                {
                    { f.F0, ey - 1 }, { f.L1 + 1, ey - 2 }, { f.F0, lid + 1 }, { f.R0 - 1, ey - 1 }, { f.F0 + 1, ey - 3 }, { f.L0 - 1, lid }
                };
                int painted = 0;
                for (int i = 0; i < spots.GetLength(0) && painted < 3; i++)
                    if (rng.Chance(60) && IsSkin(canvas, spots[i, 0], spots[i, 1]))
                    {
                        canvas.Plot(spots[i, 0], spots[i, 1], marking);
                        painted++;
                    }
            }

            if (look.Has(FaceFeature.Warts))
            {
                var rng = ForgeRandom.ForFeature(seed, "warts");
                int[,] spots =
                {
                    { f.R0 - 1, lid + 1 }, { f.F0, ey }, { f.L1 + 1, ey - 1 }, { f.L0 - 1, lid + 1 }
                };
                int count = 0;
                for (int i = 0; i < spots.GetLength(0) && count < 2; i++)
                {
                    int x = spots[i, 0], y = spots[i, 1];
                    if (!rng.Chance(55) || !IsSkin(canvas, x, y))
                        continue;
                    canvas.SetShade(x, y, 1, true);
                    if (IsSkin(canvas, x, y + 1))
                        canvas.SetShade(x, y + 1, -2, true);
                    count++;
                }
            }

            if (look.Has(FaceFeature.Gills))
            {
                // Slits on the side of the neck: the near side in 3/4, both sides front on.
                for (int x = f.F0; x <= f.F0 + 1; x++)
                {
                    ShadeSkin(canvas, x, lid, -2);
                    ShadeSkin(canvas, x, lid + 2, -2);
                    if (f.Square)
                    {
                        ShadeSkin(canvas, f.F0 + f.F1 - x, lid, -2);
                        ShadeSkin(canvas, f.F0 + f.F1 - x, lid + 2, -2);
                    }
                }
            }

            if (look.Has(FaceFeature.Stitches))
            {
                // Vertical seam just outside the near (right) eye, with cross stitches above and below the eye.
                int sx = f.L0 - 1;
                for (int y = ey - 2; y <= lid + 1; y++)
                    PaintOnSkin(canvas, sx, y, voidBrush);
                foreach (int y in new[] { ey - 1, lid + 1 })
                {
                    ShadeSkin(canvas, sx - 1, y, -2);
                    ShadeSkin(canvas, sx + 1, y, -2);
                }
            }

            if (look.Has(FaceFeature.Scar))
            {
                // Through the near (right) eye: visible above and below it.
                for (int y = ey - 2; y <= lid + 1; y++)
                    if (IsSkin(canvas, f.L0, y))
                        canvas.Plot(f.L0, y, blush.WithShade(-1));
            }

            if (look.Has(FaceFeature.Tusks))
            {
                for (int x = f.M0; x <= f.M1; x++)
                    ShadeSkin(canvas, x, my, -2);
                if (f.Square)
                {
                    // A tusk at each corner of the mouth, rising over the lip.
                    foreach (int x in new[] { f.M0 - 1, f.M1 + 1 })
                    {
                        PaintOnSkin(canvas, x, my, tooth);
                        if (definition.anatomy.headShape == HeadShape.Jaw)
                            PaintOnSkin(canvas, x, my - 1, tooth);
                    }
                }
                else
                {
                    PaintOnSkin(canvas, f.M0 - 1, my, tooth);
                    if (definition.anatomy.headShape == HeadShape.Jaw)
                    {
                        // Tusk rising from the underbite, outside the face.
                        if (canvas.IsEmpty(rig.HeadX1 + 1, my - 1))
                            canvas.Plot(rig.HeadX1 + 1, my - 1, tooth);
                        else
                            PaintOnSkin(canvas, f.R1, my, tooth);
                    }
                    else
                    {
                        PaintOnSkin(canvas, f.R1, my, tooth);
                    }
                }
            }

            if (look.Has(FaceFeature.Fangs))
            {
                for (int x = f.M0; x <= f.M1; x++)
                    ShadeSkin(canvas, x, my, -2);
                if (f.Square)
                {
                    PaintOnSkin(canvas, f.M0, my + 1, tooth);
                    PaintOnSkin(canvas, f.M1, my + 1, tooth);
                }
                else
                    PaintOnSkin(canvas, f.M1, my + 1, tooth);
            }

            if (look.Has(FaceFeature.Grin))
            {
                int g0 = f.Square ? f.L0 : f.L0 - 1;
                for (int x = g0; x <= f.R1; x++)
                    PaintOnSkin(canvas, x, my, ((x - f.L0) & 1) == 0 ? voidBrush : tooth);
            }

            if (look.Has(FaceFeature.Eyepatch))
            {
                // Over the near (right) eye: in 3/4 the patch reaches one pixel towards the nose.
                for (int y = ey; y <= ey + 2; y++)
                    for (int x = f.L0; x <= f.L1 + 1; x++)
                        canvas.Plot(x, y, voidBrush);
                // Strap: back to the ear and up over the brow.
                for (int x = rig.HeadX0; x < f.L0; x++)
                    PaintOnSkinOrHair(canvas, x, ey + 1, voidBrush);
                for (int i = 1; i <= 6; i++)
                    PaintOnSkinOrHair(canvas, f.L1 + 1 + (i + 1) / 2, ey - i, voidBrush);
            }

            if (look.Has(FaceFeature.Earring))
                PaintEarring(canvas, rig, ears);
        }

        private static void PaintEarring(PartCanvas canvas, CharacterRig rig, EarPair ears)
        {
            int x = rig.HeadX0 + ears.LobeColumn, y = rig.HeadY0 + ears.LobeRow;
            if (canvas.IsEmpty(x, y) || canvas.PartAt(x, y) == PartId.Hair || canvas.PartAt(x, y) == PartId.LongHair || canvas.PartAt(x, y) == PartId.Head)
                canvas.Plot(x, y, new Brush(PartId.NearEar, MaterialSlot.Accent, 0, true));
        }

        private static bool IsSkin(PartCanvas canvas, int x, int y) => canvas.PartAt(x, y) == PartId.Head && canvas.MaterialAt(x, y) == MaterialSlot.Skin;
        private static void PaintOnSkin(PartCanvas canvas, int x, int y, Brush brush)
        {
            if (IsSkin(canvas, x, y))
                canvas.Plot(x, y, brush);
        }

        private static void PaintOnSkinOrHair(PartCanvas canvas, int x, int y, Brush brush)
        {
            PartId part = canvas.PartAt(x, y);
            if (IsSkin(canvas, x, y) || part == PartId.Hair)
                canvas.Plot(x, y, brush);
        }

        private static void ShadeSkin(PartCanvas canvas, int x, int y, int shade)
        {
            if (IsSkin(canvas, x, y))
                canvas.SetShade(x, y, shade, true);
        }
    }
}

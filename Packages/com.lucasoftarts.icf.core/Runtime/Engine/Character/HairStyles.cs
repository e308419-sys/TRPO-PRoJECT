// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Procedural hair and beard silhouettes, built from a few operations (cap, fringe, fall, volume, spikes,
    /// braids) relative to the head landmarks, so every style adapts to any head size. Lighting rules:
    ///  - cap: the back ~40% of the head is in shadow, the front is lit (light comes from the face side);
    ///  - hanging locks: the outer (back) column is in shadow, inner columns stay lit;
    ///  - volume that sticks out past the face has a shadowed underside.
    /// </summary>
    public static class HairStyles
    {
        /// <summary>Material a hair style is painted with (a fin crest uses the marking colour).</summary>
        public static MaterialSlot MaterialFor(HairStyle style) => style == HairStyle.Crest ? MaterialSlot.Marking : MaterialSlot.Hair;
        public static HairShape BuildHair(HairStyle style, CharacterRig rig, ForgeRandom rng)
        {
            int w = rig.SideHeadWidth, h = rig.HeadHeight; // designed in the 3/4 view; ForView draws it for the rig's view
            int er = rig.EyeY - rig.HeadY0; // first eye row, head-relative
            int maxCap = Math.Max(1, er - 1); // the fringe must leave one forehead row above the eyes
            int jaw = h - 2;
            var s = new HairShape(w, h);
            switch (style)
            {
                case HairStyle.Bald:
                    if (rng.Chance(60))
                    {
                        // Horseshoe: hair around the ear, sometimes a wisp at the far temple.
                        int top = Math.Max(1, er - 3);
                        s.Column(0, top, er + 1);
                        s.Column(1, top, er - 1);
                        s.Column(-1, top + 1, er);
                        if (rng.Chance(50))
                            s.Column(w, top, top + 1);
                    }

                    break;
                case HairStyle.Cropped:
                    s.Row(0, 1, w - 2);
                    s.Row(1, 0, w - 1);
                    if (maxCap >= 3)
                        s.Row(2, 0, 1);
                    s.Column(0, 1, Math.Min(jaw, er + 1));
                    break;
                case HairStyle.Swept:
                {
                    int depth = Math.Min(3, maxCap);
                    s.Row(0, 1, w);
                    s.Row(1, 0, w + 1);
                    if (depth >= 3)
                    {
                        s.Row(2, 0, 3);
                        s.Row(2, w - 2, w);
                        if (rng.Chance(35))
                            s.Row(2, 4, w - 3); // closed fringe instead of a parting
                        if (maxCap >= 4)
                            s.Row(3, 0, 1);
                    }

                    s.Column(0, 1, jaw);
                    if (rng.Chance(60))
                        s.Add(-1, jaw); // flick at the nape
                    int tuft = rng.Range(0, 2);
                    if (tuft == 1)
                        s.Add(w + 1, 0);
                    if (tuft == 2)
                        s.Add(w - 2, -1);
                    break;
                }

                case HairStyle.Bowl:
                {
                    int depth = Math.Min(4, maxCap);
                    s.Row(0, 1, w - 1);
                    for (int r = 1; r < depth; r++)
                        s.Row(r, -1, w);
                    s.Column(0, 1, jaw - 1);
                    s.Column(-1, 1, Math.Max(1, jaw - 2));
                    break;
                }

                case HairStyle.Long:
                {
                    int length = rng.Range(2, 4);
                    s.Row(0, 1, w - 1);
                    s.Row(1, 0, w);
                    if (maxCap >= 3)
                    {
                        s.Row(2, 0, 2);
                        s.Row(2, w - 2, w - 1);
                    }

                    s.Column(-1, 1, h + length - 1);
                    s.Column(0, 0, h + length - 1);
                    s.Column(1, 2, h + length - 2);
                    if (rng.Chance(60))
                    {
                        // Hair falling over the far shoulder, in front of the chin.
                        s.Column(w, jaw, h + 1);
                        s.Column(w - 1, h, h + 1);
                    }

                    break;
                }

                case HairStyle.Ponytail:
                    s.Row(0, 1, w - 1);
                    s.Row(1, 0, w - 1);
                    if (maxCap >= 3)
                        s.Row(2, 0, 2);
                    s.Column(0, 1, er);
                    s.Column(-1, 1, h - 1); // tail tied at the back of the head...
                    s.Column(-2, 3, h); // ...hanging down to the shoulders
                    break;
                case HairStyle.Bun:
                    s.Row(0, 1, w - 1);
                    s.Row(1, 0, w - 1);
                    if (maxCap >= 3)
                        s.Row(2, 0, 2);
                    s.Column(0, 1, er);
                    s.Row(-2, 1, 3);
                    s.Row(-1, 0, 4);
                    break;
                case HairStyle.Spiky:
                {
                    s.Row(0, 0, w);
                    s.Row(1, 0, w + 1);
                    if (maxCap >= 3)
                    {
                        s.Row(2, 0, 2);
                        s.Row(2, w - 1, w);
                    }

                    s.Column(0, 1, Math.Min(jaw, er + 1));
                    int phase = rng.Range(0, 1);
                    for (int c = phase; c <= w; c += 2)
                    {
                        int height = rng.Range(1, 2);
                        s.Column(c, -height, -1);
                    }

                    s.Add(w + 2, 1);
                    break;
                }

                case HairStyle.Curly:
                {
                    int depth = Math.Min(3, maxCap);
                    s.Row(-1, 1, w - 2);
                    for (int r = 0; r <= depth; r++)
                        s.Row(r, -1, w);
                    s.Remove(-1, 0);
                    s.Remove(w, 0);
                    s.Column(-1, depth, jaw - 1);
                    s.Column(0, depth, jaw);
                    s.Column(1, depth, depth + 1);
                    // Scalloped silhouette: notches every third pixel along the top and the back.
                    for (int c = 2; c < w - 2; c += 3)
                        s.Remove(c, -1);
                    for (int r = depth + 1; r < jaw - 1; r += 3)
                        s.Remove(-1, r);
                    break;
                }

                case HairStyle.Mohawk:
                {
                    // Crest along the middle of the skull, seen from the front: tall in the middle, spiky on top,
                    // running down the back of the head. The sides are shaved.
                    int c0 = Math.Max(1, w / 2 - 2), c1 = Math.Min(w - 2, w / 2 + 1);
                    s.Row(0, c0 - 1, c1 + 1);
                    s.Row(-1, c0, c1 + 1);
                    s.Row(-2, c0, c1);
                    for (int c = c0 + rng.Range(0, 1); c <= c1; c += 2)
                        s.Add(c, -3);
                    s.Column(0, 1, Math.Min(er - 1, 3));
                    s.Add(1, 1);
                    break;
                }

                case HairStyle.Topknot:
                {
                    s.Row(0, 1, w - 2);
                    s.Row(1, 0, w - 1);
                    if (maxCap >= 3)
                        s.Row(2, 0, 1);
                    s.Column(0, 1, er);
                    int k = Math.Max(1, w / 2 - 2);
                    s.Row(-1, k, k + 2); // knot on top, towards the back
                    s.Row(-2, k, k + 2);
                    s.Add(k - 1, -2); // the tail of the knot
                    if (rng.Chance(50))
                        s.Add(k - 1, -1);
                    break;
                }

                case HairStyle.Braids:
                {
                    s.Row(0, 1, w - 1);
                    s.Row(1, 0, w);
                    if (maxCap >= 3)
                    {
                        s.Row(2, 0, 2);
                        s.Row(2, w - 2, w - 1);
                    }

                    s.Column(0, 1, jaw);
                    int length = rng.Range(2, 3);
                    s.Column(-1, 2, h + length - 1); // braid behind the near shoulder
                    s.Column(w, jaw - 1, h + length - 1); // braid over the far shoulder
                    break;
                }

                case HairStyle.Wild:
                {
                    int depth = Math.Min(3, maxCap);
                    s.Row(0, 0, w);
                    s.Row(1, -1, w + 1);
                    if (depth >= 3)
                    {
                        s.Row(2, -1, 2);
                        s.Row(2, w - 2, w);
                    }

                    s.Column(-1, 1, jaw - 1);
                    s.Column(0, 1, jaw);
                    // Uneven tufts on top, at the back and over the face.
                    for (int c = 0; c <= w; c += 2)
                        if (rng.Chance(65))
                            s.Add(c + rng.Range(0, 1), -1);
                    if (rng.Chance(60))
                        s.Add(w + 2, 1);
                    if (rng.Chance(60))
                        s.Add(-2, rng.Range(2, Math.Max(2, jaw - 2)));
                    if (rng.Chance(50))
                        s.Add(-2, jaw);
                    if (rng.Chance(40))
                        s.Add(w - 1, 3);
                    break;
                }

                case HairStyle.Crest:
                {
                    // Fin crest of aquatic folk (painted in the marking colour): a ribbed fan over the skull.
                    s.Row(0, 1, w - 2);
                    s.Row(-1, 1, w - 3);
                    s.Row(-2, 2, w - 4);
                    for (int c = 2; c <= w - 5; c += 2)
                        s.Add(c, -3);
                    s.Column(0, 1, Math.Min(3, er - 1));
                    break;
                }
            }

            return ForView(style, s, rig);
        }

        public static void ShadeHair(HairShape s, CharacterRig rig, HairStyle style, bool highlights)
        {
            int w = rig.HeadWidth;
            int capRows = Math.Max(1, rig.EyeY - rig.HeadY0 - 1);
            int backColumns = Math.Max(2, (w * 2 + 2) / 5);
            bool curls = style == HairStyle.Curly;
            bool braids = style == HairStyle.Braids;
            bool ribs = style == HairStyle.Crest;
            for (int r = s.MinRow; r <= s.MaxRow; r++)
                for (int c = s.MinColumn; c <= s.MaxColumn; c++)
                {
                    if (!s.Has(c, r))
                        continue;
                    int shade;
                    if (r < capRows)
                        shade = c < backColumns ? -1 : 0; // cap: back of the head in shadow
                    else
                        shade = s.Has(c - 1, r) ? 0 : -1; // locks: outer edge in shadow
                    if (c >= w && !s.Has(c, r + 1))
                        shade = -1; // underside of front volume
                    if (curls && shade == 0 && ((c + 2 * r) & 3) == 0)
                        shade = -1; // ringlet texture
                    if (braids && (c < 0 || c >= w) && r >= capRows)
                        shade = (r & 1) == 0 ? 0 : -1; // plaits
                    if (ribs)
                        shade = (c & 1) == 0 ? -1 : 0; // fin rays
                    if (highlights && shade == 0 && r == s.Top(c) && c >= w / 2)
                        shade = 1;
                    s.SetShade(c, r, shade);
                }
        }

        public static HairShape BuildBeard(BeardStyle style, CharacterRig rig)
        {
            int w = rig.SideHeadWidth, h = rig.HeadHeight;
            int er = rig.EyeY - rig.HeadY0;
            int mr = rig.MouthY - rig.HeadY0;
            int chin = h - 1;
            var s = new HairShape(w, h);
            switch (style)
            {
                case BeardStyle.Mustache:
                    s.Row(mr, w - 5, w - 1);
                    s.Add(w - 5, mr + 1);
                    s.Add(w - 1, mr + 1);
                    break;
                case BeardStyle.Goatee:
                    s.Row(mr, w - 3, w - 1);
                    s.Row(chin, w - 3, w - 2);
                    s.Row(chin + 1, w - 3, w - 2);
                    break;
                case BeardStyle.Short:
                case BeardStyle.Full:
                case BeardStyle.Long:
                case BeardStyle.Braided:
                case BeardStyle.Forked:
                {
                    s.Column(1, er + 2, chin);
                    for (int r = mr; r <= chin; r++)
                        s.Row(r, 1, w - 1);
                    s.Row(chin + 1, 2, w - 2);
                    if (style == BeardStyle.Short)
                        break;
                    s.Row(chin + 1, 1, w - 1);
                    s.Row(chin + 2, 2, w - 2);
                    if (style == BeardStyle.Full)
                        break;
                    if (style == BeardStyle.Braided)
                    {
                        // A plait hanging from the middle of the beard.
                        int b = w / 2 - 1;
                        s.Row(chin + 3, b, b + 1);
                        s.Row(chin + 4, b, b + 1);
                        s.Add(b, chin + 5);
                        break;
                    }

                    if (style == BeardStyle.Forked)
                    {
                        s.Row(chin + 3, 2, 3);
                        s.Row(chin + 3, w - 3, w - 2);
                        s.Add(2, chin + 4);
                        s.Add(w - 2, chin + 4);
                        break;
                    }

                    s.Row(chin + 3, 2, w - 2);
                    s.Row(chin + 4, 3, w - 3);
                    break;
                }

                case BeardStyle.Chops:
                    // Mutton chops: sideburns joined to a moustache, bare chin.
                    s.Column(1, er + 1, chin);
                    s.Column(2, er + 2, chin);
                    s.Row(mr, 3, w - 1);
                    s.Add(w - 1, mr + 1);
                    break;
            }

            return BeardForView(style, s, rig);
        }


        // ---- Other views ------------------------------------------------------------------------------------------
        // Each style is designed in the 3/4 view (column 0 = back of the skull, last column = face). The other views are
        // drawn from the same measurements: how far down the back the hair reaches (the nape), how long it hangs, what
        // sits on top. Square on, column 0 is the left side of the head; features on the middle of the skull (crests,
        // knots, buns, tails) are centred, and the head is drawn symmetric.

        /// <summary>The 3/4-front design <paramref name = "s"/> drawn for the view of <paramref name = "rig"/>.</summary>
        private static HairShape ForView(HairStyle style, HairShape s, CharacterRig rig)
        {
            switch (rig.View)
            {
                case ViewAngle.Front: return Front(style, s, rig);
                case ViewAngle.Back: return Back(style, s, rig);
                case ViewAngle.ThreeQuarterBack: return QuarterBack(style, s, rig);
                default: return s;
            }
        }

        private static void SymRow(HairShape t, int r, int c0, int c1)
        {
            t.Row(r, c0, c1);
            t.Row(r, t.HeadWidth - 1 - c1, t.HeadWidth - 1 - c0);
        }

        private static void SymColumn(HairShape t, int c, int r0, int r1)
        {
            t.Column(c, r0, r1);
            t.Column(t.HeadWidth - 1 - c, r0, r1);
        }

        /// <summary>Lowest row any of the columns reaches in the 3/4 design (int.MinValue if none).</summary>
        private static int Lowest(HairShape s, params int[] columns)
        {
            int b = int.MinValue;
            foreach (int c in columns)
                b = Math.Max(b, s.Bottom(c));
            return b;
        }

        /// <summary>Spikes and tufts above the skull (row -1 and up), spread over the front width in the same rhythm.</summary>
        private static void CopyTop(HairShape s, HairShape t)
        {
            int w = s.HeadWidth, fw = t.HeadWidth;
            for (int c = -1; c <= fw; c++)
            {
                int sc = (int)Math.Round((c + 0.5) * w / fw - 0.5);
                for (int r = -1; r >= s.MinRow; r--)
                    if (s.Has(sc, r))
                        t.Add(c, r);
            }
        }

        /// <summary>The crest of a mohawk or fin reaches row -3 somewhere.</summary>
        private static bool TallCrest(HairShape s)
        {
            for (int c = 0; c < s.HeadWidth; c++)
                if (s.Has(c, -3))
                    return true;
            return false;
        }

        private static HairShape Front(HairStyle style, HairShape s, CharacterRig rig)
        {
            int w = s.HeadWidth, fw = rig.HeadWidth, h = rig.HeadHeight;
            int er = rig.EyeY - rig.HeadY0, maxCap = Math.Max(1, er - 1), jaw = h - 2;
            int m0 = (fw - 1) / 2, m1 = fw / 2;
            var t = new HairShape(fw, h);
            void Cap(int rows) // the cap seen from the front: a rounded top row, then full rows
            {
                t.Row(0, 1, fw - 2);
                for (int r = 1; r < rows; r++)
                    t.Row(r, 0, fw - 1);
            }

            switch (style)
            {
                case HairStyle.Bald:
                    if (s.Has(0, er))
                        SymColumn(t, 0, er - 2, er); // horseshoe: tufts over the ears
                    break;
                case HairStyle.Cropped:
                    Cap(2);
                    break;
                case HairStyle.Swept:
                    Cap(2);
                    if (maxCap >= 3)
                    {
                        if (s.Has(4, 2) && w - 3 >= 4)
                            t.Row(2, 0, fw - 1); // closed fringe
                        else
                        {
                            t.Row(2, m1 - 1, fw - 1); // swept to one side
                            t.Add(0, 2);
                        }

                        if (maxCap >= 4)
                            SymColumn(t, 0, 3, 3);
                    }

                    if (s.Has(w + 1, 0) || s.Has(w - 2, -1))
                        t.Add(m1 + 1, -1);
                    break;
                case HairStyle.Bowl:
                {
                    int depth = Math.Min(4, maxCap);
                    t.Row(0, 1, fw - 2);
                    for (int r = 1; r < depth; r++)
                        t.Row(r, -1, fw);
                    SymColumn(t, -1, depth, Math.Max(depth, jaw - 2));
                    SymColumn(t, 0, depth, er + 1);
                    break;
                }

                case HairStyle.Long:
                {
                    int bottom = Lowest(s, -1, 0);
                    Cap(2);
                    if (maxCap >= 3)
                        SymRow(t, 2, 0, 1); // parted fringe
                    SymColumn(t, -1, 1, bottom);
                    SymColumn(t, 0, 2, bottom);
                    break;
                }

                case HairStyle.Ponytail:
                case HairStyle.Bun:
                case HairStyle.Topknot:
                    Cap(2);
                    if (maxCap >= 3)
                        SymColumn(t, 0, 2, er - 1); // pulled back over the temples
                    if (style == HairStyle.Bun)
                    {
                        t.Row(-1, m0 - 1, m1 + 1);
                        t.Row(-2, m0, m1);
                    }
                    else if (style == HairStyle.Topknot)
                    {
                        t.Row(-1, m0 - 1, m1 + 1);
                        t.Row(-2, m0 - 1, m1 + 1);
                    }

                    break;
                case HairStyle.Spiky:
                    t.Row(0, 0, fw - 1);
                    t.Row(1, -1, fw);
                    if (maxCap >= 3)
                    {
                        SymColumn(t, 0, 2, 2);
                        t.Add(m0, 2); // a spike down the forehead
                    }

                    CopyTop(s, t);
                    break;
                case HairStyle.Curly:
                {
                    int depth = Math.Min(3, maxCap);
                    t.Row(-1, 1, fw - 2);
                    for (int r = 0; r <= depth; r++)
                        t.Row(r, -1, fw);
                    t.Remove(-1, 0);
                    t.Remove(fw, 0);
                    SymColumn(t, -1, depth, jaw - 1);
                    SymColumn(t, 0, depth, jaw);
                    for (int c = 2; c < fw - 2; c += 3)
                        t.Remove(c, -1);
                    for (int r = depth + 1; r < jaw - 1; r += 3)
                    {
                        t.Remove(-1, r);
                        t.Remove(fw, r);
                    }

                    break;
                }

                case HairStyle.Mohawk:
                case HairStyle.Crest:
                    // A narrow crest on the middle of the skull: its full length runs away from the camera.
                    t.Row(0, m0 - 1, m1 + 1);
                    t.Column(m0, -2, -1);
                    t.Column(m1, -2, -1);
                    if (TallCrest(s))
                        t.Add(m0, -3);
                    break;
                case HairStyle.Braids:
                {
                    int bottom = Lowest(s, -1, w);
                    Cap(2);
                    if (maxCap >= 3)
                        SymRow(t, 2, 0, 1);
                    SymColumn(t, 0, 2, jaw);
                    SymColumn(t, -1, jaw - 1, bottom); // a plait over each shoulder
                    break;
                }

                case HairStyle.Wild:
                    t.Row(0, 0, fw - 1);
                    t.Row(1, -1, fw);
                    if (maxCap >= 3)
                        SymRow(t, 2, -1, 1);
                    SymColumn(t, -1, 1, jaw - 1);
                    SymColumn(t, 0, 1, er);
                    CopyTop(s, t);
                    for (int r = 0; r < h; r++)
                        if (s.Has(-2, r))
                        {
                            t.Add(-2, r);
                            t.Add(fw + 1, r);
                        }

                    break;
            }

            return t;
        }

        private static HairShape Back(HairStyle style, HairShape s, CharacterRig rig)
        {
            int w = s.HeadWidth, fw = rig.HeadWidth, h = rig.HeadHeight;
            int er = rig.EyeY - rig.HeadY0, maxCap = Math.Max(1, er - 1), jaw = h - 2;
            int m0 = (fw - 1) / 2, m1 = fw / 2;
            var t = new HairShape(fw, h);
            // From behind the hair covers the skull from the crown down to where the back of the 3/4 design ends.
            void Fill(int nape)
            {
                t.Row(0, 1, fw - 2);
                for (int r = 1; r <= Math.Min(nape, h - 1); r++)
                    t.Row(r, 0, fw - 1);
            }

            int napeRow = Math.Min(h - 1, s.Bottom(0));
            switch (style)
            {
                case HairStyle.Bald:
                    if (s.Has(0, er))
                        for (int r = s.Top(0); r <= er; r++)
                            t.Row(r, 0, fw - 1); // horseshoe from ear to ear
                    break;
                case HairStyle.Long:
                {
                    int bottom = Lowest(s, -1, 0);
                    Fill(h - 1);
                    for (int r = h; r < bottom; r++)
                        t.Row(r, 0, fw - 1); // down the back
                    t.Row(bottom, 1, fw - 2);
                    SymColumn(t, -1, 1, bottom - 1);
                    break;
                }

                case HairStyle.Ponytail:
                {
                    Fill(er);
                    int bottom = Lowest(s, -2, -1);
                    t.Column(m0, er + 1, bottom); // the tail hangs down the middle
                    t.Column(m1, er + 1, bottom - 1);
                    break;
                }

                case HairStyle.Bun:
                case HairStyle.Topknot:
                    Fill(er);
                    t.Row(-1, m0 - 1, m1 + 1);
                    if (style == HairStyle.Bun)
                        t.Row(-2, m0, m1);
                    else
                        t.Row(-2, m0 - 1, m1 + 1);
                    break;
                case HairStyle.Bowl:
                {
                    int depth = Math.Min(4, maxCap);
                    Fill(napeRow);
                    for (int r = 1; r < depth; r++)
                        t.Row(r, -1, fw);
                    SymColumn(t, -1, depth, Math.Max(depth, jaw - 2));
                    break;
                }

                case HairStyle.Spiky:
                    Fill(napeRow);
                    t.Row(1, -1, fw);
                    CopyTop(s, t);
                    break;
                case HairStyle.Curly:
                {
                    int depth = Math.Min(3, maxCap);
                    Fill(jaw);
                    t.Row(-1, 1, fw - 2);
                    for (int r = 1; r <= depth; r++)
                        t.Row(r, -1, fw);
                    SymColumn(t, -1, depth, jaw - 1);
                    for (int c = 2; c < fw - 2; c += 3)
                        t.Remove(c, -1);
                    for (int r = depth + 1; r < jaw - 1; r += 3)
                    {
                        t.Remove(-1, r);
                        t.Remove(fw, r);
                    }

                    break;
                }

                case HairStyle.Mohawk:
                case HairStyle.Crest:
                {
                    // The crest runs down the middle of the back of the head; the sides are shaved.
                    int end = Math.Min(er - 1, 3) + 1;
                    t.Row(0, m0 - 1, m1 + 1);
                    t.Column(m0, -2, end);
                    t.Column(m1, -2, end);
                    if (TallCrest(s))
                        t.Add(m0, -3);
                    break;
                }

                case HairStyle.Braids:
                {
                    int bottom = Lowest(s, -1, w);
                    Fill(jaw);
                    SymColumn(t, 1, h - 1, bottom); // two plaits down the back
                    break;
                }

                case HairStyle.Wild:
                    Fill(jaw);
                    t.Row(1, -1, fw);
                    SymColumn(t, -1, 1, jaw - 1);
                    CopyTop(s, t);
                    for (int r = 0; r < h; r++)
                        if (s.Has(-2, r))
                        {
                            t.Add(-2, r);
                            t.Add(fw + 1, r);
                        }

                    break;
                default: // Cropped, Swept: short hair down to the nape
                    Fill(napeRow);
                    if (s.Has(w + 1, 0) || s.Has(w - 2, -1))
                        t.Add(m1, -1);
                    break;
            }

            return t;
        }

        private static HairShape QuarterBack(HairStyle style, HairShape s, CharacterRig rig)
        {
            // The outline is the 3/4-front one (the face still points right), but the camera sees the back of the head:
            // the hair reaches the nape across the whole back, and only the cheek and the ear at the right stay skin.
            int w = s.HeadWidth, h = rig.HeadHeight;
            int er = rig.EyeY - rig.HeadY0, jaw = h - 2;
            bool framing = style == HairStyle.Long || style == HairStyle.Curly || style == HairStyle.Wild;
            var t = new HairShape(w, h);
            for (int r = s.MinRow; r <= s.MaxRow; r++)
                for (int c = s.MinColumn; c <= s.MaxColumn; c++)
                    if (s.Has(c, r) && !(c >= w - 1 && r >= er - 1 && !framing)) // locks over the turned-away face go
                        t.Add(c, r);
            int nape = Math.Min(h - 1, s.Bottom(0));
            int cheek = framing ? w - 1 : w - 3; // last hair column beside the cheek and ear
            switch (style)
            {
                case HairStyle.Mohawk:
                case HairStyle.Crest:
                    t.Column(1, 0, Math.Min(er - 1, 3) + 1); // the crest down the back of the head
                    t.Column(2, 0, Math.Min(er - 1, 3));
                    return t;
                case HairStyle.Bald:
                    if (s.Has(0, er))
                        for (int r = s.Top(0); r <= er; r++)
                            t.Row(r, 0, cheek);
                    return t;
            }

            for (int r = 1; r <= nape; r++)
                t.Row(r, 0, r < er - 1 ? w - 1 : cheek); // the crown front to back, then the back down to the nape
            int bottom = Lowest(s, -1, 0);
            if (style == HairStyle.Long)
                for (int r = h; r <= bottom; r++)
                    t.Row(r, 0, w - 4); // down the back
            if (style == HairStyle.Braids)
                t.Column(w - 4, jaw, Lowest(s, w));
            if (style == HairStyle.Ponytail)
            {
                t.Column(0, er, h);
                t.Column(1, er, h - 1); // the tail down the back of the neck
            }

            return t;
        }

        /// <summary>The 3/4-front beard <paramref name = "s"/> drawn for the view of <paramref name = "rig"/>.</summary>
        private static HairShape BeardForView(BeardStyle style, HairShape s, CharacterRig rig)
        {
            int w = s.HeadWidth, fw = rig.HeadWidth, h = rig.HeadHeight;
            int er = rig.EyeY - rig.HeadY0, mr = rig.MouthY - rig.HeadY0, chin = h - 1;
            int m0 = (fw - 1) / 2, m1 = fw / 2;
            switch (rig.View)
            {
                case ViewAngle.Back:
                    return new HairShape(fw, h); // hidden behind the head
                case ViewAngle.ThreeQuarterBack:
                {
                    // Only the jaw at the right edge (and what hangs below the chin) shows past the cheek.
                    var q = new HairShape(w, h);
                    for (int r = s.MinRow; r <= s.MaxRow; r++)
                        for (int c = s.MinColumn; c <= s.MaxColumn; c++)
                            if (s.Has(c, r) && (c >= w - 2 && r > er || c >= w - 3 && r > chin))
                                q.Add(c, r);
                    return q;
                }

                case ViewAngle.Front:
                    break;
                default:
                    return s;
            }

            var t = new HairShape(fw, h);
            switch (style)
            {
                case BeardStyle.Mustache:
                    t.Row(mr, m0 - 2, m1 + 2);
                    t.Add(m0 - 2, mr + 1);
                    t.Add(m1 + 2, mr + 1);
                    break;
                case BeardStyle.Goatee:
                    t.Row(mr, m0 - 1, m1 + 1);
                    t.Row(chin, m0, m1);
                    t.Row(chin + 1, m0, m1);
                    break;
                case BeardStyle.Chops:
                    SymColumn(t, 0, er + 1, chin);
                    SymColumn(t, 1, er + 2, chin);
                    t.Row(mr, 1, fw - 2);
                    break;
                case BeardStyle.Short:
                case BeardStyle.Full:
                case BeardStyle.Long:
                case BeardStyle.Braided:
                case BeardStyle.Forked:
                    // The same rows as the 3/4 design (it hangs as far below the chin), as wide as the face.
                    SymColumn(t, 0, er + 2, chin);
                    for (int r = mr; r <= chin; r++)
                        t.Row(r, 0, fw - 1);
                    for (int r = chin + 1; r <= s.MaxRow; r++)
                    {
                        int a = int.MaxValue, b = int.MinValue;
                        for (int c = s.MinColumn; c <= s.MaxColumn; c++)
                            if (s.Has(c, r)) { a = Math.Min(a, c); b = Math.Max(b, c); }
                        if (a > b)
                            continue;
                        int inset = Math.Max(0, a - 1);
                        if (style == BeardStyle.Forked && r >= chin + 3)
                            SymRow(t, r, inset, inset + 1);
                        else if (style == BeardStyle.Braided && r >= chin + 3)
                            t.Row(r, m0, m1);
                        else
                            t.Row(r, inset, fw - 1 - inset);
                    }

                    break;
            }

            return t;
        }

        public static void ShadeBeard(HairShape s, BeardStyle style, ForgeRandom rng)
        {
            int phase = rng.Range(0, 1);
            int chin = s.HeadHeight - 1;
            bool braid = style == BeardStyle.Braided;
            for (int r = s.MinRow; r <= s.MaxRow; r++)
                for (int c = s.MinColumn; c <= s.MaxColumn; c++)
                {
                    if (!s.Has(c, r))
                        continue;
                    int shade = 0;
                    if (c <= 1 || !s.Has(c - 1, r))
                        shade = -1; // near side in shadow
                    if (r > chin && (c + phase) % 2 == 0)
                        shade = -1; // hanging strands
                    if (r > chin && !s.Has(c, r + 1))
                        shade = -1; // tips
                    if (braid && r > chin + 2)
                        shade = (r & 1) == 0 ? 0 : -1; // plait
                    s.SetShade(c, r, shade);
                }
        }
    }
}

// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Geometry of one ear style at one size. An ear is a strip that tapers from its root on the side of the
    /// skull to a tip: <see cref = "Length"/> columns long, <see cref = "RootHeight"/> rows tall at the root,
    /// <see cref = "TipHeight"/> at the tip, with the tip raised by <see cref = "Rise"/> rows (negative = droops).
    /// </summary>
    public struct EarSpec
    {
        public int Length;
        public int RootHeight;
        public int TipHeight;
        public int Rise;
        /// <summary>The far ear peeks out on the face side (ears that stick out sideways).</summary>
        public bool ShowFar;
        /// <summary>Small ears sit under the hair; bigger ones poke through it.</summary>
        public bool UnderHair;
        /// <summary>Fin rays: alternating shade rows and spines on the outer edge.</summary>
        public bool Ribbed;
        public MaterialSlot Material;
        public bool IsEmpty => Length <= 0;
    }

    /// <summary>Near and far ear masks of a character, in head-relative cells.</summary>
    public sealed class EarPair
    {
        public EarSpec Spec;
        public HairShape Near;
        public HairShape Far;
        /// <summary>Head-relative cell under the near ear's lobe, where an earring hangs.</summary>
        public int LobeColumn, LobeRow;
    }

    /// <summary>
    /// Procedural ears. Each <see cref = "EarStyle"/> maps the ear size (1-3) to the numbers of an
    /// <see cref = "EarSpec"/>; the shape is then rasterised with integer arithmetic (identical on every
    /// platform) and lit by rule: bottom edge in shadow, inner ear darker, top edge lit, fins ribbed.
    /// The near ear grows from the back of the skull (the side facing the viewer in this 3/4 view); ears that
    /// stick out sideways also show the tip of the far ear on the face side, foreshortened and darker.
    /// </summary>
    public static class EarShapes
    {
        public static EarSpec Spec(EarStyle style, int size)
        {
            int s = size < 1 ? 1 : size > 3 ? 3 : size;
            var e = new EarSpec
            {
                Material = MaterialSlot.Skin
            };
            switch (style)
            {
                case EarStyle.Round:
                    e.Length = s == 3 ? 2 : 1;
                    e.RootHeight = s == 1 ? 2 : 3;
                    e.TipHeight = s == 3 ? 2 : e.RootHeight;
                    e.ShowFar = s == 3;
                    e.UnderHair = s < 3;
                    break;
                case EarStyle.Pointed:
                    // Short and upright: (length, rise) = (2,1) (3,1) (3,2).
                    e.Length = s == 1 ? 2 : 3;
                    e.RootHeight = 2;
                    e.TipHeight = 1;
                    e.Rise = s == 3 ? 2 : 1;
                    break;
                case EarStyle.Long:
                    // Long and swept back, thick at the root: (3,1) (4,2) (5,2).
                    e.Length = s + 2;
                    e.RootHeight = s == 1 ? 2 : 3;
                    e.TipHeight = 1;
                    e.Rise = s == 1 ? 1 : 2;
                    break;
                case EarStyle.Wide:
                    e.Length = s + 2;
                    e.RootHeight = s == 1 ? 2 : 3;
                    e.TipHeight = 1;
                    e.Rise = s == 1 ? 0 : 1;
                    e.ShowFar = true;
                    break;
                case EarStyle.Droopy:
                    // Broad, floppy ears whose tips hang down.
                    e.Length = s + 1;
                    e.RootHeight = 3;
                    e.TipHeight = 2;
                    e.Rise = -(s + 1) / 2;
                    e.ShowFar = true;
                    break;
                case EarStyle.Fin:
                    e.Length = s + 1;
                    e.RootHeight = 2;
                    e.TipHeight = s + 1;
                    e.Rise = s == 1 ? 0 : 1;
                    e.ShowFar = true;
                    e.Ribbed = true;
                    e.Material = MaterialSlot.Marking;
                    break;
                default:
                    e.Length = 0;
                    break;
            }

            return e;
        }

        public static EarPair Build(EarStyle style, int size, CharacterRig rig)
        {
            EarSpec spec = Spec(style, size);
            int w = rig.HeadWidth, h = rig.HeadHeight;
            var pair = new EarPair
            {
                Spec = spec,
                Near = new HairShape(w, h),
                Far = new HairShape(w, h)
            };
            int er = rig.EyeY - rig.HeadY0;
            pair.LobeColumn = -1;
            pair.LobeRow = er + 2;
            if (spec.IsEmpty)
                return pair;
            int rootTop = er - (spec.RootHeight - 1) / 2;
            // Where each ear grows from and which way it points (column = origin + dir * i, i = 1 next to the skull):
            //  3/4 front: the near ear sweeps back out of the back of the skull, the far one peeks past the face;
            //  3/4 back:  the near ear sits on the side of the head by the cheek and sweeps back over it, the far one
            //             peeks out behind the back of the skull;
            //  front/back: both ears stick out of the sides of the head, seen whole (the near one is the right ear).
            int nearOrigin = 0, nearDir = -1, farOrigin = w - 1, farDir = 1;
            bool farWhole = false, canal = true;
            switch (rig.View)
            {
                case ViewAngle.ThreeQuarterBack:
                    nearOrigin = w - 1; nearDir = -1; farOrigin = 0; farDir = -1;
                    canal = false;
                    break;
                case ViewAngle.Front:
                    farWhole = true;
                    break;
                case ViewAngle.Back:
                    nearOrigin = w - 1; nearDir = 1; farOrigin = 0; farDir = -1;
                    farWhole = true;
                    canal = false;
                    break;
            }

            Rasterise(pair.Near, spec, rootTop, nearOrigin, nearDir);
            Shade(pair.Near, spec, nearOrigin, nearDir, false, canal);
            // Lobe: the lowest pixel of the two columns nearest the skull.
            int lobeRow = int.MinValue, lobeCol = -1;
            for (int i = 1; i <= 2; i++)
            {
                int c = nearOrigin + nearDir * i;
                int bottom = pair.Near.Bottom(c);
                if (bottom > lobeRow)
                {
                    lobeRow = bottom;
                    lobeCol = c;
                }
            }

            if (lobeRow != int.MinValue)
            {
                pair.LobeColumn = lobeCol;
                pair.LobeRow = lobeRow + 1;
            }

            if (farWhole)
            {
                Rasterise(pair.Far, spec, rootTop, farOrigin, farDir);
                Shade(pair.Far, spec, farOrigin, farDir, rig.View == ViewAngle.Back, canal);
            }
            else if ((spec.ShowFar || rig.View == ViewAngle.ThreeQuarterBack) && spec.Length >= 2) // 3/4 back: any long ear pokes out behind the skull
            {
                // Foreshortened: one column shorter, one row higher (seen past the far cheek).
                EarSpec far = spec;
                far.Length = spec.Length - 1;
                far.TipHeight = Math.Max(1, Math.Min(spec.TipHeight, spec.RootHeight));
                Rasterise(pair.Far, far, rootTop - 1, farOrigin, farDir);
                Shade(pair.Far, far, farOrigin, farDir, true);
            }

            return pair;
        }

        /// <summary>Fills the ear strip column by column (1 = next to the skull) using integer arithmetic only.</summary>
        private static void Rasterise(HairShape mask, EarSpec e, int rootTop, int origin, int dir)
        {
            int spans = Math.Max(1, e.Length - 1);
            int prevTop = 0, prevBottom = 0;
            for (int i = 1; i <= e.Length; i++)
            {
                int k = i - 1;
                // height = round(root + (tip - root) * k / spans)
                int heightNum = e.RootHeight * spans + (e.TipHeight - e.RootHeight) * k;
                int height = Math.Max(1, FloorDiv(2 * heightNum + spans, 2 * spans));
                // top = round(rootTop + (root - height) / 2 - rise * k / spans)
                int topNum = (2 * rootTop + e.RootHeight - height) * spans - 2 * e.Rise * k;
                int top = FloorDiv(2 * topNum + 2 * spans, 4 * spans);
                int bottom = top + height - 1;
                if (i > 1)
                {
                    // Keep consecutive columns sharing a row so the ear stays one solid shape.
                    if (bottom < prevTop)
                        bottom = prevTop;
                    if (top > prevBottom)
                        top = prevBottom;
                }

                int c = origin + dir * i;
                for (int r = top; r <= bottom; r++)
                    mask.Add(c, r);
                prevTop = top;
                prevBottom = bottom;
            }

            if (e.Ribbed && e.Length >= 2 && e.TipHeight >= 3)
            {
                // Spines: every other pixel of the outer edge is cut away.
                int c = origin + dir * e.Length;
                int top = mask.Top(c), bottom = mask.Bottom(c);
                for (int r = top + 1; r < bottom; r += 2)
                    mask.Remove(c, r);
            }
        }

        private static void Shade(HairShape mask, EarSpec e, int origin, int dir, bool far, bool canal = true)
        {
            for (int r = mask.MinRow; r <= mask.MaxRow; r++)
                for (int c = mask.MinColumn; c <= mask.MaxColumn; c++)
                {
                    if (!mask.Has(c, r))
                        continue;
                    int i = (c - origin) * dir; // 1 = next to the skull
                    bool topEdge = !mask.Has(c, r - 1);
                    bool bottomEdge = !mask.Has(c, r + 1);
                    int columnHeight = mask.Bottom(c) - mask.Top(c) + 1;
                    int shade = 0;
                    if (e.Ribbed)
                    {
                        shade = ((r - mask.Top(c)) & 1) == 1 ? -1 : 0;
                    }
                    else
                    {
                        if (bottomEdge && columnHeight >= 2)
                            shade = -1; // underside
                        bool inner = canal && !topEdge && !bottomEdge && i <= Math.Max(1, e.Length - 2);
                        if (inner)
                            shade = -2; // ear canal
                        if (e.Length == 1 && bottomEdge)
                            shade = -1;
                    }

                    if (far && !topEdge)
                        shade = Math.Min(shade, -1); // far side faces away
                    mask.SetShade(c, r, shade);
                }
        }

        private static int FloorDiv(int a, int b)
        {
            int q = a / b;
            if ((a % b != 0) && ((a < 0) != (b < 0)))
                q--;
            return q;
        }
    }
}

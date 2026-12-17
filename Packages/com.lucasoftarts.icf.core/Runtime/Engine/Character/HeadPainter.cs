// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Builds the head back to front: far ear, long hair, skull (by head shape), nose, small ears, stubble,
    /// beard, hair, big ears. Each layer is a procedural shape (<see cref = "HairStyles"/>, <see cref = "EarShapes"/>,
    /// <see cref = "FacePainter"/>) placed from the rig's landmarks; lighting is applied afterwards by rule.
    /// </summary>
    public static class HeadPainter
    {
        /// <summary>Paints the head's silhouette layers and returns the ears (needed later for earrings).</summary>
        public static EarPair Paint(PartCanvas canvas, CharacterRig rig, CharacterDefinition definition, StyleProfile style)
        {
            AppearanceParameters look = definition.appearance;
            HairShape hair = HairStyles.BuildHair(look.hairStyle, rig, ForgeRandom.ForFeature(definition.variationSeed, "hair"));
            HairStyles.ShadeHair(hair, rig, look.hairStyle, style.hairHighlights);
            MaterialSlot hairMaterial = HairStyles.MaterialFor(look.hairStyle);
            HairShape beard = HairStyles.BuildBeard(look.beardStyle, rig);
            HairStyles.ShadeBeard(beard, look.beardStyle, ForgeRandom.ForFeature(definition.variationSeed, "beard"));
            EarPair ears = EarShapes.Build(look.earStyle, look.earSize, rig);
            MaterialSlot earMaterial = ears.Spec.Material;
            // Behind the skull: the far ear, then long hair below the chin (in front of the torso).
            ears.Far.Stamp(canvas, rig, PartId.FarEar, PartId.FarEar, earMaterial);
            hair.Stamp(canvas, rig, PartId.Hair, PartId.LongHair, hairMaterial, stampInside: false);
            PaintSkull(canvas, rig, definition.anatomy.headShape);
            if (rig.View == ViewAngle.ThreeQuarterFront)
                FacePainter.PaintNoseShape(canvas, rig, look.noseStyle); // sticks out of the face side only in 3/4
            if (ears.Spec.UnderHair)
                ears.Near.Stamp(canvas, rig, PartId.NearEar, PartId.NearEar, earMaterial);
            if (look.beardStyle == BeardStyle.Stubble && rig.FaceVisible)
                PaintStubble(canvas, rig);
            beard.Stamp(canvas, rig, PartId.Beard, PartId.Beard, MaterialSlot.Beard);
            hair.Stamp(canvas, rig, PartId.Hair, PartId.LongHair, hairMaterial, stampBelow: false);
            if (!ears.Spec.UnderHair)
                ears.Near.Stamp(canvas, rig, PartId.NearEar, PartId.NearEar, earMaterial);
            return ears;
        }

        /// <summary>Eyes, nose details, mouth and face features. Runs after the shading pass so tones stay exact.</summary>
        public static void PaintFaceDetails(PartCanvas canvas, CharacterRig rig, CharacterDefinition definition, StyleProfile style, EarPair ears, bool closedEyes = false)
        {
            FacePainter.Paint(canvas, rig, definition, style, ears, closedEyes);
        }

        private static void PaintSkull(PartCanvas canvas, CharacterRig rig, HeadShape shape)
        {
            var skin = new Brush(PartId.Head, MaterialSlot.Skin);
            int x0 = rig.HeadX0, y0 = rig.HeadY0, x1 = rig.HeadX1, y1 = rig.HeadY1;
            // Corner radii (top-left, top-right, bottom-left, bottom-right) of the 3/4 skull: the back is on the left,
            // the face on the right. Square on, both sides use the rounder corner of the pair, so the skull is symmetric.
            int tl, tr, bl, br;
            switch (shape)
            {
                case HeadShape.Square: tl = 1; tr = 1; bl = 0; br = 0; break;
                case HeadShape.Round: tl = 2; tr = 2; bl = 1; br = 1; break;
                case HeadShape.Tapered: tl = 1; tr = 1; bl = 2; br = 1; break;
                case HeadShape.Jaw: tl = 1; tr = 1; bl = 1; br = 0; break;
                case HeadShape.Dome: tl = 3; tr = 3; bl = 3; br = 1; break;
                default: tl = 1; tr = 1; bl = 1; br = 0; break;
            }
            if (rig.Frontal)
            {
                tl = tr = Math.Max(tl, tr);
                bl = br = shape == HeadShape.Jaw || shape == HeadShape.Square ? 0 : Math.Max(bl, br);
                if (shape == HeadShape.Dome) bl = br = 2; // the jaw narrows to a small chin
            }
            canvas.FillRoundedRect(x0, y0, x1, y1, skin, tl, tr, bl, br);
            if (shape == HeadShape.Jaw && !rig.Frontal)
                FacePainter.PaintJaw(canvas, rig);
            if (shape == HeadShape.Dome && !rig.Frontal)
                canvas.Erase(x0 + 3, y1);
        }

        private static void PaintStubble(PartCanvas canvas, CharacterRig rig)
        {
            var stubble = new Brush(PartId.Head, MaterialSlot.Skin, -2, true);
            for (int x = rig.HeadX0 + 1; x <= rig.HeadX1; x++)
                PaintOnSkin(canvas, x, rig.HeadY1, stubble);
            // The jaw line: at the back of the cheek in 3/4, on both cheeks square on.
            for (int y = rig.EyeY + 2; y < rig.HeadY1; y++)
            {
                PaintOnSkin(canvas, rig.HeadX0 + 1, y, stubble);
                if (rig.Frontal)
                    PaintOnSkin(canvas, rig.HeadX1 - 1, y, stubble);
            }
        }

        private static void PaintOnSkin(PartCanvas canvas, int x, int y, Brush brush)
        {
            if (canvas.PartAt(x, y) == PartId.Head && canvas.MaterialAt(x, y) == MaterialSlot.Skin)
                canvas.Plot(x, y, brush);
        }
    }
}

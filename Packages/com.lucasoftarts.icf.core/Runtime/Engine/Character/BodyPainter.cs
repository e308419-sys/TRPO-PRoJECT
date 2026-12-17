// Copyright (c) 2026 Lucasoft Arts.
namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Paints limbs, torso and the base outfit from the rig landmarks, back to front.
    /// Shapes only assign parts and materials; the shading pass decides light and shadow afterwards.
    /// </summary>
    public static class BodyPainter
    {
        public static void Paint(PartCanvas canvas, CharacterRig rig, CharacterDefinition definition, bool paintLimbs = true)
        {
            OutfitParameters outfit = definition.outfit;
            AnatomyParameters anatomy = definition.anatomy;
            bool robe = ForgeLayers.LongOutfit(definition) && outfit.style != OutfitStyle.CivilianDress;
            bool dress = outfit.style == OutfitStyle.CivilianDress;
            bool legsCovered = robe || dress;
            // 1. Far arm: behind the torso, so only the part that sticks out is ever visible.
            if (paintLimbs && anatomy.musculature > 0)
            {
                var farSleeve = new Brush(PartId.FarArm, MaterialSlot.ClothPrimary);
                canvas.FillRoundedRect(rig.FarArmX0, rig.ArmY0 + 1, rig.FarArmX1, rig.HandY - 1, farSleeve, 0, rig.FarArmX1 > rig.FarArmX0 ? 1 : 0, 0, 0);
                canvas.FillRect(rig.FarArmX0, rig.HandY, rig.FarArmX1, rig.HandY, farSleeve.WithMaterial(MaterialSlot.Skin));
            }

            // 2. Legs and hips.
            if (!legsCovered)
            {
                if (paintLimbs)
                    PaintLeg(canvas, rig, PartId.FarLeg, rig.FarLegX0, outfit.shoes);
                if (paintLimbs)
                    PaintLeg(canvas, rig, PartId.NearLeg, rig.NearLegX0, outfit.shoes);
                canvas.FillRect(rig.TorsoX0, rig.PelvisY, rig.TorsoX1, rig.PelvisY, new Brush(PartId.Pelvis, ForgeLayers.Legs(definition)));
            }

            // 3. Skirt of a robe (one piece with the torso) or a dress (separate colour).
            if (robe)
                PaintSkirt(canvas, rig, MaterialSlot.ClothPrimary, aLine: false);
            if (dress)
                PaintSkirt(canvas, rig, MaterialSlot.ClothSecondary, aLine: true);
            // 4. Torso, including the belly bulge.
            var torso = new Brush(PartId.Torso, outfit.style == OutfitStyle.Exposed ? MaterialSlot.Skin : MaterialSlot.ClothPrimary);
            for (int y = rig.TorsoY0; y <= rig.TorsoY1; y++)
                canvas.FillRect(rig.TorsoLeft(y), y, rig.TorsoRight(y), y, torso);
            // 5. Belt and strap sit on the torso layer.
            if (outfit.belt)
            {
                int y = rig.TorsoY1;
                canvas.FillRect(rig.TorsoLeft(y), y, rig.TorsoRight(y), y, new Brush(PartId.Torso, MaterialSlot.Leather));
            }

            if (outfit.strap && rig.TorsoY1 - rig.TorsoY0 >= 2)
            {
                // Baldric from the near shoulder down to the far hip.
                var strap = new Brush(PartId.Torso, MaterialSlot.Leather);
                if (rig.NearOnRight) // seen from behind, the right shoulder is on the right
                    canvas.DrawLine(rig.TorsoX1 - 1, rig.TorsoY0, rig.TorsoLeft(rig.TorsoY1 - 1), rig.TorsoY1 - 1, strap);
                else
                    canvas.DrawLine(rig.TorsoX0 + 1, rig.TorsoY0, rig.TorsoRight(rig.TorsoY1 - 1), rig.TorsoY1 - 1, strap);
            }

            // 6. Near arm, in front of the torso.
            var nearSleeve = new Brush(PartId.NearArm, MaterialSlot.ClothPrimary);
            if (paintLimbs && anatomy.musculature > 0)
                canvas.FillRoundedRect(rig.NearArmX0, rig.ArmY0, rig.NearArmX1, rig.HandY - 1, nearSleeve, rig.NearArmX1 > rig.NearArmX0 ? 1 : 0, 0, 0, 0);
            if (paintLimbs)
                canvas.FillRect(rig.NearArmX0, rig.HandY, rig.NearArmX1, rig.HandY, nearSleeve.WithMaterial(MaterialSlot.Skin));
        }

        /// <summary>Post-shading details that must keep exact colours (they are not re-lit).</summary>
        public static void PaintDetails(PartCanvas canvas, CharacterRig rig, CharacterDefinition definition)
        {
            OutfitParameters outfit = definition.outfit;
            PaintOutfitDetails(canvas, rig, outfit);
            // The throat and the buckle face the camera in the 3/4 front view (behind the face column) and square on (centred).
            int front = rig.Frontal ? (rig.HeadX0 + rig.HeadX1) / 2 : rig.HeadX1 - 2;
            if (outfit.neckline != Neckline.Closed && rig.FaceVisible)
            {
                int x = front;
                if (canvas.MaterialAt(x, rig.TorsoY0) == MaterialSlot.ClothPrimary)
                    canvas.Plot(x, rig.TorsoY0, new Brush(PartId.Torso, MaterialSlot.Skin, 0, true));
                if (outfit.neckline == Neckline.Wrap)
                {
                    // Cross-over tunic: the front flap's edge runs diagonally from the neck to the front hem.
                    for (int i = 1; rig.TorsoY0 + i <= rig.TorsoY1; i++)
                    {
                        int fx = x + i - 1, fy = rig.TorsoY0 + i;
                        if (fx > rig.TorsoRight(fy))
                            break;
                        if (canvas.PartAt(fx, fy) == PartId.Torso && canvas.MaterialAt(fx, fy) == MaterialSlot.ClothPrimary)
                            canvas.SetShade(fx, fy, -1, true);
                    }
                }
            }

            if (outfit.belt && rig.FaceVisible)
            {
                int x = front;
                if (canvas.MaterialAt(x, rig.TorsoY1) == MaterialSlot.Leather)
                    canvas.Plot(x, rig.TorsoY1, new Brush(PartId.Torso, MaterialSlot.Accent, 0, true));
            }
        }

        public static bool IsLong(OutfitStyle style) => style == OutfitStyle.CivilianDress || style == OutfitStyle.MysticRobe;
        /// <summary>Trouser cloth: one-piece suits (jumpsuit, EVA suit, flight suit) use their main cloth for the legs.</summary>
        public static MaterialSlot LegMaterial(OutfitParameters outfit) => outfit != null && (outfit.style == OutfitStyle.Jumpsuit || outfit.style == OutfitStyle.EVASuit || outfit.style == OutfitStyle.FlightSuit) ? MaterialSlot.ClothPrimary : MaterialSlot.ClothSecondary;
        private static void PaintOutfitDetails(PartCanvas c, CharacterRig r, OutfitParameters o)
        {
            if ((int)o.style <= (int)OutfitStyle.CivilianDress)
                return;
            var secondary = new Brush(PartId.Torso, MaterialSlot.ClothSecondary);
            var accent = new Brush(PartId.Torso, MaterialSlot.Accent, 0, true);
            int l = r.TorsoX0, rr = r.TorsoX1, t = r.TorsoY0, b = r.TorsoY1, mid = r.AnchorX;
            // Closures, pockets, lapels and badges are on the front of the garment: the views from behind show the
            // back of it (yokes, hems, coat tails, textures) instead.
            bool front = r.FaceVisible;
            switch (o.style)
            {
                case OutfitStyle.QuiltedJacket:
                    for (int y = t; y <= b; y++)
                        for (int x = l; x <= rr; x++)
                            if ((x + y) % 3 == 0)
                                c.Plot(x, y, secondary);
                    if (front)
                        c.DrawLine(mid, t, mid, b, accent);
                    break;
                case OutfitStyle.CombatShirt:
                    c.FillRect(mid - 2, t, mid + 2, r.PelvisY + 2, secondary);
                    c.DrawLine(mid - 2, r.PelvisY + 2, mid + 2, r.PelvisY + 2, accent);
                    if (front)
                        c.Plot(mid, t + 1, accent);
                    break;
                case OutfitStyle.DressUniform:
                    c.FillRect(l, t, rr, t + 1, secondary);
                    if (front)
                        c.DrawLine(mid, t + 1, mid, b, accent);
                    c.Plot(l, b, accent);
                    c.Plot(rr, b, accent);
                    break;
                case OutfitStyle.LeatherJacket:
                    c.FillRect(l, t, l + 1, r.PelvisY + 2, secondary);
                    c.FillRect(rr - 1, t, rr, r.PelvisY + 2, secondary);
                    if (front)
                    {
                        c.DrawLine(l, t, mid, t + 2, accent);
                        c.DrawLine(rr, t, mid, t + 2, accent);
                        c.Plot(rr - 1, b, accent);
                    }
                    else
                        c.FillRect(l, t, rr, t, secondary); // collar
                    break;
                case OutfitStyle.WinterCoat:
                case OutfitStyle.Greatcoat:
                    if (front)
                    {
                        c.FillRect(l, r.PelvisY, mid - 1, r.Ground - 2, new Brush(PartId.Skirt, MaterialSlot.ClothSecondary));
                        c.FillRect(mid + 1, r.PelvisY, rr, r.Ground - 2, new Brush(PartId.Skirt, MaterialSlot.ClothSecondary));
                        for (int y = t; y <= b; y += 2)
                        {
                            c.Plot(mid - 1, y, accent);
                            c.Plot(mid + 1, y, accent);
                        }
                    }
                    else
                        c.FillRect(l, r.PelvisY, rr, r.Ground - 2, new Brush(PartId.Skirt, MaterialSlot.ClothSecondary)); // closed at the back

                    break;
                case OutfitStyle.CamouflageUniform:
                    for (int y = t; y <= b; y++)
                        for (int x = l; x <= rr; x++)
                            if (((x * 3 + y * 5) % 7) < 3)
                                c.Plot(x, y, secondary);
                    if (front)
                        c.DrawLine(mid, t, mid, b, new Brush(PartId.Torso, MaterialSlot.Leather));
                    break;
                case OutfitStyle.Kilt:
                    c.FillRect(l - 1, r.PelvisY, rr + 1, r.PelvisY + 2, secondary);
                    for (int x = l; x <= rr; x += 2)
                        c.DrawLine(x, r.PelvisY, x, r.PelvisY + 2, accent);
                    break;
                case OutfitStyle.Bodysuit:
                    // Panel seams and a glossy collar line.
                    c.DrawLine(mid, t + 1, mid, b, secondary);
                    c.DrawLine(l, t + 1, rr, t + 1, secondary);
                    if (front)
                        c.Plot(rr, t, accent);
                    break;
                case OutfitStyle.CropJacket:
                    // Open front: the chest shows between the lapels.
                    if (front)
                    {
                        for (int y = t; y < b; y++)
                            for (int x = mid + 1; x < r.TorsoRight(y); x++)
                                c.Plot(x, y, new Brush(PartId.Torso, MaterialSlot.Skin));
                        c.DrawLine(mid, t, mid, b - 1, accent);
                    }

                    c.FillRect(l, b, rr, b, secondary);
                    break;
                case OutfitStyle.HighCollarCoat:
                    if (front)
                    {
                        c.FillRect(l, r.PelvisY, mid - 1, r.Ground - 2, new Brush(PartId.Skirt, MaterialSlot.ClothPrimary));
                        c.FillRect(mid + 1, r.PelvisY, rr, r.Ground - 2, new Brush(PartId.Skirt, MaterialSlot.ClothPrimary));
                    }
                    else
                        c.FillRect(l, r.PelvisY, rr, r.Ground - 2, new Brush(PartId.Skirt, MaterialSlot.ClothPrimary));
                    // The collar rises behind the head: at the back edge in 3/4, all around it square on.
                    if (r.Frontal)
                        c.FillRect(l, t - 2, rr, t - 1, new Brush(PartId.Torso, MaterialSlot.ClothSecondary));
                    else if (r.View == ViewAngle.ThreeQuarterBack)
                        c.FillRect(l - 1, t - 3, rr - 2, t - 1, new Brush(PartId.Torso, MaterialSlot.ClothSecondary));
                    else
                        c.FillRect(l - 1, t - 3, l + 1, t - 1, new Brush(PartId.Torso, MaterialSlot.ClothSecondary));
                    if (front)
                    {
                        c.DrawLine(mid, t, mid, b, secondary);
                        c.Plot(mid + 1, t + 1, accent);
                    }

                    break;
                case OutfitStyle.WorkShirt:
                    if (front)
                    {
                        c.DrawLine(l, t, rr, b, secondary);
                        c.FillRect(rr - 1, t + 1, rr, t + 2, secondary);
                        c.Plot(mid, t, accent);
                    }
                    else
                        c.FillRect(l, t, rr, t, secondary); // yoke
                    break;
                case OutfitStyle.Shirt:
                    if (front)
                    {
                        c.DrawLine(mid, t, mid, b, secondary);
                        c.Plot(mid - 1, t, accent);
                        c.Plot(mid + 1, t, accent);
                    }

                    break;
                case OutfitStyle.Waistcoat:
                    if (front)
                    {
                        c.FillRect(l, t, mid - 2, b, secondary);
                        c.FillRect(mid + 1, t, rr, b, secondary);
                    }
                    else
                        c.FillRect(l, t, rr, b, secondary); // the satin back
                    break;
                case OutfitStyle.FieldJacket:
                case OutfitStyle.OfficerCoat:
                    c.FillRect(l - 1, b, l + 1, r.PelvisY + 1, secondary);
                    c.FillRect(rr - 1, b, rr + 1, r.PelvisY + 1, secondary);
                    c.DrawLine(mid, t, mid, b, secondary); // the front closure or the back seam
                    if (front)
                    {
                        for (int y = t; y <= b; y += 2)
                            c.Plot(mid + 1, y, accent);
                        if (o.style == OutfitStyle.OfficerCoat)
                        {
                            c.DrawLine(l, t, mid - 1, t + 1, accent);
                            c.DrawLine(rr, t, mid + 1, t + 1, accent);
                        }
                    }

                    break;
                case OutfitStyle.WorkApron:
                    if (front)
                    {
                        c.FillRect(mid - 2, t + 1, mid + 2, r.PelvisY + 1, secondary);
                        c.DrawLine(mid - 1, t, mid + 1, t, accent);
                    }
                    else
                        c.DrawLine(l, b - 1, rr, b - 1, secondary); // the ties
                    break;
                case OutfitStyle.Overalls:
                    if (front)
                        c.FillRect(l + 1, t + 1, rr - 1, b, secondary);
                    c.DrawLine(l + 1, t, l + 1, b, secondary);
                    c.DrawLine(rr - 1, t, rr - 1, b, secondary);
                    if (front)
                    {
                        c.Plot(l + 1, t + 1, accent);
                        c.Plot(rr - 1, t + 1, accent);
                    }

                    break;
                case OutfitStyle.TrenchCoat:
                    c.DrawLine(l, t + 1, rr, t + 1, secondary);
                    c.DrawLine(mid + 1, b, mid + 1, r.PelvisY + 1, accent); // the front closure or the back vent
                    break;
                case OutfitStyle.Raincoat:
                    if (front)
                        c.DrawLine(mid, t, mid, r.PelvisY + 1, accent);
                    for (int y = r.PelvisY; y < r.Ground; y += 2)
                        c.Plot(l + 1, y, accent);
                    break;
                case OutfitStyle.Fatigues:
                    if (front)
                        c.DrawLine(l, t, rr, b, secondary);
                    c.FillRect(l, b, l + 2, b, accent);
                    break;
                case OutfitStyle.Duster:
                {
                    // Long coat split at the back and front, with a short shoulder cape.
                    var coat = new Brush(PartId.Skirt, MaterialSlot.ClothPrimary);
                    c.FillRect(l - 1, r.PelvisY, mid - 1, r.Ground - 1, coat);
                    c.FillRect(mid + 1, r.PelvisY, rr, r.Ground - 2, coat);
                    c.FillRect(l - 1, t, rr, t + 1, new Brush(PartId.Torso, MaterialSlot.ClothPrimary, 1));
                    c.DrawLine(l - 1, t + 1, rr, t + 1, new Brush(PartId.Torso, MaterialSlot.ClothPrimary, -1, true));
                    c.DrawLine(mid, t + 2, mid, b, secondary);
                    break;
                }
                case OutfitStyle.Poncho:
                {
                    // Wide cloth from the collar, ending in a fringe below the waist.
                    var poncho = new Brush(PartId.Torso, MaterialSlot.ClothPrimary);
                    for (int y = t; y <= b; y++)
                    {
                        int grow = System.Math.Min(2, y - t + 1);
                        c.FillRect(r.TorsoLeft(y) - grow, y, r.TorsoRight(y) + grow, y, poncho);
                    }
                    for (int x = l - 2; x <= rr + 2; x++)
                        if (((x - l) & 1) == 0)
                            c.Plot(x, b + 1, new Brush(PartId.Skirt, MaterialSlot.ClothPrimary, -1, true));
                    c.DrawLine(l - 1, t + 2, rr + 1, t + 2, secondary);
                    if (front)
                        c.Plot(mid, t, accent);
                    break;
                }
                case OutfitStyle.Rags:
                {
                    // Layered cloth: a wrap across the chest and strips hanging below the hips.
                    c.DrawLine(l, t + 1, rr, b - 1, secondary);
                    c.DrawLine(l, t, l + 1, t, secondary);
                    for (int x = l, i = 0; x <= rr; x += 2, i++)
                    {
                        int length = 1 + (i * 5 + 2) % 3;
                        c.DrawLine(x, r.PelvisY, x, r.PelvisY + length, new Brush(PartId.Skirt, i % 2 == 0 ? MaterialSlot.ClothPrimary : MaterialSlot.ClothSecondary));
                    }
                    break;
                }
                case OutfitStyle.Jumpsuit:
                    // Zip, chest pocket and a name tag; the legs are the same cloth (see the leg painters).
                    if (front)
                    {
                        c.DrawLine(mid, t, mid, b, accent.WithShade(-1));
                        c.FillRect(rr - 1, t + 1, rr, t + 2, secondary);
                        c.Plot(l + 1, t + 1, accent);
                    }

                    break;
                case OutfitStyle.EVASuit:
                {
                    // Neck seal, ribbed waist and a chest control panel.
                    c.DrawLine(l, t, rr, t, accent.WithShade(-1));
                    for (int y = t + 2; y <= b; y += 2)
                        c.DrawLine(l, y, rr, y, new Brush(PartId.Torso, MaterialSlot.ClothPrimary, -1, true));
                    if (front)
                    {
                        c.FillRect(rr - 2, t + 1, rr - 1, t + 2, secondary);
                        c.Plot(rr - 1, t + 1, accent);
                    }

                    break;
                }
                case OutfitStyle.FlightSuit:
                    if (front)
                    {
                        c.DrawLine(mid, t, mid + 1, b, accent.WithShade(-1));   // diagonal zip
                        c.FillRect(rr - 1, t + 2, rr, t + 2, secondary);         // chest pocket
                    }

                    c.FillRect(l, t + 1, l + 1, t + 1, secondary);           // sleeve patch
                    break;
                case OutfitStyle.CrewUniform:
                    c.FillRect(l, t, rr, t, secondary);                      // shoulder yoke
                    c.Plot(l, t + 1, secondary);
                    if (front)
                    {
                        c.Plot(rr - 1, t + 1, accent);                           // rank bar
                        c.Plot(rr - 2, t + 1, accent.WithShade(-1));
                    }

                    break;
                case OutfitStyle.OfficerTunic:
                    if (front)
                    {
                        c.FillRect(mid, t, rr, t, secondary);                    // high collar
                        c.DrawLine(mid, t + 1, rr, b - 1, accent);               // piped diagonal closure
                    }
                    else
                        c.FillRect(l, t, rr, t, secondary);                      // the back of the collar
                    c.FillRect(l - 1, b, l + 1, r.PelvisY + 1, new Brush(PartId.Skirt, MaterialSlot.ClothPrimary));
                    c.Plot(l, t, accent);                                    // shoulder board
                    break;
                case OutfitStyle.MysticRobe:
                    c.DrawLine(l, t, rr, b, secondary);                      // sash
                    c.DrawLine(l + 1, t, rr, b - 1, secondary.WithShade(1));
                    for (int x = l - 1; x <= rr + 1; x++)
                        if (c.PartAt(x, r.Ground) == PartId.Skirt) c.Plot(x, r.Ground, new Brush(PartId.Skirt, MaterialSlot.ClothSecondary, -1, true));
                    c.DrawLine(l, t, l + 2, t, new Brush(PartId.Torso, MaterialSlot.ClothPrimary, 1, true)); // hood fold
                    break;
                case OutfitStyle.SailorUniform:
                    if (front)
                    {
                        c.FillRect(mid - 2, t, mid + 2, r.PelvisY + 1, secondary);
                        c.DrawLine(mid, t, mid, b, accent);
                        c.DrawLine(mid - 1, t + 1, mid + 1, t + 1, accent);
                    }
                    else
                        c.FillRect(l, t, rr, t + 2, secondary);              // the square sailor collar
                    break;
            }
        }

        private static void PaintLeg(PartCanvas canvas, CharacterRig rig, PartId part, int x0, bool shoes)
        {
            int x1 = x0 + rig.LegWidth - 1;
            canvas.FillRect(x0, rig.LegY0, x1, rig.Ground, new Brush(part, MaterialSlot.ClothSecondary));
            if (shoes)
                canvas.FillRect(x0, rig.Ground, x1, rig.Ground, new Brush(part, MaterialSlot.Leather));
        }

        /// <param name = "aLine">True for a dress: widens towards the back row by row and flares forward at the
        /// hem. False for a robe: straight, with the back of the hem kicked out by one pixel.</param>
        private static void PaintSkirt(PartCanvas canvas, CharacterRig rig, MaterialSlot material, bool aLine)
        {
            var skirt = new Brush(PartId.Skirt, material);
            int rows = rig.Ground - rig.PelvisY + 1;
            for (int i = 0; i < rows; i++)
            {
                int y = rig.PelvisY + i;
                int fromBottom = rows - 1 - i;
                int backFlare = aLine ? System.Math.Min(2, (i + 1) / 2) : (fromBottom < 2 ? 1 : 0);
                int frontFlare = aLine && fromBottom == 0 ? 1 : 0;
                int left = rig.TorsoLeft(rig.TorsoY1) - backFlare;
                int right = rig.TorsoRight(rig.TorsoY1) + frontFlare;
                canvas.FillRect(left, y, right, y, skirt);
            }
        }
    }
}

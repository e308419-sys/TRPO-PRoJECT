// Copyright (c) 2026 Lucasoft Arts.
namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Rule-based lighting for tiny sprites:
    ///  1. Back-edge rule: a pixel whose neighbour towards the back belongs to another part (or is empty)
    ///     faces away from the light and takes the shadow tone. This produces the 1 px shadow columns on the
    ///     back of faces, robes and sleeves, and the separation line between an arm and the torso.
    ///  2. Reload-shadow rule: a pixel directly below an overhanging part that is in front of it (hair over the
    ///     forehead, head over the collar, beard over the chest) takes the shadow tone.
    /// Pixels whose shade was locked by a painter (hair, beard texture, face details) are left untouched.
    /// Characters are always painted facing right and mirrored afterwards, so the light follows the facing.
    /// </summary>
    public static class ShadingPass
    {
        public static void Apply(PartCanvas canvas, StyleProfile style)
        {
            int towardBack = style.lightFromFront ? -1 : 1;
            for (int y = 0; y < canvas.Height; y++)
            {
                for (int x = 0; x < canvas.Width; x++)
                {
                    PartId part = canvas.PartAt(x, y);
                    if (part == PartId.None || part == PartId.Detail || canvas.IsLocked(x, y))
                        continue;
                    int painted = canvas.ShadeAt(x, y);
                    int rule = 0;
                    if (style.backEdgeShading && UsesBackEdge(part) && canvas.PartAt(x + towardBack, y) != part)
                        rule = -1;
                    if (style.castShadows && ReceivesCastShadow(part))
                    {
                        PartId above = canvas.PartAt(x, y - 1);
                        if (above != part && IsCaster(above) && above > part)
                            rule = -1;
                    }

                    int shade = painted < rule ? painted : rule;
                    if (painted > 0 && rule == 0)
                        shade = painted; // keep painted highlights in lit areas
                    canvas.SetShade(x, y, shade, false);
                }
            }
        }

        private static bool UsesBackEdge(PartId part)
        {
            switch (part)
            {
                case PartId.Head:
                case PartId.Torso:
                case PartId.NearArm:
                case PartId.FarArm:
                case PartId.NearLeg:
                case PartId.FarLeg:
                case PartId.Pelvis:
                case PartId.Skirt:
                    return true;
                default:
                    return false;
            }
        }

        private static bool ReceivesCastShadow(PartId part)
        {
            switch (part)
            {
                case PartId.Head:
                case PartId.Torso:
                case PartId.NearArm:
                case PartId.FarArm:
                case PartId.Skirt:
                case PartId.Pelvis:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsCaster(PartId part)
        {
            switch (part)
            {
                case PartId.Hair:
                case PartId.Head:
                case PartId.Beard:
                case PartId.LongHair:
                    return true;
                default:
                    return false;
            }
        }
    }
}

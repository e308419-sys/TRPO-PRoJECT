// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Body parts in back-to-front order. The numeric order IS the z-order: a higher value is in front of a
    /// lower one (used by the cast-shadow rule). Characters are painted facing right in 3/4 view, so the
    /// "near" limbs (closer to the viewer) are on the left of the sprite and the "far" limbs on the right,
    /// exactly like the near eye (2 px) and far eye (1 px) of the default face layout.
    /// </summary>
    public enum PartId : byte
    {
        None = 0,
        FarArm,
        FarLeg,
        NearLeg,
        Pelvis,
        Skirt,
        Torso,
        NearArm,
        LongHair,
        /// <summary>The ear on the far side of the head: behind the skull, only its tip shows.</summary>
        FarEar,
        Head,
        Beard,
        Hair,
        /// <summary>The ear facing the viewer: pokes out through the hair.</summary>
        NearEar,
        Detail,
        Armor,
        Helmet,
        Weapon,
        Shield,
    }

    /// <summary>Which base colour (and ramp settings) a pixel is shaded with.</summary>
    public enum MaterialSlot : ushort
    {
        None = 0,
        Skin,
        Hair,
        Beard,
        Eye,
        ClothPrimary,
        ClothSecondary,
        Leather,
        Accent,
        /// <summary>Teeth, tusks and the highlight in big eyes.</summary>
        Tooth,
        /// <summary>War paint, tattoos, spots, fins and crests (the definition's marking colour).</summary>
        Marking,
        /// <summary>Rosy tone derived from the skin: blush, bulb noses, scars.</summary>
        Blush,
        /// <summary>Holes and very dark details (eye sockets, eyepatch, bullet holes): always the outline colour.</summary>
        Void,
        EquipmentMetal,
        EquipmentWood,
        EquipmentLeather,
        EquipmentTrim,
        WeaponMetal,
        WeaponWood,
        WeaponLeather,
        WeaponTrim,
        ShieldMetal,
        ShieldWood,
        ShieldLeather,
        ShieldTrim,
        HelmetMetal,
        HelmetWood,
        HelmetLeather,
        HelmetTrim,
        ArmorMetal,
        ArmorWood,
        ArmorLeather,
        ArmorTrim,
        AccessoryMetal,
        AccessoryWood,
        AccessoryLeather,
        AccessoryTrim,
        /// <summary>Prosthesis shell (the prosthetics quality material).</summary>
        ProstheticMetal,
        /// <summary>Prosthesis joints, hinges and straps.</summary>
        ProstheticJoint,
        /// <summary>Glass: goggle and gas-mask lenses, optics, scopes. A plain colour, not a light source.</summary>
        Lens,
        /// <summary>Scorch marks, blast soot and heat bluing on worn plating.</summary>
        Scorch,
        /// <summary>Dirt, dust and grease.</summary>
        Grime,
        /// <summary>Sealant tape and cloth wraps on jury-rigged gear and patched suits.</summary>
        Tape,
        /// <summary>Wire, cord and rope lashings.</summary>
        Cord,
        /// <summary>Sewn patches on cloth and leather.</summary>
        Patch,
        /// <summary>Old paint on scrap panels (road signs, car doors, barrels).</summary>
        ScrapPaint,
        /// <summary>Mutated skin: blotches, peeling and scales (derived from the skin).</summary>
        MutantSkin,
        /// <summary>Growths and swollen tissue.</summary>
        MutantFlesh,
        /// <summary>Radiant lesions and mutant glands: a saturated colour, not a light source.</summary>
        Lesion,
        /// <summary>Claws, spines and horn stubs.</summary>
        Bone,
        // ---- Space Empire (1.0): light sources. Shade is light intensity: -2 off ... +2 hottest. ----
        /// <summary>Main glow (space glow colour): suit lights, visor HUDs, cores, android eyes.</summary>
        Glow,
        /// <summary>Accent glow (space accent colour): secondary lights and HUD read-outs.</summary>
        AccentGlow,
        /// <summary>Weapon light (weapon glow colour): energy blades, emitters, power cells, shield fields.</summary>
        BladeGlow,
        /// <summary>Life-support status light: green, amber or red from the accessories' condition.</summary>
        StatusGlow,
        // ---- Space Empire (1.0): surfaces ----
        /// <summary>Reflective visor glass (visor tint). Not a light source.</summary>
        Visor,
        /// <summary>Clear helmet glass: dome bubbles and viewports.</summary>
        Glass,
        /// <summary>Faction insignia emblem.</summary>
        Insignia,
        /// <summary>Faction insignia field (background).</summary>
        InsigniaBack,
        /// <summary>Droid chassis plating (replaces skin on droids).</summary>
        Chassis,
        /// <summary>Droid joints, grilles and seams.</summary>
        ChassisJoint,
        // ---- Zombie layer (1.0 RC2) ----
        /// <summary>Fresh blood (the zombie layer's blood colour).</summary>
        Blood,
        /// <summary>Old, dried blood on skin, clothes and gear.</summary>
        DriedBlood,
        /// <summary>Rot patches on corpse skin.</summary>
        Rot,
        /// <summary>Open flesh: bites, torn cheeks, raw spots.</summary>
        Wound,
        /// <summary>Dark veins under turning skin.</summary>
        Vein,
        /// <summary>Bandages over a bite.</summary>
        Bandage,
    }

    /// <summary>What a shape paints: part id, material and an optional fixed shade.</summary>
    public readonly struct Brush
    {
        public readonly PartId Part;
        public readonly MaterialSlot Material;
        public readonly sbyte Shade;
        public readonly bool LockShade;
        public Brush(PartId part, MaterialSlot material, int shade = 0, bool lockShade = false)
        {
            Part = part;
            Material = material;
            Shade = (sbyte)shade;
            LockShade = lockShade;
        }

        public Brush WithShade(int shade) => new Brush(Part, Material, shade, true);
        public Brush WithMaterial(MaterialSlot material) => new Brush(Part, material, Shade, LockShade);
    }

    /// <summary>
    /// The intermediate "material map" of a character: every pixel knows which part it belongs to,
    /// which material it uses and a shade offset (-2..+2). Shapes are rasterised here first; lighting,
    /// colour and outline are resolved afterwards by rule, which is what keeps every character consistent.
    /// Coordinates are integer pixels, origin top-left, y down.
    /// </summary>
    public sealed class PartCanvas
    {
        public readonly int Width;
        public readonly int Height;
        private readonly PartId[] _parts;
        private readonly MaterialSlot[] _materials;
        private readonly sbyte[] _shades;
        private readonly bool[] _locked;
        private readonly short[] _u;
        private readonly short[] _v;
        // Texture frame: local coordinates stored with every plotted pixel, so surface wear stays attached to
        // the part that carries it while that part moves, swings, rotates or falls.
        private int _frameX, _frameY;
        private double _axisX = 1, _axisY;
        /// <summary>
        /// Number of paint operations that landed outside the safe area (the 1 px border reserved for the
        /// outline, or off the canvas). Non-zero means the character does not fit and was clipped.
        /// </summary>
        public int ClippedPlots { get; private set; }

        public PartCanvas(int width, int height)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException(nameof(width));
            Width = width;
            Height = height;
            int n = width * height;
            _parts = new PartId[n];
            _materials = new MaterialSlot[n];
            _shades = new sbyte[n];
            _locked = new bool[n];
            _u = new short[n];
            _v = new short[n];
        }

        /// <summary>
        /// Sets the texture frame for the following paint operations: pixels record their position relative to
        /// (<paramref name = "originX"/>, <paramref name = "originY"/>) along the unit axis (dirX, dirY) and its
        /// perpendicular. Painters set it to a part's own anchor (shoulder, hip, hand) so surface wear is
        /// identical in every animation frame.
        /// </summary>
        public void SetFrame(int originX, int originY, double dirX = 1, double dirY = 0)
        {
            double length = Math.Sqrt(dirX * dirX + dirY * dirY);
            if (length < 1e-6)
            {
                dirX = 1;
                dirY = 0;
                length = 1;
            }

            _frameX = originX;
            _frameY = originY;
            _axisX = dirX / length;
            _axisY = dirY / length;
        }

        /// <summary>Frame from <paramref name = "x0"/>,<paramref name = "y0"/> towards <paramref name = "x1"/>,<paramref name = "y1"/> (limbs, blades).</summary>
        public void SetFrameAlong(int x0, int y0, int x1, int y1)
        {
            // Limbs: u runs along the limb (down = +), v across it, so an upright limb keeps canvas-like coordinates.
            double dx = x1 - x0, dy = y1 - y0;
            if (Math.Abs(dx) + Math.Abs(dy) < 1e-6)
                dy = 1;
            SetFrame(x0, y0, dy, -dx);
        }

        /// <summary>Back to canvas coordinates (u = x, v = y).</summary>
        public void ResetFrame() => SetFrame(0, 0);
        /// <summary>Texture coordinate across the part (canvas x for parts painted at rest).</summary>
        public int UAt(int x, int y) => InBounds(x, y) ? _u[y * Width + x] : 0;
        /// <summary>Texture coordinate along the part (canvas y for parts painted at rest).</summary>
        public int VAt(int x, int y) => InBounds(x, y) ? _v[y * Width + x] : 0;

        /// <summary>Copies one pixel with its part, material, shade and texture coordinates.</summary>
        public void CopyPixel(PartCanvas source, int sx, int sy, int x, int y)
        {
            if (source.IsEmpty(sx, sy))
                return;
            if (x < 1 || y < 1 || x > Width - 2 || y > Height - 2)
                ClippedPlots++;
            if (!InBounds(x, y))
                return;
            int s = sy * source.Width + sx, i = y * Width + x;
            _parts[i] = source._parts[s];
            _materials[i] = source._materials[s];
            _shades[i] = source._shades[s];
            _locked[i] = source._locked[s];
            _u[i] = source._u[s];
            _v[i] = source._v[s];
        }

        /// <summary>Changes only the material of a painted pixel (keeps part, shade and texture coordinates).</summary>
        public void SetMaterial(int x, int y, MaterialSlot material)
        {
            if (!InBounds(x, y) || _parts[y * Width + x] == PartId.None)
                return;
            _materials[y * Width + x] = material;
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        public PartId PartAt(int x, int y) => InBounds(x, y) ? _parts[y * Width + x] : PartId.None;
        public MaterialSlot MaterialAt(int x, int y) => InBounds(x, y) ? _materials[y * Width + x] : MaterialSlot.None;
        public int ShadeAt(int x, int y) => InBounds(x, y) ? _shades[y * Width + x] : 0;
        public bool IsLocked(int x, int y) => InBounds(x, y) && _locked[y * Width + x];
        public bool IsEmpty(int x, int y) => PartAt(x, y) == PartId.None;
        public bool Is(int x, int y, PartId part) => PartAt(x, y) == part;
        public void Plot(int x, int y, Brush brush)
        {
            if (x < 1 || y < 1 || x > Width - 2 || y > Height - 2)
                ClippedPlots++;
            if (!InBounds(x, y))
                return;
            int i = y * Width + x;
            _parts[i] = brush.Part;
            _materials[i] = brush.Material;
            _shades[i] = brush.Shade;
            _locked[i] = brush.LockShade;
            double lx = x - _frameX, ly = y - _frameY;
            // u across the axis' perpendicular, v along the axis: identity frame gives u = x, v = y.
            _u[i] = (short)Math.Round(lx * _axisX + ly * _axisY, MidpointRounding.AwayFromZero);
            _v[i] = (short)Math.Round(-lx * _axisY + ly * _axisX, MidpointRounding.AwayFromZero);
        }

        /// <summary>Paints only where the canvas already holds the given part (e.g. details on skin).</summary>
        public void PlotOver(int x, int y, PartId onlyOver, Brush brush)
        {
            if (PartAt(x, y) == onlyOver)
                Plot(x, y, brush);
        }

        public void SetShade(int x, int y, int shade, bool lockShade = true)
        {
            if (!InBounds(x, y))
                return;
            int i = y * Width + x;
            if (_parts[i] == PartId.None)
                return;
            _shades[i] = (sbyte)Math.Max(-2, Math.Min(2, shade));
            _locked[i] = lockShade;
        }

        public void Erase(int x, int y)
        {
            if (!InBounds(x, y))
                return;
            int i = y * Width + x;
            _parts[i] = PartId.None;
            _materials[i] = MaterialSlot.None;
            _shades[i] = 0;
            _locked[i] = false;
        }

        // ---- Primitives ---------------------------------------------------------------------------------
        /// <summary>Filled rectangle, inclusive corners in any order.</summary>
        public void FillRect(int x0, int y0, int x1, int y1, Brush brush)
        {
            if (x1 < x0)
            {
                int t = x0;
                x0 = x1;
                x1 = t;
            }

            if (y1 < y0)
            {
                int t = y0;
                y0 = y1;
                y1 = t;
            }

            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    Plot(x, y, brush);
        }

        /// <summary>
        /// Rectangle with individually trimmed corners. A trim of n removes a staircase of n pixels
        /// (1 = single corner pixel, 2 = a 2-1 step), the standard way to round small pixel shapes.
        /// </summary>
        public void FillRoundedRect(int x0, int y0, int x1, int y1, Brush brush, int topLeft, int topRight, int bottomLeft, int bottomRight)
        {
            for (int y = y0; y <= y1; y++)
            {
                int fromTop = y - y0;
                int fromBottom = y1 - y;
                int left = x0 + Math.Max(Trim(topLeft, fromTop), Trim(bottomLeft, fromBottom));
                int right = x1 - Math.Max(Trim(topRight, fromTop), Trim(bottomRight, fromBottom));
                for (int x = left; x <= right; x++)
                    Plot(x, y, brush);
            }
        }

        private static int Trim(int radius, int row) => row < radius ? radius - row : 0;
        /// <summary>Filled ellipse inside the inclusive box (x0,y0)-(x1,y1); exact for even and odd sizes.</summary>
        public void FillEllipse(int x0, int y0, int x1, int y1, Brush brush)
        {
            double cx = (x0 + x1) * 0.5, cy = (y0 + y1) * 0.5;
            double rx = (x1 - x0 + 1) * 0.5, ry = (y1 - y0 + 1) * 0.5;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    double dx = (x - cx) / rx, dy = (y - cy) / ry;
                    if (dx * dx + dy * dy <= 1.0 + 1e-9)
                        Plot(x, y, brush);
                }
        }

        /// <summary>Bresenham line (1 px thick, no gaps, no antialiasing).</summary>
        public void DrawLine(int x0, int y0, int x1, int y1, Brush brush)
        {
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                Plot(x0, y0, brush);
                if (x0 == x1 && y0 == y1)
                    break;
                int e2 = 2 * err;
                if (e2 >= dy)
                {
                    err += dy;
                    x0 += sx;
                }

                if (e2 <= dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }
    }
}

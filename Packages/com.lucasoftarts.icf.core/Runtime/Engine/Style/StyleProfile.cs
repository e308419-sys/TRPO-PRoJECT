// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    public enum OutlineMode
    {
        /// <summary>No outline pass.</summary>
        None,
        /// <summary>One outline colour around the whole silhouette (the default style).</summary>
        Uniform,
        /// <summary>"Sel-out": each outline pixel uses the darkest tone of the material it touches.</summary>
        Selective,
    }

    /// <summary>
    /// Rendering rules that define a visual style. Characters store only parameters; the style decides how
    /// those parameters become pixels. The defaults define consistent pixel-art proportions and shading
    /// (see Documentation/UserGuide.md). Several profiles can coexist; pass a different one to the
    /// renderer to restyle every character without touching the character data.
    /// </summary>
    [Serializable]
    public class StyleProfile
    {
        public string styleName = "Space Empire Pixel Style";
        [ForgeRange(16, 128)]
        public int canvasWidth = 32;
        [ForgeRange(16, 128)]
        public int canvasHeight = 32;
        public OutlineMode outlineMode = OutlineMode.Uniform;
        public PixelColor outlineColor = new PixelColor(0x22, 0x20, 0x21);
        /// <summary>False = 4-connected outline (rounded corners, as in the default style). True = 8-connected.</summary>
        public bool outlineDiagonals = false;
        /// <summary>Light comes from the direction the character faces (front-lit 3/4 view).</summary>
        public bool lightFromFront = true;
        /// <summary>Parts get a 1 px shadow on the edge that faces away from the light.</summary>
        public bool backEdgeShading = true;
        /// <summary>Hair, head and beard cast a 1 px shadow on whatever is directly below them.</summary>
        public bool castShadows = true;
        /// <summary>A shadow-toned skin row under each eye (lower lid), as in the default style faces.</summary>
        public bool underEyeShadow = true;
        /// <summary>Adds a highlight tone to the top of the hair. The default style uses two-tone hair (off).</summary>
        public bool hairHighlights = false;
        /// <summary>Short pixel arcs on melee attacks; baked into animation frames.</summary>
        public bool motionLines = true;
        /// <summary>The spark of the Cast slot.</summary>
        public bool castSparkles = true;
        public PixelColor castColor = new PixelColor(125, 210, 255, 255);
        public bool runDust = true;
        public bool walkDust = true;
        public bool rollDust = true;
        /// <summary>Ground-contact puffs on takeoff and landing.</summary>
        public bool jumpDust = true;
        /// <summary>Brief impact dust; the held final death frame stays clear.</summary>
        public bool deathDust = true;
        public PixelColor dustColor = PixelColor.FromHex("#B4AA94");
        public bool equipmentContactShadow = true;
        public PixelColor motionLineColor = PixelColor.FromHex("#D4DEDF");
        /// <summary>
        /// Readability rule: when hair, beard or eyes are perceptually too close to the skin colour, their
        /// lightness is pushed away from it (darker when possible) so features never melt into the face.
        /// </summary>
        public bool contrastGuard = true;
        /// <summary>Minimum OKLab distance between hair/beard and skin, in thousandths.</summary>
        [ForgeRange(0, 400)]
        public int minHairContrast = 120;
        /// <summary>Minimum OKLab distance between eyes and skin, in thousandths.</summary>
        [ForgeRange(0, 400)]
        public int minEyeContrast = 200;
        /// <summary>Teeth, tusks and eye highlights.</summary>
        public PixelColor toothColor = PixelColor.FromHex("#EFE7D2");
        /// <summary>How much redder than the skin blush, bulb noses and scars are (OKLCH chroma, thousandths).</summary>
        [ForgeRange(0, 150)]
        public int blushStrength = 55;
        /// <summary>Minimum OKLab distance between markings (paint, fins, spots) and skin, in thousandths.</summary>
        [ForgeRange(0, 400)]
        public int minMarkingContrast = 110;
        /// <summary>OKLCH hue that shadows drift towards (violet).</summary>
        [ForgeRange(0, 359)]
        public int shadowHue = 290;
        /// <summary>OKLCH hue that highlights drift towards (warm yellow).</summary>
        [ForgeRange(0, 359)]
        public int lightHue = 95;
        public RampSettings skinRamp = new RampSettings(70, 40, 8, 6, 88, 92);
        public RampSettings hairRamp = new RampSettings(120, 85, 25, 15, 82, 92);
        public RampSettings clothRamp = new RampSettings(140, 80, 22, 12, 75, 92);
        public RampSettings leatherRamp = new RampSettings(115, 75, 18, 12, 85, 92);
        public RampSettings metalRamp = new RampSettings(170, 110, 30, 25, 75, 60);
        public RampSettings eyeRamp = new RampSettings(110, 90, 15, 10, 85, 90);
        public RampSettings markingRamp = new RampSettings(120, 80, 20, 12, 80, 92);
        public static StyleProfile CreateDefault() => new StyleProfile();
        public StyleProfile Clone()
        {
            var copy = (StyleProfile)MemberwiseClone();
            copy.skinRamp = skinRamp.Clone();
            copy.hairRamp = hairRamp.Clone();
            copy.clothRamp = clothRamp.Clone();
            copy.leatherRamp = leatherRamp.Clone();
            copy.metalRamp = metalRamp.Clone();
            copy.eyeRamp = eyeRamp.Clone();
            copy.markingRamp = markingRamp.Clone();
            return copy;
        }

        /// <summary>Keeps values inside safe limits (inspector edits, old data, hand-written JSON).</summary>
        public void Clamp()
        {
            canvasWidth = Math.Max(16, Math.Min(128, canvasWidth));
            canvasHeight = Math.Max(16, Math.Min(128, canvasHeight));
            shadowHue = ((shadowHue % 360) + 360) % 360;
            lightHue = ((lightHue % 360) + 360) % 360;
            if (skinRamp == null)
                skinRamp = new RampSettings(70, 40, 8, 6, 88, 92);
            if (hairRamp == null)
                hairRamp = new RampSettings(120, 85, 25, 15, 82, 92);
            if (clothRamp == null)
                clothRamp = new RampSettings(140, 80, 22, 12, 75, 92);
            if (leatherRamp == null)
                leatherRamp = new RampSettings(115, 75, 18, 12, 85, 92);
            if (metalRamp == null)
                metalRamp = new RampSettings(170, 110, 30, 25, 75, 60);
            if (eyeRamp == null)
                eyeRamp = new RampSettings(110, 90, 15, 10, 85, 90);
            if (markingRamp == null)
                markingRamp = new RampSettings(120, 80, 20, 12, 80, 92);
        }
    }
}

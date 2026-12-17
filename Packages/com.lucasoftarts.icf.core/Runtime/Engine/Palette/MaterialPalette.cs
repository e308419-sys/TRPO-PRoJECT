// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>The shading ramps of one character: one <see cref = "ColorRamp"/> per <see cref = "MaterialSlot"/>.</summary>
    public sealed class MaterialPalette
    {
        /// <summary>
        /// Slots from here up belong to the themes: a layer sets its own in <see cref = "ForgeLayer.Palette"/>. Each theme
        /// has its own <see cref = "ThemeSlotSpan"/> slots, so a character wearing gear of several themes keeps every
        /// colour: the theme whose kinds are N001-N999 uses <c>FirstThemeSlot + N * ThemeSlotSpan</c> and the slots after
        /// it (Gunpowder 160, Modern 192, Wasteland 224, Ancient Armies 256, Fantasy 288, Vikings 320, Pirates 352).
        /// Unset slots shade like ClothSecondary.
        /// </summary>
        public const MaterialSlot FirstThemeSlot = (MaterialSlot)128;
        public const int ThemeSlotSpan = 32;
        /// <summary>Room for themes 0-27 (kinds up to 27999).</summary>
        public const int SlotCount = 1024;
        private readonly ColorRamp[] _ramps = new ColorRamp[SlotCount];
        public ColorRamp this[MaterialSlot slot] => _ramps[(int)slot] ?? _ramps[(int)MaterialSlot.ClothSecondary];

        /// <summary>Makes a material a light of the given colour (bright core, no dark shades).</summary>
        public void SetGlow(MaterialSlot slot, PixelColor color, double minL)
        {
            _ramps[(int)slot] = ColorRamp.Glow(color, minL);
            _lights[(int)slot] = true;
        }

        /// <summary>Sets a material's ramp as it is (a theme's own hand-made colours).</summary>
        public void SetRamp(MaterialSlot slot, ColorRamp ramp) => _ramps[(int)slot] = ramp;

        private readonly bool[] _lights = new bool[SlotCount];
        /// <summary>A light source: the Core glows, and any slot a theme made a light with <see cref = "SetGlow"/> (it goes to the emission mask).</summary>
        public bool IsLight(MaterialSlot slot) => CharacterAnimationRenderer.IsLight(slot) || _lights[(int)slot];
        public static MaterialPalette Build(CharacterDefinition definition, StyleProfile style)
        {
            AppearanceParameters look = definition.appearance;
            OutfitParameters outfit = definition.outfit;
            // Dark ramp steps must stay lighter than the outline, otherwise shapes merge with it.
            OkLab.Lch outline = OkLab.ToLch(style.outlineColor);
            double minL = outline.L + 0.035;
            PixelColor hair = look.hairColor, beard = look.beardColor, eye = look.eyeColor, marking = look.markingColor;
            if (style.contrastGuard)
            {
                double floor = outline.L + 0.06;
                hair = EnsureContrast(hair, look.skinColor, style.minHairContrast / 1000.0, floor);
                beard = EnsureContrast(beard, look.skinColor, style.minHairContrast / 1000.0, floor);
                eye = EnsureContrast(eye, look.skinColor, style.minEyeContrast / 1000.0, floor);
                marking = EnsureContrast(marking, look.skinColor, style.minMarkingContrast / 1000.0, floor);
            }

            var palette = new MaterialPalette();
            var quality = definition.quality ?? new GearQualitySet();
            var mutations = definition.mutations ?? new MutationParameters();
            var prosthetics = definition.prosthetics ?? new ProstheticParameters();
            var zombie = definition.zombie ?? new ZombieParameters();
            // The zombie layer: corpse pallor on the skin; clothes fade towards dust as they rot (0 for the living).
            PixelColor skin = InfectedSkin(look.skinColor, zombie);
            double fade = Infection.ClothDecay(definition) / 100.0 * 0.45;
            palette.Set(MaterialSlot.Skin, skin, style.skinRamp, style, minL);
            palette.Set(MaterialSlot.Hair, hair, style.hairRamp, style, minL);
            palette.Set(MaterialSlot.Beard, beard, style.hairRamp, style, minL);
            palette.Set(MaterialSlot.Eye, eye, style.eyeRamp, style, minL);
            // Clothing keeps the role's colours; poor material and low condition fade them towards dust.
            var cloth = quality.outfit ?? new GearQuality();
            palette.Set(MaterialSlot.ClothPrimary, Mix(Weather(outfit.primaryColor, cloth), DeadDust, fade), style.clothRamp, style, minL);
            palette.Set(MaterialSlot.ClothSecondary, Mix(Weather(outfit.secondaryColor, cloth), DeadDust, fade), style.clothRamp, style, minL);
            palette.Set(MaterialSlot.Leather, Mix(Weather(outfit.leatherColor, cloth), DeadDust, fade * 0.7), style.leatherRamp, style, minL);
            palette.Set(MaterialSlot.Accent, outfit.accentColor, style.metalRamp, style, minL);
            palette.Set(MaterialSlot.Tooth, style.toothColor, style.skinRamp, style, minL);
            palette.Set(MaterialSlot.Marking, zombie.pallor > 0 ? Mix(marking, skin, zombie.pallor / 100.0 * 0.5) : marking, style.markingRamp, style, minL);
            // A corpse has no rosy cheeks: the blush fades into the grey skin with the pallor.
            var blush = DeriveBlush(look.skinColor, style.blushStrength / 1000.0);
            if (zombie.pallor > 0)
                blush = Mix(DeriveBlush(skin, style.blushStrength / 1000.0), Mix(skin, PixelColor.FromHex("#4A3A44"), 0.25), zombie.pallor / 100.0);
            palette.Set(MaterialSlot.Blush, blush, style.skinRamp, style, minL);
            PixelColor voidColor = style.outlineColor;
            voidColor.a = 255;
            palette._ramps[(int)MaterialSlot.Void] = ColorRamp.Flat(voidColor);
            var gear = definition.equipment ?? new EquipmentParameters();
            palette.Set(MaterialSlot.EquipmentMetal, gear.metalColor, style.metalRamp, style, minL);
            palette.Set(MaterialSlot.EquipmentWood, gear.woodColor, style.leatherRamp, style, minL);
            palette.Set(MaterialSlot.EquipmentLeather, gear.leatherColor, style.leatherRamp, style, minL);
            palette.Set(MaterialSlot.EquipmentTrim, gear.trimColor, style.metalRamp, style, minL);
            palette.SetGear(MaterialSlot.WeaponMetal, gear.weaponColors, quality.weapon, style, minL);
            palette.SetGear(MaterialSlot.ShieldMetal, gear.shieldColors, quality.shield, style, minL);
            palette.SetGear(MaterialSlot.HelmetMetal, gear.helmetColors, quality.headwear, style, minL);
            palette.SetGear(MaterialSlot.ArmorMetal, gear.armorColors, quality.armor, style, minL);
            palette.SetGear(MaterialSlot.AccessoryMetal, gear.accessoryColors, quality.accessories, style, minL);
            var limb = GearMaterials.Get((quality.prosthetics ?? new GearQuality()).material);
            PixelColor limbMetal = prosthetics.customColors ? prosthetics.metalColor : limb.Metal;
            PixelColor limbJoint = prosthetics.customColors ? prosthetics.jointColor : Mix(limb.Soft, PixelColor.FromHex("#2A2420"), 0.45);
            palette.Set(MaterialSlot.ProstheticMetal, limbMetal, style.metalRamp, style, minL);
            palette.Set(MaterialSlot.ProstheticJoint, limbJoint, style.leatherRamp, style, minL);
            // Wear and construction materials.
            var pick = ForgeRandom.ForFeature(definition.variationSeed * 31 + quality.wearSeed, "wear-colours");
            palette.Set(MaterialSlot.Lens, PixelColor.FromHex("#7FB0A6"), style.eyeRamp, style, minL);
            palette.Set(MaterialSlot.Scorch, PixelColor.FromHex("#3E3532"), style.leatherRamp, style, minL);
            palette.Set(MaterialSlot.Grime, PixelColor.FromHex("#5A5248"), style.leatherRamp, style, minL);
            palette.Set(MaterialSlot.Tape, PixelColor.FromHex("#B8A447"), style.clothRamp, style, minL);
            palette.Set(MaterialSlot.Cord, PixelColor.FromHex("#857250"), style.leatherRamp, style, minL);
            palette.Set(MaterialSlot.Patch, pick.Pick(PatchColors), style.clothRamp, style, minL);
            palette.Set(MaterialSlot.ScrapPaint, pick.Pick(ScrapPaintColors), style.clothRamp, style, minL);
            palette.Set(MaterialSlot.MutantSkin, Mix(skin, mutations.fleshColor, 0.6), style.skinRamp, style, minL);
            palette.Set(MaterialSlot.MutantFlesh, mutations.fleshColor, style.skinRamp, style, minL);
            palette.Set(MaterialSlot.Lesion, mutations.lesionColor, style.markingRamp, style, minL);
            palette.Set(MaterialSlot.Bone, zombie.Any ? zombie.boneColor : PixelColor.FromHex("#D9CDB0"), style.skinRamp, style, minL);
            // The zombie layer.
            PixelColor blood = zombie.bloodColor;
            palette.Set(MaterialSlot.Blood, blood, style.markingRamp, style, minL);
            palette.Set(MaterialSlot.DriedBlood, Mix(blood, PixelColor.FromHex("#3A2420"), 0.45), style.leatherRamp, style, minL);
            palette.Set(MaterialSlot.Rot, Mix(Mix(zombie.corpseColor, PixelColor.FromHex("#4E5A34"), 0.55), PixelColor.FromHex("#5A4058"), 0.2), style.skinRamp, style, minL);
            palette.Set(MaterialSlot.Wound, Mix(blood, PixelColor.FromHex("#C86A6A"), 0.35), style.skinRamp, style, minL);
            palette.Set(MaterialSlot.Vein, Mix(skin, PixelColor.FromHex("#3A3A62"), 0.5), style.skinRamp, style, minL);
            palette.Set(MaterialSlot.Bandage, PixelColor.FromHex("#E2DED0"), style.clothRamp, style, minL);
            // Lights (any theme), then neutral defaults for the theme materials; the theme layers set their own.
            var glow = definition.glow ?? new GlowParameters();
            palette._ramps[(int)MaterialSlot.Glow] = ColorRamp.Glow(glow.glowColor, minL);
            palette._ramps[(int)MaterialSlot.AccentGlow] = ColorRamp.Glow(glow.accentColor, minL);
            palette._ramps[(int)MaterialSlot.BladeGlow] = ColorRamp.Glow(glow.weaponGlowColor, minL);
            palette._ramps[(int)MaterialSlot.StatusGlow] = ColorRamp.Glow(StatusColor((quality.accessories ?? new GearQuality()).condition), minL);
            palette.Set(MaterialSlot.Visor, PixelColor.FromHex("#3C4250"), style.metalRamp, style, minL);
            palette.Set(MaterialSlot.Glass, PixelColor.FromHex("#B9D8E6"), style.eyeRamp, style, minL);
            palette.Set(MaterialSlot.Insignia, PixelColor.FromHex("#E8D9A0"), style.metalRamp, style, minL);
            palette.Set(MaterialSlot.InsigniaBack, PixelColor.FromHex("#7A2430"), style.clothRamp, style, minL);
            palette.Set(MaterialSlot.Chassis, PixelColor.FromHex("#A9B1B8"), style.metalRamp, style, minL);
            palette.Set(MaterialSlot.ChassisJoint, PixelColor.FromHex("#3A404A"), style.leatherRamp, style, minL);
            foreach (var layer in ForgeCatalog.Layers(definition))
                layer.Palette(palette, definition, style, minL);
            return palette;
        }

        /// <summary>Status light colour from a condition: green from 60, amber from 30, red below.</summary>
        public static PixelColor StatusColor(int condition) =>
            PixelColor.FromHex(condition >= 60 ? "#5CFF8A" : condition >= 30 ? "#FFC23D" : "#FF4A3D");

        /// <summary>Skin colour after the zombie pallor (towards the corpse colour). Green orcs and grey aliens turn corpse-grey too.</summary>
        public static PixelColor InfectedSkin(PixelColor skin, ZombieParameters zombie)
        {
            if (zombie != null && zombie.pallor > 0)
                skin = Mix(skin, zombie.corpseColor, zombie.pallor / 100.0 * 0.85);
            return skin;
        }

        /// <summary>The colour rotting clothes fade towards.</summary>
        private static readonly PixelColor DeadDust = PixelColor.FromHex("#8E8676");

        /// <summary>Colours for sewn patches (picked per character with the wear seed).</summary>
        public static readonly PixelColor[] PatchColors =
        {
            PixelColor.FromHex("#8A6A4A"), PixelColor.FromHex("#5F6E5A"), PixelColor.FromHex("#7A4E4E"), PixelColor.FromHex("#5A6478"), PixelColor.FromHex("#9A8A62"),
        };

        /// <summary>Old paint on scrap panels: sign red, hazard yellow, teal, army green, sign blue.</summary>
        public static readonly PixelColor[] ScrapPaintColors =
        {
            PixelColor.FromHex("#B0442E"), PixelColor.FromHex("#C9A23A"), PixelColor.FromHex("#3E7A86"), PixelColor.FromHex("#4A6E46"), PixelColor.FromHex("#3E5E9A"),
        };

        private static readonly PixelColor Dust = PixelColor.FromHex("#A89A80");

        /// <summary>
        /// Sun and dust on clothing: low condition and poor material pull a colour towards dust and grey it out.
        /// Xenotech membrane keeps its colour longest.
        /// </summary>
        public static PixelColor Weather(PixelColor color, GearQuality q)
        {
            double materialFade = q.material == GearMaterial.Salvage ? 0.22 : q.material == GearMaterial.Colony ? 0.12 : q.material == GearMaterial.Xenotech ? 0.0 : 0.05;
            double t = Math.Min(0.5, materialFade + q.Damage * (q.material == GearMaterial.Xenotech ? 0.18 : 0.3));
            if (!q.Allows(WearKinds.Grime)) t = materialFade;
            return Mix(color, Dust, t);
        }

        /// <summary>Linear RGB mix, t = 0 returns <paramref name = "a"/>.</summary>
        public static PixelColor Mix(PixelColor a, PixelColor b, double t)
        {
            return new PixelColor((byte)Math.Round(a.r + (b.r - a.r) * t), (byte)Math.Round(a.g + (b.g - a.g) * t), (byte)Math.Round(a.b + (b.b - a.b) * t), 255);
        }

        /// <summary>
        /// Returns <paramref name = "color"/> adjusted so that its perceptual (OKLab) distance to
        /// <paramref name = "reference"/> is at least <paramref name = "minDistance"/>. Only lightness is changed,
        /// so hue and saturation choices survive. Prefers the side the colour is already on and falls back to
        /// the other side when that would get as dark as the outline or brighter than white.
        /// </summary>
        public static PixelColor EnsureContrast(PixelColor color, PixelColor reference, double minDistance, double floorL)
        {
            OkLab.ToLab(color, out double l1, out double a1, out double b1);
            OkLab.ToLab(reference, out double l2, out double a2, out double b2);
            double chromaDistanceSq = (a1 - a2) * (a1 - a2) + (b1 - b2) * (b1 - b2);
            double distance = Math.Sqrt((l1 - l2) * (l1 - l2) + chromaDistanceSq);
            if (distance >= minDistance)
                return color;
            const double ceilingL = 0.97;
            double neededL = Math.Sqrt(Math.Max(0.0, minDistance * minDistance - chromaDistanceSq));
            double darker = Math.Max(floorL, l2 - neededL);
            double lighter = Math.Min(ceilingL, l2 + neededL);
            double darkerReach = Math.Sqrt((l2 - darker) * (l2 - darker) + chromaDistanceSq);
            double lighterReach = Math.Sqrt((lighter - l2) * (lighter - l2) + chromaDistanceSq);
            // Stay on the colour's own side (dark hair stays dark) unless that side can barely separate it.
            // Near-ties go dark: darker features read better against skin and the outline.
            bool preferDarker = l1 <= l2 + 0.03;
            double target;
            if (preferDarker)
                target = darkerReach >= minDistance * 0.6 || lighterReach <= darkerReach ? darker : lighter;
            else
                target = lighterReach >= minDistance * 0.6 || darkerReach <= lighterReach ? lighter : darker;
            OkLab.Lch lch = OkLab.ToLch(color);
            lch.L = target;
            return OkLab.FromLch(lch, color.a);
        }

        /// <summary>Skin pushed towards red: slightly darker, more saturated, hue moved towards ~20 degrees.</summary>
        public static PixelColor DeriveBlush(PixelColor skin, double extraChroma)
        {
            OkLab.Lch lch = OkLab.ToLch(skin);
            lch.L -= 0.035;
            lch.C += extraChroma;
            lch.H = ColorRamp.ShiftHue(lch.H, 20.0, 35.0);
            return OkLab.FromLch(lch, 255);
        }

        /// <summary>
        /// Slot colours come from the slot's quality material (<see cref = "GearMaterials"/>); enabling the slot's own
        /// colours overrides them. Wear is applied on top in either case.
        /// </summary>
        private void SetGear(MaterialSlot first, EquipmentColors own, GearQuality quality, StyleProfile style, double minL)
        {
            bool use = own != null && own.useOwnColors;
            var swatch = GearMaterials.Get((quality ?? new GearQuality()).material);
            Set(first, use ? own.metal : swatch.Metal, style.metalRamp, style, minL);
            Set((MaterialSlot)((int)first + 1), use ? own.wood : swatch.Wood, style.leatherRamp, style, minL);
            Set((MaterialSlot)((int)first + 2), use ? own.leather : swatch.Soft, style.leatherRamp, style, minL);
            Set((MaterialSlot)((int)first + 3), use ? own.trim : swatch.Trim, style.metalRamp, style, minL);
        }

        /// <summary>Sets a material from a base colour (the ramp of shades is generated). Themes call it from <see cref = "ForgeLayer.Palette"/>.</summary>
        public void Set(MaterialSlot slot, PixelColor baseColor, RampSettings settings, StyleProfile style, double minL)
        {
            baseColor.a = 255;
            _ramps[(int)slot] = ColorRamp.Build(baseColor, settings, style.shadowHue, style.lightHue, minL);
        }
    }
}

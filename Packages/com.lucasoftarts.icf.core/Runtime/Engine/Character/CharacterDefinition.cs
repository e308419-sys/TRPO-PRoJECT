// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Collections.Generic;

namespace LucasoftArts.InfiniteCharacterForge
{
    // Enum values are serialized as integers by Unity and JSON: new members are only ever appended.
    /// <summary>The equipment role a character is generated for. Core: <see cref = "Commoner"/> (base clothes and a
    /// stick). Themes add their own roles as numbers above 100 and register a generator for them.</summary>
    public enum CharacterRole { Commoner = 0 }

    public enum Facing
    {
        Right,
        Left
    }

    /// <summary>Which side of the character the camera sees. With <see cref = "Facing"/> it gives six directions:
    /// Front (S), ThreeQuarterFront (SE/SW), ThreeQuarterBack (NE/NW), Back (N).</summary>
    public enum ViewAngle
    {
        ThreeQuarterFront,
        Front,
        Back,
        ThreeQuarterBack
    }

    public enum HairStyle
    {
        Bald,
        Cropped,
        Swept,
        Bowl,
        Long,
        Ponytail,
        Bun,
        Spiky,
        Curly,
        Mohawk,
        Topknot,
        Braids,
        Wild,
        Crest
    }

    public enum BeardStyle
    {
        None,
        Stubble,
        Mustache,
        Goatee,
        Short,
        Full,
        Long,
        Braided,
        Forked,
        Chops
    }

    public enum OutfitStyle
    {
        ServiceTunic,
        Greatcoat,
        CivilianDress,
        Shirt,
        Waistcoat,
        FieldJacket,
        WorkApron,
        TrenchCoat,
        Raincoat,
        OfficerCoat,
        Fatigues,
        SailorUniform,
        Overalls,
        QuiltedJacket,
        CombatShirt,
        DressUniform,
        LeatherJacket,
        WinterCoat,
        CamouflageUniform,
        Kilt,
        WorkShirt,
        /// <summary>Close-fitting suit with panel seams.</summary>
        Bodysuit,
        /// <summary>Short open jacket: the chest (and any chest hardware) shows between the lapels.</summary>
        CropJacket,
        /// <summary>No top: the torso shows skin (and any bolted plates or mutations).</summary>
        Exposed,
        /// <summary>Hooded long coat with a high collar.</summary>
        HighCollarCoat,
        // ---- Wasteland set (1.0) ----
        /// <summary>Long riding coat split at the back, with a shoulder cape.</summary>
        Duster,
        /// <summary>Wide cloth over the shoulders that hides the upper arms.</summary>
        Poncho,
        /// <summary>Layered torn cloth with strips hanging at the hem.</summary>
        Rags,
        /// <summary>One-piece work suit (trousers in the same cloth) with a zip and a chest pocket.</summary>
        Jumpsuit,
        // ---- Space Empire (1.0) ----
        /// <summary>Pressure suit: ribbed joints, a neck seal ring and a chest panel; legs in the same cloth.</summary>
        EVASuit,
        /// <summary>One-piece flight suit with harness straps and a sleeve patch; legs in the same cloth.</summary>
        FlightSuit,
        /// <summary>Ship's crew tunic with a coloured shoulder yoke and a rank bar.</summary>
        CrewUniform,
        /// <summary>High-collared officer tunic with piping and a closed diagonal front.</summary>
        OfficerTunic,
        /// <summary>Long robe with a wide sash and hanging sleeves (mystic orders).</summary>
        MysticRobe
    }

    public enum Neckline
    {
        Closed,
        VNeck,
        Wrap
    }

    /// <summary>The archetype a character was generated from. Informational only: the renderer never reads it.</summary>
    public enum CharacterRace
    {
        Human,
        Elf,
        Dwarf,
        Gnome,
        Goblin,
        Orc,
        Undead,
        Aquatic,
        /// <summary>Mutants (Brute, Husk). Any race can also carry the mutation layer.</summary>
        Mutant,
        /// <summary>Space Empire aliens (Greyling, Saurian, Insectoid, Cephalid, Felid, Lithoid).</summary>
        Alien
    }

    /// <summary>Silhouette of the skull.</summary>
    public enum HeadShape
    {
        /// <summary>Rounded top and back of the jaw (the default style).</summary>
        Oval,
        /// <summary>Square jaw.</summary>
        Square,
        /// <summary>Round crown and cheeks.</summary>
        Round,
        /// <summary>Narrow, pointed chin.</summary>
        Tapered,
        /// <summary>Heavy jaw with an underbite that sticks out at the front.</summary>
        Jaw,
        /// <summary>Large rounded cranium over a small pointed chin (greylings).</summary>
        Dome,
    }

    public enum EarStyle
    {
        /// <summary>No visible ears (hidden by hair, or none at all).</summary>
        None,
        /// <summary>Small rounded ear; long hair covers it.</summary>
        Round,
        /// <summary>Short pointed ear angled up and back.</summary>
        Pointed,
        /// <summary>Long ear swept steeply upwards (elves).</summary>
        Long,
        /// <summary>Large ear sticking out sideways; the far ear shows too (goblins).</summary>
        Wide,
        /// <summary>Ear hanging down and back.</summary>
        Droopy,
        /// <summary>Ribbed fin in the marking colour (aquatic folk).</summary>
        Fin,
    }

    public enum NoseStyle
    {
        /// <summary>No nose drawn (the default style).</summary>
        None,
        /// <summary>One shadow pixel between the eyes.</summary>
        Button,
        /// <summary>Spike sticking out of the face.</summary>
        Pointed,
        /// <summary>Long nose bending down at the tip.</summary>
        Hooked,
        /// <summary>Round rosy bulb.</summary>
        Bulb,
        /// <summary>Broad, flat nose.</summary>
        Flat,
        /// <summary>Nasal cavity of a skull.</summary>
        Hole,
    }

    public enum EyeStyle
    {
        /// <summary>Near eye 2x2, far eye 1x2 (the default style).</summary>
        Normal,
        /// <summary>Half-closed eyes under heavy lids.</summary>
        Narrow,
        /// <summary>Tall eyes with a highlight.</summary>
        Big,
        /// <summary>Bright eyes in shadowed sockets.</summary>
        Glowing,
        /// <summary>Dark sockets with a glowing pupil (skulls).</summary>
        Hollow,
        /// <summary>Large glossy black almond eyes with a single highlight.</summary>
        Almond,
        /// <summary>Faceted compound eyes in the eye colour (insectoids).</summary>
        Compound,
    }

    /// <summary>Individual details painted on the face. Any combination is allowed.</summary>
    [Flags]
    public enum FaceFeature
    {
        None = 0,
        Freckles = 1 << 0,
        Blush = 1 << 1,
        Scar = 1 << 2,
        Eyepatch = 1 << 3,
        Warts = 1 << 4,
        WarPaint = 1 << 5,
        Stitches = 1 << 6,
        Gills = 1 << 7,
        Spots = 1 << 8,
        Earring = 1 << 9,
        Tusks = 1 << 10,
        Fangs = 1 << 11,
        Grin = 1 << 12,
        HeavyBrow = 1 << 13,
        Tattoo = 1 << 14,
        // ---- Space Empire (1.0): alien features ----
        /// <summary>Two feelers rising from the crown, in the marking colour.</summary>
        Antennae = 1 << 15,
        /// <summary>Chitin mandibles at the corner of the mouth.</summary>
        Mandibles = 1 << 16,
        /// <summary>Short face tentacles hanging below the chin, in the skin colour.</summary>
        Tentacles = 1 << 17,
        /// <summary>Crystal shards growing from the skull and shoulders, in the marking colour.</summary>
        Shards = 1 << 18,
        /// <summary>Whiskers and a dark muzzle spot (felids).</summary>
        Whiskers = 1 << 19,
        /// <summary>Bony frill or crest plates along the back of the skull, in the marking colour.</summary>
        Frill = 1 << 20,
    }

    /// <summary>Body measurements in native pixels (outline excluded). Race presets choose ranges of these.</summary>
    [Serializable]
    public class AnatomyParameters
    {
        [ForgeRange(7, 12)]
        public int headWidth = 9;
        [ForgeRange(7, 12)]
        public int headHeight = 10;
        public HeadShape headShape = HeadShape.Oval;
        /// <summary>Moves the head forward (+) or back (-) relative to the torso, e.g. a goblin's hunch.</summary>
        [ForgeRange(-1, 2)]
        public int headLean = 0;
        [ForgeRange(5, 12)]
        public int torsoWidth = 8;
        [ForgeRange(2, 8)]
        public int torsoHeight = 4;
        [ForgeRange(1, 5)]
        public int legLength = 2;
        [ForgeRange(1, 3)]
        public int legWidth = 2;
        /// <summary>0 = flat, 1-3 = belly bulge towards the front.</summary>
        [ForgeRange(0, 3)]
        public int belly = 0;
        /// <summary>0 = slim arms inside the torso outline, 1 = visible sleeve, 2 = bulky arms outside the torso.</summary>
        [ForgeRange(0, 2)]
        public int musculature = 0;
        /// <summary>Moves the eyes up (-1) or down (+1).</summary>
        [ForgeRange(-1, 1)]
        public int eyeOffset = 0;
        public AnatomyParameters Clone() => (AnatomyParameters)MemberwiseClone();
        public void Clamp()
        {
            headWidth = Clamp(headWidth, 7, 12);
            headHeight = Clamp(headHeight, 7, 12);
            headLean = Clamp(headLean, -1, 2);
            torsoWidth = Clamp(torsoWidth, 5, 12);
            torsoHeight = Clamp(torsoHeight, 2, 8);
            legLength = Clamp(legLength, 1, 5);
            legWidth = Clamp(legWidth, 1, 3);
            belly = Clamp(belly, 0, 3);
            musculature = Clamp(musculature, 0, 2);
            eyeOffset = Clamp(eyeOffset, -1, 1);
        }

        internal static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
    }

    /// <summary>Head, face and hair choices plus the base colours they are shaded from.</summary>
    [Serializable]
    public class AppearanceParameters
    {
        [ForgeHeader("Hair")]
        public HairStyle hairStyle = HairStyle.Swept;
        public BeardStyle beardStyle = BeardStyle.None;
        public bool eyebrows = false;
        [ForgeHeader("Face")]
        public EyeStyle eyeStyle = EyeStyle.Normal;
        public NoseStyle noseStyle = NoseStyle.None;
        public bool mouth = false;
        public EarStyle earStyle = EarStyle.None;
        [ForgeRange(1, 3)]
        public int earSize = 1;
        public FaceFeature features = FaceFeature.None;
        [ForgeHeader("Colours")]
        public PixelColor skinColor = PixelColor.FromHex("#F8C49C");
        public PixelColor hairColor = PixelColor.FromHex("#8C402A");
        public PixelColor beardColor = PixelColor.FromHex("#8C402A");
        public PixelColor eyeColor = PixelColor.FromHex("#446C7F");
        /// <summary>War paint, tattoos, spots, fins and fin crests.</summary>
        public PixelColor markingColor = PixelColor.FromHex("#C2413A");
        public bool Has(FaceFeature feature) => (features & feature) != 0;
        public AppearanceParameters Clone() => (AppearanceParameters)MemberwiseClone();
        public void Clamp()
        {
            earSize = AnatomyParameters.Clamp(earSize, 1, 3);
        }
    }

    /// <summary>Base clothing layer underneath optional equipment.</summary>
    [Serializable]
    public class OutfitParameters
    {
        public OutfitStyle style = OutfitStyle.ServiceTunic;
        public Neckline neckline = Neckline.VNeck;
        public bool belt = true;
        /// <summary>Diagonal leather strap across the chest (baldric).</summary>
        public bool strap = false;
        public bool shoes = true;
        public PixelColor primaryColor = PixelColor.FromHex("#AA8D7C");
        public PixelColor secondaryColor = PixelColor.FromHex("#333F4E");
        public PixelColor leatherColor = PixelColor.FromHex("#7A5244");
        public PixelColor accentColor = PixelColor.FromHex("#C99A3E");
        public OutfitParameters Clone() => (OutfitParameters)MemberwiseClone();
    }

    /// <summary>
    /// Everything needed to draw one character. Plain serializable data: no Unity types, no references to
    /// assets. Rendering a definition with a given <see cref = "StyleProfile"/> is a pure function, so a saved
    /// definition always reproduces exactly the same pixels.
    /// </summary>
    [Serializable]
    public class CharacterDefinition
    {
        public string displayName = "Character";
        /// <summary>Archetype the generator used. Informational: the renderer draws only the parameters below.</summary>
        public CharacterRace race = CharacterRace.Human;
        /// <summary>Equipment role, independent from the race variant.</summary>
        public CharacterRole role = CharacterRole.Commoner;
        /// <summary>Name of the race preset (variant) the generator used, "Human".</summary>
        public string variant = "Human";
        /// <summary>Seed for small procedural details (hair strands, beard texture, freckles). Set by the generator.</summary>
        public int variationSeed = 0;
        public Facing facing = Facing.Right;
        public ViewAngle view = ViewAngle.ThreeQuarterFront;
        public AnatomyParameters anatomy = new AnatomyParameters();
        public AppearanceParameters appearance = new AppearanceParameters();
        public OutfitParameters outfit = new OutfitParameters();
        public EquipmentParameters equipment = new EquipmentParameters();
        /// <summary>Home-made prostheses per side.</summary>
        public ProstheticParameters prosthetics = new ProstheticParameters();
        /// <summary>Mutation layer, independent of race.</summary>
        public MutationParameters mutations = new MutationParameters();
        /// <summary>Material, craft and condition of every gear slot, and the wear seed.</summary>
        public GearQualitySet quality = new GearQualitySet();
        /// <summary>Colours and behaviour of lights (glowing eyes, lamps, energy blades), for any theme.</summary>
        public GlowParameters glow = new GlowParameters();
        /// <summary>The themes' own parameters (see <see cref = "ThemeData"/>).</summary>
#if UNITY_5_3_OR_NEWER
        // ThemeData is abstract: Unity keeps each entry as its own concrete type only by reference.
        [UnityEngine.SerializeReference]
#endif
        public List<ThemeData> themes = new List<ThemeData>();

        /// <summary>The theme data of type T (null if the character has none).</summary>
        public T Theme<T>() where T : ThemeData
        {
            if (themes != null)
                foreach (var t in themes)
                    if (t is T found) return found;
            return null;
        }
        /// <summary>Zombie layer: Bitten ... Skeleton, on any organic race (not drawn on androids and droids).</summary>
        public ZombieParameters zombie = new ZombieParameters();
        /// <summary>Spirit layer: any character as its own ghost (spectral, wisp, floating).</summary>
        public SpiritParameters spirit = new SpiritParameters();
        public CharacterDefinition Clone()
        {
            var copy = (CharacterDefinition)MemberwiseClone();
            copy.anatomy = (anatomy ?? new AnatomyParameters()).Clone();
            copy.appearance = (appearance ?? new AppearanceParameters()).Clone();
            copy.outfit = (outfit ?? new OutfitParameters()).Clone();
            copy.equipment = (equipment ?? new EquipmentParameters()).Clone();
            copy.prosthetics = (prosthetics ?? new ProstheticParameters()).Clone();
            copy.mutations = (mutations ?? new MutationParameters()).Clone();
            copy.quality = (quality ?? new GearQualitySet()).Clone();
            copy.glow = (glow ?? new GlowParameters()).Clone();
            copy.themes = new List<ThemeData>();
            if (themes != null)
                foreach (var t in themes)
                    if (t != null) copy.themes.Add(t.CloneTheme());
            copy.zombie = (zombie ?? new ZombieParameters()).Clone();
            copy.spirit = (spirit ?? new SpiritParameters()).Clone();
            return copy;
        }

        /// <summary>Repairs missing sub-objects and clamps every value into its supported range.</summary>
        public void Clamp()
        {

            if (anatomy == null)
                anatomy = new AnatomyParameters();
            if (appearance == null)
                appearance = new AppearanceParameters();
            if (outfit == null)
                outfit = new OutfitParameters();
            if (variant == null)
                variant = "";
            anatomy.Clamp();
            appearance.Clamp();
            if (equipment == null)
                equipment = new EquipmentParameters();
            equipment.Clamp();
            prosthetics = prosthetics ?? new ProstheticParameters();
            prosthetics.Clamp();
            mutations = mutations ?? new MutationParameters();
            mutations.Clamp();
            quality = quality ?? new GearQualitySet();
            quality.Clamp();
            glow = glow ?? new GlowParameters();
            themes = themes ?? new List<ThemeData>();
            themes.RemoveAll(t => t == null);
            foreach (var t in themes) t.Clamp();
            glow.Clamp();
            zombie = zombie ?? new ZombieParameters();
            zombie.Clamp();
            spirit = spirit ?? new SpiritParameters();
            spirit.Clamp();
            // Themes add outfit styles above 100 (their layer draws them over the Core torso).
            if (!Enum.IsDefined(typeof(OutfitStyle), outfit.style) && (int)outfit.style <= 100)
                outfit.style = OutfitStyle.Shirt;
        }
    }
}

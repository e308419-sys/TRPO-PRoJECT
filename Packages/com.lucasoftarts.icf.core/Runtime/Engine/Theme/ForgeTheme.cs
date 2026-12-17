// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Collections.Generic;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// A theme's own parameters of a character (a space suit, a pirate's coat), stored in
    /// <see cref = "CharacterDefinition.themes"/>. Plain serializable data, like the rest of the definition.
    /// </summary>
    [Serializable]
    public abstract class ThemeData
    {
        public abstract ThemeData CloneTheme();

        /// <summary>Repairs out-of-range values (from hand-edited JSON).</summary>
        public virtual void Clamp()
        {
        }
    }

    /// <summary>Draws one held weapon side-on (x forward); the Core projects it into the view.</summary>
    public delegate void WeaponPainter(PartCanvas c, CharacterRig r, ForgePose p, EquipmentParameters e, bool paintHands, GearCraft craft, GlowClock clock);

    /// <summary>Draws a shield (side-on) on the support hand; the Core projects it into the view.</summary>
    public delegate void ShieldPainter(PartCanvas c, CharacterRig r, ForgePose p, EquipmentParameters e, GearCraft craft, GlowClock clock);

    /// <summary>What the Core needs to know about a weapon a theme registers: how it is held, fired and drawn.</summary>
    public sealed class WeaponArt
    {
        public string Name;
        public WeaponPainter Paint;
        /// <summary>Barrel or blade length from the grip, in rig units (the muzzle point and the reach use it).</summary>
        public int Length = 8;
        /// <summary>Muzzle height above the grip row (negative is up).</summary>
        public int MuzzleY = -2;
        public bool Melee = true;
        public bool Sidearm;
        public bool Automatic;
        /// <summary>Carried low at the hip with both hands.</summary>
        public bool Heavy;
        /// <summary>Fires light (no muzzle flash or smoke; the theme draws the bolt).</summary>
        public bool Energy;
        /// <summary>A melee weapon whose blade is light: swings leave a light trail instead of motion lines.</summary>
        public bool EnergyMelee;
        /// <summary>Black-powder weapon: a smoke puff after the flash.</summary>
        public bool Powder;
        /// <summary>No muzzle flash (suppressed, bows, crossbows).</summary>
        public bool NoFlash;
        /// <summary>Only a body in an armour frame can carry it (power-armour heavy weapons).</summary>
        public bool ShellOnly;
    }

    /// <summary>A shield a theme registers.</summary>
    public sealed class ShieldArt
    {
        public string Name;
        public ShieldPainter Paint;
        /// <summary>Carried in the hand (a lantern, a bugle), not raised on guard like a shield.</summary>
        public bool Carried;
        /// <summary>A field of light, not a held object (the theme draws it as an effect).</summary>
        public bool Energy;
    }

    /// <summary>
    /// A theme's drawing layer, registered with <see cref = "ForgeCatalog.AddLayer"/>. The renderer calls it at fixed
    /// points of every frame of the characters it <see cref = "Applies"/> to. Every hook does nothing (or returns what the
    /// Core would do) by default. Painters work side-on or per view exactly like the Core's own: every view is drawn
    /// natively, see <see cref = "CharacterRig.View"/>.
    /// </summary>
    public abstract class ForgeLayer
    {
        /// <summary>The layer draws on this character.</summary>
        public virtual bool Applies(CharacterDefinition d) => true;

        // ---- The definition ------------------------------------------------------------------------------------

        /// <summary>Adjusts the render copy of the definition (a droid loses its hair, for example).</summary>
        public virtual void Prepare(CharacterDefinition d)
        {
        }

        /// <summary>False when this character can never turn into the undead (machines).</summary>
        public virtual bool CanTurn(CharacterDefinition d) => true;

        /// <summary>True when no person is drawn at all (an animal without a rider): the editor hides the person's settings.</summary>
        public virtual bool HidesCharacter(CharacterDefinition d) => false;

        /// <summary>The armour frame the body is built for (bigger rig and canvas).</summary>
        public virtual ArmorFrame Frame(CharacterDefinition d) => ArmorFrame.None;

        /// <summary>Sets the theme's own material colours.</summary>
        public virtual void Palette(MaterialPalette palette, CharacterDefinition d, StyleProfile style, double minL)
        {
        }

        /// <summary>Sleeve, hand and leg materials (null: the outfit's).</summary>
        public virtual MaterialSlot? Sleeve(CharacterDefinition d) => null;
        public virtual MaterialSlot? Hand(CharacterDefinition d) => null;
        public virtual MaterialSlot? Legs(CharacterDefinition d) => null;

        /// <summary>True when the theme's outfit is a floor-length robe: the legs are not drawn and the Core paints a robe skirt.</summary>
        public virtual bool LongOutfit(CharacterDefinition d) => false;

        // ---- Motion --------------------------------------------------------------------------------------------

        /// <summary>Adjusts the sampled pose before it is turned into the view (heavier motion in a big frame).</summary>
        public virtual ForgePose Motion(ForgePose p, ForgeAnimation animation, CharacterRig r, CharacterDefinition d) => p;

        /// <summary>The animation the person's pose is sampled from (a rider sits through the mount's walk: Idle). The frame wraps to its length; the clock, gear and frame layers keep <paramref name = "animation"/>.</summary>
        public virtual ForgeAnimation PoseAnimation(ForgeAnimation animation, CharacterDefinition d) => animation;

        /// <summary>The aiming pose for a firearm (null: the Core's).</summary>
        public virtual ForgePose? FirearmPose(ForgePose p, CharacterRig r, CharacterDefinition d, ForgeAnimation animation, int frame) => null;

        // ---- Body, head and limbs ------------------------------------------------------------------------------

        /// <summary>Draws the whole body instead of the Core (an armour shell). True when it did.</summary>
        public virtual bool Body(PartCanvas body, CharacterRig r, CharacterDefinition d, GlowClock clock) => false;

        /// <summary>Behind the organic body (packs seen from the front).</summary>
        public virtual void BodyBehind(PartCanvas body, CharacterRig r, CharacterDefinition d, GlowClock clock)
        {
        }

        /// <summary>Armour on the torso, after the outfit.</summary>
        public virtual void Armor(PartCanvas body, CharacterRig r, CharacterDefinition d)
        {
        }

        /// <summary>Over the body, after the armour (packs over the back, hoses, chest units, belts).</summary>
        public virtual void BodyOver(PartCanvas body, CharacterRig r, CharacterDefinition d, GlowClock clock)
        {
        }

        /// <summary>The cape: behind the body (over = false), or over its back in the back views (over = true).</summary>
        public virtual void Cape(PartCanvas body, CharacterRig r, CharacterDefinition d, bool over)
        {
        }

        /// <summary>The cape with the frame's animation (a cape that blows with the motion). Calls the plain overload by default.</summary>
        public virtual void Cape(PartCanvas body, CharacterRig r, CharacterDefinition d, bool over, GlowClock clock) => Cape(body, r, d, over);

        /// <summary>On the head, after the face (machine heads, face gear).</summary>
        public virtual void Head(PartCanvas head, CharacterRig r, CharacterDefinition d, GlowClock clock, bool closedEyes)
        {
        }

        /// <summary>Draws the headwear. True when it did (later layers then draw none).</summary>
        public virtual bool Helmet(PartCanvas head, CharacterRig r, CharacterDefinition d, GlowClock clock) => false;

        /// <summary>True when the headwear hides the whole head (hair and ears are not drawn under it).</summary>
        public virtual bool ClosedHelmet(CharacterDefinition d) => false;

        /// <summary>After the head is placed on the body (a collar in front of the chin).</summary>
        public virtual void AfterHead(PartCanvas c, CharacterRig r, CharacterDefinition d, int bodyX, int bodyY)
        {
        }

        /// <summary>Draws a whole arm instead of the Core (an armoured arm). True when it did.</summary>
        public virtual bool Arm(PartCanvas c, ForgeHandPose hand, bool near, bool running, CharacterDefinition d) => false;

        /// <summary>After an arm: side armour, insignia.</summary>
        public virtual void ArmGear(PartCanvas c, ForgeHandPose hand, bool near, bool running, CharacterDefinition d)
        {
        }

        /// <summary>Gloves on an organic hand.</summary>
        public virtual void Glove(PartCanvas c, ForgeHandPose hand, bool near, CharacterDefinition d)
        {
        }

        /// <summary>True when the hands are not organic (an armoured fist): no gloves.</summary>
        public virtual bool HidesHands(CharacterDefinition d) => false;

        /// <summary>Draws a whole leg instead of the Core. True when it did.</summary>
        public virtual bool Leg(PartCanvas c, CharacterRig r, ForgePose p, bool near, CharacterDefinition d) => false;

        /// <summary>A boot pixel column at the foot.</summary>
        public virtual void Boot(PartCanvas c, int x, int y, int height, bool near, CharacterDefinition d)
        {
        }

        /// <summary>After a leg: knee and shin armour.</summary>
        public virtual void LegGear(PartCanvas c, CharacterRig r, ForgePose p, bool near, CharacterDefinition d)
        {
        }

        /// <summary>
        /// Draws the thrown grenade of a Throw frame at (x, y), the point the Core places it for this view: in the hand
        /// (<see cref = "ForgePose.Grenade"/> 1-2, 2 = armed) or in flight (3-5). True when it did (the Core draws none).
        /// </summary>
        public virtual bool Grenade(PartCanvas c, CharacterRig r, ForgePose p, CharacterDefinition d, int x, int y) => false;

        /// <summary>After the weapon is in the hand (a fist over the grip).</summary>
        public virtual void AfterWeapon(PartCanvas c, CharacterRig r, ForgePose p, CharacterDefinition d)
        {
        }

        // ---- Effects (image space, after the outline) ----------------------------------------------------------

        /// <summary>
        /// Shots drawn side-on from the muzzle (bolts, beams, flames); the Core projects them into the view.
        /// </summary>
        public virtual void Shots(PixelImage side, CharacterRig r, ForgePose p, CharacterDefinition d, ForgeAnimation animation, int frame, MaterialPalette palette)
        {
        }

        /// <summary>A light trail along a swing (light blades); the Core projects it. True when drawn (no motion lines then).</summary>
        public virtual bool SwingTrail(PixelImage side, CharacterRig r, CharacterDefinition d, ForgeAnimation animation, int frame, MaterialPalette palette) => false;

        /// <summary>Effects in view space (thrusters, shield fields).</summary>
        public virtual void Effects(PixelImage image, CharacterRig r, ForgePose p, CharacterDefinition d, ForgeAnimation animation, int frame, GlowClock clock, MaterialPalette palette)
        {
        }

        /// <summary>The finished material map of the frame, after the pose, before shading (recolour whole limbs, flicker a body of flame).</summary>
        public virtual void FramePass(PartCanvas canvas, CharacterRig r, CharacterDefinition d, GlowClock clock)
        {
        }

        /// <summary>Effects in view space that are matter, not light (dust, rocks, speed lines): drawn before <see cref = "Effects"/> and kept out of the emission mask.</summary>
        public virtual void Matter(PixelImage image, CharacterRig r, ForgePose p, CharacterDefinition d, ForgeAnimation animation, int frame)
        {
        }

        // ---- The whole frame -----------------------------------------------------------------------------------

        /// <summary>
        /// True when this layer draws the whole frame of this character in this animation (a mech built around its
        /// pilot): the Core then calls <see cref = "DrawFrame"/> instead of composing the body, limbs and gear. The first
        /// layer that answers true draws. For a theme's own slot (see <see cref = "ForgeCatalog.Register"/>) the
        /// animation is the slot's id; when no layer draws it, the Core plays the slot's on-foot animation.
        /// </summary>
        public virtual bool DrawsFrame(CharacterDefinition d, ForgeAnimation animation) => false;

        /// <summary>
        /// Draws the whole frame into the empty material map <paramref name = "canvas"/>, facing right. <paramref name = "body"/>
        /// and <paramref name = "head"/> hold the character's own body and head, painted at rest by the Core and every
        /// layer (any theme's head, helmet and face), to copy into a cockpit. Afterwards the Core runs only this layer's
        /// <see cref = "FramePass"/>, shades and outlines the frame and builds the emission mask, adds the style's dust and
        /// this layer's <see cref = "Matter"/> and <see cref = "Effects"/> (both in view space, shots included; what the
        /// effects add is light), and mirrors the frame for the left facing as for every character. The Core's own pose
        /// offsets, rotations, gun effects, flashes and fades are not applied: the layer owns the motion.
        /// </summary>
        public virtual void DrawFrame(PartCanvas canvas, PartCanvas body, PartCanvas head, CharacterRig r, ForgePose p, CharacterDefinition d, ForgeAnimation animation, int frame, GlowClock clock)
        {
        }
    }

    /// <summary>
    /// An animation a theme adds, registered with <see cref = "ForgeCatalog.Register"/> under an id in the theme's own
    /// range (the theme whose kinds are N001-N999 uses <c>(ForgeAnimation)(N * 1000 + 1)</c> and up). Every character can
    /// play it: a layer that <see cref = "ForgeLayer.DrawsFrame"/> draws it in its own way; every other character plays
    /// <see cref = "OnFoot"/> instead, its frames stretched over the slot's.
    /// </summary>
    public sealed class AnimationSlot
    {
        /// <summary>The name (set by <see cref = "ForgeCatalog.Register"/>).</summary>
        public string Name;
        /// <summary>Seconds of each frame (their count is the frame count).</summary>
        public float[] Times;
        /// <summary>The Core animation a character plays when no layer draws the slot.</summary>
        public ForgeAnimation OnFoot = ForgeAnimation.Idle;
        /// <summary>Optional pose of a frame for the on-foot fallback (null: the pose of <see cref = "OnFoot"/>).</summary>
        public Func<int, CharacterDefinition, CharacterRig, ForgePose> Pose;
        public bool Loops;
        public bool HoldsLastFrame;
        /// <summary>The frames a round is fired in (null: not a firing slot).</summary>
        public int[] ShotFrames;
        /// <summary>The frame a strike lands (-1: none).</summary>
        public int StrikeFrame = -1;

        /// <summary>The frame of <see cref = "OnFoot"/> played in the slot's frame <paramref name = "frame"/>.</summary>
        public int OnFootFrame(int frame)
        {
            int n = ForgeAnimationInfo.FrameCount(OnFoot);
            return Math.Max(0, Math.Min(n - 1, frame * n / Math.Max(1, Times.Length)));
        }
    }

    /// <summary>
    /// The registry the themes extend. The Core registers its one weapon (<see cref = "WeaponKind.Stick"/>); a theme adds
    /// its own kinds as numbers above 100 (<c>(WeaponKind)101</c>), its layer, and its names.
    /// </summary>
    public static class ForgeCatalog
    {
        private static readonly Dictionary<WeaponKind, WeaponArt> Weapons = new Dictionary<WeaponKind, WeaponArt>();
        private static readonly Dictionary<ShieldKind, ShieldArt> Shields = new Dictionary<ShieldKind, ShieldArt>();
        private static readonly List<ForgeLayer> AllLayers = new List<ForgeLayer>();
        private static readonly object Gate = new object();

        static ForgeCatalog()
        {
            RegisterWeapon(WeaponKind.Stick, new WeaponArt { Name = "Stick", Paint = EquipmentPainter.PaintStick, Length = 8, Melee = true });
        }

        public static void RegisterWeapon(WeaponKind kind, WeaponArt art)
        {
            lock (Gate) Weapons[kind] = art ?? throw new ArgumentNullException(nameof(art));
        }

        public static void RegisterShield(ShieldKind kind, ShieldArt art)
        {
            lock (Gate) Shields[kind] = art ?? throw new ArgumentNullException(nameof(art));
        }

        /// <summary>Adds a theme layer (once). Layers run in the order they were added.</summary>
        public static void AddLayer(ForgeLayer layer)
        {
            if (layer == null) throw new ArgumentNullException(nameof(layer));
            lock (Gate)
                if (!AllLayers.Contains(layer)) AllLayers.Add(layer);
        }

        private static readonly SortedDictionary<int, AnimationSlot> AnimationSlots = new SortedDictionary<int, AnimationSlot>();

        /// <summary>
        /// Adds a theme's animation (see <see cref = "AnimationSlot"/>). The id must lie above the Core's animations, in
        /// the theme's own range. Registering an id again replaces it.
        /// </summary>
        public static void Register(ForgeAnimation id, string name, AnimationSlot slot)
        {
            if (slot == null) throw new ArgumentNullException(nameof(slot));
            if ((int)id < ForgeAnimationInfo.Count) throw new ArgumentOutOfRangeException(nameof(id), "Core animations cannot be replaced.");
            if (slot.Times == null || slot.Times.Length == 0) throw new ArgumentException("A slot needs at least one frame.", nameof(slot));
            if ((int)slot.OnFoot < 0 || (int)slot.OnFoot >= ForgeAnimationInfo.Count) throw new ArgumentException("OnFoot must be a Core animation.", nameof(slot));
            slot.Name = name ?? id.ToString();
            lock (Gate) AnimationSlots[(int)id] = slot;
        }

        /// <summary>The theme slot registered under this id (null: none, or a Core animation).</summary>
        public static AnimationSlot Slot(ForgeAnimation id)
        {
            lock (Gate) return AnimationSlots.TryGetValue((int)id, out var slot) ? slot : null;
        }

        /// <summary>The registered theme slots, by id.</summary>
        public static List<ForgeAnimation> SlotIds
        {
            get
            {
                lock (Gate)
                {
                    var list = new List<ForgeAnimation>(AnimationSlots.Count);
                    foreach (int id in AnimationSlots.Keys) list.Add((ForgeAnimation)id);
                    return list;
                }
            }
        }

        public static WeaponArt Weapon(WeaponKind kind)
        {
            lock (Gate) return Weapons.TryGetValue(kind, out var art) ? art : null;
        }

        public static ShieldArt Shield(ShieldKind kind)
        {
            lock (Gate) return Shields.TryGetValue(kind, out var art) ? art : null;
        }

        public static IEnumerable<WeaponKind> WeaponKinds
        {
            get { lock (Gate) return new List<WeaponKind>(Weapons.Keys); }
        }

        public static IEnumerable<ShieldKind> ShieldKinds
        {
            get { lock (Gate) return new List<ShieldKind>(Shields.Keys); }
        }

        /// <summary>The layers that draw on this character, in order.</summary>
        public static List<ForgeLayer> Layers(CharacterDefinition d)
        {
            lock (Gate)
            {
                var list = new List<ForgeLayer>(AllLayers.Count);
                foreach (var layer in AllLayers)
                    if (layer.Applies(d)) list.Add(layer);
                return list;
            }
        }
    }
}

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>The combined answer of every layer that applies to a character.</summary>
    public static class ForgeLayers
    {
        public static void Prepare(CharacterDefinition d)
        {
            foreach (var l in ForgeCatalog.Layers(d)) l.Prepare(d);
        }

        public static bool CanTurn(CharacterDefinition d)
        {
            foreach (var l in ForgeCatalog.Layers(d))
                if (!l.CanTurn(d)) return false;
            return true;
        }

        public static ForgeAnimation PoseAnimation(ForgeAnimation animation, CharacterDefinition d)
        {
            foreach (var l in ForgeCatalog.Layers(d)) animation = l.PoseAnimation(animation, d);
            return animation;
        }

        public static bool HidesCharacter(CharacterDefinition d)
        {
            foreach (var l in ForgeCatalog.Layers(d))
                if (l.HidesCharacter(d)) return true;
            return false;
        }

        public static ArmorFrame Frame(CharacterDefinition d)
        {
            var first = ArmorFrame.None;
            foreach (var l in ForgeCatalog.Layers(d))
            {
                var f = l.Frame(d);
                if (f == ArmorFrame.Mech || f == ArmorFrame.Mount) return f; // a mech or a mount is drawn around whatever its pilot or rider wears
                if (first == ArmorFrame.None) first = f;
            }
            return first;
        }

        /// <summary>The outfit covers the legs to the ground (a Core long outfit or a theme's robe).</summary>
        public static bool LongOutfit(CharacterDefinition d)
        {
            if (d.outfit != null && BodyPainter.IsLong(d.outfit.style)) return true;
            foreach (var l in ForgeCatalog.Layers(d))
                if (l.LongOutfit(d)) return true;
            return false;
        }

        public static bool HidesHands(CharacterDefinition d)
        {
            foreach (var l in ForgeCatalog.Layers(d))
                if (l.HidesHands(d)) return true;
            return false;
        }

        /// <summary>Sleeve material: a layer's, else bare skin for exposed outfits, else the primary cloth.</summary>
        public static MaterialSlot Sleeve(CharacterDefinition d)
        {
            foreach (var l in ForgeCatalog.Layers(d))
            {
                var m = l.Sleeve(d);
                if (m.HasValue) return m.Value;
            }
            return d.outfit != null && d.outfit.style == OutfitStyle.Exposed ? MaterialSlot.Skin : MaterialSlot.ClothPrimary;
        }

        public static MaterialSlot Hand(CharacterDefinition d)
        {
            foreach (var l in ForgeCatalog.Layers(d))
            {
                var m = l.Hand(d);
                if (m.HasValue) return m.Value;
            }
            return MaterialSlot.Skin;
        }

        public static MaterialSlot Legs(CharacterDefinition d)
        {
            foreach (var l in ForgeCatalog.Layers(d))
            {
                var m = l.Legs(d);
                if (m.HasValue) return m.Value;
            }
            return BodyPainter.LegMaterial(d.outfit);
        }
    }
}

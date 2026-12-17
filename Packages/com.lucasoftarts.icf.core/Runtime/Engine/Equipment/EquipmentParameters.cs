// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    // The gear kinds are open: the Core defines None (and its one weapon, the Stick); a theme adds its own kinds as
    // numbers above 100 and registers how to draw them (ForgeCatalog for weapons and shields, a ForgeLayer for the rest).

    /// <summary>The held weapon. Core: <see cref = "Stick"/>. Themes: (WeaponKind)101 and up.</summary>
    public enum WeaponKind { None = 0, Stick = 1 }
    /// <summary>The shield on the support hand. Themes: (ShieldKind)101 and up.</summary>
    public enum ShieldKind { None = 0 }
    /// <summary>Headwear. Themes: (HelmetKind)101 and up.</summary>
    public enum HelmetKind { None = 0 }
    /// <summary>Torso armour. Themes: (ArmorKind)101 and up.</summary>
    public enum ArmorKind { None = 0 }
    /// <summary>Cape, cloak or back pack. Themes: (CapeKind)101 and up.</summary>
    public enum CapeKind { None = 0 }
    public enum GloveKind { None = 0 }
    public enum BootKind { None = 0 }
    public enum NeckKind { None = 0 }
    /// <summary>Shoulder piece on one side. Themes: (ShoulderGear)101 and up.</summary>
    public enum ShoulderGear { None = 0 }
    /// <summary>Forearm piece on one side.</summary>
    public enum ArmGear { None = 0 }
    /// <summary>Knee or shin piece on one side.</summary>
    public enum KneeGear { None = 0 }

    /// <summary>Armour pieces of one side. They use the Armor colours and quality and move with their limb.</summary>
    [Serializable]
    public sealed class SideGear
    {
        public ShoulderGear shoulder;
        public ArmGear arm;
        public KneeGear knee;
        public bool Any => shoulder != ShoulderGear.None || arm != ArmGear.None || knee != KneeGear.None;
        public SideGear Clone() => (SideGear)MemberwiseClone();
        public void Clamp()
        {
            if (shoulder < 0) shoulder = ShoulderGear.None;
            if (arm < 0) arm = ArmGear.None;
            if (knee < 0) knee = KneeGear.None;
        }
    }

    /// <summary>Enable to color one slot independently. Disabled preserves legacy shared colors.</summary>
    [Serializable]
    public sealed class EquipmentColors
    {
        public bool useOwnColors;
        public PixelColor metal = PixelColor.FromHex("#8797A5");
        public PixelColor wood = PixelColor.FromHex("#775238");
        public PixelColor leather = PixelColor.FromHex("#805039");
        public PixelColor trim = PixelColor.FromHex("#CDA658");
        public EquipmentColors Clone() => (EquipmentColors)MemberwiseClone();
    }

    /// <summary>Optional layers over the base outfit. No scene or Unity references; JSON/preset safe.</summary>
    [Serializable]
    public sealed class EquipmentParameters
    {
        public WeaponKind weapon;
        public ShieldKind shield;
        public HelmetKind helmet;
        public ArmorKind armor;
        public CapeKind cape;
        public GloveKind gloves;
        public BootKind boots;
        public NeckKind neck;
        public bool shoulderPads;
        /// <summary>Right (weapon) side pieces. Mirroring keeps them on the same anatomical side.</summary>
        public SideGear rightGear = new SideGear();
        /// <summary>Left (support) side pieces.</summary>
        public SideGear leftGear = new SideGear();
        public SideGear Side(bool near) => near ? rightGear : leftGear;
        /// <summary>The asymmetry the side armour was last generated with (0..100). Informational: the renderer draws the pieces above.</summary>
        public int asymmetry = 50;
        /// <summary>The registered art of the held weapon (null: none, or a kind no loaded theme knows).</summary>
        public WeaponArt WeaponArt => weapon == WeaponKind.None ? null : ForgeCatalog.Weapon(weapon);
        public bool IsMelee => WeaponArt?.Melee ?? false;
        public bool IsFirearm => WeaponArt != null && !WeaponArt.Melee;
        public bool IsSidearm => WeaponArt?.Sidearm ?? false;
        public bool IsAutomatic => WeaponArt?.Automatic ?? false;
        /// <summary>Weapons that fire or cut with light.</summary>
        public bool IsEnergy => (WeaponArt?.Energy ?? false) || IsEnergyMelee;
        /// <summary>Melee weapons whose blade or head is light.</summary>
        public bool IsEnergyMelee => WeaponArt?.EnergyMelee ?? false;
        /// <summary>Two-handed heavy weapons carried low at the hip.</summary>
        public bool IsHeavy => WeaponArt?.Heavy ?? false;
        /// <summary>Weapons only a body in an armour frame carries.</summary>
        public bool IsShellWeapon => WeaponArt?.ShellOnly ?? false;

        public PixelColor metalColor = PixelColor.FromHex("#8797A5");
        public PixelColor woodColor = PixelColor.FromHex("#775238");
        public PixelColor leatherColor = PixelColor.FromHex("#805039");
        public PixelColor trimColor = PixelColor.FromHex("#CDA658");
        public EquipmentColors weaponColors = new EquipmentColors();
        public EquipmentColors shieldColors = new EquipmentColors();
        public EquipmentColors helmetColors = new EquipmentColors();
        public EquipmentColors armorColors = new EquipmentColors();
        public EquipmentColors accessoryColors = new EquipmentColors();
        public bool HasAny => weapon != WeaponKind.None || shield != ShieldKind.None || helmet != HelmetKind.None || armor != ArmorKind.None || cape != CapeKind.None || gloves != GloveKind.None || boots != BootKind.None || neck != NeckKind.None || shoulderPads || (rightGear != null && rightGear.Any) || (leftGear != null && leftGear.Any);

        public EquipmentParameters Clone()
        {
            var copy = (EquipmentParameters)MemberwiseClone();
            copy.weaponColors = (weaponColors ?? new EquipmentColors()).Clone();
            copy.shieldColors = (shieldColors ?? new EquipmentColors()).Clone();
            copy.helmetColors = (helmetColors ?? new EquipmentColors()).Clone();
            copy.armorColors = (armorColors ?? new EquipmentColors()).Clone();
            copy.accessoryColors = (accessoryColors ?? new EquipmentColors()).Clone();
            copy.rightGear = (rightGear ?? new SideGear()).Clone();
            copy.leftGear = (leftGear ?? new SideGear()).Clone();
            return copy;
        }

        public void Clamp()
        {
            if (cape < 0)
                cape = CapeKind.None;
            if (gloves < 0)
                gloves = GloveKind.None;
            if (boots < 0)
                boots = BootKind.None;
            if (neck < 0)
                neck = NeckKind.None;
            weaponColors = weaponColors ?? new EquipmentColors();
            shieldColors = shieldColors ?? new EquipmentColors();
            accessoryColors = accessoryColors ?? new EquipmentColors();
            helmetColors = helmetColors ?? new EquipmentColors();
            armorColors = armorColors ?? new EquipmentColors();
            rightGear = rightGear ?? new SideGear();
            leftGear = leftGear ?? new SideGear();
            rightGear.Clamp();
            asymmetry = Math.Max(0, Math.Min(100, asymmetry));
            leftGear.Clamp();
            if (weapon < 0)
                weapon = WeaponKind.None;
            if (shield < 0)
                shield = ShieldKind.None;
            if (helmet < 0)
                helmet = HelmetKind.None;
            if (armor < 0)
                armor = ArmorKind.None;
        }
    }
}

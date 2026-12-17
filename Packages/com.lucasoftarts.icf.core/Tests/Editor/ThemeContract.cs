// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace LucasoftArts.InfiniteCharacterForge.Tests
{
    /// <summary>
    /// The checks every theme pack must pass, shared by the themes' test fixtures. A theme hands over its role
    /// generator, its kind range and its runtime assembly; the contract checks that every role renders every
    /// animation in every view without clipping, mirrors exactly and is deterministic, that its gear is registered,
    /// that every public kind actually draws something, and that its theme data clones and repairs itself.
    /// </summary>
    public static class ThemeContract
    {
        /// <summary>Every value of a role enum except None.</summary>
        public static List<T> Roles<T>() where T : Enum
        {
            var list = new List<T>();
            foreach (T r in Enum.GetValues(typeof(T)))
                if (r.ToString() != "None") list.Add(r);
            return list;
        }

        public static readonly ViewAngle[] Views = { ViewAngle.ThreeQuarterFront, ViewAngle.Front, ViewAngle.ThreeQuarterBack, ViewAngle.Back };

        private static readonly Type[] KindTypes = { typeof(WeaponKind), typeof(ShieldKind), typeof(HelmetKind), typeof(ArmorKind), typeof(CapeKind), typeof(GloveKind), typeof(BootKind), typeof(NeckKind), typeof(OutfitStyle) };

        private static PixelImage Render(CharacterDefinition d, ViewAngle view, ForgeAnimation a = ForgeAnimation.Idle, int frame = 0, Facing facing = Facing.Right)
        {
            var v = d.Clone();
            v.view = view;
            v.facing = facing;
            return CharacterAnimationRenderer.RenderFrame(v, a, frame).Image;
        }

        /// <summary>Same role and seed give the same pixels; every role renders a non-empty sprite in every view.</summary>
        public static void RolesRenderAndAreDeterministic<TRole>(IEnumerable<TRole> roles, Func<TRole, int, CharacterDefinition> generate)
        {
            foreach (var role in roles)
                foreach (int seed in new[] { 1, 7, 42 })
                {
                    var a = generate(role, seed);
                    var b = generate(role, seed);
                    foreach (var view in Views)
                    {
                        var image = Render(a, view);
                        Assert.IsTrue(image.TryGetOpaqueBounds(out _, out _, out _, out _), $"{role} seed {seed} {view}: empty sprite");
                        Assert.IsTrue(image.ContentEquals(Render(b, view)), $"{role} seed {seed} {view}: not deterministic");
                    }
                }
        }

        /// <summary>Every animation frame of every role, in every view: no exception, not clipped, the left facing an exact mirror.</summary>
        public static void RolesAnimateUnclippedAndMirror<TRole>(IEnumerable<TRole> roles, Func<TRole, int, CharacterDefinition> generate)
        {
            foreach (var role in roles)
            {
                var d = generate(role, 23);
                foreach (ForgeAnimation animation in Enum.GetValues(typeof(ForgeAnimation)))
                    for (int f = 0; f < ForgeAnimationInfo.FrameCount(animation); f++)
                        foreach (var view in Views)
                        {
                            var v = d.Clone();
                            v.view = view;
                            var right = CharacterAnimationRenderer.RenderFrame(v, animation, f);
                            string at = $"{role} {animation} {f} {view}";
                            Assert.IsFalse(right.Clipped && animation != ForgeAnimation.Rise, at + ": clipped");
                            Assert.IsTrue(Render(d, view, animation, f, Facing.Left).ContentEquals(right.Image.FlippedHorizontally()), at + ": left is not a mirror");
                        }
            }
        }

        /// <summary>Every role's weapon and shield is registered with the Core and in the theme's kind range.</summary>
        public static void RoleGearIsRegistered<TRole>(IEnumerable<TRole> roles, Func<TRole, int, CharacterDefinition> generate, int lo, int hi)
        {
            foreach (var role in roles)
                for (int seed = 0; seed < 30; seed++)
                {
                    var e = generate(role, seed).equipment;
                    if (e.weapon != WeaponKind.None)
                    {
                        Assert.IsNotNull(ForgeCatalog.Weapon(e.weapon), $"{role} seed {seed}: weapon {(int)e.weapon} is not registered");
                        Assert.That((int)e.weapon, Is.InRange(lo, hi).Or.EqualTo((int)WeaponKind.Stick), $"{role}: weapon outside the theme range");
                    }
                    if (e.shield != ShieldKind.None)
                        Assert.IsNotNull(ForgeCatalog.Shield(e.shield), $"{role} seed {seed}: shield {(int)e.shield} is not registered");
                }
        }

        /// <summary>The types of the theme that <paramref name = "theme"/> belongs to (its assembly and namespace).</summary>
        public static IEnumerable<Type> TypesOf(Type theme)
        {
            foreach (var t in theme.Assembly.GetTypes())
                if (t.Namespace == theme.Namespace) yield return t;
        }

        /// <summary>The theme's public kind constants (in its public static classes).</summary>
        public static List<(string name, object kind)> PublicKinds(Type theme)
        {
            var list = new List<(string, object)>();
            foreach (var type in TypesOf(theme))
            {
                if (!type.IsPublic || !(type.IsAbstract && type.IsSealed))
                    continue;
                foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                    if (f.IsLiteral && Array.IndexOf(KindTypes, f.FieldType) >= 0)
                        list.Add((type.Name + "." + f.Name, f.GetValue(null)));
            }
            return list;
        }

        /// <summary>
        /// The theme's own material slots lie in its range (FirstThemeSlot + N * ThemeSlotSpan, N = its kind thousand), so
        /// gear of several themes on one character never shares a colour slot.
        /// </summary>
        public static void ThemeSlotsInOwnRange(Type theme, int lo)
        {
            int first = (int)MaterialPalette.FirstThemeSlot + lo / 1000 * MaterialPalette.ThemeSlotSpan;
            foreach (var type in TypesOf(theme))
                foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                {
                    if (!f.IsLiteral || f.FieldType != typeof(MaterialSlot)) continue;
                    int slot = Convert.ToInt32(f.GetRawConstantValue());
                    if (slot < (int)MaterialPalette.FirstThemeSlot) continue; // a Core slot
                    Assert.That(slot, Is.InRange(first, first + MaterialPalette.ThemeSlotSpan - 1), $"{type.Name}.{f.Name} is outside the theme's slots {first}-{first + MaterialPalette.ThemeSlotSpan - 1}");
                }
        }

        /// <summary>
        /// Every public kind is a working feature: it is in the theme's range, weapons and shields are registered with a
        /// painter, and putting it on a plain character changes the sprite in at least one view or slot (a kind that
        /// draws nothing is a dead menu entry).
        /// </summary>
        public static void EveryPublicKindDraws(Type theme, int lo, int hi, Action<CharacterDefinition> prepare = null)
        {
            var kinds = PublicKinds(theme);
            Assert.IsNotEmpty(kinds, "no public kinds found");
            var basis = CharacterGenerator.Generate(CharacterRace.Human, 7);
            basis.equipment = new EquipmentParameters();
            basis.outfit.neckline = Neckline.Closed; // a plain, closed shirt: an outfit that opens the neck must show it
            prepare?.Invoke(basis);
            var poses = new[] { (ForgeAnimation.Idle, 0), (ForgeAnimation.Attack, 2), (ForgeAnimation.Shoot, 2), (ForgeAnimation.Block, 1) };
            var plain = new Dictionary<(ViewAngle, ForgeAnimation, int), PixelImage>();
            foreach (var view in Views)
                foreach (var (a, f) in poses)
                    plain[(view, a, f)] = Render(basis, view, a, f);
            var dead = new List<string>();
            var seen = new Dictionary<(Type, int), string>();
            foreach (var (name, kind) in kinds)
            {
                int value = Convert.ToInt32(kind);
                Assert.That(value, Is.InRange(lo, hi), name + " is outside the theme's kind range");
                Assert.IsFalse(seen.TryGetValue((kind.GetType(), value), out var twin), $"{name} has the same number as {twin}");
                seen[(kind.GetType(), value)] = name;
                var d = basis.Clone();
                var e = d.equipment;
                switch (kind)
                {
                    case WeaponKind w:
                        var art = ForgeCatalog.Weapon(w);
                        Assert.IsNotNull(art, name + " is not registered");
                        Assert.IsNotNull(art.Paint, name + " has no painter");
                        Assert.IsFalse(string.IsNullOrEmpty(art.Name), name + " has no display name");
                        e.weapon = w;
                        break;
                    case ShieldKind s:
                        Assert.IsNotNull(ForgeCatalog.Shield(s), name + " is not registered");
                        e.shield = s;
                        break;
                    case HelmetKind k: e.helmet = k; break;
                    case ArmorKind k: e.armor = k; break;
                    case CapeKind k: e.cape = k; break;
                    case GloveKind k: e.gloves = k; break;
                    case BootKind k: e.boots = k; break;
                    case NeckKind k: e.neck = k; break;
                    case OutfitStyle o: d.outfit.style = o; break;
                }
                bool drawn = false;
                foreach (var view in Views)
                {
                    foreach (var (a, f) in poses)
                        if (!Render(d, view, a, f).ContentEquals(plain[(view, a, f)])) { drawn = true; break; }
                    if (drawn) break;
                }
                if (!drawn) dead.Add(name);
            }
            Assert.IsEmpty(dead, "public kinds that draw nothing: " + string.Join(", ", dead));
        }

        /// <summary>The theme's data classes clone into independent copies and repair out-of-range enum values.</summary>
        public static void ThemeDataClonesAndClamps(Type theme)
        {
            int found = 0;
            foreach (var type in TypesOf(theme))
            {
                if (!typeof(ThemeData).IsAssignableFrom(type) || type.IsAbstract)
                    continue;
                found++;
                var data = (ThemeData)Activator.CreateInstance(type);
                var copy = data.CloneTheme();
                Assert.AreNotSame(data, copy, type.Name + ".CloneTheme returns itself");
                Assert.AreEqual(type, copy.GetType(), type.Name + ".CloneTheme changes the type");
                var enums = new List<FieldInfo>();
                foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                    if (f.FieldType.IsEnum && !f.FieldType.IsDefined(typeof(FlagsAttribute), false))
                    {
                        f.SetValue(data, Enum.ToObject(f.FieldType, 9999));
                        enums.Add(f);
                    }
                data.Clamp();
                var broken = enums.FindAll(f => !Enum.IsDefined(f.FieldType, f.GetValue(data))).ConvertAll(f => f.Name);
                Assert.IsEmpty(broken, type.Name + ".Clamp does not repair: " + string.Join(", ", broken));
            }
            Assert.Greater(found, 0, "the theme has no ThemeData class");
        }
    }
}

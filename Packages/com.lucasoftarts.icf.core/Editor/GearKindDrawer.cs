// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>
    /// The gear kinds and outfit styles are open enums: the Core names its own values; themes add their kinds as
    /// constants in static classes (SpaceWeapon.BlasterRifle = (WeaponKind)146). This popup lists the Core values and
    /// the constants of the assemblies in <see cref = "Shown"/>, by name.
    /// </summary>
    [CustomPropertyDrawer(typeof(WeaponKind))]
    [CustomPropertyDrawer(typeof(ShieldKind))]
    [CustomPropertyDrawer(typeof(HelmetKind))]
    [CustomPropertyDrawer(typeof(ArmorKind))]
    [CustomPropertyDrawer(typeof(CapeKind))]
    [CustomPropertyDrawer(typeof(GloveKind))]
    [CustomPropertyDrawer(typeof(BootKind))]
    [CustomPropertyDrawer(typeof(NeckKind))]
    [CustomPropertyDrawer(typeof(ShoulderGear))]
    [CustomPropertyDrawer(typeof(ArmGear))]
    [CustomPropertyDrawer(typeof(KneeGear))]
    [CustomPropertyDrawer(typeof(OutfitStyle))]
    public sealed class GearKindDrawer : PropertyDrawer
    {
        /// <summary>
        /// Assembly names whose constants the popups list (the Forge window sets it to the Core, or the Core and the
        /// chosen theme). Null lists every assembly: the window's Mixed choice and every inspector.
        /// </summary>
        public static HashSet<string> Shown;

        private struct Entry { public int value; public string label; public string assembly; }

        private static readonly Dictionary<Type, List<Entry>> Cache = new Dictionary<Type, List<Entry>>();

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var type = fieldInfo.FieldType.IsArray ? fieldInfo.FieldType.GetElementType() : fieldInfo.FieldType;
            int current = property.intValue;
            var labels = new List<GUIContent>();
            var values = new List<int>();
            foreach (var e in Entries(type))
                // The current value always shows, so a character wearing another theme's gear is never shown wrong.
                if (e.assembly == null || Shown == null || Shown.Contains(e.assembly) || e.value == current)
                {
                    labels.Add(new GUIContent(e.label));
                    values.Add(e.value);
                }
            if (!values.Contains(current))
            {
                labels.Add(new GUIContent("Unknown (" + current + ")"));
                values.Add(current);
            }
            EditorGUI.BeginProperty(position, label, property);
            EditorGUI.BeginChangeCheck();
            int value = EditorGUI.IntPopup(position, label, current, labels.ToArray(), values.ToArray());
            if (EditorGUI.EndChangeCheck())
                property.intValue = value;
            EditorGUI.EndProperty();
        }

        /// <summary>Every named value of the kind, sorted; Core enum values have no assembly (always listed).</summary>
        private static List<Entry> Entries(Type kind)
        {
            if (Cache.TryGetValue(kind, out var found))
                return found;
            var named = new SortedDictionary<int, Entry>();
            foreach (var v in Enum.GetValues(kind))
            {
                int i = Convert.ToInt32(v);
                named[i] = new Entry { value = i, label = ObjectNames.NicifyVariableName(v.ToString()) };
            }
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types; }
                string owner = assembly.GetName().Name;
                foreach (var t in types)
                {
                    if (t == null || !t.IsAbstract || !t.IsSealed) continue; // static classes only
                    foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Static))
                        if (f.IsLiteral && f.FieldType == kind)
                        {
                            int v = Convert.ToInt32(f.GetRawConstantValue());
                            if (!named.ContainsKey(v))
                                named[v] = new Entry { value = v, label = ObjectNames.NicifyVariableName(f.Name), assembly = owner };
                        }
                }
            }
            return Cache[kind] = new List<Entry>(named.Values);
        }
    }
}

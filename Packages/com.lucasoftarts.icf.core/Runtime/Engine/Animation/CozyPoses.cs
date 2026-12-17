// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    // The work and village slots (Carry ... Wave) from the Cozy Life forge. Its Chop is the Core's Chop. The held tool
    // does the work (the stick in the Core); a firearm is put away.
    public static partial class ForgeAnimationInfo
    {
        private static readonly float[] SwingTimes = { .10f, .12f, .14f, .16f, .05f, .06f, .16f, .14f };
        private static readonly float[] HammerTimes = { .10f, .10f, .08f, .10f, .08f, .14f };
        private static readonly float[] WaterTimes = { .10f, .10f, .12f, .14f, .14f, .14f, .14f, .14f };
        private static readonly float[] FishTimes = { .12f, .12f, .16f, .06f, .08f, .12f, .14f, .20f };
        private static readonly float[] GatherTimes = { .08f, .10f, .14f, .18f, .10f, .12f, .24f, .10f };
        private static readonly float[] StumbleTimes = { .08f, .12f, .12f, .12f, .14f };

        internal static bool IsCozy(ForgeAnimation a) => a >= ForgeAnimation.Carry && a <= ForgeAnimation.Wave;

        private static int CozyFrameCount(ForgeAnimation a) =>
            !IsCozy(a) ? 0 : a == ForgeAnimation.Wave || a == ForgeAnimation.Hammer ? 6 : a == ForgeAnimation.Stumble ? 5 : a == ForgeAnimation.Carry ? 4 : 8;

        private static float[] CozyTimes(ForgeAnimation a)
        {
            switch (a)
            {
                case ForgeAnimation.Mine:
                case ForgeAnimation.Hoe: return SwingTimes;
                case ForgeAnimation.Hammer: return HammerTimes;
                case ForgeAnimation.Water: return WaterTimes;
                case ForgeAnimation.Fish: return FishTimes;
                case ForgeAnimation.Gather: return GatherTimes;
                case ForgeAnimation.Stumble: return StumbleTimes;
                default: return null;
            }
        }
    }

    public partial struct ForgePose
    {
        /// <summary>Gather: something small is shown in the near hand.</summary>
        public bool Find;
        /// <summary>Carry: a crate is held in front of the chest.</summary>
        public bool Load;

        /// <summary>A hand at the end of an arm at <paramref name = "angle"/> (0 down, positive back), as an offset.</summary>
        private static void ArmAt(ref ForgePose p, CharacterRig r, bool near, float angle)
        {
            double a = angle * Math.PI / 180;
            int length = Math.Max(2, r.HandY - r.ArmY0 - (near ? 0 : 1));
            int x0 = near ? r.NearArmX0 : r.FarArmX0;
            Hand(ref p, r, near, x0 + p.BodyX + Round(-Math.Sin(a) * length), r.ArmY0 + (near ? 0 : 1) + p.BodyY + Round(Math.Cos(a) * length));
        }

        /// <summary>A two-handed swing: the near arm at its angle, the far hand just up the handle from it.</summary>
        private static void Swing(ref ForgePose p, CharacterRig r, float arm, float tool)
        {
            p.WeaponAngle = tool;
            ArmAt(ref p, r, true, arm);
            Support(ref p, r, 2);
        }

        /// <summary>The Cozy Life slots, laid out side-on on the 3/4 front rig like the field slots.</summary>
        private static ForgePose CozyPose(ForgeAnimation state, int f, CharacterDefinition d, CharacterRig view)
        {
            var frame = view?.Frame ?? ForgeLayers.Frame(d);
            var r = view != null && view.View == ViewAngle.ThreeQuarterFront ? view
                : new CharacterRig(d.anatomy, view?.CanvasWidth ?? 144, view?.CanvasHeight ?? 112, 17, frame);
            var e = d.equipment ?? new EquipmentParameters();
            int down = Math.Max(0, Math.Min(1, d.anatomy.legLength));
            var p = new ForgePose { HandOffsets = true, WeaponAngle = 80, Posed = true, HideWeapon = e.IsFirearm };
            switch (state)
            {
                case ForgeAnimation.Carry:
                {
                    // A short-stepped walk, both hands under a crate in front of the chest; the load bobs with the body.
                    bool contact = f % 2 == 0;
                    p.BodyY = contact ? down : 0;
                    p.NearFootX = contact ? (f == 0 ? 1 : -1) : 0;
                    p.FarFootX = -p.NearFootX;
                    p.NearFootY = f == 3 ? -1 : 0;
                    p.FarFootY = f == 1 ? -1 : 0;
                    p.HideWeapon = true;
                    p.Load = true;
                    Hand(ref p, r, true, r.TorsoX1 + 1, r.TorsoY0 + 2 + p.BodyY);
                    Hand(ref p, r, false, r.TorsoX1 + 1, r.TorsoY0 + 2 + p.BodyY);
                    break;
                }
                case ForgeAnimation.Wave:
                {
                    // The free (far) hand waves beside the face; the tool hand stays down.
                    int[] sway = { 1, 2, 1, 0, 1, 2 };
                    p.HideWeapon = false;
                    p.BodyY = f == 2 || f == 5 ? down : 0;
                    p.FarHandX = sway[f];
                    p.FarHandY = r.ArmY0 - 3 - r.HandY - (f % 3 == 1 ? 1 : 0);
                    break;
                }
                case ForgeAnimation.Stumble:
                {
                    // Trip forward, arms flailing, catch the balance.
                    float[] near = { -55, -100, -35, -10, 0 }, far = { -80, -40, -70, -25, 0 };
                    int[] body = { 1, 2, 1, 0, 0 }, head = { 1, 1, 1, 0, 0 }, bodyY = { 0, 1, 0, 0, 0 };
                    int[] nearFoot = { -1, -1, 2, 1, 0 }, farFoot = { 1, 1, -1, 0, 0 };
                    p.HideWeapon = false;
                    p.HandOffsets = false;
                    p.NearArmAngle = near[f];
                    p.FarArmAngle = far[f];
                    p.BodyX = body[f];
                    p.HeadX = head[f];
                    p.BodyY = bodyY[f] * down;
                    p.NearFootX = nearFoot[f];
                    p.FarFootX = farFoot[f];
                    p.FarFootY = f == 1 ? -1 : 0;
                    p.RootX = f >= 1 && f <= 2 ? 1 : 0;
                    p.ClosedEyes = f == 1;
                    break;
                }
                case ForgeAnimation.Mine:
                {
                    // A pick swing: up over the head, down hard at frame 5.
                    float[] arm = { 0, 90, 160, 178, 70, -60, -65, -20 };
                    float[] tool = { -10, -25, -55, -75, 10, 108, 114, 20 };
                    p.RootY = f == 3 ? -1 : 0;
                    p.BodyY = f == 5 || f == 6 ? down : 0;
                    p.HeadX = f == 5 || f == 6 ? 1 : 0;
                    p.NearFootX = f >= 4 && f <= 6 ? 1 : 0;
                    Swing(ref p, r, arm[f], tool[f]);
                    break;
                }
                case ForgeAnimation.Hoe:
                {
                    // A hoe stroke: up, then down into the soil in front at frame 5, bent over.
                    float[] arm = { 0, 70, 140, 165, 50, -45, -50, -10 };
                    float[] tool = { -10, -20, -45, -60, 30, 112, 120, 30 };
                    p.BodyY = f >= 5 && f <= 6 ? 1 + down : f == 7 ? down : 0;
                    p.HeadX = f >= 5 && f <= 6 ? 1 : 0;
                    p.BodyX = f >= 5 && f <= 6 ? 1 : 0;
                    Swing(ref p, r, arm[f], tool[f]);
                    break;
                }
                case ForgeAnimation.Hammer:
                {
                    // Short one-handed blows at frames 2 and 4.
                    float[] arm = { -45, -10, -55, -10, -55, -45 };
                    float[] tool = { 60, -20, 105, -20, 105, 60 };
                    p.BodyY = f == 2 || f == 4 ? down : 0;
                    p.WeaponAngle = tool[f];
                    ArmAt(ref p, r, true, arm[f]);
                    ArmAt(ref p, r, false, -20);
                    break;
                }
                case ForgeAnimation.Water:
                {
                    // The tool is lifted forward to chest height and tipped down (pouring at frame 3); the free hand steadies it.
                    int chest = r.HandY - r.TorsoY0;
                    int[] lift = { 0, chest, chest + 1, chest + 1, chest + 1, chest + 1, chest + 1, 1 };
                    int[] reach = { 0, 1, 2, 2, 2, 2, 2, 1 };
                    float[] tilt = { 180, 180, 195, 212, 218, 212, 218, 190 };
                    p.NearHandX = f == 0 ? 0 : r.TorsoX1 - r.NearArmX0 - 1 + reach[f];
                    p.NearHandY = -lift[f];
                    p.FarHandX = f >= 2 && f <= 6 ? 1 : 0;
                    p.FarHandY = f >= 2 && f <= 6 ? -1 : 0;
                    p.WeaponAngle = tilt[f];
                    p.BodyY = f >= 3 && f <= 6 ? down : 0;
                    break;
                }
                case ForgeAnimation.Fish:
                {
                    // Cast over the shoulder, the line goes out at frame 6, then wait (holds the last frame).
                    float[] arm = { 0, 60, 120, -20, -60, -50, -50, -48 };
                    float[] rod = { -10, -30, -75, 40, 70, 62, 60, 58 };
                    p.BodyX = f == 3 || f == 4 ? 1 : 0;
                    p.NearFootX = f >= 3 ? 1 : 0;
                    Swing(ref p, r, arm[f], rod[f]);
                    break;
                }
                default: // Gather
                {
                    // Bend down, pick something up from in front of the feet, lift it to the chest and look at it.
                    int[] crouch = { 0, 1, 2, 2, 1, 0, 0, 0 };
                    p.HideWeapon = true;
                    p.BodyY = Math.Min(crouch[f], 1 + d.anatomy.legLength / 2);
                    p.HeadX = f >= 1 && f <= 4 ? 1 : 0;
                    if (f >= 2 && f <= 3)
                        Hand(ref p, r, true, r.TorsoX1 + 1, r.Ground - 1);
                    else if (f >= 4 && f <= 6)
                    {
                        Hand(ref p, r, true, r.TorsoX1 + (f == 4 ? 1 : 2), r.TorsoY0 + (f == 4 ? 3 : 1) + p.BodyY);
                        p.Find = true;
                    }
                    else if (f == 1)
                        p.NearHandX = 1;
                    p.FarHandX = f >= 2 && f <= 3 ? 1 : 0;
                    break;
                }
            }
            return p;
        }
    }
}

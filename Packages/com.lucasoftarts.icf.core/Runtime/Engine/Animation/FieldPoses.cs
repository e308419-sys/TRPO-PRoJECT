// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    // Cast, the undead slots (Rise, Float, Phase) and the frontier and field slots (Draw ... Play), from the Age of
    // Gunpowder family of forges. Kneel Fire is Kneel Shoot under the field forges' name.
    public static partial class ForgeAnimationInfo
    {
        private static readonly float[] CastTimes = { .12f, .10f, .10f, .11f, .11f, .16f };
        private static readonly float[] RiseTimes = { .14f, .12f, .12f, .12f, .12f, .12f, .12f, .12f, .14f, .20f };
        private static readonly float[] DrawTimes = { .10f, .07f, .06f, .12f, .14f, .20f };
        private static readonly float[] BurstTimes = { .08f, .06f, .08f, .06f, .08f, .06f, .16f };
        private static readonly float[] SaluteTimes = { .10f, .10f, .45f, .12f, .10f };
        private static readonly float[] TipHatTimes = { .10f, .10f, .18f, .26f, .12f, .10f };
        private static readonly float[] DigTimes = { .14f, .10f, .14f, .12f, .12f, .16f };
        private static readonly float[] ChopTimes = { .16f, .10f, .06f, .14f, .10f, .16f };
        private static readonly float[] PhaseAlphas = { 1f, .72f, .42f, .16f, 0f, .28f, .62f, 1f };

        private static int FieldFrameCount(ForgeAnimation a)
        {
            switch (a)
            {
                case ForgeAnimation.Cast:
                case ForgeAnimation.Draw:
                case ForgeAnimation.KneelFire:
                case ForgeAnimation.TipHat:
                case ForgeAnimation.Dig:
                case ForgeAnimation.Chop:
                case ForgeAnimation.Crawl:
                case ForgeAnimation.ProneFire:
                case ForgeAnimation.CrouchFire:
                case ForgeAnimation.Heal:
                case ForgeAnimation.Radio: return 6;
                case ForgeAnimation.Rise: return 10;
                case ForgeAnimation.Float:
                case ForgeAnimation.Phase:
                case ForgeAnimation.Peek: return 8;
                case ForgeAnimation.HandSignal: return 7;
                case ForgeAnimation.Burst: return 7;
                case ForgeAnimation.Salute: return 5;
                case ForgeAnimation.March:
                case ForgeAnimation.Kneel:
                case ForgeAnimation.Sit:
                case ForgeAnimation.Play:
                case ForgeAnimation.Prone:
                case ForgeAnimation.Crouch: return 4;
                default: return 0;
            }
        }

        private static float FieldFramesPerSecond(ForgeAnimation a) =>
            a == ForgeAnimation.Float ? 6f : a == ForgeAnimation.Rise ? 8f : a == ForgeAnimation.March ? 6.666667f : a == ForgeAnimation.Kneel ? 5f
            : a == ForgeAnimation.Sit || a == ForgeAnimation.Prone || a == ForgeAnimation.Crouch ? 3f : a == ForgeAnimation.Play ? 8f
            : a == ForgeAnimation.Crawl ? 6f : a == ForgeAnimation.Heal ? 5f : a == ForgeAnimation.Radio ? 4f
            : a == ForgeAnimation.Carry ? 6.666667f : a == ForgeAnimation.Wave ? 8f : IsFestive(a) ? FestiveFramesPerSecond(a) : IsHero(a) ? HeroFramesPerSecond(a) : a == ForgeAnimation.Stalk ? 5f : 10f;

        private static float[] FieldTimes(ForgeAnimation a)
        {
            switch (a)
            {
                case ForgeAnimation.Cast: return CastTimes;
                case ForgeAnimation.Rise: return RiseTimes;
                case ForgeAnimation.Draw: return DrawTimes;
                case ForgeAnimation.Burst: return BurstTimes;
                case ForgeAnimation.KneelFire: return KneelShootTimes;
                case ForgeAnimation.Salute: return SaluteTimes;
                case ForgeAnimation.TipHat: return TipHatTimes;
                case ForgeAnimation.Dig: return DigTimes;
                case ForgeAnimation.Chop: return ChopTimes;
                case ForgeAnimation.Peek: return PeekTimes;
                case ForgeAnimation.HandSignal: return HandSignalTimes;
                case ForgeAnimation.ProneFire:
                case ForgeAnimation.CrouchFire: return FireCycleTimes;
                default: return null;
            }
        }

        private static bool FieldLoops(ForgeAnimation a) => a == ForgeAnimation.Float || a == ForgeAnimation.March || a == ForgeAnimation.Dig || a == ForgeAnimation.Chop
            || a == ForgeAnimation.Kneel || a == ForgeAnimation.Sit || a == ForgeAnimation.Play
            || IsTactical(a) && a != ForgeAnimation.Peek && a != ForgeAnimation.HandSignal;

        /// <summary>Opacity of a frame (Phase fades out and back in; every other slot is 1).</summary>
        public static float Alpha(ForgeAnimation animation, int frame) =>
            animation != ForgeAnimation.Phase ? 1f : PhaseAlphas[Math.Max(0, Math.Min(PhaseAlphas.Length - 1, frame))];
    }

    public partial struct ForgePose
    {
        /// <summary>The slot places the hands itself (Salute, Dig ...): a firearm is not brought up to aim.</summary>
        public bool Posed;
        /// <summary>Rows of the character still below the ground (Rise): everything under the ground line is cut away.</summary>
        public int Sink;
        /// <summary>How far the frame has faded out (Phase): 0 = solid, 1 = gone.</summary>
        public float Fade;

        /// <summary>The support hand <paramref name = "along"/> px along the weapon from the trigger hand.</summary>
        private static void Support(ref ForgePose p, CharacterRig r, int along)
        {
            var near = ForgeHandPose.Get(r, p, true);
            double a = p.WeaponAngle * Math.PI / 180;
            Hand(ref p, r, false, near.X + Round(Math.Sin(a) * along), near.Y + Round(-Math.Cos(a) * along));
        }

        /// <summary>
        /// The new slots are laid out side-on on the 3/4 front rig (x forward), like every pose: the hand and foot
        /// offsets then mean the same in every view and <see cref = "ForgeHandPose.Get"/> turns them into it.
        /// </summary>
        private static ForgePose FieldPose(ForgeAnimation state, int f, CharacterDefinition d, CharacterRig view)
        {
            var frame = view?.Frame ?? ForgeLayers.Frame(d);
            var r = view != null && view.View == ViewAngle.ThreeQuarterFront ? view
                : new CharacterRig(d.anatomy, view?.CanvasWidth ?? 144, view?.CanvasHeight ?? 112, 17, frame);
            var e = d.equipment ?? new EquipmentParameters();
            bool longGun = e.IsFirearm && !e.IsSidearm;
            int down = Math.Max(0, Math.Min(1, d.anatomy.legLength));
            var p = new ForgePose { HandOffsets = true, WeaponAngle = 80, Posed = true };
            switch (state)
            {
                case ForgeAnimation.Cast:
                {
                    // Both hands come forward at chest height; a spark grows in front of them and flies off.
                    int[] forward = { -3, -1, 0, 1, 1, -2 }, height = { 2, 0, -1, -1, -1, 1 };
                    int[] effect = { 1, 1, 2, 3, 2, 1 }, offset = { 1, 1, 2, 3, 6, 9 };
                    p.BodyY = f == 0 ? down : 0;
                    p.BodyX = f == 3 || f == 4 ? 1 : 0;
                    p.NearHandX = r.TorsoX1 + forward[f] - (r.NearArmX1 - r.NearArmX0) - r.NearArmX0;
                    p.FarHandX = r.TorsoX1 + forward[f] + 1 - (r.FarArmX1 - r.FarArmX0) - r.FarArmX0;
                    p.NearHandY = p.FarHandY = r.TorsoY0 + 1 + height[f] - r.HandY;
                    p.Effect = effect[f];
                    p.EffectX = offset[f];
                    p.WeaponAngle = 55;
                    break;
                }
                case ForgeAnimation.Float:
                {
                    // Glide: hover with a slow bob, lean into the motion, arms and feet trail behind.
                    int[] bob = { 0, -1, -1, -2, -2, -1, -1, 0 };
                    p.Hover = 3;
                    p.RootY = bob[f];
                    p.HeadX = 1;
                    p.BodyX = 1;
                    p.NearHandX = -1 - (f % 4 < 2 ? 0 : 1);
                    p.FarHandX = -1 - (f % 4 < 2 ? 1 : 0);
                    p.NearHandY = p.FarHandY = -1;
                    p.NearFootX = -1;
                    p.FarFootX = -2;
                    p.NearFootY = p.FarFootY = -1;
                    p.WeaponAngle = 100;
                    break;
                }
                case ForgeAnimation.Phase:
                {
                    // Flicker sideways while fading out, reappear one step on.
                    int[] jitter = { 0, 1, -1, 1, 0, -1, 0, 0 };
                    p.RootX = jitter[f];
                    p.Fade = 1f - ForgeAnimationInfo.Alpha(state, f);
                    p.ClosedEyes = f >= 3 && f <= 5;
                    break;
                }
                case ForgeAnimation.Rise:
                {
                    // Out of the ground: arms first, reaching up, then the head and the body; a shake as the feet come free.
                    float[] sink = { 1f, .9f, .78f, .64f, .5f, .37f, .25f, .14f, .05f, 0f };
                    int height = r.Ground - r.HeadY0 + 3;
                    p.Sink = (int)Math.Round(sink[f] * height, MidpointRounding.AwayFromZero);
                    p.RootY = p.Sink;
                    bool reaching = f <= 6;
                    p.NearHandX = reaching ? 2 : 0;
                    p.NearHandY = reaching ? r.HeadY0 - 1 - r.HandY - (f % 2) : 0;
                    p.FarHandX = reaching ? 3 + r.NearArmX0 - r.FarArmX0 : 0;
                    p.FarHandY = reaching ? r.HeadY0 - r.HandY - ((f + 1) % 2) : 0;
                    p.RootX = f == 8 ? 1 : f == 7 ? -1 : 0;
                    p.HeadX = f >= 3 && f <= 6 ? 1 : 0;
                    p.MouthOpen = f >= 4 && f <= 6;
                    // Empty hands claw out of the earth; the gear is back in hand once the body is out.
                    p.Unarmed = f <= 6;
                    p.Posed = f <= 6;
                    break;
                }
                case ForgeAnimation.Draw:
                {
                    // Hand down to the hip, the weapon clears it pointing down, swings up level, fires at 3.
                    if (f == 0)
                    {
                        Hand(ref p, r, true, r.TorsoLeft(r.TorsoY1) - 1, r.PelvisY);
                        p.WeaponAngle = e.IsFirearm ? 170 : 80;
                        p.BodyX = -1;
                        break;
                    }
                    if (f == 1)
                    {
                        Hand(ref p, r, true, r.TorsoX0, r.PelvisY - 1);
                        p.WeaponAngle = e.IsFirearm ? 150 : 80;
                        break;
                    }
                    if (longGun)
                    {
                        // A long gun comes up into the aim (the renderer's firearm pose).
                        p.Posed = false;
                        break;
                    }
                    // From the hip: hand at the belt line, forward of the body.
                    int[] angle = { 0, 0, 100, 78, 86, 90 }, hx = { 0, 0, 1, 0, 1, 1 };
                    p.WeaponAngle = angle[f];
                    Hand(ref p, r, true, r.TorsoX1 + hx[f], r.TorsoY1);
                    p.BodyX = f == 3 ? -1 : 0;
                    break;
                }
                case ForgeAnimation.Burst:
                {
                    // Shots at 1, 3 and 5.
                    int recoil = f % 2 == 1 && f <= 5 ? 1 : 0;
                    p.BodyX = recoil == 1 ? -1 : 0;
                    if (longGun)
                    {
                        p.Posed = false;
                        break;
                    }
                    // From the hip, the free hand fanning between shots.
                    p.WeaponAngle = 90 - recoil * 12;
                    Hand(ref p, r, true, r.TorsoX1 - recoil + p.BodyX, r.TorsoY1);
                    var h = ForgeHandPose.Get(r, p, true);
                    bool fanning = f % 2 == 0;
                    Hand(ref p, r, false, h.X + (fanning ? 0 : 2), h.Y - (fanning ? 2 : 1));
                    break;
                }
                case ForgeAnimation.March:
                {
                    // A steady step with a short stride; a long gun on the shoulder, the free arm swings.
                    bool contact = f % 2 == 0;
                    int stride = d.anatomy.legLength >= 3 ? 2 : 1;
                    p.BodyY = contact ? down : 0;
                    p.NearFootX = contact ? (f == 0 ? stride : -stride) : 0;
                    p.FarFootX = -p.NearFootX;
                    p.NearFootY = f == 3 ? -1 : 0;
                    p.FarFootY = f == 1 ? -1 : 0;
                    p.FarHandX = contact ? (f == 0 ? 1 : -1) : 0;
                    if (longGun)
                    {
                        p.WeaponAngle = -30;
                        Hand(ref p, r, true, r.TorsoX0 - 1, r.TorsoY0 + 2 + p.BodyY);
                    }
                    else if (e.IsFirearm)
                        p.WeaponAngle = 125;
                    else
                        p.NearHandX = -p.FarHandX;
                    break;
                }
                case ForgeAnimation.Salute:
                {
                    int[] stage = { 1, 2, 3, 2, 0 };
                    int s = stage[f];
                    if (longGun)
                    {
                        // Present arms: the gun upright in front of the body, both hands on it.
                        p.WeaponAngle = s >= 2 ? 0 : 45;
                        Hand(ref p, r, true, r.TorsoX1 + 5, r.TorsoY0 + (s >= 2 ? 1 : 2));
                        Support(ref p, r, s >= 2 ? -4 : -3);
                        break;
                    }
                    // Hand salute: fingers to the brow above the near eye; the weapon is put away.
                    p.HideWeapon = true;
                    int[] hx = { r.TorsoX1, r.HeadX1 - 1, r.HeadX1 - 2, r.HeadX1 - 1, r.TorsoX0 };
                    int[] hy = { r.TorsoY0, r.EyeY, r.EyeY - 1, r.EyeY, r.HandY };
                    Hand(ref p, r, true, hx[f], hy[f]);
                    break;
                }
                case ForgeAnimation.TipHat:
                {
                    // Hand to the brim, a nod with closed eyes, hand back down.
                    p.HideWeapon = !e.IsSidearm || f >= 1 && f <= 4;
                    int[] hx = { r.TorsoX0, r.HeadX0, r.HeadX0 - 1, r.HeadX0 - 1, r.HeadX0, r.TorsoX0 };
                    int[] hy = { r.TorsoY0, r.HeadY0 + 4, r.HeadY0 + 3, r.HeadY0 + 3, r.HeadY0 + 4, r.HandY };
                    p.HeadY = f == 3 ? 1 : 0;
                    p.HeadX = f == 3 ? 1 : 0;
                    p.ClosedEyes = f == 3;
                    Hand(ref p, r, true, hx[f], hy[f] + p.HeadY);
                    break;
                }
                case ForgeAnimation.Dig:
                {
                    // Push the blade in, lever back, lift the load and toss it behind. The held tool digs (the stick in the Core).
                    float[] angle = { 108, 116, 120, 100, 75, 55 };
                    int[] hx = { 0, 1, 1, 0, -1, -2 }, hy = { -2, -1, 0, -1, -3, -4 }, lean = { 0, 1, 1, 0, -1, 0 };
                    p.BodyX = lean[f];
                    p.BodyY = f == 2 ? 1 : 0;
                    p.WeaponAngle = angle[f];
                    p.HideWeapon = e.IsFirearm;
                    Hand(ref p, r, true, r.TorsoX1 + hx[f], r.TorsoY0 + hy[f] + p.BodyY);
                    Support(ref p, r, 4);
                    p.NearFootX = f == 1 || f == 2 ? 1 : 0;
                    break;
                }
                case ForgeAnimation.Chop:
                {
                    // Both hands at the end of the haft: up over the shoulder, a fast swing, impact low in front.
                    float[] angle = { -30, 0, 60, 116, 118, 70 };
                    int[] hx = { r.AnchorX - 1, r.AnchorX, r.TorsoX1, r.TorsoX1 + 1, r.TorsoX1 + 1, r.TorsoX1 - 1 };
                    int[] hy = { r.HeadY0 + 2, r.HeadY0 + 1, r.HeadY1, r.TorsoY0 + 1, r.TorsoY0 + 2, r.TorsoY0 - 2 };
                    p.BodyX = f == 3 || f == 4 ? 1 : f == 0 ? -1 : 0;
                    p.BodyY = f == 3 ? 1 : 0;
                    p.WeaponAngle = angle[f];
                    p.HideWeapon = e.IsFirearm;
                    Hand(ref p, r, true, hx[f], hy[f] + p.BodyY);
                    Support(ref p, r, 2);
                    p.NearFootX = f >= 2 && f <= 4 ? 1 : 0;
                    break;
                }
                case ForgeAnimation.Kneel:
                {
                    // Down on one knee, both hands forward and low, a small circling motion (panning, tending a fire).
                    p.BodyY = KneelDrop(r);
                    p.Kneeling = true;
                    p.NearFootX = r.IsLarge ? -3 : -2;
                    p.FarFootX = r.IsLarge ? 2 : 1;
                    int[] cx = { 0, 1, 1, 0 }, cy = { 0, 0, 1, 1 };
                    Hand(ref p, r, false, r.TorsoX1 + 2 + cx[f], r.PelvisY + cy[f] + p.BodyY);
                    Hand(ref p, r, true, r.TorsoX1 + 1 + cx[(f + 2) % 4], r.PelvisY - 1 + cy[(f + 2) % 4] + p.BodyY);
                    p.HideWeapon = true;
                    break;
                }
                case ForgeAnimation.Sit:
                {
                    // Seated on the ground, knees up, forearms on the knees; a slow breath.
                    p.BodyY = Math.Max(0, r.Ground - r.PelvisY);
                    p.NearFootX = p.FarFootX = 3;
                    p.HeadY = f == 2 ? 1 : 0;
                    Hand(ref p, r, true, r.TorsoX1 + 2, r.PelvisY - 1 + p.BodyY);
                    Hand(ref p, r, false, r.TorsoX1 + 3, r.PelvisY - 1 + p.BodyY);
                    p.HideWeapon = !longGun;
                    if (longGun)
                    {
                        // The gun lies across the lap.
                        p.WeaponAngle = 90;
                        Hand(ref p, r, true, r.TorsoX0 + 1, r.PelvisY - 1 + p.BodyY);
                    }
                    break;
                }
                default: // Play
                {
                    // Clapping along: the hands meet in front of the chest every other frame.
                    p.HideWeapon = true;
                    bool meet = f % 2 == 0;
                    p.BodyY = f == 1 ? 1 : 0;
                    Hand(ref p, r, true, r.TorsoX1 + (meet ? 1 : -1), r.TorsoY0 + 1 + p.BodyY);
                    Hand(ref p, r, false, r.TorsoX1 + (meet ? 2 : 3), r.TorsoY0 + (meet ? 1 : 0) + p.BodyY);
                    break;
                }
            }
            return p;
        }
    }
}

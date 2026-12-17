// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    // The army slots (Crawl ... Hand Signal) from the Age of Gunpowder army forge. Grenade Throw is the Core's Throw.
    public static partial class ForgeAnimationInfo
    {
        private static readonly float[] PeekTimes = { .14f, .10f, .10f, .12f, .08f, .14f, .10f, .16f };
        private static readonly float[] HandSignalTimes = { .08f, .10f, .40f, .10f, .10f, .40f, .12f };
        private static readonly float[] FireCycleTimes = { .14f, .07f, .07f, .08f, .10f, .14f };

        internal static bool IsTactical(ForgeAnimation a) => a >= ForgeAnimation.Crawl && a <= ForgeAnimation.HandSignal;
    }

    public partial struct ForgePose
    {
        /// <summary>
        /// Lying on the front (Crawl, Prone, Prone Fire): the renderer lays the body flat. The hands are then given as
        /// px forward of the neck (HandX) and rows from the ground (HandY); the renderer turns them into the view.
        /// </summary>
        public bool Prone;
        /// <summary>The hand positions are final canvas pixels (the renderer sets this for prone frames).</summary>
        public bool ScreenHands;
        /// <summary>Hand signal of the near hand: 1 a fist, 2 pointing, 3 a flat hand.</summary>
        public int Signal;
        /// <summary>The near hand holds a radio handset to the ear.</summary>
        public bool Handset;
        /// <summary>Flag ripple and spin phase (0..3) for theme props; themes set it in their Motion hook.</summary>
        public int Wave;
        /// <summary>Throw: 1 = winding up, 2 = just released, 3 = flying on (for theme props: lit fuses, lassos).</summary>
        public int ThrowStage;
        /// <summary>The bipod is unfolded and rests on the ground (prone machine guns).</summary>
        public bool Bipod;

        /// <summary>The army slots, laid out side-on on the 3/4 front rig like the field slots.</summary>
        private static ForgePose TacticalPose(ForgeAnimation state, int f, CharacterDefinition d, CharacterRig view)
        {
            var frame = view?.Frame ?? ForgeLayers.Frame(d);
            var r = view != null && view.View == ViewAngle.ThreeQuarterFront ? view
                : new CharacterRig(d.anatomy, view?.CanvasWidth ?? 144, view?.CanvasHeight ?? 112, 17, frame);
            var e = d.equipment ?? new EquipmentParameters();
            var p = new ForgePose { HandOffsets = true, WeaponAngle = 80, Posed = true };
            int kneel = Math.Max(1, (r.Ground - r.PelvisY) / 2);
            switch (state)
            {
                case ForgeAnimation.Crawl:
                case ForgeAnimation.Prone:
                case ForgeAnimation.ProneFire:
                    PronePose(ref p, state, f, e, r);
                    break;
                case ForgeAnimation.Crouch:
                {
                    // Down on the heels, the weapon up (a firearm aims), the head turning to watch.
                    Crouched(ref p, kneel);
                    int[] head = { 0, 1, 1, -1 };
                    p.HeadX = head[f];
                    p.Posed = !e.IsFirearm;
                    break;
                }
                case ForgeAnimation.CrouchFire:
                    // Fires at frame 1 (the renderer aims and fires a firearm); without one, watching.
                    Crouched(ref p, kneel);
                    p.Posed = !e.IsFirearm;
                    if (!e.IsFirearm)
                        p.HeadX = f % 3 == 1 ? 1 : 0;
                    break;
                case ForgeAnimation.Peek:
                {
                    // Crouched behind cover: lean out, fire at frame 4, lean back in.
                    Crouched(ref p, kneel);
                    int[] lean = { 0, 1, 2, 2, 2, 2, 1, 0 };
                    p.BodyX = lean[f];
                    p.HeadX = f >= 2 && f <= 5 ? 1 : 0;
                    p.Posed = !e.IsFirearm;
                    break;
                }
                case ForgeAnimation.Heal:
                {
                    // Kneeling over a casualty: both hands low in front, winding a dressing.
                    Crouched(ref p, kneel);
                    p.HideWeapon = true;
                    p.HeadX = 1;
                    p.HeadY = f % 3 == 1 ? 1 : 0;
                    int[] cx = { 0, 1, 2, 1, 0, -1 }, cy = { 0, -1, 0, 1, 1, 0 };
                    Hand(ref p, r, true, r.TorsoX1 + 2 + cx[f], r.PelvisY + p.BodyY + cy[f]);
                    Hand(ref p, r, false, r.TorsoX1 + 3 + cx[(f + 3) % 6], r.PelvisY + p.BodyY - 1 + cy[(f + 3) % 6]);
                    break;
                }
                case ForgeAnimation.Radio:
                {
                    // The handset at the near ear, a nod now and then, the free hand talking.
                    p.HideWeapon = true;
                    p.Handset = true;
                    int[] nod = { 0, 0, 1, 0, 0, 0 };
                    p.HeadY = nod[f];
                    Hand(ref p, r, true, r.HeadX0 + 1, r.EyeY + 2 + p.HeadY);
                    int[] gx = { 1, 2, 3, 2, 1, 1 }, gy = { 1, 0, 0, 1, 2, 2 };
                    Hand(ref p, r, false, r.TorsoX1 + gx[f], r.TorsoY0 + gy[f]);
                    break;
                }
                default: // HandSignal
                {
                    // The fist goes up beside the back of the head (clear of the face), then swings forward to point.
                    p.HideWeapon = true;
                    int[] hx = { r.TorsoX0, r.HeadX0 - 1, r.HeadX0 - 1, r.TorsoX1 + 2, r.TorsoX1 + 5, r.TorsoX1 + 5, r.TorsoX1 };
                    int[] hy = { r.TorsoY0, r.HeadY0 + 2, r.HeadY0 + 2, r.HeadY1 - 1, r.TorsoY0, r.TorsoY0, r.TorsoY1 };
                    int[] signal = { 0, 1, 1, 3, 2, 2, 0 };
                    Hand(ref p, r, true, hx[f], hy[f]);
                    p.Signal = signal[f];
                    p.HeadX = f >= 3 && f <= 5 ? 1 : 0;
                    break;
                }
            }
            return p;
        }

        private static void Crouched(ref ForgePose p, int kneel)
        {
            p.BodyY = kneel;
            p.NearFootX = -2;
            p.FarFootX = 1;
        }

        /// <summary>Crawl, Prone and Prone Fire. The legs (and the head bob) are given standing; the renderer lays them flat.</summary>
        private static void PronePose(ref ForgePose p, ForgeAnimation state, int f, EquipmentParameters e, CharacterRig r)
        {
            p.Prone = true;
            p.WeaponAngle = 90;
            int face = r.HeadX1 - r.HeadX0 - 1; // the front of the face, px forward of the neck
            if (state == ForgeAnimation.Crawl)
            {
                // Elbows and knees: the arms reach forward in turn, the legs bend in turn, the head bobs.
                int[] near = { 4, 5, 6, 5, 4, 3 }, far = { 6, 5, 4, 5, 6, 7 };
                int[] nearLeg = { 0, -1, -2, -1, 0, 0 }, farLeg = { 0, 0, 0, -1, -2, -1 };
                p.NearHandX = near[f];
                p.NearHandY = -1;
                p.FarHandX = far[f];
                p.FarHandY = 0;
                p.WeaponAngle = e.IsSidearm ? 100 : 92;
                p.NearFootY = nearLeg[f];
                p.NearFootX = nearLeg[f] < 0 ? -1 : 0;
                p.FarFootY = farLeg[f];
                p.FarFootX = farLeg[f] < 0 ? -1 : 0;
                p.HeadY = f == 2 || f == 5 ? -1 : 0;
                return;
            }

            // Prone Fire fires at frame 1 (an automatic again at 2): the gun kicks back.
            int recoil = state == ForgeAnimation.ProneFire && (f == 1 || e.IsAutomatic && f == 2) ? 1 : 0;
            if (state == ForgeAnimation.Prone)
                p.HeadY = f == 2 ? 1 : 0;
            if (e.IsSidearm)
            {
                p.NearHandX = p.FarHandX = face + 2 - recoil;
                p.NearHandY = -2;
                p.FarHandY = -1;
                return;
            }
            if (e.IsFirearm)
            {
                p.NearHandX = 3 - recoil;
                p.FarHandX = 8 - recoil;
                p.NearHandY = p.FarHandY = -2;
                return;
            }

            // No gun: the hands rest on the ground in front, the weapon put away; the head comes up to look.
            if (state == ForgeAnimation.ProneFire)
                p.HeadY = f % 3 == 1 ? -1 : 0;
            p.HideWeapon = true;
            p.NearHandX = face + 1;
            p.NearHandY = -1;
            p.FarHandX = face + 2;
            p.FarHandY = 0;
        }
    }
}

// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    // The superhero slots (Beam ... Super Landing) from the Superheroes forge, drawn unarmed. Its Hover and Throw are
    // the Core's. Powers are a theme's: Beam and Blast use the Core's cast spark, the other effects (auras,
    // shockwaves, afterimages) are left to themes. Fly lies flat like Prone, lifted off the ground.
    public static partial class ForgeAnimationInfo
    {
        private static readonly float[] BeamTimes = { .14f, .08f, .06f, .10f, .10f, .10f, .10f, .14f };
        private static readonly float[] BlastTimes = { .12f, .14f, .06f, .07f, .07f, .12f };
        private static readonly float[] ComboTimes = { .10f, .07f, .08f, .07f, .09f, .07f, .14f, .10f, .12f };
        private static readonly float[] SlamTimes = { .12f, .10f, .12f, .05f, .06f, .10f, .14f, .14f };
        private static readonly float[] LandingTimes = { .06f, .05f, .06f, .10f, .14f, .30f, .12f, .12f, .16f };

        internal static bool IsHero(ForgeAnimation a) => a >= ForgeAnimation.Beam && a <= ForgeAnimation.SuperLanding;

        private static int HeroFrameCount(ForgeAnimation a)
        {
            switch (a)
            {
                case ForgeAnimation.Fly:
                case ForgeAnimation.Blast:
                case ForgeAnimation.Dash:
                case ForgeAnimation.HeroPose: return 6;
                case ForgeAnimation.Combo:
                case ForgeAnimation.SuperLanding: return 9;
                case ForgeAnimation.Beam:
                case ForgeAnimation.Charge:
                case ForgeAnimation.Slam: return 8;
                default: return 0;
            }
        }

        private static float HeroFramesPerSecond(ForgeAnimation a) => a == ForgeAnimation.HeroPose ? 5f : a == ForgeAnimation.Fly || a == ForgeAnimation.Dash ? 12f : 10f;

        private static float[] HeroTimes(ForgeAnimation a)
        {
            switch (a)
            {
                case ForgeAnimation.Beam: return BeamTimes;
                case ForgeAnimation.Blast: return BlastTimes;
                case ForgeAnimation.Combo: return ComboTimes;
                case ForgeAnimation.Slam: return SlamTimes;
                case ForgeAnimation.SuperLanding: return LandingTimes;
                default: return null;
            }
        }
    }

    public partial struct ForgePose
    {
        /// <summary>The superhero slots, laid out side-on on the 3/4 front rig like the field slots.</summary>
        private static ForgePose HeroPose(ForgeAnimation state, int f, CharacterDefinition d, CharacterRig view)
        {
            var frame = view?.Frame ?? ForgeLayers.Frame(d);
            var r = view != null && view.View == ViewAngle.ThreeQuarterFront ? view
                : new CharacterRig(d.anatomy, view?.CanvasWidth ?? 144, view?.CanvasHeight ?? 112, 17, frame);
            var p = new ForgePose { HandOffsets = true, WeaponAngle = 80, Posed = true, Unarmed = true };
            double s = r.Scale;
            int K(double v) => (int)Math.Round(v * s, MidpointRounding.AwayFromZero);
            int x0 = r.TorsoX0, x1 = r.TorsoX1, t0 = r.TorsoY0, t1 = r.TorsoY1, hy = r.HandY;
            int th = t1 - t0 + 1;
            // Highest safe lift: the head must stay inside the canvas.
            int maxLift = Math.Max(0, r.HeadY0 - 7);
            int Lift(int v) => Math.Min(v, maxLift);
            switch (state)
            {
                case ForgeAnimation.Fly:
                {
                    // Lying flat in the air (the prone layout), the far fist leading past the head, the near arm along the side.
                    int[] bob = { 0, 0, -1, -1, 0, 0 };
                    int[] kick = { 0, -1, -1, 0, 0, 0 };
                    p.Prone = true;
                    p.RootY = -Lift(K(9)) + bob[f];
                    p.NearFootX = kick[f];
                    p.FarHandX = r.HeadX1 - r.HeadX0 + 2;
                    p.FarHandY = -(r.HeadY1 - r.HeadY0) / 2 - 1;
                    p.NearHandX = -2;
                    p.NearHandY = -1;
                    break;
                }
                case ForgeAnimation.Beam:
                {
                    // Both hands pushed forward at chest height, the power streaming from them in frames 2-6.
                    p.NearFootX = -1;
                    p.FarFootX = 1;
                    p.BodyX = f == 2 ? -1 : 0;
                    int reach = f == 0 ? 1 : f == 7 ? 2 : K(4);
                    Hand(ref p, r, true, x1 + reach, t0 + 1);
                    Hand(ref p, r, false, x1 + reach, t0 + 2);
                    p.Effect = f >= 2 && f <= 6 ? 2 + (f & 1) : 0;
                    p.EffectX = 1;
                    break;
                }
                case ForgeAnimation.Blast:
                {
                    // Draw back, thrust the near palm forward, the blast flies off (frames 2-4).
                    int[] bodyX = { -1, 0, 1, 1, 0, 0 };
                    p.BodyX = bodyX[f];
                    p.NearFootX = f >= 2 && f <= 3 ? -2 : -1;
                    p.FarFootX = f >= 2 && f <= 3 ? 2 : 1;
                    int[] nx = { x0 - 2, x1, x1 + K(5), x1 + K(5), x1 + 3, x1 + 1 };
                    int[] ny = { t0, t0 + 1, t0 + 1, t0 + 1, t0 + 2, hy - 1 };
                    Hand(ref p, r, true, nx[f], ny[f]);
                    Hand(ref p, r, false, x1 + 1, t0 + Math.Min(3, th - 1));
                    int[] effect = { 0, 1, 3, 2, 2, 0 }, offset = { 0, 0, 1, 5, 10, 0 };
                    p.Effect = effect[f];
                    p.EffectX = offset[f];
                    break;
                }
                case ForgeAnimation.Charge:
                {
                    // Crouched, fists clenched low at the sides, shaking with power.
                    p.BodyY = 1;
                    p.NearFootX = -K(2);
                    p.FarFootX = K(2);
                    p.RootX = f == 1 || f == 5 ? 1 : f == 3 ? -1 : 0;
                    p.HeadY = f % 4 == 2 ? 1 : 0;
                    Hand(ref p, r, true, x0 - 2, hy - (f % 2));
                    Hand(ref p, r, false, x1 + 2, hy - ((f + 1) % 2));
                    break;
                }
                case ForgeAnimation.Combo:
                {
                    // Guard, jab, back, cross, back, load, uppercut, hold, guard.
                    int[] bodyX = { 0, 1, 0, 1, 0, 0, 1, 1, 0 };
                    int[] bodyY = { 0, 0, 0, 0, 0, 1, 0, 0, 0 };
                    p.BodyX = bodyX[f];
                    p.BodyY = bodyY[f];
                    p.RootX = f == 3 || f == 6 || f == 7 ? 1 : 0;
                    p.RootY = f == 6 ? -1 : 0;
                    p.NearFootX = f == 3 || f == 6 ? -2 : -1;
                    p.FarFootX = f == 3 || f == 6 || f == 7 ? 2 : 1;
                    int guardX = x1 + 1, guardY = t0 + 1;
                    int nearX = guardX - 1, nearY = guardY + 1, farX = guardX + 1, farY = guardY;
                    switch (f)
                    {
                        case 1: nearX = x1 + K(5); nearY = t0 + 1; break;
                        case 3: farX = x1 + K(6); farY = t0 + 1; break;
                        // The uppercut is thrown with the front (far) arm, never across the face.
                        case 5: farX = x1; farY = hy; break;
                        case 6: farX = x1 + K(3); farY = r.HeadY0 + 1; break;
                        case 7: farX = x1 + K(2); farY = r.HeadY0 + 2; break;
                    }
                    Hand(ref p, r, true, nearX, nearY);
                    Hand(ref p, r, false, farX, farY);
                    break;
                }
                case ForgeAnimation.Slam:
                {
                    // Leap, both fists together overhead, then down into the ground at frame 4.
                    int[] lift = { 0, 4, 6, 2, 0, 0, 0, 0 };
                    int[] crouch = { 1, 0, 0, 0, 2, 2, 1, 0 };
                    p.RootY = -Lift(K(lift[f]));
                    p.BodyY = crouch[f];
                    p.NearFootX = f >= 4 && f <= 6 ? -K(2) : -1;
                    p.FarFootX = f >= 4 && f <= 6 ? K(2) : 1;
                    p.NearFootY = f == 1 || f == 2 ? -1 : 0;
                    p.HeadY = f >= 4 && f <= 5 ? 1 : 0;
                    if (f >= 1 && f <= 2)
                    {
                        Hand(ref p, r, true, r.HeadX0 - 1, r.HeadY0 - 2);
                        Hand(ref p, r, false, r.HeadX0 + 1, r.HeadY0 - 3);
                    }
                    else if (f == 3)
                    {
                        Hand(ref p, r, true, x1 + 2, t0 - 1);
                        Hand(ref p, r, false, x1 + 3, t0 - 1);
                    }
                    else if (f >= 4 && f <= 5)
                    {
                        Hand(ref p, r, true, x1 + 2, r.PelvisY + 1 + p.BodyY);
                        Hand(ref p, r, false, x1 + 3, r.PelvisY + 1 + p.BodyY);
                    }
                    else
                    {
                        Hand(ref p, r, true, x0 - 1, hy);
                        Hand(ref p, r, false, x1 + 1, hy);
                    }
                    break;
                }
                case ForgeAnimation.SuperLanding:
                {
                    // Drop from above into a three-point landing, hold, rise.
                    int[] lift = { 22, 11, 0, 0, 0, 0, 0, 0, 0 };
                    int[] crouch = { 0, 0, 3, 3, 3, 3, 2, 1, 0 };
                    p.RootY = -Lift(K(lift[f]));
                    int c = Math.Min(crouch[f], Math.Max(1, r.Ground - r.PelvisY - 1));
                    if (s > 1) c = (int)Math.Round(c * s);
                    p.BodyY = c;
                    if (f <= 1)
                    {
                        // Falling: legs together, arms up and out.
                        p.NearFootY = -1;
                        Hand(ref p, r, true, x0 - 2, t0 - 1);
                        Hand(ref p, r, false, x1 + 2, t0 - 2);
                    }
                    else if (f <= 5)
                    {
                        // Back knee down, front foot planted, near fist on the ground, far arm swept back.
                        p.NearFootX = -K(3);
                        p.FarFootX = K(2);
                        p.HeadX = 1;
                        p.HeadY = 1;
                        Hand(ref p, r, true, r.AnchorX + 1, r.Ground);
                        Hand(ref p, r, false, x0 - 3, t0 + 1 + c);
                    }
                    else
                    {
                        p.NearFootX = f == 6 ? -K(2) : -1;
                        p.FarFootX = f == 6 ? K(2) : 1;
                        p.HeadY = f == 6 ? 1 : 0;
                        Hand(ref p, r, true, f == 6 ? x0 : x0 - 1, f == 6 ? hy + 1 : hy);
                        Hand(ref p, r, false, x1 + 1, f == 6 ? hy : hy - 1);
                    }
                    break;
                }
                case ForgeAnimation.Dash:
                {
                    // A leaning sprint, arms swept back.
                    p.Running = true;
                    p.FallAngle = 18;
                    bool near = f % 2 == 0;
                    int stride = Math.Max(1, Math.Min(3, r.LegLength));
                    p.NearFootX = near ? stride : -stride;
                    p.FarFootX = -p.NearFootX;
                    p.NearFootY = near ? 0 : -1;
                    p.FarFootY = near ? -1 : 0;
                    p.BodyX = 1;
                    p.RootY = f % 3 == 1 ? -1 : 0;
                    Hand(ref p, r, true, x0 - 3, hy - 1);
                    Hand(ref p, r, false, x0 - 1, hy);
                    break;
                }
                default: // HeroPose
                {
                    // Feet apart, fists on the hips, a glance forward.
                    p.NearFootX = -K(2);
                    p.FarFootX = K(2);
                    p.HeadX = f >= 2 && f <= 4 ? 1 : 0;
                    Hand(ref p, r, true, x0 - 1, t1);
                    Hand(ref p, r, false, x1 + 1, t1);
                    break;
                }
            }
            return p;
        }
    }
}

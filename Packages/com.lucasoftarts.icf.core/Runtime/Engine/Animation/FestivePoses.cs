// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    // The festive slots (Dance ... Sneak) from the Christmas forge, drawn unarmed. Its Throw and Wave are the Core's;
    // its props (snowball, songbook, bell) belong to a theme: Give hands over the Carry crate, the others go empty-handed.
    public static partial class ForgeAnimationInfo
    {
        private static readonly float[] GiveTimes = { .14f, .12f, .12f, .16f, .18f, .24f };
        private static readonly float[] RingTimes = { .09f, .07f, .09f, .07f, .09f, .07f };

        internal static bool IsFestive(ForgeAnimation a) => a >= ForgeAnimation.Dance && a <= ForgeAnimation.Sneak;

        private static int FestiveFrameCount(ForgeAnimation a) => !IsFestive(a) ? 0 : a == ForgeAnimation.Give || a == ForgeAnimation.Ring ? 6 : 8;

        private static float FestiveFramesPerSecond(ForgeAnimation a) => a == ForgeAnimation.Sing ? 5f : a == ForgeAnimation.Dance ? 8f : 6f;

        private static float[] FestiveTimes(ForgeAnimation a) => a == ForgeAnimation.Give ? GiveTimes : a == ForgeAnimation.Ring ? RingTimes : null;
    }

    public partial struct ForgePose
    {
        /// <summary>The festive slots, laid out side-on on the 3/4 front rig like the field slots.</summary>
        private static ForgePose FestivePose(ForgeAnimation state, int f, CharacterDefinition d, CharacterRig view)
        {
            var frame = view?.Frame ?? ForgeLayers.Frame(d);
            var r = view != null && view.View == ViewAngle.ThreeQuarterFront ? view
                : new CharacterRig(d.anatomy, view?.CanvasWidth ?? 144, view?.CanvasHeight ?? 112, 17, frame);
            var p = new ForgePose { HandOffsets = true, WeaponAngle = 80, Posed = true, Unarmed = true };
            int front = r.TorsoX1, back = r.TorsoX0, chest = r.TorsoY0 + 1, shoulder = r.ArmY0, top = r.HeadY0;
            int big = r.Size == SizeClass.Large ? 2 : 0;
            int nearX = r.NearArmX0, nearY = r.HandY, farX = r.FarArmX0, farY = r.HandY + 1;
            switch (state)
            {
                case ForgeAnimation.Give:
                {
                    // Hold the box out with both hands, a small bow, a word (holds the last frame).
                    int[] reach = { 0, 1, 3, 4, 4, 4 }, lift = { 3, 2, 1, 0, 0, 0 };
                    p.BodyX = f >= 3 ? 1 : 0;
                    p.HeadX = f >= 4 ? 1 : 0;
                    p.HeadY = f == 4 ? 1 : 0;
                    nearX = front + reach[f] + big;
                    nearY = chest + lift[f] + 1;
                    farX = nearX + 3 + big;
                    farY = nearY;
                    p.NearFootX = f >= 3 ? 1 : 0;
                    p.Load = true;
                    p.MouthOpen = f == 5;
                    break;
                }
                case ForgeAnimation.Sing:
                {
                    // Hands together in front of the chest, the head swaying with the tune.
                    int[] headX = { 0, 0, 1, 1, 0, 0, 1, 1 }, headY = { 0, -1, -1, 0, 0, -1, -1, 0 };
                    p.HeadX = headX[f];
                    p.HeadY = headY[f];
                    p.BodyY = f == 3 || f == 7 ? 1 : 0;
                    nearX = front + 1;
                    nearY = chest + 2;
                    farX = front + 4 + big;
                    farY = chest + 1;
                    p.MouthOpen = f % 4 != 3;
                    p.ClosedEyes = f == 2 || f == 6;
                    break;
                }
                case ForgeAnimation.Ring:
                {
                    // The near hand up in front, shaking (a bell in a theme).
                    int[] shakeX = { 0, 1, 0, -1, 0, 1 }, shakeY = { 0, -1, 0, -1, 0, -1 };
                    p.BodyY = f % 3 == 2 ? 1 : 0;
                    nearX = front + 2 + shakeX[f] + big;
                    nearY = Math.Min(shoulder - 3, top + 3) + shakeY[f] - big;
                    farX = front + 1;
                    farY = r.HandY;
                    p.MouthOpen = f % 2 == 1;
                    break;
                }
                case ForgeAnimation.Skate:
                {
                    // Push with the near skate, glide, push with the far skate, glide.
                    int[] nearFoot = { -1, -3, -3, -1, 1, 1, 1, 0 }, farFoot = { 1, 1, 1, 0, -1, -3, -3, -1 };
                    int[] nearLift = { 0, 0, -1, 0, 0, 0, 0, 0 }, farLift = { 0, 0, 0, 0, 0, 0, -1, 0 };
                    p.BodyX = 1;
                    p.HeadX = 1;
                    p.BodyY = f % 4 == 1 || f % 4 == 2 ? 1 : 0;
                    p.NearFootX = nearFoot[f];
                    p.FarFootX = farFoot[f];
                    p.NearFootY = nearLift[f];
                    p.FarFootY = farLift[f];
                    bool nearPush = f < 4;
                    nearX = nearPush ? front + 2 + big : back - 3 - big;
                    nearY = nearPush ? chest + 1 : chest;
                    farX = nearPush ? back - 1 : front + 3 + big;
                    farY = nearPush ? chest + 1 : chest;
                    break;
                }
                case ForgeAnimation.Dance:
                {
                    // Hop from foot to foot, one arm up and the other down, then swap.
                    int[] rootY = { 0, -2, -1, 0, 0, -2, -1, 0 };
                    int[] nearFoot = { 0, 2, 1, 0, 0, -1, 0, 0 }, farFoot = { 0, 1, 0, 0, 0, 2, 1, 0 };
                    int[] nearLift = { 0, -1, -1, 0, 0, 0, 0, 0 }, farLift = { 0, 0, 0, 0, 0, -1, -1, 0 };
                    p.RootY = rootY[f];
                    p.BodyY = f == 3 || f == 7 ? 1 : 0;
                    p.NearFootX = nearFoot[f];
                    p.FarFootX = farFoot[f];
                    p.NearFootY = nearLift[f];
                    p.FarFootY = farLift[f];
                    bool nearUp = f < 4;
                    nearX = nearUp ? r.NearArmX0 - 1 - big : front + 1;
                    nearY = nearUp ? top + 2 : r.TorsoY1;
                    farX = nearUp ? front + 1 : r.FarArmX0 + 2 + big;
                    farY = nearUp ? r.TorsoY1 : top + 1;
                    p.MouthOpen = f == 1 || f == 5;
                    break;
                }
                default: // Sneak
                {
                    // Low, on tiptoe, hands up in front.
                    int[] nearFoot = { -1, 0, 1, 2, 2, 1, 0, -1 }, farFoot = { 2, 1, 0, -1, -1, 0, 1, 2 };
                    int[] nearLift = { 0, -1, -2, -1, 0, 0, 0, 0 }, farLift = { 0, 0, 0, 0, 0, -1, -2, -1 };
                    p.BodyY = 1;
                    p.BodyX = f == 2 || f == 3 || f == 6 || f == 7 ? 1 : 0;
                    p.HeadX = 1;
                    p.HeadY = f % 4 == 1 ? -1 : 0;
                    p.NearFootX = nearFoot[f];
                    p.FarFootX = farFoot[f];
                    p.NearFootY = nearLift[f];
                    p.FarFootY = farLift[f];
                    nearX = front + 1;
                    nearY = chest + 1;
                    farX = front + 3 + big;
                    farY = chest;
                    break;
                }
            }
            Hand(ref p, r, true, nearX, nearY);
            Hand(ref p, r, false, farX, farY);
            return p;
        }
    }
}

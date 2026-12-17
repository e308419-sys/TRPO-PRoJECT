// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Collections.Generic;

namespace LucasoftArts.InfiniteCharacterForge
{
    public enum ForgeAnimation
    {
        Idle = 0,
        Walk = 1,
        Jump = 2,
        Die = 3,
        Hurt = 4,
        Block = 5,
        Celebrate = 6,
        Attack = 7,
        Roll = 8,
        Run = 9,
        Reload = 10,
        Attack1 = 11,
        Attack2 = 12,
        Shoot = 13,
        // ---- Zombie slots (1.0 RC2, from the Age of Gunpowder Edition) ----
        /// <summary>Zombie walk: a dragging, lurching step with both arms reaching forward. Drawn unarmed.</summary>
        Shamble = 14,
        /// <summary>Zombie idle: swaying in place, arms forward, head lolling, mouth working. Drawn unarmed.</summary>
        Lurch = 15,
        /// <summary>Lunge and grab with both hands. Drawn unarmed; strikes at frame 3.</summary>
        Grab = 16,
        /// <summary>Hold on, lunge with the head and bite. Drawn unarmed; strikes at frame 3.</summary>
        Bite = 17,
        // ---- Space combat (1.0 RC2) ----
        /// <summary>
        /// Take a grenade from the belt, arm it (its light comes on), wind up and throw it overhand: it leaves the hand at
        /// frame 5 and flies on. The weapon is put away meanwhile.
        /// </summary>
        Throw = 18,
        /// <summary>Drop to one knee, aim and fire (frame 3), stay down to the end of the clip.</summary>
        KneelShoot = 19,
        /// <summary>Hover above the ground on thrusters (the jetpack, or grav jets at the boots), weapon ready (loops).</summary>
        Hover = 20,
        // ---- From the other forges (Core 1.0): magic, the undead, the frontier and the field ----
        /// <summary>Cast a spell from the hand: a spark grows in front of it and flies off.</summary>
        Cast = 21,
        /// <summary>Claw out of the ground: the hands first, then the head and the body.</summary>
        Rise = 22,
        /// <summary>Glide above the ground with a slow bob (loops).</summary>
        Float = 23,
        /// <summary>Flicker and fade out, then come back one step on.</summary>
        Phase = 24,
        /// <summary>Quick draw from the hip.</summary>
        Draw = 25,
        /// <summary>Several shots in a row (from the hip with a sidearm or the stick).</summary>
        Burst = 26,
        /// <summary>The same as Kneel Shoot (the name the field forges use).</summary>
        KneelFire = 27,
        /// <summary>A steady march, the weapon on the shoulder (loops).</summary>
        March = 28,
        Salute = 29,
        TipHat = 30,
        /// <summary>Dig with the held tool (the stick until a theme gives a spade; loops).</summary>
        Dig = 31,
        /// <summary>Chop with both hands on the haft (loops).</summary>
        Chop = 32,
        /// <summary>Down on one knee, hands busy low in front (loops).</summary>
        Kneel = 33,
        /// <summary>Seated on the ground, knees up (loops).</summary>
        Sit = 34,
        /// <summary>Clap along (a theme draws an instrument; loops).</summary>
        Play = 35,
        /// <summary>Crawl on elbows and knees (loops).</summary>
        Crawl = 36,
        /// <summary>Lying on the front, weapon ready (loops).</summary>
        Prone = 37,
        /// <summary>Fire lying on the front (fires at frame 1; loops).</summary>
        ProneFire = 38,
        /// <summary>Down on the heels, weapon up (loops).</summary>
        Crouch = 39,
        /// <summary>Fire crouched (fires at frame 1; loops).</summary>
        CrouchFire = 40,
        /// <summary>Lean out of cover, fire at frame 4, lean back.</summary>
        Peek = 41,
        /// <summary>Kneel and dress a wound (loops).</summary>
        Heal = 42,
        /// <summary>Talk into a radio handset (loops).</summary>
        Radio = 43,
        /// <summary>Fist up (halt), then point forward.</summary>
        HandSignal = 44,
        /// <summary>Walk with a crate in both hands (loops).</summary>
        Carry = 45,
        /// <summary>Cast a line with the held tool; holds the last frame.</summary>
        Fish = 46,
        /// <summary>Bend down, pick something up, look at it.</summary>
        Gather = 47,
        /// <summary>Short one-handed blows (hits at frames 2 and 4).</summary>
        Hammer = 48,
        /// <summary>A hoe stroke into the soil (lands at frame 5).</summary>
        Hoe = 49,
        /// <summary>A pick swing (lands at frame 5).</summary>
        Mine = 50,
        /// <summary>Trip and catch the balance.</summary>
        Stumble = 51,
        /// <summary>Lift the held tool and tip it to pour (frame 3).</summary>
        Water = 52,
        /// <summary>Wave with the free hand (loops).</summary>
        Wave = 53,
        /// <summary>Hop from foot to foot, arms swapping up and down (loops).</summary>
        Dance = 54,
        /// <summary>Hold out a gift with both hands; holds the last frame.</summary>
        Give = 55,
        /// <summary>Shake a raised hand (a bell in a theme; loops).</summary>
        Ring = 56,
        /// <summary>Sing, the head swaying (loops).</summary>
        Sing = 57,
        /// <summary>Skate, pushing with each foot in turn (loops).</summary>
        Skate = 58,
        /// <summary>Tiptoe, low (loops).</summary>
        Sneak = 59,
        /// <summary>A continuous power stream from both hands (frames 2-6).</summary>
        Beam = 60,
        /// <summary>Thrust a palm and throw a power blast (frame 2).</summary>
        Blast = 61,
        /// <summary>Power up, crouched and shaking (loops).</summary>
        Charge = 62,
        /// <summary>Jab, cross and uppercut.</summary>
        Combo = 63,
        /// <summary>A leaning sprint, arms swept back (loops).</summary>
        Dash = 64,
        /// <summary>Fly flat through the air, a fist leading (loops).</summary>
        Fly = 65,
        /// <summary>Fists on the hips, feet apart (loops).</summary>
        HeroPose = 66,
        /// <summary>Leap and slam both fists into the ground (frame 4).</summary>
        Slam = 67,
        /// <summary>Drop from above into a three-point landing (frame 2), hold, rise.</summary>
        SuperLanding = 68,
        /// <summary>Long, slow, leaning steps, the weapon low in front (loops).</summary>
        Stalk = 69,
        /// <summary>Spring forward with both hands out (strikes at frame 3).</summary>
        Lunge = 70,
        [Obsolete("Hit is an incoming hit reaction. Use Hurt for reactions and Attack for strikes.")]
        Hit = Hurt
    }

    /// <summary>Stable frame counts shared by runtime, editor and baked assets.</summary>
    public static partial class ForgeAnimationInfo
    {
        public const int Count = 71;
        public static readonly string[] Names =
        {
            "Idle",
            "Walk",
            "Jump",
            "Die",
            "Hurt",
            "Block",
            "Celebrate",
            "Attack",
            "Roll",
            "Run",
            "Reload",
            "Attack1",
            "Attack2",
            "Shoot",
            "Shamble",
            "Lurch",
            "Grab",
            "Bite",
            "Throw",
            "KneelShoot",
            "Hover", "Cast", "Rise", "Float", "Phase", "Draw", "Burst", "KneelFire", "March", "Salute", "TipHat", "Dig", "Chop", "Kneel", "Sit", "Play",
            "Crawl", "Prone", "ProneFire", "Crouch", "CrouchFire", "Peek", "Heal", "Radio", "HandSignal",
            "Carry", "Fish", "Gather", "Hammer", "Hoe", "Mine", "Stumble", "Water", "Wave",
            "Dance", "Give", "Ring", "Sing", "Skate", "Sneak",
            "Beam", "Blast", "Charge", "Combo", "Dash", "Fly", "HeroPose", "Slam", "SuperLanding",
            "Stalk", "Lunge"
        };
        public static string Name(ForgeAnimation animation)
        {
            Validate(animation);
            return (int)animation < Count ? Names[(int)animation] : ForgeCatalog.Slot(animation).Name;
        }

        public static int FrameCount(ForgeAnimation animation)
        {
            Validate(animation);
            if ((int)animation >= Count)
                return ForgeCatalog.Slot(animation).Times.Length;
            int field = Math.Max(Math.Max(FieldFrameCount(animation), CozyFrameCount(animation)), Math.Max(Math.Max(FestiveFrameCount(animation), HeroFrameCount(animation)), HorrorFrameCount(animation)));
            if (field > 0)
                return field;
            switch (animation)
            {
                case ForgeAnimation.Idle:
                    return 7;
                case ForgeAnimation.Walk:
                    return 4;
                case ForgeAnimation.Run:
                    return 4;
                case ForgeAnimation.Reload:
                    return 6;
                case ForgeAnimation.Attack1:
                    return 5;
                case ForgeAnimation.Attack2:
                    return 8;
                case ForgeAnimation.Shoot:
                    return 5;
                case ForgeAnimation.Jump:
                    return 10;
                case ForgeAnimation.Die:
                    return 10;
                case ForgeAnimation.Hurt:
                    return 3;
                case ForgeAnimation.Block:
                    return 6;
                case ForgeAnimation.Attack:
                    return 10;
                case ForgeAnimation.Roll:
                    return 12;
                case ForgeAnimation.Shamble:
                case ForgeAnimation.Lurch:
                case ForgeAnimation.Grab:
                case ForgeAnimation.KneelShoot:
                case ForgeAnimation.Hover:
                    return 6;
                case ForgeAnimation.Bite:
                    return 7;
                case ForgeAnimation.Throw:
                    return 8;
                default:
                    return 8;
            }
        }

        public static float FramesPerSecond(ForgeAnimation animation)
        {
            Validate(animation);
            if ((int)animation >= Count)
                return (float)(FrameCount(animation) / FrameStart(animation, FrameCount(animation)));
            return animation == ForgeAnimation.Run ? 10f : animation == ForgeAnimation.Roll ? 12f : animation == ForgeAnimation.Idle ? 4f : animation == ForgeAnimation.Walk ? 6.666667f : animation == ForgeAnimation.Hurt ? 7.5f
                : animation == ForgeAnimation.Shamble ? 5f : animation == ForgeAnimation.Lurch ? 4f : animation == ForgeAnimation.Hover ? 6f : FieldFramesPerSecond(animation);
        }

        private static readonly float[] IdleTimes =
        {
            .30f,
            .30f,
            .15f,
            .22f,
            .09f,
            .30f,
            .15f
        };
        private static readonly float[] HurtTimes =
        {
            .08f,
            .16f,
            .16f
        };
        private static readonly float[] ReloadTimes =
        {
            .12f,
            .10f,
            .10f,
            .11f,
            .11f,
            .16f
        };
        private static readonly float[] ThrustTimes =
        {
            .10f,
            .14f,
            .07f,
            .18f,
            .12f
        };
        private static readonly float[] OverheadTimes =
        {
            .10f,
            .12f,
            .12f,
            .08f,
            .07f,
            .10f,
            .12f,
            .14f
        };
        private static readonly float[] ShootTimes =
        {
            .10f,
            .14f,
            .16f,
            .08f,
            .14f
        };
        private static readonly float[] ShambleTimes = { .20f, .16f, .22f, .26f, .20f, .18f };
        private static readonly float[] LurchTimes = { .30f, .26f, .34f, .30f, .26f, .32f };
        private static readonly float[] GrabTimes = { .18f, .08f, .10f, .16f, .12f, .14f };
        private static readonly float[] BiteTimes = { .12f, .14f, .07f, .14f, .10f, .12f, .16f };
        private static readonly float[] ThrowTimes = { .14f, .16f, .14f, .12f, .08f, .06f, .12f, .18f };
        private static readonly float[] KneelShootTimes = { .12f, .12f, .14f, .08f, .14f, .20f };

        public static float FrameSeconds(ForgeAnimation animation, int frame)
        {
            frame = Math.Max(0, Math.Min(FrameCount(animation) - 1, frame));
            if ((int)animation >= Count)
                return ForgeCatalog.Slot(animation).Times[frame];
            var field = FieldTimes(animation) ?? CozyTimes(animation) ?? FestiveTimes(animation) ?? HeroTimes(animation) ?? HorrorTimes(animation);
            if (field != null)
                return field[frame];
            switch (animation)
            {
                case ForgeAnimation.Shamble: return ShambleTimes[frame];
                case ForgeAnimation.Lurch: return LurchTimes[frame];
                case ForgeAnimation.Grab: return GrabTimes[frame];
                case ForgeAnimation.Bite: return BiteTimes[frame];
                case ForgeAnimation.Throw: return ThrowTimes[frame];
                case ForgeAnimation.KneelShoot: return KneelShootTimes[frame];
            }
            if (animation == ForgeAnimation.Attack1)
                return ThrustTimes[frame];
            if (animation == ForgeAnimation.Attack2)
                return OverheadTimes[frame];
            if (animation == ForgeAnimation.Shoot)
                return ShootTimes[frame];
            if (animation == ForgeAnimation.Idle)
                return IdleTimes[frame];
            if (animation == ForgeAnimation.Hurt)
                return HurtTimes[frame];
            if (animation == ForgeAnimation.Reload)
                return ReloadTimes[frame];
            return 1f / FramesPerSecond(animation);
        }

        public static double FrameStart(ForgeAnimation animation, int frame)
        {
            double t = 0;
            for (int i = 0; i < Math.Min(frame, FrameCount(animation)); i++)
                t += FrameSeconds(animation, i);
            return t;
        }

        public static int FrameAt(ForgeAnimation animation, double seconds)
        {
            for (int i = 0; i < FrameCount(animation); i++)
            {
                seconds -= FrameSeconds(animation, i);
                if (seconds < 0)
                    return i;
            }

            return FrameCount(animation) - 1;
        }

        public static bool Loops(ForgeAnimation animation) => (int)animation >= Count ? ForgeCatalog.Slot(animation)?.Loops == true : animation == ForgeAnimation.Idle || animation == ForgeAnimation.Walk || animation == ForgeAnimation.Run || animation == ForgeAnimation.Celebrate
            || animation == ForgeAnimation.Shamble || animation == ForgeAnimation.Lurch || animation == ForgeAnimation.Hover || FieldLoops(animation)
            || animation == ForgeAnimation.Carry || animation == ForgeAnimation.Wave || IsFestive(animation) && animation != ForgeAnimation.Give
            || animation == ForgeAnimation.Fly || animation == ForgeAnimation.Charge || animation == ForgeAnimation.HeroPose || animation == ForgeAnimation.Dash || animation == ForgeAnimation.Stalk;
        /// <summary>The zombie slots (Shamble, Lurch, Grab, Bite) draw the character unarmed, with both arms reaching forward.</summary>
        public static bool IsZombie(ForgeAnimation animation) => animation >= ForgeAnimation.Shamble && animation <= ForgeAnimation.Bite;
        /// <summary>Firing slots: Shoot fires at frame 2, Kneel Shoot at frame 3.</summary>
        public static bool IsFiring(ForgeAnimation animation) => ShotFrame(animation) >= 0;
        /// <summary>Frame in which a firing slot fires (Shoot 2, Kneel Shoot 3), or -1.</summary>
        public static int ShotFrame(ForgeAnimation animation) => (int)animation >= Count ? FirstShot(animation) : animation == ForgeAnimation.Shoot ? 2 : animation == ForgeAnimation.KneelShoot || animation == ForgeAnimation.KneelFire ? 3
            : animation == ForgeAnimation.ProneFire || animation == ForgeAnimation.CrouchFire ? 1 : animation == ForgeAnimation.Peek ? 4 : -1;
        /// <summary>
        /// The frame in which a strike lands (Attack 5, Attack1 2, Attack2 4, Grab 3, Bite 3), a throw leaves the hand
        /// (Throw 5), or -1.
        /// </summary>
        public static int StrikeFrame(ForgeAnimation animation)
        {
            if ((int)animation >= Count)
                return ForgeCatalog.Slot(animation)?.StrikeFrame ?? -1;
            switch (animation)
            {
                case ForgeAnimation.Attack: return 5;
                case ForgeAnimation.Attack1: return 2;
                case ForgeAnimation.Attack2: return 4;
                case ForgeAnimation.Grab:
                case ForgeAnimation.Bite: return 3;
                case ForgeAnimation.Throw: return 5;
                case ForgeAnimation.Chop: return 3;
                case ForgeAnimation.Dig: return 2;
                case ForgeAnimation.Mine:
                case ForgeAnimation.Hoe: return 5;
                case ForgeAnimation.Hammer: return 2;
                case ForgeAnimation.Water:
                case ForgeAnimation.Gather: return 3;
                case ForgeAnimation.Fish: return 6;
                case ForgeAnimation.Slam: return 4;
                case ForgeAnimation.SuperLanding: return 2;
                case ForgeAnimation.Lunge: return 3;
                default: return -1;
            }
        }
        public static bool HoldsLastFrame(ForgeAnimation animation) => (int)animation >= Count ? ForgeCatalog.Slot(animation)?.HoldsLastFrame == true : animation == ForgeAnimation.Die || animation == ForgeAnimation.Block || animation == ForgeAnimation.Fish || animation == ForgeAnimation.Give;
        public static void Validate(ForgeAnimation animation)
        {
            if ((int)animation < 0 || (int)animation >= Count && ForgeCatalog.Slot(animation) == null)
                throw new ArgumentOutOfRangeException(nameof(animation));
        }

        /// <summary>A Core animation or a theme slot registered with <see cref = "ForgeCatalog.Register"/>.</summary>
        public static bool IsAvailable(ForgeAnimation animation) => (int)animation >= 0 && ((int)animation < Count || ForgeCatalog.Slot(animation) != null);

        /// <summary>A theme slot (see <see cref = "AnimationSlot"/>), not a Core animation.</summary>
        public static bool IsThemeSlot(ForgeAnimation animation) => (int)animation >= Count && ForgeCatalog.Slot(animation) != null;

        /// <summary>Every animation a character can play: the Core's (<see cref = "Count"/>, in id order), then the registered theme slots.</summary>
        public static List<ForgeAnimation> All
        {
            get
            {
                var list = new List<ForgeAnimation>(Count + 16);
                for (int i = 0; i < Count; i++) list.Add((ForgeAnimation)i);
                list.AddRange(ForgeCatalog.SlotIds);
                return list;
            }
        }

        /// <summary>The names of <see cref = "All"/>, in the same order (for menus).</summary>
        public static string[] AllNames
        {
            get
            {
                var all = All;
                var names = new string[all.Count];
                for (int i = 0; i < names.Length; i++) names[i] = Name(all[i]);
                return names;
            }
        }

        /// <summary>Every frame a round is fired in (Shoot: frame 2; a theme slot may fire several), empty for none.</summary>
        public static int[] ShotFrames(ForgeAnimation animation)
        {
            if ((int)animation >= Count)
                return (int[])(ForgeCatalog.Slot(animation)?.ShotFrames?.Clone() ?? new int[0]);
            int shot = ShotFrame(animation);
            return shot >= 0 ? new[] { shot } : new int[0];
        }

        private static int FirstShot(ForgeAnimation animation)
        {
            var shots = ForgeCatalog.Slot(animation)?.ShotFrames;
            return shots != null && shots.Length > 0 ? shots[0] : -1;
        }
    }

    /// <summary>Pixel-space pose. No world movement; gameplay owns physics and locomotion.</summary>
    public partial struct ForgePose
    {
        public int BodyX, HeadX, HeadY, NearHandX, NearHandY, FarHandX, FarHandY, Effect, EffectX;
        public bool HandOffsets, Flash, Reloading;
        public int BodyY, RootX, RootY, NearFootX, FarFootX, NearFootY, FarFootY;
        public float NearArmAngle, FarArmAngle, FallAngle;
        public bool ClosedEyes;
        public int AttackReach;
        public float WeaponAngle;
        public bool Rolling, Running;
        public float RollAngle, Collapse;
        /// <summary>The mouth is open in this frame (zombie slots; a zombie's slack jaw is open in every frame).</summary>
        public bool MouthOpen;
        /// <summary>Unarmed pose: weapons and shields are not drawn (the zombie slots).</summary>
        public bool Unarmed;
        /// <summary>The weapon is put away (Throw): the hands are busy.</summary>
        public bool HideWeapon;
        /// <summary>Throw: 1 grenade in hand, 2 armed (its light on), 3-5 in flight (just thrown, top of the arc, far out).</summary>
        public int Grenade;
        /// <summary>Rows the whole character is lifted off the ground (Hover).</summary>
        public int Hover;
        /// <summary>Thrusters fire in this frame (Hover).</summary>
        public bool Thrust;
        /// <summary>Kneeling (Kneel Shoot): the legs fold under the lowered body.</summary>
        public bool Kneeling;

        public static ForgePose Sample(ForgeAnimation animation, int frame, CharacterDefinition definition = null, CharacterRig rig = null)
        {
            if ((int)animation >= ForgeAnimationInfo.Count)
            {
                // A theme slot sampled on foot: its own pose, or the pose of its Core animation at the matching frame.
                ForgeAnimationInfo.Validate(animation);
                var slot = ForgeCatalog.Slot(animation);
                frame = Math.Max(0, Math.Min(slot.Times.Length - 1, frame));
                return slot.Pose != null ? slot.Pose(frame, definition ?? new CharacterDefinition(), rig) : Sample(slot.OnFoot, slot.OnFootFrame(frame), definition, rig);
            }
            int count = ForgeAnimationInfo.FrameCount(animation);
            frame = Math.Max(0, Math.Min(count - 1, frame));
            if (ForgeAnimationInfo.IsZombie(animation))
                return ZombiePose(animation, frame, definition ?? new CharacterDefinition(), rig);
            if (animation == ForgeAnimation.KneelFire)
                animation = ForgeAnimation.KneelShoot;
            if (ForgeAnimationInfo.IsHorror(animation))
                return HorrorPose(animation, frame, definition ?? new CharacterDefinition(), rig);
            if (ForgeAnimationInfo.IsHero(animation))
                return HeroPose(animation, frame, definition ?? new CharacterDefinition(), rig);
            if (ForgeAnimationInfo.IsFestive(animation))
                return FestivePose(animation, frame, definition ?? new CharacterDefinition(), rig);
            if (ForgeAnimationInfo.IsCozy(animation))
                return CozyPose(animation, frame, definition ?? new CharacterDefinition(), rig);
            if (ForgeAnimationInfo.IsTactical(animation))
                return TacticalPose(animation, frame, definition ?? new CharacterDefinition(), rig);
            if (animation >= ForgeAnimation.Cast)
                return FieldPose(animation, frame, definition ?? new CharacterDefinition(), rig);
            if (animation == ForgeAnimation.Throw || animation == ForgeAnimation.KneelShoot || animation == ForgeAnimation.Hover)
                return SpacePose(animation, frame, definition ?? new CharacterDefinition(), rig);
            if (animation == ForgeAnimation.Idle || animation == ForgeAnimation.Walk || animation == ForgeAnimation.Run || animation == ForgeAnimation.Hurt || animation == ForgeAnimation.Reload)
                return AdaptedMotion(animation, frame, definition ?? new CharacterDefinition(), rig);
            if (animation == ForgeAnimation.Attack1 || animation == ForgeAnimation.Attack2 || animation == ForgeAnimation.Shoot)
                return CombatPose(animation, frame, definition ?? new CharacterDefinition(), rig);
            double cycle = frame * Math.PI * 2 / count;
            var p = new ForgePose
            {
                WeaponAngle = 80
            };
            switch (animation)
            {
                case ForgeAnimation.Jump:
                    int[] jump =
                    {
                        0,
                        1,
                        -2,
                        -5,
                        -7,
                        -7,
                        -5,
                        -2,
                        1,
                        0
                    };
                    p.RootY = jump[frame];
                    p.NearArmAngle = frame >= 2 && frame <= 7 ? -100 : 15;
                    p.FarArmAngle = -p.NearArmAngle;
                    p.NearFootY = p.FarFootY = frame >= 3 && frame <= 6 ? -1 : 0;
                    p.NearFootX = -1;
                    p.FarFootX = 1;
                    break;
                case ForgeAnimation.Die:
                    float[] collapse =
                    {
                        0,
                        .10f,
                        .25f,
                        .46f,
                        .68f,
                        .86f,
                        1,
                        1,
                        1,
                        1
                    };
                    p.Collapse = collapse[frame];
                    p.NearArmAngle = 0;
                    p.FarArmAngle = 0;
                    p.WeaponAngle = 0;
                    p.ClosedEyes = frame >= 1;
                    break;
                case ForgeAnimation.Roll:
                    float[] turn =
                    {
                        0,
                        0,
                        30,
                        75,
                        120,
                        165,
                        210,
                        255,
                        300,
                        345,
                        360,
                        0
                    };
                    p.Rolling = frame >= 2 && frame <= 10;
                    p.RollAngle = turn[frame];
                    p.BodyY = frame >= 1 && frame <= 10 ? 2 : 0;
                    p.NearArmAngle = frame >= 1 && frame <= 10 ? -115 : 0;
                    p.FarArmAngle = frame >= 1 && frame <= 10 ? 115 : 0;
                    p.NearFootX = frame >= 1 && frame <= 10 ? 1 : 0;
                    p.FarFootX = -p.NearFootX;
                    p.WeaponAngle = frame >= 1 && frame <= 10 ? -35 : 80;
                    p.ClosedEyes = p.Rolling;
                    break;
                case ForgeAnimation.Attack:
                    float[] arm =
                    {
                        0,
                        40,
                        80,
                        105,
                        -30,
                        -90,
                        -100,
                        -65,
                        -25,
                        0
                    };
                    float[] blade =
                    {
                        80,
                        -20,
                        -60,
                        -100,
                        -20,
                        65,
                        100,
                        125,
                        55,
                        80
                    };
                    int[] reach =
                    {
                        0,
                        0,
                        0,
                        0,
                        3,
                        7,
                        7,
                        4,
                        1,
                        0
                    };
                    p.NearArmAngle = arm[frame];
                    p.WeaponAngle = blade[frame];
                    p.AttackReach = reach[frame];
                    p.RootX = frame >= 4 && frame <= 7 ? 1 : 0;
                    p.NearFootX = frame >= 4 && frame <= 7 ? 1 : 0;
                    break;
                case ForgeAnimation.Block:
                    // Arms converge in front of the face; hold until gameplay releases the guard.
                    p.NearArmAngle = -Math.Min(frame, 3) * 40;
                    p.FarArmAngle = -Math.Min(frame, 3) * 45;
                    p.BodyY = frame > 1 ? 1 : 0;
                    break;
                case ForgeAnimation.Celebrate:
                    p.WeaponAngle = 0; // Upright throughout the celebration, independent of arm sway.
                    p.NearArmAngle = 145 + (frame % 4 < 2 ? 10 : -10);
                    p.FarArmAngle = -p.NearArmAngle;
                    p.RootY = frame % 4 == 1 ? -2 : frame % 4 == 2 ? -1 : 0;
                    break;
            }

            return p;
        }

        // Combat anticipation and release poses aligned with shared hand landmarks.
        private static ForgePose CombatPose(ForgeAnimation state, int f, CharacterDefinition d, CharacterRig r)
        {
            r = r ?? new CharacterRig(d.anatomy, 144, 112, 17, ForgeLayers.Frame(d));
            var p = new ForgePose
            {
                WeaponAngle = 80
            };
            if (state == ForgeAnimation.Attack2)
            {
                float[] arm =
                {
                    15,
                    -55,
                    -145,
                    -160,
                    -100,
                    -55,
                    -15,
                    15
                };
                float[] weapon =
                {
                    80,
                    25,
                    -20,
                    -55,
                    45,
                    125,
                    105,
                    80
                };
                p.NearArmAngle = arm[f];
                p.WeaponAngle = weapon[f];
                p.RootX = f >= 4 && f <= 5 ? 1 : 0;
                p.BodyY = f == 5 ? 1 : 0;
                p.AttackReach = f == 4 ? 3 : f == 5 ? 2 : 0;
                return p;
            }

            p.HandOffsets = true;
            if (state == ForgeAnimation.Attack1)
            {
                int lift = 0;
                int[] dx =
                {
                    -1,
                    -2,
                    r.TorsoX1 - r.NearArmX0 + 3,
                    r.TorsoX1 - r.NearArmX0 + 2,
                    0
                };
                p.NearHandX = dx[f];
                p.NearHandY = f < 2 ? -1 - lift : f < 4 ? r.TorsoY0 + 1 - r.HandY : 0;
                p.FarHandX = f < 4 ? -1 : 0;
                p.BodyX = f < 2 ? -1 : f < 4 ? 1 : 0;
                p.BodyY = f == 1 || f == 3 ? 1 : 0;
                p.WeaponAngle = f < 4 ? 90 : 80;
                p.NearFootX = f == 2 || f == 3 ? 1 : 0;
                p.FarFootX = -p.NearFootX;
            }
            else
            {
                p.FarHandX = r.TorsoX1 + 3 - r.FarArmX0;
                p.FarHandY = r.TorsoY0 + 1 - r.HandY;
                p.NearHandX = r.TorsoX1 - 2 - f - r.NearArmX0;
                p.NearHandY = p.FarHandY;
                p.BodyX = f == 1 || f == 2 ? -1 : 0;
                if (f == 4)
                {
                    p.FarHandX = p.FarHandY = p.NearHandX = p.NearHandY = 0;
                }
            }

            return p;
        }

        // Contact and passing poses with nonuniform frame timing.
        private static ForgePose AdaptedMotion(ForgeAnimation state, int f, CharacterDefinition d, CharacterRig r)
        {
            r = r ?? new CharacterRig(d.anatomy, 144, 112, 17, ForgeLayers.Frame(d));
            var p = new ForgePose
            {
                HandOffsets = true,
                WeaponAngle = 80
            };
            int down = Math.Max(0, Math.Min(1, d.anatomy.legLength));
            if (state == ForgeAnimation.Idle)
            {
                if (f == 1 || f == 5)
                    p.BodyY = down;
                if (f == 2 || f == 6)
                {
                    p.HeadY = down;
                    p.NearHandY = p.FarHandY = down;
                }

                p.ClosedEyes = f == 4;
            }
            else if (state == ForgeAnimation.Walk || state == ForgeAnimation.Run)
            {
                bool run = state == ForgeAnimation.Run, contact = f % 2 == 0, nearFront = f == 0;
                int legs = r.LegLength;
                int stride = run ? Math.Max(1, Math.Min(2, legs - 1)) : legs >= 3 ? 2 : 1;
                p.Running = run;
                p.BodyX = run ? 1 : 0;
                if (contact)
                {
                    p.BodyY = down;
                    p.NearFootX = nearFront ? stride : -stride;
                    p.FarFootX = -p.NearFootX;
                    int swing = 1;
                    int pump = d.anatomy.musculature == 0 && !r.IsLarge ? 1 : 2;
                    p.NearHandX = nearFront ? -swing : (run ? pump : swing);
                    p.FarHandX = nearFront ? (run ? pump : swing) : -swing;
                    if (run)
                    {
                        p.NearFootY = nearFront ? 0 : -1;
                        p.FarFootY = nearFront ? -1 : 0;
                        p.NearHandY = nearFront ? 0 : -2;
                        p.FarHandY = nearFront ? -2 : -1;
                    }
                    else if (d.anatomy.musculature > 1 || r.IsLarge)
                    {
                        if (nearFront)
                            p.FarHandY = -1;
                        else
                            p.NearHandY = -1;
                    }
                }
                else
                {
                    if (f == 1)
                        p.FarFootY = -1;
                    else
                        p.NearFootY = -1;
                    if (run)
                    {
                        p.RootY = -1;
                        p.NearHandY = p.FarHandY = -1;
                    }
                }
            }
            else if (state == ForgeAnimation.Hurt)
            {
                p.Flash = f == 0;
                p.ClosedEyes = f < 2;
                p.RootX = f < 2 ? -1 : 0;
                p.HeadX = f == 0 ? -1 : 0;
                p.BodyX = f == 1 ? -1 : 0;
                if (f == 1)
                    p.NearHandY = p.FarHandY = -1;
            }
            else if (state == ForgeAnimation.Reload)
            {
                int[] forward =
                {
                    -3,
                    -1,
                    0,
                    1,
                    1,
                    -2
                }, height =
                {
                    2,
                    0,
                    -1,
                    -1,
                    -1,
                    1
                };
                int[] effect =
                {
                    1,
                    1,
                    2,
                    3,
                    2,
                    1
                }, offset =
                {
                    1,
                    1,
                    2,
                    3,
                    6,
                    9
                };
                p.BodyY = f == 0 ? down : 0;
                p.BodyX = f == 3 || f == 4 ? 1 : 0;
                p.NearHandX = r.TorsoX1 + forward[f] - (r.NearArmX1 - r.NearArmX0) - r.NearArmX0;
                p.FarHandX = r.TorsoX1 + forward[f] + 1 - (r.FarArmX1 - r.FarArmX0) - r.FarArmX0;
                p.NearHandY = p.FarHandY = r.TorsoY0 + 1 + height[f] - r.HandY;
                p.Effect = effect[f];
                p.EffectX = offset[f];
                p.WeaponAngle = 55;
            }

            return p;
        }

        // Arms reaching forward at chest height; the head hangs forward. Feet: the near leg steps, the far leg drags.
        private static ForgePose ZombiePose(ForgeAnimation state, int f, CharacterDefinition d, CharacterRig r)
        {
            r = r ?? new CharacterRig(d.anatomy, 144, 112, 17, ForgeLayers.Frame(d));
            var p = new ForgePose { HandOffsets = true, WeaponAngle = 80, Unarmed = true, HeadX = 1 };
            int reachX = r.TorsoX1 + 4, reachY = r.TorsoY0 + 1;
            int nearX = reachX, nearY = reachY, farX = reachX + 1, farY = reachY + 1;
            switch (state)
            {
                case ForgeAnimation.Shamble:
                {
                    int[] nearFoot = { -1, 0, 2, 1, 0, -1 }, nearLift = { 0, -1, 0, 0, 0, 0 }, farFoot = { 1, 1, 0, -1, -1, 0 };
                    int[] bodyX = { 0, 0, 1, 1, 0, 0 }, bodyY = { 0, 0, 0, 1, 1, 0 }, headX = { 1, 1, 2, 1, 1, 1 }, headY = { 0, 1, 1, 0, 1, 0 }, bob = { 0, 1, 0, -1, 0, 1 };
                    int stride = r.LegLength >= 3 ? 1 : 0;
                    p.NearFootX = nearFoot[f] + (nearFoot[f] > 0 ? stride : 0);
                    p.NearFootY = nearLift[f];
                    p.FarFootX = farFoot[f];
                    p.BodyX = bodyX[f];
                    p.BodyY = bodyY[f];
                    p.HeadX = headX[f];
                    p.HeadY = headY[f];
                    nearY += bob[f];
                    farY -= bob[f];
                    p.MouthOpen = f == 2 || f == 3;
                    p.Running = r.IsLarge;
                    break;
                }
                case ForgeAnimation.Lurch:
                {
                    int[] bodyX = { 0, 0, 1, 1, 1, 0 }, headX = { 1, 1, 2, 2, 1, 1 }, headY = { 0, 1, 1, 0, 0, 1 }, nearBob = { 0, 1, 1, 0, -1, 0 }, farBob = { 1, 0, 0, 1, 1, 0 };
                    p.BodyX = bodyX[f];
                    p.HeadX = headX[f];
                    p.HeadY = headY[f];
                    nearY += nearBob[f];
                    farY += farBob[f] - 1;
                    p.MouthOpen = f == 2 || f == 3;
                    break;
                }
                case ForgeAnimation.Grab:
                {
                    int[] root = { 0, 1, 2, 2, 1, 0 }, bodyX = { -1, 1, 1, 1, 0, 0 }, reach = { 1, 6, 7, 5, 3, 3 }, lift = { -2, 0, 0, 1, 1, 0 };
                    p.RootX = root[f];
                    p.BodyX = bodyX[f];
                    p.HeadX = f == 0 ? 0 : 2;
                    p.NearFootX = f >= 1 && f <= 3 ? 1 : 0;
                    p.FarFootX = f >= 2 && f <= 3 ? -1 : 0;
                    nearX = r.TorsoX1 + reach[f];
                    farX = nearX + (f == 3 ? 0 : 1);
                    nearY = r.TorsoY0 + 1 + lift[f];
                    farY = nearY + (f == 3 ? 0 : 1);
                    p.MouthOpen = f == 1 || f == 2;
                    break;
                }
                default: // Bite
                {
                    int[] headX = { 1, 0, 3, 3, 2, 2, 1 }, headY = { 0, -1, 1, 2, 1, 1, 0 }, bodyX = { 0, -1, 1, 1, 1, 1, 0 }, root = { 0, 0, 1, 1, 1, 0, 0 };
                    p.HeadX = headX[f];
                    p.HeadY = headY[f];
                    p.BodyX = bodyX[f];
                    p.RootX = root[f];
                    p.NearFootX = f >= 2 && f <= 4 ? 1 : 0;
                    nearX = r.TorsoX1 + 4 - (f >= 2 && f <= 5 ? 1 : 0);
                    farX = nearX + 1;
                    nearY = r.TorsoY0 + 1 + (f == 3 ? 1 : 0);
                    farY = nearY + 1;
                    p.MouthOpen = f == 1 || f == 2 || f == 5;
                    break;
                }
            }
            if (r.IsLarge)
            {
                // The shell's arms are long: reach from further out and lower on the chest.
                nearX += 2; farX += 2; nearY += 2; farY += 2;
            }
            p.NearHandX = nearX - r.NearArmX0 - p.BodyX;
            p.NearHandY = nearY - r.HandY - p.BodyY;
            p.FarHandX = farX - r.FarArmX0 - p.BodyX;
            p.FarHandY = farY - r.HandY - p.BodyY;
            return p;
        }

        private static void Hand(ref ForgePose p, CharacterRig r, bool near, int x, int y)
        {
            p.HandOffsets = true;
            if (near)
            {
                p.NearHandX = x - r.NearArmX0 - p.BodyX;
                p.NearHandY = y - r.HandY - p.BodyY;
            }
            else
            {
                p.FarHandX = x - r.FarArmX0 - p.BodyX;
                p.FarHandY = y - r.HandY - p.BodyY;
            }
        }

        /// <summary>Rows the body drops when kneeling (half the leg).</summary>
        public static int KneelDrop(CharacterRig r) => Math.Max(2, (r.Ground - r.PelvisY) * 2 / 3);

        private static ForgePose SpacePose(ForgeAnimation state, int f, CharacterDefinition d, CharacterRig r)
        {
            r = r ?? new CharacterRig(d.anatomy, 144, 112, 17, ForgeLayers.Frame(d));
            var e = d.equipment ?? new EquipmentParameters();
            var p = new ForgePose { HandOffsets = true, WeaponAngle = 80 };
            switch (state)
            {
                case ForgeAnimation.Throw:
                {
                    // Belt, arm (the far hand twists the grenade's cap), wind up behind the head, throw at frame 5, follow through.
                    p.HideWeapon = true;
                    int s = r.IsLarge ? 2 : 0;
                    int[] hx = { r.TorsoX1 - 1, r.TorsoX1, r.TorsoX0 - 1 - s, r.TorsoX0 - 3 - s, r.AnchorX, r.TorsoX1 + 3 + s, r.TorsoX1 + 2 + s, r.TorsoX0 };
                    int[] hy = { r.TorsoY0 + 1, r.TorsoY0 + 1, r.TorsoY0 + 1, r.HeadY1 - 2, r.HeadY0 - 2, r.TorsoY0 - 1, r.TorsoY1, r.HandY };
                    int[] body = { 0, 0, 0, -1, 0, 1, 1, 0 };
                    int[] stage = { 1, 1, 2, 2, 2, 3, 4, 5 };
                    p.BodyX = body[f];
                    Hand(ref p, r, true, hx[f] + p.BodyX, hy[f]);
                    p.Grenade = stage[f];
                    if (f == 1)
                        Hand(ref p, r, false, r.TorsoX1 + 1 + p.BodyX, r.TorsoY0);
                    else if (f >= 2 && f <= 4)
                        Hand(ref p, r, false, r.TorsoX1 + 4 + s + p.BodyX, r.TorsoY0 - 1);
                    else if (f == 5)
                        Hand(ref p, r, false, r.TorsoX1 + 1 + p.BodyX, r.TorsoY1);
                    p.NearFootX = f >= 5 && f <= 6 ? 1 : 0;
                    p.FarFootX = f >= 2 && f <= 4 ? 1 : 0;
                    p.HeadX = f >= 5 && f <= 6 ? 1 : 0;
                    break;
                }
                case ForgeAnimation.KneelShoot:
                {
                    // Down on the near knee (the far foot forward), aim, fire at frame 3, hold. Firearms take their aim
                    // in the renderer (as Shoot one frame earlier); other weapons are held ready.
                    int kneel = KneelDrop(r);
                    p.BodyY = f == 0 ? Math.Max(0, kneel - 1) : kneel;
                    p.Kneeling = true;
                    p.NearFootX = r.IsLarge ? -3 : -2;
                    p.FarFootX = r.IsLarge ? 2 : 1;
                    if (!e.IsFirearm)
                    {
                        p.WeaponAngle = 90;
                        Hand(ref p, r, true, r.TorsoX1, r.TorsoY0 + 2 + p.BodyY);
                    }
                    break;
                }
                default: // Hover
                {
                    // Lifted off the ground with a slow bob; the legs hang a little back, toes down; weapon ready.
                    int[] bob = { 0, -1, -1, 0, 1, 1 };
                    p.Hover = (r.IsLarge ? 6 : 5) + bob[f];
                    p.Thrust = true;
                    p.NearFootX = -1;
                    p.FarFootX = f % 3 == 0 ? 0 : -1;
                    p.NearFootY = -1;
                    p.HeadY = bob[f] > 0 ? 1 : 0;
                    p.NearHandY = p.FarHandY = bob[f] < 0 ? -1 : 0;
                    break;
                }
            }
            return p;
        }

        private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }
}

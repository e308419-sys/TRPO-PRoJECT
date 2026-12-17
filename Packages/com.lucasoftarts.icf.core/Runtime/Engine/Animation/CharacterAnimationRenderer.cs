// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Procedural pixel animation: repaint articulated limbs, move the layered body, then resolve the
    /// silhouette outline. All frames share a padded canvas and the same ground pivot.
    /// </summary>
    public static class CharacterAnimationRenderer
    {
        public static RenderResult RenderFrame(CharacterDefinition definition, ForgeAnimation animation, int frame, StyleProfile style = null)
        {
            return Render(definition, animation, frame, style, out _);
        }

        /// <summary>
        /// The resolved material map of a frame (part, material, shade and texture coordinates per pixel), after
        /// lighting and wear, before colour and outline. Always right-facing. Useful for custom shaders, masks
        /// (scorch marks, lenses, skin, lights) and tests.
        /// </summary>
        public static PartCanvas RenderMaterialMap(CharacterDefinition definition, ForgeAnimation animation, int frame, StyleProfile style = null)
        {
            Render(definition, animation, frame, style, out PartCanvas map);
            return map;
        }

        private static RenderResult Render(CharacterDefinition definition, ForgeAnimation animation, int frame, StyleProfile style, out PartCanvas materialMap)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));
            var d = definition.Clone();
            d.Clamp();
            var layers = ForgeCatalog.Layers(d);
            foreach (var layer in layers) layer.Prepare(d);
            // The zombie layer works on render copies: machines never show it, worn gear is drawn at the stage's lower
            // condition, and a skeleton gets a skull face with no hair, ears or shoes. Stored data stays.
            Undeath.Prepare(d);
            SkeletonPainter.Prepare(d);
            // A layer may draw the whole frame (DrawsFrame). A theme slot nobody draws plays its on-foot Core animation.
            ForgeLayer framer = null;
            foreach (var layer in layers)
                if (layer.DrawsFrame(d, animation)) { framer = layer; break; }
            AnimationSlot onFoot = null;
            int slotFrame = frame;
            if (framer == null && (int)animation >= ForgeAnimationInfo.Count)
            {
                ForgeAnimationInfo.Validate(animation);
                onFoot = ForgeCatalog.Slot(animation);
                slotFrame = Math.Max(0, Math.Min(onFoot.Times.Length - 1, frame));
                animation = onFoot.OnFoot;
                frame = onFoot.OnFootFrame(slotFrame);
            }
            var q = d.quality;
            var clock = new GlowClock(animation, frame, d.glow);
            EquipmentPainter.HandSlot = ForgeLayers.Hand(d);
            var frameKind = ForgeLayers.Frame(d);
            var s = (style ?? StyleProfile.CreateDefault()).Clone();
            s.Clamp();
            // Space for the full death rotation, raised arms, jump and landing. Never scales the character.
            // Characters in an armour frame get a larger canvas (FrameCanvasPadding more in each direction).
            // Huge characters (mechs) get HugeCanvasPadding instead.
            int extra = frameKind == ArmorFrame.Mech || frameKind == ArmorFrame.Mount ? HugeCanvasPadding : frameKind != ArmorFrame.None ? FrameCanvasPadding : 0;
            int width = s.canvasWidth + 80 + extra, height = s.canvasHeight + 48 + extra;
            var rig = new CharacterRig(d.anatomy, width, height, 17, frameKind, d.view);
            bool shell = rig.IsShell;
            // A skeleton inside power armour is only a skull in the collar: the shell keeps its shape.
            bool skeleton = SkeletonPainter.IsSkeleton(d) && !shell;
            var posed = ForgeLayers.PoseAnimation(animation, d);
            ForgePose pose = onFoot?.Pose != null ? onFoot.Pose(slotFrame, d, rig)
                : posed != animation ? ForgePose.Sample(posed, frame % Math.Max(1, ForgeAnimationInfo.FrameCount(posed)), d, rig)
                : ForgePose.Sample(animation, frame, d, rig);
            foreach (var layer in layers) pose = layer.Motion(pose, animation, rig, d);
            pose = ToView(pose, rig);
            // Zombie slots are unarmed (both hands reach forward); a stump cannot hold anything either; a thrower puts the weapon away.
            if (pose.Unarmed || pose.HideWeapon || d.zombie.Arm(true) == ZombieArm.Stump)
                d.equipment.weapon = WeaponKind.None;
            if (pose.Unarmed || pose.HideWeapon || d.zombie.Arm(false) == ZombieArm.Stump)
                d.equipment.shield = ShieldKind.None;
            // Kneel Shoot fires like Shoot one frame later: weapons, lights and effects use the Shoot frame.
            // The army fire slots fire like Shoot's frame 2 at their shot frame (and its frame 3 just after).
            int shot = ForgeAnimationInfo.ShotFrame(animation);
            bool cycle = animation == ForgeAnimation.ProneFire || animation == ForgeAnimation.CrouchFire || animation == ForgeAnimation.Peek;
            bool firing = cycle && (frame == shot || frame == shot + 1);
            var fireAnimation = IsKneelShoot(animation) || firing ? ForgeAnimation.Shoot : animation;
            int fireFrame = IsKneelShoot(animation) ? Math.Max(0, frame - 1) : firing ? frame - shot + 2 : frame;
            var fireClock = fireAnimation != animation ? new GlowClock(fireAnimation, fireFrame, d.glow) : clock;
            if (pose.Prone)
                d.equipment.shield = ShieldKind.None;
            if (d.equipment.IsFirearm && !pose.Posed)
            {
                ForgePose? themed = null;
                foreach (var layer in layers) themed = themed ?? layer.FirearmPose(pose, rig, d, fireAnimation, fireFrame);
                var aimed = themed ?? FirearmPose(pose, rig, d.equipment, fireAnimation, fireFrame, d.equipment.IsHeavy ? 1 : 0);
                if (IsKneelShoot(animation) && frame == 0)
                {
                    // Still going down: the gun comes up from low.
                    aimed.NearHandY += 2;
                    aimed.FarHandY += 2;
                }
                pose = aimed;
            }
            if (pose.Hover > 0)
                pose.RootY -= pose.Hover;
            var spirit = d.spirit ?? new SpiritParameters();
            pose.RootY -= spirit.HoverHeight(animation, frame);
            if (animation != ForgeAnimation.Die && d.equipment.shield != ShieldKind.None && (!d.equipment.IsFirearm || d.equipment.IsSidearm) && ForgeCatalog.Shield(d.equipment.shield)?.Carried != true)
            {
                // Raise and extend the left hand with its shield; preserve the right-hand pose.
                var right = ForgeHandPose.Get(rig, pose, true);
                var left = ForgeHandPose.Get(rig, pose, false);
                pose.HandOffsets = true;
                pose.NearHandX = right.X - rig.NearArmX0 - pose.BodyX;
                pose.NearHandY = right.Y - rig.HandY - pose.BodyY;
                pose.FarHandX = left.X - rig.FarArmX0 - pose.BodyX + 2;
                pose.FarHandY = left.Y - rig.HandY - pose.BodyY - 5;
            }

            // Body and head are painted at rest (texture coordinates = canvas coordinates) and moved as a whole.
            var body = new PartCanvas(width, height);
            EquipmentPainter.PaintCape(body, rig, d, false, clock);
            // A layer may draw the whole body itself (an armour shell with the occupant inside).
            bool themedBody = false;
            foreach (var layer in layers)
                if (layer.Body(body, rig, d, clock)) { themedBody = true; break; }
            if (!themedBody)
            {
                foreach (var layer in layers) layer.BodyBehind(body, rig, d, clock);
                BodyPainter.Paint(body, rig, d, false);
                BodyPainter.PaintDetails(body, rig, d);
                ProstheticPainter.Torso(body, rig, d);
                MutationPainter.Torso(body, rig, d);
                EquipmentPainter.PaintArmor(body, rig, d);
                foreach (var layer in layers) layer.BodyOver(body, rig, d, clock);
            }
            EquipmentPainter.PaintCape(body, rig, d, true, clock); // over the back in the back views
            ZombiePainter.Torso(body, rig, d);
            if (skeleton)
                SkeletonPainter.Body(body, rig, d);
            var head = new PartCanvas(width, height);
            var ears = HeadPainter.Paint(head, rig, d, s);
            HeadPainter.PaintFaceDetails(head, rig, d, s, ears, pose.ClosedEyes);
            AlienPainter.Paint(head, rig, d);
            ProstheticPainter.Head(head, rig, d, pose.ClosedEyes);
            MutationPainter.Head(head, rig, d, pose.ClosedEyes);
            ZombiePainter.Head(head, rig, d, pose.ClosedEyes, pose.MouthOpen);
            foreach (var layer in layers) layer.Head(head, rig, d, clock, pose.ClosedEyes);
            EquipmentPainter.PaintHelmet(head, rig, d, clock);
            bool legs = shell || skeleton || !ForgeLayers.LongOutfit(d);
            PartCanvas canvas;
            if (framer != null)
            {
                // The layer draws the whole frame (a mech around its pilot); the Core finishes it below.
                canvas = new PartCanvas(width, height);
                framer.DrawFrame(canvas, body, head, rig, pose, d, animation, frame, clock);
            }
            else if (pose.Prone)
                canvas = ComposeProne(body, head, rig, d, ref pose, legs, q.weapon.craft, fireClock);
            else
            {
                canvas = new PartCanvas(width, height);
                PaintArm(canvas, rig, d, pose, false);
                if (HasOrganicHand(d, false)) EquipmentPainter.PaintGlove(canvas, ForgeHandPose.Get(rig, pose, false), false, d);
                if (legs)
                {
                    PaintLeg(canvas, rig, d, pose, false);
                    PaintLeg(canvas, rig, d, pose, true);
                }
    
                // Robes/dresses follow the stride at the hem while remaining attached at the waist.
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        if (body.IsEmpty(x, y))
                            continue;
                        int sway = body.PartAt(x, y) == PartId.Skirt && (animation == ForgeAnimation.Walk || animation == ForgeAnimation.Run) ? Round(pose.NearFootX * 0.5 * (y - rig.PelvisY) / Math.Max(1, rig.Ground - rig.PelvisY)) : 0;
                        int lift = 0;
                        if (body.PartAt(x, y) == PartId.Skirt && d.outfit.style != OutfitStyle.CivilianDress && (animation == ForgeAnimation.Walk || animation == ForgeAnimation.Run))
                        {
                            double weight = Math.Max(0, y - rig.PelvisY) / (double)Math.Max(1, rig.Ground - rig.PelvisY);
                            bool near = x >= rig.AnchorX;
                            sway = Round((near ? pose.NearFootX : pose.FarFootX) * weight);
                            lift = Round((near ? pose.NearFootY : pose.FarFootY) * weight);
                        }
    
                        canvas.CopyPixel(body, x, y, x + sway + pose.BodyX, y + pose.BodyY + lift);
                    }
    
                Copy(head, canvas, pose.BodyX + pose.HeadX, pose.BodyY + pose.HeadY);
                foreach (var layer in layers) layer.AfterHead(canvas, rig, d, pose.BodyX, pose.BodyY);
                // The left shield sits behind the right weapon arm.
                if (animation != ForgeAnimation.Die)
                    EquipmentPainter.PaintShield(canvas, rig, pose, d.equipment, q.shield.craft, clock);
                PaintArm(canvas, rig, d, pose, true);
                if (HasOrganicHand(d, true)) EquipmentPainter.PaintGlove(canvas, ForgeHandPose.Get(rig, pose, true), true, d);
                if (animation == ForgeAnimation.Die)
                {
                    canvas = rig.Frontal ? CollapseFrontal(canvas, rig, pose, d) : CollapseBody(canvas, rig, pose, d);
                    var weapon = new PartCanvas(width, height);
                    EquipmentPainter.PaintWeapon(weapon, rig, pose, d.equipment, false, q.weapon.craft, clock);
                    DropEquipment(weapon, canvas, rig, pose.Collapse, false, !d.equipment.IsFirearm);
                    var shield = new PartCanvas(width, height);
                    EquipmentPainter.PaintShield(shield, rig, pose, d.equipment, q.shield.craft, clock);
                    DropEquipment(shield, canvas, rig, pose.Collapse, true);
                }
                else
                {
                    EquipmentPainter.PaintWeapon(canvas, rig, pose, d.equipment, true, q.weapon.craft, fireClock);
                    ThrowPainter.PaintGrenade(canvas, rig, pose, d, clock);
                    foreach (var layer in layers) layer.AfterWeapon(canvas, rig, pose, d);
                    if (HasOrganicHand(d, true)) EquipmentPainter.PaintGlove(canvas, ForgeHandPose.Get(rig, pose, true), true, d);
                    PaintSignal(canvas, rig, d, pose);
                }
            }

            if (framer == null)
            {
                if (animation != ForgeAnimation.Die) ProstheticPainter.RestoreGrip(canvas, rig, pose, d.prosthetics);
                if (pose.Rolling)
                {
                    if (unrolled)
                    {
                        // Asked for the other side of a square-on roll: the curled body before the turn.
                        materialMap = canvas;
                        return null;
                    }
                    canvas = rig.Frontal ? RollFrontal(canvas, rig, pose, definition, animation, frame, style) : RotateGrounded(canvas, rig, pose.RollAngle, true);
                }
                if (pose.FallAngle != 0 && !rig.Frontal) // a lean front on is towards the camera: hardly seen
                    canvas = RotateGrounded(canvas, rig, pose.FallAngle);
                if (pose.RootX != 0 || pose.RootY != 0)
                {
                    var moved = new PartCanvas(width, height);
                    Copy(canvas, moved, pose.RootX, pose.RootY);
                    canvas = moved;
                }
            }

            if (framer != null) framer.FramePass(canvas, rig, d, clock);
            else foreach (var layer in layers) layer.FramePass(canvas, rig, d, clock);
            ShadingPass.Apply(canvas, s);
            SurfacePass.Apply(canvas, d);
            UndeadSurfacePass.Apply(canvas, d);
            materialMap = canvas;
            var palette = MaterialPalette.Build(d, s);
            var image = OutlinePass.Resolve(canvas, palette, s);
            var emission = BuildEmission(canvas, palette);
            if (s.equipmentContactShadow)
                PaintContactShadow(image, canvas, s.outlineColor);
            if (framer != null)
                FinishThemedFrame(framer, image, emission, rig, pose, d, animation, frame, clock, palette, s);
            else
            {
                if (pose.Flash)
                    for (int i = 0; i < image.Pixels.Length; i++)
                        if (image.Pixels[i].a != 0)
                            image.Pixels[i] = new PixelColor(255, 240, 220, 255);
                if (pose.Hover == 0 && (s.runDust && animation == ForgeAnimation.Run) || (s.walkDust && animation == ForgeAnimation.Walk) || (s.rollDust && animation == ForgeAnimation.Roll) || (s.jumpDust && animation == ForgeAnimation.Jump) || (s.deathDust && animation == ForgeAnimation.Die))
                    PaintDust(image, rig, animation, frame, s.dustColor);
                bool bladeTrail = d.equipment.IsEnergyMelee && !clock.BladeOff;
                if (s.motionLines && !bladeTrail)
                    PaintSwing(image, rig, pose, side => PaintMotionLines(side, rig, animation, frame, s.motionLineColor));
                foreach (var layer in layers) layer.Matter(image, rig, pose, d, animation, frame);
                // Bolts, beams, flashes, flames, shield fields and blade trails are light: whatever they add goes to the emission mask.
                var beforeEffects = (PixelColor[])image.Pixels.Clone();
                if (bladeTrail)
                    PaintSwing(image, rig, pose, side =>
                    {
                        foreach (var layer in layers) layer.SwingTrail(side, rig, d, animation, frame, palette);
                    });
                // Shots are drawn side-on from the muzzle; front on and from behind they are turned along the view.
                bool project = rig.Frontal || rig.View == ViewAngle.ThreeQuarterBack;
                var shots = project ? new PixelImage(image.Width, image.Height) : image;
                PaintGunEffects(shots, rig, pose, d.equipment, fireAnimation, fireFrame);
                foreach (var layer in layers) layer.Shots(shots, rig, pose, d, fireAnimation, fireFrame, palette);
                if (project)
                    EquipmentPainter.ProjectShot(shots, image, rig, pose, d.equipment);
                foreach (var layer in layers) layer.Effects(image, rig, pose, d, fireAnimation, fireFrame, fireClock, palette);
                if ((animation == ForgeAnimation.Cast || animation == ForgeAnimation.Beam || animation == ForgeAnimation.Blast) && pose.Effect > 0 && s.castSparkles)
                    PaintCast(image, rig, pose, s.castColor);
                for (int i = 0; i < image.Pixels.Length; i++)
                    if (image.Pixels[i] != beforeEffects[i])
                        emission.Pixels[i] = image.Pixels[i];
                if (pose.Sink > 0)
                {
                    RiseCut(image, rig, spirit.IsSpectral ? -1 : frame); // a spirit throws up no earth
                    RiseCut(emission, rig, -1);
                }
                if (spirit.IsSpectral)
                    SpiritPass.Apply(image, emission, rig, spirit, palette);
                if (pose.Fade > 0)
                {
                    FadeOut(image, pose.Fade);
                    FadeOut(emission, pose.Fade);
                }
                if (spirit.IsSpectral && spirit.floating && animation != ForgeAnimation.Die && animation != ForgeAnimation.Rise && pose.Fade < 0.5f)
                    SpiritPass.Mist(image, emission, rig, pose, frame, palette);
            }
            rig.GetPivot(out float px, out float py);
            if (d.facing == Facing.Left)
            {
                image = image.FlippedHorizontally();
                emission = emission.FlippedHorizontally();
                px = 1f - px;
            }

            return new RenderResult(image, rig, px, py, head.ClippedPlots > 0 || body.ClippedPlots > 0 || canvas.ClippedPlots > 0, emission);
        }

        private static bool IsKneelShoot(ForgeAnimation a) => a == ForgeAnimation.KneelShoot || a == ForgeAnimation.KneelFire;

        /// <summary>
        /// Cast: a spark in front of the near hand, <see cref = "ForgePose.EffectX"/> px further forward each frame. Forward
        /// is turned into the view like a hand reaching forward (see ForgeHandPose.Forward and Across).
        /// </summary>
        private static void PaintCast(PixelImage image, CharacterRig rig, ForgePose p, PixelColor color)
        {
            var hand = ForgeHandPose.Get(rig, p, true);
            int ahead = 3 + p.EffectX;
            int x = hand.X + (hand.Width - 1) / 2 + p.RootX + (rig.Frontal ? 0 : ForgeHandPose.Across(rig, ahead));
            int y = hand.Y - 1 + p.RootY + ForgeHandPose.Forward(rig, ahead);
            image.Set(x, y, new PixelColor(255, 255, 235, 255));
            for (int ring = 1; ring < p.Effect && ring <= 2; ring++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    image.Set(x + ring * sign, y, color);
                    image.Set(x, y + ring * sign, color);
                    if (ring == 2)
                    {
                        image.Set(x + 2 * sign, y - 2, color);
                        image.Set(x + 2 * sign, y + 2, color);
                    }
                }
        }

        /// <summary>
        /// Rise: everything below the ground line is cut away, and clods of earth are thrown up beside the hole
        /// (<paramref name = "frame"/> -1: cut only). The ground row is the same in every view.
        /// </summary>
        private static void RiseCut(PixelImage image, CharacterRig rig, int frame)
        {
            int cut = rig.Ground + 1, x0 = image.Width, x1 = -1;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (image.Get(x, y).a == 0) continue;
                    if (y > cut) image.Set(x, y, PixelColor.Transparent);
                    else if (y >= cut - 1) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); }
                }
            if (x1 < 0 || frame < 0) return;
            var earth = PixelColor.FromHex("#5A4636");
            var dark = PixelColor.FromHex("#3A2E26");
            int lift = frame % 4 == 1 ? 2 : frame % 4 == 2 ? 3 : frame % 4 == 3 ? 1 : 0;
            void Put(int x, int y, PixelColor c)
            {
                if (x > 0 && y > 0 && x < image.Width - 1 && y < image.Height - 1 && image.Get(x, y).a == 0) image.Set(x, y, c);
            }
            Put(x0 - 2, cut - lift, earth);
            Put(x1 + 2, cut - (lift + 1) % 4, earth);
            Put(x0 - 1, cut, dark);
            Put(x1 + 1, cut, dark);
            Put(x0 - 3, cut, earth);
            Put(x1 + 3, cut, earth);
            if (frame % 2 == 0) Put(x1 + 4, cut - 1, dark);
        }

        /// <summary>Phase: the whole frame fades (alpha only, so the palette and the outline stay exact).</summary>
        private static void FadeOut(PixelImage image, float fade)
        {
            float keep = Math.Max(0f, 1f - fade);
            for (int i = 0; i < image.Pixels.Length; i++)
            {
                var c = image.Pixels[i];
                if (c.a == 0) continue;
                c.a = (byte)Math.Round(c.a * keep);
                image.Pixels[i] = c;
            }
        }

        /// <summary>Extra canvas pixels (width and height) for characters in an armour frame.</summary>
        public const int FrameCanvasPadding = 8;

        /// <summary>Extra canvas pixels (width and height) for Huge characters (<see cref = "ArmorFrame.Mech"/>): 144 x 112 by default.</summary>
        public const int HugeCanvasPadding = 32;

        /// <summary>
        /// The rest of a frame a layer drew whole (<see cref = "ForgeLayer.DrawFrame"/>): the style's dust, then only that
        /// layer's matter and light effects; whatever the effects add goes to the emission mask.
        /// </summary>
        private static void FinishThemedFrame(ForgeLayer framer, PixelImage image, PixelImage emission, CharacterRig rig, ForgePose pose, CharacterDefinition d, ForgeAnimation animation, int frame, GlowClock clock, MaterialPalette palette, StyleProfile s)
        {
            if ((s.runDust && animation == ForgeAnimation.Run) || (s.walkDust && animation == ForgeAnimation.Walk) || (s.jumpDust && animation == ForgeAnimation.Jump) || (s.deathDust && animation == ForgeAnimation.Die))
                PaintDust(image, rig, animation, frame, s.dustColor);
            framer.Matter(image, rig, pose, d, animation, frame);
            var before = (PixelColor[])image.Pixels.Clone();
            framer.Effects(image, rig, pose, d, animation, frame, clock, palette);
            for (int i = 0; i < image.Pixels.Length; i++)
                if (image.Pixels[i] != before[i])
                    emission.Pixels[i] = image.Pixels[i];
        }

        /// <summary>Lit light pixels in their palette colour (contact shadows never dim the emission).</summary>
        private static PixelImage BuildEmission(PartCanvas canvas, MaterialPalette palette)
        {
            var emission = new PixelImage(canvas.Width, canvas.Height);
            for (int y = 0; y < canvas.Height; y++)
                for (int x = 0; x < canvas.Width; x++)
                {
                    var material = canvas.MaterialAt(x, y);
                    if (!palette.IsLight(material))
                        continue;
                    int shade = canvas.ShadeAt(x, y);
                    if (shade <= -2)
                        continue;
                    emission.Set(x, y, palette[material][shade]);
                }
            return emission;
        }

        /// <summary>True for the light-source materials (they are written to the emission mask when lit).</summary>
        public static bool IsLight(MaterialSlot material) => material == MaterialSlot.Glow || material == MaterialSlot.AccentGlow || material == MaterialSlot.BladeGlow || material == MaterialSlot.StatusGlow;

        /// <summary>True when the hand on this side is organic and can wear a glove.</summary>
        private static bool HasOrganicHand(CharacterDefinition d, bool near) =>
            !ForgeLayers.HidesHands(d) && ZombiePainter.HasHand(d, near) && !SkeletonPainter.IsSkeleton(d) && d.prosthetics.Side(near).arm == ProstheticArm.Original && d.mutations.Side(near).arm == MutantArm.Normal;

        // Firearms keep a shared grip in locomotion, aim, recoil and reload poses.
        /// <param name = "drop">Rows the weapon is held lower (power armour holds it below the helm, heavy weapons at the hip).</param>
        private static ForgePose FirearmPose(ForgePose p, CharacterRig r, EquipmentParameters e, ForgeAnimation state, int frame, int drop = 0)
        {
            bool shooting = state == ForgeAnimation.Shoot;
            bool reload = state == ForgeAnimation.Reload;
            // Attack slots are gun-butt strikes; body motion from the original pose is retained.
            p.HandOffsets = true;
            p.Effect = 0;
            p.Reloading = reload;
            int recoil = shooting && (frame == 2 || e.IsAutomatic && frame == 3) ? -1 : 0;
            int hx = r.NearArmX0 + recoil;
            int hy = r.TorsoY0 + 2 + (reload ? 1 : 0) + drop;
            if (state != ForgeAnimation.Die)
            {
                hx += e.IsSidearm ? 3 : 6;
                hy -= 1;
            }

            if (state == ForgeAnimation.Attack || state == ForgeAnimation.Attack1 || state == ForgeAnimation.Attack2)
                hx += p.AttackReach;
            p.NearHandX = hx - r.NearArmX0;
            p.NearHandY = hy - r.HandY;
            p.FarHandX = hx + (e.IsSidearm ? -2 : 5) - r.FarArmX0;
            p.FarHandY = hy - r.HandY;
            if (e.IsSidearm && e.shield != ShieldKind.None)
            {
                p.FarHandX = 1;
                p.FarHandY = 0;
            }

            if (reload && !(e.IsSidearm && e.shield != ShieldKind.None))
            {
                // Musket: hand travels along the barrel; magazine weapons: hand drops to the pouch.
                bool muzzleLoader = e.WeaponArt?.Powder ?? false;
                p.FarHandX += muzzleLoader ? (frame < 3 ? frame * 3 : (5 - frame) * 3) : -frame % 3;
                p.FarHandY += muzzleLoader ? -1 : (frame == 1 || frame == 2 ? 4 : 1);
            }

            return p;
        }

        private static void PaintGunEffects(PixelImage image, CharacterRig r, ForgePose p, EquipmentParameters e, ForgeAnimation state, int frame)
        {
            if (!e.IsFirearm || e.IsEnergy || e.IsShellWeapon || state != ForgeAnimation.Shoot)
                return;
            GetMuzzlePosition(r, p, e, out int x, out int y);
            bool flash = frame == 2 || e.IsAutomatic && frame == 3;
            if (flash && !(e.WeaponArt?.NoFlash ?? false))
            {
                for (int dx = 1; dx <= 4; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if (dx < 3 || dy == 0)
                            image.Set(x + dx, y + dy, PixelColor.FromHex(dx < 3 ? "#FFE6A0" : "#EA9742"));
            }

            bool powder = e.WeaponArt?.Powder ?? false;
            if (powder && frame >= 3)
                for (int dx = 0; dx < 5; dx++)
                    for (int dy = 0; dy < 3; dy++)
                        if ((dx + dy) % 2 == 0)
                            image.Set(x + 3 + dx + (frame - 3) * 2, y - 1 - dy, new PixelColor(176, 174, 163, (byte)(frame == 3 ? 190 : 110)));
        }

        private static void GetMuzzlePosition(CharacterRig r, ForgePose p, EquipmentParameters e, out int x, out int y)
        {
            EquipmentPainter.MuzzlePoint(r, p, e, out x, out y);
            x += p.RootX;
            y += p.RootY;
        }

        /// <summary>
        /// A prone frame: the standing legs and body laid flat on the front, the head upright at the front end, the
        /// arms reaching forward to the hands. Side-on (3/4) the body turns a quarter about the hip in the picture (head
        /// end forward, belly on the ground), its length two thirds across the screen in 3/4 back. Front on it lies
        /// towards the camera (head nearest, the length a third of itself down the screen, see ForgeHandPose.Forward),
        /// from behind away from it (the legs nearest); its thickness stands up the screen. The prone hands (px forward
        /// of the neck, rows from the ground) become final pixels in <paramref name = "pose"/>.
        /// </summary>
        private static PartCanvas ComposeProne(PartCanvas body, PartCanvas head, CharacterRig rig, CharacterDefinition d, ref ForgePose pose, bool legs, GearCraft craft, GlowClock clock)
        {
            int w = body.Width, h = body.Height, g = rig.Ground;
            var lying = new PartCanvas(w, h);
            var standing = pose;
            standing.BodyX = standing.BodyY = 0;
            // Lying legs stretch out: two rows longer than the chibi standing legs, so the body reads flat.
            standing.NearFootY += 2;
            standing.FarFootY += 2;
            if (legs)
            {
                PaintLeg(lying, rig, d, standing, false);
                PaintLeg(lying, rig, d, standing, true);
            }
            Copy(body, lying, 0, 0);

            bool frontal = rig.Frontal, back = rig.View == ViewAngle.Back;
            double k = rig.View == ViewAngle.ThreeQuarterBack ? 2 / 3.0 : 1;
            int dir = back ? -1 : 1, along = rig.PelvisY - rig.TorsoY0, front = rig.TorsoX1 + rig.BellyFront;
            int hipY = back ? g - (g + 2 - rig.PelvisY) / 3 : g - 2 - along / 3;
            int neckX = rig.AnchorX + Round(along * k), neckY = hipY + dir * Round(along / 3.0);
            int thick = frontal ? Math.Max(1, (front - rig.TorsoX0 + 1) / 2) : 1;
            void Lie(int sx, int sy, out int x, out int y)
            {
                if (frontal) { x = sx; y = hipY + dir * Round((rig.PelvisY - sy) / 3.0); }
                else { x = rig.AnchorX + Round((rig.PelvisY - sy) * k); y = g - (front - sx); }
            }

            ForgeHandPose Reach(bool near, ForgePose q)
            {
                int reach = near ? q.NearHandX : q.FarHandX, rows = near ? q.NearHandY : q.FarHandY;
                int x0 = near ? rig.NearArmX0 : rig.FarArmX0, x1 = near ? rig.NearArmX1 : rig.FarArmX1;
                Lie(x0, rig.ArmY0 + (near ? 0 : 1), out int sx, out int sy);
                var hand = new ForgeHandPose { ShoulderX = sx, ShoulderY = Math.Min(g, sy), Width = x1 - x0 + 1 };
                if (frontal)
                {
                    // Reaching towards / away from the camera, in towards the middle like a hand on a gun.
                    hand.X = x0 + Round((rig.TorsoMid0 - (x1 - x0) / 2 - x0) * Math.Min(1.0, reach / 6.0));
                    hand.Y = neckY + dir * Round(reach / 3.0) + rows + 2;
                }
                else
                {
                    hand.X = neckX + Round(reach * k);
                    hand.Y = g + rows;
                }
                return hand;
            }

            var nearHand = Reach(true, pose);
            var farHand = Reach(false, pose);
            pose.ScreenHands = true;
            pose.NearHandX = nearHand.X;
            pose.NearHandY = nearHand.Y;
            pose.FarHandX = farHand.X;
            pose.FarHandY = farHand.Y;
            var p = pose;

            var canvas = new PartCanvas(w, h);
            void Lay()
            {
                // Farthest rows first: the legs front on and side-on, the head end from behind.
                for (int i = 0; i < h; i++)
                {
                    int sy = back ? i : h - 1 - i;
                    for (int x = 0; x < w; x++)
                        if (!lying.IsEmpty(x, sy))
                        {
                            Lie(x, sy, out int tx, out int ty);
                            for (int t = 0; t < thick; t++)
                                canvas.CopyPixel(lying, x, sy, tx, ty - t);
                        }
                }
            }
            void Head()
            {
                int dx = frontal ? p.HeadX : neckX - 1 - rig.HeadX0 + p.HeadX;
                int dy = (frontal ? (back ? neckY + 1 : g) : g - 1) - rig.HeadY1 + p.HeadY;
                Copy(head, canvas, dx, dy);
            }
            void Arm(ForgeHandPose hand, bool near)
            {
                // Side-on the arms run along the ground: their thickness is across rows.
                for (int j = 0; j < (frontal ? 1 : hand.Width); j++)
                {
                    var a = hand;
                    a.ShoulderY += j;
                    PaintArmAt(canvas, a, near, false, d);
                }
                if (HasOrganicHand(d, near)) EquipmentPainter.PaintGlove(canvas, hand, near, d);
            }
            void Weapon()
            {
                EquipmentPainter.PaintWeapon(canvas, rig, p, d.equipment, true, craft, clock);
                if (HasOrganicHand(d, true)) EquipmentPainter.PaintGlove(canvas, nearHand, true, d);
            }

            if (back)
            {
                Arm(farHand, false);
                Arm(nearHand, true);
                Weapon();
                Head();
                Lay();
            }
            else if (frontal)
            {
                Lay();
                Head();
                Arm(farHand, false);
                Arm(nearHand, true);
                Weapon();
            }
            else
            {
                Arm(farHand, false);
                Lay();
                Head();
                Arm(nearHand, true);
                Weapon();
            }
            return canvas;
        }

        /// <summary>Hand signals of the near hand (a fist, a pointing finger, a flat hand) and a radio handset at the ear.</summary>
        private static void PaintSignal(PartCanvas c, CharacterRig rig, CharacterDefinition d, ForgePose pose)
        {
            if (pose.Signal == 0 && !pose.Handset && !pose.Find && !pose.Load) return;
            var near = ForgeHandPose.Get(rig, pose, true);
            var skin = new Brush(PartId.NearArm, ForgeLayers.Hand(d));
            // Forward is across the screen side-on; front on and from behind the finger points down / up the screen.
            int fx = rig.Frontal ? near.X : near.X + near.Width, fy = rig.Frontal ? (rig.View == ViewAngle.Back ? -1 : 1) : 0;
            switch (pose.Signal)
            {
                case 1:
                    c.FillRect(near.X, near.Y - 1, near.X + near.Width - 1, near.Y, skin);
                    if (!rig.Frontal) c.Plot(fx, near.Y - 1, skin.WithShade(-1));
                    break;
                case 2:
                    c.Plot(fx, near.Y + fy, skin);
                    c.Plot(fx + (rig.Frontal ? 0 : 1), near.Y + 2 * fy, skin.WithShade(1));
                    break;
                case 3:
                    c.Plot(fx, near.Y - 1 + fy, skin);
                    c.Plot(fx, near.Y + fy, skin);
                    break;
            }
            if (pose.Handset)
            {
                var set = new Brush(PartId.NearArm, MaterialSlot.EquipmentMetal, -1, true);
                c.Plot(fx, near.Y - 1, set.WithShade(0));
                c.Plot(fx, near.Y, set);
                c.Plot(fx + 1, near.Y + 1, set);
                c.Plot(fx + 1, near.Y + 2, set.WithShade(-2));
            }
            if (pose.Find)
            {
                // Something small held up in the near hand.
                var find = new Brush(PartId.NearArm, MaterialSlot.Accent);
                c.Plot(near.X, near.Y - 1, find);
                c.Plot(near.X + 1, near.Y - 1, find.WithShade(1));
            }
            if (pose.Load)
            {
                // A crate resting on both hands in front of the chest; seen from behind the body hides what it covers.
                var far = ForgeHandPose.Get(rig, pose, false);
                int x0 = rig.Frontal ? Math.Min(near.X, far.X) - 1 : near.X - 3;
                int x1 = rig.Frontal ? Math.Max(near.X, far.X) + near.Width : near.X + 1;
                bool behind = rig.View == ViewAngle.Back || rig.View == ViewAngle.ThreeQuarterBack;
                var crate = new Brush(PartId.NearArm, MaterialSlot.EquipmentWood);
                for (int y = near.Y - 4; y < near.Y; y++)
                    for (int x = x0; x <= x1; x++)
                        if (!behind || c.IsEmpty(x, y))
                            c.Plot(x, y, crate.WithShade(x == x0 || x == x1 || y == near.Y - 4 ? 1 : (x + y) % 3 == 0 ? -1 : 0));
            }
        }

        private static void PaintArm(PartCanvas c, CharacterRig r, CharacterDefinition d, ForgePose p, bool near)
        {
            var hand = ForgeHandPose.Get(r, p, near);
            PaintArmAt(c, hand, near, p.Running, d);
        }

        /// <summary>One arm (prosthetic, mutant or organic) plus its growth and side armour, on the given hand pose.</summary>
        private static void PaintArmAt(PartCanvas c, ForgeHandPose hand, bool near, bool running, CharacterDefinition d)
        {
            foreach (var layer in ForgeCatalog.Layers(d))
                if (layer.Arm(c, hand, near, running, d)) return;
            if (d.zombie.Arm(near) == ZombieArm.Stump)
            {
                ZombiePainter.Stump(c, hand, near, d);
                return;
            }
            var prosthetic = d.prosthetics.Side(near);
            var m = d.mutations;
            bool anyMutantArm = MutationPainter.HasArm(d, true) || MutationPainter.HasArm(d, false);
            if (prosthetic.arm != ProstheticArm.Original)
                ProstheticPainter.Arm(c, hand, near, prosthetic, running, d);
            else if (SkeletonPainter.IsSkeleton(d))
                SkeletonPainter.Arm(c, hand, near, d, running);
            else if (MutationPainter.HasArm(d, near))
                MutationPainter.Arm(c, hand, near, m.Side(near).arm, running, d);
            else
            {
                PaintOrganicArm(c, hand, near, running, d);
                if (near && m.Has(MutantGrowths.Arm) && !anyMutantArm)
                    MutationPainter.ArmGrowth(c, hand, near, running);
                ZombiePainter.Arm(c, hand, near, d);
            }
            if (near && m.Has(MutantGrowths.Shoulder) && d.equipment.Side(true).shoulder == ShoulderGear.None)
                MutationPainter.ShoulderGrowth(c, hand);
            EquipmentPainter.PaintArmGear(c, hand, near, running, d);
        }

        private static void PaintOrganicArm(PartCanvas c, ForgeHandPose hand, bool near, bool running, CharacterDefinition d)
        {
            c.SetFrameAlong(hand.ShoulderX, hand.ShoulderY, hand.X, hand.Y);
            var sleeve = new Brush(near ? PartId.NearArm : PartId.FarArm, ForgeLayers.Sleeve(d));
            var handMaterial = ForgeLayers.Hand(d);
            bool giant = ForgeLayers.Frame(d) == ArmorFrame.Giant;
            for (int i = 0; i < hand.Width; i++)
            {
                if (running)
                {
                    int elbowX = (hand.ShoulderX + hand.X) / 2 - 1;
                    int elbowY = (hand.ShoulderY + hand.Y) / 2 + 1;
                    c.DrawLine(hand.ShoulderX + i, hand.ShoulderY, elbowX + i, elbowY, sleeve);
                    c.DrawLine(elbowX + i, elbowY, hand.X + i, hand.Y, sleeve);
                }
                else
                    c.DrawLine(hand.ShoulderX + i, hand.ShoulderY, hand.X + i, hand.Y, sleeve);
                c.Plot(hand.X + i, hand.Y, sleeve.WithMaterial(handMaterial));
                // A giant's hand is a fist, two rows deep.
                if (giant) c.Plot(hand.X + i, hand.Y + 1, sleeve.WithMaterial(handMaterial).WithShade(i == hand.Width - 1 ? -1 : 0));
            }
            c.ResetFrame();
        }

        private static void PaintLeg(PartCanvas c, CharacterRig r, CharacterDefinition d, ForgePose p, bool near)
        {
            foreach (var layer in ForgeCatalog.Layers(d))
                if (layer.Leg(c, r, p, near, d)) return;
            var prosthetic = d.prosthetics.Side(near);
            if (prosthetic.leg != ProstheticLeg.Original && !prosthetic.coverLeg)
            {
                ProstheticPainter.Leg(c, r, p, near, prosthetic, d);
                EquipmentPainter.PaintSideLegGear(c, r, p, near, d);
                return;
            }
            if (SkeletonPainter.IsSkeleton(d))
            {
                SkeletonPainter.Leg(c, r, p, near, d);
                EquipmentPainter.PaintSideLegGear(c, r, p, near, d);
                return;
            }
            if (p.Kneeling)
            {
                KneelingLeg(c, r, d, p, near);
                return;
            }
            int x0 = near ? r.NearLegX0 : r.FarLegX0;
            int dx = near ? p.NearFootX : p.FarFootX, dy = near ? p.NearFootY : p.FarFootY;
            c.SetFrameAlong(x0, r.PelvisY + p.BodyY, x0 + dx, r.Ground + dy);
            var leg = new Brush(near ? PartId.NearLeg : PartId.FarLeg, ForgeLayers.Legs(d));
            for (int x = x0; x < x0 + r.LegWidth; x++)
            {
                if (p.Running)
                {
                    int kneeX = x + dx / 2 + 1;
                    int kneeY = (r.PelvisY + p.BodyY + r.Ground + dy) / 2;
                    c.DrawLine(x, r.PelvisY + p.BodyY, kneeX, kneeY, leg);
                    c.DrawLine(kneeX, kneeY, x + dx, r.Ground + dy, leg);
                }
                else
                    c.DrawLine(x, r.PelvisY + p.BodyY, x + dx, r.Ground + dy, leg);
                if (d.outfit.shoes)
                    c.Plot(x + dx, r.Ground + dy, leg.WithMaterial(MaterialSlot.Leather));
                EquipmentPainter.PaintBoot(c, x + dx, r.Ground + dy, 1, near, d);
            }
            c.ResetFrame();
            EquipmentPainter.PaintSideLegGear(c, r, p, near, d);
            ZombiePainter.Leg(c, r, p, near, d);
        }

        /// <summary>
        /// Kneeling legs: the near thigh drops to a knee on the ground with the shin folded back; the far thigh runs
        /// forward to a raised knee with the shin down to a forward foot.
        /// </summary>
        private static void KneelingLeg(PartCanvas c, CharacterRig r, CharacterDefinition d, ForgePose p, bool near)
        {
            int x0 = near ? r.NearLegX0 : r.FarLegX0;
            int hipY = r.PelvisY + p.BodyY;
            int footX = x0 + (near ? p.NearFootX : p.FarFootX);
            int kneeX = near ? x0 + 1 : x0 + 2, kneeY = near ? r.Ground : Math.Max(hipY + 1, hipY + (r.Ground - hipY) / 2 - 1);
            c.SetFrameAlong(x0, hipY, footX, r.Ground);
            var leg = new Brush(near ? PartId.NearLeg : PartId.FarLeg, ForgeLayers.Legs(d));
            for (int x = 0; x < r.LegWidth; x++)
            {
                c.DrawLine(x0 + x, hipY, kneeX + x, kneeY, leg);
                c.DrawLine(kneeX + x, kneeY, footX + x, r.Ground, leg);
                if (d.outfit.shoes)
                    c.Plot(footX + x, r.Ground, leg.WithMaterial(MaterialSlot.Leather));
                EquipmentPainter.PaintBoot(c, footX + x, r.Ground, 1, near, d);
            }
            c.ResetFrame();
            EquipmentPainter.PaintSideLegGear(c, r, p, near, d);
            ZombiePainter.Leg(c, r, p, near, d);
        }

        private static void PaintContactShadow(PixelImage image, PartCanvas canvas, PixelColor color)
        {
            // Resolve internal depth as well as the outside silhouette. Weapon is in front of shield;
            // shield is in front of armor/body. Never erase a grip or grow the sprite's alpha footprint.
            for (int y = 1; y < canvas.Height - 1; y++)
                for (int x = 1; x < canvas.Width - 1; x++)
                {
                    var part = canvas.PartAt(x, y);
                    if (part == PartId.None)
                        continue;
                    var material = canvas.MaterialAt(x, y);
                    if ((part == PartId.NearArm || part == PartId.FarArm) && material == MaterialSlot.Skin)
                        continue;
                    PixelColor original = image.Get(x, y);
                    bool contact = GearInFront(canvas.PartAt(x - 1, y), part) || GearInFront(canvas.PartAt(x + 1, y), part) || GearInFront(canvas.PartAt(x, y - 1), part) || GearInFront(canvas.PartAt(x, y + 1), part);
                    bool cast = GearInFront(canvas.PartAt(x - 1, y - 1), part) || GearInFront(canvas.PartAt(x - 1, y - 2), part);
                    if (contact)
                    {
                        // A dark seam on the receiving surface; even matching metal colors stay distinct.
                        image.Set(x, y, new PixelColor((byte)Math.Min(color.r, original.r * .32f), (byte)Math.Min(color.g, original.g * .32f), (byte)Math.Min(color.b, original.b * .32f), original.a));
                    }
                    else if (cast)
                        image.Set(x, y, new PixelColor((byte)(original.r * .55f), (byte)(original.g * .55f), (byte)(original.b * .55f), original.a));
                    else if ((part == PartId.Weapon && material == MaterialSlot.WeaponMetal || part == PartId.Shield && material == MaterialSlot.ShieldMetal) && canvas.PartAt(x, y - 1) != part)
                    {
                        // Restrained top-edge glint complements the dark contact side without recoloring the item.
                        image.Set(x, y, new PixelColor((byte)(original.r + (255 - original.r) * .23f), (byte)(original.g + (255 - original.g) * .23f), (byte)(original.b + (255 - original.b) * .23f), original.a));
                    }
                }
        }

        private static bool GearInFront(PartId front, PartId back)
        {
            if (front == PartId.Weapon)
                return back != PartId.Weapon;
            if (front == PartId.Shield)
                return back != PartId.Shield && back != PartId.Weapon && back != PartId.NearArm;
            return false;
        }

        private static void PaintDust(PixelImage image, CharacterRig rig, ForgeAnimation state, int frame, PixelColor color)
        {
            frame = Math.Max(0, Math.Min(ForgeAnimationInfo.FrameCount(state) - 1, frame));
            if (state == ForgeAnimation.Jump || state == ForgeAnimation.Die)
            {
                PaintImpactDust(image, rig, state, frame, color);
                return;
            }

            bool roll = state == ForgeAnimation.Roll, walk = state == ForgeAnimation.Walk;
            if (color.a == 0 || (roll && (frame < 2 || frame > 10)))
                return;
            int age = roll ? (frame - 2) % 3 : frame % 2;
            int leftFoot = rig.AnchorX;
            for (int y = rig.Ground - 2; y <= rig.Ground; y++)
                for (int x = 1; x < rig.AnchorX; x++)
                    if (image.Get(x, y).a != 0)
                    {
                        leftFoot = Math.Min(leftFoot, x);
                        break;
                    }

            int cx = leftFoot - 2 - age, cy = rig.Ground;
            color.a = 255;
            // Walk: just 1–2 pixels. Run/roll: a tiny rounded contact puff which breaks up behind the foot.
            EffectPixel(image, cx, cy - 1, color);
            if (age == 0 || !walk)
                EffectPixel(image, cx - 1, cy, color);
            if (!walk)
            {
                EffectPixel(image, cx, cy, color);
                EffectPixel(image, cx + 1, cy, color);
                if (age > 0)
                    EffectPixel(image, cx - 2, cy - 2, color);
            }
        }

        private static void PaintImpactDust(PixelImage image, CharacterRig rig, ForgeAnimation state, int frame, PixelColor color)
        {
            if (color.a == 0)
                return;
            bool jump = state == ForgeAnimation.Jump;
            // Timed to contact, not the airborne portion or the held corpse pose.
            int age = jump ? (frame >= 8 ? frame - 8 : frame - 1) : frame - 5;
            if (jump ? !(frame == 1 || frame == 2 || frame == 8 || frame == 9) : frame < 5 || frame > 8)
                return;
            int left = rig.AnchorX - rig.LegWidth, right = rig.AnchorX + rig.LegWidth;
            for (int row = rig.Ground - 3; row <= rig.Ground + 1; row++)
                for (int column = 1; column < image.Width - 1; column++)
                    if (image.Get(column, row).a != 0)
                    {
                        left = Math.Min(left, column);
                        right = Math.Max(right, column);
                    }

            int spread = age + 2;
            color.a = 255;
            for (int side = -1; side <= 1; side += 2)
            {
                int x = side < 0 ? left - spread : right + spread;
                int y = rig.Ground - (age > 1 ? 1 : 0);
                EffectPixel(image, x, y, color);
                if (age < 2)
                {
                    EffectPixel(image, x + side, y, color);
                    EffectPixel(image, x, y - 1, color);
                    if (!jump)
                        EffectPixel(image, x - side, y, color);
                }
            }
        }

        // The neck is part of the upper-body transform: it cannot drift away from the chest.
        // The hips sink first; the knees fold back while the chest folds forward at the hips.
        private static PartCanvas CollapseBody(PartCanvas source, CharacterRig rig, ForgePose pose, CharacterDefinition d)
        {
            double t = pose.Collapse;
            if (t <= 0)
                return source;
            double chest = Math.Max(0, (t - .18) / .82);
            double knees = Math.Min(1, t * 1.7);
            double angle = chest * Math.PI / 2;
            // Prone depth is foreshortened as the body settles against the ground.
            double depth = 1 - .45 * chest;
            double cos = Math.Cos(angle), sin = Math.Sin(angle);
            double hipX = rig.AnchorX - 3 * t;
            double hipY = rig.PelvisY + Math.Max(1, rig.Ground - rig.PelvisY - 1) * knees;
            // One ground correction for the connected chest/head, never one per body part.
            double bottom = double.MinValue;
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                    if (!source.IsEmpty(x, y))
                    {
                        int layer = CollapseLayer(source.PartAt(x, y), y, rig);
                        if (layer == 1 || layer == 2)
                            bottom = Math.Max(bottom, (sin * (x - rig.AnchorX) + cos * (y - rig.PelvisY)) * depth + hipY);
                    }

            hipY -= Math.Max(0, bottom - rig.Ground);
            var result = new PartCanvas(source.Width, source.Height);
            // Both legs and upper body share exactly the same moving hip joint.
            for (int layer = 0; layer < 2; layer++)
            {
                double a = layer == 0 ? -knees * Math.PI / 2 : angle;
                double c = Math.Cos(a), sn = Math.Sin(a);
                for (int y = 1; y < result.Height - 1; y++)
                    for (int x = 1; x < result.Width - 1; x++)
                    {
                        double dx = x - hipX, dy = (y - hipY) / depth;
                        int sx = Round(c * dx + sn * dy + rig.AnchorX);
                        int sy = Round(-sn * dx + c * dy + rig.PelvisY);
                        if (source.IsEmpty(sx, sy))
                            continue;
                        int partLayer = CollapseLayer(source.PartAt(sx, sy), sy, rig);
                        if (layer == 0 ? partLayer == 0 : partLayer == 1 || partLayer == 2)
                            result.CopyPixel(source, sx, sy, x, y);
                    }
            }

            // Hands release the equipment and come down beside the chest, still attached at the shoulders.
            for (int side = 0; side < 2; side++)
            {
                bool near = side == 1;
                var hand = ForgeHandPose.Get(rig, pose, near);
                double shoulderX = cos * (hand.ShoulderX - rig.AnchorX) - sin * (hand.ShoulderY - rig.PelvisY) + hipX;
                double shoulderY = (sin * (hand.ShoulderX - rig.AnchorX) + cos * (hand.ShoulderY - rig.PelvisY)) * depth + hipY;
                double handX = hand.X + (shoulderX + 2 - hand.X) * t;
                double handY = hand.Y + (rig.Ground - hand.Y) * t;
                hand.ShoulderX = Round(shoulderX); hand.ShoulderY = Round(shoulderY);
                hand.X = Round(handX); hand.Y = Round(handY);
                PaintArmAt(result, hand, near, false, d);
                if (HasOrganicHand(d, near)) EquipmentPainter.PaintGlove(result, hand, near, d);
            }

            return result;
        }

        private static int CollapseLayer(PartId part, int y, CharacterRig rig)
        {
            if (part == PartId.NearArm)
                return 4;
            if (part == PartId.FarArm)
                return 3;
            if (part == PartId.Head || part == PartId.Hair || part == PartId.LongHair || part == PartId.Beard || part == PartId.NearEar || part == PartId.FarEar || part == PartId.Helmet || (part == PartId.Detail && y <= rig.HeadY1))
                return 2;
            return part == PartId.NearLeg || part == PartId.FarLeg || part == PartId.Skirt ? 0 : 1;
        }

        // Released equipment has its own ground trajectory, independent of the body.
        private static void DropEquipment(PartCanvas source, PartCanvas target, CharacterRig rig, float t, bool shield, bool melee = false)
        {
            int x0 = source.Width, x1 = -1, bottom = -1;
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                    if (!source.IsEmpty(x, y))
                    {
                        x0 = Math.Min(x0, x);
                        x1 = Math.Max(x1, x);
                        bottom = Math.Max(bottom, y);
                    }

            if (x1 < 0)
                return;
            double cx = (x0 + x1) * .5;
            double angle = shield || melee ? 90 * t * Math.PI / 180 : 0;
            double cos = Math.Cos(angle), sin = Math.Sin(angle);
            double scaleY = shield ? 1 - .60 * t : 1;
            int rotatedBottom = int.MinValue;
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                    if (!source.IsEmpty(x, y))
                        rotatedBottom = Math.Max(rotatedBottom, Round((sin * (x - cx) + cos * (y - bottom)) * scaleY + bottom));
            double dx = (shield ? -1 : 2) * t;
            double dy = (rig.Ground - rotatedBottom) * t;
            for (int y = 0; y < target.Height; y++)
                for (int x = 0; x < target.Width; x++)
                {
                    double rx = x - cx - dx, ry = (y - bottom - dy) / scaleY;
                    int sx = Round(cos * rx + sin * ry + cx), sy = Round(-sin * rx + cos * ry + bottom);
                    if (!source.IsEmpty(sx, sy))
                        target.CopyPixel(source, sx, sy, x, y);
                }
        }

        // Effects are drawn only into transparent pixels, before facing is mirrored.
        // No solid smear over the face or equipment, and no effect in resting/held states.
        private static void PaintMotionLines(PixelImage image, CharacterRig rig, ForgeAnimation state, int frame, PixelColor color)
        {
            frame = Math.Max(0, Math.Min(ForgeAnimationInfo.FrameCount(state) - 1, frame));
            bool attack = (state == ForgeAnimation.Attack && frame >= 4 && frame <= 6) || (state == ForgeAnimation.Attack2 && frame >= 4 && frame <= 5);
            if (!attack)
                return;
            if (!image.TryGetOpaqueBounds(out int x0, out int y0, out int x1, out int y1))
                return;
            if (color.a == 0)
                return;
            color.a = 255;
            double cx = attack ? rig.AnchorX + 3 : (x0 + x1) * 0.5;
            double cy = (y0 + y1) * 0.5;
            double rx = attack ? Math.Max(9, x1 - cx + 3) : (x1 - x0) * 0.5 + 3;
            double ry = (y1 - y0) * 0.5 + 3;
            double start = attack ? -85 + (frame - 4) * 25 : 165 + (frame - 3) * 35;
            for (int band = 0; band < 2; band++)
                for (int step = 0; step <= 38; step += 2)
                {
                    double a = (start + step) * Math.PI / 180;
                    int x = Round(cx + (rx + band * 3) * Math.Cos(a));
                    int y = Round(cy + (ry + band * 2) * Math.Sin(a));
                    if (y <= rig.Ground + 1)
                        EffectPixel(image, x, y, color);
                }
        }

        private static void EffectPixel(PixelImage image, int x, int y, PixelColor color)
        {
            if (x > 0 && y > 0 && x < image.Width - 1 && y < image.Height - 1 && image.Get(x, y).a == 0)
                image.Set(x, y, color);
        }

        private static void Copy(PartCanvas source, PartCanvas target, int dx, int dy)
        {
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                    if (!source.IsEmpty(x, y))
                        target.CopyPixel(source, x, y, x + dx, y + dy);
        }
        /// <summary>
        /// A swing arc (motion lines, blade trail) is drawn side-on: an arc in the body's forward / up plane. Front on
        /// and from behind that plane is seen edge on, so the arc becomes a streak 2 px wide in the column of the weapon
        /// hand, its forward reach foreshortened down (front) or up (back) the screen (see ForgeHandPose.Forward). From
        /// behind only where the body does not cover it.
        /// </summary>
        private static void PaintSwing(PixelImage image, CharacterRig rig, ForgePose pose, Action<PixelImage> paint)
        {
            if (!rig.Frontal)
            {
                paint(image);
                return;
            }
            var side = new PixelImage(image.Width, image.Height);
            Array.Copy(image.Pixels, side.Pixels, image.Pixels.Length);
            paint(side);
            var hand = ForgeHandPose.Get(rig, pose, true);
            int ox = hand.X + pose.RootX, cx = rig.AnchorX + 3; // the arcs are centred just in front of the anchor
            for (int i = 0; i < side.Pixels.Length; i++)
            {
                if (side.Pixels[i] == image.Pixels[i]) continue;
                int x = i % image.Width, y = i / image.Width, ty = y + ForgeHandPose.Forward(rig, x - cx);
                for (int w = 0; w < 2; w++)
                {
                    int tx = ox + w;
                    if (tx <= 0 || ty <= 0 || tx >= image.Width - 1 || ty >= image.Height - 1) continue;
                    if (rig.View == ViewAngle.Back && image.Get(tx, ty).a != 0) continue;
                    image.Set(tx, ty, side.Pixels[i]);
                }
            }
        }

        /// <summary>
        /// The poses are made side-on, with x forward. Moves forward (body, head, root, feet) become moves across the
        /// screen shortened to two thirds in 3/4 back, and moves down (towards the camera, front on) or up (away, from
        /// behind) the screen square on (see ForgeHandPose.Forward / Across).
        /// </summary>
        private static ForgePose ToView(ForgePose p, CharacterRig r)
        {
            if (r.View == ViewAngle.ThreeQuarterFront) return p;
            int F(int v) => ForgeHandPose.Forward(r, v);
            int A(int v) => r.Frontal ? 0 : ForgeHandPose.Across(r, v);
            p.RootY += F(p.RootX); p.RootX = A(p.RootX);
            p.BodyY += F(p.BodyX); p.BodyX = A(p.BodyX);
            p.HeadY += F(p.HeadX); p.HeadX = A(p.HeadX);
            p.NearFootY += F(p.NearFootX); p.NearFootX = A(p.NearFootX);
            p.FarFootY += F(p.FarFootX); p.FarFootX = A(p.FarFootX);
            return p;
        }

        /// <summary>
        /// Death front on and from behind. The body falls away from the camera (backwards front on, so the face stays
        /// seen; forwards from behind): the upper body turns about the hip around the screen's x axis, so its height
        /// becomes cos a + sin a / 3 of itself (the lying length foreshortened up the screen, see
        /// ForgeHandPose.Forward). The knees fold towards the camera the same way down the screen, and the hip sinks
        /// so the feet stay on the ground. Columns do not move.
        /// </summary>
        private static PartCanvas CollapseFrontal(PartCanvas source, CharacterRig rig, ForgePose pose, CharacterDefinition d)
        {
            double t = pose.Collapse;
            if (t <= 0)
                return source;
            double chest = Math.Max(0, (t - .18) / .82) * Math.PI / 2;
            double knees = Math.Min(1, t * 1.7) * Math.PI / 2;
            double up = Math.Cos(chest) + Math.Sin(chest) / 3, down = Math.Cos(knees) + Math.Sin(knees) / 3;
            int legLength = Math.Max(1, rig.Ground - rig.PelvisY);
            double hipY = rig.Ground - legLength * down;
            var result = new PartCanvas(source.Width, source.Height);
            for (int y = 1; y < result.Height - 1; y++)
                for (int x = 1; x < result.Width - 1; x++)
                {
                    // Legs below the hip, upper body above it (inverse sampling: each screen row from its source row).
                    if (y >= hipY)
                    {
                        int sy = Round(rig.PelvisY + (y - hipY) / down);
                        if (!source.IsEmpty(x, sy) && CollapseLayer(source.PartAt(x, sy), sy, rig) == 0)
                            result.CopyPixel(source, x, sy, x, y);
                    }
                    else
                    {
                        int sy = Round(rig.PelvisY - (hipY - y) / up);
                        if (!source.IsEmpty(x, sy) && CollapseLayer(source.PartAt(x, sy), sy, rig) is 1 or 2)
                            result.CopyPixel(source, x, sy, x, y);
                    }
                }

            // Hands release the equipment and come down beside the chest, still attached at the shoulders.
            for (int side = 0; side < 2; side++)
            {
                bool near = side == 1;
                var hand = ForgeHandPose.Get(rig, pose, near);
                double shoulderY = hipY - (rig.PelvisY - hand.ShoulderY) * up;
                hand.ShoulderY = Round(shoulderY);
                hand.Y = Round(hand.Y + (shoulderY + 2 - hand.Y) * t);
                PaintArmAt(result, hand, near, false, d);
                if (HasOrganicHand(d, near)) EquipmentPainter.PaintGlove(result, hand, near, d);
            }

            return result;
        }

        [ThreadStatic] private static bool unrolled;

        /// <summary>
        /// A roll front on and from behind: the curled body somersaults about the screen's x axis (forward, towards
        /// the camera front on). Its height is |cos a| of itself, but a curled body is about as deep as it is tall, so
        /// never less than three fifths. While the side facing away from the camera comes round (cos a &lt; 0) the
        /// other view of the same curled body is shown, turned half round in the picture (a half turn about x is a
        /// half turn about the vertical axis and a half turn in the picture). The ball keeps its lowest point on the
        /// ground.
        /// </summary>
        private static PartCanvas RollFrontal(PartCanvas source, CharacterRig rig, ForgePose pose, CharacterDefinition definition, ForgeAnimation animation, int frame, StyleProfile style)
        {
            double a = pose.RollAngle * Math.PI / 180, cos = Math.Cos(a);
            if (rig.View == ViewAngle.Back) cos = Math.Cos(-a);
            var side = source;
            bool turned = cos < 0;
            if (turned)
            {
                var other = definition.Clone();
                other.view = rig.View == ViewAngle.Front ? ViewAngle.Back : ViewAngle.Front;
                unrolled = true;
                try { Render(other, animation, frame, style, out side); }
                finally { unrolled = false; }
            }
            double scale = Math.Max(0.6, Math.Abs(cos));
            int x0 = side.Width, x1 = -1, y0 = side.Height, y1 = -1;
            for (int y = 0; y < side.Height; y++)
                for (int x = 0; x < side.Width; x++)
                    if (!side.IsEmpty(x, y)) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            var result = new PartCanvas(source.Width, source.Height);
            if (x1 < 0) return result;
            double cy = (y0 + y1) / 2.0;
            int height = Round((y1 - y0) * scale);
            int top = rig.Ground - height;
            for (int y = top; y <= rig.Ground; y++)
                for (int x = x0; x <= x1; x++)
                {
                    // Turned: upside down and left for right about the middle of the body.
                    double v = (y - top) / Math.Max(0.001, scale);
                    int sy = turned ? Round(y1 - v) : Round(y0 + v);
                    int sx = turned ? x0 + x1 - x : x;
                    if (sy >= 0 && sy < side.Height && !side.IsEmpty(sx, sy))
                        result.CopyPixel(side, sx, sy, x, y);
                }

            return result;
        }

        private static PartCanvas RotateGrounded(PartCanvas source, CharacterRig rig, float degrees, bool aroundBody = false)
        {
            double angle = degrees * Math.PI / 180, cos = Math.Cos(angle), sin = Math.Sin(angle);
            var result = new PartCanvas(source.Width, source.Height);
            double centerY = aroundBody ? (rig.HeadY0 + rig.Ground) * 0.5 : rig.Ground;
            int maxY = int.MinValue;
            // Compute ground correction BEFORE rasterisation; otherwise a wide body can be clipped
            // below the source canvas during rotation and moving it afterwards cannot restore it.
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                    if (!source.IsEmpty(x, y))
                        maxY = Math.Max(maxY, Round(sin * (x - rig.AnchorX) + cos * (y - centerY) + centerY));
            if (maxY == int.MinValue)
                return result;
            int groundOffset = rig.Ground - maxY;
            // Inverse sampling avoids holes caused by forward rounding during the fall.
            for (int y = 0; y < result.Height; y++)
                for (int x = 0; x < result.Width; x++)
                {
                    double dx = x - rig.AnchorX, dy = y - centerY - groundOffset;
                    int sx = Round(cos * dx + sin * dy + rig.AnchorX);
                    int sy = Round(-sin * dx + cos * dy + centerY);
                    if (!source.IsEmpty(sx, sy))
                        result.CopyPixel(source, sx, sy, x, y);
                }

            return result;
        }

        private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }
}

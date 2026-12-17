# Changelog

## [1.3.1] - 2026-12-16

- **Leave a Review** button in the character creator (Editor only; `features.review` hides it), and the Forge window asks for a review after every third export until you answer.

## [1.3.0] - 2026-12-08

- In-game character creator (`ForgeCharacterCreator`): a ready scene in `Scenes/ForgeCharacterCreator.unity` (press Play), a tabbed player-facing panel, every section switchable under Features. A control that would change no pixel hides itself.
- `ForgeCreatorThemes`: a theme registers its roles and generator so the creator offers that theme's roles, outfits and weapons.
- Tools menu: Create Character Creator Scene.

## [1.2.0] - 2026-12-05

- `ArmorFrame.Mount`: a rider on a big animal (or the animal alone) renders on the Huge 144 x 112 canvas while the rider keeps a Normal body and poses.
- Layer hook `HidesCharacter`: no person is drawn (an animal without a rider); the Forge window then shows only the theme's settings.
- Layer hook `PoseAnimation`: the animation the person's pose is sampled from (a rider sits through the mount's walk with the Idle bob); the frame wraps to its length, the clock and gear keep the played animation.
- Forge window: the gear locks of a mech apply only to `ArmorFrame.Mech`, not to every Huge character.
- `ColorRamp.FromColors` and `MaterialPalette.SetRamp`: a theme sets its own hand-made colour ramps as they are.

## [1.1.0] - 2026-11-24

- Huge size class: `ArmorFrame.Mech` (walkers and mechs, about 2x) renders on a 144 x 112 canvas (`HugeCanvasPadding`); every other character keeps its frame size.
- Layer hooks `DrawsFrame` / `DrawFrame`: a theme draws a whole frame (a mech around its pilot, who keeps any theme's head) and the Core still shades, outlines, builds the emission mask and mirrors it.
- Theme animation slots: `ForgeCatalog.Register(id, name, AnimationSlot)` in the theme's own id range; every character plays them (the slot's on-foot Core animation when no layer draws it). `ForgeAnimationInfo.All` / `AllNames` / `ShotFrames`; the animator sends a shoot event per shot frame and the strike event of a slot; baked prefabs, the Forge window and the animator inspector list the slots.
- Forge window: while a character pilots a Huge mech, the gear and outfit fields the cockpit cannot show (weapon, shield, cape, gloves, boots, side gear, shoes) are locked. The preview frames a mech's whole 144 x 112 canvas and has its own zoom (0.5-2.5, default 1), in the lit preview too.
- Forge window: the gear and outfit popups list only the Core and the chosen theme; the new Mixed theme choice lists every installed theme. Theme outfits are now selectable by name (they were missing from the outfit popup).

## [1.0.0] - 2026-11-18

- First release of the Core as its own package; themes are separate packages.
- Each theme has its own material slots (`MaterialPalette.FirstThemeSlot + N * ThemeSlotSpan` for kinds N001-N999; `MaterialSlot` is now 16-bit), so gear of several themes on one character keeps its colours.
- A Small armour frame and size class (0.75x, sidekicks); `MaterialPalette.SetGlow` slots are lights in the emission mask.
- Layer hooks `Cape(..., GlowClock)` (a cape that blows with the animation), `FramePass` (the finished material map) and `Matter` (effects kept out of the emission mask).
- Forge window: with a theme selected, changing a generation option (role, era, grade...) regenerates the gear too instead of keeping the old gear; in Core mode the Stick toggle now takes effect at once.

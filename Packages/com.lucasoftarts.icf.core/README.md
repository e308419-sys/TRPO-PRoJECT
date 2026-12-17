# Infinite Character Forge — Core

> **Thank you for downloading!** We would love it if you could [leave a review on the Asset Store](https://assetstore.unity.com/packages/slug/436268#reviews). Your reviews keep this project alive and help us keep upgrading it.

Procedural six-direction pixel characters for Unity. One seed gives one character, identical on every platform:
every race, all animations, gear quality, prostheses, mutations, zombies and ghosts. Theme packs add their own
weapons, clothing and roles on top.

## Install

Add this package to your project (Package Manager → *Add package from disk*, or `Packages/manifest.json`). Theme
packs depend on it.

## Quick start

```csharp
using LucasoftArts.InfiniteCharacterForge;

var character = CharacterForge.Generate(race: CharacterRace.Human, seed: 12345);
spriteRenderer.sprite = character.GetSprite(pixelsPerUnit: 16);

character.Definition.appearance.earStyle = EarStyle.Long; // edit any parameter...
character.Rebuild();                                      // ...same sprite, new pixels

string json = character.ToJson();                         // save; ForgeCharacter.FromJson restores it exactly
```

## Editor

- **Window → 2D Infinite Character Forge Core**: generate, browse seeds, edit every parameter, preview animations
  in all directions, export prefabs and PNG sheets, and build custom race presets. Installed theme packs appear in
  the window's Theme menu.
- **Tools → 2D Infinite Character Forge Core → Create Demo Scene / Create Animation Demo Scene / Create Character
  Creator Scene** (see *In-game character creator* below).
- `Integrations/URP/ForgeURP.unitypackage`: an optional lit material for the Universal Render Pipeline.

## Tests

EditMode NUnit tests (Window → General → Test Runner). `Tests/Editor/ThemeContract.cs` is the shared contract that
every theme pack's tests run.

## In-game character creator

Open `Scenes/ForgeCharacterCreator.unity` in this package and press Play. Every theme package ships its own,
for example `Scenes/FantasyCharacterCreator.unity`, which offers that theme's roles, outfits and weapons and nothing
from other installed themes. (**Tools → 2D Infinite Character Forge Core → Create Character Creator Scene** builds a
fresh copy in `Assets/`.) It is a player-facing creator screen (not an editor window). A tabbed panel on the left holds
**Identity** (name, race, seed), **Look** (skin, hair style, hair colour, eyes) and **Gear** (outfit style and colour,
weapon). Randomize and Confirm sit at the bottom of the panel. The character stands on a lit pedestal in the middle
of the free space, under a banner with its name. It turns with the round arrows, by dragging across the stage, or
with Q / E, and the bar under it previews animations. **Confirm** logs the character's JSON and raises
`ForgeCharacterCreator.Confirmed`.

- **Turn sections on and off**: select *Character Creator* and tick the booleans under **Features**. A section
  that is off is not drawn at all, and a tab with nothing left in it disappears. `Preview Animations` picks the
  animation buttons, `Accent` sets the colour, and `Character Fill` sets how much of the stage the character fills.
  The camera is framed every frame (whole pixels per texel), so the character stays centred at any resolution.
- **Picks win**: the character is always seed + race + the player's picks, so a pick survives a race or seed
  change. Only Randomize forgets the picks (a typed name stays).
- **No dead controls**: hair style, hair colour, eyes, outfit colour and weapon hide themselves when they would
  change no pixel (a bald head with no beard, eyes or a stick seen from behind, a bare torso). The arrows skip
  options that draw exactly like the current one.
- **Use it in a game**: `creator.Confirmed += definition => ...;` then keep the definition (or
  `JsonUtility.ToJson(definition)`) and show it with a `PixelCharacterView`.
- **Theme**: the creator's `Theme` field names a theme, such as `Fantasy`; empty means the Core alone (its outfit
  styles and the stick). A theme registers itself in its `Register()` with
  `ForgeCreatorThemes.Register<TRole>(name, (role, race, seed) => ...)`. The creator samples that generator to
  learn the theme's outfits and weapons, and adds a **Role** section.
- **Add a section**: add a bool to `ForgeCharacterCreator.Features`, a nullable pick field, one line in `Compose()`
  that writes the pick onto the generated definition, and a block in `OnGUI` guarded by the bool. Clear the pick in
  `Randomize()`.

It is drawn with IMGUI, so Core still needs no UI package or EventSystem.

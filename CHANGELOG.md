# Changelog

## 0.2.3

- **Spawn guard: a reset no longer takes another place's spawners or their creatures.** Above ground, a troll cave, fuling
  village or charred fortress (and a dungeon's entrance) can sit beside a runestone's boar spawn points or a greydwarf nest.
  A nest inside the reset footprint was deleted for good, because nobody built it and the rebuild only places the
  location's own things. A spawner the location does not place is now always left alone.
- A creature tied to a spawner that stays is left alone too, wherever it stands, so a runestone's boar that wandered into
  a reset footprint is no longer deleted (its spawn point would only have made another).
- Dungeon interiors reset exactly as before. The log adds a `spawn guard` line when a reset left anything for these reasons.

## 0.2.2

- Works on Valheim 1.0.30. That update renamed the property Restless reads a location's name from, and every check
  failed with `MissingMethodException: ... SoftReference`1.get_Name()` until the server restarted on a fixed build.
  The name is now read under either spelling, so this build runs on 1.0.30 and on older versions alike.
- Works alongside OreMines (blacks7ar): its mines reset themselves, so Restless now leaves every `BOM_…Mine` location
  to it instead of resetting them a second time on its own schedule. Put one on `Include` to have Restless do it.

## 0.2.1

- Troll caves reset properly. Their inside is built high above the entrance, the way a dungeon's is, and was never
  cleared: every reset added another troll spawner, chest and set of pickables on top of the last. The first reset
  with 0.2.1 clears what piled up.
- A player inside a troll cave now holds its reset back, as in any dungeon.
- A reset also clears the creatures the location's spawners made, even ones that wandered out of it.
- A troll cave's reset touches only its own things, never a neighbouring burial chamber's.

## 0.2.0

- The config reloads live: save `com.raveniron.restless.cfg` and the server picks up the change within 3 seconds,
  no restart. The log names each setting that changed.
- New admin command `restless reload`: re-read the config now.
- Admin commands work from chat with no mod on the client: `/kick restless`, `/kick restless-reset-200`,
  `/kick restless-reload` and so on. The server catches the word before the game's kick sees it.
- The Queen's lair resets by default: `Mistlands_DvergrBossEntrance1` is no longer in the default `Exclude`. Its door
  seals again and the Queen comes back. A config file written by 0.1.0 keeps its own `Exclude` line; delete
  `Mistlands_DvergrBossEntrance1` from it to let her reset.

## 0.1.0

- First release. Dungeons (burial chambers, sunken crypts, frost caves, infested mines) reset after `ResetAfterDays`
  in-game days, the next time a player comes near, never while anyone is inside.
- Outdoor locations reset when listed in `Include`: fuling villages, charred fortresses and troll caves by default.
- Rebuilds use the game's own spawn code and the original seed, with the zone's terrain loaded, so the layout comes
  back as the world first made it.
- Player builds, tombstones, tamed creatures, terrain edits, trees and rocks, and dropped loot are never removed. A
  location players have built in is skipped (`SkipIfPlayerBuilt`).
- Admin console commands: `restless [radius]` and `restless reset [radius]`.

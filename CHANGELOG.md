# Changelog

## [0.3.1] - Villages and mines without the hitch

- A fuling village is laid out with light stand-ins, and the building over a dvergr mine goes up a few pieces at a time.
  These were the two steps of a reset that a small server could still feel (up to 174 ms in one frame, measured).
- The ground under a camp is no longer worked out again in every frame of a rebuild.
- If another mod listens to how locations are made, those two steps run in one go, as in 0.3.0. The result is the same.
- With `VerboseLogging`, the log lists the longest steps of every reset.

## [0.3.0] - Smarter and smoother

**When a place resets**

- The days count from a place's last visit, not from the first time somebody came near. A place nobody has been in since it
  was last fresh does not reset. Places already counting when you update are treated as visited once.
- Due places refill while the server is empty, or while every player is at least `QuietDistance` (500 m) away. A player
  coming within `TriggerDistance` stays as the last resort.
- Each place's days are shifted by up to `SpreadPercent` (15%), so a neighbourhood does not refill all at once. While
  players are online, at least `MinSecondsBetweenResets` (30) pass between two resets.
- `DaysPerPlace`: a number of days for a single kind of place, for example `GoblinCamp2:15`.

**What it protects**

- A place with a player's gravestone in it waits, for at most one more full count. The stone always stays.
- Only a base holds a reset back: a bed, ward, portal or chest, or more than `SmallBuildLimit` (10) pieces. A torch or two
  stays standing and the place resets around it. Before, a single piece held the whole place back.
- `restless protect` keeps the one place you are standing at from ever resetting; `restless unprotect` undoes it.
- A place is rebuilt before the old one is removed. If the rebuild fails, or a player walks in, the place stays as it was.
  Before, a rebuild that failed could lose the place for good.

**Smoother**

- All the work runs in small steps, a few milliseconds a frame (`MsPerFrame`): places load in the background, and dungeons
  are rebuilt room by room. If another mod changes how dungeons are made, the rebuild itself runs in one go and the log says so.
- Kinds of place are read while the server is empty, and rooms only for places that reset.

**New for admins**

- `restless next` lists what is due soonest and what holds it back. `restless preview` says what a reset here would remove
  and keep, without doing it. Both, and `protect`, also work from chat: `/kick restless-next`.
- `Rumours` (off by default): a short line at the top left when a player next comes near a place that has filled up again.
- Settings are the server's and are sent to anybody who has the mod. Players without it can still join.

**Fixed**

- Frost caves gained another set of bones with every reset.
- A wild rock or plant of a kind the location also places was removed by a reset and never came back.
- Resetting the same place twice within a few seconds could make a new object vanish.

## [0.2.3]
- **Spawn guard: a reset no longer takes another place's spawners or their creatures.** Above ground, a troll cave, fuling
  village or charred fortress (and a dungeon's entrance) can sit beside a runestone's boar spawn points or a greydwarf nest.
  A nest inside the reset footprint was deleted for good, because nobody built it and the rebuild only places the
  location's own things. A spawner the location does not place is now always left alone.
- A creature tied to a spawner that stays is left alone too, wherever it stands, so a runestone's boar that wandered into
  a reset footprint is no longer deleted (its spawn point would only have made another).
- Dungeon interiors reset exactly as before. The log adds a `spawn guard` line when a reset left anything for these reasons.

## [0.2.2]
- Works on Valheim 1.0.30. That update renamed the property Restless reads a location's name from, and every check
  failed with `MissingMethodException: ... SoftReference`1.get_Name()` until the server restarted on a fixed build.
  The name is now read under either spelling, so this build runs on 1.0.30 and on older versions alike.
- Works alongside OreMines (blacks7ar): its mines reset themselves, so Restless now leaves every `BOM_…Mine` location
  to it instead of resetting them a second time on its own schedule. Put one on `Include` to have Restless do it.

## [0.2.1]
- Troll caves reset properly. Their inside is built high above the entrance, the way a dungeon's is, and was never
  cleared: every reset added another troll spawner, chest and set of pickables on top of the last. The first reset
  with 0.2.1 clears what piled up.
- A player inside a troll cave now holds its reset back, as in any dungeon.
- A reset also clears the creatures the location's spawners made, even ones that wandered out of it.
- A troll cave's reset touches only its own things, never a neighbouring burial chamber's.

## [0.2.0]
- The config reloads live: save `com.raveniron.restless.cfg` and the server picks up the change within 3 seconds,
  no restart. The log names each setting that changed.
- New admin command `restless reload`: re-read the config now.
- Admin commands work from chat with no mod on the client: `/kick restless`, `/kick restless-reset-200`,
  `/kick restless-reload` and so on. The server catches the word before the game's kick sees it.
- The Queen's lair resets by default: `Mistlands_DvergrBossEntrance1` is no longer in the default `Exclude`. Its door
  seals again and the Queen comes back. A config file written by 0.1.0 keeps its own `Exclude` line; delete
  `Mistlands_DvergrBossEntrance1` from it to let her reset.

## [0.1.0]
- First release. Dungeons (burial chambers, sunken crypts, frost caves, infested mines) reset after `ResetAfterDays`
  in-game days, the next time a player comes near, never while anyone is inside.
- Outdoor locations reset when listed in `Include`: fuling villages, charred fortresses and troll caves by default.
- Rebuilds use the game's own spawn code and the original seed, with the zone's terrain loaded, so the layout comes
  back as the world first made it.
- Player builds, tombstones, tamed creatures, terrain edits, trees and rocks, and dropped loot are never removed. A
  location players have built in is skipped (`SkipIfPlayerBuilt`).
- Admin console commands: `restless [radius]` and `restless reset [radius]`.

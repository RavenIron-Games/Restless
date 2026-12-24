<!-- README schema v3 -->
<!-- README schema v3.1 -->
<!-- README schema v4 -->
<!-- README schema v4.1 -->
# 🪦 Restless

![ᛒ RESTLESS · THE DEAD COME BACK](https://img.shields.io/badge/RESTLESS-THE_DEAD_COME_BACK-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxVjEzTTMgMUw4IDRMMyA3TDggMTBMMyAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjOGNiN2E0IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) ![VERSION · 0.3.1](https://img.shields.io/badge/VERSION-0.3.1-8b1e1e?style=for-the-badge&labelColor=1b1b1b) ![INSTALL ON · SERVER](https://img.shields.io/badge/INSTALL_ON-SERVER-1f4e79?style=for-the-badge&labelColor=1b1b1b)

| ⏳ **30 days** | 🗺️ **Same layout** | 🛡️ **Builds untouched** | 🖥️ **Server side** |
|---|---|---|---|
| then it all comes back | the world's own seed | and never while you're inside | players need nothing |

*The crypt was empty when Sigrun left it: every urn smashed, every draugr cut down, the last chest scraped clean. A month later she walked past the door and heard something shuffling in the dark.*

### Dungeons that fill up again.

On a long-running server every crypt, cave and camp near home gets cleared once and stays empty for good. Restless brings them back. A set number of in-game days after its last visitor left, a place returns to exactly how the world first made it: the same rooms, full chests, and monsters back at their posts.

It happens quietly, while nobody is around to see it, and never while anyone is standing in it. Nothing a player built is ever removed.

![ᛞ NEW IN 0.3.1 · SMARTER AND SMOOTHER](https://img.shields.io/badge/NEW_IN_0.3.1-SMARTER_AND_SMOOTHER-8b1e1e?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAyVjEyTDkgMlYxMkwxIDIiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2JmODM4MyIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

> **🕰️ The days count from the last visit.** A place nobody has touched since it was last fresh is left alone, and due places refill while the server is empty or everybody is far away, so nobody waits at a door for it.
>
> **🎞️ No more freeze.** A reset used to happen in one frame. Now it is spread over many: rooms, huts and the building over a dvergr mine go up a few at a time. On a small server that froze for 0.3 to 2.6 seconds per reset, the longest step of a crypt is now about 25 ms.
>
> **🏠 A torch no longer blocks a crypt.** Only a real base holds a reset back: a bed, ward, portal or chest, or more than ten pieces. A gravestone holds it back too, for at most one more count.
>
> **🛡️ Rebuilt first, removed after.** If anything goes wrong, or a player walks in, the place stays as it was.
>
> **👑 For admins:** `restless next`, `restless preview` and `restless protect`, a number of days per kind of place, and an optional rumour when a place has filled up again.
>
> **🔧 Fixed:** frost caves gained another set of bones with every reset, and wild rocks and plants of a kind the location also places were lost for good.

![ᚾ BEFORE YOU INSTALL · READ THIS](https://img.shields.io/badge/BEFORE_YOU_INSTALL-READ_THIS-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTIgNUw4IDkiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q3YmM3OCIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

| | |
|---|---|
| **Who needs it** | **The server.** Players don't need it, and admins don't either: every command works from chat. |
| **Updating from 0.2** | Your settings stay. Places that were already counting count as visited once. An admin who has Restless in their own game should update it too. |
| **A cleared place comes back** | That's the point, but say so to your players: a crypt they emptied will be full again one day, monsters included. |
| **Loot left inside** | Items lying on the ground are kept, but a chest's contents are replaced with fresh loot. Don't store things in a dungeon's chests. |
| **Needs** | BepInEx only. No Jotunn, no asset bundles. |

![ᛒ I · WHAT COMES BACK](https://img.shields.io/badge/I-WHAT_COMES_BACK-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxVjEzTTMgMUw4IDRMMyA3TDggMTBMMyAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjOGNiN2E0IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

- **Every dungeon**: any location with an interior the game builds for it. On a vanilla world that's burial chambers, sunken crypts, frost caves, infested mines and the Queen's lair (its door seals again and the Queen comes back).
- **Outdoor locations you name**, in `Include`. By default: `GoblinCamp2`, `CharredFortress`, `TrollCave02` (fuling villages, charred fortresses and troll caves).
- **Never**: `Hildir_crypt`, `Hildir_cave`, `Hildir_plainsfortress` (Hildir's quest dungeons), and anything else you add to `Exclude`.

A reset removes what the location put there: the rooms and everything in them, the huts and walls, chests, spawners, any structure inside it that no player built, and the monsters standing in it. Then the game's own spawn code rebuilds it from the world's original seed, with the ground loaded so every hut lands where it first stood. The rooms come back room for room.

![ᛊ II · WHEN IT HAPPENS](https://img.shields.io/badge/II-WHEN_IT_HAPPENS-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNyAxTDIgNkw4IDhMMyAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjOGNiN2E0IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

1. **A visit starts the count.** Whoever walks into a place, or into its dungeon, starts its `ResetAfterDays` count, and every later visit starts it again. Standing at a crypt's door is no visit.
2. **Once it's due**, it refills while the server is empty, or while every player is at least `QuietDistance` (500 m) away.
3. **The last resort**: a place that is still due when a player comes within `TriggerDistance` (300 m) resets then, while they are still walking up to it.
4. **Never with anyone close**: it waits while any player is in the location, in its dungeon, or within `SafeDistance` (100 m) of its edge.

A place that stood before you installed the mod may have been looted long ago. Its first count starts when a player comes within 300 m of it.

The days are in-game days, and the world clock stops while the server is empty, so 30 days means 30 days somebody was playing. Each place's days are shifted by up to 15% (`SpreadPercent`), so a neighbourhood doesn't refill all at once. While players are online, at least 30 seconds (`MinSecondsBetweenResets`) pass between two resets.

**Days per kind of place.** `DaysPerPlace` gives a kind its own number, for example `GoblinCamp2:15, Mistlands_DvergrBossEntrance1:60`.

![ᛉ III · WHAT STAYS SAFE](https://img.shields.io/badge/III-WHAT_STAYS_SAFE-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxM1YxTTUgNkwxIDJNNSA2TDkgMiIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjOGNiN2E0IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

- **Anything a player built or owns**: pieces, portals, carts, boats. They stay standing, whatever happens around them.
- **Places with a base in them**, while `SkipIfPlayerBuilt` is on: with a bed, ward, portal or chest in it, or more than `SmallBuildLimit` (10) pieces, a place doesn't reset, and is checked again after another count.
- **Players, gravestones and tamed animals.** A place with a gravestone in it waits for its owner, for at most one more count. The stone stays either way.
- **Any one place you choose**: stand at it and type `restless protect`.
- **Terrain edits**, and the trees and rocks around a location.
- **Loot on the ground**, while `KeepDroppedItems` is on. An item of a kind the location itself places, like a fuling camp's barley, counts as the location's and is replaced.
- **Other places' spawners**, and the creatures tied to them: a runestone's boars, a greydwarf nest beside a troll cave.
- **Objects from mods the server doesn't know.**

![ᚠ THE TOOLBOX · ADMIN COMMANDS](https://img.shields.io/badge/THE_TOOLBOX-ADMIN_COMMANDS-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgNUw4IDFNMyA5TDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjOGNiN2E0IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

Open the console with **F5**. Every command checks the server's admin list.

| Command | What it does |
|---|---|
| `restless` | The location you're at: whether it resets (and why not, if it doesn't), its last visit, and how long until it's due. |
| `restless 200` | The same for every location within 200 m. |
| `restless next` | The ten places due soonest, and what holds any of them back. |
| `restless preview` | What a reset here would remove and what it would keep. It changes nothing. |
| `restless protect` | This one place never resets, not even by command. `restless unprotect` undoes it. |
| `restless reset` | Resets the nearest location that can reset, right now. Stand just outside it: nobody can be inside. |
| `restless reset 200` | Resets every one within 200 m (up to 5000 m), one after another, and sends you a summary. Any with a player inside are skipped. |
| `restless reload` | Re-reads the server's config right away and says what changed. You rarely need it: the server notices a saved config file within 3 seconds, no restart needed. |

**No mod on your game? Use chat.** The same commands work from the chat box with nothing installed, through the game's own `kick` command, which is the only admin command that carries a word to the server. Join the words with `-`:

| In chat | Same as |
|---|---|
| `/kick restless` | `restless` |
| `/kick restless-200` | `restless 200` |
| `/kick restless-next` | `restless next` |
| `/kick restless-preview` | `restless preview` |
| `/kick restless-protect` | `restless protect` |
| `/kick restless-reset` | `restless reset` |
| `/kick restless-reset-200` | `restless reset 200` |
| `/kick restless-reload` | `restless reload` |

The answer appears top left, and in full in the F5 console. Nobody gets kicked: a word starting with `restless-` never reaches the game's kick.

<details>
<summary>How to tell what a location is called</summary>

Stand at it and type `restless`. The first word of the answer is the name `Include` and `Exclude` want, for example `GoblinCamp2` or `Crypt3`. The server's log also lists each kind of location the first time a player comes near one, and says whether it resets.

</details>

![ᚨ RUMOURS · OFF UNTIL YOU WANT THEM](https://img.shields.io/badge/RUMOURS-OFF_UNTIL_YOU_WANT_THEM-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgMUw4IDVNMyA1TDggOSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjOGNiN2E0IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

Switch `Rumours` on, and the next players to come near a place that has filled up again see one short line at the top left, such as *Something shuffles in the dark below*. They need no mod for it. The lines are yours to write, in `DungeonRumours` and `OutdoorRumours`.

![ᛇ SMOOTH RUNNING · FOR SMALL SERVERS](https://img.shields.io/badge/SMOOTH_RUNNING-FOR_SMALL_SERVERS-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTUgMUw4IDRNNSAxM0wyIDEwIiBmaWxsPSJub25lIiBzdHJva2U9IiM4Y2I3YTQiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

Restless works in small steps and gives each frame at most `MsPerFrame` (4) milliseconds of its own work, then carries on in the next. Some single steps of the game can't be cut smaller and take longer. If you still feel a reset, lower that number: resets take longer, and are gentler. The server's log says after every reset how long it took and what its longest step was.

If another mod changes how the game builds dungeons, the rebuild runs in one go instead, as that mod expects. The log names the mod.

![ᚷ MULTIPLAYER · WHO RUNS WHAT](https://img.shields.io/badge/MULTIPLAYER-WHO_RUNS_WHAT-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxTDkgMTNNOSAxTDEgMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzgzOWRiNSIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

| 🖥️ Server | 👑 Admins | 🧍 Players |
|---|---|---|
| Does all the work: watches who is near what, and resets. | Install it to use `restless` in F5, or use `/kick restless` in chat with nothing installed. | Need nothing. They just find the places full again. |

A player without the mod can always join. The settings are the server's: they are sent to anybody who has the mod, and only admins can change them while `LockConfiguration` is on.

![ᛗ COMPATIBILITY · LIVING TOGETHER](https://img.shields.io/badge/COMPATIBILITY-LIVING_TOGETHER-2e5e3a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxM1YxTDkgN005IDEzVjFMMSA3IiBmaWxsPSJub25lIiBzdHJva2U9IiM4Y2E2OTIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

| | |
|---|---|
| **Other location reset mods** | Don't run two. Each would reset on its own schedule. |
| **OreMines (blacks7ar)** | Works alongside. Its mines reset themselves, so Restless leaves every `BOM_…Mine` location to it. To have Restless reset one instead, put its name in `Include`. |
| **Mods that add locations** | Their dungeons reset if the game builds their interiors the way it builds its own. For anything else, add its name to `Include`. Objects from a mod the server doesn't have are never removed. |
| **Expand World Data** | It changes how dungeons are built, so there a rebuild runs in one go. |
| **Mods that add items or creatures** | Fine. Restless only removes what the location placed, the creatures standing in it, and the ones its spawners made. |

![ᛚ SETTINGS · ALL ON THE SERVER](https://img.shields.io/badge/SETTINGS-ALL_ON_THE_SERVER-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZDdiYzc4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

Every setting is read on the server, in `BepInEx\config\com.raveniron.restless.cfg`. No restart needed: save the file and the server picks up the change within 3 seconds, and its log names each setting that changed.

| 🔒 Setting | Default | What it does |
|---|---|---|
| `LockConfiguration` | `true` | The server's settings apply to everybody who has the mod, and only admins can change them. |
| `Enabled` | `true` | Master switch. |
| `ResetAfterDays` | `30` (0.1-1000) | In-game days from a place's last visit to its reset. The world clock stops while the server is empty. |
| `DaysPerPlace` | empty | Kinds of place with their own number of days, as `name:days`, comma separated. |
| `SpreadPercent` | `15` (0-50) | Each place's days are shifted by up to this many percent, always the same for the same place. 0 for no shift. |
| `QuietDistance` | `500` (100-5000) | A due place resets while every player is at least this far away (metres), and while the server is empty. |
| `TriggerDistance` | `300` (50-1000) | The last resort: a place still due resets when a player comes this close (metres). |
| `SafeDistance` | `100` (0-500) | ...but never while a player is this close to its edge, or inside its dungeon (metres). |
| `Include` | `GoblinCamp2, CharredFortress, TrollCave02` | Outdoor locations that reset too, comma separated. Dungeons always do. |
| `SkipIfPlayerBuilt` | `true` | Leave a place alone while players have a base in it, and look again after another count. |
| `SmallBuildLimit` | `10` (0-500) | Up to this many player-built pieces are not a base. A bed, ward, portal or chest always is. |
| `KeepDroppedItems` | `true` | Loot lying on the ground survives a reset. |
| `Exclude` | `Hildir_crypt, Hildir_cave, Hildir_plainsfortress` | Locations that never reset, comma separated. Wins over `Include`. |
| `VerboseLogging` | `false` | Log every first sight and visit, and for each reset what it kept and its longest steps. |
| `MsPerFrame` | `4` (0.5-30) | Milliseconds of each frame Restless may use. Lower is gentler and slower. |
| `MinSecondsBetweenResets` | `30` (1-3600) | Seconds between two resets while players are online. |
| `Rumours` | `false` | Tell the next players near a refilled place that something is back. |
| `DungeonRumours` | three lines | The lines for places with an inside, separated by `\|`. |
| `OutdoorRumours` | two lines | The lines for outdoor places, separated by `\|`. |

![ᛟ CREDITS · RAVEN IRON](https://img.shields.io/badge/CREDITS-RAVEN_IRON-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMiAxM0w4IDZMNSAyTDIgNkw4IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiNlMWNiODgiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

Made by **Raven Iron**. Restless uses no assets: what comes back is the game's own, from its original seed. Settings are shared through **ServerSync** by blaxxun.

| Rune | Means | Seals |
|---|---|---|
| ![ᛒ Berkano](https://img.shields.io/badge/-BERKANO-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxVjEzTTMgMUw4IDRMMyA3TDggMTBMMyAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjOGNiN2E0IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | the birch, growth | what comes back |
| ![ᛞ Dagaz](https://img.shields.io/badge/-DAGAZ-8b1e1e?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAyVjEyTDkgMlYxMkwxIDIiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2JmODM4MyIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | dawn, a new day | what is new |
| ![ᚾ Nauthiz](https://img.shields.io/badge/-NAUTHIZ-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTIgNUw4IDkiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q3YmM3OCIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | need, what must be | what to know first |
| ![ᛊ Sowilo](https://img.shields.io/badge/-SOWILO-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNyAxTDIgNkw4IDhMMyAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjOGNiN2E0IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | the sun, victory | the days that pass |
| ![ᛉ Algiz](https://img.shields.io/badge/-ALGIZ-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxM1YxTTUgNkwxIDJNNSA2TDkgMiIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjOGNiN2E0IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | the elk, protection | what stays safe |
| ![ᚠ Fehu](https://img.shields.io/badge/-FEHU-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgNUw4IDFNMyA5TDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjOGNiN2E0IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | cattle, wealth earned | the tools |
| ![ᚨ Ansuz](https://img.shields.io/badge/-ANSUZ-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgMUw4IDVNMyA1TDggOSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjOGNiN2E0IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | Odin's word, a message | the word that spreads |
| ![ᛇ Eihwaz](https://img.shields.io/badge/-EIHWAZ-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTUgMUw4IDRNNSAxM0wyIDEwIiBmaWxsPSJub25lIiBzdHJva2U9IiM4Y2I3YTQiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | the yew, endurance | the steady pace |
| ![ᚷ Gebo](https://img.shields.io/badge/-GEBO-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxTDkgMTNNOSAxTDEgMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzgzOWRiNSIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | the gift, give and take | who runs what |
| ![ᛗ Mannaz](https://img.shields.io/badge/-MANNAZ-2e5e3a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxM1YxTDkgN005IDEzVjFMMSA3IiBmaWxsPSJub25lIiBzdHJva2U9IiM4Y2E2OTIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | humankind, the folk | the other mods |
| ![ᛚ Laguz](https://img.shields.io/badge/-LAGUZ-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZDdiYzc4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | water, the flow | the settings |
| ![ᛟ Othala](https://img.shields.io/badge/-OTHALA-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMiAxM0w4IDZMNSAyTDIgNkw4IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiNlMWNiODgiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | the homestead, heritage | the thanks |

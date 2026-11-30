<!-- README schema v3 -->
# 🪦 Restless

![RESTLESS THE DEAD COME BACK](https://img.shields.io/badge/RESTLESS-THE_DEAD_COME_BACK-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMi41IDFWMTNNMi41IDFMNyA0TDIuNSA3TDcgMTBMMi41IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiM4ZGI4YTUiIHN0cm9rZS13aWR0aD0iMS42IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) ![VERSION 0.2.3](https://img.shields.io/badge/VERSION-0.2.3-8b1e1e?style=for-the-badge&labelColor=1b1b1b) ![INSTALL ON SERVER](https://img.shields.io/badge/INSTALL_ON-SERVER-1f4e79?style=for-the-badge&labelColor=1b1b1b)

| ⏳ **30 days** | 🗺️ **Same layout** | 🛡️ **Builds untouched** | 🖥️ **Server side** |
|---|---|---|---|
| then it all comes back | the world's own seed | and never while you're inside | players need nothing |

*The crypt was empty when Sigrun left it: every urn smashed, every draugr cut down, the last chest scraped clean. A month later she walked past the door and heard something shuffling in the dark.*

### Dungeons that fill up again.

On a long-running server every crypt, cave and camp near home gets cleared once and stays empty for good. Restless brings them back. After a set number of in-game days, a cleared location returns to exactly how the world first made it: the same rooms, full chests, and monsters back at their posts.

It happens quietly, the next time someone comes near, and never while anyone is standing in it. Nothing a player built is ever touched.

![NEW IN 0.2.3 SPAWN GUARD](https://img.shields.io/badge/NEW_IN_0.2.3-SPAWN_GUARD-8b1e1e?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMS41IDFWMTNNOC41IDFWMTNNMS41IDFMOC41IDEzTTguNSAxTDEuNSAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjYmY4MzgzIiBzdHJva2Utd2lkdGg9IjEuNiIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

> **🛡️ Spawn guard.** A reset leaves other places' spawners alone: a runestone's boar spawn points, a greydwarf nest beside a troll cave or a fuling village. It also leaves any creature tied to a spawner that stays. Before, a nest inside a reset's footprint was deleted for good. Dungeon interiors reset exactly as before.
>
> **From 0.2.2:** works on Valheim 1.0.30 (0.2.1 stopped resetting anything there), and leaves OreMines' mines to OreMines, which resets them itself.
>
> **From 0.2.1:** troll caves reset properly, with no more trolls, chests and mushrooms piling up.
>
> **From 0.2.0:** admin commands from chat with no mod installed (`/kick restless-reset`), the config reloads by itself when you save it, and the Queen's lair resets by default.

![BEFORE YOU INSTALL READ THIS](https://img.shields.io/badge/BEFORE_YOU_INSTALL-READ_THIS-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNNSAxVjEzTTIgNUw4IDkiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q4YmM3OSIgc3Ryb2tlLXdpZHRoPSIxLjYiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

| | |
|---|---|
| **Who needs it** | **The server.** Players don't need it, and admins don't either: every command works from chat. |
| **A cleared place comes back** | That's the point, but say so to your players: a crypt they emptied will be full again one day, monsters included. |
| **Loot left inside** | Items lying on the ground are kept, but a chest's contents are replaced with fresh loot. Don't store things in a dungeon's chests. |
| **Needs** | BepInEx only. No Jotunn, no asset bundles. |

![I WHAT COMES BACK](https://img.shields.io/badge/I-WHAT_COMES_BACK-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMi41IDFWMTNNMi41IDFMNyA0TDIuNSA3TDcgMTBMMi41IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiM4ZGI4YTUiIHN0cm9rZS13aWR0aD0iMS42IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

- **Every dungeon**: any location with an interior the game builds for it. On a vanilla world that's burial chambers, sunken crypts, frost caves, infested mines and the Queen's lair (its door seals again and the Queen comes back).
- **Outdoor locations you name**, in `Include`. By default: `GoblinCamp2`, `CharredFortress`, `TrollCave02` (fuling villages, charred fortresses and troll caves).
- **Never**: `Hildir_crypt`, `Hildir_cave`, `Hildir_plainsfortress` (Hildir's quest dungeons), and anything else you add to `Exclude`.

A reset removes what the location put there: the rooms and everything in them, the huts and walls, chests, spawners, any structure inside it that no player built, and the monsters standing in it. Then the game's own spawn code rebuilds it from the world's original seed, with the ground loaded so every hut lands where it first stood. The rooms come back room for room.

![II WHEN IT HAPPENS](https://img.shields.io/badge/II-WHEN_IT_HAPPENS-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNNyAxTDIuNSA2TDcuNSA4TDMgMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzhkYjhhNSIgc3Ryb2tlLXdpZHRoPSIxLjYiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

1. **The first time a player comes near** (within `TriggerDistance`, 300 m), Restless notes the location, and its `ResetAfterDays` count starts. A place that was looted before you installed the mod waits a full count too.
2. **Once it's due**, the next player to come within 300 m sets it off.
3. **Never with anyone close**: the reset waits while any player is inside the location, in its dungeon, or within `SafeDistance` (100 m) of its edge.

The days are in-game days, and the world clock stops while the server is empty, so 30 days means 30 days somebody was playing. At most one location resets every five seconds.

![III WHAT STAYS SAFE](https://img.shields.io/badge/III-WHAT_STAYS_SAFE-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNNSAxVjEzTTUgNkwxLjUgMS41TTUgNkw4LjUgMS41IiBmaWxsPSJub25lIiBzdHJva2U9IiM4ZGI4YTUiIHN0cm9rZS13aWR0aD0iMS42IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

- **Anything a player built or owns**: pieces, portals, carts, boats. And while `SkipIfPlayerBuilt` is on, a location with player building inside is left alone entirely, and checked again after another count.
- **Players, tombstones and tamed animals.**
- **Terrain edits**, and the trees and rocks around a location.
- **Loot on the ground**, while `KeepDroppedItems` is on. An item of a kind the location itself places, like a fuling camp's barley, counts as the location's and is replaced.
- **Objects from mods the server doesn't know.**

![THE TOOLBOX ADMIN COMMANDS](https://img.shields.io/badge/THE_TOOLBOX-ADMIN_COMMANDS-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMyAxVjEzTTMgNkw4IDJNMyA5LjVMOCA1LjUiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzhkYjhhNSIgc3Ryb2tlLXdpZHRoPSIxLjYiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

Open the console with **F5**. Every command checks the server's admin list.

| Command | What it does |
|---|---|
| `restless` | The location you're at: whether it resets (and why not, if it doesn't), and how long until it's due. |
| `restless 200` | The same for every location within 200 m. |
| `restless reset` | Resets the nearest location that can reset, right now. Stand just outside it: nobody can be inside. |
| `restless reset 200` | Resets every one within 200 m (up to 5000 m), one every half second, and sends you a summary. Any with a player inside are skipped. |
| `restless reload` | Re-reads the server's config right away and says what changed. You rarely need it: the server notices a saved config file within 3 seconds, no restart needed. |

**No mod on your game? Use chat.** The same commands work from the chat box with nothing installed, through the game's own `kick` command, which is the only admin command that carries a word to the server. Join the words with `-`:

| In chat | Same as |
|---|---|
| `/kick restless` | `restless` |
| `/kick restless-200` | `restless 200` |
| `/kick restless-reset` | `restless reset` |
| `/kick restless-reset-200` | `restless reset 200` |
| `/kick restless-reload` | `restless reload` |

The answer appears top left, and in full in the F5 console. Nobody gets kicked: a word starting with `restless-` never reaches the game's kick.

<details>
<summary>How to tell what a location is called</summary>

Stand at it and type `restless`. The first word of the answer is the name `Include` and `Exclude` want, for example `GoblinCamp2` or `Crypt3`. The server's log also lists each kind of location the first time a player comes near one, and says whether it resets.

</details>

![MULTIPLAYER WHO RUNS WHAT](https://img.shields.io/badge/MULTIPLAYER-WHO_RUNS_WHAT-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMS41IDEuNUw4LjUgMTIuNU04LjUgMS41TDEuNSAxMi41IiBmaWxsPSJub25lIiBzdHJva2U9IiM4NDllYjUiIHN0cm9rZS13aWR0aD0iMS42IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

| 🖥️ Server | 👑 Admins | 🧍 Players |
|---|---|---|
| Does all the work: watches who is near what, and resets. | Install it to use `restless` in F5, or use `/kick restless` in chat with nothing installed. | Need nothing. They just find the places full again. |

There's no version check: a player with or without the mod can join. An admin who installs it should run the same version as the server for `restless` in F5 to answer; the chat commands need nothing installed.

![COMPATIBILITY LIVING TOGETHER](https://img.shields.io/badge/COMPATIBILITY-LIVING_TOGETHER-2e5e3a?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMS41IDFWMTNNOC41IDFWMTNNMS41IDFMOC41IDdNOC41IDFMMS41IDciIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzhjYTY5MyIgc3Ryb2tlLXdpZHRoPSIxLjYiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

| | |
|---|---|
| **Other location reset mods** | Don't run two. Each would reset on its own schedule. |
| **OreMines (blacks7ar)** | Works alongside. Its mines reset themselves, so Restless leaves every `BOM_…Mine` location to it. To have Restless reset one instead, put its name in `Include`. |
| **Mods that add locations** | Their dungeons reset if the game builds their interiors the way it builds its own. For anything else, add its name to `Include`. Objects from a mod the server doesn't have are never removed. |
| **Mods that add items or creatures** | Fine. Restless only removes what the location placed, the creatures standing in it, and the ones its spawners made. |

![SETTINGS ALL ON THE SERVER](https://img.shields.io/badge/SETTINGS-ALL_ON_THE_SERVER-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMyAxVjEzTTMgMUw4IDUiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q4YmM3OSIgc3Ryb2tlLXdpZHRoPSIxLjYiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

Every setting is read on the server, in `BepInEx\config\com.raveniron.restless.cfg`. No restart needed: save the file and the server picks up the change within 3 seconds, and its log names each setting that changed.

| 🔒 Setting | Default | What it does |
|---|---|---|
| `Enabled` | `true` | Master switch. |
| `ResetAfterDays` | `30` (0.1-1000) | In-game days between resets. The world clock stops while the server is empty, so this counts days someone was online. |
| `TriggerDistance` | `300` (50-1000) | A due location resets when a player comes this close (metres). |
| `SafeDistance` | `100` (0-500) | The reset waits while any player is this close to the location's edge, or inside its dungeon (metres). |
| `SkipIfPlayerBuilt` | `true` | Leave a location alone when players have built inside it, and look again after another `ResetAfterDays`. |
| `KeepDroppedItems` | `true` | Loot lying on the ground survives a reset. |
| `Include` | `GoblinCamp2, CharredFortress, TrollCave02` | Outdoor locations that reset too, comma separated. Dungeons always do. |
| `Exclude` | `Hildir_crypt, Hildir_cave, Hildir_plainsfortress` | Locations that never reset, comma separated. Wins over `Include`. |
| `VerboseLogging` | `false` | Log each first sighting, each reset that had to wait, and what each reset kept. |

![CREDITS RAVEN IRON](https://img.shields.io/badge/CREDITS-RAVEN_IRON-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNNSAxTDguNSA1TDEuNSAxM001IDFMMS41IDVMOC41IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiNlMWNjODgiIHN0cm9rZS13aWR0aD0iMS42IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

Made by **Raven Iron**. Restless uses no assets: every reset is the game's own spawn code, given back its original seed.

<details>
<summary>ᛟ The runes on this page</summary>

| Rune | Meaning | Seals |
|---|---|---|
| ![Berkano](https://img.shields.io/badge/_-Berkano-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMi41IDFWMTNNMi41IDFMNyA0TDIuNSA3TDcgMTBMMi41IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiM4ZGI4YTUiIHN0cm9rZS13aWR0aD0iMS42IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | ᛒ Berkano: birth | RESTLESS THE DEAD COME BACK, I WHAT COMES BACK |
| ![Dagaz](https://img.shields.io/badge/_-Dagaz-8b1e1e?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMS41IDFWMTNNOC41IDFWMTNNMS41IDFMOC41IDEzTTguNSAxTDEuNSAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjYmY4MzgzIiBzdHJva2Utd2lkdGg9IjEuNiIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | ᛞ Dagaz: dawn, a new day | NEW IN 0.2.3 SPAWN GUARD |
| ![Nauthiz](https://img.shields.io/badge/_-Nauthiz-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNNSAxVjEzTTIgNUw4IDkiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q4YmM3OSIgc3Ryb2tlLXdpZHRoPSIxLjYiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | ᚾ Nauthiz: need | BEFORE YOU INSTALL READ THIS |
| ![Sowilo](https://img.shields.io/badge/_-Sowilo-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNNyAxTDIuNSA2TDcuNSA4TDMgMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzhkYjhhNSIgc3Ryb2tlLXdpZHRoPSIxLjYiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | ᛊ Sowilo: the sun | II WHEN IT HAPPENS |
| ![Algiz](https://img.shields.io/badge/_-Algiz-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNNSAxVjEzTTUgNkwxLjUgMS41TTUgNkw4LjUgMS41IiBmaWxsPSJub25lIiBzdHJva2U9IiM4ZGI4YTUiIHN0cm9rZS13aWR0aD0iMS42IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | ᛉ Algiz: protection | III WHAT STAYS SAFE |
| ![Fehu](https://img.shields.io/badge/_-Fehu-2f7d5b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMyAxVjEzTTMgNkw4IDJNMyA5LjVMOCA1LjUiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzhkYjhhNSIgc3Ryb2tlLXdpZHRoPSIxLjYiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | ᚠ Fehu: wealth earned | THE TOOLBOX ADMIN COMMANDS |
| ![Gebo](https://img.shields.io/badge/_-Gebo-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMS41IDEuNUw4LjUgMTIuNU04LjUgMS41TDEuNSAxMi41IiBmaWxsPSJub25lIiBzdHJva2U9IiM4NDllYjUiIHN0cm9rZS13aWR0aD0iMS42IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | ᚷ Gebo: a gift, give and take | MULTIPLAYER WHO RUNS WHAT |
| ![Mannaz](https://img.shields.io/badge/_-Mannaz-2e5e3a?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMS41IDFWMTNNOC41IDFWMTNNMS41IDFMOC41IDdNOC41IDFMMS41IDciIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzhjYTY5MyIgc3Ryb2tlLXdpZHRoPSIxLjYiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | ᛗ Mannaz: the folk | COMPATIBILITY LIVING TOGETHER |
| ![Laguz](https://img.shields.io/badge/_-Laguz-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNMyAxVjEzTTMgMUw4IDUiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q4YmM3OSIgc3Ryb2tlLXdpZHRoPSIxLjYiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | ᛚ Laguz: water, the flow | SETTINGS ALL ON THE SERVER |
| ![Othala](https://img.shields.io/badge/_-Othala-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAxMCAxNCIgd2lkdGg9IjEwIiBoZWlnaHQ9IjE0Ij48cGF0aCBkPSJNNSAxTDguNSA1TDEuNSAxM001IDFMMS41IDVMOC41IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiNlMWNjODgiIHN0cm9rZS13aWR0aD0iMS42IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | ᛟ Othala: the homestead, heritage | CREDITS RAVEN IRON |

</details>

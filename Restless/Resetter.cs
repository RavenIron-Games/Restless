using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RavenIron.Restless
{
    /// <summary>
    /// Wipes one location back to how the world generator first made it, on the server, using vanilla's own spawn
    /// path so the result is the same layout, the same seed and the same dungeon rooms.
    ///
    /// The anchor is the location's LocationProxy ZDO: vanilla stores the location hash and seed on it, and its
    /// position and rotation are the ones the location was placed with. A reset calls ZoneSystem.SpawnLocation in GHOST
    /// mode, exactly as vanilla does when the server generates a zone nobody is standing in: the objects are created as
    /// ZDOs, the GameObjects are thrown away, and each client builds them when it arrives.
    ///
    /// Since 0.3.0 a reset is spread over many frames (see Worker), and rebuilds BEFORE it wipes:
    ///  1. load the prefab and its rooms in the background, and the zone's terrain;
    ///  2. sort what is there into wipe and keep;
    ///  3. rebuild: the layout, then the rooms' contents, room by room (RoomByRoom). The new objects are marked
    ///     "not persistent", so a save made meanwhile holds only the old ones;
    ///  4. in ONE frame: the new objects become persistent and the old ones are destroyed.
    /// Anything going wrong before step 4, or a player coming close, throws the new objects away and leaves the place as it
    /// was. Until 0.2.3 the wipe came first, and a rebuild that threw left nothing behind, not even the proxy.
    ///
    /// Three shapes of location, read from the prefab:
    ///  - INTERIOR dungeon: a DungeonGenerator ~5000 m up (crypts, caves, mines). Everything in the zone-centred
    ///    dungeon box up there belongs to it.
    ///  - GROUND generator: a DungeonGenerator at ground level (the fuling village's DG_GoblinCamp). Its huts are
    ///    rooms, not part of the location prefab, so inside its box everything is wiped except vegetation.
    ///  - PLAIN: no generator. Only prefabs that occur in the location prefab itself are wiped, within its radius.
    /// Above ground the creatures standing in it go too.
    ///
    /// Never deleted: players, tombstones, anything with a creator (player pieces, carts, boats), tamed creatures,
    /// terrain edits, the zone's control object, vegetation, objects whose prefab the server cannot resolve, and
    /// (by default) dropped items. Above ground, also never (0.2.3): a spawner that is not the location's own (a
    /// runestone's boar spawn point, a greydwarf nest) and a creature tied to a spawner that stays.
    /// </summary>
    internal static class Resetter
    {
        internal static readonly int ProxyHash = "LocationProxy".GetStableHashCode();
        /// <summary>World time the place's count runs from: its last visit, its last reset, or the first sight of it.</summary>
        internal static readonly int StampHash = "RavenIron.Restless.ResetAt".GetStableHashCode();
        /// <summary>The flags below. Absent on places counted by 0.2.x, which therefore count as visited.</summary>
        internal static readonly int StateHash = "RavenIron.Restless.State".GetStableHashCode();
        private static readonly int PlayerHash = "Player".GetStableHashCode();
        private static readonly int TombstoneHash = "Player_tombstone".GetStableHashCode();
        private static readonly int TerrainHash = "_TerrainCompiler".GetStableHashCode();

        [Flags]
        internal enum State { None = 0, Fresh = 1, Rumour = 2, Protected = 4 }

        /// <summary>Anything this far above the entrance is the dungeon interior (vanilla puts them ~5000 m up).</summary>
        internal const float InteriorAbove = 1000f;

        // ZoneSystem.SpawnLocation is private; a cached delegate, so a changed signature is one clear log line, not a crash.
        private delegate GameObject SpawnLocationFn(ZoneSystem zs, ZoneSystem.ZoneLocation location, int seed, Vector3 pos,
            Quaternion rot, ZoneSystem.SpawnMode mode, List<GameObject> spawnedGhostObjects, bool cheated);
        private static SpawnLocationFn _spawn;
        private static bool _spawnMissingLogged;

        private static readonly HashSet<string> OtherModLogged = new HashSet<string>();
        private static readonly Dictionary<int, PrefabKind> PrefabKinds = new Dictionary<int, PrefabKind>();
        private static readonly List<ZDO> Scratch = new List<ZDO>();
        private static HashSet<int> _vegetation;
        private static int _zoneCtrlHash;

        /// <summary>A reset is under way. There is never more than one.</summary>
        internal static bool Busy { get; private set; }

        internal static void Clear()
        {
            Busy = false;
            _vegetation = null;
            PrefabKinds.Clear();
        }

        internal sealed class Site
        {
            public Kind Kind;
            public ZDO Proxy;
            public Vector2s Zone;
            public string Name => Kind.Name;
            public LocationShape Shape => Kind.Shape;
            public Vector3 Pos => Proxy.GetPosition();
        }

        [Flags]
        private enum PrefabKind { None = 0, Unknown = 1, Character = 2, Item = 4, Piece = 8, Structure = 16, Spawner = 32, BaseMarker = 64, Passing = 128 }

        internal static bool TryResolve()
        {
            if (_spawn != null) return true;
            MethodInfo m = AccessTools.Method(typeof(ZoneSystem), "SpawnLocation", new[]
            {
                typeof(ZoneSystem.ZoneLocation), typeof(int), typeof(Vector3), typeof(Quaternion),
                typeof(ZoneSystem.SpawnMode), typeof(List<GameObject>), typeof(bool)
            });
            if (m == null)
            {
                if (!_spawnMissingLogged)
                {
                    Plugin.Log.LogError("ZoneSystem.SpawnLocation(ZoneLocation, int, Vector3, Quaternion, SpawnMode, List<GameObject>, bool) " +
                                        "was not found: Valheim's API moved. Restless will not reset anything until it resolves.");
                    _spawnMissingLogged = true;
                }
                return false;
            }
            _spawn = AccessTools.MethodDelegate<SpawnLocationFn>(m);
            Plugin.Log.LogInfo("Resolved ZoneSystem.SpawnLocation.");
            return true;
        }

        /// <summary>The placed location in this zone with its proxy, or null when the zone has none or is not generated.</summary>
        internal static Site FindSite(Vector2s zone)
        {
            var zs = ZoneSystem.instance;
            if (zs == null || !zs.m_locationInstances.TryGetValue(zone, out var inst) || !inst.m_placed || inst.m_location == null)
                return null;
            var kind = Shapes.KindOf(inst.m_location);
            Scratch.Clear();
            ZDOMan.instance.FindSectorObjects(zone, new SimulationDistance(0, 0, classic: true), Scratch);
            ZDO best = null;
            long bestStamp = long.MinValue;
            foreach (var zdo in Scratch)
            {
                if (zdo.GetPrefab() != ProxyHash || zdo.GetInt(ZDOVars.s_location) != kind.Hash) continue;
                // Right after a reset the old proxy can still be here for a frame (destroys go out on ZDOMan's next
                // send): the newest stamp is the live one.
                long stamp = zdo.GetLong(StampHash);
                if (best == null || stamp > bestStamp) { best = zdo; bestStamp = stamp; }
            }
            Scratch.Clear();
            return best == null ? null : new Site { Kind = kind, Proxy = best, Zone = zone };
        }

        // ---- what a place remembers, on its own proxy ZDO ------------------------------------------------------------

        internal static long GetStamp(Site site) => site.Proxy.GetLong(StampHash);
        internal static State GetState(Site site) => (State)site.Proxy.GetInt(StateHash);
        internal static bool Has(Site site, State s) => (GetState(site) & s) != 0;

        internal static void SetStamp(ZDO proxy, double now)
        {
            if (!proxy.IsOwner()) proxy.SetOwner(ZDOMan.GetSessionID());
            proxy.Set(StampHash, Rules.Stamp(now));
        }

        internal static void SetState(ZDO proxy, State state)
        {
            if ((State)proxy.GetInt(StateHash) == state) return;
            if (!proxy.IsOwner()) proxy.SetOwner(ZDOMan.GetSessionID());
            proxy.Set(StateHash, (int)state);
        }

        /// <summary>
        /// Does Restless reset this kind of location? Interior dungeons always (unless excluded); anything else only when it
        /// is on the Include list. Null while it is not known yet: the kind is then read in the background and the caller
        /// asks again later. <paramref name="why"/> says which rule decided, for the status command.
        /// </summary>
        internal static bool? Eligible(Kind kind, out string why)
        {
            string name = kind.Name;

            // The rules that need no look at the prefab come first, so an excluded place is never even loaded.
            if (Rules.ResetByAnotherMod(name) is string owner && !Plugin.IsIncluded(name))
            {
                why = $"{owner} resets it itself (put it on Include to have Restless do it instead)";
                if (OtherModLogged.Add(name)) Plugin.Log.LogInfo($"{name}: does not reset ({why}).");
                return false;
            }
            if (Plugin.IsExcluded(name)) { why = "it is on the Exclude list"; return false; }

            if (kind.Shape == null)
            {
                why = "it has not been read yet";
                Shapes.Want(kind);
                return null;
            }

            bool result;
            if (kind.Shape.Shape == Shape.Interior) { why = "it is a dungeon"; result = true; }
            else if (Plugin.IsIncluded(name)) { why = "it is on the Include list"; result = true; }
            else { why = "it has no dungeon and is not on the Include list"; result = false; }

            // Logged once per kind of location: what it is, and whether it resets here. (The lists are read live, so an
            // Include or Exclude edit later can change the answer; `restless` says the current one.)
            if (!kind.Logged)
            {
                kind.Logged = true;
                Plugin.Log.LogInfo($"{name}: {Describe(kind.Shape.Shape)}, {(result ? "resets" : "does not reset")} ({why}).");
            }
            return result;
        }

        private static string Describe(Shape s) => s == Shape.Interior ? "dungeon"
            : s == Shape.GroundGenerator ? "outdoor, generated" : "outdoor";

        internal static string PrefabName(int hash)
        {
            var go = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(hash) : null;
            return go != null ? go.name : hash.ToString();
        }

        /// <summary>Verbose: the footprint and the location's own prefabs, for the reset log.</summary>
        internal static string FootprintText(Site site)
        {
            var shape = site.Shape;
            if (shape == null) return "no shape";
            return $"radius {Radius(site):0} m (exterior {site.Kind.Location.m_exteriorRadius:0}, reach {shape.Reach:0}, high reach {shape.HighReach:0}), " +
                   $"{shape.Shape}, {shape.Prefabs.Count} own prefab(s): {string.Join(", ", shape.Prefabs.Take(30).Select(PrefabName).ToArray())}";
        }

        // ---- the footprint -------------------------------------------------------------------------------------------

        /// <summary>
        /// A site's footprint worked out once, so asking about hundreds of objects does no lookups. (Until 0.2.3 every
        /// object asked for the location's name again, by reflection.)
        /// </summary>
        internal readonly struct Footprint
        {
            private readonly Vector3 _c, _zone;
            private readonly LocationShape _shape;
            private readonly float _radius;

            public Footprint(Site site)
            {
                _c = site.Pos;
                _zone = ZoneSystem.GetZonePos(site.Zone);
                _shape = site.Shape;
                _radius = Radius(site);
            }

            /// <summary>Is this world point inside the location: its circle, its ground generator's box, or its dungeon?</summary>
            public bool Contains(Vector3 p, float margin)
            {
                if (IsInterior(p))
                {
                    if (_shape == null) return false;
                    if (_shape.Shape == Shape.Interior) return InBox(p, margin);
                    if (_shape.HighReach < 0f) return false;
                    // Held inside the location's own zone, like InBox, so it never reaches a neighbour's interior.
                    float half = ZoneSystem.c_ZoneSize * 0.5f + margin;
                    if (Mathf.Abs(p.x - _zone.x) > half || Mathf.Abs(p.z - _zone.z) > half) return false;
                    float hx = p.x - _c.x, hz = p.z - _c.z, hr = _shape.HighReach + margin;
                    return hx * hx + hz * hz <= hr * hr;
                }
                float dx = p.x - _c.x, dz = p.z - _c.z;
                float r = _radius + margin;
                if (dx * dx + dz * dz <= r * r) return true;
                return InGeneratorBox(p, margin);
            }

            public bool IsInterior(Vector3 p) => p.y > _c.y + InteriorAbove;

            public bool InGeneratorBox(Vector3 p, float margin) =>
                _shape != null && _shape.Shape == Shape.GroundGenerator && InBox(p, margin);

            /// <summary>
            /// The generator's box, centred on the zone as DungeonGenerator.Generate centres it, and held inside this zone
            /// (plus the margin) so a big box can never reach a neighbour's location.
            /// </summary>
            private bool InBox(Vector3 p, float margin)
            {
                float hx = Mathf.Min(_shape.DungeonSize.x * 0.5f, ZoneSystem.c_ZoneSize * 0.5f) + margin;
                float hz = Mathf.Min(_shape.DungeonSize.z * 0.5f, ZoneSystem.c_ZoneSize * 0.5f) + margin;
                return Mathf.Abs(p.x - _zone.x) <= hx && Mathf.Abs(p.z - _zone.z) <= hz;
            }

            /// <summary>Above-ground distance ignores height, so a player down a slope or up in the dungeon counts by map position.</summary>
            public bool Near(Vector3 p, float margin) => Contains(new Vector3(p.x, _c.y, p.z), margin);

            /// <summary>
            /// Has a player standing here been IN the place, so that it needs refilling? A place with an inside counts only
            /// from the inside: walking past a crypt's door takes nothing out of it. An outdoor one counts from its edge.
            /// </summary>
            public bool Visits(Vector3 p) => _shape != null && (_shape.HasInside ? IsInterior(p) && Contains(p, 2f) : Contains(p, 5f));
        }

        /// <summary>Horizontal radius of the location's above-ground footprint.</summary>
        internal static float Radius(Site site) =>
            Mathf.Max(Mathf.Max(site.Kind.Location.m_exteriorRadius, site.Shape != null ? site.Shape.Reach : 0f), 8f) + 1f;

        // ---- looking a place over ------------------------------------------------------------------------------------

        /// <summary>What is in a place: what a reset would take, what it would leave, and what players put there.</summary>
        internal sealed class Survey
        {
            public readonly List<KeyValuePair<ZDOID, ZDO>> Wipe = new List<KeyValuePair<ZDOID, ZDO>>();
            public readonly Dictionary<int, int> KeptByPrefab = new Dictionary<int, int>();
            /// <summary>In Wipe, but of a prefab that also grows wild: only the rebuild can tell whose it is (KeepWild).</summary>
            public readonly HashSet<ZDOID> MaybeWild = new HashSet<ZDOID>();
            public readonly List<string> Outside = new List<string>();
            public int Kept, SparedSpawners, SparedCreatures;
            public int BuiltPieces, BaseMarkers, Gravestones;

            public bool IsBase => Rules.IsBase(BuiltPieces, BaseMarkers, Plugin.SmallBuildLimit.Value);

            public void Keep(int prefab)
            {
                Kept++;
                KeptByPrefab.TryGetValue(prefab, out var n);
                KeptByPrefab[prefab] = n + 1;
            }

            public string KeptSummary(int top) => Summary(KeptByPrefab, top);

            public string WipeSummary(int top)
            {
                var d = new Dictionary<int, int>();
                foreach (var w in Wipe) { int p = w.Value.GetPrefab(); d.TryGetValue(p, out var n); d[p] = n + 1; }
                return Summary(d, top);
            }

            private static string Summary(Dictionary<int, int> d, int top)
            {
                var parts = d.OrderByDescending(x => x.Value).Take(top).Select(x => $"{PrefabName(x.Key)} x{x.Value}").ToArray();
                return parts.Length == 0 ? "nothing" : string.Join(", ", parts) + (d.Count > top ? ", ..." : "");
            }
        }

        /// <summary>
        /// Sorts everything in the 3x3 zones around a place into wipe / keep. Changes nothing. The site's kind must have
        /// been read, and a ground camp's rooms too, or its barley is taken for wild barley.
        /// </summary>
        internal static IEnumerator LookOver(Site site, Survey r)
        {
            var shape = site.Shape;
            var foot = new Footprint(site);
            var vegetation = Vegetation();
            Vector3 pos = site.Pos;
            float outside = Radius(site) + 40f;
            bool verbose = Plugin.VerboseLogging.Value, keepItems = Plugin.KeepDroppedItems.Value;

            // Objects are held with their id: a ZDO destroyed while this is spread over frames goes back to the game's pool
            // and can come out again as something else entirely.
            var found = new List<ZDO>();
            ZDOMan.instance.FindSectorObjects(site.Zone, new SimulationDistance(1, 0, classic: true), found);
            var all = new List<KeyValuePair<ZDOID, ZDO>>(found.Count);
            foreach (var zdo in found) all.Add(new KeyValuePair<ZDOID, ZDO>(zdo.m_uid, zdo));
            yield return null;

            int looked = 0;
            foreach (var item in all)
            {
                if (++looked % 20 == 0) yield return null;
                if (!Alive(item)) continue;
                var zdo = item.Value;
                if (zdo == site.Proxy) { r.Wipe.Add(item); continue; }
                Vector3 p = zdo.GetPosition();
                if (!foot.Contains(p, 0f))
                {
                    // Diagnostics: what lies just outside the footprint, so a too-small footprint shows up in one run.
                    if (verbose && r.Outside.Count < 40)
                    {
                        float flat = new Vector2(p.x - pos.x, p.z - pos.z).magnitude;
                        if (flat < outside) r.Outside.Add($"{PrefabName(zdo.GetPrefab())} {flat:0}m dy{p.y - pos.y:0}");
                    }
                    continue;
                }
                bool interior = foot.IsInterior(p);
                int prefab = zdo.GetPrefab();
                if (GoesByItself(prefab)) continue;
                if (prefab == TombstoneHash) r.Gravestones++;

                // A prefab the location (or one of its rooms) places is its own, even when the same prefab also grows
                // wild or can be dropped: a fuling camp's barley is barley. Sparing those let every reset leave the old
                // copies behind (in testing, a camp's kept count went 20, 44, 65 over three resets).
                bool own = shape.Prefabs.Contains(prefab);

                // Nothing grows wild 5000 m up: in a dungeon a "wild" prefab is the dungeon's too. Until 0.2.3 a frost cave's
                // bones, which also lie about in the open, were spared there and doubled by every reset.
                bool wild = vegetation.Contains(prefab) && !(interior && shape.Shape == Shape.Interior);

                if (prefab == ProxyHash || prefab == PlayerHash || prefab == TombstoneHash || prefab == TerrainHash
                    || prefab == _zoneCtrlHash || (!own && wild)) { r.Keep(prefab); continue; }
                var kind = KindOf(prefab);
                if ((kind & PrefabKind.Unknown) != 0) { r.Keep(prefab); continue; }
                if (zdo.GetLong(ZDOVars.s_creator) != 0)
                {
                    if ((kind & PrefabKind.Piece) != 0) r.BuiltPieces++;
                    if ((kind & PrefabKind.BaseMarker) != 0) r.BaseMarkers++;
                    r.Keep(prefab);
                    continue;
                }
                if (zdo.GetBool(ZDOVars.s_tamed)) { r.Keep(prefab); continue; }
                if (!own && (kind & PrefabKind.Item) != 0 && keepItems) { r.Keep(prefab); continue; }

                // Spawn guard (0.2.3). Above ground a location sits among other places' spawners: a runestone's boar spawn
                // points, a greydwarf nest. The rules below would wipe a nest (it can be broken, and nobody built it) and
                // nothing would bring it back, since the rebuild only places this location's own. A spawner this location
                // does not place is never its to take. Its own spawners (and a camp's rooms' spawners) are in `own` and
                // still rebuild. A dungeon interior is all the dungeon's, so it is left out of this.
                if (!interior && !own && (kind & PrefabKind.Spawner) != 0) { r.Keep(prefab); r.SparedSpawners++; continue; }

                // Inside a dungeon, or a ground generator's box, everything not protected above belongs to it. Elsewhere:
                // what the location places, the creatures standing in it, and any structure nobody built. A structure
                // (a piece, or anything that can be broken) with no creator inside a location is the location's, even
                // when its prefab is not in the location's own list: the charred fortress gains a ballista
                // (piece_Charred_Balista) per rebuild from something other than its own children, and its broken walls
                // leave `_frac` rubble. Player pieces carry a creator and natural rocks are vegetation, both handled above.
                // High up, a location with no generator (a troll cave) owns only its own prefabs. Its interior can sit
                // beside a neighbouring dungeon's, and wiping everything there took a burial chamber's door and skeleton
                // spawner in testing. Its creatures go too, linked to a spawner or not (an unlinked troll was kept in
                // testing); Contains holds this area inside the location's own zone, so a neighbour's are never in it.
                if (interior && shape.Shape != Shape.Interior)
                {
                    if (own || (kind & PrefabKind.Character) != 0) r.Wipe.Add(item); else r.Keep(prefab);
                    continue;
                }
                if (own && wild) r.MaybeWild.Add(item.Key);
                bool generated = interior || foot.InGeneratorBox(p, 0f);
                bool structure = (kind & PrefabKind.Structure) != 0;
                if (generated || own || structure || (kind & PrefabKind.Character) != 0) r.Wipe.Add(item);
                else r.Keep(prefab);
            }

            // Spawn guard (0.2.3): a creature tied to a spawner that stays is that spawner's, wherever it stands. A
            // runestone's boar that wandered into a troll cave's footprint was deleted, and its spawn point, seeing its
            // creature gone, made another. Every creature spawner in the 3x3 zones that is not being wiped keeps its own.
            var wiping = new HashSet<ZDOID>();
            foreach (var w in r.Wipe) wiping.Add(w.Key);
            var guarded = new HashSet<ZDOID>();
            foreach (var item in all)
            {
                if (++looked % 20 == 0) yield return null;
                if (!Alive(item) || wiping.Contains(item.Key) || (KindOf(item.Value.GetPrefab()) & PrefabKind.Spawner) == 0) continue;
                ZDOID mine = item.Value.GetConnectionZDOID(ZDOExtraData.ConnectionType.Spawned);
                if (!mine.IsNone()) guarded.Add(mine);
            }
            if (guarded.Count > 0)
                for (int i = r.Wipe.Count - 1; i >= 0; i--)
                {
                    if (!guarded.Contains(r.Wipe[i].Key) || !Alive(r.Wipe[i])) continue;
                    r.Keep(r.Wipe[i].Value.GetPrefab());
                    r.SparedCreatures++;
                    r.Wipe.RemoveAt(i);
                }

            // The creatures the location's spawners made, wherever they stand now. A troll that followed a player out
            // of its cave is outside the footprint, so the sweep above never sees it; the rebuilt spawner has no link to
            // it and spawns another, so every reset added a troll (seen in testing). Each CreatureSpawner keeps that link
            // on its own ZDO (ConnectionType.Spawned). A tamed or player-made creature is still never touched.
            var seen = new HashSet<ZDOID>();
            foreach (var w in r.Wipe) seen.Add(w.Key);
            int linked = r.Wipe.Count;
            for (int i = 0; i < linked; i++)
            {
                if (++looked % 20 == 0) yield return null;
                if (!Alive(r.Wipe[i])) continue;
                ZDOID spawned = r.Wipe[i].Value.GetConnectionZDOID(ZDOExtraData.ConnectionType.Spawned);
                if (spawned.IsNone() || !seen.Add(spawned)) continue;
                var creature = ZDOMan.instance.GetZDO(spawned);
                if (creature == null) continue;
                int cp = creature.GetPrefab();
                if (cp == PlayerHash || creature.GetBool(ZDOVars.s_tamed) || creature.GetLong(ZDOVars.s_creator) != 0) continue;
                if ((KindOf(cp) & PrefabKind.Character) == 0) continue;
                r.Wipe.Add(new KeyValuePair<ZDOID, ZDO>(spawned, creature));
            }
        }

        /// <summary>
        /// A sound or an effect on a timer (a fire makes one when it is built). Never touched: its game object lives on for a few
        /// seconds, and if its ZDO is destroyed under it, the game hands that ZDO to the next new object, which the timer then removes.
        /// </summary>
        private static bool GoesByItself(int prefab) => (KindOf(prefab) & PrefabKind.Passing) != 0;

        private static bool Alive(KeyValuePair<ZDOID, ZDO> item) => ReferenceEquals(ZDOMan.instance.GetZDO(item.Key), item.Value);

        // ---- the reset -----------------------------------------------------------------------------------------------

        internal enum Outcome { Failed, Done, HeldByBase, HeldByGravestone, HeldByPlayer, Gone }

        internal sealed class Result
        {
            public Outcome Outcome;
            public string Why = "";
            public Site Site;
            public Survey Survey = new Survey();
            public int Spawned;
            public bool Done => Outcome == Outcome.Done;
        }

        /// <summary>
        /// Resets one location, spread over frames. The caller has decided it is time; this decides whether it can.
        /// </summary>
        /// <param name="blocker">Asked again right before the switch: who is in the way now, or null.</param>
        /// <param name="waitForGravestones">False for an admin's own reset: the stone stays either way.</param>
        internal static IEnumerator Reset(Vector2s zone, Func<Site, string> blocker, bool waitForGravestones, Result r)
        {
            while (Busy) yield return Worker.Later(0.05f);
            Busy = true;
            HeldPrefab held = null;
            GameObject terrain = null;
            var ghosts = new List<GameObject>();
            var born = new Newborn();
            try
            {
                r.Why = "it is not there any more";
                r.Outcome = Outcome.Gone;
                var site = r.Site = FindSite(zone);
                if (site == null) yield break;
                r.Outcome = Outcome.Failed;
                r.Why = "ZoneSystem.SpawnLocation is unavailable (see the error above)";
                if (!TryResolve()) yield break;
                Worker.Current.ResetCost();

                Worker.Phase("load");
                r.Why = "its prefab could not be loaded";
                held = new HeldPrefab(site.Kind);
                yield return held.Load(withRooms: true);
                if (!held.Ready) yield break;
                yield return Shapes.ReadFrom(site.Kind, held);
                yield return Shapes.ReadRooms(site.Kind, held);

                Worker.Phase("sort");
                yield return LookOver(site, r.Survey);
                if (r.Survey.IsBase && Plugin.SkipIfPlayerBuilt.Value)
                {
                    r.Outcome = Outcome.HeldByBase;
                    r.Why = "players have a base there (SkipIfPlayerBuilt)";
                    yield break;
                }
                double days = Director.DaysFor(site);
                if (waitForGravestones && r.Survey.Gravestones > 0
                    && Rules.GravestoneHolds(GetStamp(site), Plugin.Now, days, Plugin.DayLength))
                {
                    r.Outcome = Outcome.HeldByGravestone;
                    r.Why = "a player's gravestone is waiting there";
                    yield break;
                }

                // Terrain. When vanilla first generates a zone, the zone's terrain is loaded, and the generator drops every
                // camp room onto it (DungeonGenerator calls ZoneSystem.GetGroundData, a raycast). A dedicated server has no
                // terrain for a zone it is not generating, so the raycast misses, every hut lands at the centre's height,
                // and a slope buries half of them (seen in testing). So the zone's terrain is loaded for the rebuild, the
                // way SpawnZone loads it, and dropped after.
                Worker.Phase("terrain");
                if (!ZoneSystem.instance.IsZoneLoaded(zone))
                {
                    var zonePrefab = ZoneSystem.instance.m_zonePrefab;
                    var hm = zonePrefab != null ? zonePrefab.GetComponentInChildren<Heightmap>() : null;
                    r.Why = "the zone prefab has no Heightmap";
                    if (hm == null) yield break;
                    Vector3 zonePos = ZoneSystem.GetZonePos(zone);
                    // Asks the builder to start on it if it has not; true once it is ready (usually a frame or two later).
                    r.Why = "its terrain could not be built";
                    float giveUp = Time.realtimeSinceStartup + 20f;
                    while (!HeightmapBuilder.instance.IsTerrainReady(zonePos, hm.m_width, hm.m_scale, hm.IsDistantLod, WorldGenerator.instance))
                    {
                        if (Time.realtimeSinceStartup > giveUp) yield break;
                        yield return Worker.NextFrame;
                    }
                    terrain = UnityEngine.Object.Instantiate(zonePrefab, zonePos, Quaternion.identity);
                    // Off, it keeps its shape and still answers, but is not built anew in every frame in which a hut that
                    // levels the ground comes or goes. Where that is needed, it is asked for (RoomByRoom).
                    foreach (var ground in terrain.GetComponentsInChildren<Heightmap>()) ground.enabled = false;
                    yield return Worker.NextFrame;
                }

                Worker.Phase("pieces");
                r.Why = "the rebuild failed, and the place was left as it was";
                if (!Alive(new KeyValuePair<ZDOID, ZDO>(site.Proxy.m_uid, site.Proxy))) yield break;
                var rooms = new List<RoomByRoom.Room>();
                var dungeons = new List<RoomByRoom.Dungeon>();
                bool split = RoomByRoom.Splittable();
                if (split && InPieces.Allowed())
                {
                    var pieces = new InPieces(site.Kind.Location, site.Proxy.GetInt(ZDOVars.s_seed), site.Pos, site.Proxy.GetRotation());
                    while (!pieces.Done)
                    {
                        Worker.Phase("pieces");
                        dungeons.Clear();
                        var watch = System.Diagnostics.Stopwatch.StartNew();
                        Spawn(ghosts, born, rooms, dungeons, camps: true, () =>
                            pieces.Step(ghosts, () => dungeons.Count > 0 || watch.Elapsed.TotalMilliseconds > Plugin.MsPerFrame.Value / 2));
                        yield return null;
                        // Right away, before the pieces that come after it: what stands by then is what the game would find.
                        yield return LayOut(site, born, rooms, dungeons);
                    }
                    Spawn(ghosts, born, null, null, false, () => ZoneSystem.instance.CreateLocationProxy(site.Kind.Location,
                        site.Proxy.GetInt(ZDOVars.s_seed), site.Pos, site.Proxy.GetRotation(), ZoneSystem.SpawnMode.Ghost, ghosts));
                    yield return null;
                }
                else
                {
                    Worker.Phase(split ? "pieces in one go" : "rebuild in one go");
                    Spawn(ghosts, born, split ? rooms : null, split ? dungeons : null, false, () =>
                        _spawn(ZoneSystem.instance, site.Kind.Location, site.Proxy.GetInt(ZDOVars.s_seed), site.Pos, site.Proxy.GetRotation(),
                            ZoneSystem.SpawnMode.Ghost, ghosts, false));
                    yield return null;
                    yield return LayOut(site, born, rooms, dungeons);
                }
                foreach (var room in rooms)
                {
                    Worker.Phase("room " + room.Data.RoomInPrefab.name);
                    Fill(site, room, born);
                    yield return null;
                }
                yield return Worker.NextFrame;

                // The switch: all of it in this one step, so no frame and no save ever sees half a place.
                Worker.Phase("switch");
                if (blocker?.Invoke(site) is string who)
                {
                    r.Outcome = Outcome.HeldByPlayer;
                    r.Why = $"{who} came too close";
                    yield break;
                }
                var proxy = born.Proxy();
                r.Why = "the rebuild made no location, and the place was left as it was";
                if (proxy == null) yield break;
                var state = State.Fresh | (GetState(site) & State.Protected) | (Plugin.Rumours.Value ? State.Rumour : 0);
                KeepWild(r.Survey, born);
                r.Spawned = born.Settle();
                SetStamp(proxy, Plugin.Now);
                SetState(proxy, state);
                Remove(r.Survey.Wipe);
                site.Proxy = proxy;
                r.Outcome = Outcome.Done;
                r.Why = "";
                yield return Worker.NextFrame;

                Worker.Phase("tidy");
                for (int i = ghosts.Count - 1; i >= 0; i--)
                {
                    if (ghosts[i] != null) UnityEngine.Object.Destroy(ghosts[i]);
                    ghosts.RemoveAt(i);
                    yield return null;
                }
            }
            finally
            {
                Busy = false;
                born.Discard(); // nothing to do after Settle
                foreach (var go in ghosts) if (go != null) UnityEngine.Object.Destroy(go);
                if (terrain != null) UnityEngine.Object.Destroy(terrain);
                held?.Dispose();
            }
        }

        /// <summary>Destroys a place's old objects. DestroyZDO is a no-op for a ZDO the server does not own.</summary>
        private static void Remove(List<KeyValuePair<ZDOID, ZDO>> wipe)
        {
            long me = ZDOMan.GetSessionID();
            foreach (var item in wipe)
            {
                if (!Alive(item)) continue;
                var zdo = item.Value;
                zdo.SetOwner(me);
                ZDOMan.instance.DestroyZDO(zdo);
                // It is gone from the world on ZDOMan's next send. Not persistent from here on, so a save that lands in
                // between does not keep it beside its replacement.
                ZDOMan.instance.SetDirtySector(zdo);
                zdo.Persistent = false;
            }
        }

        /// <summary>
        /// A rock or a barley plant of a kind the location places AND that grows wild: it is the location's if the rebuild
        /// has just put the same thing in the same spot, and a wild one, which nothing would bring back, if not.
        /// </summary>
        private static void KeepWild(Survey survey, Newborn born)
        {
            if (survey.MaybeWild.Count == 0) return;
            var placed = born.Positions();
            for (int i = survey.Wipe.Count - 1; i >= 0; i--)
            {
                var item = survey.Wipe[i];
                if (!survey.MaybeWild.Contains(item.Key) || !Alive(item)) continue;
                int prefab = item.Value.GetPrefab();
                Vector3 p = item.Value.GetPosition();
                if (placed.TryGetValue(prefab, out var spots)
                    && spots.Exists(q => (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z) < 0.25f && Mathf.Abs(q.y - p.y) < 3f)) continue;
                survey.Keep(prefab);
                survey.Wipe.RemoveAt(i);
            }
        }

        /// <summary>The generators that were put off, laid out over as many frames as it takes.</summary>
        private static IEnumerator LayOut(Site site, Newborn born, List<RoomByRoom.Room> rooms, List<RoomByRoom.Dungeon> dungeons)
        {
            foreach (var dungeon in dungeons)
            {
                bool camp = dungeon.Generator.m_algorithm != DungeonGenerator.Algorithm.Dungeon;
                Worker.Phase(camp ? "layout, camp" : "layout, rooms");
                if (camp) yield return RoomByRoom.LayOutCamp(dungeon, rooms, build => Build(site, born, rooms, build));
                else yield return RoomByRoom.LayOut(dungeon, build => Build(site, born, rooms, build));
                dungeon.Generator.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Vanilla's own rebuild, in ghost mode, or a part of it, except that a generator's rooms come out empty and are
        /// handed back in <paramref name="rooms"/> to be filled one at a time.
        /// </summary>
        private static void Spawn(List<GameObject> ghosts, Newborn born, List<RoomByRoom.Room> rooms, List<RoomByRoom.Dungeon> dungeons,
            bool camps, Action spawn) =>
            AsVanilla(born, () =>
            {
                RoomByRoom.Collect = rooms;
                RoomByRoom.PutOff = dungeons;
                RoomByRoom.PutOffCamps = camps;
                try { spawn(); }
                finally
                {
                    RoomByRoom.Collect = null;
                    RoomByRoom.PutOff = null;
                    RoomByRoom.PutOffCamps = false;
                    // Vanilla destroys its ghosts in the frame that made them, before any of them has had an Update. Here they
                    // are taken away over several frames, so they are put to sleep: awake, crows flew off and fires fed themselves.
                    // A generator that still has its layout to do stays up until that is done.
                    foreach (var go in ghosts)
                        if (go != null && (dungeons == null || !dungeons.Exists(d => d.Generator.gameObject == go))) go.SetActive(false);
                }
            });

        private static void Fill(Site site, RoomByRoom.Room room, Newborn born) => Build(site, born, null, () => RoomByRoom.Fill(room));

        /// <summary>One later step of a rebuild, under the same conditions SpawnLocation sets up for its own.</summary>
        private static void Build(Site site, Newborn born, List<RoomByRoom.Room> collect, Action step) =>
            AsVanilla(born, () =>
            {
                RoomByRoom.Collect = collect;
                WearNTear.m_randomInitialDamage = site.Kind.Location.m_prefab.Asset.GetComponent<Location>().m_applyRandomDamage;
                ZNetView.StartGhostInit();
                try { step(); }
                finally
                {
                    ZNetView.FinishGhostInit();
                    WearNTear.m_randomInitialDamage = false;
                    RoomByRoom.Collect = null;
                }
            });

        /// <summary>Whatever happens in here, the game's random numbers and flags are put back, and every new object is noted.</summary>
        private static void AsVanilla(Newborn born, Action build)
        {
            var random = UnityEngine.Random.state;
            born.Watch();
            bool ok = false;
            try { build(); ok = true; }
            finally
            {
                born.StopWatching();
                UnityEngine.Random.state = random;
                if (!ok)
                {
                    // Left on by an exception inside, these would turn the next thing anybody places into a ghost.
                    ZNetView.FinishGhostInit();
                    WearNTear.m_randomInitialDamage = false;
                }
            }
        }

        /// <summary>
        /// Every ZDO a rebuild creates, whoever creates it (other mods add to dungeons too). Not persistent until Settle,
        /// so the game does not save them; Discard throws them away again.
        /// </summary>
        internal sealed class Newborn
        {
            private static Newborn _watching;
            private readonly List<KeyValuePair<ZDOID, ZDO>> _all = new List<KeyValuePair<ZDOID, ZDO>>();
            private readonly HashSet<ZDOID> _persistent = new HashSet<ZDOID>();
            private int _checked;

            public void Watch() => _watching = this;

            public void StopWatching()
            {
                _watching = null;
                for (; _checked < _all.Count; _checked++)
                {
                    var item = _all[_checked];
                    if (!Alive(item) || !item.Value.Persistent) continue;
                    _persistent.Add(item.Key);
                    item.Value.Persistent = false;
                }
            }

            public Dictionary<int, List<Vector3>> Positions()
            {
                var d = new Dictionary<int, List<Vector3>>();
                foreach (var item in _all)
                {
                    if (!Alive(item)) continue;
                    int prefab = item.Value.GetPrefab();
                    if (!d.TryGetValue(prefab, out var spots)) d[prefab] = spots = new List<Vector3>();
                    spots.Add(item.Value.GetPosition());
                }
                return d;
            }

            public ZDO Proxy()
            {
                foreach (var item in _all) if (Alive(item) && item.Value.GetPrefab() == ProxyHash) return item.Value;
                return null;
            }

            /// <summary>They are the place now. Returns how many there are.</summary>
            public int Settle()
            {
                int n = 0;
                foreach (var item in _all)
                {
                    if (!Alive(item)) continue;
                    n++;
                    if (!_persistent.Contains(item.Key)) continue;
                    item.Value.Persistent = true;
                    item.Value.IncreaseDataRevision(); // anyone who already has it hears that it stays
                    ZDOMan.instance.SetDirtySector(item.Value);
                }
                _all.Clear();
                return n;
            }

            public void Discard()
            {
                if (_watching == this) StopWatching();
                if (ZDOMan.instance != null)
                    foreach (var item in _all)
                        if (Alive(item) && !GoesByItself(item.Value.GetPrefab())) { item.Value.SetOwner(ZDOMan.GetSessionID()); ZDOMan.instance.DestroyZDO(item.Value); }
                _all.Clear();
            }

            [HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.CreateNewZDO), typeof(Vector3), typeof(int))]
            private static class Patch_CreateNewZDO
            {
                private static void Postfix(ZDO __result)
                {
                    if (_watching != null && __result != null) _watching._all.Add(new KeyValuePair<ZDOID, ZDO>(__result.m_uid, __result));
                }
            }
        }

        /// <summary>Every prefab the zone generator scatters (trees, rocks, ore, pickable flint...): never a location's.</summary>
        private static HashSet<int> Vegetation()
        {
            if (_vegetation != null) return _vegetation;
            var set = new HashSet<int>();
            var zs = ZoneSystem.instance;
            foreach (var veg in zs.m_vegetation)
                if (veg != null && veg.m_prefab != null) set.Add(Utils.GetPrefabName(veg.m_prefab).GetStableHashCode());
            if (zs.m_zoneCtrlPrefab != null) _zoneCtrlHash = Utils.GetPrefabName(zs.m_zoneCtrlPrefab).GetStableHashCode();
            if (set.Count > 0) _vegetation = set; // empty means ZoneSystem is not set up yet: read again next time
            return set;
        }

        private static PrefabKind KindOf(int prefab)
        {
            if (PrefabKinds.TryGetValue(prefab, out var k)) return k;
            GameObject go = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
            if (go == null) k = PrefabKind.Unknown;
            else
            {
                k = PrefabKind.None;
                if (go.GetComponent<Character>() != null) k |= PrefabKind.Character;
                if (go.GetComponent<ItemDrop>() != null) k |= PrefabKind.Item;
                if (go.GetComponent<TimedDestruction>() != null && go.GetComponent<ZNetView>() is ZNetView view && !view.m_persistent) k |= PrefabKind.Passing;
                if (go.GetComponent<Piece>() != null) k |= PrefabKind.Piece;
                if (go.GetComponentInChildren<CreatureSpawner>(true) != null || go.GetComponentInChildren<SpawnArea>(true) != null)
                    k |= PrefabKind.Spawner;
                if ((k & PrefabKind.Piece) != 0 || go.GetComponent<WearNTear>() != null || go.GetComponent<Destructible>() != null)
                    k |= PrefabKind.Structure;
                // What makes a few player pieces somebody's base. A cart's or a boat's own hold does not: it is only parked.
                if ((k & PrefabKind.Piece) != 0 && go.GetComponent<Vagon>() == null && go.GetComponent<Ship>() == null
                    && (go.GetComponentInChildren<Bed>(true) != null || go.GetComponentInChildren<PrivateArea>(true) != null
                        || go.GetComponentInChildren<TeleportWorld>(true) != null || go.GetComponentInChildren<Container>(true) != null))
                    k |= PrefabKind.BaseMarker;
            }
            PrefabKinds[prefab] = k;
            return k;
        }
    }
}

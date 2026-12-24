using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RavenIron.Restless
{
    /// <summary>
    /// Decides when a place resets.
    ///
    /// Each place counts from its LAST VISIT (Resetter.StampHash); one nobody has been in since it was last fresh
    /// (State.Fresh) never comes due. Places counted by 0.2.x carry no state and count as visited once.
    ///
    /// Two rounds, both run by the Worker a little per frame:
    ///  - the NEAR round, every five seconds: who is where. Notes visits, starts the count of places seen for the first
    ///    time, tells rumours, and resets a due place a player is walking up to, as the last resort;
    ///  - the QUIET round, all the time: walks every place in the world that is counting, and resets the due ones nobody
    ///    is near. On an empty server that is all of them, one after another.
    /// </summary>
    internal static class Director
    {
        private const float NearSeconds = 5f;
        private const float QuietPause = 30f;       // between two walks round the world
        private const float EmptyServerGap = 2f;    // between two resets with nobody online
        private const double VisitGrain = 60;       // world seconds; a visit is not written more often than this
        private const float HeldBack = 300f;        // look again at a held-back place after this long

        private static float _nextNear, _nextQuiet, _nextReset;
        private static bool _nearRunning, _quietRunning, _readAheadQueued;
        private static readonly Dictionary<Vector2s, float> _cooldown = new Dictionary<Vector2s, float>();
        private static readonly HashSet<Vector2s> _saidWaiting = new HashSet<Vector2s>();

        internal static void Clear()
        {
            _nextNear = _nextQuiet = _nextReset = 0f;
            _nearRunning = _quietRunning = _readAheadQueued = false;
            _cooldown.Clear();
            _saidWaiting.Clear();
        }

        internal static bool Ready => ZNet.instance != null && ZNet.instance.IsServer() && ZoneSystem.instance != null
            && ZDOMan.instance != null && EnvMan.instance != null && ZNetScene.instance != null
            && ZoneSystem.instance.LocationsGenerated;

        internal static void Tick()
        {
            if (!Plugin.Enabled.Value || !Ready) return;
            if (!_nearRunning && Time.time >= _nextNear)
            {
                _nextNear = Time.time + NearSeconds;
                if (ZNet.instance.GetAllCharacterZDOS().Count > 0)
                {
                    _nearRunning = true;
                    Worker.Run("Looking around the players", NearRound());
                }
            }
            if (!_quietRunning && Time.time >= _nextQuiet)
            {
                _quietRunning = true;
                Worker.Run("Looking round the world", QuietRound());
            }
            if (!_readAheadQueued && ZNet.instance.GetNrOfPlayers() == 0)
            {
                _readAheadQueued = true;
                Worker.Run("Reading ahead", ReadAhead());
            }
        }

        // ---- the rules, for one place ----------------------------------------------------------------------------------

        /// <summary>This place's own number of days: its kind's, or the general one, shifted a little so neighbours differ.</summary>
        internal static double DaysFor(Resetter.Site site) =>
            Plugin.DaysForKind(site.Name) * Rules.ShiftFactor(site.Zone.x, site.Zone.y, WorldGenerator.instance.GetSeed(), Plugin.SpreadPercent.Value);

        /// <summary>In-game days until this place is due; 0 when it is. Null when it is not counting, and why.</summary>
        internal static double? DaysLeft(Resetter.Site site, out string why)
        {
            why = null;
            if (Resetter.Has(site, Resetter.State.Protected)) { why = "it is protected (restless unprotect)"; return null; }
            if (Resetter.Has(site, Resetter.State.Fresh)) { why = "nobody has been in it since it was last fresh"; return null; }
            long stamp = Resetter.GetStamp(site);
            if (stamp == Rules.Unstamped) { why = "not seen yet, its count starts when a player comes near"; return null; }
            return Math.Max(0, DaysFor(site) - Rules.DaysSince(stamp, Plugin.Now, Plugin.DayLength));
        }

        private static bool IsDue(Resetter.Site site) =>
            !Resetter.Has(site, Resetter.State.Protected | Resetter.State.Fresh)
            && Rules.IsDue(Resetter.GetStamp(site), Plugin.Now, DaysFor(site), Plugin.DayLength);

        /// <summary>The name of a player in the location or within <paramref name="margin"/> of its edge, else null.</summary>
        internal static string Blocker(Resetter.Site site, float margin)
        {
            var foot = new Resetter.Footprint(site);
            foreach (var pz in ZNet.instance.GetAllCharacterZDOS())
            {
                Vector3 p = pz.GetPosition();
                // Inside the dungeon is always a block; above ground, the margin around its edge.
                if (foot.Contains(p, 2f) || foot.Near(p, margin)) return PlayerName(pz);
            }
            return null;
        }

        /// <summary>Only somebody actually in it: an admin's own reset may be asked for from right outside.</summary>
        internal static string Inside(Resetter.Site site)
        {
            var foot = new Resetter.Footprint(site);
            foreach (var pz in ZNet.instance.GetAllCharacterZDOS())
                if (foot.Contains(pz.GetPosition(), 2f)) return PlayerName(pz);
            return null;
        }

        private static string PlayerName(ZDO pz) => pz.GetString(ZDOVars.s_playerName, "a player");

        // ---- the near round --------------------------------------------------------------------------------------------

        private static IEnumerator NearRound()
        {
            try
            {
                float trigger = Plugin.TriggerDistance.Value;
                int reach = Mathf.CeilToInt(trigger / ZoneSystem.c_ZoneSize) + 1;
                var zones = new HashSet<Vector2s>();
                foreach (var pz in ZNet.instance.GetAllCharacterZDOS())
                {
                    Vector2s c = ZoneSystem.GetZone(pz.GetPosition());
                    for (int dx = -reach; dx <= reach; dx++)
                    for (int dy = -reach; dy <= reach; dy++)
                    {
                        var z = new Vector2s((short)(c.x + dx), (short)(c.y + dy));
                        if (ZoneSystem.instance.m_locationInstances.ContainsKey(z)) zones.Add(z);
                    }
                }

                foreach (var zone in zones)
                {
                    yield return null;
                    if (!ZoneSystem.instance.m_locationInstances.TryGetValue(zone, out var inst) || !inst.m_placed || inst.m_location == null) continue;
                    if (Resetter.Eligible(Shapes.KindOf(inst.m_location), out _) != true) continue;
                    var site = Resetter.FindSite(zone);
                    if (site == null) continue;

                    var foot = new Resetter.Footprint(site);
                    var near = new List<ZDO>();
                    bool visited = false;
                    foreach (var pz in ZNet.instance.GetAllCharacterZDOS())
                    {
                        Vector3 p = pz.GetPosition();
                        if (foot.Visits(p)) visited = true;
                        if (foot.Near(p, trigger)) near.Add(pz);
                    }
                    if (visited) { NoteVisit(site); continue; }
                    if (near.Count == 0) continue;

                    if (Resetter.Has(site, Resetter.State.Rumour)) TellRumour(site, near);
                    if (Resetter.GetStamp(site) == Rules.Unstamped)
                    {
                        // It may have been looted before Restless was here, so it counts as visited once.
                        Resetter.SetStamp(site.Proxy, Plugin.Now);
                        if (Plugin.VerboseLogging.Value) Plugin.Log.LogInfo($"First sight of {site.Name} in zone {zone}: its {DaysFor(site):0.#} days start now.");
                        continue;
                    }
                    if (!MayReset(site)) continue;
                    if (Blocker(site, Plugin.SafeDistance.Value) is string who)
                    {
                        if (Plugin.VerboseLogging.Value && _saidWaiting.Add(zone)) Plugin.Log.LogInfo($"{site.Name} in zone {zone} is due but {who} is too close.");
                        continue;
                    }
                    yield return ResetDue(site, s => Blocker(s, Plugin.SafeDistance.Value), "due, a player is coming");
                }
            }
            finally { _nearRunning = false; }
        }

        private static void NoteVisit(Resetter.Site site)
        {
            var state = Resetter.GetState(site);
            if ((state & (Resetter.State.Fresh | Resetter.State.Rumour)) != 0)
            {
                Resetter.SetState(site.Proxy, state & Resetter.State.Protected);
                if (Plugin.VerboseLogging.Value) Plugin.Log.LogInfo($"{site.Name} in zone {site.Zone}: first visit since it was fresh, its count starts.");
            }
            else if (Math.Abs(Plugin.Now - Resetter.GetStamp(site)) < VisitGrain) return;
            Resetter.SetStamp(site.Proxy, Plugin.Now);
        }

        private static void TellRumour(Resetter.Site site, List<ZDO> near)
        {
            Resetter.SetState(site.Proxy, Resetter.GetState(site) & ~Resetter.State.Rumour);
            if (!Plugin.Rumours.Value) return;
            string text = Plugin.RumourFor(site.Shape.HasInside);
            if (text.Length == 0) return;
            foreach (var pz in near)
                ZRoutedRpc.instance.InvokeRoutedRPC(pz.GetOwner(), "ShowMessage", (int)MessageHud.MessageType.TopLeft, text);
            Plugin.Log.LogInfo($"Rumour of {site.Name} in zone {site.Zone} told to {near.Count} player(s).");
        }

        // ---- the quiet round ------------------------------------------------------------------------------------------

        private static IEnumerator QuietRound()
        {
            try
            {
                var zones = new List<Vector2s>();
                foreach (var kv in ZoneSystem.instance.m_locationInstances) if (kv.Value.m_placed) zones.Add(kv.Key);
                yield return null;
                foreach (var zone in zones)
                {
                    if (!Plugin.Enabled.Value) yield break;
                    if (!ZoneSystem.instance.m_locationInstances.TryGetValue(zone, out var inst) || inst.m_location == null) continue;
                    if (Resetter.Eligible(Shapes.KindOf(inst.m_location), out _) != true) continue;
                    yield return null;
                    // Nobody online, or everybody out of sight of it: read again each time, players move.
                    var site = Resetter.FindSite(zone);
                    if (site == null || !IsDue(site) || Blocker(site, Plugin.QuietDistance.Value) != null) continue;
                    while (Time.time < _nextReset) yield return Worker.Later(Mathf.Min(1f, _nextReset - Time.time + 0.01f));
                    site = Resetter.FindSite(zone);
                    if (site == null || !MayReset(site) || Blocker(site, Plugin.QuietDistance.Value) != null) continue;
                    yield return ResetDue(site, s => Blocker(s, Plugin.QuietDistance.Value),
                        ZNet.instance.GetNrOfPlayers() == 0 ? "due, nobody online" : "due, nobody near");
                }
            }
            finally
            {
                _quietRunning = false;
                _nextQuiet = Time.time + QuietPause;
            }
        }

        private static bool MayReset(Resetter.Site site) =>
            Time.time >= _nextReset && !Resetter.Busy
            && !(_cooldown.TryGetValue(site.Zone, out var until) && Time.time < until) && IsDue(site);

        private static IEnumerator ResetDue(Resetter.Site site, Func<Resetter.Site, string> blocker, string reason)
        {
            var r = new Resetter.Result();
            yield return Resetter.Reset(site.Zone, blocker, waitForGravestones: true, r);
            bool worked = r.Outcome == Resetter.Outcome.Done;
            if (worked) _nextReset = Time.time + (ZNet.instance.GetNrOfPlayers() == 0 ? EmptyServerGap : Plugin.MinSecondsBetweenResets.Value);
            else _cooldown[site.Zone] = Time.time + (r.Outcome == Resetter.Outcome.HeldByPlayer ? 60f : HeldBack);
            Report(r, reason);
        }

        /// <summary>The log line for a reset that ran or was held back.</summary>
        internal static void Report(Resetter.Result r, string reason)
        {
            var site = r.Site;
            if (site == null) return;
            Vector3 p = site.Pos;
            string where = $"{site.Name} at ({p.x:0}, {p.z:0})";
            if (r.Done)
            {
                var job = Worker.Current;
                var s = r.Survey;
                Plugin.Log.LogInfo($"Reset {where}, zone {site.Zone} ({reason}): removed {s.Wipe.Count}, kept {s.Kept}, rebuilt {r.Spawned}. " +
                    $"{job.TotalMs:0} ms of work over {job.Frames} frames, longest {job.LongestMs:0.0} ms ({job.LongestPhase}).");
                if (s.SparedSpawners > 0 || s.SparedCreatures > 0)
                    Plugin.Log.LogInfo($"  spawn guard at {site.Name}: left {s.SparedSpawners} other spawner(s) and {s.SparedCreatures} creature(s) tied to one.");
                if (!Plugin.VerboseLogging.Value) return;
                Plugin.Log.LogInfo($"  longest steps: {string.Join(", ", job.Phases.OrderByDescending(x => x.Value).Take(6).Select(x => $"{x.Key} {x.Value:0.0} ms").ToArray())}");
                if (s.Kept > 0) Plugin.Log.LogInfo($"  kept: {s.KeptSummary(12)}");
                Plugin.Log.LogInfo($"  footprint: {Resetter.FootprintText(site)}");
                Plugin.Log.LogInfo($"  just outside: {(s.Outside.Count == 0 ? "nothing" : string.Join("; ", s.Outside.ToArray()))}");
                return;
            }
            switch (r.Outcome)
            {
                case Resetter.Outcome.HeldByBase:
                    // Stamped, so it waits another full count instead of being looked over again and again.
                    if (Resetter.FindSite(site.Zone) is Resetter.Site now) Resetter.SetStamp(now.Proxy, Plugin.Now);
                    Plugin.Log.LogInfo($"Did not reset {where}: {r.Why}. Next try in {DaysFor(site):0.#} days.");
                    break;
                case Resetter.Outcome.HeldByGravestone:
                case Resetter.Outcome.HeldByPlayer:
                    if (Plugin.VerboseLogging.Value || _saidWaiting.Add(site.Zone)) Plugin.Log.LogInfo($"Did not reset {where}: {r.Why}. Will try again.");
                    break;
                default:
                    Plugin.Log.LogWarning($"Did not reset {where}: {r.Why}. Will try again.");
                    break;
            }
        }

        // ---- reading ahead --------------------------------------------------------------------------------------------

        /// <summary>
        /// While nobody is online, have every kind of location in this world read, so no player ever waits for one. Stops
        /// when somebody joins (kinds they come near are then read when needed) and carries on when the server is empty again.
        /// </summary>
        private static IEnumerator ReadAhead()
        {
            var kinds = new List<Kind>();
            int looked = 0;
            foreach (var loc in ZoneSystem.instance.m_locationInstances.Values.Select(i => i.m_location).Where(l => l != null).Distinct().ToList())
            {
                kinds.Add(Shapes.KindOf(loc));
                if (++looked % 10 == 0) yield return null;
            }
            int read = 0;
            foreach (var kind in kinds)
            {
                if (ZNet.instance.GetNrOfPlayers() > 0) { _readAheadQueued = false; yield break; }
                if (kind.Shape != null || Resetter.Eligible(kind, out _) != null) continue;
                read++;
                while (!Shapes.NothingWanted) yield return Worker.Later(0.1f);
            }
            if (read > 0) Plugin.Log.LogInfo($"Read ahead: looked at {read} kind(s) of location while nobody was online, {kinds.Count} in this world.");
            foreach (var kind in kinds) { Resetter.Eligible(kind, out _); yield return null; }
        }

        // ---- a place made by the world generator just now ---------------------------------------------------------------

        /// <summary>
        /// The game has just generated this location for the first time, with Restless watching: nobody can have been in it,
        /// so it is fresh. Places generated earlier are not marked, because they may have been looted already.
        /// </summary>
        [HarmonyPatch(typeof(ZoneSystem), "PlaceLocations")]
        private static class Patch_PlaceLocations
        {
            private static void Prefix(ZoneSystem __instance, Vector2s zoneID, out bool __state) =>
                __state = __instance.m_locationInstances.TryGetValue(zoneID, out var v) && !v.m_placed;

            private static void Postfix(ZoneSystem __instance, Vector2s zoneID, bool __state)
            {
                if (!__state) return;
                try
                {
                    if (!Ready || !__instance.m_locationInstances.TryGetValue(zoneID, out var v) || !v.m_placed) return;
                    var site = Resetter.FindSite(zoneID);
                    if (site == null || Resetter.Eligible(site.Kind, out _) == false) return;
                    Resetter.SetStamp(site.Proxy, Plugin.Now);
                    Resetter.SetState(site.Proxy, Resetter.State.Fresh);
                }
                catch (Exception e) { Plugin.Log.LogError($"Could not mark the new location in zone {zoneID} as fresh: {e}"); }
            }
        }
    }
}

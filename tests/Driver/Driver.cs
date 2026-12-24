// Drives Restless on a throwaway headless server with one stand-in player (Autotester Standard v2.3: server smoke, with the
// server's stand-in of section 5; the stand-in's socket is NoodlesMcDoodles' TwoPlayerTest). It has the game generate real
// places, plunders them, moves the world clock, walks the stand-in about, and compares every object with how the place was
// first made. Prints "RT PASS|FAIL|SKIP <check>" and at the end "RT DONE <passed> of <run>, <skipped> not assessed".
// What it cannot show: what a player's own game draws (the rumour line, a refilled crypt).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using HarmonyLib;
using RavenIron.Restless;
using UnityEngine;

[BepInPlugin("raveniron.restless.driver", "RestlessDriver", "1.0.0")]
[BepInDependency("com.raveniron.restless")]
public class Driver : BaseUnityPlugin
{
    private static readonly string[] Resets =
        { "Crypt3", "Crypt4", "SunkenCrypt4", "MountainCave02", "GoblinCamp2", "TrollCave02", "Mistlands_DvergrTownEntrance1" };
    private static readonly string[] Never = { "WoodVillage1", "Runestone_Boars" };

    private int _passed, _run, _skipped;
    private readonly Dictionary<string, Vector2s> _zone = new Dictionary<string, Vector2s>();
    private readonly Dictionary<string, Dictionary<string, int>> _made = new Dictionary<string, Dictionary<string, int>>();
    private ZDO _player;
    private ZNetPeer _peer;
    private static readonly List<string> Told = new List<string>(), Replies = new List<string>();
    private static bool _sabotage;

    private void Check(string what, bool ok, string detail = "")
    {
        _run++; if (ok) _passed++;
        Logger.LogMessage($"RT {(ok ? "PASS" : "FAIL")} {what}{(detail == "" ? "" : ": " + detail)}");
    }

    private void Skip(string what, string why) { _skipped++; Logger.LogMessage($"RT SKIP {what}: {why}"); }
    private void Note(string what) => Logger.LogMessage("RT note " + what);

    private void Awake()
    {
        var h = new Harmony("raveniron.restless.driver");
        h.Patch(AccessTools.Method(typeof(ZRoutedRpc), nameof(ZRoutedRpc.InvokeRoutedRPC), new[] { typeof(long), typeof(string), typeof(object[]) }),
            prefix: new HarmonyMethod(typeof(Driver), nameof(OnRpc)));
        h.Patch(AccessTools.Method(typeof(Commands), "Reply"), prefix: new HarmonyMethod(typeof(Driver), nameof(OnReply)));
        // On Save, not on the generator's own steps: a mod that patches those switches the splitting off (checked by W).
        h.Patch(AccessTools.Method(typeof(DungeonGenerator), "Save"), postfix: new HarmonyMethod(typeof(Driver), nameof(AfterSave)));
        h.Patch(AccessTools.Method(typeof(Resetter.Newborn), "Settle"), prefix: new HarmonyMethod(typeof(Driver), nameof(OnSettle)));
        h.Patch(AccessTools.Method(typeof(ZDOMan), nameof(ZDOMan.DestroyZDO)), prefix: new HarmonyMethod(typeof(Driver), nameof(OnDestroyed)));
        h.Patch(AccessTools.Method(typeof(Resetter), "Remove"), prefix: new HarmonyMethod(typeof(Driver), nameof(RemoveBegins)), finalizer: new HarmonyMethod(typeof(Driver), nameof(RemoveEnds)));
        StartCoroutine(Guarded());
    }

    // Who removes an object a reset has just made? Resets and the driver itself are expected to; anything else is named.
    private static readonly HashSet<ZDOID> Made = new HashSet<ZDOID>();
    private static bool _removing;
    private static void RemoveBegins() => _removing = true;
    private static void RemoveEnds() => _removing = false;
    private static void OnSettle(Resetter.Newborn __instance) { foreach (var z in __instance._all) Made.Add(z.Key); }
    private static void OnDestroyed(ZDO zdo)
    {
        if (!Made.Remove(zdo.m_uid) || _removing) return; // a stack trace per object would be counted as the reset's own time
        string by = string.Join(" < ", new System.Diagnostics.StackTrace().GetFrames().Skip(1).Select(f => f.GetMethod()).Where(m => m != null)
            .Select(m => $"{m.DeclaringType?.Name}.{m.Name}").Where(n => !n.Contains("DMD")).Take(6));
        if (by.Contains("Resetter") || by.Contains("Driver.")) return;
        BepInEx.Logging.Logger.CreateLogSource("RestlessDriver").LogMessage($"RT note a new {Resetter.PrefabName(zdo.GetPrefab())} was removed by {by}");
    }

    private static void OnRpc(string methodName, object[] parameters) { if (methodName == "ShowMessage" && !$"{parameters[1]}".StartsWith("$msg_world")) Told.Add($"{parameters[0]}|{parameters[1]}"); }
    private static bool OnReply(string text) { Replies.Add(text); return false; }
    private static void Bystander() { }
    private static void AfterSave() { if (_sabotage) throw new InvalidOperationException("driver: a mod broke this rebuild"); }

    /// <summary>Runs Run and everything it yields, so that an exception anywhere in it is a FAIL line and not silence.</summary>
    private IEnumerator Guarded()
    {
        var stack = new Stack<IEnumerator>(); stack.Push(Run());
        while (stack.Count > 0)
        {
            bool more;
            try { more = stack.Peek().MoveNext(); }
            catch (Exception e) { Check("the driver itself", false, e.ToString().Replace('\n', ' ')); break; }
            if (!more) { stack.Pop(); continue; }
            if (stack.Peek().Current is IEnumerator inner) { stack.Push(inner); continue; }
            yield return stack.Peek().Current;
        }
        Logger.LogMessage($"RT DONE {_passed} of {_run}, {_skipped} not assessed");
    }

    // ---- frames -------------------------------------------------------------------------------------------------------
    private float _worst, _last; private int _slow;
    private void LateUpdate()
    {
        float now = Time.realtimeSinceStartup, ms = (now - _last) * 1000f; _last = now;
        _worst = Mathf.Max(_worst, ms); if (ms > 100f) _slow++;
    }
    private void Frames(string during) { Note($"frames {during}: longest {_worst:0} ms, {_slow} over 100 ms"); _worst = 0; _slow = 0; }

    // ---- helpers ------------------------------------------------------------------------------------------------------
    private Resetter.Site Site(string name) => Resetter.FindSite(_zone[name]);
    private static void AddDays(double d) => ZNet.instance.m_netTime += d * Plugin.DayLength;
    private static bool Fresh(Resetter.Site s) => s != null && Resetter.Has(s, Resetter.State.Fresh);

    /// <summary>Everything the game made for this place: prefab, position, turn, health, and a generator's list of rooms; creatures move and spawn, so they are left out.</summary>
    private Dictionary<string, int> Snapshot(string name)
    {
        var site = Site(name); var foot = new Resetter.Footprint(site); var found = new List<ZDO>(); var d = new Dictionary<string, int>();
        ZDOMan.instance.FindSectorObjects(site.Zone, new SimulationDistance(1, 0, classic: true), found);
        foreach (var z in found)
        {
            var go = ZNetScene.instance.GetPrefab(z.GetPrefab()); Vector3 p = z.GetPosition();
            // Sounds and effects are never saved and go by themselves after a few seconds (checked at the end, P2).
            if (go == null || z == _player || go.GetComponent<Character>() != null || !foot.Contains(p, 0f) || !go.GetComponent<ZNetView>().m_persistent) continue;
            string key = $"{go.name}@{Mathf.Round(p.x * 5)},{Mathf.Round(p.y * 5)},{Mathf.Round(p.z * 5)}";
            Vector3 up = z.GetRotation() * Vector3.up, ahead = z.GetRotation() * Vector3.forward;
            key += $"/{Mathf.Round(up.x * 20) + 0f},{Mathf.Round(up.y * 20) + 0f}/{Mathf.Round(ahead.x * 20) + 0f},{Mathf.Round(ahead.z * 20) + 0f}";
            if (go.GetComponent<WearNTear>() != null) key += $"/{z.GetFloat(ZDOVars.s_health, -1f):0}";
            if (go.GetComponent<DungeonGenerator>() != null) key += "/" + Rooms(z);
            d.TryGetValue(key, out var n); d[key] = n + 1;
        }
        return d;
    }

    /// <summary>A generator's saved rooms, which and where; rounded, as positions pass through a parent on their way.</summary>
    private static string Rooms(ZDO z)
    {
        var bytes = z.GetByteArray(ZDOVars.s_roomData);
        if (bytes == null) return "no rooms";
        var read = new System.IO.BinaryReader(new System.IO.MemoryStream(bytes));
        static string R(float f) => (Mathf.Round(f * 20) / 20 + 0f).ToString("0.00");
        static string V(Vector3 v) => $"{R(v.x)} {R(v.y)} {R(v.z)}";
        int n = read.ReadInt32(); var rooms = new List<string>();
        for (int i = 0; i < n; i++)
        {
            int kind = read.ReadInt32(); Vector3 at = read.ReadVector3(); Quaternion turn = read.ReadQuaternion();
            rooms.Add($"{kind} {V(at)} {V(turn * Vector3.forward)}");
        }
        return n + " rooms " + string.Join(";", rooms).GetStableHashCode();
    }

    private static string Differs(Dictionary<string, int> a, Dictionary<string, int> b)
    {
        var lost = a.Where(x => !b.TryGetValue(x.Key, out var n) || n < x.Value).Select(x => x.Key).ToList();
        var extra = b.Where(x => !a.TryGetValue(x.Key, out var n) || n < x.Value).Select(x => x.Key).ToList();
        return lost.Count + extra.Count == 0 ? "" : $"{lost.Count} missing ({string.Join(" ", lost.Take(4))}), {extra.Count} extra ({string.Join(" ", extra.Take(4))})";
    }

    /// <summary>Destroys three of every four things in the place, as players would. Returns how many there were.</summary>
    private int Plunder(string name)
    {
        var site = Site(name); var foot = new Resetter.Footprint(site); var found = new List<ZDO>(); int n = 0;
        ZDOMan.instance.FindSectorObjects(site.Zone, new SimulationDistance(0, 0, classic: true), found);
        foreach (var z in found)
        {
            Vector3 p = z.GetPosition();
            if (z == site.Proxy || z == _player || !foot.Contains(p, 0f)) continue;
            var go = ZNetScene.instance.GetPrefab(z.GetPrefab());
            if (site.Shape.HasInside ? !foot.IsInterior(p) : go == null || go.GetComponent<WearNTear>() == null && go.GetComponentInChildren<CreatureSpawner>(true) == null) continue;
            if (go == null || go.GetComponent<DungeonGenerator>() != null) continue;
            if (n++ % 4 == 3) continue;
            Destroy(z);
        }
        return n;
    }

    private void Walk(Vector3 to) => _player.SetPosition(to);
    private static readonly Vector3 Away = new Vector3(-9000f, 40f, -9000f);

    private Vector3 InsideOf(string name)
    {
        var s = Site(name);
        if (s.Shape.Shape == Shape.Interior) return ZoneSystem.GetZonePos(s.Zone) + Vector3.up * (s.Pos.y + 5000f);
        return s.Shape.HasInside ? s.Pos + Vector3.up * 5000f : s.Pos;
    }

    private static IEnumerator Until(Func<bool> done, float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!done() && Time.realtimeSinceStartup < end) yield return null;
    }

    /// <summary>Both of Restless's rounds start at once instead of after their pause.</summary>
    private static void Hurry() { Director._nextNear = 0; if (!Director._quietRunning) Director._nextQuiet = 0; }

    private static IEnumerator Settle(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) { Hurry(); yield return new WaitForSeconds(0.5f); }
        while (Resetter.Busy) yield return null;
    }

    private IEnumerator UntilFresh(string name, float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!Fresh(Site(name)) && Time.realtimeSinceStartup < end) { Hurry(); yield return new WaitForSeconds(0.25f); }
        yield return new WaitForSeconds(0.5f); // the old objects leave on the game's next send
    }

    private IEnumerator Visit(string name)
    {
        Walk(InsideOf(name));
        yield return Settle(1.5f);
        Walk(Away);
        yield return Settle(1f);
    }

    private ZDO Put(string prefab, Vector3 at, long creator)
    {
        int hash = prefab.GetStableHashCode();
        if (ZNetScene.instance.GetPrefab(hash) == null) throw new InvalidOperationException("no prefab " + prefab);
        var z = ZDOMan.instance.CreateNewZDO(at, hash); z.Persistent = true; z.SetPrefab(hash);
        if (creator != 0) z.Set(ZDOVars.s_creator, creator);
        return z;
    }

    private static bool Alive(ZDO z, ZDOID id) => ReferenceEquals(ZDOMan.instance.GetZDO(id), z);
    private static void Destroy(ZDO z) { z.SetOwner(ZDOMan.GetSessionID()); ZDOMan.instance.DestroyZDO(z); }

    private static IEnumerator Command(string verb, Vector3 pos, float radius, List<string> answer, int answers = 1)
    {
        Replies.Clear();
        Worker.Run("driver command", Commands.Handle(1, verb, pos, radius), first: true, onError: e => Replies.Add("ERROR " + e.Message));
        yield return Until(() => Replies.Count >= answers, 90f);
        answer.Clear(); answer.AddRange(Replies);
    }

    private static string Line(List<string> said) => said.Count == 0 ? "no answer" : string.Join(" / ", said).Replace("\n", " | ");

    // ---- the run ------------------------------------------------------------------------------------------------------
    private IEnumerator Run()
    {
        while (!Director.Ready) yield return new WaitForSeconds(1f);
        Plugin.VerboseLogging.Value = true; // the longest step of every phase
        yield return null; _worst = 0; _slow = 0;

        // R: reading ahead on an empty server
        yield return Until(() => Director._readAheadQueued, 30f);
        yield return Until(() => Worker.Idle && Shapes.NothingWanted, 240f);
        var kinds = ZoneSystem.instance.m_locationInstances.Values.Select(i => i.m_location).Distinct().Select(Shapes.KindOf).ToList();
        int unread = kinds.Count(k => k.Shape == null && !Plugin.IsExcluded(k.Name));
        Check("R1 every kind of place in this world is read while nobody is online", unread == 0 && kinds.Count > 20, $"{kinds.Count - unread} of {kinds.Count}");
        Check("R2 an excluded place is never loaded", kinds.Where(k => Plugin.IsExcluded(k.Name)).All(k => k.Shape == null), $"{kinds.Count(k => Plugin.IsExcluded(k.Name))} excluded");
        Check("R3 rooms are not read for places that have not reset", kinds.All(k => k.Shape == null || !k.Shape.RoomsRead));
        Frames("reading ahead");

        // G: have the game generate one of each
        foreach (var name in Resets.Concat(Never))
        {
            var at = ZoneSystem.instance.m_locationInstances.Where(i => !i.Value.m_placed && PrefabNames.Of(i.Value.m_location.m_prefab) == name)
                .OrderBy(i => i.Value.m_position.sqrMagnitude).Select(i => (Vector2s?)i.Key).FirstOrDefault();
            if (at == null) { Skip("G " + name, "this world has none"); continue; }
            float end = Time.realtimeSinceStartup + 60f; bool made = false;
            while (!made && Time.realtimeSinceStartup < end) { made = ZoneSystem.instance.SpawnZone(at.Value, ZoneSystem.SpawnMode.Ghost, out _); yield return null; }
            if (!made || Resetter.FindSite(at.Value) == null) { Check("G the game generated " + name, false); continue; }
            _zone[name] = at.Value;
        }
        yield return new WaitForSeconds(1f);
        var here = Resets.Where(_zone.ContainsKey).ToList();
        foreach (var name in here) _made[name] = Snapshot(name);
        Check("G1 a place the game has just made is marked fresh", here.Count > 0 && here.All(n => Fresh(Site(n))), string.Join(" ", here));
        Check("G2 a place that never resets is not marked", Never.Where(_zone.ContainsKey).All(n => Resetter.GetState(Site(n)) == 0), string.Join(" ", Never.Where(_zone.ContainsKey)));
        Frames("the game generating places");

        // F: untouched places never reset
        AddDays(200); yield return Settle(6f);
        Check("F1 untouched places do not reset, 200 days on, server empty", here.All(n => Fresh(Site(n)) && Resetter.GetStamp(Site(n)) < Plugin.Now - 100 * Plugin.DayLength));

        // With a server's own mods (RESTLESS_DRIVER=mods) there is no stand-in: they would judge a player who never logged in.
        if (Environment.GetEnvironmentVariable("RESTLESS_DRIVER") == "mods") { yield return WithOtherMods(here); yield break; }

        // the stand-in player
        int body = "Player".GetStableHashCode();
        _peer = new ZNetPeer(new StandInSocket("Steam_76561190000000001"), false) { m_uid = 900000001L, m_playerName = "Stand-in", m_refPos = Away, m_simulationDistance = ZNet.instance.GetSyncedSimulationDistance() };
        ZNet.instance.m_peers.Add(_peer); ZDOMan.instance.AddPeer(_peer); ZRoutedRpc.instance.AddPeer(_peer);
        _player = ZDOMan.instance.CreateNewZDO(Away, body);
        _player.SetPrefab(body); _player.Set(ZDOVars.s_playerName, "Stand-in"); _player.SetOwner(_peer.m_uid);
        _peer.m_characterID = _player.m_uid;
        yield return Until(() => ZNet.instance.GetNrOfPlayers() == 1, 15f);
        Check("scene: the server counts one player and sees the character", ZNet.instance.GetNrOfPlayers() == 1 && ZNet.instance.GetAllCharacterZDOS().Count == 1);
        Plugin.MinSecondsBetweenResets.Value = 1f;

        // V: visits
        const string A = "Crypt3";
        Walk(Site(A).Pos + Vector3.up * 2); yield return Settle(2f);
        Check("V1 standing at a crypt's door is no visit", Fresh(Site(A)));
        yield return Visit(A);
        Check("V2 being inside is one, and the count starts now", !Fresh(Site(A)) && Math.Abs(Resetter.GetStamp(Site(A)) - Plugin.Now) < 30, $"{Plugin.Now - Resetter.GetStamp(Site(A)):0} s ago");
        double days = Director.DaysFor(Site(A));
        Check("V3 its days are within 15% of 30", days >= 25.5 && days <= 34.5, $"{days:0.00}");
        long stamp = Resetter.GetStamp(Site(A));
        AddDays(days - 0.2); yield return Settle(3f);
        Check("V4 not due just before its time", Resetter.GetStamp(Site(A)) == stamp && !Fresh(Site(A)));

        // Q: due with nobody near; and the same place comes back, for every kind
        int things = Plunder(A); _worst = 0; _slow = 0;
        AddDays(0.3); yield return UntilFresh(A, 30f);
        Check("Q1 it resets by itself once due, with a player online but far away", Fresh(Site(A)));
        string diff = Differs(_made[A], Snapshot(A));
        Check($"Q2 {A} is back exactly as the game first made it", diff == "", $"{things} things in it, 3 of 4 taken{(diff == "" ? "" : "; " + diff)}");
        Frames("around that reset");
        foreach (var name in here.Where(n => n != A))
        {
            yield return Visit(name);
            if (Fresh(Site(name))) { Check($"Q2 {name}: a visit is noticed", false); continue; }
            things = Plunder(name); _worst = 0; _slow = 0;
            AddDays(40); yield return UntilFresh(name, 60f);
            diff = Fresh(Site(name)) ? Differs(_made[name], Snapshot(name)) : "it did not reset";
            Check($"Q2 {name} is back exactly as the game first made it", diff == "", $"{things} things in it, 3 of 4 taken{(diff == "" ? "" : "; " + diff)}");
            Frames("around that reset");
            yield return Visit(name); AddDays(40); yield return UntilFresh(name, 60f);
            diff = Fresh(Site(name)) ? Differs(_made[name], Snapshot(name)) : "it did not reset";
            Check($"Q3 {name}: a second reset in a row piles nothing up", diff == "", diff);
        }

        // D: distances
        yield return Visit(A); Walk(Site(A).Pos + new Vector3(420f, 0, 0)); yield return Settle(0.5f); AddDays(40); yield return Settle(4f);
        Check("D1 due, a player 420 m away: it waits", !Fresh(Site(A)));
        Walk(Site(A).Pos + new Vector3(60f, 0, 0)); yield return Settle(4f);
        Check("D2 due, a player 60 m away: it waits", !Fresh(Site(A)));
        Walk(Site(A).Pos + new Vector3(250f, 0, 0)); yield return UntilFresh(A, 20f);
        Check("D3 due, a player coming within 300 m: it resets as the last resort", Fresh(Site(A)));
        Walk(Away);

        // B: torches, bases, gravestones, protection
        yield return Visit(A); Vector3 inA = InsideOf(A);
        var torches = new[] { Put("piece_groundtorch_wood", inA, 77), Put("piece_groundtorch_wood", inA + Vector3.right, 77) };
        var ids = torches.Select(t => t.m_uid).ToArray();
        AddDays(40); yield return UntilFresh(A, 20f);
        Check("B1 two torches do not hold it back, and stay", Fresh(Site(A)) && Alive(torches[0], ids[0]) && Alive(torches[1], ids[1]));
        yield return Visit(A); var bed = Put("bed", inA, 77); var bedId = bed.m_uid;
        AddDays(40); yield return Settle(4f);
        Check("B2 a bed holds it back for another count", !Fresh(Site(A)) && Alive(bed, bedId) && Director.DaysLeft(Site(A), out _) > 20, $"{Director.DaysLeft(Site(A), out _):0.0} days left");
        Destroy(bed); foreach (var t in torches) Destroy(t);
        var stone = Put("Player_tombstone", inA, 0); var stoneId = stone.m_uid;
        AddDays(40); Director._cooldown.Clear(); yield return Settle(4f);
        Check("B3 a gravestone holds it back", !Fresh(Site(A)) && Director.DaysLeft(Site(A), out _) == 0);
        AddDays(30); Director._cooldown.Clear(); yield return UntilFresh(A, 20f);
        Check("B4 for at most one more count, and the stone stays", Fresh(Site(A)) && Alive(stone, stoneId));
        Destroy(stone); var said = new List<string>();
        yield return Command("protect", Site(A).Pos, 0, said);
        Check("B5 restless protect answers", said.Count == 1 && said[0].Contains("is protected"), Line(said));
        yield return Visit(A); AddDays(90); yield return Settle(4f);
        Check("B6 a protected place does not reset", !Fresh(Site(A)) && Resetter.Has(Site(A), Resetter.State.Protected));
        yield return Command("reset", Site(A).Pos, 0, said);
        Check("B7 not even for an admin", said.Count == 1 && said[0].Contains("protected") && !Fresh(Site(A)), Line(said));
        yield return Command("unprotect", Site(A).Pos, 0, said); yield return UntilFresh(A, 20f);
        Check("B8 unprotected, it resets again", Fresh(Site(A)), Line(said));

        // C: commands
        string c = here.Contains("GoblinCamp2") ? "GoblinCamp2" : A;
        var before = Snapshot(c);
        yield return Command("preview", Site(c).Pos, 0, said);
        Check("C1 preview says what it would do and changes nothing", said.Count == 1 && said[0].Contains("remove") && Differs(before, Snapshot(c)) == "", Line(said));
        yield return Visit(c);
        yield return Command("next", Away, 0, said);
        Check("C2 next lists what is counting", said.Count == 1 && said[0].Contains(c) && said[0].Contains("untouched"), Line(said));
        yield return Command("status", Site(c).Pos, 0, said);
        Check("C3 status names the place and its days", said.Count == 1 && said[0].Contains(c) && said[0].Contains("due in"), Line(said));
        Plunder(c);
        yield return Command("reset", Site(c).Pos, 0, said); yield return new WaitForSeconds(1f);
        diff = Differs(_made[c], Snapshot(c));
        Check("C4 an admin's reset rebuilds it too", said.Count == 1 && said[0].Contains("reset " + c) && diff == "", Line(said) + " " + diff);
        yield return Command("reset", Site(A).Pos, 300f, said, answers: 2);
        Check("C5 a reset with a radius sends a summary", said.Count == 2 && said[1].Contains("done. Reset"), Line(said));

        // X: when a rebuild goes wrong, and when somebody walks in at the last moment
        yield return new WaitForSeconds(1f);
        before = Snapshot(A); var old = new HashSet<ZDOID>(ZDOMan.instance.m_objectsByID.Keys);
        int Left() => ZDOMan.instance.m_objectsByID.Values.Count(z => !Resetter.GoesByItself(z.GetPrefab()) && !old.Contains(z.m_uid) && ZoneSystem.GetZone(z.GetPosition()) == _zone[A]);
        var r = new Resetter.Result(); bool failed = false;
        _sabotage = true;
        Worker.Run("driver sabotage", Resetter.Reset(_zone[A], _ => null, false, r), onError: _ => failed = true);
        yield return Until(() => failed || r.Done, 30f); _sabotage = false; yield return new WaitForSeconds(1f);
        Check("X1 a rebuild that throws leaves the place as it was", failed && Site(A) != null && Differs(before, Snapshot(A)) == "");
        Check("X2 and leaves nothing behind", Left() == 0, $"{Left()} new objects");
        Check("X3 the game places real objects afterwards, not ghosts", !ZNetView.m_ghostInit && !Resetter.Busy);
        int unsaved = -1, saved = -1; bool over = false; var r2 = new Resetter.Result();
        IEnumerator WalkIn()
        {
            yield return Resetter.Reset(_zone[A], _ =>
            {
                var born = ZDOMan.instance.m_objectsByID.Values.Where(z => !old.Contains(z.m_uid) && ZoneSystem.GetZone(z.GetPosition()) == _zone[A]).ToList();
                saved = born.Count(z => z.Persistent); unsaved = born.Count - saved; return "Somebody";
            }, false, r2);
            over = true;
        }
        Worker.Run("driver walk-in", WalkIn()); yield return Until(() => over, 30f); yield return new WaitForSeconds(1f);
        Check("X4 until the switch, a save would hold only the old place", saved == 0 && unsaved > 10, $"{unsaved} new objects unsaved, {saved} saved");
        Check("X5 a player walking in at the last moment stops it, nothing changed", r2.Outcome == Resetter.Outcome.HeldByPlayer && Differs(before, Snapshot(A)) == "" && Left() == 0, $"{r2.Outcome}, {Left()} new objects");

        // W: another mod has patched the generator: the rebuild runs whole, with the same result
        Check("W1 this server's rebuilds are split", RoomByRoom.Splittable());
        var other = new Harmony("another.mod");
        other.Patch(AccessTools.Method(typeof(DungeonGenerator), "Generate", new[] { typeof(int), typeof(ZoneSystem.SpawnMode) }), prefix: new HarmonyMethod(typeof(Driver), nameof(Bystander)));
        Check("W2 not when another mod has patched the generator", !RoomByRoom.Splittable());
        foreach (var name in here)
        {
            yield return Command("reset", Site(name).Pos, 0, said); yield return new WaitForSeconds(1f);
            diff = Differs(_made[name], Snapshot(name));
            Check($"W3 {name} in one go is the same place", said.Count == 1 && said[0].Contains("reset " + name) && diff == "", Line(said) + " " + diff);
        }
        other.UnpatchSelf();
        Check("W4 split again without it", RoomByRoom.Splittable());
        Check("W5 a location's own objects are made in pieces", InPieces.Allowed());
        other.Patch(AccessTools.Method(typeof(ZoneSystem), "SpawnLocation"), postfix: new HarmonyMethod(typeof(Driver), nameof(Bystander)));
        Check("W6 not when another mod listens to SpawnLocation; rooms still split", !InPieces.Allowed() && RoomByRoom.Splittable());
        foreach (var name in here.Where(n => n == "GoblinCamp2" || n == "Mistlands_DvergrTownEntrance1" || n == "Crypt3"))
        {
            yield return Command("reset", Site(name).Pos, 0, said); yield return new WaitForSeconds(1f);
            diff = Differs(_made[name], Snapshot(name));
            Check($"W7 {name} is the same place that way too", said.Count == 1 && said[0].Contains("reset " + name) && diff == "", Line(said) + " " + diff);
        }
        other.UnpatchSelf();

        // U: rumours, and settings per kind
        Check("U1 no rumour unless switched on", Told.Count == 0, $"{Told.Count}");
        Plugin.Rumours.Value = true; yield return Visit(A); AddDays(40); yield return UntilFresh(A, 20f); yield return Settle(2f);
        int early = Told.Count; Walk(Site(A).Pos + new Vector3(150f, 0, 0)); yield return Settle(3f); int once = Told.Count; yield return Settle(3f);
        Check("U2 told once, at the top left, when a player next comes near", early == 0 && once == 1 && Told.Count == 1 && Told[0].StartsWith((int)MessageHud.MessageType.TopLeft + "|"), string.Join(" / ", Told));
        Walk(Away); Plugin.Rumours.Value = false;
        Plugin.DaysPerPlace.Value = "Crypt3:5, nonsense"; days = Director.DaysFor(Site(A));
        Check("U3 a kind's own number of days counts", days >= 4.25 && days <= 5.75, $"{days:0.00}");
        Plugin.DaysPerPlace.Value = "";

        // P: nothing was left out of the world's save
        yield return new WaitForSeconds(15f);
        var strays = here.SelectMany(Strays).ToList();
        Check("P2 no sound or effect of a rebuild is left lying about", strays.Count == 0, string.Join(" ", strays.Take(8)));
        Check("P1 everything in every place is saved with the world", here.All(n => Unsaved(n) == 0), string.Join(" ", here.Select(n => $"{n}:{Unsaved(n)}")));
    }

    private IEnumerable<string> Strays(string name)
    {
        var site = Site(name); var foot = new Resetter.Footprint(site); var found = new List<ZDO>();
        ZDOMan.instance.FindSectorObjects(site.Zone, new SimulationDistance(0, 0, classic: true), found);
        return found.Where(z => z != _player && foot.Contains(z.GetPosition(), 0f)).Select(z => ZNetScene.instance.GetPrefab(z.GetPrefab()))
            .Where(g => g != null && !g.GetComponent<ZNetView>().m_persistent).Select(g => name + ":" + g.name);
    }

    private IEnumerator WithOtherMods(List<string> here)
    {
        Note($"rebuilds are split here: {RoomByRoom.Splittable()}, pieces too: {InPieces.Allowed()}; settings: {Plugin.ResetAfterDays.Value} days, quiet {Plugin.QuietDistance.Value} m, {Plugin.MsPerFrame.Value} ms a frame, include {Plugin.Include.Value}");
        foreach (var name in here)
        {
            Resetter.SetState(Site(name).Proxy, Resetter.State.None); Resetter.SetStamp(Site(name).Proxy, Plugin.Now); // as after a visit
            int things = Plunder(name); yield return new WaitForSeconds(0.5f); _worst = 0; _slow = 0;
            AddDays(40); yield return UntilFresh(name, 90f);
            string diff = Fresh(Site(name)) ? Differs(_made[name], Snapshot(name)) : "it did not reset";
            Check($"M1 {name} refills on the empty server, exactly as first made", diff == "", $"{things} things in it, 3 of 4 taken{(diff == "" ? "" : "; " + diff)}");
            Frames("around that reset");
        }
        var said = new List<string>();
        yield return Command("next", Away, 0, said);
        Check("M2 the commands answer", said.Count == 1 && said[0].Contains("untouched"), Line(said));
        yield return new WaitForSeconds(20f);
        foreach (var name in here) { string diff = Differs(_made[name], Snapshot(name)); Check($"M3 {name} is still the same 20 s later", diff == "", diff); }
        Check("M4 everything is saved with the world", here.All(n => Unsaved(n) == 0));
    }

    private int Unsaved(string name)
    {
        var site = Site(name); var foot = new Resetter.Footprint(site); var found = new List<ZDO>();
        ZDOMan.instance.FindSectorObjects(site.Zone, new SimulationDistance(0, 0, classic: true), found);
        return found.Count(z => !z.Persistent && z != _player && foot.Contains(z.GetPosition(), 0f)
            && ZNetScene.instance.GetPrefab(z.GetPrefab()) is GameObject go && go.GetComponent<ZNetView>().m_persistent);
    }

    /// <summary>Swallows everything except the game's ping, which it answers.</summary>
    private sealed class StandInSocket : ISocket
    {
        private readonly string _host; private readonly Queue<ZPackage> _pongs = new Queue<ZPackage>();
        public StandInSocket(string host) { _host = host; }
        public void Send(ZPackage pkg)
        {
            var read = new ZPackage(pkg.GetArray());
            if (read.Size() != 5 || read.ReadInt() != 0 || !read.ReadBool()) return;
            var pong = new ZPackage(); pong.Write(0); pong.Write(false); pong.SetPos(0); _pongs.Enqueue(pong);
        }
        public ZPackage Recv() => _pongs.Count > 0 ? _pongs.Dequeue() : null;
        public bool GotNewData() => _pongs.Count > 0;
        public bool IsConnected() => true;
        public int GetSendQueueSize() => 0;
        public int GetCurrentSendRate() => 0;
        public bool IsHost() => false;
        public void Dispose() { }
        public void Close() { }
        public string GetEndPointString() => _host;
        public string GetHostName() => _host;
        public void GetAndResetStats(out int totalSent, out int totalRecv) { totalSent = 0; totalRecv = 0; }
        public void GetConnectionQuality(out float localQuality, out float remoteQuality, out int ping, out float outByteSec, out float inByteSec)
        { localQuality = remoteQuality = 1f; ping = 20; outByteSec = inByteSec = 0f; }
        public ISocket Accept() => null;
        public int GetHostPort() => 0;
        public bool Flush() => true;
        public void VersionMatch() { }
    }
}

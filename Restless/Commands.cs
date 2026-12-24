using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace RavenIron.Restless
{
    /// <summary>
    /// Admin console commands, F5:
    ///   restless              the location you are at: whether it resets, and when
    ///   restless 200          every location within 200 m: whether each resets, and when
    ///   restless next         the places due soonest, and what holds any of them back
    ///   restless preview      what a reset here would remove and keep, without doing it
    ///   restless reset        reset the nearest location that can reset (within 40 m of its edge)
    ///   restless reset 200    reset every one within 200 m
    ///   restless protect      this one place never resets; `restless unprotect` undoes it
    ///   restless reload       re-read the server's .cfg now (it also re-reads itself within 3 s of being saved)
    /// The client forwards the verb, the radius and its position; the server checks the adminlist itself.
    /// With no mod on the client, the same commands go through vanilla's `kick` in chat (see Patch_Kick), joined with '-':
    ///   /kick restless   /kick restless-200   /kick restless-next   /kick restless-reset-200   and so on
    /// Every command runs in the Worker, so a big radius never stalls the server; the answer comes when it is done.
    /// </summary>
    internal static class Commands
    {
        private const string CmdRpc = "Restless_Cmd";
        private const string ReplyRpc = "Restless_Reply";
        private const float NearestRange = 40f;
        private const int MaxListed = 25;
        private const int MaxNext = 10;
        private const float BatchSeconds = 0.5f; // between two resets of one command

        internal static void Register(ZRoutedRpc rpc)
        {
            // From a client with the mod (its F5 `restless`): answers go back over Restless_Reply.
            rpc.Register<string, Vector3, float>(CmdRpc, (sender, verb, pos, radius) =>
            {
                _chatSenders.Remove(sender);
                OnCommand(sender, verb, pos, radius);
            });
            _chatSenders.Clear();
            rpc.Register<string>(ReplyRpc, OnReply);
        }

        [HarmonyPatch(typeof(Terminal), nameof(Terminal.InitTerminal))]
        private static class Patch_InitTerminal
        {
            private static void Postfix()
            {
                new Terminal.ConsoleCommand("restless",
                    "Restless (admins only): restless [radius] = what resets here or within radius m | restless next = what is due soonest | restless preview = what a reset here would do | restless reset [radius] = reset the nearest, or all within radius m | restless protect / unprotect = this one place never resets | restless reload = re-read the server's config now",
                    (Terminal.ConsoleEvent)(args =>
                    {
                        if (ZRoutedRpc.instance == null || Player.m_localPlayer == null)
                        {
                            args.Context.AddString("Restless: join a world first.");
                            return;
                        }
                        if (!Rules.ParseCommand(args.Args, out string verb, out float radius, out string error))
                        {
                            args.Context.AddString("Restless: " + error);
                            return;
                        }
                        // The target-less overload routes to the server. (GetServerPeerID is private in the real assembly.)
                        ZRoutedRpc.instance.InvokeRoutedRPC(CmdRpc, verb, Player.m_localPlayer.transform.position, radius);
                    }));
            }
        }

        private static void OnReply(long sender, string text)
        {
            Plugin.Log.LogInfo(text);
            if (Console.instance != null) Console.instance.Print(text);
        }

        private static void Reply(long to, string text)
        {
            if (_chatSenders.Contains(to))
            {
                // A player without the mod: vanilla's own RemotePrint (the F5 console, as `kick` itself answers) and its
                // ShowMessage (top left) for the first line, so it is seen from the chat box too.
                var peer = ZNet.instance != null ? ZNet.instance.GetPeer(to) : null;
                if (peer != null) peer.m_rpc.Invoke("RemotePrint", text);
                int nl = text.IndexOf('\n');
                ZRoutedRpc.instance?.InvokeRoutedRPC(to, "ShowMessage", (int)MessageHud.MessageType.TopLeft,
                    nl < 0 ? text : text.Substring(0, nl) + " (more in F5)");
                return;
            }
            if (ZRoutedRpc.instance != null) ZRoutedRpc.instance.InvokeRoutedRPC(to, ReplyRpc, text);
        }

        // ---- chat commands for players without the mod --------------------------------------------------------------

        /// <summary>Senders whose last command came through chat, so their answers go out through vanilla RPCs.</summary>
        private static readonly HashSet<long> _chatSenders = new HashSet<long>();

        /// <summary>
        /// A vanilla client cannot send the server any text a mod could read, except through its admin commands. `kick`
        /// carries one word (args[1]) to ZNet.RPC_Kick on the server, and is allowed in chat. So `/kick restless-reset-200`
        /// reaches us with no client mod; any other word is left to vanilla. The server checks the admin list itself.
        /// </summary>
        [HarmonyPatch(typeof(ZNet), "RPC_Kick")]
        private static class Patch_Kick
        {
            [HarmonyPriority(Priority.Low)]
            private static bool Prefix(ZRpc rpc, string user, bool __runOriginal)
            {
                if (!__runOriginal) return false;
                if (!Rules.ParseChatWord(user, out string verb, out float radius, out string error)) return true;
                try
                {
                    ZNetPeer peer = null;
                    foreach (var p in ZNet.instance.GetPeers()) if (p.m_rpc == rpc) { peer = p; break; }
                    if (peer == null) return false;
                    _chatSenders.Add(peer.m_uid);
                    Plugin.Log.LogInfo($"{peer.m_playerName} sent `{user}` through chat.");
                    if (error != null) { Reply(peer.m_uid, "Restless: " + error); return false; }
                    var zdo = ZDOMan.instance?.GetZDO(peer.m_characterID);
                    Vector3 pos = zdo != null ? zdo.GetPosition() : peer.m_refPos;
                    OnCommand(peer.m_uid, verb, pos, radius);
                    // `/kick restless reset 200` arrives as just "restless" (kick sends one word): show how to join them.
                    if (string.Equals(user.Trim(), "restless", StringComparison.OrdinalIgnoreCase))
                        peer.m_rpc.Invoke("RemotePrint", "Restless: " + Rules.ChatUsage + " (join the words with -)");
                }
                catch (Exception e) { Plugin.Log.LogError($"chat command `{user}` failed: {e}"); }
                return false; // ours: never let vanilla try to kick a player called "restless"
            }
        }

        private static void OnCommand(long sender, string verb, Vector3 pos, float radius)
        {
            if (ZNet.instance == null || !ZNet.instance.IsServer()) return;
            if (!IsAdmin(sender)) { Reply(sender, "Restless: admins only."); return; }
            if (verb == "reload") { Reply(sender, "Restless: " + ConfigWatch.ReloadFile("restless reload")); return; }
            if (!Director.Ready) { Reply(sender, "Restless: the world is still loading."); return; }
            Worker.Run($"`restless {verb}`", Handle(sender, verb, pos, Mathf.Clamp(radius, 0f, Rules.MaxCommandRadius)), first: true,
                onError: e => Reply(sender, "Restless: that failed on the server: " + e.Message));
        }

        private static bool IsAdmin(long sender)
        {
            // ZRoutedRpc's own id is private; ZNet sets it to the ZDOMan session id.
            if (sender == ZDOMan.GetSessionID()) return !ZNet.instance.IsDedicated(); // the host or single player
            var peer = ZNet.instance.GetPeer(sender);
            return peer != null && ZNet.instance.IsAdmin(peer.m_socket.GetHostName());
        }

        private static IEnumerator Handle(long sender, string verb, Vector3 pos, float radius)
        {
            void Say(string text) => Reply(sender, "Restless: " + text);

            if (verb == "next") { yield return Next(Say); yield break; }

            var sites = new List<Resetter.Site>();
            yield return Within(pos, radius > 0f ? radius : 0f, sites);

            if (radius > 0f)
            {
                if (sites.Count == 0) { Say($"no generated location within {radius:0} m."); yield break; }
                if (verb != "reset")
                {
                    var sb = new StringBuilder($"{sites.Count} location(s) within {radius:0} m:");
                    for (int i = 0; i < sites.Count && i < MaxListed; i++)
                    {
                        sb.Append("\n  ").Append(StatusLine(sites[i]));
                        yield return null;
                    }
                    if (sites.Count > MaxListed) sb.Append($"\n  ...and {sites.Count - MaxListed} more.");
                    Say(sb.ToString());
                    yield break;
                }
                var able = sites.FindAll(s => Resetter.Eligible(s.Kind, out _) == true);
                if (able.Count == 0) { Say($"nothing within {radius:0} m resets."); yield break; }
                Say($"resetting {able.Count} location(s) within {radius:0} m, one after another. A summary follows.");
                yield return ResetAll(able, Say);
                yield break;
            }

            // The nearest one. For a reset or a preview, locations that never reset are passed over, so a ruin next door cannot win.
            bool needsAble = verb == "reset" || verb == "preview" || verb == "protect";
            var site = Nearest(pos, sites, needsAble);
            if (site == null)
            {
                Say(needsAble ? $"no location that resets within {NearestRange:0} m of you." : $"no generated location within {NearestRange:0} m of you.");
                yield break;
            }
            switch (verb)
            {
                case "reset": yield return ResetOne(site, Say); break;
                case "preview": yield return Preview(site, Say); break;
                case "protect": Say(Protect(site, true)); break;
                case "unprotect": Say(Protect(site, false)); break;
                default: Say(StatusLine(site)); break;
            }
        }

        private static string Where(Resetter.Site site) => $"{site.Name} in zone {site.Zone}";

        private static string StatusLine(Resetter.Site site)
        {
            string where = Where(site);
            bool? eligible = Resetter.Eligible(site.Kind, out string why);
            if (eligible == null) return $"{where}: its prefab could not be read.";
            if (eligible == false) return $"{where} never resets: {why}.";
            double? left = Director.DaysLeft(site, out string waits);
            if (left == null) return $"{where} resets ({why}), but is not counting: {waits}.";
            double since = Rules.DaysSince(Resetter.GetStamp(site), Plugin.Now, Plugin.DayLength);
            return $"{where} resets ({why}): last visit {since:0.0} days ago, " + (left > 0 ? $"due in {left:0.0} days." : "due now.");
        }

        private static string Protect(Resetter.Site site, bool on)
        {
            var state = Resetter.GetState(site);
            bool was = (state & Resetter.State.Protected) != 0;
            if (was == on) return $"{Where(site)} {(on ? "is protected already" : "was not protected")}.";
            Resetter.SetState(site.Proxy, on ? state | Resetter.State.Protected : state & ~Resetter.State.Protected);
            Plugin.Log.LogInfo($"{Where(site)} is {(on ? "protected" : "no longer protected")} (admin).");
            return on ? $"{Where(site)} is protected: it never resets until `restless unprotect`." : $"{Where(site)} is no longer protected.";
        }

        // ---- looking ahead --------------------------------------------------------------------------------------------

        private static IEnumerator Next(Action<string> say)
        {
            var counting = new List<KeyValuePair<double, Resetter.Site>>();
            int fresh = 0, guarded = 0;
            foreach (var zone in new List<Vector2s>(ZoneSystem.instance.m_locationInstances.Keys))
            {
                if (!ZoneSystem.instance.m_locationInstances.TryGetValue(zone, out var inst) || !inst.m_placed || inst.m_location == null) continue;
                if (Resetter.Eligible(Shapes.KindOf(inst.m_location), out _) != true) continue;
                var site = Resetter.FindSite(zone);
                yield return null;
                if (site == null) continue;
                if (Director.DaysLeft(site, out _) is double left) counting.Add(new KeyValuePair<double, Resetter.Site>(left, site));
                else if (Resetter.Has(site, Resetter.State.Protected)) guarded++;
                else if (Resetter.Has(site, Resetter.State.Fresh)) fresh++;
            }
            counting.Sort((a, b) => a.Key.CompareTo(b.Key));
            var sb = new StringBuilder($"{counting.Count} place(s) counting, {fresh} untouched, {guarded} protected.");
            for (int i = 0; i < counting.Count && i < MaxNext; i++)
            {
                var site = counting[i].Value;
                Vector3 p = site.Pos;
                sb.Append($"\n  {site.Name} at ({p.x:0}, {p.z:0}): {(counting[i].Key > 0 ? $"in {counting[i].Key:0.0} days" : "due now")}");
                var holds = new List<string>();
                yield return Holds(site, holds, null);
                if (holds.Count > 0) sb.Append("; waits, " + string.Join(" and ", holds.ToArray()));
            }
            say(sb.ToString());
        }

        /// <summary>Everything that would hold a reset of this place back right now, in words.</summary>
        private static IEnumerator Holds(Resetter.Site site, List<string> holds, Resetter.Survey into)
        {
            var survey = into ?? new Resetter.Survey();
            using (var held = new HeldPrefab(site.Kind))
            {
                if (site.Shape.Shape == Shape.GroundGenerator && !site.Shape.RoomsRead)
                {
                    yield return held.Load(withRooms: true);
                    if (held.Ready) yield return Shapes.ReadRooms(site.Kind, held);
                }
            }
            yield return Resetter.LookOver(site, survey);
            if (Director.Blocker(site, Plugin.SafeDistance.Value) is string who) holds.Add($"{who} is close by");
            if (survey.IsBase && Plugin.SkipIfPlayerBuilt.Value) holds.Add($"players have a base there ({survey.BuiltPieces} pieces)");
            if (survey.Gravestones > 0 && Rules.GravestoneHolds(Resetter.GetStamp(site), Plugin.Now, Director.DaysFor(site), Plugin.DayLength))
                holds.Add("a player's gravestone is there");
        }

        private static IEnumerator Preview(Resetter.Site site, Action<string> say)
        {
            var holds = new List<string>();
            var survey = new Resetter.Survey();
            yield return Holds(site, holds, survey);
            say($"{Where(site)}, nothing was changed. A reset would\n  remove {survey.Wipe.Count}: {survey.WipeSummary(12)}\n  keep {survey.Kept}: {survey.KeptSummary(12)}" +
                (holds.Count > 0 ? "\n  Now it would wait: " + string.Join(" and ", holds.ToArray()) + "." : ""));
        }

        // ---- resets on command ----------------------------------------------------------------------------------------

        private static IEnumerator Try(Resetter.Site site, Resetter.Result r)
        {
            if (Resetter.Has(site, Resetter.State.Protected)) { r.Why = "it is protected (restless unprotect)"; yield break; }
            if (Director.Inside(site) is string who) { r.Why = $"{who} is inside it"; yield break; }
            yield return Resetter.Reset(site.Zone, Director.Inside, waitForGravestones: false, r);
            Director.Report(r, "admin");
        }

        private static IEnumerator ResetOne(Resetter.Site site, Action<string> say)
        {
            var r = new Resetter.Result();
            yield return Try(site, r);
            say(r.Done ? $"reset {Where(site)}: removed {r.Survey.Wipe.Count}, kept {r.Survey.Kept}, rebuilt {r.Spawned}." : $"did not reset {Where(site)}: {r.Why}.");
        }

        private static IEnumerator ResetAll(List<Resetter.Site> sites, Action<string> say)
        {
            int done = 0;
            var notes = new List<string>();
            foreach (var site in sites)
            {
                var r = new Resetter.Result();
                yield return Try(site, r);
                if (r.Done) done++; else notes.Add($"skipped {Where(site)}: {r.Why}");
                yield return Worker.Later(BatchSeconds);
            }
            var sb = new StringBuilder($"done. Reset {done}, skipped {notes.Count}.");
            for (int i = 0; i < notes.Count && i < MaxListed; i++) sb.Append("\n  ").Append(notes[i]);
            if (notes.Count > MaxListed) sb.Append($"\n  ...and {notes.Count - MaxListed} more.");
            say(sb.ToString());
        }

        // ---- finding locations ----------------------------------------------------------------------------------------

        /// <summary>
        /// The location closest to the point, within 40 m of its edge, or the dungeon you are standing in.
        /// </summary>
        private static Resetter.Site Nearest(Vector3 pos, List<Resetter.Site> around, bool eligibleOnly)
        {
            Resetter.Site best = null;
            float bestD = float.MaxValue;
            foreach (var site in around)
            {
                if (eligibleOnly && Resetter.Eligible(site.Kind, out _) != true) continue;
                var foot = new Resetter.Footprint(site);
                if (foot.IsInterior(pos))
                {
                    if (foot.Contains(pos, 2f)) return site;
                    continue;
                }
                Vector3 s = site.Pos;
                float d = new Vector2(pos.x - s.x, pos.z - s.z).magnitude - Resetter.Radius(site);
                if (d <= NearestRange && d < bestD) { best = site; bestD = d; }
            }
            return best;
        }

        /// <summary>
        /// Every generated location whose centre is within the radius, nearest first, each kind of them read. Radius 0: the
        /// ones in the 3x3 zones around the point.
        /// </summary>
        private static IEnumerator Within(Vector3 pos, float radius, List<Resetter.Site> into)
        {
            var found = new List<KeyValuePair<float, Vector2s>>();
            Vector2s c = ZoneSystem.GetZone(pos);
            foreach (var kv in ZoneSystem.instance.m_locationInstances)
            {
                if (!kv.Value.m_placed) continue;
                Vector3 p = kv.Value.m_position;
                float d2 = (p.x - pos.x) * (p.x - pos.x) + (p.z - pos.z) * (p.z - pos.z);
                if (radius > 0f ? d2 > radius * radius : Math.Abs(kv.Key.x - c.x) > 1 || Math.Abs(kv.Key.y - c.y) > 1) continue;
                found.Add(new KeyValuePair<float, Vector2s>(d2, kv.Key));
            }
            found.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var f in found)
            {
                yield return null;
                var site = Resetter.FindSite(f.Value);
                if (site == null) continue;
                if (site.Shape == null && Resetter.Eligible(site.Kind, out _) == null) yield return Shapes.Read(site.Kind);
                into.Add(site);
            }
        }
    }
}

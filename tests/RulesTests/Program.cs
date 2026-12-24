using System;
using RavenIron.Restless;

int failed = 0, passed = 0;
void Check(string name, bool ok) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }

const double Day = 1200;
// Unstamped never due: the count starts at first sight, not at world creation.
Check("unstamped is never due", !Rules.IsDue(Rules.Unstamped, 1e9, 30, Day));
Check("just under the interval is not due", !Rules.IsDue(1000, 1000 + 30 * Day - 1, 30, Day));
Check("exactly the interval is due", Rules.IsDue(1000, 1000 + 30 * Day, 30, Day));
Check("a stamp from the future is not due", !Rules.IsDue(50000, 1000, 30, Day));
Check("zero interval never fires", !Rules.IsDue(1000, 1e9, 0, Day));
Check("zero day length never fires", !Rules.IsDue(1000, 1e9, 30, 0));
Check("days since", Math.Abs(Rules.DaysSince(1000, 1000 + 2.5 * Day, Day) - 2.5) < 1e-9);
Check("days since a future stamp is 0", Rules.DaysSince(5000, 1000, Day) == 0);
Check("stamp at time zero is not 'unstamped'", Rules.Stamp(0) != Rules.Unstamped);
Check("stamp floors", Rules.Stamp(1234.9) == 1234);
var set = Rules.ParseList(" Crypt2 ,, troll_cave ,");
Check("list trims and drops blanks", set.Count == 2 && set.Contains("Crypt2") && set.Contains("troll_cave"));
Check("list is case-insensitive", set.Contains("crypt2"));
Check("empty list", Rules.ParseList("").Count == 0 && Rules.ParseList(null).Count == 0);
var defaults = Rules.ParseList(Rules.DefaultExclude);
foreach (var must in new[] { "Hildir_crypt", "Hildir_cave", "Hildir_plainsfortress" })
    Check("default exclude has " + must, defaults.Contains(must));
Check("the Queen's lair resets by default", !defaults.Contains("Mistlands_DvergrBossEntrance1"));

var inc = Rules.ParseList(Rules.DefaultInclude);
Check("default include is fuling villages, charred fortresses, troll caves",
    inc.Count == 3 && inc.Contains("GoblinCamp2") && inc.Contains("CharredFortress") && inc.Contains("TrollCave02"));
Check("nothing is both included and excluded by default", !inc.Overlaps(defaults));

// The console command: an optional "reset" and an optional radius, in either order.
bool P(string line, out bool reset, out float radius, out string err)
{
    bool ok = Rules.ParseCommand(line.Split(' '), out string verb, out radius, out err);
    reset = verb == "reset";
    return ok;
}
Check("bare command: status, nearest", P("restless", out var rs, out var rr, out _) && !rs && rr == 0);
Check("reset alone", P("restless reset", out rs, out rr, out _) && rs && rr == 0);
Check("radius alone lists", P("restless 200", out rs, out rr, out _) && !rs && rr == 200);
Check("reset with radius", P("restless reset 150", out rs, out rr, out _) && rs && rr == 150);
Check("radius before reset", P("restless 150 reset", out rs, out rr, out _) && rs && rr == 150);
Check("RESET is case-insensitive", P("restless RESET", out rs, out _, out _) && rs);
Check("decimal radius, invariant culture", P("restless reset 12.5", out _, out rr, out _) && rr == 12.5f);
Check("a radius over the cap is refused", !P("restless reset 6000", out _, out _, out var e1) && e1.Contains("5000"));
Check("zero radius is refused", !P("restless reset 0", out _, out _, out _));
Check("negative radius is refused", !P("restless reset -5", out _, out _, out _));
Check("junk is refused with usage", !P("restless banana", out _, out _, out var e2) && e2.StartsWith("usage"));

// Chat: the one word vanilla's `kick` carries to the server.
bool W(string word, out string verb, out float radius, out string err) => Rules.ParseChatWord(word, out verb, out radius, out err);
Check("chat: bare restless is a status", W("restless", out var v1, out var r1, out var c1) && v1 == "status" && r1 == 0 && c1 == null);
Check("chat: restless-200 is a status within 200", W("restless-200", out var v2, out var r2, out _) && v2 == "status" && r2 == 200);
Check("chat: restless-reset", W("restless-reset", out var v3, out var r3, out _) && v3 == "reset" && r3 == 0);
Check("chat: restless-reset-200, any case", W("Restless-RESET-200", out var v4, out var r4, out _) && v4 == "reset" && r4 == 200);
Check("chat: colon works too", W("restless:reset:50", out var v5, out var r5, out _) && v5 == "reset" && r5 == 50);
Check("chat: reload", W("restless-reload", out var v6, out _, out var c6) && v6 == "reload" && c6 == null);
Check("chat: a player's name is left to vanilla", !W("restlessbob", out _, out _, out _) && !W("Bob", out _, out _, out _) && !W(null, out _, out _, out _));
Check("chat: junk is ours, with the chat usage", W("restless-banana", out _, out _, out var c7) && c7 == Rules.ChatUsage);
Check("chat: too big a radius is ours, with the limit", W("restless-reset-99999", out _, out _, out var c8) && c8 != null && c8.Contains("at most"));

// OreMines resets its own mines: every one of its 14 location names, and nothing else.
foreach (var mine in new[] { "BOM_FlintMine01", "BOM_FlintMine02", "BOM_CopperMine01", "BOM_CopperMine02", "BOM_TinMine01",
    "BOM_TinMine02", "BOM_CoalMine01", "BOM_CoalMine02", "BOM_IronMine01", "BOM_IronMine02", "BOM_SilverMine01",
    "BOM_SilverMine02", "BOM_BlackMetalMine01", "BOM_BlackMetalMine02", "BOM_FlametalMine01", "BOM_FlametalMine02" })
    Check("OreMines owns " + mine, Rules.ResetByAnotherMod(mine) == "OreMines");
Check("vanilla locations are nobody else's", Rules.ResetByAnotherMod("Crypt3") == null && Rules.ResetByAnotherMod("TrollCave02") == null
    && Rules.ResetByAnotherMod("Mistlands_DvergrBossEntrance1") == null && Rules.ResetByAnotherMod(null) == null);
Check("a BOM_ name without Mine is not a mine", Rules.ResetByAnotherMod("BOM_EikthyrKey") == null);

// 0.3.0
foreach (var verb in new[] { "next", "preview", "protect", "unprotect", "reload" })
{
    Check($"console: {verb}", Rules.ParseCommand(new[] { "restless", verb.ToUpperInvariant() }, out var got, out var rad, out _) && got == verb && rad == 0);
    Check($"console: {verb} refuses a radius", !Rules.ParseCommand(new[] { "restless", verb, "50" }, out _, out _, out var why) && why.Contains(verb));
    Check($"chat: {verb}", W("restless-" + verb, out var cv, out _, out var ce) && cv == verb && ce == null);
    Check($"usage names {verb}", Rules.ConsoleUsage.Contains(verb) && Rules.ChatUsage.Contains(verb));
}
Check("two verbs are refused", !P("restless reset next", out _, out _, out _));

double lo = 9, hi = 0, sum = 0; var kinds = new System.Collections.Generic.HashSet<int>(); int n = 0;
for (int x = -80; x <= 80; x++) for (int y = -80; y <= 80; y++)
{
    double f = Rules.ShiftFactor(x, y, 12345, 15);
    lo = Math.Min(lo, f); hi = Math.Max(hi, f); sum += f; n++; kinds.Add((int)(f * 1000));
}
Check($"shift stays within 15% ({lo:0.000} to {hi:0.000})", lo >= 0.85 && hi <= 1.15);
Check("shift uses the whole range", lo < 0.855 && hi > 1.145 && kinds.Count > 290);
Check("shift is even on average", Math.Abs(sum / n - 1) < 0.005);
Check("shift is the same every time", Rules.ShiftFactor(-6, 29, 7, 15) == Rules.ShiftFactor(-6, 29, 7, 15));
Check("shift differs between neighbours", Math.Abs(Rules.ShiftFactor(-6, 29, 7, 15) - Rules.ShiftFactor(-7, 29, 7, 15)) > 1e-6);
Check("shift 0 is none", Rules.ShiftFactor(3, 4, 5, 0) == 1);

var dd = Rules.ParseDays(" GoblinCamp2:15, Queen : 60.5 ,, broken, x:0, y:abc, :5", out var bad);
Check("days per place are read", dd.Count == 2 && dd["goblincamp2"] == 15 && dd["Queen"] == 60.5);
Check("days per place name what they could not read", bad.Count == 4);
Check("no days per place", Rules.ParseDays("", out var none).Count == 0 && none.Count == 0 && Rules.ParseDays(null, out _).Count == 0);

Check("a gravestone holds a place that has just come due", Rules.GravestoneHolds(1000, 1000 + 30 * Day, 30, Day));
Check("a gravestone holds for at most one more count", !Rules.GravestoneHolds(1000, 1000 + 60 * Day, 30, Day));
Check("a torch or two is no base", !Rules.IsBase(2, 0, 10) && !Rules.IsBase(10, 0, 10));
Check("eleven pieces are a base", Rules.IsBase(11, 0, 10));
Check("one bed is a base", Rules.IsBase(1, 1, 10));
Check("limit 0: any piece is a base, none is not", Rules.IsBase(1, 0, 0) && !Rules.IsBase(0, 0, 0));

Console.WriteLine($"{passed}/{passed + failed} passed");
return failed == 0 ? 0 : 1;

using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using ServerSync;
using UnityEngine;

namespace RavenIron.Restless
{
    /// <summary>
    /// Restless: dungeons reset. Burial chambers, sunken crypts, caves and mines go back to how the world first made
    /// them once enough in-game days have passed since somebody was last in them, when nobody is around to notice.
    /// Outdoor locations reset only when named in Include (default: fuling villages, charred fortresses, troll caves).
    ///
    /// All the work is on the server, in one coroutine that takes a few milliseconds a frame (Worker). Players need
    /// nothing; an admin who has the DLL gets the `restless` command in F5. Settings are the server's: ServerSync sends
    /// them to anybody who has the mod and locks them there, and a player without it can still join.
    /// </summary>
    [BepInPlugin(Guid, "Restless", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.raveniron.restless";
        public const string Version = "0.3.1";
        internal static ManualLogSource Log;

        // ModRequired stays false: a client without Restless is welcome. One that has it must be 0.3.0 or newer.
        private static readonly ConfigSync Sync = new ConfigSync(Guid)
        {
            DisplayName = "Restless", CurrentVersion = Version, MinimumRequiredVersion = "0.3.0", ModRequired = false
        };

        internal static ConfigEntry<bool> LockConfiguration, Enabled, SkipIfPlayerBuilt, KeepDroppedItems, Rumours, VerboseLogging;
        internal static ConfigEntry<float> ResetAfterDays, TriggerDistance, SafeDistance, QuietDistance, SpreadPercent, MinSecondsBetweenResets, MsPerFrame;
        internal static ConfigEntry<int> SmallBuildLimit;
        internal static ConfigEntry<string> Exclude, Include, DaysPerPlace, DungeonRumours, OutdoorRumours;

        private ZRoutedRpc _rpcFor;
        private readonly List<ConfigEntryBase> _entries = new List<ConfigEntryBase>();

        private void Awake()
        {
            Log = Logger;
            LockConfiguration = Bind("1 - General", "LockConfiguration", true,
                "The server's settings apply to everybody who has the mod, and only its admins can change them.");
            Sync.AddLockingConfigEntry(LockConfiguration);
            Enabled = Bind("1 - General", "Enabled", true,
                "Master switch.");
            ResetAfterDays = Bind("1 - General", "ResetAfterDays", 30f,
                "In-game days after its last visit until a place resets. World time stops while the server is empty, " +
                "so this counts days somebody was online. A place nobody has been in since it was last fresh does not reset.",
                new AcceptableValueRange<float>(0.1f, 1000f));
            DaysPerPlace = Bind("1 - General", "DaysPerPlace", "",
                "Kinds of place with their own number of days, comma separated, as name:days. Everything else uses ResetAfterDays. " +
                "Example: GoblinCamp2:15, Mistlands_DvergrBossEntrance1:60. `restless` in the console names the place you are standing at.");
            SpreadPercent = Bind("1 - General", "SpreadPercent", 15f,
                "Each place's days are shifted by up to this many percent, up or down, always the same for the same place, " +
                "so a whole neighbourhood does not reset at once. 0: no shift.", new AcceptableValueRange<float>(0f, 50f));
            QuietDistance = Bind("1 - General", "QuietDistance", 500f,
                "A due place resets while no player is this close to it (metres, across the ground), and at any time while the server is empty.",
                new AcceptableValueRange<float>(100f, 5000f));
            TriggerDistance = Bind("1 - General", "TriggerDistance", 300f,
                "The last resort: a place that is still due resets when a player comes this close. Also how near a player must come " +
                "for the count of a place Restless has never seen to start.", new AcceptableValueRange<float>(50f, 1000f));
            SafeDistance = Bind("1 - General", "SafeDistance", 100f,
                "...but never while any player is this close to its edge, or inside its dungeon.", new AcceptableValueRange<float>(0f, 500f));
            Include = Bind("1 - General", "Include", Rules.DefaultInclude,
                "Outdoor locations that reset too, comma separated (dungeons always do). Default: fuling villages (GoblinCamp2), " +
                "charred fortresses (CharredFortress) and troll caves (TrollCave02). `restless` in the console names the location you are standing at.");

            SkipIfPlayerBuilt = Bind("2 - Protection", "SkipIfPlayerBuilt", true,
                "Leave a place alone (and check again after another count) when players have a base in it: a bed, ward, portal or chest, " +
                "or more than SmallBuildLimit pieces. Off: reset it anyway; player pieces are never deleted either way, but the " +
                "location's own walls come back around them.");
            SmallBuildLimit = Bind("2 - Protection", "SmallBuildLimit", 10,
                "Up to this many player-built pieces do not hold a reset back; they stay standing. A bed, ward, portal or chest always does. " +
                "0: any single piece holds it back.", new AcceptableValueRange<int>(0, 500));
            KeepDroppedItems = Bind("2 - Protection", "KeepDroppedItems", true,
                "Items lying on the ground inside a location survive its reset. Off: they are wiped with it.");
            Exclude = Bind("2 - Protection", "Exclude", Rules.DefaultExclude,
                "Location names that never reset, comma separated; wins over Include. To protect a single place, stand at it and use `restless protect`.");

            MsPerFrame = Bind("4 - Performance", "MsPerFrame", 4f,
                "How many milliseconds of a frame Restless may use for its own work. It carries on in the next frame where it stopped. " +
                "Lower is smoother and slower. One step, the game's own rebuild, can take longer than this.", new AcceptableValueRange<float>(0.5f, 30f));
            MinSecondsBetweenResets = Bind("4 - Performance", "MinSecondsBetweenResets", 30f,
                "While players are online, at least this many seconds pass between two resets.", new AcceptableValueRange<float>(1f, 3600f));

            Rumours = Bind("5 - Rumours", "Rumours", false,
                "Once a place has filled up again, the next players to come near see a short line at the top left. They need no mod for it.");
            DungeonRumours = Bind("5 - Rumours", "DungeonRumours", Rules.DefaultDungeonRumours,
                "The lines for places with an inside, separated by |. One is picked each time.");
            OutdoorRumours = Bind("5 - Rumours", "OutdoorRumours", Rules.DefaultOutdoorRumours,
                "The lines for outdoor places, separated by |. One is picked each time.");

            VerboseLogging = Bind("3 - Debug", "VerboseLogging", false,
                "Log every place as it is first seen or visited, and what every reset kept.");

            ConfigWatch.Init(Config, _entries.ToArray());
            // Restless's own patches only: ServerSync, compiled into this DLL, applies its own.
            var harmony = new Harmony(Guid);
            foreach (var t in typeof(Plugin).Assembly.GetTypes())
                if (t.Namespace == typeof(Plugin).Namespace) harmony.CreateClassProcessor(t).Patch();
            Log.LogInfo($"Restless {Version} loaded.");
        }

        private ConfigEntry<T> Bind<T>(string section, string key, T value, string text, AcceptableValueBase range = null)
        {
            var e = Config.Bind(section, key, value, new ConfigDescription(text, range));
            Sync.AddConfigEntry(e);
            _entries.Add(e);
            return e;
        }

        private void Start() => StartCoroutine(Worker.Loop());

        private void Update()
        {
            try
            {
                if (ZRoutedRpc.instance != _rpcFor)
                {
                    // A world opened or closed: nothing from the last one may live on.
                    _rpcFor = ZRoutedRpc.instance;
                    Worker.Clear();
                    Shapes.Clear();
                    Resetter.Clear();
                    Director.Clear();
                    if (_rpcFor != null) Commands.Register(_rpcFor);
                }
                ConfigWatch.Tick(Time.deltaTime);
                Director.Tick();
            }
            catch (Exception e)
            {
                Log.LogError($"Update failed: {e}");
            }
        }

        // ---- settings that are lists, read once per edit ----------------------------------------------------------------

        private static HashSet<string> _exclude = new HashSet<string>(), _include = new HashSet<string>();
        private static string _excludeFrom, _includeFrom, _daysFrom;
        private static Dictionary<string, double> _days = new Dictionary<string, double>();

        internal static bool IsExcluded(string name)
        {
            if (_excludeFrom != Exclude.Value) { _exclude = Rules.ParseList(Exclude.Value); _excludeFrom = Exclude.Value; }
            return _exclude.Contains(name);
        }

        internal static bool IsIncluded(string name)
        {
            if (_includeFrom != Include.Value) { _include = Rules.ParseList(Include.Value); _includeFrom = Include.Value; }
            return _include.Contains(name);
        }

        internal static double DaysForKind(string name)
        {
            if (_daysFrom != DaysPerPlace.Value)
            {
                _daysFrom = DaysPerPlace.Value;
                _days = Rules.ParseDays(_daysFrom, out var bad);
                if (bad.Count > 0) Log.LogWarning($"DaysPerPlace: could not read {string.Join(", ", bad.ToArray())}. Write name:days, with 0.1 to 1000 days.");
            }
            return _days.TryGetValue(name, out var d) ? d : ResetAfterDays.Value;
        }

        internal static string RumourFor(bool inside)
        {
            var lines = (inside ? DungeonRumours : OutdoorRumours).Value.Split('|').Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();
            return lines.Length == 0 ? "" : lines[UnityEngine.Random.Range(0, lines.Length)];
        }

        internal static double Now => ZNet.instance.GetTimeSeconds();
        internal static double DayLength => Math.Max(1, EnvMan.instance.m_dayLengthSec);
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using SoftReferenceableAssets;
using UnityEngine;

namespace RavenIron.Restless
{
    internal enum Shape { Plain, Interior, GroundGenerator }

    /// <summary>What a location's prefab looks like, read once per kind and server run.</summary>
    internal sealed class LocationShape
    {
        /// <summary>Every networked prefab the location can place: its own children and, for a ground generator, every room's.</summary>
        public readonly HashSet<int> Prefabs = new HashSet<int>();
        public Shape Shape;
        public Vector3 DungeonSize;
        /// <summary>How far from its centre the location's own above-ground objects reach (a troll cave runs back into the hill).</summary>
        public float Reach;
        /// <summary>
        /// How far from its centre the location's objects placed high above it reach, or -1 for none. A troll cave
        /// (TrollCave02) has no DungeonGenerator but builds its interior 5000 m up, like a dungeon: its spawner, chests
        /// and pickables sit there. Seen in testing: those were never swept, so each reset stacked another copy.
        /// </summary>
        public float HighReach = -1f;
        /// <summary>A ground camp's rooms are read just before its first reset, never for a camp that does not reset (0.3.0).</summary>
        public bool RoomsRead;

        /// <summary>Its inside is somewhere else, high above the door: a dungeon, or a troll cave.</summary>
        public bool HasInside => Shape == Shape.Interior || HighReach >= 0f;
    }

    /// <summary>One kind of location, with the things that are slow to look up kept beside it.</summary>
    internal sealed class Kind
    {
        public ZoneSystem.ZoneLocation Location;
        public string Name;
        public int Hash;
        /// <summary>Null until it has been read.</summary>
        public LocationShape Shape;
        public bool Queued, Logged;
        public int Failures;
    }

    /// <summary>
    /// Reads what each kind of location looks like. Since 0.3.0 the prefabs come through the game's own background loader
    /// (SoftReference.LoadAsync, as ZoneSystem.LocationPrefabLoadData uses it) and are looked through a little per frame.
    /// Before that every kind in reach was loaded in one go, up to 2.6 s of standstill after a restart.
    /// </summary>
    internal static class Shapes
    {
        private static readonly Dictionary<ZoneSystem.ZoneLocation, Kind> Kinds = new Dictionary<ZoneSystem.ZoneLocation, Kind>();
        private static readonly Queue<Kind> Wanted = new Queue<Kind>();
        private static bool _reading;
        private const int MaxFailures = 3;

        internal static void Clear()
        {
            Kinds.Clear();
            Wanted.Clear();
            _reading = false;
        }

        internal static Kind KindOf(ZoneSystem.ZoneLocation loc)
        {
            if (Kinds.TryGetValue(loc, out var k)) return k;
            k = new Kind { Location = loc, Name = PrefabNames.Of(loc.m_prefab) };
            k.Hash = k.Name.GetStableHashCode();
            Kinds[loc] = k;
            return k;
        }

        /// <summary>Have this kind read when its turn comes. One kind is read at a time.</summary>
        internal static void Want(Kind kind)
        {
            if (kind.Shape != null || kind.Queued || kind.Failures >= MaxFailures) return;
            kind.Queued = true;
            Wanted.Enqueue(kind);
            if (_reading) return;
            _reading = true;
            Worker.Run("Reading locations", ReadWanted(), onError: _ => _reading = false);
        }

        internal static bool NothingWanted => Wanted.Count == 0 && !_reading;

        private static IEnumerator ReadWanted()
        {
            while (Wanted.Count > 0)
            {
                var kind = Wanted.Dequeue();
                yield return Read(kind);
                yield return Worker.Later(0.2f);
            }
            _reading = false;
        }

        /// <summary>Reads one kind now, waiting for the background loader. Its Shape is still null after a failure.</summary>
        internal static IEnumerator Read(Kind kind)
        {
            if (kind.Shape != null) yield break;
            using (var held = new HeldPrefab(kind))
            {
                yield return held.Load(withRooms: false);
                if (held.Ready) yield return ReadFrom(kind, held);
            }
            kind.Queued = false;
            if (kind.Shape == null)
            {
                kind.Failures++;
                Plugin.Log.LogWarning($"Could not read {kind.Name}{(kind.Failures >= MaxFailures ? "; giving up on it until the next start" : ", will try again")}.");
            }
        }

        internal static IEnumerator ReadFrom(Kind kind, HeldPrefab held)
        {
            if (kind.Shape != null) yield break;
            GameObject asset = held.Asset;
            var shape = new LocationShape();
            Vector3 root = asset.transform.position;
            var views = asset.GetComponentsInChildren<ZNetView>(true);
            yield return null;
            foreach (var nv in views)
            {
                shape.Prefabs.Add(Utils.GetPrefabName(nv.gameObject).GetStableHashCode());
                Vector3 d = nv.transform.position - root;
                float flat = new Vector2(d.x, d.z).magnitude + 2f;
                if (d.y < Resetter.InteriorAbove) shape.Reach = Mathf.Max(shape.Reach, flat);
                else shape.HighReach = Mathf.Max(shape.HighReach, flat);
                yield return null;
            }
            var gen = asset.GetComponentInChildren<DungeonGenerator>(true);
            if (gen != null)
            {
                shape.DungeonSize = gen.m_zoneSize;
                shape.Shape = gen.transform.position.y - root.y > Resetter.InteriorAbove ? Shape.Interior : Shape.GroundGenerator;
            }
            kind.Shape = shape;
        }

        /// <summary>
        /// A ground camp's huts are rooms the generator picks: learn every room's (and door's) prefabs, so a reset clears
        /// them even when they look like wild growth. Interior dungeons need no list: their whole box is cleared.
        /// </summary>
        internal static IEnumerator ReadRooms(Kind kind, HeldPrefab held)
        {
            var shape = kind.Shape;
            if (shape.RoomsRead || shape.Shape != Shape.GroundGenerator) yield break;
            var gen = held.Asset.GetComponentInChildren<DungeonGenerator>(true);
            int before = shape.Prefabs.Count;
            foreach (var door in gen.m_doorTypes)
                if (door != null && door.m_prefab != null) AddPrefabs(door.m_prefab, shape.Prefabs);
            yield return null;
            foreach (var room in held.Rooms)
            {
                AddPrefabs(room.Asset, shape.Prefabs);
                yield return null;
            }
            shape.RoomsRead = true;
            Plugin.Log.LogInfo($"{kind.Name}: read {held.Rooms.Length} room prefab(s), {shape.Prefabs.Count - before} prefab(s) its rooms place.");
        }

        private static void AddPrefabs(GameObject from, HashSet<int> into)
        {
            foreach (var nv in from.GetComponentsInChildren<ZNetView>(true))
                into.Add(Utils.GetPrefabName(nv.gameObject).GetStableHashCode());
        }
    }

    /// <summary>
    /// Keeps a location's prefab, and its generator's rooms, in memory for as long as it is needed. While they are held,
    /// vanilla's own Load() calls in SpawnLocation and DungeonGenerator.Generate find them there and cost nothing.
    /// </summary>
    internal sealed class HeldPrefab : IDisposable
    {
        private const float GiveUpSeconds = 60f;

        private readonly Kind _kind;
        private SoftReference<GameObject> _prefab;
        private bool _asked, _failed, _loaded, _disposed;
        private int _roomsLeft;
        internal SoftReference<GameObject>[] Rooms = Array.Empty<SoftReference<GameObject>>();
        private int _roomsAsked;

        internal HeldPrefab(Kind kind) { _kind = kind; _prefab = kind.Location.m_prefab; }

        internal bool Ready { get; private set; }
        internal GameObject Asset => _prefab.Asset;

        internal IEnumerator Load(bool withRooms)
        {
            float giveUp = Time.realtimeSinceStartup + GiveUpSeconds;
            _asked = true;
            _prefab.LoadAsync((_, result) => { _loaded = true; if (result != LoadResult.Succeeded) _failed = true; });
            while (!_loaded)
            {
                if (Time.realtimeSinceStartup > giveUp) yield break;
                yield return Worker.NextFrame;
            }
            if (_failed || _prefab.Asset == null) yield break;

            var gen = withRooms ? _prefab.Asset.GetComponentInChildren<DungeonGenerator>(true) : null;
            if (gen != null)
            {
                Rooms = gen.GetAvailableRoomPrefabs();
                _roomsLeft = Rooms.Length;
                for (; _roomsAsked < Rooms.Length; _roomsAsked++)
                {
                    Rooms[_roomsAsked].LoadAsync((_, result) => { _roomsLeft--; if (result != LoadResult.Succeeded) _failed = true; });
                    yield return null;
                }
                while (_roomsLeft > 0)
                {
                    if (Time.realtimeSinceStartup > giveUp) yield break;
                    yield return Worker.NextFrame;
                }
                if (_failed) yield break;
            }
            Ready = true;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Ready = false;
            // Every LoadAsync took one reference, finished or not (vanilla's LocationPrefabLoadData releases the same way).
            for (int i = 0; i < _roomsAsked; i++) Rooms[i].Release();
            if (_asked) _prefab.Release();
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RavenIron.Restless
{
    /// <summary>
    /// Splits the game's dungeon generator into "where do the rooms go" and "fill the rooms".
    ///
    /// DungeonGenerator.PlaceRoom does both, and filling is nearly all of a rebuild's time (measured: 113 of 118 ms for a
    /// frost cave with 535 objects, in one frame). While Collect is set, PlaceRoom is run in the game's own Client mode,
    /// which places the bare room and creates no objects, and the bookkeeping it skips in that mode is done here. The layout
    /// is therefore the game's. Fill later calls PlaceRoom again, in Ghost mode, for the contents.
    ///
    /// The order does not matter: PlaceRoom seeds the random numbers from the room's position and puts the old state back
    /// (decompile 1.0.32, DungeonGenerator.PlaceRoom), so every room is filled the same, whenever it is.
    ///
    /// One thing does depend on the whole: SnapToGround. A camp's huts level the ground they stand on, and the game sets
    /// posts and plants down only once every hut stands. By the time a room is filled here the bare huts are gone and the
    /// ground is wild again, so the heights are taken while the layout still stands (MeasureGround) and used in Fill.
    ///
    /// The layout of a dungeon is spread out too, one room at a time (LayOut), by calling the generator's own steps in the
    /// order Generate does. A camp is laid out with stand-ins instead of huts (LayOutCamp): where a hut goes depends only
    /// on the huts' sizes and on the wild ground. The real huts are needed for the height of the finished ground alone, and
    /// only those that level it.
    ///
    /// Another mod that has patched the generator (Expand World Data does) may count on it running in one go. Then nothing
    /// is split: see Splittable.
    /// </summary>
    internal static class RoomByRoom
    {
        internal sealed class Room
        {
            public DungeonGenerator Generator;
            public DungeonDB.RoomData Data;
            public Vector3 Pos;
            public Quaternion Rot;
            /// <summary>Where this room's ground-hugging objects stand, and how high the finished ground is there.</summary>
            public List<KeyValuePair<Vector3, float>> Ground;
        }

        /// <summary>A dungeon whose Generate was put off, to be laid out over the next frames.</summary>
        internal sealed class Dungeon
        {
            public DungeonGenerator Generator;
            public int Seed;
            public UnityEngine.Random.State Random;
            // The generator keeps its rooms in static lists, which a dungeon the game generates between two of our frames
            // would share. They are swapped in for each step and out again after it.
            public readonly List<global::Room> Placed = new List<global::Room>();
            public readonly List<RoomConnection> Open = new List<RoomConnection>(), Doors = new List<RoomConnection>();
        }

        internal static List<Room> Collect;
        internal static List<Dungeon> PutOff;
        /// <summary>Whether camps are put off as well as dungeons.</summary>
        internal static bool PutOffCamps;
        private static bool _standIns;

        private static readonly HashSet<string> Named = new HashSet<string>();

        /// <summary>Has any other mod patched the generator, or changed how a location is spawned? Asked before every rebuild.</summary>
        internal static bool Splittable()
        {
            var others = new HashSet<string>();
            foreach (var m in AccessTools.GetDeclaredMethods(typeof(DungeonGenerator)))
            {
                if (m.Name != "Generate" && m.Name != "GenerateRooms" && m.Name != "GenerateDungeon" && m.Name != "SetupAvailableRooms"
                    && !m.Name.StartsWith("Place")) continue;
                var info = Harmony.GetPatchInfo(m);
                if (info != null) others.UnionWith(info.Owners);
            }
            foreach (var m in AccessTools.GetDeclaredMethods(typeof(ZoneSystem)).Where(m => m.Name == "SpawnLocation"))
            {
                var info = Harmony.GetPatchInfo(m);
                if (info != null) others.UnionWith(info.Prefixes.Concat(info.Transpilers).Select(p => p.owner));
            }
            others.Remove(Plugin.Guid);
            if (others.Count == 0) return true;
            string names = string.Join(", ", others.OrderBy(o => o).ToArray());
            if (Named.Add(names)) Plugin.Log.LogInfo($"Rebuilds run in one go here, because another mod changes how dungeons are made: {names}.");
            return false;
        }

        /// <summary>DungeonGenerator.Generate for a dungeon (decompile 1.0.32), a room at a time. Its rooms' prefabs are held already.</summary>
        internal static IEnumerator LayOut(Dungeon d, Action<Action> build)
        {
            var gen = d.Generator;
            const ZoneSystem.SpawnMode ghost = ZoneSystem.SpawnMode.Ghost;
            void Step(Action step) => build(() =>
            {
                Swap(DungeonGenerator.m_placedRooms, d.Placed); Swap(DungeonGenerator.m_openConnections, d.Open); Swap(DungeonGenerator.m_doorConnections, d.Doors);
                gen.SetupAvailableRooms();
                UnityEngine.Random.state = d.Random;
                try { step(); d.Random = UnityEngine.Random.state; }
                finally { Swap(DungeonGenerator.m_placedRooms, d.Placed); Swap(DungeonGenerator.m_openConnections, d.Open); Swap(DungeonGenerator.m_doorConnections, d.Doors); }
            });

            build(() =>
            {
                gen.m_generatedSeed = d.Seed;
                gen.Clear();
                gen.SetupColliders();
                gen.m_zoneCenter = ZoneSystem.GetZonePos(ZoneSystem.GetZone(gen.transform.position));
                gen.m_zoneCenter.y = gen.transform.position.y - gen.m_originalPosition.y;
                UnityEngine.Random.InitState(d.Seed);
                d.Random = UnityEngine.Random.state;
            });
            Step(() => gen.PlaceStartRoom(ghost));
            yield return null;
            bool enough = false;
            for (int i = 0; i < gen.m_maxRooms && !enough; i++)
            {
                Step(() =>
                {
                    gen.PlaceOneRoom(ghost);
                    enough = gen.CheckRequiredRooms() && DungeonGenerator.m_placedRooms.Count > gen.m_minRooms;
                });
                yield return null;
            }
            Worker.Phase("layout, dead ends");
            Step(() => gen.PlaceEndCaps(ghost));
            yield return null;
            Worker.Phase("layout, doors");
            Step(() =>
            {
                gen.PlaceDoors(ghost);
                gen.Save();
                SnapToGround.SnappAll();
                Object.DestroyImmediate(gen.m_colliderA);
                Object.DestroyImmediate(gen.m_colliderB);
            });
            yield return null;
            Worker.Phase("layout, tidy");
            foreach (var room in d.Placed)
            {
                if (room != null) Object.DestroyImmediate(room.gameObject);
                yield return null;
            }
        }

        /// <summary>
        /// DungeonGenerator.Generate for a camp. <paramref name="rooms"/> is the list that <paramref name="build"/> collects in.
        /// </summary>
        internal static IEnumerator LayOutCamp(Dungeon d, List<Room> rooms, Action<Action> build)
        {
            var gen = d.Generator;
            int first = rooms.Count;
            build(() =>
            {
                gen.m_generatedSeed = d.Seed;
                gen.Clear();
                gen.SetupColliders();
                gen.SetupAvailableRooms();
                gen.m_zoneCenter = ZoneSystem.GetZonePos(ZoneSystem.GetZone(gen.transform.position));
                gen.m_zoneCenter.y = gen.transform.position.y - gen.m_originalPosition.y;
                Forget();
                UnityEngine.Random.InitState(d.Seed);
                _standIns = true;
                try
                {
                    gen.GenerateRooms(ZoneSystem.SpawnMode.Ghost);
                    gen.Save();
                }
                finally
                {
                    _standIns = false;
                    foreach (var room in DungeonGenerator.m_placedRooms) if (room != null) Object.DestroyImmediate(room.gameObject);
                    Object.DestroyImmediate(gen.m_colliderA);
                    Object.DestroyImmediate(gen.m_colliderB);
                    Forget();
                }
            });
            yield return null;

            var mine = rooms.GetRange(first, rooms.Count - first);
            if (!mine.Exists(r => Has<SnapToGround>(r))) yield break;
            Worker.Phase("layout, bare huts");
            var bare = new List<GameObject>();
            foreach (var room in mine)
            {
                if (!Has<TerrainModifier>(room)) continue;
                build(() =>
                {
                    var hut = gen.PlaceRoom(room.Data, room.Pos, room.Rot, null, ZoneSystem.SpawnMode.Client).gameObject;
                    hut.SetActive(false); // what it does to the ground goes on counting
                    bare.Add(hut);
                    ForgetSnappers();
                });
                yield return null;
            }
            Worker.Phase("layout, ground");
            build(() => MeasureGround(mine));
            yield return null;
            Worker.Phase("layout, tidy");
            foreach (var hut in bare)
            {
                if (hut != null) Object.DestroyImmediate(hut);
                yield return null;
            }
            // The rooms are filled on wild ground, as the game does it.
            Heightmap.ForceGenerateAll();
            yield return null;
        }

        private static bool Has<T>(Room room) where T : Component => room.Data.m_prefab.Asset.GetComponentInChildren<T>(true) != null;

        private static void Forget()
        {
            DungeonGenerator.m_placedRooms.Clear();
            DungeonGenerator.m_openConnections.Clear();
            DungeonGenerator.m_doorConnections.Clear();
        }

        private static void ForgetSnappers()
        {
            foreach (var snapper in SnapToGround.m_allSnappers) snapper.m_inList = false;
            SnapToGround.m_allSnappers.Clear();
        }

        private static void Swap<T>(List<T> a, List<T> b)
        {
            var was = a.ToArray();
            a.Clear(); a.AddRange(b);
            b.Clear(); b.AddRange(was);
        }

        [HarmonyPatch(typeof(DungeonGenerator), nameof(DungeonGenerator.Generate), typeof(int), typeof(ZoneSystem.SpawnMode))]
        private static class Patch_Generate
        {
            private static bool Prefix(DungeonGenerator __instance, int seed, ZoneSystem.SpawnMode mode)
            {
                if (PutOff == null || mode != ZoneSystem.SpawnMode.Ghost) return true;
                if (!PutOffCamps && __instance.m_algorithm != DungeonGenerator.Algorithm.Dungeon) return true;
                PutOff.Add(new Dungeon { Generator = __instance, Seed = seed });
                return false;
            }
        }

        internal static void Fill(Room room)
        {
            var gen = room.Generator;
            try
            {
                var made = gen.PlaceRoom(room.Data, room.Pos, room.Rot, null, ZoneSystem.SpawnMode.Ghost);
                if (made != null) Object.Destroy(made.gameObject);
                SetDown(room);
            }
            finally
            {
                DungeonGenerator.m_placedRooms.Clear();
                DungeonGenerator.m_openConnections.Clear();
            }
        }

        /// <summary>SnapToGround.Snap, with the height measured earlier.</summary>
        private static void SetDown(Room room)
        {
            foreach (var snapper in SnapToGround.m_allSnappers)
            {
                snapper.m_inList = false;
                Vector3 p = snapper.transform.position;
                int i = room.Ground == null ? -1 : room.Ground.FindIndex(g => Mathf.Abs(g.Key.x - p.x) < 0.02f && Mathf.Abs(g.Key.z - p.z) < 0.02f);
                if (i < 0) { snapper.Snap(); continue; }
                p.y = room.Ground[i].Value + snapper.m_offset;
                snapper.transform.position = p;
                var view = snapper.GetComponent<ZNetView>();
                if (view != null && view.IsOwner()) view.GetZDO().SetPosition(p);
            }
            SnapToGround.m_allSnappers.Clear();
        }

        /// <summary>Called when the game is about to set things down: every room of the layout stands.</summary>
        private static void MeasureGround(List<Room> rooms)
        {
            bool built = false;
            foreach (var room in rooms)
            {
                if (room.Ground != null) continue;
                room.Ground = new List<KeyValuePair<Vector3, float>>();
                Transform asset = room.Data.m_prefab.Asset.transform;
                Quaternion back = Quaternion.Inverse(asset.rotation);
                foreach (var snapper in asset.GetComponentsInChildren<SnapToGround>(true))
                {
                    if (!built) { Heightmap.ForceGenerateAll(); built = true; }
                    Vector3 p = room.Pos + room.Rot * (back * (snapper.transform.position - asset.position));
                    room.Ground.Add(new KeyValuePair<Vector3, float>(p, ZoneSystem.instance.GetGroundHeight(p)));
                }
            }
        }

        [HarmonyPatch(typeof(SnapToGround), nameof(SnapToGround.SnappAll))]
        private static class Patch_SnappAll
        {
            private static void Prefix() { if (Collect != null) MeasureGround(Collect); }
        }

        [HarmonyPatch(typeof(DungeonGenerator), "PlaceRoom", typeof(DungeonDB.RoomData), typeof(Vector3), typeof(Quaternion),
            typeof(RoomConnection), typeof(ZoneSystem.SpawnMode))]
        private static class Patch_PlaceRoom
        {
            private static bool Prefix(DungeonGenerator __instance, DungeonDB.RoomData roomData, Vector3 pos, Quaternion rot,
                ref ZoneSystem.SpawnMode mode, ref global::Room __result, out bool __state)
            {
                __state = Collect != null && mode == ZoneSystem.SpawnMode.Ghost;
                if (!__state) return true;
                if (!_standIns)
                {
                    mode = ZoneSystem.SpawnMode.Client;
                    return true;
                }
                // All that a camp's layout asks of a hut: its name, its size and where it is.
                var go = new GameObject(roomData.m_prefab.name);
                go.transform.SetParent(__instance.transform, false);
                go.transform.SetPositionAndRotation(pos, rot);
                __result = go.AddComponent<global::Room>();
                __result.m_size = roomData.RoomInPrefab.m_size;
                return false;
            }

            private static void Postfix(DungeonGenerator __instance, DungeonDB.RoomData roomData, Vector3 pos, Quaternion rot,
                RoomConnection fromConnection, bool __state, global::Room __result)
            {
                if (!__state) return;
                // What PlaceRoom does itself in every mode but Client.
                __result.m_placeOrder = fromConnection ? fromConnection.m_placeOrder + 1 : 0;
                DungeonGenerator.m_placedRooms.Add(__result);
                __instance.AddOpenConnections(__result, fromConnection);
                Collect.Add(new Room { Generator = __instance, Data = roomData, Pos = pos, Rot = rot });
            }
        }
    }
}

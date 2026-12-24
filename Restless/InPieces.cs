using System;
using System.Collections.Generic;
using HarmonyLib;
using SoftReferenceableAssets;
using UnityEngine;

namespace RavenIron.Restless
{
    /// <summary>
    /// ZoneSystem.SpawnLocation in Ghost mode (decompile 1.0.32), a few objects at a time. The game makes every object of a
    /// location in one go; for the building over a dvergr mine that was 112 ms on a small server.
    ///
    /// Which of its random parts a location gets is written onto the shared prefab while it spawns. So every step sets the
    /// prefab up again from the same seed, and puts it back at its end: whatever the game does with that prefab in between
    /// finds it as it should be. The random numbers carry on from step to step, as they would in one go.
    /// </summary>
    internal sealed class InPieces
    {
        private readonly ZoneSystem.ZoneLocation _location;
        private readonly int _seed;
        private readonly Vector3 _pos;
        private readonly Quaternion _rot;
        private readonly ZNetView[] _views;
        private readonly RandomObject[] _objects;
        private readonly RandomSpawn[] _spawns;
        private int _next;
        private bool _begun;
        private UnityEngine.Random.State _random;

        internal InPieces(ZoneSystem.ZoneLocation location, int seed, Vector3 pos, Quaternion rot)
        {
            _location = location; _seed = seed; _pos = pos; _rot = rot;
            _views = Utils.GetEnabledComponentsInChildren<ZNetView>(location.m_prefab.Asset);
            _objects = Utils.GetEnabledComponentsInChildren<RandomObject>(location.m_prefab.Asset);
            _spawns = Utils.GetEnabledComponentsInChildren<RandomSpawn>(location.m_prefab.Asset);
        }

        internal bool Done => _next >= _views.Length;

        /// <summary>Not if another mod has a hand in SpawnLocation, of whatever kind: it would never be called.</summary>
        internal static bool Allowed()
        {
            foreach (var m in AccessTools.GetDeclaredMethods(typeof(ZoneSystem)))
            {
                if (m.Name != "SpawnLocation") continue;
                var info = Harmony.GetPatchInfo(m);
                if (info != null && info.Owners.Count > 0) return false;
            }
            return true;
        }

        /// <summary>Makes the next objects, at least one, until <paramref name="enough"/> says stop.</summary>
        internal void Step(List<GameObject> ghosts, Func<bool> enough)
        {
            GameObject asset = _location.m_prefab.Asset;
            var root = asset.transform;
            var location = asset.GetComponent<Location>();
            var generator = location.m_generator;
            var inside = location.m_interiorTransform;
            bool both = generator && inside, custom = both && location.m_useCustomInteriorTransform;
            Vector3 rootPos = root.position, generatorPos = both ? generator.transform.localPosition : Vector3.zero,
                insidePos = both ? inside.localPosition : Vector3.zero;
            Quaternion rootRot = root.rotation, insideRot = both ? inside.localRotation : Quaternion.identity;
            foreach (var s in _spawns) s.Prepare();
            try
            {
                root.position = Vector3.zero;
                root.rotation = Quaternion.identity;
                if (custom)
                {
                    generator.transform.localPosition = Vector3.zero;
                    Vector3 offset = ZoneSystem.GetZonePos(ZoneSystem.GetZone(_pos)) + insidePos + generatorPos - _pos;
                    Vector3 local = (Matrix4x4.Rotate(Quaternion.Inverse(_rot)) * Matrix4x4.Translate(offset)).GetColumn(3);
                    local.y = insidePos.y;
                    inside.localPosition = local;
                    inside.localRotation = Quaternion.Inverse(_rot);
                }
                UnityEngine.Random.InitState(_seed);
                foreach (var s in _spawns) s.Randomize(_pos + _rot * s.transform.position, location);
                foreach (var o in _objects) o.Randomize(_pos + _rot * o.transform.position, location);
                if (_begun) UnityEngine.Random.state = _random;
                _begun = true;

                WearNTear.m_randomInitialDamage = location.m_applyRandomDamage;
                do
                {
                    var view = _views[_next++];
                    if (!view.gameObject.activeSelf) continue;
                    ZNetView.StartGhostInit();
                    var go = UnityEngine.Object.Instantiate(view.gameObject, _pos + _rot * view.transform.position, _rot * view.transform.rotation);
                    ghosts.Add(go);
                    go.HoldReferenceTo(_location.m_prefab);
                    var made = go.GetComponent<DungeonGenerator>();
                    if (made != null)
                    {
                        if (custom) made.m_originalPosition = generatorPos;
                        made.Generate(ZoneSystem.SpawnMode.Ghost);
                    }
                    if (go.GetComponent<WearNTear>()) go.GetComponent<ZNetView>().GetZDO().Set(ZDOVars.s_preSnow, value: true);
                    ZNetView.FinishGhostInit();
                } while (!Done && !enough());
                _random = UnityEngine.Random.state;
            }
            finally
            {
                WearNTear.m_randomInitialDamage = false;
                foreach (var s in _spawns) s.Reset();
                foreach (var o in _objects) o.Reset();
                foreach (var v in _views) v.gameObject.SetActive(true);
                root.position = rootPos;
                root.rotation = rootRot;
                if (custom)
                {
                    generator.transform.localPosition = generatorPos;
                    inside.localPosition = insidePos;
                    inside.localRotation = insideRot;
                }
            }
        }
    }
}

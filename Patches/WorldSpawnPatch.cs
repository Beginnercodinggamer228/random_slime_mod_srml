using System.Collections.Generic;
using System.Linq;
using MonomiPark.SlimeRancher.Regions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RndSlimeMod.Patches
{
    internal static class WorldSpawnPatch
    {
        private const float SpawnWeight = 0.05f;

        public static void Hook()
        {
            SRML.SR.SRCallbacks.OnSaveGameLoaded += OnLoaded;
        }

        private static void OnLoaded(SceneContext context)
        {
            if (SceneManager.GetActiveScene().name != "worldGenerated")
                return;

            try
            {
                Roster.Refresh();

                GameObject prefab = SRSingleton<GameContext>.Instance.LookupDirector.GetPrefab(Ids.RNG_SLIME);
                if (prefab == null)
                    return;

                foreach (DirectedSlimeSpawner spawner in Object.FindObjectsOfType<DirectedSlimeSpawner>())
                {
                    Region region = spawner.GetComponentInParent<Region>(true);
                    if (region == null || !IsTargetZone(region.GetZoneId()))
                        continue;

                    foreach (DirectedActorSpawner.SpawnConstraint constraint in spawner.constraints)
                        AddToConstraint(constraint, prefab);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[RndSlimeMod] Spawn setup failed: " + e);
            }
        }

        private static bool IsTargetZone(ZoneDirector.Zone zone)
        {
            return zone == ZoneDirector.Zone.RUINS || zone == ZoneDirector.Zone.DESERT;
        }

        private static void AddToConstraint(DirectedActorSpawner.SpawnConstraint constraint, GameObject prefab)
        {
            if (constraint.slimeset == null)
                return;

            List<SlimeSet.Member> members = constraint.slimeset.members != null
                ? constraint.slimeset.members.ToList()
                : new List<SlimeSet.Member>();

            bool present = members.Any(m => m.prefab != null && Identifiable.GetId(m.prefab) == Ids.RNG_SLIME);
            if (present)
                return;

            members.Add(new SlimeSet.Member { prefab = prefab, weight = SpawnWeight });
            constraint.slimeset = new SlimeSet { members = members.ToArray() };
        }
    }
}

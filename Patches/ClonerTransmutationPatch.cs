using System;
using System.Collections.Generic;
using HarmonyLib;
using MonomiPark.SlimeRancher.Regions;
using UnityEngine;

namespace RndSlimeMod.Patches
{
    [HarmonyPatch(typeof(GadgetChickenCloner), "OnTriggerEnter")]
    internal static class ClonerTransmutationPatch
    {
        private const double TarrChance = 0.005;

        private static Dictionary<Identifiable.Id, Func<Identifiable.Id>> rules;

        private static Dictionary<Identifiable.Id, Func<Identifiable.Id>> Rules
        {
            get
            {
                if (rules == null)
                {
                    rules = new Dictionary<Identifiable.Id, Func<Identifiable.Id>>
                    {
                        { Ids.RNG_SLIME, RollForSlime },
                        { Ids.RNG_PLORT, () => Roster.PickPlort() },
                        { Identifiable.Id.OCAOCA_VEGGIE, () => Ids.DIFRUT_FRUIT }
                    };
                }
                return rules;
            }
        }

        private static Identifiable.Id RollForSlime()
        {
            RevealWarningEntry();
            return Dice.Chance(TarrChance) ? Identifiable.Id.TARR_SLIME : Roster.PickSlime();
        }

        private static void Postfix(GadgetChickenCloner __instance, Collider collider)
        {
            GameObject victim = collider.gameObject;

            Func<Identifiable.Id> roll;
            if (!Rules.TryGetValue(Identifiable.GetId(victim), out roll))
                return;

            RegionMember member = victim.GetComponent<RegionMember>();
            if (member == null)
                return;

            LookupDirector lookup = SRSingleton<GameContext>.Instance.LookupDirector;

            Identifiable.Id rolled = roll();
            GameObject prefab = lookup.GetPrefab(rolled);
            for (int attempt = 0; prefab == null && attempt < 8; attempt++)
            {
                rolled = roll();
                prefab = lookup.GetPrefab(rolled);
            }
            if (prefab == null)
                return;


            GameObject result = SRBehaviour.InstantiateActor(
                prefab, member.setId, victim.transform.position, victim.transform.rotation, false);

            Rigidbody from = victim.GetComponent<Rigidbody>();
            Rigidbody to = result.GetComponent<Rigidbody>();
            if (from != null && to != null)
            {
                to.velocity = from.velocity;
                to.angularVelocity = from.angularVelocity;
            }

            SRBehaviour.SpawnAndPlayFX(__instance.onSuccessFX, __instance.gameObject, Vector3.zero, Quaternion.identity);
            Destroyer.DestroyActor(victim, "RndSlimeMod.ClonerTransmutation", true);
        }

        private static void RevealWarningEntry()
        {
            try
            {
                PediaDirector pedia = SRSingleton<SceneContext>.Instance.PediaDirector;
                if (pedia != null && !pedia.IsUnlocked(PediaIds.SCIENCE_ID))
                    pedia.MaybeShowPopup(PediaIds.SCIENCE_ID);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RndSlimeMod] Could not reveal pedia entry: " + e.Message);
            }
        }
    }
}

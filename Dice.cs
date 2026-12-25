using System;
using System.Collections.Generic;
using UnityEngine;

namespace RndSlimeMod
{
    internal static class Dice
    {
        private static readonly System.Random Rng = new System.Random();
        public static bool Chance(double p)
        {
            return Rng.NextDouble() < p;
        }
        public static int Between(int min, int max)
        {
            return Rng.Next(min, max + 1);
        }

        public static T Pick<T>(IList<T> items)
        {
            return items[Rng.Next(items.Count)];
        }
    }
    internal static class Roster
    {
        private static readonly Identifiable.Id[] VanillaSlimes =
        {
            Identifiable.Id.PINK_SLIME,     Identifiable.Id.ROCK_SLIME,
            Identifiable.Id.TABBY_SLIME,    Identifiable.Id.PHOSPHOR_SLIME,
            Identifiable.Id.HUNTER_SLIME,   Identifiable.Id.CRYSTAL_SLIME,
            Identifiable.Id.BOOM_SLIME,     Identifiable.Id.RAD_SLIME,
            Identifiable.Id.MOSAIC_SLIME,   Identifiable.Id.DERVISH_SLIME,
            Identifiable.Id.QUANTUM_SLIME,  Identifiable.Id.TANGLE_SLIME
        };

        private static readonly Identifiable.Id[] VanillaPlorts =
        {
            Identifiable.Id.PINK_PLORT,     Identifiable.Id.ROCK_PLORT,
            Identifiable.Id.TABBY_PLORT,    Identifiable.Id.PHOSPHOR_PLORT,
            Identifiable.Id.HUNTER_PLORT,   Identifiable.Id.CRYSTAL_PLORT,
            Identifiable.Id.BOOM_PLORT,     Identifiable.Id.RAD_PLORT,
            Identifiable.Id.MOSAIC_PLORT,   Identifiable.Id.DERVISH_PLORT,
            Identifiable.Id.QUANTUM_PLORT,  Identifiable.Id.TANGLE_PLORT
        };


        private static readonly string[] ExcludedNames = { "QUICKSILVER_SLIME" }; // I had to add this line; otherwise, this slime spawns :(

        private static List<Identifiable.Id> slimes = new List<Identifiable.Id>(VanillaSlimes);
        private static List<Identifiable.Id> plorts;

        public static IList<Identifiable.Id> Slimes
        {
            get { return slimes; }
        }
        public static Identifiable.Id PickSlime()
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                Identifiable.Id id = Dice.Pick(slimes);
                if (!IsExcluded(id))
                    return id;
            }
            return Identifiable.Id.PINK_SLIME;
        }
        public static Identifiable.Id PickPlort()
        {
            IList<Identifiable.Id> list = Plorts;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                Identifiable.Id id = Dice.Pick(list);
                if (!IsExcluded(id))
                    return id;
            }
            return Identifiable.Id.PINK_PLORT;
        }

        private static bool IsExcluded(Identifiable.Id id)
        {
            string name = id.ToString();
            if (Array.IndexOf(ExcludedNames, name) >= 0)
                return true;
            return name.IndexOf("QUICKSILVER", StringComparison.OrdinalIgnoreCase) >= 0; // And him...
        }

        public static IList<Identifiable.Id> Plorts
        {
            get
            {
                if (plorts == null)
                    plorts = PlortsOf(slimes);
                return plorts;
            }
        }
        public static void Refresh()
        {
            var found = new HashSet<Identifiable.Id>();

            foreach (DirectedSlimeSpawner spawner in Resources.FindObjectsOfTypeAll<DirectedSlimeSpawner>())
            {
                if (spawner == null || !spawner.gameObject.scene.IsValid() || spawner.constraints == null)
                    continue;

                foreach (DirectedActorSpawner.SpawnConstraint constraint in spawner.constraints)
                {
                    if (constraint == null || constraint.slimeset == null || constraint.slimeset.members == null)
                        continue;

                    foreach (SlimeSet.Member member in constraint.slimeset.members)
                    {
                        if (member == null || member.prefab == null)
                            continue;
                        Identifiable.Id id = Identifiable.GetId(member.prefab);
                        if (IsEligible(id))
                            found.Add(id);
                    }
                }
            }
            foreach (Identifiable.Id id in VanillaSlimes)
                found.Add(id);

            slimes = new List<Identifiable.Id>(found);
            plorts = null;
        }

        private static bool IsEligible(Identifiable.Id id)
        {
            if (id == Identifiable.Id.NONE || !Identifiable.IsSlime(id) || Identifiable.IsLargo(id))
                return false;

            if (IsExcluded(id))
                return false;

            return id != Identifiable.Id.GOLD_SLIME
                && id != Identifiable.Id.LUCKY_SLIME
                && id != Identifiable.Id.GLITCH_SLIME
                && id != Identifiable.Id.GLITCH_TARR_SLIME
                && id != Identifiable.Id.TARR_SLIME
                && id != Ids.RNG_SLIME;
        }

        private static List<Identifiable.Id> PlortsOf(List<Identifiable.Id> slimeIds)
        {
            var result = new List<Identifiable.Id>();
            try
            {
                SlimeDefinitions definitions = SRSingleton<GameContext>.Instance.SlimeDefinitions;
                LookupDirector lookup = SRSingleton<GameContext>.Instance.LookupDirector;

                foreach (Identifiable.Id id in slimeIds)
                {
                    SlimeDefinition definition = definitions.GetSlimeByIdentifiableId(id);
                    if (definition == null || definition.Diet == null || definition.Diet.Produces == null)
                        continue;

                    foreach (Identifiable.Id plort in definition.Diet.Produces)
                    {
                        if (Identifiable.IsPlort(plort) && !IsExcluded(plort) && !result.Contains(plort) && lookup.GetPrefab(plort) != null)
                            result.Add(plort);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RndSlimeMod] Could not build the plort list from slimes: " + e.Message);
            }

            if (result.Count == 0)
                result.AddRange(VanillaPlorts);
            return result;
        }
    }
}

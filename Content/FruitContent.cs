using SRML.SR;
using SRML.Utils;
using UnityEngine;

namespace RndSlimeMod.Content
{
    internal static class FruitContent
    {
        public static void Build(Sprite icon)
        {
            LookupDirector lookup = SRSingleton<GameContext>.Instance.LookupDirector;

            GameObject fruit = PrefabUtils.CopyPrefab(lookup.GetPrefab(Identifiable.Id.OCAOCA_VEGGIE));
            fruit.name = "fruitDifrut";
            fruit.GetComponent<Identifiable>().id = Ids.DIFRUT_FRUIT;
            fruit.GetComponent<Vacuumable>().size = Vacuumable.Size.NORMAL;
            DifrutModel.Apply(fruit);

            LookupRegistry.RegisterIdentifiablePrefab(fruit);
            LookupRegistry.RegisterVacEntry(Ids.DIFRUT_FRUIT, new Color32(200, 180, 120, 255), icon);
            AmmoRegistry.RegisterAmmoPrefab(PlayerState.AmmoMode.DEFAULT, fruit);
            AmmoRegistry.RegisterSiloAmmo(
                type => type == SiloStorage.StorageType.NON_SLIMES || type == SiloStorage.StorageType.FOOD,
                Ids.DIFRUT_FRUIT);
            DroneRegistry.RegisterBasicTarget(Ids.DIFRUT_FRUIT);

            GameObject bush = BuildBush(
                template: SpawnResource.Id.CARROT_PATCH, newId: BushIds.DIFRUT_BUSH, name: "bushGardenDifrut",
                bonusChance: 0.5f, minCount: 15f, maxCount: 20f, bonusPicks: 2);
            GameObject deluxeBush = BuildBush(
                template: SpawnResource.Id.CARROT_PATCH_DLX, newId: BushIds.DIFRUT_BUSH_DLX, name: "bushGardenDifrutDlx",
                bonusChance: 0.7f, minCount: 23f, maxCount: 30f, bonusPicks: 4);

            LookupRegistry.RegisterSpawnResource(bush);
            LookupRegistry.RegisterSpawnResource(deluxeBush);

            PlantSlotRegistry.RegisterPlantSlot(new GardenCatcher.PlantSlot
            {
                id = Ids.DIFRUT_FRUIT,
                plantedPrefab = bush,
                deluxePlantedPrefab = deluxeBush
            });
        }

        private static GameObject BuildBush(SpawnResource.Id template, SpawnResource.Id newId, string name,
            float bonusChance, float minCount, float maxCount, int bonusPicks)
        {
            LookupDirector lookup = SRSingleton<GameContext>.Instance.LookupDirector;

            GameObject bush = PrefabUtils.CopyPrefab(lookup.GetResourcePrefab(template));
            bush.name = name;

            SpawnResource spawn = bush.GetComponent<SpawnResource>();
            spawn.id = newId;
            spawn.ObjectsToSpawn = new[] { QuickRipening(lookup.GetPrefab(Identifiable.Id.CARROT_VEGGIE)) };
            spawn.BonusObjectsToSpawn = new[] { QuickRipening(lookup.GetPrefab(Ids.DIFRUT_FRUIT)) };
            spawn.BonusChance = bonusChance;
            spawn.minBonusSelections = bonusPicks;
            spawn.MinObjectsSpawned = minCount;
            spawn.MaxObjectsSpawned = maxCount;
            spawn.MinNutrientObjectsSpawned = maxCount;
            spawn.MinSpawnIntervalGameHours = 18f;
            spawn.MaxSpawnIntervalGameHours = 24f;
            return bush;
        }

        private static GameObject QuickRipening(GameObject source)
        {
            GameObject copy = PrefabUtils.CopyPrefab(source);
            copy.GetComponent<ResourceCycle>().unripeGameHours = 6f;
            return copy;
        }
    }
}

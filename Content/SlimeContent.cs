using System.Collections.Generic;
using SRML.SR;
using SRML.Utils;
using UnityEngine;

namespace RndSlimeMod.Content
{
    internal static class SlimeContent
    {
        private static readonly Color32 Top = new Color32(248, 243, 235, 255);
        private static readonly Color32 Middle = new Color32(232, 228, 238, 255);
        private static readonly Color32 Bottom = new Color32(165, 165, 210, 255);
        private static readonly Color32 Specular = new Color32(220, 220, 235, 255);
        private static readonly Color32 Ammo = new Color32(200, 200, 230, 255);
        private static readonly Color32 Emissive = new Color32(40, 40, 55, 255);
        private static readonly Color32 Ink = new Color32(30, 30, 30, 255);

        public static void Build(Sprite icon)
        {
            LookupDirector lookup = SRSingleton<GameContext>.Instance.LookupDirector;
            SlimeDefinition pink = SRSingleton<GameContext>.Instance.SlimeDefinitions
                .GetSlimeByIdentifiableId(Identifiable.Id.PINK_SLIME);

            SlimeDefinition def = MakeDefinition(pink);
            SlimeAppearance look = MakeAppearance(pink.AppearancesDefault[0], icon);
            def.AppearancesDefault[0] = look;

            GameObject prefab = PrefabUtils.CopyPrefab(lookup.GetPrefab(Identifiable.Id.PINK_SLIME));
            prefab.name = "slimeRng";
            prefab.GetComponent<Identifiable>().id = Ids.RNG_SLIME;
            prefab.GetComponent<Vacuumable>().size = Vacuumable.Size.NORMAL;
            prefab.GetComponent<PlayWithToys>().slimeDefinition = def;
            prefab.GetComponent<ReactToToyNearby>().slimeDefinition = def;
            prefab.GetComponent<SlimeEat>().slimeDefinition = def;

            SlimeAppearanceApplicator applicator = prefab.GetComponent<SlimeAppearanceApplicator>();
            applicator.SlimeDefinition = def;
            applicator.Appearance = look;
            UnityEngine.Object.Destroy(prefab.GetComponent<PinkSlimeFoodTypeTracker>());

            prefab.AddComponent<SlimeSpots>();

            LookupRegistry.RegisterIdentifiablePrefab(prefab);
            SlimeRegistry.RegisterSlimeDefinition(def);
            AmmoRegistry.RegisterAmmoPrefab(PlayerState.AmmoMode.DEFAULT, prefab);
            LookupRegistry.RegisterVacEntry(Ids.RNG_SLIME, new Color32(200, 200, 230, 255), icon);
        }

        private static SlimeDefinition MakeDefinition(SlimeDefinition pink)
        {
            SlimeDefinition def = (SlimeDefinition)PrefabUtils.DeepCopyObject(pink);
            def.Name = "Random Slime";
            def.IdentifiableId = Ids.RNG_SLIME;
            def.CanLargofy = true;
            def.AppearancesDefault = new SlimeAppearance[1];
            def.AppearancesDynamic = new List<SlimeAppearance>();

            def.Diet.Produces = new[] { Ids.RNG_PLORT };
            def.Diet.MajorFoodGroups = new[] { SlimeEat.FoodGroup.FRUIT };
            def.Diet.Favorites = new[] { Ids.DIFRUT_FRUIT };
            if (def.Diet.EatMap == null)
                def.Diet.EatMap = new List<SlimeDiet.EatMapEntry>();
            else
                def.Diet.EatMap.Clear();
            return def;
        }

        private static SlimeAppearance MakeAppearance(SlimeAppearance source, Sprite icon)
        {
            SlimeAppearance look = (SlimeAppearance)PrefabUtils.DeepCopyObject(source);

            foreach (SlimeAppearanceStructure part in look.Structures)
            {
                if (part.DefaultMaterials == null || part.DefaultMaterials.Length == 0)
                    continue;

                Material mat = Look.Recolor(part.DefaultMaterials[0], Top, Middle, Bottom);
                mat.SetColor("_SpecColor", Specular);
                mat.SetColor("_AmmoColor", Ammo);
                mat.SetColor("_EmissiveColor", Emissive);
                part.DefaultMaterials[0] = mat;
            }

            if (look.Face != null)
            {
                foreach (SlimeExpressionFace face in look.Face.ExpressionFaces)
                {
                    if (face.Mouth != null)
                    {
                        face.Mouth.SetColor("_MouthBot", Ink);
                        face.Mouth.SetColor("_MouthMid", Ink);
                        face.Mouth.SetColor("_MouthTop", Ink);
                    }
                    if (face.Eyes != null)
                    {
                        face.Eyes.SetColor("_EyeRed", Color.black);
                        face.Eyes.SetColor("_EyeGreen", Color.black);
                        face.Eyes.SetColor("_EyeBlue", Color.black);
                    }
                }
                look.Face.OnEnable();
            }

            look.ColorPalette = new SlimeAppearance.Palette
            {
                Top = Top,
                Middle = Middle,
                Bottom = Bottom,
                Ammo = Ammo
            };
            look.Icon = icon;
            return look;
        }
    }
}

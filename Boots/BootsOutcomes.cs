using System;
using System.Collections.Generic;
using System.Linq;
using MonomiPark.SlimeRancher.Regions;
using UnityEngine;

namespace RndSlimeMod.Boots
{
    internal sealed class BootsContext
    {
        public GameObject Slime;
        public PlayerState Player;
        public GameObject PlayerObject;
        public RegionRegistry.RegionSetId Region;
    }

    internal sealed class BootsOutcome
    {
        public readonly string Name;
        public readonly bool Harmful;
        public readonly Action<BootsContext> Apply;

        public BootsOutcome(string name, bool harmful, Action<BootsContext> apply)
        {
            Name = name;
            Harmful = harmful;
            Apply = apply;
        }
    }

    internal static class BootsOutcomes
    {
        private const double FuseSaveChance = 0.5;
        private const int TarrOneIn = 1001;

        // Bad

        private static readonly BootsOutcome Hurt = new BootsOutcome("Ouch! That hurt", true, ctx =>
        {
            if (ctx.Player.Damage(Dice.Between(10, 100), ctx.Slime))
                Die(ctx, DeathHandler.Source.SLIME_DAMAGE_PLAYER_ON_TOUCH);
        });

        private static readonly BootsOutcome Knockout = new BootsOutcome("Knockout!", true, ctx =>
        {
            int lethal = Mathf.Max(ctx.Player.GetCurrHealth(), ctx.Player.GetMaxHealth()) + 1;
            if (ctx.Player.Damage(lethal, ctx.Slime))
                Die(ctx, DeathHandler.Source.SLIME_ATTACK_PLAYER);
        });

        private static readonly BootsOutcome Tarrify = new BootsOutcome("Something went wrong...", true, ctx =>
        {
            if (Dice.Chance(1.0 / TarrOneIn))
                SwapSlime(ctx, Identifiable.Id.TARR_SLIME, Quaternion.identity, Vector3.zero);
            else
                Destroyer.DestroyActor(ctx.Slime, "RndSlimeMod.Boots.TarrFail", true);
        });

        private static readonly BootsOutcome Explosion = new BootsOutcome("Boom! The slime exploded", true, ctx =>
        {
            Vector3 position = ctx.Slime.transform.position;
            PlayFx(BoomFx(), position, 1f);

            PhysicsUtil.Explode(ctx.Slime, 6f, 2500f, 0f, 0f);
            Destroyer.DestroyActor(ctx.Slime, "RndSlimeMod.Boots.Explosion", true);

            if (ctx.Player.Damage(Dice.Between(15, 45), ctx.Slime))
                Die(ctx, DeathHandler.Source.SLIME_EXPLODE);
        });

        private static readonly BootsOutcome Pickpocket = new BootsOutcome("The slime pickpocketed you!", true, ctx =>
        {
            int amount = Mathf.Min(Dice.Between(50, 300), ctx.Player.GetCurrency());
            if (amount > 0)
                ctx.Player.SpendCurrency(amount);
        });

        private static readonly BootsOutcome Drain = new BootsOutcome("Your energy was drained", true, ctx =>
            ctx.Player.SetEnergy(ctx.Player.GetCurrEnergy() / 5));

        // Good or just normal

        private static readonly BootsOutcome Burst = new BootsOutcome("The slime burst into plorts!", false, ctx =>
        {
            Vector3 position = ctx.Slime.transform.position;
            PlayFx(BoomFx(), position, 0.35f);

            int count = Dice.Between(2, 4);
            for (int i = 0; i < count; i++)
                Spawn(ctx, Roster.PickPlort(), position + Vector3.up * 0.6f, 5f);

            Destroyer.DestroyActor(ctx.Slime, "RndSlimeMod.Boots.Burst", true);
        });

        private static readonly BootsOutcome Pop = new BootsOutcome("Pop! A Difrut fruit appeared", false, ctx =>
        {
            Vector3 position = ctx.Slime.transform.position;
            PlayFx(BoomFx(), position, 0.2f);

            int count = Dice.Between(1, 2);
            for (int i = 0; i < count; i++)
                Spawn(ctx, Ids.DIFRUT_FRUIT, position + Vector3.up * 0.6f, 4f);

            Destroyer.DestroyActor(ctx.Slime, "RndSlimeMod.Boots.Pop", true);
        });

        private static readonly BootsOutcome Reroll = new BootsOutcome("The slime changed its type", false, ctx =>
            SwapSlime(ctx, Roster.PickSlime(), Quaternion.identity, new Vector3(0f, 0.5f, 0f)));

        private static readonly BootsOutcome Split = new BootsOutcome("The slime split in two", false, ctx =>
        {
            Identifiable.Id id = Identifiable.GetId(ctx.Slime);
            Spawn(ctx, id, ctx.Slime.transform.position + ctx.Slime.transform.right * 1.2f + Vector3.up * 0.3f, 2f);
        });

        private static readonly BootsOutcome Party = new BootsOutcome("Slime party!", false, ctx =>
        {
            Vector3 center = ctx.Slime.transform.position;
            int count = Dice.Between(3, 4);
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0.4f, Mathf.Sin(angle)) * 1.6f;
                Spawn(ctx, Roster.PickSlime(), center + offset, 2f);
            }
        });

        private static readonly BootsOutcome Grow = new BootsOutcome("The slime grew", false, ctx =>
        {
            float scale = Dice.Between(2, 3);
            ctx.Slime.transform.localScale = new Vector3(scale, scale, scale);
        });

        private static readonly BootsOutcome Shrink = new BootsOutcome("The slime shrank", false, ctx =>
            ctx.Slime.transform.localScale = Vector3.one * 0.55f);

        private static readonly BootsOutcome Heal = new BootsOutcome("You feel better", false, ctx =>
            ctx.Player.Heal(Dice.Between(20, 50)));

        private static readonly BootsOutcome Recharge = new BootsOutcome("Energy restored", false, ctx =>
            ctx.Player.SetEnergy(ctx.Player.GetMaxEnergy()));

        private static readonly BootsOutcome Jackpot = new BootsOutcome("Jackpot! Newbucks!", false, ctx =>
            ctx.Player.AddCurrency(Dice.Between(50, 4000)));

        private static readonly BootsOutcome[] All =
        {
            Hurt, Knockout, Tarrify, Explosion, Pickpocket, Drain,
            Burst, Pop, Reroll, Split, Party, Grow, Shrink, Heal, Recharge, Jackpot
        };

        private static readonly BootsOutcome[] Safe = All.Where(o => !o.Harmful).ToArray();

        public static BootsOutcome Roll(PlayerState player)
        {
            BootsOutcome result = Dice.Pick(All);

            bool hasFuse = player.HasUpgrade(UpgradeIds.FUSE_RANDOM_BOOTS);
            if (hasFuse && result.Harmful && Dice.Chance(FuseSaveChance))
                result = Dice.Pick(Safe);

            return result;
        }

        // general actions

        private static void Die(BootsContext ctx, DeathHandler.Source source)
        {
            DeathHandler.Kill(ctx.PlayerObject, source, ctx.Slime, "RndSlimeMod.Boots");
            BootsProgress.NoteDeath(ctx.Player);
        }

        private static GameObject Spawn(BootsContext ctx, Identifiable.Id id, Vector3 position, float toss)
        {
            GameObject prefab = SRSingleton<GameContext>.Instance.LookupDirector.GetPrefab(id);
            if (prefab == null)
                return null;

            GameObject made = SRBehaviour.InstantiateActor(prefab, ctx.Region, position, Quaternion.identity, false);
            Rigidbody body = made != null ? made.GetComponent<Rigidbody>() : null;
            if (body != null && toss > 0f)
            {
                body.velocity = new Vector3(
                    UnityEngine.Random.Range(-0.5f, 0.5f) * toss,
                    toss,
                    UnityEngine.Random.Range(-0.5f, 0.5f) * toss);
            }
            return made;
        }

        private static void SwapSlime(BootsContext ctx, Identifiable.Id id, Quaternion rotation, Vector3 lift)
        {
            GameObject prefab = SRSingleton<GameContext>.Instance.LookupDirector.GetPrefab(id);
            if (prefab != null)
                SRBehaviour.InstantiateActor(prefab, ctx.Region, ctx.Slime.transform.position + lift, rotation, false);
            Destroyer.DestroyActor(ctx.Slime, "RndSlimeMod.Boots.Swap", true);
        }

        private static GameObject BoomFx()
        {
            try
            {
                SlimeDefinition boom = SRSingleton<GameContext>.Instance.SlimeDefinitions
                    .GetSlimeByIdentifiableId(Identifiable.Id.BOOM_SLIME);
                SlimeAppearance appearance = boom.AppearancesDefault[0];
                return appearance.ExplosionAppearance != null ? appearance.ExplosionAppearance.explodeFx : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void PlayFx(GameObject prefab, Vector3 position, float scale)
        {
            if (prefab == null)
                return;
            GameObject fx = SRBehaviour.SpawnAndPlayFX(prefab, position, Quaternion.identity);
            if (fx != null && scale != 1f)
                fx.transform.localScale = Vector3.one * scale;
        }
    }
}

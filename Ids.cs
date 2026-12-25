using SRML.Utils.Enum;

namespace RndSlimeMod
{

    [EnumHolder]
    internal static class Ids
    {
        public static readonly Identifiable.Id RNG_SLIME;
        public static readonly Identifiable.Id RNG_PLORT;
        public static readonly Identifiable.Id DIFRUT_FRUIT;
    }

    [EnumHolder]
    internal static class PediaIds
    {
        public static readonly PediaDirector.Id RNG_SLIME;
        public static readonly PediaDirector.Id DIFRUT_FRUIT;
        public static readonly PediaDirector.Id SCIENCE_ID;
    }

    [EnumHolder]
    internal static class UpgradeIds
    {
        public static readonly PlayerState.Upgrade RANDOM_BOOTS;
        public static readonly PlayerState.Upgrade FUSE_RANDOM_BOOTS;
    }

    [EnumHolder]
    internal static class BushIds
    {
        public static readonly SpawnResource.Id DIFRUT_BUSH;
        public static readonly SpawnResource.Id DIFRUT_BUSH_DLX;
    }
}

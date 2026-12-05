using System;

namespace FleetDuel.Core.Bot
{
    public static class BotStrategyFactory
    {
        public static IBotStrategy Create(BotDifficulty difficulty, Random random)
        {
            switch (difficulty)
            {
                case BotDifficulty.Easy:
                    return new RandomBotStrategy(random);
                case BotDifficulty.Normal:
                    return new HuntTargetBotStrategy(random);
                default:
                    throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, null);
            }
        }
    }
}

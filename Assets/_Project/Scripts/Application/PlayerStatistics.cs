using System;

namespace FleetDuel.Application
{
    /// <summary>Statistics for bot and online games, kept separately (GAME_DESIGN.md §5).</summary>
    [Serializable]
    public sealed class PlayerStatistics
    {
        public ModeStatistics Bot = new ModeStatistics();
        public ModeStatistics Online = new ModeStatistics();
    }
}

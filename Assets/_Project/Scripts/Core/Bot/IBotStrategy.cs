namespace FleetDuel.Core.Bot
{
    /// <summary>Picks the bot's next target from what it knows about the enemy grid.</summary>
    public interface IBotStrategy
    {
        /// <summary>Returns a cell for which <see cref="ShotKnowledge.CanTarget"/> is true.</summary>
        Coord ChooseTarget(ShotKnowledge knowledge);
    }
}

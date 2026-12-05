namespace FleetDuel.Core
{
    /// <summary>What a shooter knows about one cell of the enemy grid.</summary>
    public enum CellKnowledge
    {
        Unknown,
        Miss,
        Hit,
        Sunk,

        /// <summary>Water next to a sunk ship (no-touch rule): known empty without having been shot.</summary>
        Cleared
    }
}

namespace FleetDuel.Core
{
    /// <summary>Why <see cref="MatchRules.Fire"/> rejected a shot before it reached the board.</summary>
    public enum FireError
    {
        None,
        InvalidPlayer,
        MatchFinished,
        NotYourTurn
    }
}

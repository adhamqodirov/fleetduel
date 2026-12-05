namespace FleetDuel.Core
{
    /// <summary>Result of a fire request at match level: the shot result plus the turn and win state after it.</summary>
    public sealed class ShotOutcome
    {
        public ShotOutcome(FireError error, int shooter, ShotResult result, int nextPlayer, bool isMatchOver, int winner)
        {
            Error = error;
            Shooter = shooter;
            Result = result;
            NextPlayer = nextPlayer;
            IsMatchOver = isMatchOver;
            Winner = winner;
        }

        public FireError Error { get; }
        public int Shooter { get; }

        /// <summary>Board-level result; null when <see cref="Error"/> is not None.</summary>
        public ShotResult Result { get; }

        /// <summary>Player whose turn it is after this request.</summary>
        public int NextPlayer { get; }

        public bool IsMatchOver { get; }

        /// <summary>Winning player index, or <see cref="MatchRules.NoPlayer"/>.</summary>
        public int Winner { get; }

        public bool IsRejected => Error != FireError.None;
    }
}

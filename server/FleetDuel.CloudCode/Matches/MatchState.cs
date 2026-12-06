using System;
using System.Collections.Generic;

namespace FleetDuel.CloudCode.Matches
{
    public static class PhaseNames
    {
        public const string Placement = "Placement";
        public const string Battle = "Battle";
        public const string Finished = "Finished";
    }

    /// <summary>A shot or a lapsed turn, in the order they happened. Replaying these rebuilds the live match.</summary>
    public sealed class MatchEvent
    {
        public int Seq { get; set; }

        /// <summary>"Shot" or "Timeout".</summary>
        public string Kind { get; set; }

        public int Player { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public string Result { get; set; }
        public ShipDto SunkShip { get; set; }
        public string ClientShotId { get; set; }
        public DateTime AtUtc { get; set; }
    }

    /// <summary>Everything the server stores per match (one private Cloud Save custom item).</summary>
    public sealed class MatchState
    {
        public string Id { get; set; }
        public string[] Players { get; set; } = new string[2];

        /// <summary>Display names, same order as <see cref="Players"/>; null until the player sends one.</summary>
        public string[] Names { get; set; } = new string[2];
        public string Phase { get; set; } = PhaseNames.Placement;
        public int FirstPlayer { get; set; }
        public int Current { get; set; }
        public List<ShipDto>[] Fleets { get; set; } = new List<ShipDto>[2];
        public List<MatchEvent> Events { get; set; } = new List<MatchEvent>();
        public int Winner { get; set; } = -1;
        public string EndReason { get; set; } = "None";
        public int[] Timeouts { get; set; } = new int[2];
        public DateTime CreatedUtc { get; set; }
        public DateTime? BattleStartedUtc { get; set; }
        public DateTime? DeadlineUtc { get; set; }
        public DateTime? FinishedUtc { get; set; }
        public int Version { get; set; }
    }

    /// <summary>A loaded match plus the opaque token that proves nobody changed it since (optimistic concurrency).</summary>
    public sealed class LoadedMatch
    {
        public LoadedMatch(MatchState state, string concurrencyToken)
        {
            State = state;
            ConcurrencyToken = concurrencyToken;
        }

        public MatchState State { get; }
        public string ConcurrencyToken { get; }
    }
}

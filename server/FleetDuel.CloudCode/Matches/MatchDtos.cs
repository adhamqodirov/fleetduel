using System.Collections.Generic;

namespace FleetDuel.CloudCode.Matches
{
    /// <summary>A placed ship on the wire (also used inside stored state).</summary>
    public sealed class ShipDto
    {
        public string Type { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public bool Vertical { get; set; }
    }

    /// <summary>One resolved shot, in match order, from the caller's point of view.</summary>
    public sealed class ShotDto
    {
        public int Seq { get; set; }
        public bool ByMe { get; set; }
        public int X { get; set; }
        public int Y { get; set; }

        /// <summary>"Miss", "Hit" or "Sunk".</summary>
        public string Result { get; set; }

        /// <summary>Set only when <see cref="Result"/> is "Sunk": the ship that went down (revealed to both players).</summary>
        public ShipDto SunkShip { get; set; }
    }

    /// <summary>
    /// The caller-specific picture of a match. It never contains the opponent's fleet: the opponent's ships appear
    /// only as <see cref="ShotDto.SunkShip"/> once sunk.
    /// </summary>
    public sealed class MatchViewDto
    {
        public string MatchId { get; set; }
        public int Version { get; set; }

        /// <summary>"Placement", "Battle" or "Finished".</summary>
        public string Phase { get; set; }

        public int You { get; set; }
        public bool YourTurn { get; set; }
        public bool YouReady { get; set; }
        public bool OpponentReady { get; set; }
        public List<ShipDto> MyFleet { get; set; }
        public List<ShotDto> Shots { get; set; } = new List<ShotDto>();

        /// <summary>"None", "You" or "Opponent".</summary>
        public string Winner { get; set; } = "None";

        /// <summary>"None", "Destroyed", "Forfeit" or "Timeout".</summary>
        public string EndReason { get; set; } = "None";

        public string ServerNowUtc { get; set; }

        /// <summary>When the current turn (or the placement phase) expires; ISO-8601, null once finished.</summary>
        public string DeadlineUtc { get; set; }

        public string BattleStartedUtc { get; set; }
        public string FinishedUtc { get; set; }
        /// <summary>The opponent's display name (sanitised by the server), or null if they sent none.</summary>
        public string OpponentName { get; set; }
        public int MyTimeouts { get; set; }
        public int OpponentTimeouts { get; set; }
    }

    /// <summary>Every endpoint answers with this: <see cref="Error"/> is null on success.</summary>
    public sealed class MatchResponse
    {
        public string Error { get; set; }
        public MatchViewDto View { get; set; }

        /// <summary>Diagnostics for unexpected server failures (never game data).</summary>
        public string Detail { get; set; }

        public static MatchResponse Fail(string error) => new MatchResponse { Error = error };
    }

    /// <summary>Stable error codes the client maps to friendly messages.</summary>
    public static class MatchErrors
    {
        public const string NotFound = "NotFound";
        public const string NotParticipant = "NotParticipant";
        public const string BadRequest = "BadRequest";
        public const string InvalidFleet = "InvalidFleet";
        public const string WrongPhase = "WrongPhase";
        public const string NotYourTurn = "NotYourTurn";
        public const string AlreadyShot = "AlreadyShot";
        public const string LobbyNotReady = "LobbyNotReady";
        public const string Conflict = "Conflict";
        public const string Unavailable = "Unavailable";
    }
}

using System.Collections.Generic;

namespace FleetDuel.Application
{
    // Wire contract with the Cloud Code module (server/FleetDuel.CloudCode/Matches/MatchDtos.cs).
    // Names differ from the server's so both can be compiled into one test assembly; JSON property names match
    // (case-insensitively) and that is exercised by the integration tests.

    public sealed class OnlineShip
    {
        public string Type { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public bool Vertical { get; set; }
    }

    public sealed class OnlineShot
    {
        public int Seq { get; set; }
        public bool ByMe { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public string Result { get; set; }
        public OnlineShip SunkShip { get; set; }
    }

    public sealed class OnlineMatchView
    {
        public string MatchId { get; set; }
        public int Version { get; set; }
        public string Phase { get; set; }
        public int You { get; set; }
        public bool YourTurn { get; set; }
        public bool YouReady { get; set; }
        public bool OpponentReady { get; set; }
        public List<OnlineShip> MyFleet { get; set; }
        public List<OnlineShot> Shots { get; set; } = new List<OnlineShot>();
        public string Winner { get; set; }
        public string EndReason { get; set; }
        public string ServerNowUtc { get; set; }
        public string DeadlineUtc { get; set; }
        public string BattleStartedUtc { get; set; }
        public string FinishedUtc { get; set; }
        public string OpponentName { get; set; }
        public int MyTimeouts { get; set; }
        public int OpponentTimeouts { get; set; }
    }

    public sealed class OnlineMatchResponse
    {
        public string Error { get; set; }
        public OnlineMatchView View { get; set; }
        public string Detail { get; set; }
    }

    /// <summary>Error codes returned by the server (see MatchErrors on the server side).</summary>
    public static class OnlineErrors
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

        /// <summary>Localised, player-friendly text for a server error code.</summary>
        public static string ToMessage(string code)
        {
            switch (code)
            {
                case NotFound:
                case NotParticipant:
                    return Loc.T("online.err.matchGone");
                case NotYourTurn:
                    return Loc.T("online.err.notYourTurn");
                case Unavailable:
                case Conflict:
                    return Loc.T("online.err.unavailable");
                default:
                    return Loc.T("online.err.generic");
            }
        }
    }
}

using System;
using FleetDuel.Core;

namespace FleetDuel.Application
{
    /// <summary>
    /// What the local player is allowed to see of a match: their own fleet, both shot histories and enemy ships
    /// only once sunk. The same shape is produced by the local bot session and (later) by the server.
    /// Treat it as read-only.
    /// </summary>
    public sealed class MatchView
    {
        public MatchView(RulesSettings rules, string opponentName)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            OpponentName = opponentName ?? string.Empty;
            EnemyGrid = new ShotKnowledge(rules);
            MyGrid = new ShotKnowledge(rules);
        }

        public RulesSettings Rules { get; }
        public string OpponentName { get; internal set; }

        public MatchPhase Phase { get; internal set; } = MatchPhase.Placement;
        public bool IsMyTurn { get; internal set; }
        public MatchResult Result { get; internal set; } = MatchResult.None;
        public MatchEndReason EndReason { get; internal set; } = MatchEndReason.None;

        /// <summary>The local player's fleet; null until submitted.</summary>
        public FleetLayout MyFleet { get; internal set; }

        /// <summary>What the local player knows about the enemy grid (own shots and revealed sunk ships).</summary>
        public ShotKnowledge EnemyGrid { get; }

        /// <summary>Shots the opponent fired at the local player's grid.</summary>
        public ShotKnowledge MyGrid { get; }

        public DateTime? BattleStartedUtc { get; internal set; }

        /// <summary>Online only: when the current turn (or placement) expires, in this device's UTC clock.</summary>
        public DateTime? TurnDeadlineUtc { get; internal set; }

        /// <summary>Online only: the server could not be reached for a while; the session keeps retrying.</summary>
        public bool IsReconnecting { get; internal set; }

        /// <summary>Seconds until <see cref="TurnDeadlineUtc"/>, or null when there is no running timer.</summary>
        public int? TurnSecondsLeft => TurnDeadlineUtc.HasValue
            ? Math.Max(0, (int)Math.Ceiling((TurnDeadlineUtc.Value - DateTime.UtcNow).TotalSeconds))
            : (int?)null;
        public DateTime? FinishedUtc { get; internal set; }

        public int ShotsFired => EnemyGrid.ShotsFired;
        public int Hits => EnemyGrid.Hits;
        public float Accuracy => ShotsFired == 0 ? 0f : (float)Hits / ShotsFired;

        public TimeSpan Duration
        {
            get
            {
                if (!BattleStartedUtc.HasValue)
                {
                    return TimeSpan.Zero;
                }

                DateTime end = FinishedUtc ?? DateTime.UtcNow;
                return end - BattleStartedUtc.Value;
            }
        }
    }
}

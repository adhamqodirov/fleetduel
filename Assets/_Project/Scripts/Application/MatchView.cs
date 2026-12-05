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
        public string OpponentName { get; }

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

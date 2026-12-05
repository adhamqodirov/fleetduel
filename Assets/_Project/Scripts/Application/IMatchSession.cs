using System;
using System.Threading.Tasks;
using FleetDuel.Core;

namespace FleetDuel.Application
{
    /// <summary>
    /// The battle screens talk only to this interface and do not know whether the opponent is a bot or a
    /// remote player (ARCHITECTURE.md §3).
    /// </summary>
    public interface IMatchSession : IDisposable
    {
        /// <summary>Raised after any change of <see cref="View"/>.</summary>
        event Action<MatchView> StateChanged;

        /// <summary>Raised for every resolved shot (mine or the opponent's), before <see cref="StateChanged"/>.</summary>
        event Action<ShotEvent> ShotResolved;

        /// <summary>Raised when the session fails in a way the player should know about.</summary>
        event Action<string> Error;

        MatchView View { get; }

        /// <summary>Submits the fleet. Returns false if the layout was rejected.</summary>
        Task<bool> SubmitFleetAsync(FleetLayout layout);

        /// <summary>
        /// Fires at the enemy grid. Returns false if the shot was not accepted (not your turn, already shot, …).
        /// The result arrives through <see cref="ShotResolved"/>.
        /// </summary>
        Task<bool> FireAsync(Coord target);

        Task ForfeitAsync();
    }
}

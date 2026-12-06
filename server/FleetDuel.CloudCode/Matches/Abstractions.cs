using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FleetDuel.CloudCode.Matches
{
    /// <summary>Where matches live. The production implementation is Cloud Save; tests use memory.</summary>
    public interface IMatchStore
    {
        /// <summary>Null when the match does not exist.</summary>
        Task<LoadedMatch> LoadAsync(string matchId);

        /// <summary>
        /// Writes the state. <paramref name="concurrencyToken"/> is null when creating (fails if it already exists)
        /// and the token from <see cref="LoadAsync"/> when updating (fails if someone else wrote meanwhile).
        /// Returns false on such a conflict.
        /// </summary>
        Task<bool> SaveAsync(MatchState state, string concurrencyToken);
    }

    /// <summary>Which players are in a lobby (the server verifies this instead of trusting the client).</summary>
    public interface ILobbyDirectory
    {
        /// <summary>Player ids in the lobby; null when the lobby does not exist or the caller cannot see it.</summary>
        Task<IReadOnlyList<string>> GetPlayerIdsAsync(string lobbyId);
    }

    public interface IClock
    {
        DateTime UtcNow { get; }
    }

    public sealed class SystemClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }

    public interface IRandomSource
    {
        /// <summary>Returns 0 or 1.</summary>
        int NextCoinFlip();
    }

    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly Random _random = new Random();

        public int NextCoinFlip()
        {
            lock (_random)
            {
                return _random.Next(2);
            }
        }
    }
}
